package app.paco.parent

import android.annotation.SuppressLint
import android.content.Intent
import android.net.Uri
import android.os.Bundle
import android.os.Handler
import android.os.Looper
import android.os.PowerManager
import android.provider.Settings
import android.view.View
import android.print.PrintManager
import android.webkit.CookieManager
import android.webkit.JavascriptInterface
import android.webkit.WebResourceRequest
import android.webkit.WebView
import android.webkit.WebViewClient
import androidx.activity.OnBackPressedCallback
import androidx.appcompat.app.AlertDialog
import androidx.appcompat.app.AppCompatActivity
import androidx.biometric.BiometricPrompt
import androidx.core.content.ContextCompat

/**
 * Lock screen (app PIN / strong biometrics) in front of the PaCo website. The website still needs its own login;
 * the app lock makes sure a child who knows the phone's unlock code cannot simply open an already logged-in session.
 */
class MainActivity : AppCompatActivity() {
    private var web: WebView? = null
    private var pendingUrl: String? = null
    private val handler = Handler(Looper.getMainLooper())
    private var showingWeb = false

    override fun onCreate(savedInstanceState: Bundle?) {
        super.onCreate(savedInstanceState)
        secure()
        if (!Prefs.isPaired(this)) {
            startActivity(Intent(this, PairActivity::class.java))
            finish()
            return
        }
        pendingUrl = intent?.getStringExtra(EXTRA_URL)
        AlarmService.createChannels(this)
        AlarmService.start(this)
        onBackPressedDispatcher.addCallback(this, object : OnBackPressedCallback(true) {
            override fun handleOnBackPressed() {
                val w = web
                if (showingWeb && w != null && w.canGoBack()) w.goBack()
                else {
                    isEnabled = false
                    onBackPressedDispatcher.onBackPressed()
                    isEnabled = true
                }
            }
        })
        if (intent?.getBooleanExtra(EXTRA_FIRST_RUN, false) == true) askBatteryOnce()
    }

    override fun onNewIntent(intent: Intent) {
        super.onNewIntent(intent)
        intent.getStringExtra(EXTRA_URL)?.let { pendingUrl = it }
    }

    override fun onResume() {
        super.onResume()
        if (!Prefs.isPaired(this)) {
            startActivity(Intent(this, PairActivity::class.java))
            finish()
            return
        }
        AppLock.onForeground()
        if (AppLock.isUnlocked()) showWeb() else showLock()
    }

    override fun onStop() {
        super.onStop()
        AppLock.onBackground()
    }

    // ---------- Lock ----------

    private fun showLock() {
        showingWeb = false
        handler.removeCallbacksAndMessages(null)
        val (root, col) = column()
        col.addView(heading(getString(R.string.locked_title)))
        val pin = field(getString(R.string.enter_pin), pin = true)
        val status = label()
        col.addView(pin)
        val unlock = button(getString(R.string.unlock)) {}
        fun countdown() {
            val s = AppLock.waitSeconds(this)
            unlock.isEnabled = s == 0L
            pin.isEnabled = s == 0L
            if (s > 0) {
                status.text = getString(R.string.wait_seconds, s)
                handler.postDelayed({ countdown() }, 1000)
            }
        }
        unlock.setOnClickListener {
            when (val r = AppLock.checkPin(this, pin.text.toString())) {
                AppLock.PinResult.Ok -> afterPinUnlock()
                is AppLock.PinResult.Wrong -> { pin.setText(""); status.text = resources.getQuantityString(R.plurals.wrong_pin, r.left, r.left) }
                is AppLock.PinResult.Wait -> { pin.setText(""); countdown() }
                AppLock.PinResult.Wiped -> { clearWebData(); startActivity(Intent(this, PairActivity::class.java)); finish() }
            }
        }
        col.addView(unlock)
        if (AppLock.biometricEnabled(this)) col.addView(button(getString(R.string.use_fingerprint)) { askBiometric(status) })
        col.addView(status)
        setContentView(root)
        countdown()
        if (AppLock.biometricEnabled(this) && AppLock.waitSeconds(this) == 0L) askBiometric(status)
    }

    private fun askBiometric(status: android.widget.TextView) {
        val cipher = AppLock.biometricCipher(this)
        if (cipher == null) {
            // A new fingerprint/face was enrolled (or the key is gone): only the app PIN helps now.
            status.text = getString(R.string.biometric_changed)
            return
        }
        val prompt = BiometricPrompt(this, ContextCompat.getMainExecutor(this), object : BiometricPrompt.AuthenticationCallback() {
            override fun onAuthenticationSucceeded(result: BiometricPrompt.AuthenticationResult) {
                // Using the key proves the Keystore itself saw a strong biometric match.
                val ok = runCatching { result.cryptoObject?.cipher?.doFinal(byteArrayOf(1)) != null }.getOrDefault(false)
                if (ok) {
                    AppLock.markUnlocked()
                    showWeb()
                }
            }
        })
        val info = BiometricPrompt.PromptInfo.Builder()
            .setTitle(getString(R.string.biometric_title))
            .setNegativeButtonText(getString(R.string.biometric_cancel))
            .setAllowedAuthenticators(androidx.biometric.BiometricManager.Authenticators.BIOMETRIC_STRONG)
            .build()
        prompt.authenticate(info, BiometricPrompt.CryptoObject(cipher))
    }

    private fun afterPinUnlock() {
        if (AppLock.biometricEnabled(this) || Prefs.of(this).getBoolean(BIO_ASKED, false)) return showWeb()
        Prefs.of(this).edit().putBoolean(BIO_ASKED, true).apply()
        PairActivity.offerBiometric(this) { showWeb() }
    }

    // ---------- Website ----------

    @SuppressLint("SetJavaScriptEnabled")
    private fun showWeb() {
        handler.removeCallbacksAndMessages(null)
        val server = Prefs.server(this) ?: return
        val origin = Uri.parse(server)
        val w = web ?: WebView(this).also { w ->
            w.settings.javaScriptEnabled = true
            w.settings.domStorageEnabled = true
            w.settings.allowFileAccess = false
            w.settings.allowContentAccess = false
            w.settings.setSupportMultipleWindows(false)
            w.webViewClient = object : WebViewClient() {
                override fun shouldOverrideUrlLoading(view: WebView, request: WebResourceRequest): Boolean {
                    val u = request.url
                    if (sameOrigin(u, origin)) return false
                    // Everything outside the family's own server opens in the normal browser.
                    runCatching { startActivity(Intent(Intent.ACTION_VIEW, u)) }
                    return true
                }
            }
            // "Drucken" on the website (e.g. a task's code to hang up): WebView has no window.print().
            w.addJavascriptInterface(PrintBridge(), "PaCoApp")
            web = w
            w.loadUrl(server)
        }
        pendingUrl?.let { url ->
            pendingUrl = null
            if (sameOrigin(Uri.parse(url), origin)) w.loadUrl(url)
        }
        if (!showingWeb) {
            (w.parent as? android.view.ViewGroup)?.removeView(w)
            setContentView(w)
            showingWeb = true
        }
        w.visibility = View.VISIBLE
    }

    /** Only pages of the family's own server are ever loaded here (others open in the browser). */
    private inner class PrintBridge {
        @JavascriptInterface
        fun print() {
            runOnUiThread {
                val w = web ?: return@runOnUiThread
                val pm = getSystemService(PrintManager::class.java) ?: return@runOnUiThread
                pm.print("PaCo", w.createPrintDocumentAdapter("PaCo"), null)
            }
        }
    }

    private fun sameOrigin(u: Uri, origin: Uri) =
        u.scheme == origin.scheme && u.host.equals(origin.host, ignoreCase = true) && u.port == origin.port

    private fun clearWebData() {
        runCatching { CookieManager.getInstance().removeAllCookies(null) }
        runCatching { android.webkit.WebStorage.getInstance().deleteAllData() }
        web?.let { runCatching { it.clearCache(true); it.clearHistory() } }
        web = null
    }

    @SuppressLint("BatteryLife")
    private fun askBatteryOnce() {
        val pm = getSystemService(PowerManager::class.java)
        if (pm.isIgnoringBatteryOptimizations(packageName)) return
        AlertDialog.Builder(this)
            .setMessage(R.string.battery_hint)
            .setPositiveButton(R.string.open_settings) { _, _ ->
                runCatching {
                    startActivity(Intent(Settings.ACTION_REQUEST_IGNORE_BATTERY_OPTIMIZATIONS, Uri.parse("package:$packageName")))
                }
            }
            .setNegativeButton(R.string.no, null)
            .show()
    }

    companion object {
        const val EXTRA_URL = "url"
        const val EXTRA_FIRST_RUN = "first_run"
        private const val BIO_ASKED = "bio_asked"
    }
}
