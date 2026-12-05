using PaCo.Client.Config;
using PaCo.Client.Native;

namespace PaCo.Client.Agent;

/// <summary>
/// Shows the lock screen on a separate Windows desktop ("PaCoLock") created by this SYSTEM process.
/// The child's programs, taskbar and Alt+Tab live on the "Default" desktop and are unreachable while ours
/// is active. A watchdog switches back immediately if anything (e.g. Ctrl+Alt+Del → Task-Manager) leaves it.
/// </summary>
internal sealed class LockScreen
{
    /// <summary>
    /// New random name for every lock: a standard user cannot pre-create (squat) the desktop, and its DACL allows SYSTEM
    /// only, so no program of the child can be started on it.
    /// </summary>
    private string _desktopName = "";

    private Thread? _thread;
    private IntPtr _desktop;
    private volatile bool _active;
    private LockForm? _form;
    private readonly Action<string> _onCode;
    private readonly Action _onLogoff;
    private readonly Action _onLearn;
    private readonly Action _onPractice;
    private readonly Action<string[]> _onAnswers;

    public LockScreen(Action<string> onCode, Action onLogoff, Action onLearn, Action onPractice, Action<string[]> onAnswers)
    {
        _onCode = onCode;
        _onLogoff = onLogoff;
        _onLearn = onLearn;
        _onPractice = onPractice;
        _onAnswers = onAnswers;
    }

    public void ShowExercise(PaCo.Shared.Exercises.Exercise e) => _form?.BeginInvoke(() => _form.ShowExercise(e));

    public void ShowExerciseResult(bool earned, string text) => _form?.BeginInvoke(() => _form.ShowExerciseResult(earned, text));

    public bool IsShown => _active;

    /// <summary>Shows the lock; returns true only if the lock desktop is really the active input desktop.</summary>
    /// <param name="learning">Names of the learning groups if learning mode is possible (shows a "Lernen" button).</param>
    public bool Show(string title, string text, int? logoffInSeconds, string? learning = null, string? practice = null)
    {
        if (_active)
        {
            _form?.BeginInvoke(() => _form.Update(title, text, logoffInSeconds, learning, practice));
            return IsOnLockDesktop();
        }

        _desktopName = "PaCoLock-" + Guid.NewGuid().ToString("N");
        if (!Win32.ConvertStringSecurityDescriptorToSecurityDescriptor("D:P(A;;GA;;;SY)", 1, out var sd, IntPtr.Zero))
            throw Win32.LastError("ConvertStringSecurityDescriptor");
        try
        {
            var sa = new Win32.SecurityAttributes { Length = System.Runtime.InteropServices.Marshal.SizeOf<Win32.SecurityAttributes>(), SecurityDescriptor = sd };
            _desktop = Win32.CreateDesktopSecure(_desktopName, IntPtr.Zero, IntPtr.Zero, 0, Win32.DesktopAllAccess, ref sa);
        }
        finally
        {
            Win32.LocalFree(sd);
        }
        if (_desktop == IntPtr.Zero) throw Win32.LastError("CreateDesktop");
        _active = true;

        var ready = new ManualResetEventSlim();
        var shown = false;
        _thread = new Thread(() =>
        {
            try
            {
                // Must happen before this thread creates any window.
                if (!Win32.SetThreadDesktop(_desktop)) throw Win32.LastError("SetThreadDesktop");
                _form = new LockForm(_onCode, _onLogoff, _onLearn, _onPractice, _onAnswers);
                _form.Update(title, text, logoffInSeconds, learning, practice);
                _form.Shown += (_, _) => { shown = true; ready.Set(); };
                Application.Run(_form);
            }
            catch (Exception ex)
            {
                Log.Error("Sperrbildschirm-Thread", ex);
                ready.Set();
            }
        })
        { IsBackground = true, Name = "LockScreen" };
        _thread.SetApartmentState(ApartmentState.STA);
        _thread.Start();
        ready.Wait(TimeSpan.FromSeconds(10));

        if (!Win32.SwitchDesktop(_desktop)) Log.Warn($"SwitchDesktop fehlgeschlagen: {System.Runtime.InteropServices.Marshal.GetLastWin32Error()}");
        new Thread(Watchdog) { IsBackground = true, Name = "LockWatchdog" }.Start();
        return shown && IsOnLockDesktop();
    }

    /// <summary>True if our lock desktop is the input desktop (or the secure desktop is up, e.g. Ctrl+Alt+Del).</summary>
    public bool IsOnLockDesktop()
    {
        if (!_active) return false;
        for (var i = 0; i < 10; i++)
        {
            var input = Win32.OpenInputDesktop(0, false, Win32.DesktopReadObjects);
            if (input == IntPtr.Zero) return true; // secure desktop – the child cannot use anything either
            var name = Win32.DesktopName(input);
            Win32.CloseDesktop(input);
            if (string.Equals(name, _desktopName, StringComparison.OrdinalIgnoreCase)) return true;
            Win32.SwitchDesktop(_desktop);
            Thread.Sleep(100);
        }
        return false;
    }

    public void ShowCodeResult(bool ok, string message) => _form?.BeginInvoke(() => _form.SetResult(ok, message));

    public void Hide()
    {
        if (!_active) return;
        _active = false;
        var def = Win32.OpenDesktop("Default", 0, false, Win32.DesktopSwitch);
        if (def != IntPtr.Zero)
        {
            Win32.SwitchDesktop(def);
            Win32.CloseDesktop(def);
        }
        try
        {
            _form?.Invoke(() => _form.CloseForGood());
        }
        catch (Exception ex)
        {
            Log.Warn($"Sperrbildschirm schließen: {ex.Message}");
        }
        _thread?.Join(TimeSpan.FromSeconds(5));
        _form = null;
        if (_desktop != IntPtr.Zero)
        {
            Win32.CloseDesktop(_desktop);
            _desktop = IntPtr.Zero;
        }
    }

    private void Watchdog()
    {
        while (_active)
        {
            Thread.Sleep(300);
            if (!_active) break;
            var input = Win32.OpenInputDesktop(0, false, Win32.DesktopReadObjects);
            // Null = secure desktop (Ctrl+Alt+Del, UAC) – cannot switch away from it, wait.
            if (input == IntPtr.Zero) continue;
            var name = Win32.DesktopName(input);
            Win32.CloseDesktop(input);
            if (name is not null && !string.Equals(name, _desktopName, StringComparison.OrdinalIgnoreCase) && _active)
                Win32.SwitchDesktop(_desktop);
        }
    }
}

/// <summary>Full-screen black form with code entry. Cannot be closed by the child.</summary>
internal sealed class LockForm : Form
{
    private readonly Label _title = new() { ForeColor = Color.White, Font = new Font("Segoe UI", 28, FontStyle.Bold), AutoSize = false, TextAlign = ContentAlignment.MiddleCenter, Dock = DockStyle.Top, Height = 80 };
    private readonly Label _text = new() { ForeColor = Color.Gainsboro, Font = new Font("Segoe UI", 14), AutoSize = false, TextAlign = ContentAlignment.TopCenter, Dock = DockStyle.Top, Height = 90 };
    private readonly Label _countdown = new() { ForeColor = Color.Orange, Font = new Font("Segoe UI", 13, FontStyle.Bold), AutoSize = false, TextAlign = ContentAlignment.MiddleCenter, Dock = DockStyle.Top, Height = 36 };
    private readonly TextBox _code = new() { Font = new Font("Consolas", 22), Width = 300, MaxLength = 13, TextAlign = HorizontalAlignment.Center, PlaceholderText = "12345-67890" };
    private readonly Button _unlock = new() { Text = L.T("Freischalten"), Font = new Font("Segoe UI", 13), Width = 180, Height = 48, BackColor = Color.FromArgb(47, 93, 138), ForeColor = Color.White, FlatStyle = FlatStyle.Flat };
    private readonly Label _result = new() { ForeColor = Color.Gainsboro, Font = new Font("Segoe UI", 12), AutoSize = false, TextAlign = ContentAlignment.MiddleCenter, Dock = DockStyle.Top, Height = 40 };
    private readonly Button _logoff = new() { Text = L.T("Abmelden"), Font = new Font("Segoe UI", 11), Width = 140, Height = 40, ForeColor = Color.White, FlatStyle = FlatStyle.Flat };
    private readonly Button _learn = new() { Text = "&" + L.T("Lernen"), Font = new Font("Segoe UI", 13), Width = 180, Height = 48, BackColor = Color.FromArgb(46, 125, 80), ForeColor = Color.White, FlatStyle = FlatStyle.Flat, Visible = false };
    // Exercises come first and big (parents' wish): the way to more time the child should take.
    private readonly Button _practice = new() { Text = "★  &" + L.T("Übung"), Font = new Font("Segoe UI", 22, FontStyle.Bold), Width = 560, Height = 84, BackColor = Color.FromArgb(124, 77, 200), ForeColor = Color.White, FlatStyle = FlatStyle.Flat, Visible = false };
    private readonly Label _practiceHint = new() { ForeColor = Color.FromArgb(230, 215, 255), Font = new Font("Segoe UI", 13, FontStyle.Bold), AutoSize = false, TextAlign = ContentAlignment.MiddleCenter, Dock = DockStyle.Top, Height = 0 };
    private readonly FlowLayoutPanel _practiceRow = new() { Dock = DockStyle.Top, Height = 0, Padding = new Padding(100, 8, 0, 0) };
    private readonly Panel _lockView;
    private readonly FlowLayoutPanel _learnRow = new() { Dock = DockStyle.Top, Height = 60, Padding = new Padding(290, 6, 0, 0) };
    private readonly Panel _exerciseView = new() { Dock = DockStyle.Fill, AutoScroll = true, BackColor = Color.Black, Visible = false };
    private readonly Action<string[]> _onAnswers;
    private readonly List<Func<string>> _answerReaders = [];
    private Label? _exerciseResult;
    private Button? _exerciseSubmit;
    private readonly Label _learnHint = new() { ForeColor = Color.Gainsboro, Font = new Font("Segoe UI", 11), AutoSize = false, TextAlign = ContentAlignment.MiddleCenter, Dock = DockStyle.Top, Height = 0 };
    private readonly System.Windows.Forms.Timer _timer = new() { Interval = 1000 };
    private readonly Action<string> _onCode;
    private bool _allowClose;
    private int? _secondsLeft;

    public LockForm(Action<string> onCode, Action onLogoff, Action onLearn, Action onPractice, Action<string[]> onAnswers)
    {
        _onAnswers = onAnswers;
        _onCode = onCode;
        FormBorderStyle = FormBorderStyle.None;
        WindowState = FormWindowState.Maximized;
        Bounds = SystemInformation.VirtualScreen;
        BackColor = Color.Black;
        TopMost = true;
        ShowInTaskbar = false;
        KeyPreview = true;
        Text = "PaCo";

        var center = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 1, RowCount = 3, BackColor = Color.Black };
        center.RowStyles.Add(new RowStyle(SizeType.Percent, 30));
        center.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        center.RowStyles.Add(new RowStyle(SizeType.Percent, 70));

        var box = new Panel { Width = 760, Height = 640, Anchor = AnchorStyles.None, BackColor = Color.Black };
        var entry = new FlowLayoutPanel { Dock = DockStyle.Top, Height = 64, FlowDirection = FlowDirection.LeftToRight, Padding = new Padding(120, 6, 0, 0) };
        entry.Controls.Add(_code);
        entry.Controls.Add(_unlock);
        var hint = new Label
        {
            Text = L.T("Freischaltcode der Eltern eingeben. Deine Eltern können dir auch über die PaCo-Website mehr Zeit geben."),
            ForeColor = Color.Gray, Font = new Font("Segoe UI", 10), AutoSize = false, TextAlign = ContentAlignment.MiddleCenter, Dock = DockStyle.Top, Height = 40,
        };
        var bottom = new FlowLayoutPanel { Dock = DockStyle.Top, Height = 60, Padding = new Padding(310, 10, 0, 0) };
        bottom.Controls.Add(_logoff);
        // Learning mode (if the parents allow it): back to the desktop, but only learning apps and sites work.
        var learnRow = _learnRow;
        learnRow.Controls.Add(_learn);
        // Exercises that earn extra minutes (if the parents set them up) – right under the message, big.
        _practice.FlatAppearance.BorderSize = 0;
        _practiceRow.Controls.Add(_practice);

        // Dock=Top stacks in reverse order of adding: title, text, countdown, EXERCISE, result, code entry, learning, sign out.
        box.Controls.Add(bottom);
        box.Controls.Add(learnRow);
        box.Controls.Add(_learnHint);
        box.Controls.Add(hint);
        box.Controls.Add(entry);
        box.Controls.Add(_result);
        box.Controls.Add(_practiceHint);
        box.Controls.Add(_practiceRow);
        box.Controls.Add(_countdown);
        box.Controls.Add(_text);
        box.Controls.Add(_title);
        center.Controls.Add(new Panel { BackColor = Color.Black, Dock = DockStyle.Fill }, 0, 0);
        center.Controls.Add(box, 0, 1);
        center.Controls.Add(new Panel { BackColor = Color.Black, Dock = DockStyle.Fill }, 0, 2);
        _lockView = center;
        Controls.Add(_exerciseView);
        Controls.Add(center);

        _unlock.Click += (_, _) => Submit();
        _code.KeyDown += (_, e) => { if (e.KeyCode == Keys.Enter) { e.SuppressKeyPress = true; Submit(); } };
        _logoff.Click += (_, _) => onLogoff();
        _learn.Click += (_, _) => { _learn.Enabled = false; onLearn(); };
        _practice.Click += (_, _) => { _practice.Enabled = false; onPractice(); };
        _timer.Tick += (_, _) => Tick();
        _timer.Start();
        Shown += (_, _) => { Activate(); if (_practice.Visible) _practice.Focus(); else _code.Focus(); };
        Deactivate += (_, _) => BeginInvoke(() => { if (!_allowClose) { TopMost = true; Activate(); } });
    }

    public void Update(string title, string text, int? logoffInSeconds, string? learning, string? practice = null)
    {
        _practice.Visible = practice is not null;
        _practice.Enabled = true;
        _practiceRow.Height = practice is null ? 0 : 100;
        _practiceHint.Height = practice is null ? 0 : 40;
        _practiceHint.Text = practice ?? "";
        _learnRow.Padding = new Padding(290, 6, 0, 0);
        _title.Text = title;
        _text.Text = text;
        _learn.Visible = learning is not null;
        _learn.Enabled = true;
        _learnHint.Height = learning is null ? 0 : 40;
        _learnHint.Text = learning is null ? "" : L.F("Lernen geht weiter: {0}", learning);
        _secondsLeft = logoffInSeconds;
        _countdown.Text = logoffInSeconds is { } s ? L.F("Du wirst in {0} Sekunden abgemeldet.", s) : "";
    }

    /// <summary>Exercise view: text to read, questions with choices or input fields, "Fertig".</summary>
    public void ShowExercise(PaCo.Shared.Exercises.Exercise e)
    {
        _exerciseView.SuspendLayout();
        _exerciseView.Controls.Clear();
        _answerReaders.Clear();
        var width = Math.Min(900, Math.Max(500, ClientSize.Width - 80));
        var flow = new FlowLayoutPanel { FlowDirection = FlowDirection.TopDown, WrapContents = false, AutoSize = true, BackColor = Color.Black, Padding = new Padding(20) };
        flow.Location = new Point(Math.Max(0, (ClientSize.Width - width) / 2), 20);
        Label Text(string t, float size, Color color, FontStyle style = FontStyle.Regular) =>
            new() { Text = t, ForeColor = color, Font = new Font("Segoe UI", size, style), AutoSize = true, MaximumSize = new Size(width, 0), Margin = new Padding(0, 6, 0, 6) };
        flow.Controls.Add(Text(e.Title, 20, Color.White, FontStyle.Bold));
        flow.Controls.Add(Text(e.Instruction, 12, Color.Gainsboro));
        if (e.Passage is not null)
            flow.Controls.Add(new Label { Text = e.Passage, ForeColor = Color.White, BackColor = Color.FromArgb(30, 30, 30), Font = new Font("Segoe UI", 15), AutoSize = true, MaximumSize = new Size(width, 0), Padding = new Padding(14), Margin = new Padding(0, 10, 0, 16) });
        var n = 1;
        foreach (var q in e.Questions)
        {
            flow.Controls.Add(Text($"{n++}. {q.Prompt}", 14, Color.White, FontStyle.Bold));
            if (q.Kind == PaCo.Shared.Exercises.AnswerKind.Choice && (q.Inline || q.Multiple))
            {
                // Inline: the words of a sentence in a row to tap (Stolperwörter, "tap all nouns").
                // Multiple: several answers can be right – check boxes instead of round buttons.
                var group = new FlowLayoutPanel
                {
                    FlowDirection = q.Inline ? FlowDirection.LeftToRight : FlowDirection.TopDown, WrapContents = q.Inline, AutoSize = true,
                    MaximumSize = new Size(width - 20, 0), Margin = new Padding(16, 0, 0, 10),
                };
                foreach (var o in q.Options)
                {
                    ButtonBase b = q.Multiple ? new CheckBox() : new RadioButton();
                    b.Text = o;
                    b.ForeColor = Color.Gainsboro;
                    b.Font = new Font("Segoe UI", q.Inline ? 15 : 13);
                    b.AutoSize = true;
                    b.MaximumSize = new Size(width - 40, 0);
                    if (q.Inline)
                    {
                        if (b is CheckBox c) c.Appearance = Appearance.Button; else ((RadioButton)b).Appearance = Appearance.Button;
                        b.FlatStyle = FlatStyle.Flat;
                        b.FlatAppearance.CheckedBackColor = Color.FromArgb(120, 70, 190);
                        b.FlatAppearance.BorderColor = Color.FromArgb(90, 90, 90);
                        b.Padding = new Padding(6, 2, 6, 2);
                        b.Margin = new Padding(0, 0, 8, 8);
                    }
                    group.Controls.Add(b);
                }
                flow.Controls.Add(group);
                if (q.Multiple)
                    flow.Controls.Add(Text(L.T("Mehrere Antworten können richtig sein – wähle alle richtigen."), 10, Color.DarkGray, FontStyle.Italic));
                _answerReaders.Add(() => string.Join("\n", group.Controls.OfType<ButtonBase>()
                    .Where(b => b is CheckBox { Checked: true } or RadioButton { Checked: true }).Select(b => b.Text)));
            }
            else if (q.Kind == PaCo.Shared.Exercises.AnswerKind.Choice)
            {
                var group = new FlowLayoutPanel { FlowDirection = FlowDirection.TopDown, AutoSize = true, Margin = new Padding(16, 0, 0, 8) };
                foreach (var o in q.Options)
                    group.Controls.Add(new RadioButton { Text = o, ForeColor = Color.Gainsboro, Font = new Font("Segoe UI", 13), AutoSize = true, MaximumSize = new Size(width - 40, 0) });
                flow.Controls.Add(group);
                _answerReaders.Add(() => group.Controls.OfType<RadioButton>().FirstOrDefault(b => b.Checked)?.Text ?? "");
            }
            else
            {
                var box = new TextBox { Font = new Font("Segoe UI", 14), Width = 260, Margin = new Padding(16, 0, 0, 8), MaxLength = 40 };
                flow.Controls.Add(box);
                _answerReaders.Add(() => box.Text);
            }
        }
        _exerciseSubmit = new Button { Text = L.T("Fertig"), Font = new Font("Segoe UI", 13), Width = 180, Height = 48, BackColor = Color.FromArgb(47, 93, 138), ForeColor = Color.White, FlatStyle = FlatStyle.Flat, Margin = new Padding(0, 16, 0, 8) };
        _exerciseSubmit.Click += (_, _) =>
        {
            _exerciseSubmit.Enabled = false;
            _onAnswers(_answerReaders.Select(r => r()).ToArray());
        };
        flow.Controls.Add(_exerciseSubmit);
        _exerciseResult = Text("", 14, Color.Gainsboro, FontStyle.Bold);
        flow.Controls.Add(_exerciseResult);
        var back = new Button { Text = L.T("Zurück"), Font = new Font("Segoe UI", 11), Width = 140, Height = 40, ForeColor = Color.White, FlatStyle = FlatStyle.Flat, Margin = new Padding(0, 4, 0, 30) };
        back.Click += (_, _) => ShowLockView();
        flow.Controls.Add(back);
        _exerciseView.Controls.Add(flow);
        _exerciseView.ResumeLayout();
        _lockView.Visible = false;
        _exerciseView.Visible = true;
        _exerciseView.AutoScrollPosition = new Point(0, 0);
        // Keyboard users start at the first answer (otherwise the focus stays on the hidden lock view).
        var first = flow.Controls.OfType<Control>().SelectMany(c => c is FlowLayoutPanel g ? g.Controls.OfType<Control>() : [c])
            .FirstOrDefault(c => c is RadioButton or CheckBox or TextBox);
        BeginInvoke(() => first?.Focus());
    }

    public void ShowExerciseResult(bool earned, string message)
    {
        if (_exerciseResult is null) return;
        _exerciseResult.ForeColor = earned ? Color.LightGreen : Color.Salmon;
        _exerciseResult.Text = message;
        _exerciseView.ScrollControlIntoView(_exerciseResult);
        if (earned) Celebration.Play(this, message);
    }

    private void ShowLockView()
    {
        _exerciseView.Visible = false;
        _lockView.Visible = true;
        _practice.Enabled = true;
    }

    public void SetResult(bool ok, string message)
    {
        _result.ForeColor = ok ? Color.LightGreen : Color.Salmon;
        _result.Text = message;
        _unlock.Enabled = true;
        if (!ok) { _code.SelectAll(); _code.Focus(); }
    }

    public void CloseForGood()
    {
        _allowClose = true;
        _timer.Stop();
        Close();
    }

    private void Submit()
    {
        var code = _code.Text.Trim();
        if (code.Length == 0) return;
        _unlock.Enabled = false;
        _result.ForeColor = Color.Gainsboro;
        _result.Text = L.T("Prüfe Code …");
        _onCode(code);
    }

    private void Tick()
    {
        if (_secondsLeft is > 0)
        {
            _secondsLeft--;
            _countdown.Text = L.F("Du wirst in {0} Sekunden abgemeldet.", _secondsLeft);
        }
        if (!_allowClose && !TopMost) TopMost = true;
    }

    protected override void OnFormClosing(FormClosingEventArgs e)
    {
        // Alt+F4 & co.: only the service may close the lock screen.
        if (!_allowClose && e.CloseReason != CloseReason.WindowsShutDown) e.Cancel = true;
        base.OnFormClosing(e);
    }

    protected override bool ProcessCmdKey(ref Message msg, Keys keyData)
    {
        if (keyData is (Keys.Alt | Keys.F4) or (Keys.Alt | Keys.Tab) or Keys.Escape) return true;
        return base.ProcessCmdKey(ref msg, keyData);
    }
}

/// <summary>
/// Short party when an exercise block is solved: confetti and the result in big letters for about 3 seconds.
/// Kept cheap for old laptops – about 120 rectangles, 30 frames per second, plain GDI.
/// </summary>
internal sealed class Celebration : Control
{
    private sealed record Piece(float X, float Y, float Vx, float Vy, float Size, Color Color);

    private static readonly Color[] Colors =
        [Color.Gold, Color.DeepPink, Color.DeepSkyBlue, Color.LimeGreen, Color.Orange, Color.MediumPurple, Color.White];

    private readonly List<Piece> _pieces = [];
    private readonly System.Windows.Forms.Timer _timer = new() { Interval = 33 };
    private readonly string _message;
    private int _frame;

    private Celebration(string message)
    {
        _message = message;
        DoubleBuffered = true;
        SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.UserPaint | ControlStyles.OptimizedDoubleBuffer, true);
        BackColor = Color.Black;
        Dock = DockStyle.Fill;
        Cursor = Cursors.Hand;
        _timer.Tick += (_, _) => Step();
        Click += (_, _) => Finish();
    }

    public static void Play(Form host, string message)
    {
        var c = new Celebration(message);
        host.Controls.Add(c);
        c.BringToFront();
        var r = new Random();
        for (var i = 0; i < 120; i++)
            c._pieces.Add(new Piece(host.ClientSize.Width / 2f + r.Next(-80, 80), host.ClientSize.Height * 0.55f,
                r.Next(-14, 15) * 0.9f, -r.Next(12, 30), r.Next(6, 14), Colors[r.Next(Colors.Length)]));
        c._timer.Start();
    }

    private void Step()
    {
        for (var i = 0; i < _pieces.Count; i++)
        {
            var p = _pieces[i];
            _pieces[i] = p with { X = p.X + p.Vx, Y = p.Y + p.Vy, Vx = p.Vx * 0.99f, Vy = p.Vy + 0.8f };
        }
        if (++_frame > 95) Finish(); else Invalidate();
    }

    private void Finish()
    {
        _timer.Stop();
        _timer.Dispose();
        Parent?.Controls.Remove(this);
        Dispose();
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        var g = e.Graphics;
        foreach (var p in _pieces)
        {
            using var b = new SolidBrush(p.Color);
            g.FillRectangle(b, p.X, p.Y, p.Size, p.Size * 0.6f);
        }
        using var big = new Font("Segoe UI", 40, FontStyle.Bold);
        using var small = new Font("Segoe UI", 18);
        var w = ClientSize.Width;
        var y = ClientSize.Height * 0.3f;
        TextRenderer.DrawText(g, "🎉 " + L.T("Geschafft!") + " 🎉", big, new Rectangle(0, (int)y, w, 80), Color.Gold, TextFormatFlags.HorizontalCenter);
        TextRenderer.DrawText(g, _message, small, new Rectangle(40, (int)y + 100, w - 80, 120), Color.White,
            TextFormatFlags.HorizontalCenter | TextFormatFlags.WordBreak);
    }
}
