package app.paco.parent

import android.content.Context
import android.os.SystemClock
import android.security.keystore.KeyGenParameterSpec
import android.security.keystore.KeyPermanentlyInvalidatedException
import android.security.keystore.KeyProperties
import java.security.KeyStore
import java.security.MessageDigest
import java.security.SecureRandom
import javax.crypto.Cipher
import javax.crypto.KeyGenerator
import javax.crypto.SecretKeyFactory
import javax.crypto.spec.PBEKeySpec

/**
 * The app's own lock. Knowing the phone's unlock code is NOT enough to open PaCo:
 * - an app PIN (≥ 6 digits, stored only as a salted PBKDF2 hash),
 * - optionally strong biometrics through a Keystore key that Android invalidates as soon as a new fingerprint or
 *   face is enrolled (someone with the phone PIN could add their own finger) – then the app PIN is required again,
 * - growing waits after wrong PINs; after [MAX_ATTEMPTS] the app forgets its connection (re-pairing needs a new code
 *   from the website, i.e. the parent's website login).
 * Unlocked state lives only in memory and expires [RELOCK_AFTER_MS] after the app went to the background.
 */
object AppLock {
    const val MAX_ATTEMPTS = 10
    private const val RELOCK_AFTER_MS = 60_000L
    private const val KEY_ALIAS = "paco_biometric_unlock"
    private const val ITERATIONS = 150_000

    @Volatile private var unlocked = false
    @Volatile private var backgroundSince = 0L

    fun isUnlocked(): Boolean {
        if (unlocked && backgroundSince != 0L && SystemClock.elapsedRealtime() - backgroundSince > RELOCK_AFTER_MS) unlocked = false
        return unlocked
    }

    fun onForeground() {
        isUnlocked()
        backgroundSince = 0L
    }

    fun onBackground() {
        backgroundSince = SystemClock.elapsedRealtime()
    }

    fun lockNow() {
        unlocked = false
    }

    fun markUnlocked() {
        unlocked = true
        backgroundSince = 0L
    }

    // ---------- PIN ----------

    /** Obvious PINs a child would try first. */
    fun isTrivial(pin: String): Boolean {
        if (pin.toSet().size == 1) return true
        val digits = pin.map { it - '0' }
        val up = digits.zipWithNext().all { (a, b) -> b == (a + 1) % 10 }
        val down = digits.zipWithNext().all { (a, b) -> b == (a + 9) % 10 }
        return up || down
    }

    fun setPin(ctx: Context, pin: String) {
        val salt = ByteArray(16).also { SecureRandom().nextBytes(it) }
        Prefs.of(ctx).edit()
            .putString(Prefs.PIN_SALT, salt.toHex())
            .putString(Prefs.PIN_HASH, hash(pin, salt).toHex())
            .putInt(Prefs.PIN_FAILS, 0)
            .putLong(Prefs.PIN_BLOCKED_UNTIL, 0)
            .apply()
    }

    /** Seconds to wait before the next try (0 = may try now). Uses wall clock so a restart does not reset it. */
    fun waitSeconds(ctx: Context): Long {
        val until = Prefs.of(ctx).getLong(Prefs.PIN_BLOCKED_UNTIL, 0)
        return maxOf(0, (until - System.currentTimeMillis() + 999) / 1000)
    }

    sealed interface PinResult {
        data object Ok : PinResult
        data class Wrong(val left: Int) : PinResult
        data class Wait(val seconds: Long) : PinResult
        data object Wiped : PinResult
    }

    fun checkPin(ctx: Context, pin: String): PinResult {
        val wait = waitSeconds(ctx)
        if (wait > 0) return PinResult.Wait(wait)
        val p = Prefs.of(ctx)
        val salt = p.getString(Prefs.PIN_SALT, null)?.fromHex() ?: return PinResult.Wiped
        val expected = p.getString(Prefs.PIN_HASH, null)?.fromHex() ?: return PinResult.Wiped
        if (MessageDigest.isEqual(hash(pin, salt), expected)) {
            p.edit().putInt(Prefs.PIN_FAILS, 0).putLong(Prefs.PIN_BLOCKED_UNTIL, 0).apply()
            markUnlocked()
            return PinResult.Ok
        }
        val fails = p.getInt(Prefs.PIN_FAILS, 0) + 1
        if (fails >= MAX_ATTEMPTS) {
            Prefs.wipe(ctx)
            return PinResult.Wiped
        }
        // From the 5th wrong PIN on: 30 s, 60 s, 120 s, …
        val blockMs = if (fails >= 5) 30_000L shl (fails - 5) else 0L
        p.edit().putInt(Prefs.PIN_FAILS, fails).putLong(Prefs.PIN_BLOCKED_UNTIL, System.currentTimeMillis() + blockMs).apply()
        return if (blockMs > 0) PinResult.Wait(blockMs / 1000) else PinResult.Wrong(MAX_ATTEMPTS - fails)
    }

    private fun hash(pin: String, salt: ByteArray): ByteArray =
        SecretKeyFactory.getInstance("PBKDF2WithHmacSHA256").generateSecret(PBEKeySpec(pin.toCharArray(), salt, ITERATIONS, 256)).encoded

    // ---------- Biometrics ----------

    fun biometricEnabled(ctx: Context) = Prefs.of(ctx).getBoolean(Prefs.BIOMETRIC, false)

    /** Creates the Keystore key that only strong biometrics can use and that dies with every new enrollment. */
    fun enableBiometric(ctx: Context) {
        val gen = KeyGenerator.getInstance(KeyProperties.KEY_ALGORITHM_AES, "AndroidKeyStore")
        val spec = KeyGenParameterSpec.Builder(KEY_ALIAS, KeyProperties.PURPOSE_ENCRYPT or KeyProperties.PURPOSE_DECRYPT)
            .setBlockModes(KeyProperties.BLOCK_MODE_GCM)
            .setEncryptionPaddings(KeyProperties.ENCRYPTION_PADDING_NONE)
            .setUserAuthenticationRequired(true)
            .setInvalidatedByBiometricEnrollment(true)
        if (android.os.Build.VERSION.SDK_INT >= 30) spec.setUserAuthenticationParameters(0, KeyProperties.AUTH_BIOMETRIC_STRONG)
        gen.init(spec.build())
        gen.generateKey()
        Prefs.of(ctx).edit().putBoolean(Prefs.BIOMETRIC, true).apply()
    }

    fun disableBiometric(ctx: Context) {
        runCatching { KeyStore.getInstance("AndroidKeyStore").apply { load(null) }.deleteEntry(KEY_ALIAS) }
        Prefs.of(ctx).edit().putBoolean(Prefs.BIOMETRIC, false).apply()
    }

    /**
     * A cipher bound to the biometric key, or null if biometrics changed since it was set up (then biometrics are
     * switched off until the parent enters the app PIN and turns them on again).
     */
    fun biometricCipher(ctx: Context): Cipher? = try {
        val key = KeyStore.getInstance("AndroidKeyStore").apply { load(null) }.getKey(KEY_ALIAS, null) as javax.crypto.SecretKey?
        if (key == null) null else Cipher.getInstance("AES/GCM/NoPadding").apply { init(Cipher.ENCRYPT_MODE, key) }
    } catch (e: KeyPermanentlyInvalidatedException) {
        disableBiometric(ctx)
        null
    }

    private fun ByteArray.toHex() = joinToString("") { "%02x".format(it) }
    private fun String.fromHex() = chunked(2).map { it.toInt(16).toByte() }.toByteArray()
}
