package app.paco.parent

import android.content.BroadcastReceiver
import android.content.Context
import android.content.Intent

/** Reconnects after a restart of the phone or an app update. */
class BootReceiver : BroadcastReceiver() {
    override fun onReceive(context: Context, intent: Intent) {
        if (intent.action == Intent.ACTION_BOOT_COMPLETED || intent.action == Intent.ACTION_MY_PACKAGE_REPLACED) {
            runCatching { AlarmService.start(context) }
        }
    }
}
