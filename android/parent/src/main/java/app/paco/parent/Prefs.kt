package app.paco.parent

import android.content.Context
import android.content.SharedPreferences

/** App-private settings (no backup, see manifest). The token never leaves this file except in the auth header. */
object Prefs {
    const val SERVER = "server"
    const val APP_ID = "app_id"
    const val TOKEN = "token"
    const val FAMILY = "family"
    const val LAST_EVENT_ID = "last_event_id"
    const val PIN_SALT = "pin_salt"
    const val PIN_HASH = "pin_hash"
    const val PIN_FAILS = "pin_fails"
    const val PIN_BLOCKED_UNTIL = "pin_blocked_until"
    const val BIOMETRIC = "biometric"
    const val NOTICE = "notice"

    fun of(ctx: Context): SharedPreferences = ctx.applicationContext.getSharedPreferences("paco", Context.MODE_PRIVATE)

    fun isPaired(ctx: Context): Boolean {
        val p = of(ctx)
        return p.getString(TOKEN, null) != null && p.getString(PIN_HASH, null) != null
    }

    fun server(ctx: Context): String? = of(ctx).getString(SERVER, null)

    fun authHeader(ctx: Context): String? {
        val p = of(ctx)
        val id = p.getString(APP_ID, null) ?: return null
        val token = p.getString(TOKEN, null) ?: return null
        return "ParentApp $id:$token"
    }

    /** Forget the connection and the PIN; [notice] is shown on the pairing screen afterwards. */
    fun wipe(ctx: Context, notice: Int = R.string.wiped) {
        AppLock.disableBiometric(ctx)
        AppLock.lockNow()
        of(ctx).edit().clear().putInt(NOTICE, notice).commit()
        AlarmService.stop(ctx)
        // Also log the website out, so the next person has to log in there again.
        android.os.Handler(android.os.Looper.getMainLooper()).post {
            runCatching { android.webkit.CookieManager.getInstance().removeAllCookies(null) }
            runCatching { android.webkit.WebStorage.getInstance().deleteAllData() }
        }
    }
}
