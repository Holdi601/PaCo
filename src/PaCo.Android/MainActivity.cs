using Android.App;
using Android.Content;
using Android.Content.PM;
using Android.Graphics;
using Android.OS;
using Android.Text;
using Android.Views;
using Android.Widget;
using PaCo.Shared;
using PaCo.Shared.Exercises;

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

    /// <summary>The exercise on screen (null = normal view). While it is shown, nothing re-renders the answers away.</summary>
    private Exercise? _exercise;
    private readonly List<Func<string>> _answers = [];

    private void OnChanged()
    {
        // At most once a second, never while the child is typing a code or doing an exercise.
        if (DateTime.UtcNow - _lastRender < TimeSpan.FromSeconds(1)) return;
        _ui.Post(() => { if (_visible && _exercise is null && CurrentFocus is not EditText) Render(); });
    }

    private ScrollView? _scroll;

    private void Render()
    {
        _lastRender = DateTime.UtcNow;
        // A refresh keeps the place on the page (parents scroll down to "Für die Eltern" while the time ticks).
        var keepY = _exercise is null ? _scroll?.ScrollY ?? 0 : 0;
        var scroll = _scroll = new ScrollView(this) { FillViewport = true };
        _col = new LinearLayout(this) { Orientation = Orientation.Vertical };
        _col.SetPadding(Dp(24), Dp(32), Dp(24), Dp(24));
        scroll.AddView(_col);
        var g = Guard.Instance;
        if (!Owner.IsOwner) RenderNotOwner();
        else if (g.State.Device is null) RenderPairing();
        else if (g.Child is null) RenderWaiting();
        else if (_exercise is not null) RenderExercise(g.Child, _exercise);
        else RenderChild(g.Child);
        SetContentView(scroll);
        if (keepY > 0) scroll.Post(() => scroll.ScrollTo(0, keepY));
    }

    // ---------- setup ----------

    private void RenderNotOwner()
    {
        Heading(L.T("PaCo einrichten"));
        Text(L.T("Damit PaCo dieses Handy schützen kann, muss PaCo fest im Handy eingerichtet werden („Geräteverwaltung“). Das geht auf zwei Wegen: einmal per USB-Kabel vom PC aus oder nach dem Zurücksetzen des Handys mit einem QR-Code. Die Anleitung steht auf der PaCo-Website unter „Geräte“ → „Handy des Kindes hinzufügen“."));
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
            RenderPracticeButton(child, blocked);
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
        RenderAlertSetup(child);
    }

    // ---------- exercises ----------

    /// <summary>Exercises come first and big (parents' wish): the way to more time the child should take.</summary>
    private void RenderPracticeButton(ChildPolicy child, Evaluation eval)
    {
        if (Guard.Instance.PracticeLabel(child, eval) is not { } label) return;
        Text(label);
        var status = new TextView(this);
        var b = new Button(this) { Text = "★  " + L.In(child.Language, "Übung") };
        b.SetTextSize(global::Android.Util.ComplexUnitType.Sp, 22);
        b.SetBackgroundColor(Color.ParseColor("#7C4DC8"));
        b.SetTextColor(Color.White);
        b.SetPadding(0, Dp(14), 0, Dp(14));
        b.Click += (_, _) =>
        {
            var (exercise, message) = Guard.Instance.StartPractice();
            if (exercise is null) { status.Text = message ?? ""; return; }
            _exercise = exercise;
            Render();
        };
        _col.AddView(b, new LinearLayout.LayoutParams(ViewGroup.LayoutParams.MatchParent, ViewGroup.LayoutParams.WrapContent) { TopMargin = Dp(8) });
        _col.AddView(status);
    }

    /// <summary>Exercise view: text to read, questions with choices or input fields, "Fertig".</summary>
    private void RenderExercise(ChildPolicy child, Exercise e)
    {
        var lang = child.Language;
        _answers.Clear();
        Heading(e.Title);
        Text(e.Instruction);
        if (e.Passage is not null)
        {
            var passage = Text(e.Passage);
            passage.SetTextSize(global::Android.Util.ComplexUnitType.Sp, 18);
            passage.SetBackgroundColor(Color.ParseColor("#F1EEF8"));
            passage.SetPadding(Dp(14), Dp(12), Dp(14), Dp(12));
        }
        var n = 1;
        foreach (var q in e.Questions)
        {
            var prompt = Text($"{n++}. {q.Prompt}");
            prompt.SetTypeface(prompt.Typeface, TypefaceStyle.Bold);
            prompt.SetPadding(0, Dp(16), 0, Dp(4));
            if (q.Kind == AnswerKind.Choice && q.Inline)
            {
                // The words of a sentence in a row to tap (Stolperwörter, "tap all nouns").
                var flow = new FlowLayout(this, Dp(6));
                var buttons = new List<ToggleButton>();
                foreach (var o in q.Options)
                {
                    var t = new ToggleButton(this) { Text = o, TextOn = o, TextOff = o, TransformationMethod = null };
                    t.SetMinimumWidth(0);
                    t.SetMinWidth(0);
                    t.CheckedChange += (_, a) =>
                    {
                        if (a.IsChecked && !q.Multiple) foreach (var other in buttons.Where(x => x != t)) other.Checked = false;
                        MarkChosen(t);
                    };
                    buttons.Add(t);
                    flow.AddView(t);
                }
                _col.AddView(flow);
                _answers.Add(() => Answers.Lines(buttons.Where(x => x.Checked).Select(x => x.TextOn!)));
            }
            else if (q.Kind == AnswerKind.Choice && q.Multiple)
            {
                var boxes = q.Options.Select(o => new CheckBox(this) { Text = o }).ToList();
                foreach (var c in boxes) _col.AddView(c);
                _answers.Add(() => Answers.Lines(boxes.Where(c => c.Checked).Select(c => c.Text!)));
            }
            else if (q.Kind == AnswerKind.Choice)
            {
                var group = new RadioGroup(this);
                foreach (var o in q.Options) group.AddView(new RadioButton(this) { Text = o, Id = View.GenerateViewId() });
                _col.AddView(group);
                _answers.Add(() => group.FindViewById<RadioButton>(group.CheckedRadioButtonId)?.Text ?? "");
            }
            else
            {
                var box = Field("", InputTypes.ClassText | InputTypes.TextFlagNoSuggestions);
                _answers.Add(() => box.Text ?? "");
            }
            if (q.Multiple) Text(L.In(lang, "Mehrere Antworten können richtig sein – wähle alle richtigen.")).SetTextColor(Color.Gray);
        }
        var result = new TextView(this);
        result.SetTextSize(global::Android.Util.ComplexUnitType.Sp, 18);
        result.SetTypeface(result.Typeface, TypefaceStyle.Bold);
        Button? done = null;
        done = AddButton(L.In(lang, "Fertig"), () =>
        {
            done!.Enabled = false;
            var (passed, text) = Guard.Instance.CheckPractice(_answers.Select(a => a()).ToArray());
            result.Text = text;
            result.SetTextColor(Color.ParseColor(passed ? "#1B7F3B" : "#B3261E"));
            // After the layout pass – the result text only has its height then.
            if (_col.Parent is ScrollView sv) sv.Post(() => sv.FullScroll(FocusSearchDirection.Down));
            if (passed) Guard.Instance.Tick(this, 0);
            return Task.CompletedTask;
        });
        _col.AddView(result);
        AddButton(L.In(lang, "Zurück"), () =>
        {
            _exercise = null;
            _scroll = null; // back to the top of the normal view
            Render();
            return Task.CompletedTask;
        });
    }

    /// <summary>A tapped word stands out clearly (the default toggle only changes a thin line).</summary>
    private static void MarkChosen(ToggleButton t)
    {
        t.BackgroundTintList = t.Checked ? global::Android.Content.Res.ColorStateList.ValueOf(Color.ParseColor("#7C4DC8")) : null;
        t.SetTextColor(t.Checked ? Color.White : Color.Black);
    }

    // ---------- keyword alarms: what the parents switch on once ----------

    /// <summary>Notification access / accessibility service missing although the parents want alarms – shown until switched on.</summary>
    private void RenderAlertSetup(ChildPolicy child)
    {
        if (!child.Alerts.Enabled || child.Paused) return;
        var (notifications, screen) = ChatAccess.Status(this);
        var wantScreen = child.Alerts.ScanWindowText;
        if (notifications && (screen || !wantScreen)) return;
        // Written for parents who are not technical: one action per line, the exact words Android shows.
        Header(L.T("Für die Eltern"));
        Text(L.T("Damit PaCo Alarm-Stichwörter in Chats erkennt, musst du es einmal erlauben. Das dauert 1 Minute."));
        if (!notifications)
        {
            Text("1. " + L.T("Auf „Benachrichtigungen freigeben“ tippen."));
            Text("2. " + L.T("Bei „PaCo“ den Schalter einschalten und „Zulassen“ tippen."));
            Text("3. " + L.T("Mit der Zurück-Taste hierher zurück."));
            AddButton(L.T("Benachrichtigungen freigeben"), () => { StartActivity(ChatAccess.NotificationSettings(this)); return Task.CompletedTask; });
        }
        if (wantScreen && !screen)
        {
            Text(L.T("Für den Text auf dem Bildschirm:"));
            Text("1. " + L.T("Auf „Bedienungshilfen öffnen“ tippen."));
            Text("2. " + L.T("„PaCo“ antippen (manchmal unter „Installierte Apps“) und einschalten."));
            Text("3. " + L.T("„Zulassen“ tippen und mit der Zurück-Taste hierher zurück."));
            AddButton(L.T("Bedienungshilfen öffnen"), () => { StartActivity(ChatAccess.ScreenSettings()); return Task.CompletedTask; });
        }
        if (Build.VERSION.SdkInt >= BuildVersionCodes.Tiramisu)
        {
            // Android 13+ may block both switches for apps not from a store ("restricted settings").
            Text(L.T("Ist der Schalter grau oder meldet Android „Eingeschränkte Einstellung“? Meldung schließen, auf „App-Info öffnen“ tippen, oben rechts ⋮ → „Eingeschränkte Einstellungen zulassen“ – dann noch einmal versuchen.")).SetTextColor(Color.Gray);
            AddButton(L.T("App-Info öffnen"), () =>
            {
                StartActivity(new Intent(global::Android.Provider.Settings.ActionApplicationDetailsSettings, global::Android.Net.Uri.Parse("package:" + PackageName)));
                return Task.CompletedTask;
            });
        }
        Text(L.T("Wenn alles erlaubt ist, verschwindet dieser Teil.")).SetTextColor(Color.Gray);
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

    /// <summary>Children in rows, wrapping to the next row when full (the words of a sentence).</summary>
    private sealed class FlowLayout(Context ctx, int gap) : ViewGroup(ctx)
    {
        protected override void OnMeasure(int widthMeasureSpec, int heightMeasureSpec)
        {
            var width = MeasureSpec.GetSize(widthMeasureSpec);
            int x = 0, y = 0, row = 0;
            for (var i = 0; i < ChildCount; i++)
            {
                var c = GetChildAt(i)!;
                c.Measure(MeasureSpec.MakeMeasureSpec(width, MeasureSpecMode.AtMost), MeasureSpec.MakeMeasureSpec(0, MeasureSpecMode.Unspecified));
                if (x > 0 && x + c.MeasuredWidth > width) { x = 0; y += row + gap; row = 0; }
                x += c.MeasuredWidth + gap;
                row = Math.Max(row, c.MeasuredHeight);
            }
            SetMeasuredDimension(width, y + row);
        }

        protected override void OnLayout(bool changed, int l, int t, int r, int b)
        {
            var width = r - l;
            int x = 0, y = 0, row = 0;
            for (var i = 0; i < ChildCount; i++)
            {
                var c = GetChildAt(i)!;
                if (x > 0 && x + c.MeasuredWidth > width) { x = 0; y += row + gap; row = 0; }
                c.Layout(x, y, x + c.MeasuredWidth, y + c.MeasuredHeight);
                x += c.MeasuredWidth + gap;
                row = Math.Max(row, c.MeasuredHeight);
            }
        }
    }
}
