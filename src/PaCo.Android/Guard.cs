using Android.App.Usage;
using Android.Content;
using Android.OS;
using PaCo.Shared;
using PaCo.Shared.I18n;

namespace PaCo.Android;

/// <summary>
/// PaCo's brain on the phone (one instance per process): signed rules, tamper-resistant clock, time accounting and
/// pausing apps. The phone has exactly one "account" (<see cref="PhoneSid"/>), mapped to one child on the website.
/// </summary>
internal sealed class Guard
{
    public const string PhoneSid = "android";

    private static Guard? _instance;
    public static Guard Instance => _instance ??= new Guard();

    public readonly object Gate = new();
    public PhoneState State { get; }
    public TrustedClock Clock { get; }
    public PolicyDocument? Policy { get; private set; }

    /// <summary>Apps PaCo paused (so they can be resumed exactly).</summary>
    private readonly HashSet<string> _paused = new(StringComparer.Ordinal);
    private Dictionary<string, string> _labels = new(StringComparer.Ordinal);
    private DateTimeOffset _labelsAt;
    private string? _foreground;
    private long _usageQueriedTo;
    private double _fraction;
    private bool _wasAllowed = true;
    private bool _dirty;

    public Evaluation? LastEvaluation { get; private set; }

    /// <summary>Apps (names) paused because the parents have not allowed them (yet).</summary>
    public IReadOnlyList<string> WaitingApps { get; private set; } = [];

    /// <summary>An app was installed or removed: read the app list again at the next tick.</summary>
    public void AppsChanged() => _labelsAt = default;
    public string? ForegroundLabel => _foreground is null ? null : _labels.GetValueOrDefault(_foreground, _foreground);

    /// <summary>Raised on the guard thread when the child's state changes (lock screen updates itself).</summary>
    public event Action? Changed;

    private Guard()
    {
        State = PhoneState.Load();
        var notes = new List<LocText>();
        Clock = new TrustedClock(() => DateTimeOffset.UtcNow, () => TimeSpan.FromMilliseconds(SystemClock.ElapsedRealtime()),
            State.LastUtc, State.ServerOffsetSeconds, notes);
        foreach (var n in notes) State.AddEvent(DeviceEventKind.ClockTampering, n);
        if (State.Policy is { } env && State.Device is { } dev)
        {
            try { Accept(env, dev); }
            catch (Exception ex) { Log.Error("Gespeicherte Regeln ungültig", ex); }
        }
    }

    public DateTimeOffset Now()
    {
        var notes = new List<LocText>();
        var t = Clock.Now(notes);
        foreach (var n in notes) State.AddEvent(DeviceEventKind.ClockTampering, n);
        State.LastUtc = Clock.LastTrusted;
        return t;
    }

    public ChildPolicy? Child => Policy?.ChildForSid(PhoneSid);

    /// <summary>Verifies and adopts signed rules (pinned server key, this device, never older than the current ones).</summary>
    public bool Accept(SignedEnvelope env, DeviceSecrets dev)
    {
        var doc = PolicySigning.Verify<PolicyDocument>(env, dev.PolicyPublicKeyPem);
        SignedKinds.Expect(doc.Kind, SignedKinds.Policy);
        if (doc.DeviceId != dev.DeviceId) throw new PolicySignatureException("Regeln gehören zu einem anderen Gerät.");
        lock (Gate)
        {
            if (Policy is not null && doc.IssuedUtc < Policy.IssuedUtc) return false;
            var changed = Policy is null || PaCoJson.Serialize(Policy with { IssuedUtc = default }) != PaCoJson.Serialize(doc with { IssuedUtc = default });
            Policy = doc;
            State.Policy = env;
            _dirty = true;
            if (Child?.Language is { Length: > 0 } lang) L.Lang = lang;
            return changed;
        }
    }

    public void ConfirmServerTime(DateTimeOffset serverUtc)
    {
        lock (Gate)
        {
            var diff = Clock.Confirm(serverUtc);
            State.ServerOffsetSeconds = Clock.OffsetSeconds;
            State.LastUtc = Clock.LastTrusted;
            if (Math.Abs(diff.TotalMinutes) > 10)
                State.AddEvent(DeviceEventKind.ClockTampering, LocText.Of("Uhr des Handys wich {0} Minuten von der Serverzeit ab – korrigiert.", (int)diff.TotalMinutes));
            _dirty = true;
        }
    }

    /// <summary>One step of the guard (every few seconds): count time, apply the rules, pause or resume apps.</summary>
    public void Tick(Context ctx, double elapsedSeconds)
    {
        var child = Child;
        if (child is null || Policy is null || Policy.Revoked || !Owner.IsOwner)
        {
            // Not set up (or removed on the website): never leave apps paused.
            if (_paused.Count > 0) { Owner.SetPaused(new HashSet<string>(), _paused); _paused.Clear(); }
            if (Policy?.Revoked == true) Owner.Release();
            return;
        }

        RefreshForeground(ctx);
        var pm = (PowerManager)ctx.GetSystemService(Context.PowerService)!;
        var km = (KeyguardManager)ctx.GetSystemService(Context.KeyguardService)!;
        var neverPause = Owner.NeverPause();
        // Time runs while the screen is on and unlocked – except in PaCo itself and during phone calls.
        var inUse = pm.IsInteractive && !km.IsKeyguardLocked
            && _foreground != ctx.PackageName && !IsDialer(ctx, _foreground);

        Evaluation eval;
        bool justBlocked;
        lock (Gate)
        {
            var now = Now();
            var tz = FamilyClock.Resolve(Policy.TimeZoneId);
            var day = FamilyClock.Day(now, tz);
            var usage = State.UsageFor(child.ChildId, day);
            eval = TimeRules.Evaluate(child, usage, now, tz);
            if (inUse && eval.Allowed)
            {
                _fraction += elapsedSeconds;
                var whole = (long)_fraction;
                if (whole > 0)
                {
                    _fraction -= whole;
                    TimeRules.Charge(usage, eval, whole);
                    if (_foreground is { } fg && !neverPause.Contains(fg))
                    {
                        if (!usage.Apps.TryGetValue(fg, out var app)) usage.Apps[fg] = app = new AppUsage { DisplayName = _labels.GetValueOrDefault(fg, fg) };
                        app.Seconds += whole;
                    }
                    _dirty = true;
                    eval = TimeRules.Evaluate(child, usage, now, tz);
                }
            }
            justBlocked = _wasAllowed && !eval.Allowed;
            if (justBlocked)
                State.AddEvent(DeviceEventKind.Locked, EventText(eval.Reason), child.ChildId);
            _wasAllowed = eval.Allowed;
            LastEvaluation = eval;
        }

        // Which apps are paused: everything (except the emergency apps) when time is up, plus apps the parents have not allowed.
        var pause = new HashSet<string>(StringComparer.Ordinal);
        if (DateTimeOffset.UtcNow - _labelsAt > TimeSpan.FromMinutes(5)) { _labels = Owner.LaunchableApps(); _labelsAt = DateTimeOffset.UtcNow; }
        if (!eval.Allowed) pause.UnionWith(_labels.Keys);
        // Apps the parents have not allowed (new ones wait for their OK on the website, see AllowedPhoneApps).
        var waiting = new List<string>();
        if (child.AllowedPhoneApps is { } allowedApps)
        {
            var allowed = allowedApps.ToHashSet(StringComparer.Ordinal);
            foreach (var (pkg, label) in _labels)
                if (!allowed.Contains(pkg) && !neverPause.Contains(pkg)) { pause.Add(pkg); waiting.Add(label); }
        }
        WaitingApps = waiting.Order(StringComparer.CurrentCultureIgnoreCase).ToList();
        pause.ExceptWith(neverPause);
        if (!pause.SetEquals(_paused))
        {
            Owner.SetPaused(pause, _paused);
            _paused.Clear();
            _paused.UnionWith(pause);
        }

        if (justBlocked)
        {
            // Show the lock screen right away (with the emergency buttons).
            ctx.StartActivity(new Intent(ctx, typeof(MainActivity)).AddFlags(ActivityFlags.NewTask | ActivityFlags.ReorderToFront));
        }
        Changed?.Invoke();
        SaveIfNeeded();
    }

    public void SaveIfNeeded(bool force = false)
    {
        lock (Gate)
        {
            if (!_dirty && !force) return;
            try { State.Save(); _dirty = false; }
            catch (Exception ex) { Log.Error("Zustand speichern", ex); }
        }
    }

    public void MarkDirty() { lock (Gate) _dirty = true; }

    public ChildLiveStatus? Live(Context ctx)
    {
        var child = Child;
        if (child is null || LastEvaluation is not { } eval) return null;
        var pm = (PowerManager)ctx.GetSystemService(Context.PowerService)!;
        lock (Gate)
        {
            var day = eval.Day;
            var used = State.UsageFor(child.ChildId, day).TotalSeconds;
            return new ChildLiveStatus
            {
                ChildId = child.ChildId, Allowed = eval.Allowed, RemainingSeconds = eval.RemainingSeconds, Reason = eval.Reason,
                UsedTodaySeconds = used, Active = pm.IsInteractive, LockShown = !eval.Allowed, CurrentApp = ForegroundLabel,
            };
        }
    }

    /// <summary>Unlock code from the parents (same codes as on the PC, valid for this child and today).</summary>
    public (bool Ok, string Text) RedeemCode(string code)
    {
        var child = Child;
        if (child is null || Policy is null) return (false, L.T("PaCo ist noch nicht eingerichtet."));
        lock (Gate)
        {
            var now = Now();
            if (!State.Throttles.TryGetValue(child.ChildId, out var throttle)) State.Throttles[child.ChildId] = throttle = new UnlockThrottle();
            if (throttle.RemainingWait(now) is { } wait)
                return (false, L.In(child.Language, "Zu viele falsche Versuche. Bitte warte {0} Minute(n).", Math.Ceiling(wait.TotalMinutes)));
            var day = FamilyClock.Day(now, FamilyClock.Resolve(Policy.TimeZoneId));
            if (string.IsNullOrEmpty(child.UnlockKey) || !UnlockCodes.TryValidate(Convert.FromBase64String(child.UnlockKey), child.ChildId, day, code, out var decoded))
            {
                throttle.RegisterFailure(now);
                State.AddEvent(DeviceEventKind.UnlockFailed, LocText.Of("Falscher Freischaltcode eingegeben"), child.ChildId);
                SaveIfNeeded(force: true);
                var left = UnlockThrottle.FreeAttempts - throttle.FailedAttempts;
                return (false, left > 0 ? L.In(child.Language, "Der Code stimmt nicht. Noch {0} Versuch(e).", left) : L.In(child.Language, "Der Code stimmt nicht. Eingabe vorübergehend gesperrt."));
            }
            var usage = State.UsageFor(child.ChildId, day);
            if (usage.Codes.Any(c => c.Nonce == decoded.Nonce)) return (false, L.In(child.Language, "Dieser Code wurde schon benutzt."));
            usage.Codes.Add(new RedeemedCode { Nonce = decoded.Nonce, Minutes = decoded.Minutes, RedeemedUtc = now });
            throttle.RegisterSuccess();
            State.AddEvent(DeviceEventKind.Unlocked, decoded.Minutes == 0
                ? LocText.Of("Freischaltcode eingelöst: für den Rest des Tages")
                : LocText.Of("Freischaltcode eingelöst: für {0} Minuten", decoded.Minutes), child.ChildId);
            _dirty = true;
            SaveIfNeeded(force: true);
            return (true, decoded.Minutes == 0
                ? L.In(child.Language, "Freigeschaltet für den Rest des Tages!")
                : L.In(child.Language, "Freigeschaltet für {0} Minuten!", decoded.Minutes));
        }
    }

    /// <summary>Title and explanation for the lock screen (like on the PC, with "Handy" wording).</summary>
    public static (string Title, string Text) BlockText(ChildPolicy child, Evaluation eval)
    {
        var rule = child.Days.Count == 7 ? child.Days[(int)eval.Day.DayOfWeek] : DayRule.Unrestricted;
        var l = child.Language;
        var culture = Languages.Culture(l);
        return eval.Reason switch
        {
            BlockReason.LockedByParent => (L.In(l, "Das Handy ist gerade gesperrt"), L.In(l, "{0}, deine Eltern haben das Handy gesperrt.", child.Name)),
            BlockReason.PracticeFirst => (L.In(l, "Erst üben, dann geht's los"), L.In(l, "{0}, löse zuerst eine Übung – danach beginnt deine Handyzeit.", child.Name)),
            BlockReason.OutsideWindow => (L.In(l, "Jetzt ist keine Handyzeit"),
                rule.WindowStart is { } a && rule.WindowEnd is { } b
                    ? L.In(l, "{0}, heute darfst du von {1} bis {2} Uhr aufs Handy.", child.Name, a.ToString("t", culture), b.ToString("t", culture))
                    : L.In(l, "{0}, jetzt ist keine Handyzeit.", child.Name)),
            _ => (L.In(l, "Deine Handyzeit für heute ist vorbei"), L.In(l, "{0}, für heute ist deine Zeit vorbei. Morgen geht es weiter!", child.Name)),
        };
    }

    /// <summary>Event text for the parents – the same texts as from the PCs, translated on the website.</summary>
    private static LocText EventText(BlockReason reason) => reason switch
    {
        BlockReason.LockedByParent => LocText.Of("Von den Eltern gesperrt – Sperrbildschirm"),
        BlockReason.PracticeFirst => LocText.Of("Erst Übungen lösen – Sperrbildschirm"),
        BlockReason.OutsideWindow => LocText.Of("Außerhalb der Handyzeit – Sperrbildschirm"),
        _ => LocText.Of("Bildschirmzeit aufgebraucht – Sperrbildschirm"),
    };

    // ---------- foreground app ----------

    private static bool IsDialer(Context ctx, string? pkg) =>
        pkg is not null && ((global::Android.Telecom.TelecomManager?)ctx.GetSystemService(Context.TelecomService))?.DefaultDialerPackage == pkg;

    /// <summary>Last app that came to the front (usage events; needs "usage access", granted during setup).</summary>
    private void RefreshForeground(Context ctx)
    {
        var usm = (UsageStatsManager?)ctx.GetSystemService(Context.UsageStatsService);
        if (usm is null) return;
        var now = Java.Lang.JavaSystem.CurrentTimeMillis();
        var from = _usageQueriedTo == 0 ? now - 60_000 : _usageQueriedTo;
        var events = usm.QueryEvents(from, now);
        if (events is null) return;
        var e = new UsageEvents.Event();
        while (events.HasNextEvent)
        {
            events.GetNextEvent(e);
            if (e.EventType == UsageEventType.ActivityResumed) _foreground = e.PackageName;
        }
        _usageQueriedTo = now;
    }
}
