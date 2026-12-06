using PaCo.Shared;
using PaCo.Shared.I18n;

namespace PaCo.Android;

/// <summary>Connection to the family's server, created once at pairing.</summary>
public sealed class DeviceSecrets
{
    public string ServerUrl { get; set; } = "";
    public Guid DeviceId { get; set; }
    public string DeviceToken { get; set; } = "";
    public string PolicyPublicKeyPem { get; set; } = "";
    public string FamilyName { get; set; } = "";
}

/// <summary>
/// Everything PaCo remembers on the phone (app-private storage – as device owner the app cannot be cleared or
/// uninstalled by the child, and backups are off). Saved atomically after every change that matters.
/// </summary>
public sealed class PhoneState
{
    public DeviceSecrets? Device { get; set; }

    /// <summary>Server data from the setup QR code until the phone is connected.</summary>
    public PendingSetup? Setup { get; set; }

    /// <summary>Last accepted signed rules (verified again on every start).</summary>
    public SignedEnvelope? Policy { get; set; }

    /// <summary>Usage per "childId|yyyy-MM-dd".</summary>
    public Dictionary<string, DayUsage> Usage { get; set; } = [];

    public Dictionary<Guid, UnlockThrottle> Throttles { get; set; } = [];

    public List<DeviceEvent> PendingEvents { get; set; } = [];

    /// <summary>Keyword alarms not yet confirmed by the server.</summary>
    public List<AlertReport> PendingAlerts { get; set; } = [];

    /// <summary>Exercise blocks not yet confirmed by the server.</summary>
    public List<PaCo.Shared.Exercises.PracticeResult> PendingPractice { get; set; } = [];

    /// <summary>Current level per "childId|topic" (adaptive exercises).</summary>
    public Dictionary<string, int> PracticeLevels { get; set; } = [];

    /// <summary>Exercises from the translated bank already used (no repeats).</summary>
    public List<string> PracticeBankUsed { get; set; } = [];

    public Dictionary<Guid, PaCo.Shared.Exercises.PracticeStreak> PracticeStreaks { get; set; } = [];

    /// <summary>Location points not yet confirmed by the server.</summary>
    public List<LocationPoint> PendingLocations { get; set; } = [];

    /// <summary>Location mode the parents chose for this phone (from the last sync).</summary>
    public LocationMode LocationMode { get; set; } = LocationMode.Off;

    public DateTimeOffset LastUtc { get; set; }

    public double ServerOffsetSeconds { get; set; }

    public DayUsage UsageFor(Guid child, DateOnly day)
    {
        var key = $"{child:N}|{FamilyClock.DayKey(day)}";
        if (!Usage.TryGetValue(key, out var u)) Usage[key] = u = new DayUsage();
        return u;
    }

    public void AddEvent(DeviceEventKind kind, LocText text, Guid? child = null) => AddEvent(kind, text.German, child, text);

    /// <summary>Untranslatable text (e.g. an exception message) – shown as is.</summary>
    public void AddEvent(DeviceEventKind kind, string message, Guid? child = null, LocText? text = null)
    {
        PendingEvents.Add(new DeviceEvent
        {
            TimeUtc = DateTimeOffset.UtcNow, Kind = kind, ChildId = child,
            Message = message, Template = text?.Template, Args = text?.Args ?? [],
        });
        if (PendingEvents.Count > 500) PendingEvents.RemoveRange(0, PendingEvents.Count - 500);
    }

    /// <summary>Queues a location point (at most two days of minutes, the oldest go first when the phone is offline long).</summary>
    public void AddLocation(LocationPoint p)
    {
        PendingLocations.Add(p);
        if (PendingLocations.Count > 3000) PendingLocations.RemoveRange(0, PendingLocations.Count - 3000);
    }

    /// <summary>Keeps today and yesterday (the server has everything older).</summary>
    public void Prune(DateOnly today)
    {
        foreach (var key in Usage.Keys.ToList())
        {
            var day = DateOnly.ParseExact(key.Split('|')[1], "yyyy-MM-dd");
            if (day < today.AddDays(-2)) Usage.Remove(key);
        }
    }

    // ---------- storage ----------

    private static string FilePath => Path.Combine(global::Android.App.Application.Context.FilesDir!.AbsolutePath, "paco-state.json");

    public static PhoneState Load()
    {
        try
        {
            if (File.Exists(FilePath)) return PaCoJson.Deserialize<PhoneState>(File.ReadAllBytes(FilePath));
        }
        catch (Exception ex)
        {
            Log.Error("Zustand lesen", ex);
        }
        return new PhoneState();
    }

    public void Save()
    {
        var tmp = FilePath + ".tmp";
        File.WriteAllBytes(tmp, PaCoJson.SerializeToUtf8(this));
        File.Move(tmp, FilePath, overwrite: true);
    }
}
