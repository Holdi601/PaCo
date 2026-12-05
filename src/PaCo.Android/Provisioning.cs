using Android.App;
using Android.App.Admin;
using Android.Content;
using Android.OS;
using PaCo.Shared;

namespace PaCo.Android;

/// <summary>
/// Setup by QR code after a factory reset (Android "fully managed device" provisioning). The setup wizard downloads
/// PaCo from the family's server, asks which mode PaCo wants (always: fully managed) and hands over the extras from
/// the QR code: server address, one-time pairing code and – if the parents chose one – the child.
/// </summary>
[Activity(Name = "app.paco.child.ProvisioningModeActivity", Exported = true, Permission = "android.permission.BIND_DEVICE_ADMIN",
    Theme = "@android:style/Theme.DeviceDefault.Light.NoActionBar")]
[IntentFilter(["android.app.action.GET_PROVISIONING_MODE"], Categories = [Intent.CategoryDefault])]
public sealed class ProvisioningModeActivity : Activity
{
    protected override void OnCreate(Bundle? savedInstanceState)
    {
        base.OnCreate(savedInstanceState);
        Provisioning.RememberExtras(Intent);
        var result = new Intent();
        result.PutExtra(DevicePolicyManager.ExtraProvisioningMode, 1 /* DevicePolicyManager.PROVISIONING_MODE_FULLY_MANAGED_DEVICE */);
        SetResult(Result.Ok, result);
        Finish();
    }
}

/// <summary>Last step of the setup wizard (and "provisioning successful" on older Android): protections on, PaCo starts.</summary>
[Activity(Name = "app.paco.child.PolicyComplianceActivity", Exported = true, Permission = "android.permission.BIND_DEVICE_ADMIN",
    Theme = "@android:style/Theme.DeviceDefault.Light.NoActionBar")]
[IntentFilter(["android.app.action.ADMIN_POLICY_COMPLIANCE", "android.app.action.PROVISIONING_SUCCESSFUL"], Categories = [Intent.CategoryDefault])]
public sealed class PolicyComplianceActivity : Activity
{
    protected override void OnCreate(Bundle? savedInstanceState)
    {
        base.OnCreate(savedInstanceState);
        Provisioning.RememberExtras(Intent);
        Owner.ApplyProtections();
        GuardService.Start(this);
        SetResult(Result.Ok);
        if (Intent?.Action == "android.app.action.PROVISIONING_SUCCESSFUL")
            StartActivity(new Intent(this, typeof(MainActivity)).AddFlags(ActivityFlags.NewTask));
        Finish();
    }
}

internal static class Provisioning
{
    /// <summary>Keeps server, code and child from the setup QR code until PaCo has connected (see <see cref="TryAutoPairAsync"/>).</summary>
    public static void RememberExtras(Intent? intent)
    {
        var extras = intent?.GetParcelableExtra(DevicePolicyManager.ExtraProvisioningAdminExtrasBundle) as PersistableBundle;
        var server = extras?.GetString("server");
        var code = extras?.GetString("code");
        if (string.IsNullOrWhiteSpace(server) || string.IsNullOrWhiteSpace(code)) return;
        var g = Guard.Instance;
        lock (g.Gate)
        {
            if (g.State.Device is not null) return;
            g.State.Setup = new PendingSetup
            {
                ServerUrl = server.Trim().TrimEnd('/'), Code = code.Trim(),
                ChildId = Guid.TryParse(extras!.GetString("child"), out var c) ? c : null,
            };
        }
        g.SaveIfNeeded(force: true);
        Log.Info("Einrichtung per QR-Code: Serverdaten übernommen");
    }

    /// <summary>
    /// Connects with the server from the setup QR code without anyone typing – as soon as the phone has internet.
    /// With a child chosen on the website the phone is assigned to it right away; otherwise PaCo asks on screen.
    /// </summary>
    public static async Task<bool> TryAutoPairAsync(Context ctx, CancellationToken ct)
    {
        var g = Guard.Instance;
        PendingSetup? setup;
        lock (g.Gate) setup = g.State.Device is null ? g.State.Setup : null;
        if (setup is null || setup.ChildId is null || !Api.ServerUrlAllowed(setup.ServerUrl)) return false;
        var resp = await PairAsync(setup.ServerUrl, setup.Code, ct);
        var dev = g.State.Device!;
        using var api = new Api(dev.ServerUrl, dev);
        // The child may have been deleted meanwhile – then the parents pick it on the website ("Wem gehört dieses Handy?").
        if (resp.Children.Any(c => c.Id == setup.ChildId))
            await api.AssignAsync(new AssignRequest { Assignments = [new AccountAssignment { Sid = Guard.PhoneSid, ChildId = setup.ChildId }] }, ct);
        return true;
    }

    /// <summary>Pairs this phone with the family's server (one-time code) and stores the connection.</summary>
    public static async Task<PairResponse> PairAsync(string url, string code, CancellationToken ct)
    {
        using var api = new Api(url);
        var resp = await api.PairAsync(new PairRequest
        {
            PairingCode = code, MachineName = $"{Build.Manufacturer} {Build.Model}".Trim(),
            OsVersion = Api.OsVersion, ClientVersion = Api.Version, Accounts = [Syncer.PhoneAccount()],
        }, ct);
        var g = Guard.Instance;
        lock (g.Gate)
        {
            g.State.Device = new DeviceSecrets
            {
                ServerUrl = url, DeviceId = resp.DeviceId, DeviceToken = resp.DeviceToken,
                PolicyPublicKeyPem = resp.PolicyPublicKeyPem, FamilyName = resp.FamilyName,
            };
            g.State.Setup = null;
        }
        g.SaveIfNeeded(force: true);
        return resp;
    }
}

/// <summary>Server data from the setup QR code, kept until the phone is connected.</summary>
public sealed class PendingSetup
{
    public string ServerUrl { get; set; } = "";
    public string Code { get; set; } = "";
    public Guid? ChildId { get; set; }

    /// <summary>Came from the USB setup script (not from the setup wizard's QR code).</summary>
    public bool FromUsb { get; set; }
}
