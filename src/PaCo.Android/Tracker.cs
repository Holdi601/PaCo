using Android.Content;
using Android.Locations;
using Android.OS;
using Android.Runtime;
using PaCo.Shared;

namespace PaCo.Android;

/// <summary>
/// The phone's position for the parents: in mode "Dauerhaft" one point every minute (GPS, Wi-Fi and mobile network
/// via the system's location service), with "Jetzt orten" a fresh fix as soon as possible. Points are queued in
/// <see cref="PhoneState.PendingLocations"/> and go to the server with the next sync.
/// </summary>
internal sealed class Tracker : Java.Lang.Object, ILocationListener
{
    private static Tracker? _instance;
    public static Tracker Instance => _instance ??= new Tracker();

    private static readonly TimeSpan Interval = TimeSpan.FromMinutes(1);
    private readonly object _gate = new();
    private Location? _best;
    private bool _listening;
    private DateTimeOffset _lastRecorded;
    private DateTimeOffset _locateUntil;
    private DateTimeOffset _lastError;

    private static Context Ctx => global::Android.App.Application.Context;

    private static LocationManager Lm => (LocationManager)Ctx.GetSystemService(Context.LocationService)!;

    /// <summary>The mode the parents set for this phone (from the last sync) and whether they pressed "Jetzt orten".</summary>
    public void Apply(LocationMode mode, bool locateNow)
    {
        var g = Guard.Instance;
        lock (g.Gate)
        {
            if (g.State.LocationMode != mode) { g.State.LocationMode = mode; g.MarkDirty(); }
        }
        lock (_gate)
        {
            // The server repeats "Jetzt orten" until a newer point arrives – start only one search at a time.
            if (locateNow && mode != LocationMode.Off && DateTimeOffset.UtcNow > _locateUntil && DateTimeOffset.UtcNow - _lastRecorded > TimeSpan.FromSeconds(20))
            {
                if (Fresh() is { } fix) Record(fix);
                else _locateUntil = DateTimeOffset.UtcNow.AddMinutes(2);
            }
        }
        Update(mode);
    }

    /// <summary>Called every few seconds by the guard: records the minute's point, ends a "Jetzt orten" search.</summary>
    public void Tick()
    {
        var mode = Guard.Instance.State.LocationMode;
        lock (_gate)
        {
            var now = DateTimeOffset.UtcNow;
            if (mode == LocationMode.Continuous && now - _lastRecorded >= Interval - TimeSpan.FromSeconds(3))
            {
                if ((Fresh() ?? LastKnown()) is { } fix) Record(fix);
                else NoFix();
                _lastRecorded = now; // also after a failed attempt: next try in a minute
            }
            if (_locateUntil != default && now > _locateUntil)
            {
                // No fresh fix within two minutes: the last known position is better than nothing.
                _locateUntil = default;
                if (LastKnown() is { } fix) Record(fix); else NoFix();
            }
        }
        Update(mode);
    }

    private void Update(LocationMode mode)
    {
        bool want;
        lock (_gate) want = mode == LocationMode.Continuous || _locateUntil != default;
        if (want == _listening) return;
        if (want) Start(); else Stop();
    }

    private void Start()
    {
        try
        {
            var lm = Lm;
            if (Build.VERSION.SdkInt >= BuildVersionCodes.S && lm.HasProvider(LocationManager.FusedProvider))
            {
                var req = new LocationRequest.Builder((long)Interval.TotalMilliseconds)
                    .SetQuality((int)LocationRequestQuality.HighAccuracy)
                    .SetMinUpdateIntervalMillis(20_000)
                    .Build();
                lm.RequestLocationUpdates(LocationManager.FusedProvider, req, Ctx.MainExecutor!, this);
            }
            else
            {
                foreach (var p in new[] { LocationManager.GpsProvider, LocationManager.NetworkProvider })
                    if (lm.IsProviderEnabled(p)) lm.RequestLocationUpdates(p, (long)Interval.TotalMilliseconds, 0f, this, Looper.MainLooper);
            }
            _listening = true;
        }
        catch (Exception ex) when (ex is Java.Lang.SecurityException or Java.Lang.IllegalArgumentException)
        {
            Log.Warn($"Standort: {ex.Message}");
        }
    }

    private void Stop()
    {
        try { Lm.RemoveUpdates(this); } catch (Exception ex) { Log.Warn($"Standort beenden: {ex.Message}"); }
        _listening = false;
    }

    public void OnLocationChanged(Location location)
    {
        lock (_gate)
        {
            if (_best is null || location.Time >= _best.Time || (location.HasAccuracy && location.Accuracy < _best.Accuracy)) _best = location;
            if (_locateUntil != default)
            {
                // "Jetzt orten": the first fresh fix goes to the parents right away.
                _locateUntil = default;
                Record(location);
                GuardService.SyncSoon();
            }
        }
    }

    public void OnProviderDisabled(string provider) { }

    public void OnProviderEnabled(string provider) { }

    public void OnStatusChanged(string? provider, [GeneratedEnum] Availability status, Bundle? extras) { }

    /// <summary>A fix not older than 90 seconds.</summary>
    private Location? Fresh() =>
        _best is { } b && Java.Lang.JavaSystem.CurrentTimeMillis() - b.Time < 90_000 ? b : null;

    private static Location? LastKnown()
    {
        Location? newest = null;
        try
        {
            foreach (var p in Lm.GetProviders(true))
                if (Lm.GetLastKnownLocation(p) is { } l && (newest is null || l.Time > newest.Time)) newest = l;
        }
        catch (Java.Lang.SecurityException) { }
        // Older than 30 minutes is no longer "where the child is".
        return newest is not null && Java.Lang.JavaSystem.CurrentTimeMillis() - newest.Time < 30 * 60_000 ? newest : null;
    }

    private void Record(Location l)
    {
        var g = Guard.Instance;
        _lastRecorded = DateTimeOffset.UtcNow;
        lock (g.Gate)
        {
            g.State.AddLocation(new LocationPoint
            {
                TimeUtc = DateTimeOffset.FromUnixTimeMilliseconds(l.Time),
                Latitude = l.Latitude, Longitude = l.Longitude,
                AccuracyMeters = l.HasAccuracy ? Math.Round(l.Accuracy, 1) : null,
                Source = l.Provider switch { "gps" => "Satellite", "network" => "Network", _ => "Fused" },
            });
            g.MarkDirty();
        }
    }

    /// <summary>No position at all (location switched off, indoors without network …) – told to the parents every 15 minutes at most.</summary>
    private void NoFix()
    {
        if (DateTimeOffset.UtcNow - _lastError < TimeSpan.FromMinutes(15)) return;
        _lastError = DateTimeOffset.UtcNow;
        var g = Guard.Instance;
        lock (g.Gate)
        {
            g.State.AddLocation(new LocationPoint { TimeUtc = DateTimeOffset.UtcNow, Error = "Kein Standort verfügbar (kein GPS-Empfang und kein Netz?)" });
            g.MarkDirty();
        }
    }
}
