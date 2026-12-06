using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Identity;
using PaCo.Shared;

namespace PaCo.Server.Data;

/// <summary>Marks rows that belong to exactly one family. A global query filter isolates them per family.</summary>
public interface IFamilyScoped
{
    Guid FamilyId { get; set; }
}

public sealed class Family
{
    public Guid Id { get; set; } = Guid.NewGuid();

    [MaxLength(100)]
    public string Name { get; set; } = "";

    [MaxLength(64)]
    public string TimeZoneId { get; set; } = "Europe/Berlin";

    /// <summary>HMAC key for offline unlock codes (shared with the family's devices at pairing).</summary>
    public byte[] UnlockKey { get; set; } = [];

    /// <summary>Secret ntfy topic for push notifications (random, unguessable; can be rotated).</summary>
    [MaxLength(64)]
    public string? NtfyTopic { get; set; }

    public DateTimeOffset CreatedUtc { get; set; } = DateTimeOffset.UtcNow;

    /// <summary>Push messages the parents switched off (comma-separated <see cref="Services.PushKinds"/> ids; empty = all on).</summary>
    [MaxLength(200)]
    public string? PushOff { get; set; }

    /// <summary>Whether the parents want push messages of this kind (<see cref="Services.PushKinds"/>).</summary>
    public bool Pushes(string kind) => PushOff is null || !PushOff.Split(',').Contains(kind);

    /// <summary>JSON <see cref="DataRetention"/>: how long the children's data is kept (empty = defaults).</summary>
    public string? RetentionJson { get; set; }

    public DataRetention GetRetention() =>
        (string.IsNullOrEmpty(RetentionJson) ? new DataRetention() : PaCoJson.Deserialize<DataRetention>(RetentionJson)).Normalized();

    public void SetRetention(DataRetention r) => RetentionJson = PaCoJson.Serialize(r.Normalized());
}

/// <summary>
/// How long the server keeps the children's data – as long as the family wishes (Familie → Datenschutz): any number
/// of days, or null = keep until the parents delete it. Defaults: location 30, screenshots 7, alarms and log 90,
/// statistics 400 days.
/// </summary>
public sealed record DataRetention
{
    public const int MaxDays = 36500;

    /// <summary>Location history (points and Wi-Fi scans).</summary>
    public int? LocationDays { get; init; } = 30;

    public int? ScreenshotDays { get; init; } = 7;

    /// <summary>Alarm hits (keyword, app, text snippet).</summary>
    public int? AlertDays { get; init; } = 90;

    /// <summary>Device log (events, error logs) and public IP history.</summary>
    public int? LogDays { get; init; } = 90;

    /// <summary>Usage per day (apps, sites, time), exercise results, extra time and codes given.</summary>
    public int? StatsDays { get; init; } = 400;

    /// <summary>At least 1 day (today's data is always needed), at most 100 years.</summary>
    public DataRetention Normalized() => new()
    {
        LocationDays = Clamp(LocationDays), ScreenshotDays = Clamp(ScreenshotDays), AlertDays = Clamp(AlertDays),
        LogDays = Clamp(LogDays), StatsDays = Clamp(StatsDays),
    };

    private static int? Clamp(int? days) => days is { } d ? Math.Clamp(d, 1, MaxDays) : null;
}

public sealed class ParentUser : IdentityUser<Guid>
{
    /// <summary>Null for the super admin, who manages accounts but sees no family data.</summary>
    public Guid? FamilyId { get; set; }

    public Family? Family { get; set; }

    [MaxLength(100)]
    public string DisplayName { get; set; } = "";

    /// <summary>Website language chosen by the parent (null = browser language).</summary>
    [MaxLength(10)]
    public string? Language { get; set; }

    public bool MustChangePassword { get; set; }

    public DateTimeOffset CreatedUtc { get; set; } = DateTimeOffset.UtcNow;

    public DateTimeOffset? LastLoginUtc { get; set; }

    /// <summary>Invited but the invitation link has not been used yet (no password set).</summary>
    public bool InvitePending => PasswordHash is null;
}

public sealed class Child : IFamilyScoped
{
    public Guid Id { get; set; } = Guid.NewGuid();

    public Guid FamilyId { get; set; }

    [MaxLength(60)]
    public string Name { get; set; } = "";

    /// <summary>Language of the lock screen and notices on the child's PC; also selects the alarm keyword lists.</summary>
    [MaxLength(10)]
    public string Language { get; set; } = "de";

    public ExpiryAction ExpiryAction { get; set; } = ExpiryAction.LockScreen;

    /// <summary>After the time is used up, learning apps/sites and aids (learning groups) stay usable.</summary>
    public bool LearningAfterExpiry { get; set; }

    /// <summary>Learning mode also outside the allowed hours.</summary>
    public bool LearningOutsideWindow { get; set; }

    /// <summary>Learning time per day in minutes (null = unlimited), see <see cref="ChildPolicy.LearningMinutesPerDay"/>.</summary>
    public int? LearningMinutesPerDay { get; set; }

    public bool Paused { get; set; }

    public bool LockedByParent { get; set; }

    /// <summary>JSON of the open <see cref="OpenTask"/> (null = none) – the child's devices stay locked until its code is typed in.</summary>
    public string? TaskJson { get; set; }

    /// <summary>Loud alarm while a locked device stays on and in use, see <see cref="ChildPolicy.LockAlarm"/>.</summary>
    public bool LockAlarm { get; set; }

    /// <summary>The person is of age, see <see cref="ChildPolicy.Adult"/>.</summary>
    public bool IsAdult { get; set; }

    public OpenTask? GetTask() => string.IsNullOrEmpty(TaskJson) ? null : PaCoJson.Deserialize<OpenTask>(TaskJson);

    public void SetTask(OpenTask? task) => TaskJson = task is null ? null : PaCoJson.Serialize(task);

    /// <summary>JSON array of 7 <see cref="DayRule"/> (index = DayOfWeek).</summary>
    public string DayRulesJson { get; set; } = "";

    /// <summary>JSON array of process names.</summary>
    public string BlockedAppsJson { get; set; } = "[]";

    /// <summary>JSON list of <see cref="EmergencyContact"/> – always reachable from the child's phone.</summary>
    public string EmergencyContactsJson { get; set; } = "[]";

    /// <summary>
    /// JSON object package → <see cref="PhoneAppDecision"/>: the parents' decision for every app seen on the child's
    /// phones. Null = no phone set up yet.
    /// </summary>
    public string? PhoneAppsJson { get; set; }

    /// <summary>New phone apps are allowed without asking (the parents only get a notice). Default: they ask first.</summary>
    public bool PhoneAppsAutoAllow { get; set; }

    /// <summary>JSON <see cref="WebFilterPolicy"/>.</summary>
    public string WebJson { get; set; } = "";

    /// <summary>JSON <see cref="AlertSettings"/>.</summary>
    public string AlertsJson { get; set; } = "";

    public bool NotifyChildOnScreenshot { get; set; } = true;

    /// <summary>Block typical malware/bypass tools in the child's account (PowerShell, cmd, regedit, script hosts).</summary>
    public bool BlockSystemTools { get; set; } = true;

    /// <summary>Windows tools parents can block or allow one by one (id → process names). The PC derives the matching
    /// Windows user policies from the blocked process names (e.g. "regedit" → DisableRegistryTools).</summary>
    public static readonly IReadOnlyList<(string Id, string[] Processes)> Tools =
    [
        ("powershell", ["powershell", "powershell_ise", "pwsh"]),
        ("cmd", ["cmd"]),
        ("regedit", ["regedit"]),
        ("scripts", ["wscript", "cscript", "mshta"]),
        ("winget", ["winget"]),
    ];

    public static readonly string[] SystemTools = Tools.SelectMany(t => t.Processes).ToArray();

    /// <summary>JSON array of tool ids from <see cref="Tools"/> the parents allowed again.</summary>
    public string UnblockedToolsJson { get; set; } = "[]";

    public IReadOnlyList<string> GetUnblockedTools() => PaCoJson.Deserialize<string[]>(string.IsNullOrEmpty(UnblockedToolsJson) ? "[]" : UnblockedToolsJson);

    public void SetUnblockedTools(IEnumerable<string> ids) =>
        UnblockedToolsJson = PaCoJson.Serialize(ids.Where(id => Tools.Any(t => t.Id == id)).Distinct().ToArray());

    /// <summary>Tool ids that are currently blocked.</summary>
    public IReadOnlyList<string> BlockedToolIds()
    {
        if (!BlockSystemTools) return [];
        var allowed = GetUnblockedTools();
        return Tools.Where(t => !allowed.Contains(t.Id)).Select(t => t.Id).ToList();
    }

    public IEnumerable<string> BlockedToolProcesses() =>
        Tools.Where(t => BlockedToolIds().Contains(t.Id)).SelectMany(t => t.Processes);

    /// <summary>
    /// false (default): the daily time counts for all PCs together (1 h on the laptop is missing on the gaming PC).
    /// true: every PC has the full daily time on its own.
    /// </summary>
    public bool TimePerDevice { get; set; }

    /// <summary>JSON array of <see cref="TimeGroup"/>: per-app/site limits and learning time.</summary>
    public string TimeGroupsJson { get; set; } = "[]";

    public IReadOnlyList<TimeGroup> GetTimeGroups() =>
        PaCoJson.Deserialize<TimeGroup[]>(string.IsNullOrEmpty(TimeGroupsJson) ? "[]" : TimeGroupsJson);

    public void SetTimeGroups(IEnumerable<TimeGroup> groups) => TimeGroupsJson = PaCoJson.Serialize(groups.Take(30).ToArray());

    /// <summary>JSON array of device ids where the time rules (limit, allowed hours) do not apply, e.g. the school laptop.
    /// App/web blocks and alarms still apply there; time used there does not count towards the other PCs.</summary>
    public string NoTimeLimitDevicesJson { get; set; } = "[]";

    public IReadOnlyList<Guid> GetNoTimeLimitDevices() =>
        PaCoJson.Deserialize<Guid[]>(string.IsNullOrEmpty(NoTimeLimitDevicesJson) ? "[]" : NoTimeLimitDevicesJson);

    public void SetNoTimeLimitDevices(IEnumerable<Guid> ids) => NoTimeLimitDevicesJson = PaCoJson.Serialize(ids.Distinct().ToArray());

    public bool TimeLimitOn(Guid deviceId) => !GetNoTimeLimitDevices().Contains(deviceId);

    /// <summary>Block the Microsoft Store app, so the child cannot install apps (games, other browsers) on their own.</summary>
    public bool BlockStore { get; set; } = true;

    /// <summary>Process name of the Microsoft Store app.</summary>
    public const string StoreApp = "winstore.app";

    /// <summary>JSON of <see cref="PaCo.Shared.Exercises.PracticeSettings"/> (exercises that earn extra minutes).</summary>
    public string PracticeJson { get; set; } = "";

    public PaCo.Shared.Exercises.PracticeSettings GetPractice() =>
        string.IsNullOrEmpty(PracticeJson) ? new PaCo.Shared.Exercises.PracticeSettings() : PaCoJson.Deserialize<PaCo.Shared.Exercises.PracticeSettings>(PracticeJson);

    public AlertSettings GetAlerts() => string.IsNullOrEmpty(AlertsJson) ? new AlertSettings() : PaCoJson.Deserialize<AlertSettings>(AlertsJson);

    public void SetAlerts(AlertSettings a) => AlertsJson = PaCoJson.Serialize(a);

    public DateTimeOffset CreatedUtc { get; set; } = DateTimeOffset.UtcNow;

    public IReadOnlyList<DayRule> GetDays()
    {
        if (string.IsNullOrEmpty(DayRulesJson)) return DefaultDays();
        var days = PaCoJson.Deserialize<DayRule[]>(DayRulesJson);
        return days.Length == 7 ? days : DefaultDays();
    }

    public void SetDays(IReadOnlyList<DayRule> days)
    {
        if (days.Count != 7) throw new ArgumentException("Es müssen genau 7 Tage sein.", nameof(days));
        DayRulesJson = PaCoJson.Serialize(days);
    }

    public IReadOnlyList<string> GetBlockedApps() => PaCoJson.Deserialize<string[]>(string.IsNullOrEmpty(BlockedAppsJson) ? "[]" : BlockedAppsJson);

    public void SetBlockedApps(IEnumerable<string> apps) => BlockedAppsJson = PaCoJson.Serialize(apps.ToArray());

    public IReadOnlyList<EmergencyContact> GetEmergencyContacts() =>
        PaCoJson.Deserialize<EmergencyContact[]>(string.IsNullOrEmpty(EmergencyContactsJson) ? "[]" : EmergencyContactsJson);

    public void SetEmergencyContacts(IEnumerable<EmergencyContact> contacts) => EmergencyContactsJson = PaCoJson.Serialize(contacts.ToArray());

    public Dictionary<string, PhoneAppDecision>? GetPhoneApps() =>
        string.IsNullOrEmpty(PhoneAppsJson) ? null : PaCoJson.Deserialize<Dictionary<string, PhoneAppDecision>>(PhoneAppsJson);

    public void SetPhoneApps(Dictionary<string, PhoneAppDecision> apps) => PhoneAppsJson = PaCoJson.Serialize(apps);

    /// <summary>What goes into the signed rules: null until a phone was set up, then the allowed packages.</summary>
    public IReadOnlyList<string>? AllowedPhoneApps() =>
        GetPhoneApps()?.Where(a => a.Value.State == PhoneAppState.Allowed).Select(a => a.Key).Order(StringComparer.Ordinal).ToArray();

    public WebFilterPolicy GetWeb() => string.IsNullOrEmpty(WebJson) ? new WebFilterPolicy() : PaCoJson.Deserialize<WebFilterPolicy>(WebJson);

    public void SetWeb(WebFilterPolicy web) => WebJson = PaCoJson.Serialize(web);

    /// <summary>Sensible defaults for a new child: 2 h per day, 07:00–20:00.</summary>
    public static DayRule[] DefaultDays() =>
        Enumerable.Range(0, 7)
            .Select(_ => new DayRule { LimitMinutes = 120, WindowStart = new TimeOnly(7, 0), WindowEnd = new TimeOnly(20, 0) })
            .ToArray();
}

public sealed class Device : IFamilyScoped
{
    public Guid Id { get; set; } = Guid.NewGuid();

    public Guid FamilyId { get; set; }

    [MaxLength(100)]
    public string Name { get; set; } = "";

    [MaxLength(100)]
    public string MachineName { get; set; } = "";

    /// <summary>SHA-256 of the device token (hex).</summary>
    [MaxLength(64)]
    public string TokenHash { get; set; } = "";

    public DateTimeOffset PairedUtc { get; set; } = DateTimeOffset.UtcNow;

    public DateTimeOffset? LastSeenUtc { get; set; }

    [MaxLength(40)]
    public string? ClientVersion { get; set; }

    [MaxLength(100)]
    public string? OsVersion { get; set; }

    /// <summary>Client clock minus server clock at last sync, in seconds.</summary>
    public long ClockSkewSeconds { get; set; }

    public bool Revoked { get; set; }

    /// <summary>Push to the parents when the PC has not contacted the server for this many days (0 = never).</summary>
    public int SilentAlertDays { get; set; } = Services.SilentDevices.DefaultDays;

    /// <summary>When the "no contact" push was sent; cleared at the next contact.</summary>
    public DateTimeOffset? SilentAlertSentUtc { get; set; }

    /// <summary>The PC reported a proper uninstall (no "no contact" warning afterwards).</summary>
    public DateTimeOffset? UninstalledUtc { get; set; }

    /// <summary>Last "going to sleep" notice; while it is the PC's latest message, LAN presence is not an alarm.</summary>
    public DateTimeOffset? SuspendedUtc { get; set; }

    /// <summary>JSON array of <see cref="InstalledApp"/> – the PC's Start menu programs (parents pick learning apps/aids).</summary>
    public string InstalledAppsJson { get; set; } = "[]";

    /// <summary>
    /// Phones: the apps reported at setup were allowed for the child (later apps wait for the parents). Set once, at
    /// the first app list after a child was assigned.
    /// </summary>
    public bool PhoneAppsBaselineDone { get; set; }

    public IReadOnlyList<InstalledApp> GetInstalledApps() =>
        PaCoJson.Deserialize<InstalledApp[]>(string.IsNullOrEmpty(InstalledAppsJson) ? "[]" : InstalledAppsJson);

    /// <summary>JSON object MAC (12 hex digits) → last reported (unix seconds), max 8 entries, 30 days.</summary>
    public string LanMacsJson { get; set; } = "{}";

    /// <summary>Push when the PC is on in the server's network but PaCo is silent (needs the LAN watcher).</summary>
    public bool LanAlert { get; set; } = true;

    /// <summary>Last time the LAN watcher saw one of the PC's addresses.</summary>
    public DateTimeOffset? LanSeenUtc { get; set; }

    /// <summary>Start of the current uninterrupted presence in the server's network.</summary>
    public DateTimeOffset? LanSinceUtc { get; set; }

    /// <summary>When the "on in the network but silent" push was sent; cleared at the next contact.</summary>
    public DateTimeOffset? LanAlertSentUtc { get; set; }

    /// <summary>JSON array of <see cref="SecurityFinding"/> from the device's last security check.</summary>
    public string SecurityJson { get; set; } = "[]";

    public DateTimeOffset? SecurityCheckedUtc { get; set; }

    public IReadOnlyList<SecurityFinding> GetSecurity() =>
        PaCoJson.Deserialize<SecurityFinding[]>(string.IsNullOrEmpty(SecurityJson) ? "[]" : SecurityJson);

    /// <summary>Last reported battery level (0–100); null = no battery or never reported.</summary>
    public int? BatteryPercent { get; set; }

    public bool BatteryCharging { get; set; }

    /// <summary>When the battery level was last reported.</summary>
    public DateTimeOffset? BatteryUtc { get; set; }

    /// <summary>Location recording for this device (default off – parents decide).</summary>
    public LocationMode LocationMode { get; set; } = LocationMode.Off;

    /// <summary>The child's Android phone (PaCo for Android) instead of a Windows PC.</summary>
    public bool IsPhone => OsVersion?.StartsWith("Android", StringComparison.Ordinal) == true;

    /// <summary>"Jetzt orten" pressed at this time (pending until a newer fix arrives).</summary>
    public DateTimeOffset? LocateRequestedUtc { get; set; }

    [MaxLength(64)]
    public string? LastPublicIp { get; set; }

    /// <summary>Diagnostic log requested at this time (pending until uploaded).</summary>
    public DateTimeOffset? DiagnosticsRequestedUtc { get; set; }

    /// <summary>A parent/admin asked this device to install the newest client version.</summary>
    public bool UpdateRequested { get; set; }

    /// <summary>JSON array of child ids using the PC at the last sync.</summary>
    public string ActiveChildrenJson { get; set; } = "[]";

    /// <summary>JSON array of child ids seeing the lock screen at the last sync.</summary>
    public string LockedChildrenJson { get; set; } = "[]";

    /// <summary>JSON array of <see cref="ChildLiveStatus"/> from the last sync.</summary>
    public string LiveJson { get; set; } = "[]";

    public List<DeviceAccount> Accounts { get; set; } = [];

    public IReadOnlyList<ChildLiveStatus> GetLive() => PaCoJson.Deserialize<ChildLiveStatus[]>(string.IsNullOrEmpty(LiveJson) ? "[]" : LiveJson);

    public IReadOnlyList<Guid> GetActiveChildren() => PaCoJson.Deserialize<Guid[]>(ActiveChildrenJson);

    public IReadOnlyList<Guid> GetLockedChildren() => PaCoJson.Deserialize<Guid[]>(LockedChildrenJson);

    /// <summary>A device counts as online when it synced within the last 2 minutes.</summary>
    public bool IsOnline(DateTimeOffset now) => LastSeenUtc is { } seen && now - seen < TimeSpan.FromMinutes(2);
}

public sealed class DeviceAccount : IFamilyScoped
{
    public Guid Id { get; set; } = Guid.NewGuid();

    public Guid FamilyId { get; set; }

    public Guid DeviceId { get; set; }

    public Device? Device { get; set; }

    [MaxLength(200)]
    public string Sid { get; set; } = "";

    [MaxLength(100)]
    public string UserName { get; set; } = "";

    [MaxLength(200)]
    public string? FullName { get; set; }

    public bool IsAdmin { get; set; }

    public Guid? ChildId { get; set; }

    public Child? Child { get; set; }

    public DateTimeOffset LastSeenUtc { get; set; } = DateTimeOffset.UtcNow;
}

public sealed class PairingCode : IFamilyScoped
{
    public Guid Id { get; set; } = Guid.NewGuid();

    public Guid FamilyId { get; set; }

    [MaxLength(64)]
    public string CodeHash { get; set; } = "";

    public DateTimeOffset ExpiresUtc { get; set; }

    public DateTimeOffset? UsedUtc { get; set; }

    public Guid CreatedBy { get; set; }
}

public sealed class TimeGrantEntity : IFamilyScoped
{
    public Guid Id { get; set; } = Guid.NewGuid();

    public Guid FamilyId { get; set; }

    public Guid ChildId { get; set; }

    public DateOnly Day { get; set; }

    /// <summary>0 = unlimited for the rest of the day.</summary>
    public int Minutes { get; set; }

    public Guid CreatedBy { get; set; }

    public DateTimeOffset CreatedUtc { get; set; } = DateTimeOffset.UtcNow;
}

/// <summary>A task from the parents with its code (kept so it can be printed again).</summary>
public sealed record OpenTask
{
    public Guid Id { get; init; } = Guid.NewGuid();

    public string Title { get; init; } = "";

    public bool Alarm { get; init; }

    public string Code { get; init; } = "";

    public DateTimeOffset CreatedUtc { get; init; }

    public ChildTask ToPolicy() => new() { Id = Id, Title = Title, Alarm = Alarm, CreatedUtc = CreatedUtc };
}

public sealed class UnlockCodeIssue : IFamilyScoped
{
    public Guid Id { get; set; } = Guid.NewGuid();

    public Guid FamilyId { get; set; }

    public Guid ChildId { get; set; }

    public DateOnly Day { get; set; }

    public int Nonce { get; set; }

    public int Minutes { get; set; }

    /// <summary>Topic code for this topic (<see cref="WebTopics"/>); null = time code.</summary>
    [MaxLength(20)]
    public string? Topic { get; set; }

    public Guid CreatedBy { get; set; }

    public DateTimeOffset CreatedUtc { get; set; } = DateTimeOffset.UtcNow;

    public DateTimeOffset? RedeemedUtc { get; set; }
}

/// <summary>Usage of one child on one device for one day, as last reported by the device (full totals).</summary>
/// <summary>One solved (or failed) exercise block, for the parents' statistics.</summary>
public sealed class PracticeResultEntity : IFamilyScoped
{
    public Guid Id { get; set; }

    public Guid FamilyId { get; set; }

    public Guid ChildId { get; set; }

    public Guid DeviceId { get; set; }

    public DateTimeOffset TimeUtc { get; set; }

    [MaxLength(80)]
    public string TopicId { get; set; } = "";

    public int Level { get; set; }

    public int Correct { get; set; }

    public int Total { get; set; }

    public int Seconds { get; set; }

    public int Minutes { get; set; }

    /// <summary>Id of a translated exercise from the exercise bank (null = generated on the PC).</summary>
    [MaxLength(120)]
    public string? BankId { get; set; }

    /// <summary>JSON array of <see cref="PaCo.Shared.Exercises.SkillResult"/>.</summary>
    [MaxLength(4000)]
    public string SkillsJson { get; set; } = "[]";
}

public sealed class UsageDay : IFamilyScoped
{
    public Guid Id { get; set; } = Guid.NewGuid();

    public Guid FamilyId { get; set; }

    public Guid DeviceId { get; set; }

    public Guid ChildId { get; set; }

    public DateOnly Day { get; set; }

    public long RegularSeconds { get; set; }

    public long BonusSeconds { get; set; }

    public string GrantSecondsJson { get; set; } = "{}";

    public string CodesJson { get; set; } = "[]";

    public string AppsJson { get; set; } = "{}";

    /// <summary>JSON object website host → seconds in front (see <see cref="DayUsage.Sites"/>).</summary>
    public string SitesJson { get; set; } = "{}";

    public Dictionary<string, long> GetSites() =>
        new(PaCoJson.Deserialize<Dictionary<string, long>>(string.IsNullOrEmpty(SitesJson) ? "{}" : SitesJson), StringComparer.OrdinalIgnoreCase);

    /// <summary>JSON object group id → foreground seconds (per-app/site limits and learning time).</summary>
    public string GroupsJson { get; set; } = "{}";

    public Dictionary<Guid, long> GetGroups() => PaCoJson.Deserialize<Dictionary<Guid, long>>(string.IsNullOrEmpty(GroupsJson) ? "{}" : GroupsJson);

    public DateTimeOffset UpdatedUtc { get; set; } = DateTimeOffset.UtcNow;

    public long TotalSeconds => RegularSeconds + BonusSeconds;

    public Dictionary<Guid, long> GetGrantSeconds() => PaCoJson.Deserialize<Dictionary<Guid, long>>(GrantSecondsJson);

    public List<RedeemedCode> GetCodes() => PaCoJson.Deserialize<List<RedeemedCode>>(CodesJson);

    public Dictionary<string, AppUsage> GetApps() =>
        new(PaCoJson.Deserialize<Dictionary<string, AppUsage>>(AppsJson), StringComparer.OrdinalIgnoreCase);
}

public sealed class AlertEntity : IFamilyScoped
{
    public Guid Id { get; set; } = Guid.NewGuid();

    public Guid FamilyId { get; set; }

    public Guid ChildId { get; set; }

    public Guid DeviceId { get; set; }

    public DateTimeOffset TimeUtc { get; set; }

    public AlertCategory Category { get; set; }

    [MaxLength(100)]
    public string Keyword { get; set; } = "";

    [MaxLength(80)]
    public string App { get; set; } = "";

    [MaxLength(200)]
    public string? WindowTitle { get; set; }

    [MaxLength(300)]
    public string Snippet { get; set; } = "";

    [MaxLength(40)]
    public string Source { get; set; } = "";

    public DateTimeOffset? ReadUtc { get; set; }
}

/// <summary>A location fix of a device (kept 30 days).</summary>
public sealed class DeviceLocationEntity : IFamilyScoped
{
    public Guid Id { get; set; } = Guid.NewGuid();

    public Guid FamilyId { get; set; }

    public Guid DeviceId { get; set; }

    public DateTimeOffset TimeUtc { get; set; }

    public double? Latitude { get; set; }

    public double? Longitude { get; set; }

    public double? AccuracyMeters { get; set; }

    [MaxLength(40)]
    public string? Source { get; set; }

    [MaxLength(64)]
    public string? Ssid { get; set; }

    [MaxLength(64)]
    public string? PublicIp { get; set; }

    [MaxLength(200)]
    public string? Error { get; set; }

    /// <summary>JSON array of <see cref="WifiNetwork"/> seen around the device at that time.</summary>
    public string NearbyJson { get; set; } = "[]";

    public IReadOnlyList<WifiNetwork> GetNearby() => PaCoJson.Deserialize<WifiNetwork[]>(string.IsNullOrEmpty(NearbyJson) ? "[]" : NearbyJson);
}

/// <summary>Public IP addresses a device used (one row per change, kept 90 days) – useful for police after a theft.</summary>
public sealed class DeviceIpEntity : IFamilyScoped
{
    public Guid Id { get; set; } = Guid.NewGuid();

    public Guid FamilyId { get; set; }

    public Guid DeviceId { get; set; }

    [MaxLength(64)]
    public string Ip { get; set; } = "";

    public DateTimeOffset FirstSeenUtc { get; set; }

    public DateTimeOffset LastSeenUtc { get; set; }
}

/// <summary>Uploaded client log (encrypted at rest, last 3 per device).</summary>
public sealed class DiagnosticsEntity : IFamilyScoped
{
    public Guid Id { get; set; } = Guid.NewGuid();

    public Guid FamilyId { get; set; }

    public Guid DeviceId { get; set; }

    public DateTimeOffset TimeUtc { get; set; }

    public string ProtectedText { get; set; } = "";
}

public enum ScreenshotStatus
{
    Pending,
    Done,
    Unavailable,
    Expired,
}

/// <summary>A parent's screenshot request. The image itself is stored encrypted on disk, never under wwwroot.</summary>
public sealed class ScreenshotEntity : IFamilyScoped
{
    /// <summary>Random v4 GUID (122 bits of randomness) – unguessable, and every access is family-filtered anyway.</summary>
    public Guid Id { get; set; } = Guid.NewGuid();

    public Guid FamilyId { get; set; }

    public Guid ChildId { get; set; }

    public Guid? DeviceId { get; set; }

    public Guid RequestedBy { get; set; }

    public DateTimeOffset RequestedUtc { get; set; }

    public DateTimeOffset? CompletedUtc { get; set; }

    public ScreenshotStatus Status { get; set; }

    public int Size { get; set; }
}

public sealed class DeviceEventEntity : IFamilyScoped
{
    public Guid Id { get; set; } = Guid.NewGuid();

    public Guid FamilyId { get; set; }

    public Guid DeviceId { get; set; }

    public Guid? ChildId { get; set; }

    public DateTimeOffset TimeUtc { get; set; }

    public DeviceEventKind Kind { get; set; }

    [MaxLength(500)]
    public string Message { get; set; } = "";

    /// <summary>German template of <see cref="Message"/> for translation on the website (null for old events).</summary>
    [MaxLength(500)]
    public string? Template { get; set; }

    /// <summary>JSON string array of template arguments.</summary>
    [MaxLength(1500)]
    public string? ArgsJson { get; set; }

    public string Text() => Ui.Render(Template, Template is null || string.IsNullOrEmpty(ArgsJson) ? [] : PaCoJson.Deserialize<string[]>(ArgsJson), Message);
}

/// <summary>Server-side sign-in session (see DbTicketStore) – deleting the row ends the session immediately.</summary>
public sealed class AuthSession
{
    [MaxLength(64)]
    public string Id { get; set; } = "";

    public Guid? UserId { get; set; }

    public DateTimeOffset ExpiresUtc { get; set; }

    public byte[] Value { get; set; } = [];
}

/// <summary>
/// A parent's phone with the PaCo parent app: gets the family's alarms as real push notifications over its own
/// connection to this server (no Google/Firebase). Paired with a one-time code from the website, revocable.
/// </summary>
public sealed class ParentApp : IFamilyScoped
{
    public Guid Id { get; set; } = Guid.NewGuid();

    public Guid FamilyId { get; set; }

    /// <summary>Parent who created the pairing code.</summary>
    public Guid UserId { get; set; }

    [MaxLength(80)]
    public string Name { get; set; } = "";

    /// <summary>SHA-256 of the one-time pairing code (null once paired).</summary>
    [MaxLength(64)]
    public string? PairCodeHash { get; set; }

    public DateTimeOffset? PairExpiresUtc { get; set; }

    /// <summary>SHA-256 of the app's token (null until paired).</summary>
    [MaxLength(64)]
    public string? TokenHash { get; set; }

    public DateTimeOffset CreatedUtc { get; set; } = DateTimeOffset.UtcNow;

    public DateTimeOffset? LastSeenUtc { get; set; }

    public bool Revoked { get; set; }
}

public enum PhoneAppState
{
    /// <summary>New on the phone, paused until a parent decides.</summary>
    Pending,
    Allowed,
    Blocked,
}

/// <summary>The parents' decision for one phone app (name as shown on the phone).</summary>
public sealed record PhoneAppDecision
{
    public string Name { get; init; } = "";

    public PhoneAppState State { get; init; }

    /// <summary>First reported by a phone of the child.</summary>
    public DateTimeOffset SeenUtc { get; init; }

    public DateTimeOffset? DecidedUtc { get; init; }
}
