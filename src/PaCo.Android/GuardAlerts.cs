using Android.Content;
using Android.OS;
using PaCo.Shared;
using PaCo.Shared.I18n;

namespace PaCo.Android;

/// <summary>Keyword alarms on the phone: text from notifications and the screen, matched locally like on the PC.</summary>
internal sealed partial class Guard
{
    public const string SourceNotification = "Benachrichtigung";
    public const string SourceScreen = "Bildschirmtext";

    private AlertKeywords.Matcher? _matcher;
    private string? _matcherKey;
    private readonly Dictionary<string, long> _alertDedup = new(StringComparer.Ordinal);
    private long _helpHintAt = long.MinValue / 2;
    private DateOnly _alertsOffDay;
    private long _accessCheckedAt = long.MinValue / 2;

    /// <summary>Screen text is wanted (the accessibility service skips its work otherwise).</summary>
    public bool ScreenTextWanted => Child is { Paused: false, Alerts: { Enabled: true, ScanWindowText: true } } && Owner.IsOwner;

    /// <summary>
    /// Checks a piece of text the child sees (a notification, the screen) for alarm keywords. Only a hit with a short
    /// snippet leaves the phone – never the text itself. Called from the listener threads.
    /// </summary>
    public void ScanText(Context ctx, string app, string? title, string text, string source)
    {
        var child = Child;
        if (child is null || child.Paused || !child.Alerts.Enabled || Policy is null || !Owner.IsOwner) return;
        if (source == SourceScreen && !child.Alerts.ScanWindowText) return;
        var matcher = MatcherFor(child.Alerts);
        if (matcher is null) return;
        var hits = new List<AlertMatch>();
        if (!string.IsNullOrWhiteSpace(title)) hits.AddRange(matcher.Find(title));
        foreach (var m in matcher.Find(text))
            if (!hits.Any(h => h.Keyword == m.Keyword)) hits.Add(m);
        if (hits.Count == 0) return;

        var fresh = new List<AlertReport>();
        lock (Gate)
        {
            var now = Now();
            var mono = SystemClock.ElapsedRealtime();
            foreach (var h in hits.Take(20))
            {
                // The same word in the same app only once per half hour (chat notifications repeat older messages).
                var key = $"{h.Category}|{h.Keyword}|{app}".ToLowerInvariant();
                if (_alertDedup.TryGetValue(key, out var last) && mono - last < 30 * 60_000) continue;
                _alertDedup[key] = mono;
                var report = new AlertReport
                {
                    ChildId = child.ChildId, TimeUtc = now, Category = h.Category, Keyword = Cut(h.Keyword, 100), App = Cut(app, 80),
                    WindowTitle = string.IsNullOrWhiteSpace(title) ? null : Cut(title, 200), Snippet = Cut(h.Snippet, 300), Source = source,
                };
                State.PendingAlerts.Add(report);
                fresh.Add(report);
            }
            if (State.PendingAlerts.Count > 300) State.PendingAlerts.RemoveRange(0, State.PendingAlerts.Count - 300);
            if (_alertDedup.Count > 2000) _alertDedup.Clear();
            _dirty = fresh.Count > 0 || _dirty;
        }
        if (fresh.Count == 0) return;
        SaveIfNeeded(force: true);
        Log.Warn($"Alarm: {string.Join(", ", fresh.Select(f => $"{f.Category}/{f.Keyword} in {f.App}"))}");
        GuardService.SyncSoon();

        // Self-harm: gently show the child where to get help (at most every 30 minutes).
        if (child.Alerts.ShowHelpToChild && fresh.Any(f => f.Category == AlertCategory.SelfHarm)
            && SystemClock.ElapsedRealtime() - _helpHintAt > 30 * 60_000)
        {
            _helpHintAt = SystemClock.ElapsedRealtime();
            Notify(ctx, "help", L.In(child.Language, "Du bist nicht allein 💙"), SharedText.T(child.Language, AlertKeywords.HelpText));
        }
    }

    private AlertKeywords.Matcher? MatcherFor(AlertSettings settings)
    {
        var key = PaCoJson.Serialize(settings);
        lock (Gate)
        {
            if (key != _matcherKey)
            {
                var m = new AlertKeywords.Matcher(settings);
                _matcher = m.IsEmpty ? null : m;
                _matcherKey = key;
            }
            return _matcher;
        }
    }

    /// <summary>
    /// Once a day: tells the parents if the alarms cannot see what they should – notification access or the
    /// accessibility service switched off (both need a tap in the settings, see <see cref="ChatAccess"/>).
    /// </summary>
    private void CheckAlertAccess(Context ctx, ChildPolicy child)
    {
        if (child.Paused || !child.Alerts.Enabled || SystemClock.ElapsedRealtime() - _accessCheckedAt < 60_000) return;
        _accessCheckedAt = SystemClock.ElapsedRealtime();
        var (notifications, screen) = ChatAccess.Status(ctx);
        var missing = !notifications || (child.Alerts.ScanWindowText && !screen);
        if (!missing) return;
        lock (Gate)
        {
            var day = FamilyClock.Day(Now(), FamilyClock.Resolve(Policy?.TimeZoneId ?? ""));
            if (_alertsOffDay == day) return;
            _alertsOffDay = day;
            if (!notifications)
                State.AddEvent(DeviceEventKind.AlertsOff, LocText.Of("PaCo darf die Benachrichtigungen nicht lesen – Alarm-Stichwörter in Chats werden nicht erkannt."), child.ChildId);
            if (child.Alerts.ScanWindowText && !screen)
                State.AddEvent(DeviceEventKind.AlertsOff, LocText.Of("Die PaCo-Bedienungshilfe ist aus – der Text auf dem Bildschirm wird nicht auf Alarm-Stichwörter geprüft."), child.ChildId);
            _dirty = true;
        }
    }

    private static string Cut(string s, int max) => s.Length <= max ? s : s[..max];
}
