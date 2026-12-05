package app.paco.parent

import android.app.Notification
import android.app.NotificationChannel
import android.app.NotificationManager
import android.app.PendingIntent
import android.app.Service
import android.content.Context
import android.content.Intent
import android.content.pm.ServiceInfo
import android.net.ConnectivityManager
import android.net.Network
import android.os.Build
import android.os.IBinder
import androidx.core.app.NotificationCompat
import androidx.core.app.ServiceCompat
import androidx.core.content.ContextCompat
import java.net.HttpURLConnection
import java.net.URL

/**
 * Keeps one connection to the family's PaCo server open and turns every alarm into a notification. No Google
 * services involved: the server pushes over server-sent events, this service reconnects with growing pauses.
 */
class AlarmService : Service() {
    @Volatile private var running = false
    @Volatile private var current: HttpURLConnection? = null
    private val wake = Object()
    private var worker: Thread? = null
    private var netCallback: ConnectivityManager.NetworkCallback? = null

    override fun onBind(intent: Intent?): IBinder? = null

    override fun onCreate() {
        super.onCreate()
        createChannels(this)
    }

    override fun onStartCommand(intent: Intent?, flags: Int, startId: Int): Int {
        val server = Prefs.server(this)
        if (!Prefs.isPaired(this) || server == null) {
            stopSelf()
            return START_NOT_STICKY
        }
        ServiceCompat.startForeground(
            this, ID_SERVICE, status(getString(R.string.service_offline)),
            if (Build.VERSION.SDK_INT >= 34) ServiceInfo.FOREGROUND_SERVICE_TYPE_SPECIAL_USE else 0,
        )
        if (worker == null) {
            running = true
            watchNetwork()
            worker = Thread({ loop(server) }, "paco-alarms").apply { isDaemon = true; start() }
        }
        return START_STICKY
    }

    override fun onDestroy() {
        running = false
        runCatching { current?.disconnect() }
        synchronized(wake) { wake.notifyAll() }
        netCallback?.let { runCatching { getSystemService(ConnectivityManager::class.java).unregisterNetworkCallback(it) } }
        super.onDestroy()
    }

    private fun loop(server: String) {
        var pause = 2_000L
        val host = runCatching { URL(server).host }.getOrDefault(server)
        while (running) {
            val auth = Prefs.authHeader(this) ?: break
            try {
                Api.stream(
                    server, auth, Prefs.of(this).getLong(Prefs.LAST_EVENT_ID, 0),
                    onOpen = {
                        pause = 2_000L
                        notify(ID_SERVICE, status(getString(R.string.service_text, host)))
                    },
                    onMessage = { show(it) },
                    connection = { current = it },
                )
            } catch (e: Api.HttpError) {
                if (e.code == 401 || e.code == 403) {
                    // Removed on the website (or the token is no longer valid): forget everything, ask to pair again.
                    Prefs.wipe(this, R.string.removed)
                    notify(ID_REMOVED, NotificationCompat.Builder(this, CH_INFO)
                        .setSmallIcon(R.drawable.ic_paco).setContentTitle(getString(R.string.app_name))
                        .setContentText(getString(R.string.removed)).setContentIntent(openApp(null)).setAutoCancel(true).build())
                    break
                }
            } catch (e: Exception) {
                // network trouble – try again below
            }
            if (!running) break
            notify(ID_SERVICE, status(getString(R.string.service_offline)))
            synchronized(wake) { wake.wait(pause) }
            pause = minOf(pause * 2, 300_000L)
        }
        stopSelf()
    }

    /** Wake the reconnect pause as soon as the phone has a network again. */
    private fun watchNetwork() {
        val cb = object : ConnectivityManager.NetworkCallback() {
            override fun onAvailable(network: Network) {
                synchronized(wake) { wake.notifyAll() }
            }
        }
        runCatching { getSystemService(ConnectivityManager::class.java).registerDefaultNetworkCallback(cb) }.onSuccess { netCallback = cb }
    }

    private fun show(m: Api.Message) {
        val p = Prefs.of(this)
        if (m.id <= p.getLong(Prefs.LAST_EVENT_ID, 0)) return
        p.edit().putLong(Prefs.LAST_EVENT_ID, m.id).apply()
        val important = m.priority >= 4
        val channel = if (important) CH_ALARM else CH_INFO
        // The lock screen only shows "PaCo: new alarm" – the details need the phone unlocked.
        val public = NotificationCompat.Builder(this, channel).setSmallIcon(R.drawable.ic_paco)
            .setContentTitle(getString(R.string.public_alarm)).build()
        val n = NotificationCompat.Builder(this, channel)
            .setSmallIcon(R.drawable.ic_paco)
            .setContentTitle(m.title)
            .setContentText(m.body)
            .setStyle(NotificationCompat.BigTextStyle().bigText(m.body))
            .setPriority(if (important) NotificationCompat.PRIORITY_HIGH else NotificationCompat.PRIORITY_DEFAULT)
            .setCategory(if (important) NotificationCompat.CATEGORY_ALARM else NotificationCompat.CATEGORY_STATUS)
            .setVisibility(NotificationCompat.VISIBILITY_PRIVATE)
            .setPublicVersion(public)
            .setContentIntent(openApp(m.url))
            .setAutoCancel(true)
            .build()
        notify(ID_ALARMS + (m.id % 1_000_000_000L).toInt(), n) // never collides with the fixed ids below
    }

    private fun openApp(url: String?): PendingIntent {
        val i = Intent(this, MainActivity::class.java).addFlags(Intent.FLAG_ACTIVITY_NEW_TASK or Intent.FLAG_ACTIVITY_CLEAR_TOP)
        if (url != null) i.putExtra(MainActivity.EXTRA_URL, url)
        return PendingIntent.getActivity(this, url?.hashCode() ?: 0, i, PendingIntent.FLAG_UPDATE_CURRENT or PendingIntent.FLAG_IMMUTABLE)
    }

    private fun status(text: String): Notification = NotificationCompat.Builder(this, CH_SERVICE)
        .setSmallIcon(R.drawable.ic_paco)
        .setContentTitle(getString(R.string.app_name))
        .setContentText(text)
        .setOngoing(true)
        .setPriority(NotificationCompat.PRIORITY_MIN)
        .setContentIntent(openApp(null))
        .build()

    private fun notify(id: Int, n: Notification) {
        runCatching { getSystemService(NotificationManager::class.java).notify(id, n) } // no permission → nothing to do
    }

    companion object {
        private const val CH_ALARM = "alarm"
        private const val CH_INFO = "info"
        private const val CH_SERVICE = "service"
        private const val ID_SERVICE = 1
        private const val ID_REMOVED = 2
        private const val ID_ALARMS = 1000

        fun start(ctx: Context) {
            if (Prefs.isPaired(ctx)) ContextCompat.startForegroundService(ctx, Intent(ctx, AlarmService::class.java))
        }

        fun stop(ctx: Context) {
            ctx.stopService(Intent(ctx, AlarmService::class.java))
        }

        fun createChannels(ctx: Context) {
            val nm = ctx.getSystemService(NotificationManager::class.java)
            nm.createNotificationChannel(NotificationChannel(CH_ALARM, ctx.getString(R.string.channel_alarm), NotificationManager.IMPORTANCE_HIGH).apply {
                lockscreenVisibility = Notification.VISIBILITY_PRIVATE
                enableVibration(true)
            })
            nm.createNotificationChannel(NotificationChannel(CH_INFO, ctx.getString(R.string.channel_info), NotificationManager.IMPORTANCE_DEFAULT).apply {
                lockscreenVisibility = Notification.VISIBILITY_PRIVATE
            })
            nm.createNotificationChannel(NotificationChannel(CH_SERVICE, ctx.getString(R.string.channel_service), NotificationManager.IMPORTANCE_MIN))
        }
    }
}
