using System.Text;
using Android.AccessibilityServices;
using Android.App;
using Android.Content;
using Android.OS;
using Android.Provider;
using Android.Service.Notification;
using Android.Views.Accessibility;

namespace PaCo.Android;

/// <summary>
/// What the keyword alarms can see on the phone. Android lets no app – not even the device owner – switch these on by
/// itself: notification access and the accessibility service each need one tap in the settings (the USB setup script
/// does it via adb). If one is off, the parents get a warning (see <see cref="Guard"/>).
/// </summary>
internal static class ChatAccess
{
    public static ComponentName Listener(Context ctx) => new(ctx, Java.Lang.Class.FromType(typeof(ChatListener)));

    public static ComponentName Screen(Context ctx) => new(ctx, Java.Lang.Class.FromType(typeof(ScreenText)));

    public static (bool Notifications, bool Screen) Status(Context ctx)
    {
        var nm = (NotificationManager?)ctx.GetSystemService(Context.NotificationService);
        var notifications = nm?.IsNotificationListenerAccessGranted(Listener(ctx)) == true;
        var enabled = Settings.Secure.GetString(ctx.ContentResolver, Settings.Secure.EnabledAccessibilityServices) ?? "";
        var me = Screen(ctx);
        var screen = enabled.Split(':').Any(s => ComponentName.UnflattenFromString(s) is { } c && c.Equals(me));
        return (notifications, screen);
    }

    /// <summary>The settings page where PaCo's notification access is switched on.</summary>
    public static Intent NotificationSettings(Context ctx) => Build.VERSION.SdkInt >= BuildVersionCodes.R
        ? new Intent(Settings.ActionNotificationListenerDetailSettings).PutExtra(Settings.ExtraNotificationListenerComponentName, Listener(ctx).FlattenToString())
        : new Intent(Settings.ActionNotificationListenerSettings);

    public static Intent ScreenSettings() => new(Settings.ActionAccessibilitySettings);

    // Shown by Android when the accessibility service is switched on – an Android string resource
    // (Resources/values*/strings.xml, written from the client catalogs by tools/i18n/android_strings.py).
    // i18n-keys:start client
    public const string AccessibilityDescription =
        "PaCo prüft den Text auf dem Bildschirm (Chats, Suchen) auf die Alarm-Stichwörter, die deine Eltern ausgewählt haben. " +
        "Gemeldet wird nur ein Treffer mit kurzem Ausschnitt – sonst wird nichts gespeichert oder gesendet.";
    // i18n-keys:end
}

/// <summary>Reads incoming notifications (chat messages, SMS) and checks their text for alarm keywords.</summary>
[Service(Name = "app.paco.child.ChatListener", Label = "PaCo", Permission = "android.permission.BIND_NOTIFICATION_LISTENER_SERVICE", Exported = false)]
[IntentFilter(["android.service.notification.NotificationListenerService"])]
public sealed class ChatListener : NotificationListenerService
{
    public override void OnNotificationPosted(StatusBarNotification? sbn)
    {
        try
        {
            if (sbn?.Notification is not { } n || sbn.PackageName is not { } pkg || pkg == PackageName) return;
            if ((n.Flags & NotificationFlags.GroupSummary) != 0 || (n.Flags & NotificationFlags.OngoingEvent) != 0) return;
            var extras = n.Extras;
            if (extras is null) return;
            var title = extras.GetCharSequence(Notification.ExtraTitle)?.ToString();
            var text = Text(extras);
            if (text.Length == 0 && string.IsNullOrEmpty(title)) return;
            Guard.Instance.ScanText(this, AppLabel(pkg), title, text, Guard.SourceNotification);
        }
        catch (Exception ex)
        {
            Log.Warn($"Benachrichtigung prüfen: {ex.Message}");
        }
    }

    /// <summary>Message text, long text, lines of a summary and the messages of a chat notification.</summary>
    private static string Text(Bundle extras)
    {
        var sb = new StringBuilder();
        void Add(string? s) { if (!string.IsNullOrWhiteSpace(s) && sb.Length < 20_000) sb.Append(s).Append('\n'); }
        Add(extras.GetCharSequence(Notification.ExtraText)?.ToString());
        Add(extras.GetCharSequence(Notification.ExtraBigText)?.ToString());
        foreach (var line in extras.GetCharSequenceArray(Notification.ExtraTextLines) ?? []) Add(line?.ToString());
#pragma warning disable CA1422 // GetParcelableArray(string): the typed overload needs API 33
        foreach (var m in extras.GetParcelableArray(Notification.ExtraMessages) ?? [])
#pragma warning restore CA1422
            if (m is Bundle b) Add(b.GetCharSequence("text")?.ToString());
        return sb.ToString();
    }

    private string AppLabel(string pkg)
    {
        try { return PackageManager?.GetApplicationLabel(PackageManager.GetApplicationInfo(pkg, 0))?.ToString() ?? pkg; }
        catch (Exception) { return pkg; }
    }
}

/// <summary>
/// The PaCo accessibility service: reads the text on the screen (chats, searches, what the child types) every few
/// seconds while something changes, like the PC reads the active window – only for the keyword check, nothing is stored.
/// </summary>
[Service(Name = "app.paco.child.ScreenText", Label = "PaCo", Permission = "android.permission.BIND_ACCESSIBILITY_SERVICE", Exported = false)]
[IntentFilter(["android.accessibilityservice.AccessibilityService"])]
[MetaData("android.accessibilityservice", Resource = "@xml/accessibility_service")]
public sealed class ScreenText : AccessibilityService
{
    private const int MaxNodes = 800;
    private const int MaxChars = 30_000;
    private const long Interval = 8_000;

    private long _lastScan;
    private string? _lastKey;
    private string _typed = "";

    public override void OnAccessibilityEvent(AccessibilityEvent? e)
    {
        try
        {
            if (e is null || !Guard.Instance.ScreenTextWanted) return;
            var pkg = e.PackageName?.ToString();
            if (pkg is null || pkg == PackageName) return;
            // What the child types (a search, a message) – kept until the next scan, even if it is sent before.
            if (e.EventType == EventTypes.ViewTextChanged && !e.Password)
            {
                var typed = string.Join(" ", (e.Text ?? []).Select(t => t?.ToString()).Where(t => !string.IsNullOrWhiteSpace(t)));
                if (typed.Length > 0) _typed = typed.Length > 2000 ? typed[^2000..] : typed;
            }
            var now = SystemClock.ElapsedRealtime();
            if (now - _lastScan < Interval) return;
            _lastScan = now;
            var text = ReadScreen() + "\n" + _typed;
            _typed = "";
            var key = $"{pkg}|{text.Length}|{text.GetHashCode()}";
            if (key == _lastKey) return;
            _lastKey = key;
            Guard.Instance.ScanText(this, AppLabel(pkg), null, text, Guard.SourceScreen);
        }
        catch (Exception ex)
        {
            Log.Warn($"Bildschirmtext prüfen: {ex.Message}");
        }
    }

    public override void OnInterrupt() { }

    /// <summary>Visible text of the active window, depth-first, bounded by nodes and length. Password fields are skipped.</summary>
    private string ReadScreen()
    {
        var root = RootInActiveWindow;
        if (root is null) return "";
        var sb = new StringBuilder();
        var stack = new Stack<AccessibilityNodeInfo>();
        stack.Push(root);
        var count = 0;
        while (stack.Count > 0 && count < MaxNodes && sb.Length < MaxChars)
        {
            var node = stack.Pop();
            count++;
            if (!node.Password && node.Text?.ToString() is { Length: > 0 } t) sb.Append(t).Append('\n');
            for (var i = node.ChildCount - 1; i >= 0; i--)
                if (node.GetChild(i) is { } c) stack.Push(c);
        }
        return sb.Length > MaxChars ? sb.ToString(0, MaxChars) : sb.ToString();
    }

    private string AppLabel(string pkg)
    {
        try { return PackageManager?.GetApplicationLabel(PackageManager.GetApplicationInfo(pkg, 0))?.ToString() ?? pkg; }
        catch (Exception) { return pkg; }
    }
}
