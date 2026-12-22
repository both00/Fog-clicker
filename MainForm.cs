using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Drawing.Drawing2D;

namespace FogClicker;

public sealed class MainForm : Form
{
    [DllImport("user32.dll")] static extern uint SendInput(uint nInputs, INPUT[] pInputs, int cbSize);
    [DllImport("user32.dll")] static extern bool GetCursorPos(out POINT lpPoint);
    [DllImport("user32.dll")] static extern bool SetCursorPos(int X, int Y);
    [DllImport("user32.dll")] static extern bool RegisterHotKey(IntPtr hWnd, int id, uint fsModifiers, uint vk);
    [DllImport("user32.dll")] static extern bool UnregisterHotKey(IntPtr hWnd, int id);
    [DllImport("user32.dll")] static extern short GetAsyncKeyState(int vKey);

    [StructLayout(LayoutKind.Sequential)] struct POINT { public int X, Y; }
    [StructLayout(LayoutKind.Sequential)] struct INPUT { public uint type; public MOUSEINPUT mi; }
    [StructLayout(LayoutKind.Sequential)] struct MOUSEINPUT
    {
        public int dx, dy; public uint mouseData, dwFlags, time; public IntPtr dwExtraInfo;
    }

    const uint INPUT_MOUSE = 0, LEFTDOWN = 0x0002, LEFTUP = 0x0004,
        RIGHTDOWN = 0x0008, RIGHTUP = 0x0010, MIDDLEDOWN = 0x0020, MIDDLEUP = 0x0040;
    const int HOTKEY_ID = 9001;
    const uint MOD_ALT = 0x0001, MOD_CONTROL = 0x0002, MOD_SHIFT = 0x0004, MOD_WIN = 0x0008;
    CancellationTokenSource? runCts;
    bool running;
    bool recording;
    readonly List<RecordedClick> recordingData = new();
    readonly System.Windows.Forms.Timer recordTimer = new() { Interval = 8 };
    Stopwatch recordWatch = new();
    long lastRecordMs;
    bool wasLeft, wasRight, wasMiddle;
    readonly Label status = new();
    readonly Button startButton = new();
    readonly NumericUpDown hours = new(), minutes = new(), seconds = new(), millis = new(), randomMs = new();
    readonly NumericUpDown repeatCount = new(), posX = new(), posY = new();
    readonly ComboBox mouseButton = new(), clickType = new();
    readonly TextBox hotkeyDisplay = new();
    readonly Button setHotkeyButton = new();
    uint hotkeyModifiers = 0;
    uint hotkeyVirtualKey = 0x70;
    bool waitingForHotkey;
    readonly RadioButton currentPos = new(), fixedPos = new(), repeatLimited = new(), repeatForever = new();
    readonly CheckBox randomEnabled = new();
    readonly Button pickButton = new(), recordButton = new(), playbackButton = new();
    readonly Label recordInfo = new();
    bool suppressHotkeyUpdate;

    record RecordedClick(int X, int Y, int Button, long DelayMs);

    public MainForm()
    {
        Text = "Fog Clicker";
        MinimumSize = new Size(780, 650);
        Size = new Size(900, 720);
        StartPosition = FormStartPosition.CenterScreen;
        BackColor = Color.FromArgb(13, 15, 18);
        ForeColor = Color.FromArgb(235, 238, 242);
        Font = new Font("Segoe UI", 9.5f);
        DoubleBuffered = true;

        BuildUi();
        Shown += (_, _) => RegisterSelectedHotkey();
        FormClosing += (_, _) => { StopClicking(); if (IsHandleCreated) UnregisterHotKey(Handle, HOTKEY_ID); recordTimer.Stop(); };
        recordTimer.Tick += RecordTimer_Tick;
    }

    void BuildUi()
    {
        var header = new Panel { Dock = DockStyle.Top, Height = 94, Padding = new Padding(26, 18, 24, 12), BackColor = Color.FromArgb(17, 20, 24) };
        var brand = new Label { Text = "FOG  /  CLICKER", Font = new Font("Segoe UI Semibold", 20, FontStyle.Bold), ForeColor = Color.White, AutoSize = true, Location = new Point(24, 14) };
        var subtitle = new Label { Text = "PRECISION INPUT CONTROL  •  DESKTOP AUTOMATION", Font = new Font("Segoe UI", 8.5f), ForeColor = Color.FromArgb(133, 143, 154), AutoSize = true, Location = new Point(27, 53) };
        var version = new Label { Text = "v1.0.0", ForeColor = Color.FromArgb(120, 130, 140), AutoSize = true, Anchor = AnchorStyles.Top | AnchorStyles.Right, Location = new Point(800, 36) };
        header.Controls.AddRange(new Control[] { brand, subtitle, version });
        Controls.Add(header);

        var body = new Panel { Dock = DockStyle.Fill, Padding = new Padding(24, 18, 24, 18), AutoScroll = true };
        Controls.Add(body);
        var interval = Card("01  /  CLICK INTERVAL", 118);
        AddNumber(interval, "HOURS", hours, 0, 999, 24);
        AddNumber(interval, "MINUTES", minutes, 0, 59, 190);
        AddNumber(interval, "SECONDS", seconds, 0, 59, 356);
        AddNumber(interval, "MILLISECONDS", millis, 1, 999, 522);
        var randLabel = new Label { Text = "RANDOM OFFSET", ForeColor = Muted, AutoSize = true, Location = new Point(24, 83) };
        randomEnabled.Location = new Point(160, 80); randomEnabled.Text = "Enable"; randomEnabled.AutoSize = true;
        randomMs.Location = new Point(260, 77); randomMs.Width = 90; randomMs.Maximum = 9999; randomMs.Minimum = 0; randomMs.Value = 40; StyleNumber(randomMs);
        interval.Controls.AddRange(new Control[] { randLabel, randomEnabled, randomMs, new Label { Text = "ms", ForeColor = Muted, Location = new Point(356, 81), AutoSize = true } });
        body.Controls.Add(interval);

        var options = Card("02  /  CLICK OPTIONS", 150);
        AddCombo(options, "MOUSE BUTTON", mouseButton, new[] { "Left", "Right", "Middle" }, 24, 55);
        AddCombo(options, "CLICK TYPE", clickType, new[] { "Single", "Double", "Triple" }, 275, 55);
        body.Controls.Add(options);

        var repeat = Card("03  /  REPEAT MODE", 112);
        repeatLimited.Text = "Repeat a set number of times"; repeatLimited.Location = new Point(24, 52); repeatLimited.AutoSize = true; repeatLimited.Checked = true;
        repeatForever.Text = "Repeat until stopped"; repeatForever.Location = new Point(24, 80); repeatForever.AutoSize = true;
        repeatCount.Location = new Point(290, 49); repeatCount.Width = 90; repeatCount.Minimum = 1; repeatCount.Maximum = 1000000; repeatCount.Value = 1; StyleNumber(repeatCount);
        repeatLimited.CheckedChanged += (_, _) => repeatCount.Enabled = repeatLimited.Checked;
        repeat.Controls.AddRange(new Control[] { repeatLimited, repeatForever, repeatCount, new Label { Text = "cycles", ForeColor = Muted, Location = new Point(390, 53), AutoSize = true } });
        body.Controls.Add(repeat);

        var cursor = Card("04  /  CURSOR POSITION", 116);
        currentPos.Text = "Use current cursor location"; currentPos.Location = new Point(24, 51); currentPos.AutoSize = true; currentPos.Checked = true;
        fixedPos.Text = "Use fixed coordinates"; fixedPos.Location = new Point(24, 80); fixedPos.AutoSize = true;
        pickButton.Text = "PICK ON SCREEN"; pickButton.Location = new Point(285, 48); pickButton.Size = new Size(145, 34); StyleButton(pickButton, false);
        pickButton.Click += async (_, _) => { pickButton.Enabled = false; pickButton.Text = "MOVE CURSOR..."; await Task.Delay(1500); GetCursorPos(out var p); posX.Value = Math.Clamp(p.X, (int)posX.Minimum, (int)posX.Maximum); posY.Value = Math.Clamp(p.Y, (int)posY.Minimum, (int)posY.Maximum); fixedPos.Checked = true; pickButton.Text = "PICK ON SCREEN"; pickButton.Enabled = true; };
        posX.Location = new Point(510, 51); posX.Width = 75; posX.Minimum = -30000; posX.Maximum = 30000; StyleNumber(posX);
        posY.Location = new Point(620, 51); posY.Width = 75; posY.Minimum = -30000; posY.Maximum = 30000; StyleNumber(posY);
        cursor.Controls.AddRange(new Control[] { currentPos, fixedPos, pickButton, posX, posY,
            new Label { Text = "X", ForeColor = Muted, Location = new Point(490, 55), AutoSize = true },
            new Label { Text = "Y", ForeColor = Muted, Location = new Point(600, 55), AutoSize = true } });
        body.Controls.Add(cursor);

        var bottom = new Panel { Dock = DockStyle.Bottom, Height = 150, Padding = new Padding(24, 8, 24, 18), BackColor = Color.FromArgb(13, 15, 18) };
        Controls.Add(bottom);
        status.Text = "●  READY  —  waiting for input"; status.ForeColor = Color.FromArgb(150, 160, 170); status.AutoSize = true; status.Location = new Point(28, 4);
        startButton.Text = "START  (F1)"; startButton.Location = new Point(24, 34); startButton.Size = new Size(390, 48); StyleButton(startButton, true);
        startButton.Click += (_, _) => { if (running) StopClicking(); else StartClicking(); };
        var stop = new Button { Text = "STOP", Location = new Point(430, 34), Size = new Size(390, 48) }; StyleButton(stop, false); stop.Click += (_, _) => StopClicking();
        var hotLabel = new Label { Text = "START / STOP HOTKEY", ForeColor = Muted, Location = new Point(26, 100), AutoSize = true };
        hotkeyDisplay.Location = new Point(190, 95); hotkeyDisplay.Width = 120; hotkeyDisplay.ReadOnly = true;
        hotkeyDisplay.Text = "F1"; hotkeyDisplay.BackColor = Color.FromArgb(12, 15, 19); hotkeyDisplay.ForeColor = Color.White;
        hotkeyDisplay.BorderStyle = BorderStyle.FixedSingle; hotkeyDisplay.TextAlign = HorizontalAlignment.Center;
        setHotkeyButton.Text = "SET HOTKEY"; setHotkeyButton.Location = new Point(318, 94); setHotkeyButton.Size = new Size(110, 34); StyleButton(setHotkeyButton, false);
        setHotkeyButton.Click += (_, _) => BeginHotkeyCapture();
        recordButton.Text = "RECORD CLICKS"; recordButton.Location = new Point(330, 94); recordButton.Size = new Size(160, 34); StyleButton(recordButton, false); recordButton.Click += (_, _) => ToggleRecording();
        playbackButton.Text = "PLAY RECORDING"; playbackButton.Location = new Point(500, 94); playbackButton.Size = new Size(170, 34); StyleButton(playbackButton, false); playbackButton.Click += async (_, _) => await PlaybackRecording();
        recordInfo.Text = "No recording"; recordInfo.ForeColor = Muted; recordInfo.Location = new Point(680, 103); recordInfo.AutoSize = true;
        bottom.Controls.AddRange(new Control[] { status, startButton, stop, hotLabel, hotkeyDisplay, setHotkeyButton, recordButton, playbackButton, recordInfo });
    }

    Color Muted => Color.FromArgb(145, 155, 166);
    Panel Card(string title, int height)
    {
        var p = new Panel { Height = height, Dock = DockStyle.Top, BackColor = Color.FromArgb(22, 26, 31), Margin = new Padding(0, 0, 0, 12), Padding = new Padding(16) };
        p.Paint += (_, e) => { using var pen = new Pen(Color.FromArgb(48, 56, 65)); e.Graphics.DrawRectangle(pen, 0, 0, p.Width - 1, p.Height - 1); };
        var t = new Label { Text = title, ForeColor = Color.FromArgb(190, 199, 208), Font = new Font("Segoe UI Semibold", 9, FontStyle.Bold), AutoSize = true, Location = new Point(20, 14) };
        p.Controls.Add(t); return p;
    }
    void AddNumber(Panel p, string label, NumericUpDown n, int min, int max, int x)
    {
        var l = new Label { Text = label, ForeColor = Muted, Location = new Point(x, 49), AutoSize = true, Font = new Font("Segoe UI", 8) };
        n.Location = new Point(x, 68); n.Width = 120; n.Minimum = min; n.Maximum = max; n.Value = min == 1 ? 100 : 0;
        StyleNumber(n); p.Controls.AddRange(new Control[] { l, n });
    }
    void AddCombo(Panel p, string label, ComboBox c, string[] items, int x, int y)
    {
        var l = new Label { Text = label, ForeColor = Muted, Location = new Point(x, y), AutoSize = true };
        c.Location = new Point(x, y + 24); c.Width = 190; c.DropDownStyle = ComboBoxStyle.DropDownList; c.Items.AddRange(items); c.SelectedIndex = 0;
        p.Controls.AddRange(new Control[] { l, c });
    }
    void StyleButton(Button b, bool primary)
    {
        b.FlatStyle = FlatStyle.Flat; b.FlatAppearance.BorderColor = primary ? Color.FromArgb(220, 225, 232) : Color.FromArgb(70, 80, 91);
        b.FlatAppearance.BorderSize = 1; b.BackColor = primary ? Color.FromArgb(235, 239, 244) : Color.FromArgb(30, 35, 41);
        b.ForeColor = primary ? Color.FromArgb(12, 15, 19) : Color.FromArgb(230, 235, 240);
        b.Font = new Font("Segoe UI Semibold", 9, FontStyle.Bold); b.Cursor = Cursors.Hand;
    }
    void StyleNumber(NumericUpDown n) { n.BackColor = Color.FromArgb(12, 15, 19); n.ForeColor = Color.White; n.BorderStyle = BorderStyle.FixedSingle; }
    protected override void OnResize(EventArgs e) { base.OnResize(e); Invalidate(); }

    void RegisterSelectedHotkey()
    {
        if (!IsHandleCreated) return;
        UnregisterHotKey(Handle, HOTKEY_ID);
        if (!RegisterHotKey(Handle, HOTKEY_ID, hotkeyModifiers, hotkeyVirtualKey))
        {
            status.Text = "●  HOTKEY UNAVAILABLE  —  choose another key";
            status.ForeColor = Color.FromArgb(220, 170, 120);
        }
    }

    void BeginHotkeyCapture()
    {
        if (waitingForHotkey) return;
        waitingForHotkey = true;
        setHotkeyButton.Text = "PRESS ANY KEY...";
        status.Text = "●  HOTKEY SETUP  —  press a key or key combination";
        status.ForeColor = Muted;
        KeyPreview = true;
        KeyDown += CaptureHotkey_KeyDown;
    }

    void CaptureHotkey_KeyDown(object? sender, KeyEventArgs e)
    {
        if (!waitingForHotkey) return;
        e.Handled = true;
        e.SuppressKeyPress = true;
        if (e.KeyCode == Keys.Escape)
        {
            EndHotkeyCapture();
            status.Text = "●  HOTKEY SETUP CANCELLED";
            return;
        }
        if (e.KeyCode is Keys.ControlKey or Keys.ShiftKey or Keys.Menu or Keys.LWin or Keys.RWin)
            return;

        uint mods = 0;
        if (e.Control) mods |= MOD_CONTROL;
        if (e.Shift) mods |= MOD_SHIFT;
        if (e.Alt) mods |= MOD_ALT;
        hotkeyModifiers = mods;
        hotkeyVirtualKey = (uint)e.KeyValue;
        var prefix = string.Join("+", new[] {
            e.Control ? "Ctrl" : null, e.Shift ? "Shift" : null, e.Alt ? "Alt" : null
        }.Where(x => x != null));
        hotkeyDisplay.Text = (prefix.Length > 0 ? prefix + "+" : "") + e.KeyCode;
        EndHotkeyCapture();
        RegisterSelectedHotkey();
        status.Text = "●  READY  —  hotkey updated";
        status.ForeColor = Muted;
    }

    void EndHotkeyCapture()
    {
        waitingForHotkey = false;
        KeyDown -= CaptureHotkey_KeyDown;
        setHotkeyButton.Text = "SET HOTKEY";
    }
    protected override void WndProc(ref Message m)
    {
        if (m.Msg == 0x0312 && m.WParam.ToInt32() == HOTKEY_ID)
        {
            if (running) StopClicking(); else StartClicking();
        }
        base.WndProc(ref m);
    }

    async void StartClicking()
    {
        if (running) return;
        running = true; runCts = new CancellationTokenSource();
        startButton.Text = "RUNNING  —  CLICK TO STOP"; startButton.BackColor = Color.FromArgb(205, 210, 218);
        status.Text = "●  ACTIVE  —  automation running"; status.ForeColor = Color.FromArgb(225, 230, 236);
        var token = runCts.Token;
        try
        {
            long baseMs = (long)hours.Value * 3600000 + (long)minutes.Value * 60000 + (long)seconds.Value * 1000 + (long)millis.Value;
            int count = 0, max = repeatLimited.Checked ? (int)repeatCount.Value : int.MaxValue;
            while (!token.IsCancellationRequested && count < max)
            {
                if (fixedPos.Checked) SetCursorPos((int)posX.Value, (int)posY.Value);
                int clicks = clickType.SelectedIndex + 1;
                int button = mouseButton.SelectedIndex;
                for (int i = 0; i < clicks; i++) { DoClick(button); if (i + 1 < clicks) await Task.Delay(45, token); }
                count++;
                if (count >= max) break;
                long delay = baseMs;
                if (randomEnabled.Checked && randomMs.Value > 0) delay += Random.Shared.Next(-(int)randomMs.Value, (int)randomMs.Value + 1);
                delay = Math.Max(1, delay);
                await Task.Delay(TimeSpan.FromMilliseconds(delay), token);
            }
            if (!token.IsCancellationRequested) { running = false; UpdateIdle("●  COMPLETE  —  repeat limit reached"); }
        }
        catch (OperationCanceledException) { }
        finally { if (runCts != null && runCts.Token == token) { runCts.Dispose(); runCts = null; } }
    }
    void StopClicking()
    {
        if (!running) return;
        running = false; runCts?.Cancel(); UpdateIdle("●  STOPPED  —  ready");
    }
    void UpdateIdle(string message)
    {
        startButton.Text = "START  (" + hotkeyDisplay.Text + ")";
        startButton.BackColor = Color.FromArgb(235, 239, 244);
        status.Text = message; status.ForeColor = Muted;
    }
    void DoClick(int button)
    {
        uint down = button switch { 1 => RIGHTDOWN, 2 => MIDDLEDOWN, _ => LEFTDOWN };
        uint up = button switch { 1 => RIGHTUP, 2 => MIDDLEUP, _ => LEFTUP };
        SendInput(2, new[] { new INPUT { type = INPUT_MOUSE, mi = new MOUSEINPUT { dwFlags = down } }, new INPUT { type = INPUT_MOUSE, mi = new MOUSEINPUT { dwFlags = up } } }, Marshal.SizeOf<INPUT>());
    }

    void ToggleRecording()
    {
        if (!recording)
        {
            recordingData.Clear(); recordWatch.Restart(); lastRecordMs = 0; recording = true;
            recordButton.Text = "STOP RECORDING"; recordInfo.Text = "Recording...";
            recordTimer.Start();
        }
        else
        {
            recording = false; recordTimer.Stop(); recordWatch.Stop();
            recordButton.Text = "RECORD CLICKS"; recordInfo.Text = $"{recordingData.Count} event(s)";
        }
    }
    void RecordTimer_Tick(object? sender, EventArgs e)
    {
        bool left = (GetAsyncKeyState(0x01) & 0x8000) != 0;
        bool right = (GetAsyncKeyState(0x02) & 0x8000) != 0;
        bool middle = (GetAsyncKeyState(0x04) & 0x8000) != 0;
        int button = left && !wasLeft ? 0 : right && !wasRight ? 1 : middle && !wasMiddle ? 2 : -1;
        if (button >= 0 && recordingData.Count < 5000)
        {
            GetCursorPos(out var p); long now = recordWatch.ElapsedMilliseconds;
            recordingData.Add(new RecordedClick(p.X, p.Y, button, recordingData.Count == 0 ? 0 : now - lastRecordMs));
            lastRecordMs = now; recordInfo.Text = $"{recordingData.Count} event(s)";
        }
        wasLeft = left; wasRight = right; wasMiddle = middle;
    }
    async Task PlaybackRecording()
    {
        if (recordingData.Count == 0 || running || recording) return;
        playbackButton.Enabled = false; status.Text = "●  PLAYBACK  —  replaying recorded clicks";
        try
        {
            foreach (var item in recordingData)
            {
                await Task.Delay((int)Math.Clamp(item.DelayMs, 0, 60000));
                SetCursorPos(item.X, item.Y); DoClick(item.Button);
            }
            status.Text = "●  PLAYBACK COMPLETE";
        }
        finally { playbackButton.Enabled = true; }
    }
}
