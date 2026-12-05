using Android.App;
using Android.App.Admin;
using Android.Content;

namespace PaCo.Android;

/// <summary>The device-owner component ("dpm set-device-owner app.paco.child/.AdminReceiver").</summary>
[BroadcastReceiver(Name = "app.paco.child.AdminReceiver", Permission = "android.permission.BIND_DEVICE_ADMIN", Exported = true)]
[MetaData("android.app.device_admin", Resource = "@xml/device_admin")]
[IntentFilter(["android.app.action.DEVICE_ADMIN_ENABLED", "android.app.action.PROFILE_PROVISIONING_COMPLETE"])]
public sealed class AdminReceiver : DeviceAdminReceiver
{
    public override void OnEnabled(Context context, Intent intent)
    {
        Log.Info("PaCo ist Geräteadministrator");
        Owner.ApplyProtections();
        GuardService.Start(context);
        // USB setup: straight on to connecting with the server (the script cannot do it – USB debugging ends now).
        if (Guard.Instance.State is { Device: null, Setup.FromUsb: true })
            context.StartActivity(new Intent(context, typeof(MainActivity)).AddFlags(ActivityFlags.NewTask));
    }

    public override void OnProfileProvisioningComplete(Context context, Intent intent)
    {
        Provisioning.RememberExtras(intent);
        Owner.ApplyProtections();
        context.StartActivity(new Intent(context, typeof(MainActivity)).AddFlags(ActivityFlags.NewTask));
    }
}

/// <summary>Starts the guard after a restart of the phone or an update of PaCo.</summary>
[BroadcastReceiver(Name = "app.paco.child.BootReceiver", Exported = true, DirectBootAware = false)]
[IntentFilter([Intent.ActionBootCompleted, Intent.ActionMyPackageReplaced])]
public sealed class BootReceiver : BroadcastReceiver
{
    public override void OnReceive(Context? context, Intent? intent)
    {
        if (context is null) return;
        Owner.ApplyProtections();
        GuardService.Start(context);
    }
}
