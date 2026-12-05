namespace PaCo.Shared;

/// <summary>What happens on a child's PC when no time is left.</summary>
public enum ExpiryAction
{
    /// <summary>Mute audio, show a black lock screen that needs a parent unlock code (or a grant from the website).</summary>
    LockScreen = 0,

    /// <summary>Mute audio and sign the child out immediately.</summary>
    Logoff = 1,
}

/// <summary>Rules for one weekday. Times are local times in the family's time zone.</summary>
public sealed record DayRule
{
    /// <summary>Daily budget in minutes. <c>null</c> = no limit.</summary>
    public int? LimitMinutes { get; init; }

    /// <summary>Start of the allowed window. <c>null</c> together with <see cref="WindowEnd"/> = whole day.</summary>
    public TimeOnly? WindowStart { get; init; }

    /// <summary>End of the allowed window (exclusive).</summary>
    public TimeOnly? WindowEnd { get; init; }

    public static DayRule Unrestricted { get; } = new();
}

public sealed record WebFilterPolicy
{
    /// <summary>URL patterns in Chromium URLBlocklist syntax, e.g. "tiktok.com".</summary>
    public IReadOnlyList<string> BlockedSites { get; init; } = [];

    public bool ForceSafeSearch { get; init; } = true;

    public bool YouTubeRestricted { get; init; } = true;

    public bool BlockPrivateBrowsing { get; init; } = true;

    /// <summary>Browser developer tools (F12) off – they can be used to get around page blocks.</summary>
    public bool BlockDevTools { get; init; } = true;

    /// <summary>AI chatbots: allowed and reported (default), allowed, or blocked.</summary>
    public AiChatbotMode AiChatbots { get; init; } = AiChatbotMode.Report;

    /// <summary>Topics blocked as a whole (ids from <see cref="WebTopics"/>) – a topic code opens one for a while.</summary>
    public IReadOnlyList<string> BlockedTopics { get; init; } = [];

    /// <summary>
    /// Browsers resolve names only through a family filter (no adult content). Set by the device itself from
    /// <see cref="BlockedTopics"/>, never sent by the server.
    /// </summary>
    public bool FamilyDns { get; init; }

    /// <summary>
    /// Learning mode: only these sites open (everything else blocked). Null = normal filtering. Set by the PC itself
    /// while the child is in learning mode, never sent by the server.
    /// </summary>
    public IReadOnlyList<string>? AllowOnlySites { get; init; }
}

/// <summary>
/// A task from the parents (e.g. "Müll runterbringen"): the child's devices stay locked until the task's code – kept
/// by the parents or hung up where the task is done – is typed in. Bound to the task, not to a day.
/// </summary>
public sealed record ChildTask
{
    public Guid Id { get; init; }

    public string Title { get; init; } = "";

    /// <summary>Loud alarm while the locked device is on and in use (see <see cref="ChildPolicy.LockAlarm"/>).</summary>
    public bool Alarm { get; init; }

    public DateTimeOffset CreatedUtc { get; init; }
}

/// <summary>Extra minutes granted from the website for a given day.</summary>
public sealed record TimeGrant
{
    public Guid Id { get; init; }

    public DateOnly Day { get; init; }

    /// <summary>Minutes granted. 0 = unlimited for the rest of the day.</summary>
    public int Minutes { get; init; }

    /// <summary>Seconds of this grant already consumed on other devices.</summary>
    public long ConsumedSecondsElsewhere { get; init; }
}

public sealed record ChildPolicy
{
    public Guid ChildId { get; init; }

    public string Name { get; init; } = "";

    /// <summary>UI language for the child's PC (lock screen, warnings, help) – a code from <see cref="I18n.Languages"/>.</summary>
    public string Language { get; init; } = "de";

    /// <summary>Monitoring switched off by the parents: nothing is enforced, usage is still recorded.</summary>
    public bool Paused { get; init; }

    /// <summary>Parent pressed "jetzt sperren": blocked regardless of remaining time or grants.</summary>
    public bool LockedByParent { get; init; }

    public ExpiryAction ExpiryAction { get; init; } = ExpiryAction.LockScreen;

    /// <summary>Open task from the parents: blocked until its code is typed in (<see cref="BlockReason.TaskOpen"/>).</summary>
    public ChildTask? Task { get; init; }

    /// <summary>
    /// Loud alarm when the device is locked by PaCo but stays switched on and unlocked: it plays (at full volume) until
    /// the time comes back – unlock code, exercise, grant – or the device is switched off or its screen locked.
    /// Never during a phone call.
    /// </summary>
    public bool LockAlarm { get; init; }

    /// <summary>
    /// The person is of age (e.g. adults in therapy who use PaCo with a trusted person). Only then can adult content
    /// and gambling be opened with a topic code.
    /// </summary>
    public bool Adult { get; init; }

    /// <summary>
    /// When the day's time is used up, the child may keep using the learning apps/sites (time groups of kind
    /// <see cref="TimeGroupKind.Free"/>) – everything else stays closed. Never while the parents locked the PC.
    /// </summary>
    public bool LearningAfterExpiry { get; init; }

    /// <summary>Learning mode also outside the allowed hours (e.g. homework late in the evening).</summary>
    public bool LearningOutsideWindow { get; init; }

    /// <summary>
    /// Learning time per day (null = unlimited): learning apps/sites do not count as PC time only up to this many
    /// minutes, and learning mode after the time is up ends when they are used up. Summed over all of the child's PCs.
    /// </summary>
    public int? LearningMinutesPerDay { get; init; }

    /// <summary>Exercises on the lock screen that earn extra minutes (see <see cref="Exercises.PracticeSettings"/>).</summary>
    public Exercises.PracticeSettings Practice { get; init; } = new();

    /// <summary>
    /// Ready exercises in the child's language when no generator writes in it (translated, from the server's bank) –
    /// a few per topic, so they also work offline; solved ones are replaced at the next sync.
    /// </summary>
    public IReadOnlyList<Exercises.BankExercise> PracticeBank { get; init; } = [];

    /// <summary>Exactly 7 entries, index = <see cref="DayOfWeek"/> (0 = Sunday).</summary>
    public IReadOnlyList<DayRule> Days { get; init; } = Enumerable.Repeat(DayRule.Unrestricted, 7).ToArray();

    public IReadOnlyList<TimeGrant> Grants { get; init; } = [];

    /// <summary>Regular (non-grant) seconds used per day on other devices of this child.</summary>
    public IReadOnlyDictionary<DateOnly, long> RegularSecondsElsewhere { get; init; } = new Dictionary<DateOnly, long>();

    /// <summary>Process names (without .exe, case-insensitive) that are killed in the child's session.</summary>
    public IReadOnlyList<string> BlockedApps { get; init; } = [];

    /// <summary>Per-app/site limits and learning time (see <see cref="TimeGroup"/>).</summary>
    public IReadOnlyList<TimeGroup> Groups { get; init; } = [];

    /// <summary>Group seconds used on the child's other PCs (shared time only), by group id and day.</summary>
    public IReadOnlyDictionary<Guid, Dictionary<DateOnly, long>> GroupSecondsElsewhere { get; init; } = new Dictionary<Guid, Dictionary<DateOnly, long>>();

    public WebFilterPolicy Web { get; init; } = new();

    /// <summary>People the child can always call and text on the phone, even when locked (see <see cref="EmergencyContact"/>).</summary>
    public IReadOnlyList<EmergencyContact> EmergencyContacts { get; init; } = [];

    /// <summary>
    /// Phone apps (package names) the parents allowed. Every other app with an icon is paused on the phone – new apps
    /// wait for the parents' approval. Null = no list yet (the phone's apps at setup are allowed by the server).
    /// </summary>
    public IReadOnlyList<string>? AllowedPhoneApps { get; init; }

    public AlertSettings Alerts { get; init; } = new();

    /// <summary>Tell the child (small notification) when the parents take a screenshot.</summary>
    public bool NotifyChildOnScreenshot { get; init; } = true;

    /// <summary>Windows user policies for the child's account: no Registry editor, command prompt, PowerShell scripts, script host.</summary>
    public bool HardenAccount { get; init; } = true;

    /// <summary>Base64 key for this child's unlock codes (see UnlockCodes.ChildKey).</summary>
    public string UnlockKey { get; init; } = "";

    public DayRule RuleFor(DayOfWeek day) => Days.Count == 7 ? Days[(int)day] : DayRule.Unrestricted;
}

public sealed record AccountMapping
{
    /// <summary>Windows security identifier of the local account.</summary>
    public string Sid { get; init; } = "";

    public Guid ChildId { get; init; }
}

/// <summary>The complete, signed rule set for one device.</summary>
public sealed record PolicyDocument
{
    public const int CurrentSchema = 1;

    /// <summary>Signed document type (see <see cref="SignedKinds"/>).</summary>
    public string Kind { get; init; } = SignedKinds.Policy;

    public int Schema { get; init; } = CurrentSchema;

    public Guid DeviceId { get; init; }

    public DateTimeOffset IssuedUtc { get; init; }

    /// <summary>IANA time zone of the family, e.g. "Europe/Berlin". Days and windows are evaluated in this zone.</summary>
    public string TimeZoneId { get; init; } = "Europe/Berlin";

    public IReadOnlyList<AccountMapping> Accounts { get; init; } = [];

    public IReadOnlyList<ChildPolicy> Children { get; init; } = [];

    /// <summary>Device was removed on the website: client stops enforcing and offers uninstall.</summary>
    public bool Revoked { get; init; }

    public ChildPolicy? ChildForSid(string sid)
    {
        var map = Accounts.FirstOrDefault(a => string.Equals(a.Sid, sid, StringComparison.OrdinalIgnoreCase));
        return map is null ? null : Children.FirstOrDefault(c => c.ChildId == map.ChildId);
    }
}
