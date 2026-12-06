using Android.App;
using Android.App.Usage;
using Android.Media;
using Android.Content;
using Android.OS;
using PaCo.Shared;
using PaCo.Shared.I18n;

namespace PaCo.Android;

/// <summary>
/// PaCo's brain on the phone (one instance per process): signed rules, tamper-resistant clock, time accounting and
/// pausing apps. The phone has exactly one "account" (<see cref="PhoneSid"/>), mapped to one child on the website.
/// </summary>
internal sealed partial class Guard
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
    private HashSet<string> _browsers = new(StringComparer.Ordinal);
    private DateTimeOffset _labelsAt;

    /// <summary>When a blocked site (key: site) or chatbot (key: day|bot) was last reported – no flood of events.</summary>
    private readonly Dictionary<string, DateTimeOffset> _webReported = new(StringComparer.Ordinal);
    /// <summary>When PaCo last started the web filter itself (elapsed realtime, ms).</summary>
    private long _filterStartAt = -60_000;
    private string? _foreground;
    private long _usageQueriedTo;
    private double _fraction;
    private bool _wasAllowed = true;
    private bool _dirty;

    public Evaluation? LastEvaluation { get; private set; }

    /// <summary>Apps (names) paused because the parents have not allowed them (yet).</summary>
    public IReadOnlyList<string> WaitingApps { get; private set; } = [];

    /// <summary>Time groups with a daily limit: name and seconds left today.</summary>
    public IReadOnlyList<(string Name, long Left)> GroupsLeft { get; private set; } = [];

    /// <summary>Learning apps the child may open right now although the phone time is over.</summary>
    public IReadOnlyList<(string Package, string Label)> LearningApps { get; private set; } = [];

    /// <summary>Learning time left today (null = not limited).</summary>
    public long? LearningLeft { get; private set; }

    /// <summary>Since when the parents want the alarm for the current lock (elapsed realtime, ms) – for its grace time,
    /// so a task set while the phone is already locked still leaves time to put it away.</summary>
    private long? _alarmWantedAt;

    private DateOnly _warnDay;
    private readonly HashSet<string> _warned = new(StringComparer.Ordinal);
    private const string WarnChannel = "warnings";
    private static readonly int[] WarnAt = [300, 60];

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
        DnsVpn.Lookup = OnLookup;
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

        if (DateTimeOffset.UtcNow - _labelsAt > TimeSpan.FromMinutes(5))
        {
            _labels = Owner.LaunchableApps();
            _browsers = Owner.Browsers();
            _labelsAt = DateTimeOffset.UtcNow;
        }
        // Time groups the app in front belongs to (the app's name stands in for the PC's program description, so a
        // learning group only counts the app the parents picked from the list).
        var fg = _foreground is { } f && !neverPause.Contains(f) ? f : null;
        var groups = inUse && fg is not null && child.Groups.Count > 0
            ? TimeGroups.Matching(child.Groups, fg, _labels.GetValueOrDefault(fg, fg), null) : [];

        Evaluation eval;
        bool justBlocked;
        long? learningLeft;
        List<TimeGroup> exhausted;
        List<(TimeGroup Group, long Left)> limits;
        IReadOnlyList<WebTopic> topics;
        lock (Gate)
        {
            var now = Now();
            var tz = FamilyClock.Resolve(Policy.TimeZoneId);
            var day = FamilyClock.Day(now, tz);
            var usage = State.UsageFor(child.ChildId, day);
            eval = TimeRules.Evaluate(child, usage, now, tz);
            var learningApp = groups.Any(g => g.Kind == TimeGroupKind.Free);
            // Learning after the time is up: a learning app in front while the phone is otherwise locked.
            var learningMode = !eval.Allowed && learningApp
                && TimeGroups.LearningModeAvailable(child, eval, TimeGroups.LearningSecondsLeft(child, usage, day));
            if (inUse && (eval.Allowed || learningMode))
            {
                _fraction += elapsedSeconds;
                var whole = (long)_fraction;
                if (whole > 0)
                {
                    _fraction -= whole;
                    // Learning apps use up no phone time while the day's learning time lasts; after that they count like
                    // anything else. Every group the app belongs to counts its own time.
                    if (learningMode || (learningApp && TimeGroups.LearningSecondsLeft(child, usage, day) is not <= 0))
                        usage.Groups[TimeGroups.LearningBudgetId] = usage.Groups.GetValueOrDefault(TimeGroups.LearningBudgetId) + whole;
                    else
                        TimeRules.Charge(usage, eval, whole);
                    foreach (var g in groups) usage.Groups[g.Id] = usage.Groups.GetValueOrDefault(g.Id) + whole;
                    if (fg is not null)
                    {
                        if (!usage.Apps.TryGetValue(fg, out var app)) usage.Apps[fg] = app = new AppUsage { DisplayName = _labels.GetValueOrDefault(fg, fg) };
                        app.Seconds += whole;
                    }
                    _dirty = true;
                    eval = TimeRules.Evaluate(child, usage, now, tz);
                }
            }
            learningLeft = TimeGroups.LearningSecondsLeft(child, usage, day);
            limits = child.Paused ? [] : child.Groups
                .Select(g => (Group: g, Left: TimeGroups.SecondsLeft(g, usage, child.GroupSecondsElsewhere, day)))
                .Where(x => x.Left is not null).Select(x => (x.Group, x.Left!.Value)).ToList();
            exhausted = limits.Where(x => x.Left == 0).Select(x => x.Group).ToList();
            topics = WebTopics.Blocked(child, usage, now);
            justBlocked = _wasAllowed && !eval.Allowed;
            if (justBlocked)
                State.AddEvent(DeviceEventKind.Locked, EventText(eval.Reason), child.ChildId);
            _wasAllowed = eval.Allowed;
            LastEvaluation = eval;
        }
        var canLearn = TimeGroups.LearningModeAvailable(child, eval, learningLeft);
        GroupsLeft = limits.Select(x => (x.Group.Name, x.Left)).ToList();
        LearningLeft = learningLeft;
        LearningApps = canLearn
            ? _labels.Where(a => TimeGroups.IsLearningApp(child, a.Key, a.Value) && !exhausted.Any(g => g.Apps.Contains(a.Key, StringComparer.OrdinalIgnoreCase)))
                .Select(a => (a.Key, a.Value)).OrderBy(a => a.Value, StringComparer.CurrentCultureIgnoreCase).ToList()
            : [];
        if (inUse) Warn(ctx, child, eval, groups, limits, learningLeft, canLearn && LearningApps.Any(a => a.Package == fg));

        // Which apps are paused: everything (except the emergency apps) when time is up – learning apps excepted while
        // learning is possible –, apps of groups whose time is used up, apps the parents blocked, and apps they have not allowed.
        var pause = new HashSet<string>(StringComparer.Ordinal);
        if (!eval.Allowed)
            pause.UnionWith(_labels.Keys.Where(p => !LearningApps.Any(a => a.Package == p)));
        foreach (var g in exhausted)
            pause.UnionWith(_labels.Keys.Where(p => g.Apps.Contains(p, StringComparer.OrdinalIgnoreCase)));
        // Blocked on the website (the same list as for the PCs – only installed apps of this phone count).
        if (child.BlockedApps.Count > 0 && !child.Paused)
            pause.UnionWith(_labels.Keys.Where(p => child.BlockedApps.Contains(p, StringComparer.OrdinalIgnoreCase)));
        // Apps of blocked topics (e.g. social networks) – unless opened with a topic code; adult content via the family DNS filter.
        foreach (var t in topics)
            pause.UnionWith(_labels.Keys.Where(p => t.PhoneApps.Contains(p, StringComparer.OrdinalIgnoreCase)));
        // AI chatbot apps: paused if the parents block chatbots, reported once a day if they want to know.
        if (child.Web.AiChatbots == AiChatbotMode.Block && !child.Paused)
            pause.UnionWith(_labels.Keys.Where(AiChatbots.IsPhoneApp));
        else if (child.Web.AiChatbots == AiChatbotMode.Report && !child.Paused && inUse && fg is not null && AiChatbots.IsPhoneApp(fg))
            ReportWeb(child, DeviceEventKind.AiChatbot, fg, LocText.Of("KI-Chatbot benutzt: {0}", _labels.GetValueOrDefault(fg, fg)));
        ApplyWebFilter(ctx, child, topics, exhausted);
        CheckAlertAccess(ctx, child);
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

        // Lock alarm (if the parents want it): after a short grace, while the locked phone is on and unlocked – never
        // during a call, never while a learning app is used. Locking the screen or switching off ends it.
        var wanted = AlarmSound.Wanted(child, eval);
        if (wanted) _alarmWantedAt ??= SystemClock.ElapsedRealtime(); else _alarmWantedAt = null;
        var audio = (AudioManager?)ctx.GetSystemService(Context.AudioService);
        var inCall = audio?.Mode is Mode.InCall or Mode.InCommunication or Mode.Ringtone || IsDialer(ctx, _foreground);
        var alarm = wanted && pm.IsInteractive && !km.IsKeyguardLocked && !inCall
            && !(canLearn && LearningApps.Any(a => a.Package == _foreground))
            && _alarmWantedAt is { } wantedAt && SystemClock.ElapsedRealtime() - wantedAt >= AlarmSound.GraceSeconds * 1000L;
        if (alarm && !AlarmPlayer.Playing)
            lock (Gate) State.AddEvent(DeviceEventKind.Locked, LocText.Of("Alarm: das gesperrte Gerät blieb an"), child.ChildId);
        AlarmPlayer.Set(ctx, alarm);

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

    /// <summary>
    /// The web rules of the PC on the phone: the DNS filter (every app; blocked sites, SafeSearch, family filter) and
    /// the browser policies (Chrome, Edge – also single pages, no incognito). Blocked topics and the sites of time groups
    /// whose time is used up count, as on the PC.
    /// </summary>
    private void ApplyWebFilter(Context ctx, ChildPolicy child, IReadOnlyList<WebTopic> topics, List<TimeGroup> exhausted)
    {
        var web = WebTopics.Apply(child.Web, topics);
        if (exhausted.Any(g => g.Sites.Count > 0))
            web = web with { BlockedSites = web.BlockedSites.Concat(exhausted.SelectMany(g => g.Sites)).Distinct(StringComparer.OrdinalIgnoreCase).ToList() };
        DnsVpn.SetRules(DnsRules.From(web));
        Owner.SetFilter(true);
        if (!DnsVpn.Running && SystemClock.ElapsedRealtime() - _filterStartAt > 60_000)
        {
            _filterStartAt = SystemClock.ElapsedRealtime();
            DnsVpn.Start(ctx);
        }
        Owner.SetBrowserPolicies(web);
        // Adult content: the filter asks the family resolver. Only if the filter does not come up does "Private DNS"
        // stand in (with it, Android would ask that server directly and skip the filter).
        Owner.SetFamilyDns(web.FamilyDns && !DnsVpn.Running && SystemClock.ElapsedRealtime() - _filterStartAt > 20_000);
    }

    /// <summary>The DNS filter saw a blocked site or a chatbot – reported only if a browser is in front (not apps in the background).</summary>
    private void OnLookup(DnsDecision d)
    {
        var child = Child;
        if (child is null || child.Paused || _foreground is not { } fg || !_browsers.Contains(fg)) return;
        if (d.Verdict == DnsVerdict.Block && d.Site is { } site)
            ReportWeb(child, DeviceEventKind.SiteBlocked, site, LocText.Of("Gesperrte Website aufgerufen: {0}", site));
        else if (d.Chatbot is { } bot)
            ReportWeb(child, DeviceEventKind.AiChatbot, bot, LocText.Of("KI-Chatbot benutzt: {0}", bot));
    }

    /// <summary>Blocked sites at most every 10 minutes per site, chatbots once a day each (as on the PC).</summary>
    private void ReportWeb(ChildPolicy child, DeviceEventKind kind, string what, LocText text)
    {
        lock (Gate)
        {
            var now = Now();
            var perDay = kind == DeviceEventKind.AiChatbot;
            var key = perDay ? $"{FamilyClock.DayKey(FamilyClock.Day(now, FamilyClock.Resolve(Policy?.TimeZoneId ?? "")))}|{what}" : what;
            if (_webReported.TryGetValue(key, out var at) && (perDay || now - at < TimeSpan.FromMinutes(10))) return;
            if (_webReported.Count > 500) _webReported.Clear();
            _webReported[key] = now;
            State.AddEvent(kind, text, child.ChildId);
            _dirty = true;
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
            var lang = child.Language;
            if (string.IsNullOrEmpty(child.UnlockKey)) return (false, L.In(lang, "Der Code stimmt nicht. Noch {0} Versuch(e).", UnlockThrottle.FreeAttempts - throttle.FailedAttempts));
            var r = CodeRedeemer.Redeem(Convert.FromBase64String(child.UnlockKey), child, State.UsageFor(child.ChildId, day), day, now, code);
            if (r.Outcome == RedeemOutcome.Wrong)
            {
                throttle.RegisterFailure(now);
                State.AddEvent(DeviceEventKind.UnlockFailed, LocText.Of("Falscher Freischaltcode eingegeben"), child.ChildId);
                SaveIfNeeded(force: true);
                var left = UnlockThrottle.FreeAttempts - throttle.FailedAttempts;
                return (false, left > 0 ? L.In(lang, "Der Code stimmt nicht. Noch {0} Versuch(e).", left) : L.In(lang, "Der Code stimmt nicht. Eingabe vorübergehend gesperrt."));
            }
            if (r.Outcome == RedeemOutcome.AlreadyUsed) return (false, L.In(lang, "Dieser Code wurde schon benutzt."));
            if (r.Outcome == RedeemOutcome.NotAllowed) return (false, L.In(lang, "Dieses Thema kann nicht mit einem Code geöffnet werden."));
            throttle.RegisterSuccess();
            State.AddEvent(DeviceEventKind.Unlocked, CodeEvent(r), child.ChildId);
            _dirty = true;
            SaveIfNeeded(force: true);
            if (r.Outcome == RedeemOutcome.Task) GuardService.SyncSoon(); // the other devices are freed right away too
            return (true, CodeText(lang, r));
        }
    }

    /// <summary>For the parents' log (the same texts as from the PCs, translated on the website).</summary>
    private static LocText CodeEvent(Redeemed r) => r.Outcome switch
    {
        RedeemOutcome.Task => LocText.Of("Aufgabe erledigt (Code eingegeben): {0}", r.TaskTitle ?? ""),
        RedeemOutcome.Topic when r.Minutes == 0 => LocText.Of("Thema mit Code geöffnet: {0} – für den Rest des Tages", r.Topic!.Name),
        RedeemOutcome.Topic => LocText.Of("Thema mit Code geöffnet: {0} – für {1} Minuten", r.Topic!.Name, r.Minutes),
        _ when r.Minutes == 0 => LocText.Of("Freischaltcode eingelöst: für den Rest des Tages"),
        _ => LocText.Of("Freischaltcode eingelöst: für {0} Minuten", r.Minutes),
    };

    private static string CodeText(string lang, Redeemed r) => r.Outcome switch
    {
        RedeemOutcome.Task => L.In(lang, "Aufgabe erledigt – danke! Alles ist wieder frei."),
        RedeemOutcome.Topic when r.Minutes == 0 => L.In(lang, "„{0}“ ist für den Rest des Tages offen.", SharedText.T(lang, r.Topic!.Name)),
        RedeemOutcome.Topic => L.In(lang, "„{0}“ ist jetzt {1} Minuten lang offen.", SharedText.T(lang, r.Topic!.Name), r.Minutes),
        _ when r.Minutes == 0 => L.In(lang, "Freigeschaltet für den Rest des Tages!"),
        _ => L.In(lang, "Freigeschaltet für {0} Minuten!", r.Minutes),
    };

    /// <summary>Title and explanation for the lock screen (like on the PC, with "Handy" wording).</summary>
    public static (string Title, string Text) BlockText(ChildPolicy child, Evaluation eval)
    {
        var rule = child.Days.Count == 7 ? child.Days[(int)eval.Day.DayOfWeek] : DayRule.Unrestricted;
        var l = child.Language;
        var culture = Languages.Culture(l);
        return eval.Reason switch
        {
            BlockReason.LockedByParent => (L.In(l, "Das Handy ist gerade gesperrt"), L.In(l, "{0}, deine Eltern haben das Handy gesperrt.", child.Name)),
            BlockReason.TaskOpen => (L.In(l, "Aufgabe: {0}", child.Task?.Title ?? ""),
                L.In(l, "{0}, erledige zuerst deine Aufgabe. Danach gib den Code der Aufgabe hier ein.", child.Name)),
            BlockReason.PracticeFirst => (L.In(l, "Erst üben, dann geht's los"), L.In(l, "{0}, löse zuerst eine Übung – danach beginnt deine Handyzeit.", child.Name)),
            BlockReason.OutsideWindow => (L.In(l, "Jetzt ist keine Handyzeit"),
                rule.WindowStart is { } a && rule.WindowEnd is { } b
                    ? L.In(l, "{0}, heute darfst du von {1} bis {2} Uhr aufs Handy.", child.Name, a.ToString("t", culture), b.ToString("t", culture))
                    : L.In(l, "{0}, jetzt ist keine Handyzeit.", child.Name)),
            _ => (L.In(l, "Deine Handyzeit für heute ist vorbei"), L.In(l, "{0}, für heute ist deine Zeit vorbei. Morgen geht es weiter!", child.Name)),
        };
    }

    /// <summary>
    /// Warnings 5 and 1 minute before the end – of the phone time, of a group the app in front belongs to, and of the
    /// learning time while learning after the phone time. Shown as a notification (the same texts as on the PC).
    /// </summary>
    private void Warn(Context ctx, ChildPolicy child, Evaluation eval, List<TimeGroup> inFront,
        List<(TimeGroup Group, long Left)> limits, long? learningLeft, bool learning)
    {
        if (child.Paused) return;
        if (_warnDay != eval.Day) { _warnDay = eval.Day; _warned.Clear(); }
        var lang = child.Language;
        if (eval.Allowed && eval.RemainingSeconds is { } rem)
            Once("total", rem, m => (m == 1 ? L.In(lang, "Noch 1 Minute") : L.In(lang, "Noch {0} Minuten", m),
                L.In(lang, "Danach wird der Bildschirm gesperrt. Speichere jetzt dein Spiel oder deine Arbeit.")));
        foreach (var (g, left) in limits.Where(x => inFront.Any(f => f.Id == x.Group.Id)))
            Once("group|" + g.Id, left, m => (L.In(lang, "Noch {0} Min für „{1}“", m, g.Name), L.In(lang, "Danach ist „{0}“ für heute vorbei.", g.Name)));
        if (learning && learningLeft is { } ll)
            Once("learn", ll, m => (m == 1 ? L.In(lang, "Noch 1 Minute Lernzeit") : L.In(lang, "Noch {0} Minuten Lernzeit", m),
                L.In(lang, "Danach ist der Lernmodus für heute vorbei. Speichere jetzt deine Arbeit.")));

        void Once(string key, long left, Func<long, (string Title, string Text)> text)
        {
            // Time given again (code, more minutes from the parents): warn again later.
            foreach (var t in WarnAt) if (left > t + 60) _warned.Remove($"{key}|{t}");
            foreach (var t in WarnAt)
            {
                if (left > t || left == 0 || _warned.Contains($"{key}|{t}")) continue;
                // One warning per threshold reached; starting at 50 s left marks both at once.
                foreach (var u in WarnAt.Where(u => left <= u)) _warned.Add($"{key}|{u}");
                var (title, body) = text(Math.Max(1, (left + 59) / 60));
                Notify(ctx, key, title, body);
                break;
            }
        }
    }

    private static void Notify(Context ctx, string key, string title, string text)
    {
        var nm = (NotificationManager?)ctx.GetSystemService(Context.NotificationService);
        if (nm is null) return;
        nm.CreateNotificationChannel(new NotificationChannel(WarnChannel, L.T("Hinweise zur Zeit"), NotificationImportance.High));
        var n = new Notification.Builder(ctx, WarnChannel)
            .SetSmallIcon(Resource.Drawable.ic_paco)
            .SetContentTitle(title)
            .SetContentText(text)
            .SetStyle(new Notification.BigTextStyle().BigText(text))
            .SetAutoCancel(true)
            .SetContentIntent(PendingIntent.GetActivity(ctx, 0, new Intent(ctx, typeof(MainActivity)), PendingIntentFlags.Immutable))
            .Build();
        // One notification per kind (a newer warning replaces the older one).
        nm.Notify(100 + (key.GetHashCode() & 0x3FF), n);
    }

    /// <summary>Event text for the parents – the same texts as from the PCs, translated on the website.</summary>
    private static LocText EventText(BlockReason reason) => reason switch
    {
        BlockReason.LockedByParent => LocText.Of("Von den Eltern gesperrt – Sperrbildschirm"),
        BlockReason.TaskOpen => LocText.Of("Aufgabe offen – Sperrbildschirm"),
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
