using Android.App;
using Android.Content;
using Android.Content.PM;
using Android.OS;
using PaCo.Shared;
using PaCo.Shared.I18n;
using SyncRequest = PaCo.Shared.SyncRequest;

namespace PaCo.Android;

/// <summary>
/// Always running (foreground service, restarted after boot/update): counts time every 5 seconds and syncs with the
/// server every 30 seconds. As device owner the child cannot stop it.
/// </summary>
[Service(Name = "app.paco.child.GuardService", Exported = false, ForegroundServiceType = ForegroundService.TypeSpecialUse)]
public sealed class GuardService : Service
{
    private const int NotificationId = 1;
    private const string Channel = "guard";
    private CancellationTokenSource? _cts;
    private PackageReceiver? _packages;
    private static readonly SemaphoreSlim WakeSync = new(0);

    /// <summary>Sync now instead of waiting up to 30 seconds (new app, "Jetzt orten" answered).</summary>
    public static void SyncSoon()
    {
        if (WakeSync.CurrentCount == 0) WakeSync.Release();
    }

    private sealed class PackageReceiver : BroadcastReceiver
    {
        public override void OnReceive(Context? context, Intent? intent)
        {
            if (context is null || intent?.GetBooleanExtra(Intent.ExtraReplacing, false) == true) return;
            Guard.Instance.AppsChanged();
            _ = Task.Run(() =>
            {
                try { Guard.Instance.Tick(context, 0); } catch (Exception ex) { Log.Error("Tick nach Installation", ex); }
                SyncSoon();
            });
        }
    }

    public static void Start(Context ctx)
    {
        var i = new Intent(ctx, typeof(GuardService));
        if (Build.VERSION.SdkInt >= BuildVersionCodes.O) ctx.StartForegroundService(i); else ctx.StartService(i);
    }

    public override IBinder? OnBind(Intent? intent) => null;

    public override StartCommandResult OnStartCommand(Intent? intent, StartCommandFlags flags, int startId)
    {
        var nm = (NotificationManager)GetSystemService(NotificationService)!;
        nm.CreateNotificationChannel(new NotificationChannel(Channel, L.T("PaCo läuft"), NotificationImportance.Min));
        var n = new Notification.Builder(this, Channel)
            .SetSmallIcon(Resource.Drawable.ic_paco)
            .SetContentTitle("PaCo")
            .SetContentText(L.T("PaCo schützt dieses Handy."))
            .SetOngoing(true)
            .SetContentIntent(PendingIntent.GetActivity(this, 0, new Intent(this, typeof(MainActivity)), PendingIntentFlags.Immutable))
            .Build();
        if (Build.VERSION.SdkInt >= BuildVersionCodes.UpsideDownCake) StartForeground(NotificationId, n, ForegroundService.TypeSpecialUse);
        else StartForeground(NotificationId, n);

        if (_cts is null)
        {
            _cts = new CancellationTokenSource();
            var ct = _cts.Token;
            _ = Task.Run(() => TickLoopAsync(ct));
            _ = Task.Run(() => SyncLoopAsync(ct));
            // A new app: pause it at once (until the parents allow it) and tell the server right away.
            var filter = new IntentFilter(Intent.ActionPackageAdded);
            filter.AddDataScheme("package");
            RegisterReceiver(_packages = new PackageReceiver(), filter);
        }
        return StartCommandResult.Sticky;
    }

    public override void OnDestroy()
    {
        if (_packages is not null) { UnregisterReceiver(_packages); _packages = null; }
        _cts?.Cancel();
        _cts = null;
        base.OnDestroy();
    }

    private async Task TickLoopAsync(CancellationToken ct)
    {
        var last = SystemClock.ElapsedRealtime();
        while (!ct.IsCancellationRequested)
        {
            try
            {
                var now = SystemClock.ElapsedRealtime();
                // Cap one step: after deep sleep the screen was off anyway.
                Guard.Instance.Tick(this, Math.Min(15, (now - last) / 1000.0));
                last = now;
                Tracker.Instance.Tick();
            }
            catch (Exception ex) { Log.Error("Tick", ex); }
            await Task.Delay(5000, ct).ContinueWith(_ => { });
        }
    }

    private async Task SyncLoopAsync(CancellationToken ct)
    {
        var pause = TimeSpan.FromSeconds(30);
        while (!ct.IsCancellationRequested)
        {
            try
            {
                if (Guard.Instance.State.Device is null && await Provisioning.TryAutoPairAsync(this, ct)) Log.Info("Automatisch mit dem Server verbunden (QR-Code)");
                await Syncer.SyncOnceAsync(this, ct);
                pause = TimeSpan.FromSeconds(30);
            }
            catch (ServerException ex) when (ex.Status == System.Net.HttpStatusCode.Unauthorized)
            {
                Log.Error("Server lehnt das Handy ab (401) – auf der Website gelöscht? Letzte Regeln bleiben aktiv.");
                pause = TimeSpan.FromMinutes(5);
            }
            catch (Exception ex) when (!ct.IsCancellationRequested)
            {
                Log.Warn($"Sync: {ex.Message}");
                pause = TimeSpan.FromSeconds(Math.Min(300, pause.TotalSeconds * 2));
            }
            await WakeSync.WaitAsync(pause, ct).ContinueWith(_ => { });
        }
    }
}

/// <summary>Exchanges usage and events for fresh signed rules – the phone version of the PC's sync.</summary>
internal static class Syncer
{
    private static DateTimeOffset _lastTimeWarning;
    private static string? _appsSent;

    public static async Task SyncOnceAsync(Context ctx, CancellationToken ct)
    {
        var g = Guard.Instance;
        if (g.State.Device is not { } dev) return;

        // Apps with an icon (for the parents' choice) – only sent when the list changed.
        var apps = Owner.LaunchableApps().OrderBy(a => a.Key, StringComparer.Ordinal)
            .Select(a => new InstalledApp { Process = a.Key, Name = a.Value, Description = a.Value }).ToList();
        var appsKey = PaCoJson.Serialize(apps);
        var sendApps = appsKey != _appsSent;

        SyncRequest req;
        lock (g.Gate)
        {
            var now = g.Now();
            var tz = FamilyClock.Resolve(g.Policy?.TimeZoneId ?? "Europe/Berlin");
            var today = FamilyClock.Day(now, tz);
            var usage = new List<UsageReport>();
            foreach (var (key, u) in g.State.Usage)
            {
                var parts = key.Split('|');
                var day = DateOnly.ParseExact(parts[1], "yyyy-MM-dd");
                if (day < today.AddDays(-1)) continue;
                usage.Add(new UsageReport
                {
                    ChildId = Guid.ParseExact(parts[0], "N"), Day = day, RegularSeconds = u.RegularSeconds,
                    GrantSeconds = new Dictionary<Guid, long>(u.GrantSeconds),
                    Codes = u.Codes.Select(c => new RedeemedCode { Nonce = c.Nonce, Minutes = c.Minutes, ConsumedSeconds = c.ConsumedSeconds, RedeemedUtc = c.RedeemedUtc }).ToList(),
                    Apps = u.Apps.ToDictionary(a => a.Key, a => new AppUsage { DisplayName = a.Value.DisplayName, Seconds = a.Value.Seconds }),
                    Groups = new Dictionary<Guid, long>(u.Groups),
                    Sites = new Dictionary<string, long>(u.Sites),
                    TasksDone = u.TasksDone.Count == 0 ? null : u.TasksDone.ToList(),
                });
            }
            var live = g.Live(ctx);
            req = new SyncRequest
            {
                TimeNonce = Convert.ToBase64String(System.Security.Cryptography.RandomNumberGenerator.GetBytes(24)),
                ClientVersion = Api.Version,
                OsVersion = Api.OsVersion,
                ClientUtcNow = DateTimeOffset.UtcNow,
                Accounts = [PhoneAccount()],
                ActiveChildren = live is { Active: true } ? [live.ChildId] : [],
                LockedChildren = live is { LockShown: true } ? [live.ChildId] : [],
                Live = live is null ? [] : [live],
                Usage = usage,
                Events = g.State.PendingEvents.Take(200).ToList(),
                InstalledApps = sendApps ? apps : null,
                Locations = g.State.PendingLocations.Take(200).ToList(),
                Alerts = g.State.PendingAlerts.Take(100).ToList(),
                PracticeResults = g.State.PendingPractice.Take(50).ToList(),
                Battery = Battery(ctx),
            };
        }

        using var api = new Api(dev.ServerUrl, dev);
        var sentAt = SystemClock.ElapsedRealtime();
        var resp = await api.SyncAsync(req, ct);
        var receivedAt = SystemClock.ElapsedRealtime();

        try
        {
            if (g.Accept(resp.Policy, dev)) Log.Info("Neue Regeln übernommen");
        }
        catch (PolicySignatureException ex)
        {
            lock (g.Gate) g.State.AddEvent(DeviceEventKind.PolicyRejected, ex.Message);
            Log.Error("Regeln abgelehnt", ex);
        }
        catch (Exception ex) when (ex is System.Text.Json.JsonException or NotSupportedException)
        {
            lock (g.Gate) g.State.AddEvent(DeviceEventKind.PolicyRejected, LocText.Of("Neue Regeln konnten nicht gelesen werden – die bisherigen bleiben aktiv, bis PaCo aktualisiert ist."));
            Log.Error("Regeln nicht lesbar", ex);
        }

        if (resp.SendDiagnostics) await api.UploadDiagnosticsAsync(Log.Recent(), ct);
        Tracker.Instance.Apply(resp.LocationMode, resp.LocateNow);

        lock (g.Gate)
        {
            var sent = req.Events.Select(e => e.Id).ToHashSet();
            g.State.PendingEvents.RemoveAll(e => sent.Contains(e.Id));
            var sentLocations = req.Locations.Select(l => l.Id).ToHashSet();
            g.State.PendingLocations.RemoveAll(l => sentLocations.Contains(l.Id));
            var sentAlerts = req.Alerts.Select(a => a.Id).ToHashSet();
            g.State.PendingAlerts.RemoveAll(a => sentAlerts.Contains(a.Id));
            var sentPractice = req.PracticeResults.Select(p => p.Id).ToHashSet();
            g.State.PendingPractice.RemoveAll(p => sentPractice.Contains(p.Id));
            if (sendApps) _appsSent = appsKey;
            if (VerifiedServerTime(g, dev, resp, req.TimeNonce!) is { } serverUtc)
                g.ConfirmServerTime(serverUtc + TimeSpan.FromMilliseconds((receivedAt - sentAt) / 2.0));
            g.State.Prune(FamilyClock.Day(g.Now(), FamilyClock.Resolve(g.Policy?.TimeZoneId ?? "Europe/Berlin")));
            g.MarkDirty();
        }
        g.SaveIfNeeded();
    }

    /// <summary>Charge level for the parents' device card.</summary>
    private static PaCo.Shared.BatteryStatus? Battery(Context ctx)
    {
        var bm = (BatteryManager?)ctx.GetSystemService(Context.BatteryService);
        if (bm is null) return null;
        var percent = bm.GetIntProperty((int)BatteryProperty.Capacity);
        return percent is < 0 or > 100 ? null : new PaCo.Shared.BatteryStatus { Percent = percent, Charging = bm.IsCharging };
    }

    /// <summary>The phone's single "account" the parents map to a child on the website.</summary>
    public static WindowsAccount PhoneAccount() => new()
    {
        Sid = Guard.PhoneSid,
        UserName = $"{Build.Manufacturer} {Build.Model}".Trim(),
        FullName = L.T("Handy"),
    };

    /// <summary>Server time only counts when signed with the pinned key, for this device and this request's nonce.</summary>
    private static DateTimeOffset? VerifiedServerTime(Guard g, DeviceSecrets dev, SyncResponse resp, string nonce)
    {
        try
        {
            if (resp.SignedTime is null) throw new PolicySignatureException("Serverzeit ohne Signatur.");
            var t = PolicySigning.Verify<ServerTime>(resp.SignedTime, dev.PolicyPublicKeyPem);
            SignedKinds.Expect(t.Kind, SignedKinds.Time);
            if (t.DeviceId != dev.DeviceId || t.Nonce != nonce) throw new PolicySignatureException("Serverzeit gehört nicht zu dieser Anfrage.");
            return t.ServerUtc;
        }
        catch (PolicySignatureException ex)
        {
            Log.Warn($"Serverzeit verworfen: {ex.Message}");
            if (DateTimeOffset.UtcNow - _lastTimeWarning > TimeSpan.FromHours(1))
            {
                _lastTimeWarning = DateTimeOffset.UtcNow;
                g.State.AddEvent(DeviceEventKind.ClockTampering, LocText.Of("Eine Uhrzeit vom Server war nicht echt und wurde ignoriert – vielleicht wollte jemand PaCo täuschen. PaCo rechnet mit der eigenen Uhr weiter."));
            }
            return null;
        }
    }
}
