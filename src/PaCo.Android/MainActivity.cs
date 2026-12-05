using Android.App;
using Android.Content;
using Android.Content.PM;
using Android.Graphics;
using Android.OS;
using Android.Text;
using Android.Views;
using Android.Widget;
using PaCo.Shared;

namespace PaCo.Android;

/// <summary>
/// The only screen of the child app: setup (device owner, connect with the server, choose the child), then the
/// child's view – time left or the lock screen, unlock code, and ALWAYS the emergency buttons.
/// </summary>
[Activity(Name = "app.paco.child.MainActivity", Label = "PaCo", MainLauncher = true, LaunchMode = LaunchMode.SingleTask, Exported = true,
    ConfigurationChanges = ConfigChanges.Orientation | ConfigChanges.ScreenSize | ConfigChanges.KeyboardHidden)]
public sealed class MainActivity : Activity
{
    private LinearLayout _col = null!;
    private readonly Handler _ui = new(Looper.MainLooper!);
    private bool _visible;

    protected override void OnCreate(Bundle? savedInstanceState)
    {
        base.OnCreate(savedInstanceState);
        if (Owner.IsOwner) Owner.ApplyProtections();
        RememberSetup(Intent);
        GuardService.Start(this);
    }

    /// <summary>Server and code from the USB setup script – kept so the pairing screen is filled in after "dpm set-device-owner".</summary>
    private static void RememberSetup(Intent? intent)
    {
        var server = intent?.GetStringExtra("server");
        var code = intent?.GetStringExtra("code");
        if (string.IsNullOrWhiteSpace(server) || string.IsNullOrWhiteSpace(code)) return;
        var g = Guard.Instance;
        lock (g.Gate)
        {
            if (g.State.Device is not null) return;
            g.State.Setup = new PendingSetup { ServerUrl = server.Trim().TrimEnd('/'), Code = code.Trim(), FromUsb = true };
        }
        g.SaveIfNeeded(force: true);
    }

    protected override void OnNewIntent(Intent? intent)
    {
        base.OnNewIntent(intent);
        Intent = intent;
        RememberSetup(intent);
    }

    protected override void OnResume()
    {
        base.OnResume();
        _visible = true;
        Guard.Instance.Changed += OnChanged;
        Render();
    }

    protected override void OnPause()
    {
        _visible = false;
        Guard.Instance.Changed -= OnChanged;
        base.OnPause();
    }

    private DateTime _lastRender;

    private void OnChanged()
    {
        // At most once a second, and never while the child is typing a code.
        if (DateTime.UtcNow - _lastRender < TimeSpan.FromSeconds(1)) return;
        _ui.Post(() => { if (_visible && CurrentFocus is not EditText) Render(); });
    }

    private void Render()
    {
        _lastRender = DateTime.UtcNow;
        var scroll = new ScrollView(this) { FillViewport = true };
        _col = new LinearLayout(this) { Orientation = Orientation.Vertical };
        _col.SetPadding(Dp(24), Dp(32), Dp(24), Dp(24));
        scroll.AddView(_col);
        var g = Guard.Instance;
        if (!Owner.IsOwner) RenderNotOwner();
        else if (g.State.Device is null) RenderPairing();
        else if (g.Child is null) RenderWaiting();
        else RenderChild(g.Child);
        SetContentView(scroll);
    }

    // ---------- setup ----------

    private void RenderNotOwner()
    {
        Heading(L.T("PaCo einrichten"));
        Text(L.T("Damit PaCo dieses Handy schützen kann, muss es als Geräteverwaltung eingerichtet werden. Das geht einmalig per USB vom PC aus oder nach dem Zurücksetzen des Handys per QR-Code. Die Anleitung steht auf der PaCo-Website unter „Geräte“ → „Handy hinzufügen“."));
        RenderEmergency(null);
    }

    private void RenderPairing()
    {
        Heading(L.T("Mit eurem PaCo-Server verbinden"));
        Text(L.T("Auf der PaCo-Website unter „Geräte“ ein neues Gerät hinzufügen und hier die Server-Adresse und den Kopplungscode eintippen."));
        // Prefilled from the setup QR code or the USB setup script (only filled in – connecting needs a tap).
        var setup = Guard.Instance.State.Setup;
        var server = Field(L.T("Server-Adresse (https://…)"), InputTypes.ClassText | InputTypes.TextVariationUri);
        server.Text = setup?.ServerUrl ?? "";
        var code = Field(L.T("Kopplungscode"), InputTypes.ClassText | InputTypes.TextFlagCapCharacters);
        code.Text = setup?.Code ?? "";
        var status = Text("");
        Button? connect = null;
        connect = AddButton(L.T("Verbinden"), async () =>
        {
            var url = server.Text?.Trim().TrimEnd('/') ?? "";
            if (!url.Contains("://")) url = "https://" + url;
            if (!Api.ServerUrlAllowed(url)) { status.Text = L.T("Die Serveradresse muss mit https:// beginnen."); return; }
            connect!.Enabled = false;
            status.Text = L.T("Verbinde …");
            try
            {
                var resp = await Provisioning.PairAsync(url, code.Text?.Trim() ?? "", CancellationToken.None);
                RenderChooseChild(resp.Children);
            }
            catch (Exception ex)
            {
                status.Text = ex.Message;
                connect.Enabled = true;
            }
        });
    }

    /// <summary>Whose phone is this? Existing child from the website or a new one.</summary>
    private void RenderChooseChild(IReadOnlyList<ChildRef> children)
    {
        _col.RemoveAllViews();
        Heading(L.T("Wem gehört dieses Handy?"));
        var group = new RadioGroup(this);
        foreach (var c in children) group.AddView(new RadioButton(this) { Text = c.Name, Tag = c.Id.ToString(), Id = View.GenerateViewId() });
        var newChild = new RadioButton(this) { Text = L.T("Neues Kind"), Id = View.GenerateViewId() };
        group.AddView(newChild);
        _col.AddView(group);
        var name = Field(L.T("Name des Kindes"), InputTypes.ClassText | InputTypes.TextFlagCapWords);
        var status = Text("");
        AddButton(L.T("Fertig"), async () =>
        {
            var chosen = group.FindViewById<RadioButton>(group.CheckedRadioButtonId);
            if (chosen is null) { status.Text = L.T("Bitte ein Kind auswählen."); return; }
            var assignment = chosen == newChild
                ? new AccountAssignment { Sid = Guard.PhoneSid, NewChildName = name.Text?.Trim() }
                : new AccountAssignment { Sid = Guard.PhoneSid, ChildId = Guid.Parse((string)chosen.Tag!) };
            if (chosen == newChild && string.IsNullOrWhiteSpace(assignment.NewChildName)) { status.Text = L.T("Bitte einen Namen eingeben."); return; }
            try
            {
                var dev = Guard.Instance.State.Device!;
                using var api = new Api(dev.ServerUrl, dev);
                await api.AssignAsync(new AssignRequest { Assignments = [assignment] });
                await Syncer.SyncOnceAsync(this, CancellationToken.None);
                Render();
            }
            catch (Exception ex) { status.Text = ex.Message; }
        });
    }

    private void RenderWaiting()
    {
        Heading(L.T("Fast fertig"));
        Text(L.T("Das Handy ist verbunden. Auf der PaCo-Website unter „Geräte“ das Handy einem Kind zuordnen – dann gelten die Regeln sofort."));
        RenderEmergency(null);
    }

    // ---------- child ----------

    private void RenderChild(ChildPolicy child)
    {
        var g = Guard.Instance;
        var eval = g.LastEvaluation;
        var lang = child.Language;
        if (eval is { Allowed: false } blocked)
        {
            var (title, text) = Guard.BlockText(child, blocked);
            Heading(title);
            Text(text);
            Text(L.In(lang, "Telefonieren und SMS gehen immer – unten findest du deine wichtigsten Kontakte."));
            RenderLearning(lang);
            RenderCode(lang);
        }
        else
        {
            Heading(L.In(lang, "Hallo {0}!", child.Name));
            Text(eval?.RemainingSeconds is { } left
                ? L.In(lang, "Noch {0} Minuten Handyzeit heute.", (int)Math.Ceiling(left / 60.0))
                : L.In(lang, "Heute ist deine Handyzeit nicht begrenzt."));
            foreach (var (name, groupLeft) in g.GroupsLeft)
                Text(groupLeft == 0
                    ? L.In(lang, "Deine Zeit für „{0}“ ist für heute aufgebraucht.", name)
                    : L.In(lang, "Noch {0} Min für „{1}“", (groupLeft + 59) / 60, name));
            RenderCode(lang);
        }
        if (g.WaitingApps.Count > 0)
        {
            Header(L.In(lang, "Warten auf Erlaubnis"));
            Text(L.In(lang, "Diese Apps sind pausiert, bis deine Eltern sie erlauben: {0}", string.Join(", ", g.WaitingApps)));
        }
        RenderEmergency(child);
    }

    /// <summary>Phone time over, but learning apps may still be used (if the parents allowed learning after the time).</summary>
    private void RenderLearning(string lang)
    {
        var g = Guard.Instance;
        if (g.LearningApps.Count == 0)
        {
            if (g.LearningLeft == 0 && g.Child?.LearningAfterExpiry == true) Text(L.In(lang, "Lernzeit für heute aufgebraucht"));
            return;
        }
        Header(L.In(lang, "Lernmodus"));
        if (g.LearningLeft is { } left)
            Text(left <= 60 ? L.In(lang, "Noch 1 Minute Lernzeit") : L.In(lang, "Noch {0} Minuten Lernzeit", (left + 59) / 60));
        foreach (var (package, label) in g.LearningApps)
        {
            var launch = PackageManager?.GetLaunchIntentForPackage(package);
            if (launch is null) continue;
            AddButton(label, () => { StartActivity(launch); return Task.CompletedTask; });
        }
    }

    private void RenderCode(string lang)
    {
        Header(L.In(lang, "Code von deinen Eltern"));
        var code = Field(L.In(lang, "Code eingeben"), InputTypes.ClassText | InputTypes.TextFlagCapCharacters);
        var status = Text("");
        AddButton(L.In(lang, "Freischalten"), () =>
        {
            var (ok, msg) = Guard.Instance.RedeemCode(code.Text ?? "");
            status.Text = msg;
            if (ok)
            {
                code.Text = "";
                Guard.Instance.Tick(this, 0);
                _ui.PostDelayed(Render, 1500);
            }
            return Task.CompletedTask;
        });
    }

    /// <summary>Emergency numbers of the country and the parents' emergency contacts – shown in every state.</summary>
    private void RenderEmergency(ChildPolicy? child)
    {
        var lang = child?.Language ?? L.Lang;
        Header(L.In(lang, "Im Notfall"));
        var row = new LinearLayout(this) { Orientation = Orientation.Horizontal };
        foreach (var (number, label) in Emergency.Numbers(this))
        {
            var b = new Button(this) { Text = label == number ? $"☎ {number}" : $"☎ {number} {label}" };
            b.SetBackgroundColor(Color.ParseColor("#B3261E"));
            b.SetTextColor(Color.White);
            b.Click += (_, _) => StartActivity(Emergency.DialIntent(number));
            row.AddView(b, new LinearLayout.LayoutParams(0, ViewGroup.LayoutParams.WrapContent, 1f) { MarginEnd = Dp(6) });
        }
        _col.AddView(row);
        foreach (var c in child?.EmergencyContacts ?? [])
        {
            var line = new LinearLayout(this) { Orientation = Orientation.Horizontal };
            line.SetPadding(0, Dp(6), 0, 0);
            var name = new TextView(this) { Text = c.Name };
            name.SetTextSize(global::Android.Util.ComplexUnitType.Sp, 17);
            line.AddView(name, new LinearLayout.LayoutParams(0, ViewGroup.LayoutParams.WrapContent, 1f) { Gravity = GravityFlags.CenterVertical });
            var call = new Button(this) { Text = L.In(lang, "Anrufen") };
            call.Click += (_, _) => StartActivity(Emergency.CallIntent(c.Number));
            var sms = new Button(this) { Text = L.In(lang, "SMS") };
            sms.Click += (_, _) => StartActivity(Emergency.SmsIntent(c.Number));
            line.AddView(call);
            line.AddView(sms);
            _col.AddView(line);
        }
    }

    // ---------- tiny view helpers ----------

    private int Dp(int v) => (int)(v * Resources!.DisplayMetrics!.Density);

    private void Heading(string text)
    {
        var t = new TextView(this) { Text = text };
        t.SetTextSize(global::Android.Util.ComplexUnitType.Sp, 24);
        t.SetTypeface(t.Typeface, TypefaceStyle.Bold);
        t.SetPadding(0, 0, 0, Dp(12));
        _col.AddView(t);
    }

    private void Header(string text)
    {
        var t = new TextView(this) { Text = text };
        t.SetTextSize(global::Android.Util.ComplexUnitType.Sp, 18);
        t.SetTypeface(t.Typeface, TypefaceStyle.Bold);
        t.SetPadding(0, Dp(24), 0, Dp(6));
        _col.AddView(t);
    }

    private TextView Text(string text)
    {
        var t = new TextView(this) { Text = text };
        t.SetTextSize(global::Android.Util.ComplexUnitType.Sp, 16);
        t.SetPadding(0, Dp(4), 0, Dp(4));
        _col.AddView(t);
        return t;
    }

    private EditText Field(string hint, InputTypes type)
    {
        var e = new EditText(this) { Hint = hint, InputType = type };
        e.SetSingleLine(true);
        _col.AddView(e);
        return e;
    }

    private Button AddButton(string text, Func<Task> onClick)
    {
        var b = new Button(this) { Text = text };
        b.Click += async (_, _) => await onClick();
        _col.AddView(b);
        return b;
    }
}
