package app.paco.parent

import android.Manifest
import android.content.Intent
import android.os.Build
import android.os.Bundle
import android.widget.Toast
import androidx.appcompat.app.AlertDialog
import androidx.appcompat.app.AppCompatActivity
import androidx.biometric.BiometricManager

/**
 * Connects the app with the server: QR link from the website (paco://pair?s=…&c=…) or typed in, plus the app PIN.
 * A one-time code can only be created by someone logged in on the website, so a child cannot pair a phone itself.
 */
class PairActivity : AppCompatActivity() {
    override fun onCreate(savedInstanceState: Bundle?) {
        super.onCreate(savedInstanceState)
        secure()
        // Already connected: re-pairing replaces the PIN, so it needs the app unlocked first.
        if (Prefs.isPaired(this) && !AppLock.isUnlocked()) {
            startActivity(Intent(this, MainActivity::class.java))
            finish()
            return
        }
        val (root, col) = column()
        col.addView(heading(getString(R.string.pair_title)))
        val notice = Prefs.of(this).getInt(Prefs.NOTICE, 0)
        if (notice != 0) col.addView(label(getString(notice)).apply { setTextColor(0xFFB3261E.toInt()) })
        col.addView(label(getString(R.string.pair_hint)))
        val server = field(getString(R.string.server_url))
        val code = field(getString(R.string.pair_code))
        val pin = field(getString(R.string.pin_new), pin = true)
        val pin2 = field(getString(R.string.pin_repeat), pin = true)
        val status = label()
        intent?.data?.let { link ->
            server.setText(link.getQueryParameter("s") ?: "")
            code.setText(link.getQueryParameter("c") ?: "")
        }
        col.addView(server)
        col.addView(code)
        col.addView(label(getString(R.string.pin_explain)))
        col.addView(pin)
        col.addView(pin2)
        lateinit var connect: android.widget.Button
        connect = button(getString(R.string.connect)) {
            val s = Api.normalizeServer(server.text.toString())
            val c = code.text.toString().trim()
            val p = pin.text.toString()
            when {
                s == null -> status.text = getString(R.string.pair_failed, getString(R.string.server_url))
                p.length < 6 || !p.all { it.isDigit() } -> status.text = getString(R.string.pin_too_short)
                p != pin2.text.toString() -> status.text = getString(R.string.pin_mismatch)
                AppLock.isTrivial(p) -> status.text = getString(R.string.pin_trivial)
                else -> {
                    connect.isEnabled = false
                    status.text = getString(R.string.connecting)
                    Thread {
                        val result = runCatching { Api.pair(s, c) }
                        runOnUiThread {
                            connect.isEnabled = true
                            result.onSuccess { paired(s, it, p) }.onFailure { e ->
                                status.text = if (e is Api.HttpError && (e.code == 401 || e.code == 400)) getString(R.string.pair_code_invalid)
                                else getString(R.string.pair_failed, e.message ?: e.javaClass.simpleName)
                            }
                        }
                    }.start()
                }
            }
        }
        col.addView(connect)
        col.addView(status)
        setContentView(root)
    }

    /** A QR link scanned while this screen is already open: build it again with the new server and code. */
    override fun onNewIntent(intent: Intent) {
        super.onNewIntent(intent)
        setIntent(intent)
        recreate()
    }

    private fun paired(server: String, r: Api.PairResult, pin: String) {
        AppLock.disableBiometric(this)
        Prefs.of(this).edit().clear()
            .putString(Prefs.SERVER, server)
            .putString(Prefs.APP_ID, r.appId)
            .putString(Prefs.TOKEN, r.token)
            .putString(Prefs.FAMILY, r.family)
            .commit()
        AppLock.setPin(this, pin)
        AppLock.markUnlocked()
        if (Build.VERSION.SDK_INT >= 33) requestPermissions(arrayOf(Manifest.permission.POST_NOTIFICATIONS), 1)
        AlarmService.start(this)
        offerBiometric(this) { done() }
    }

    private fun done() {
        startActivity(Intent(this, MainActivity::class.java).putExtra(MainActivity.EXTRA_FIRST_RUN, true))
        finish()
    }

    companion object {
        /** Asks once whether strong biometrics may unlock the app too (only if the phone has them). */
        fun offerBiometric(a: AppCompatActivity, then: () -> Unit) {
            val ok = BiometricManager.from(a).canAuthenticate(BiometricManager.Authenticators.BIOMETRIC_STRONG) == BiometricManager.BIOMETRIC_SUCCESS
            if (!ok || AppLock.biometricEnabled(a)) return then()
            AlertDialog.Builder(a)
                .setMessage(R.string.biometric_offer)
                .setPositiveButton(R.string.yes) { _, _ ->
                    runCatching { AppLock.enableBiometric(a) }.onFailure { Toast.makeText(a, it.message, Toast.LENGTH_LONG).show() }
                    then()
                }
                .setNegativeButton(R.string.no) { _, _ -> then() }
                .setCancelable(false)
                .show()
        }
    }
}
