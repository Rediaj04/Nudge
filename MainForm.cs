using System.Drawing;
using System.IO;
using System.Text.Json;
using System.Windows.Forms;

namespace Nudge;

internal sealed class MainForm : Form
{
    private const int HotkeyId = 0xB001;

    private static readonly Color Accent = Color.FromArgb(37, 99, 235);
    private static readonly Color AccentHover = Color.FromArgb(29, 78, 216);
    private static readonly Color StopColor = Color.FromArgb(220, 38, 38);
    private static readonly Color StopHover = Color.FromArgb(185, 28, 28);
    private static readonly Color Muted = Color.FromArgb(100, 116, 139);
    private static readonly Color TextDark = Color.FromArgb(15, 23, 42);
    private static readonly Color Border = Color.FromArgb(203, 213, 225);

    private readonly ClickerEngine _engine = new();
    private readonly System.Windows.Forms.Timer _captureTimer = new();

    private NumericUpDown _hours = null!;
    private NumericUpDown _minutes = null!;
    private NumericUpDown _seconds = null!;
    private NumericUpDown _millis = null!;
    private ComboBox _buttonBox = null!;
    private ComboBox _typeBox = null!;
    private ComboBox _languageBox = null!;
    private CheckBox _limitCheck = null!;
    private NumericUpDown _limitCount = null!;
    private CheckBox _fixedPosCheck = null!;
    private Button _captureBtn = null!;
    private Button _startBtn = null!;
    private Label _posLabel = null!;
    private Label _statusLabel = null!;
    private Label _hotkeyLabel = null!;
    private Label _subtitle = null!;
    private Label _hintLabel = null!;
    private Label _clicksLabel = null!;
    private GroupBox _intervalGroup = null!;
    private GroupBox _mouseGroup = null!;
    private GroupBox _repeatGroup = null!;
    private GroupBox _positionGroup = null!;
    private ToolStripMenuItem _trayOpen = null!;
    private ToolStripMenuItem _trayExit = null!;
    private NotifyIcon _tray = null!;

    private Point _fixedPosition;
    private int _captureSeconds;
    private long _lastHotkeyTick;
    private bool _hotkeyBusy;
    private bool _loading;
    private string _languageCode = L.DetectFromSystem();

    public MainForm()
    {
        Text = "Nudge";
        StartPosition = FormStartPosition.CenterScreen;
        FormBorderStyle = FormBorderStyle.FixedSingle;
        MaximizeBox = false;
        AutoScaleMode = AutoScaleMode.Dpi;
        ClientSize = new Size(424, 500);
        BackColor = Color.FromArgb(248, 250, 252);
        Font = new Font("Segoe UI", 9.75f);
        Icon = SystemIcons.Application;

        BuildUi();
        SetupTray();
        WireEvents();
        ApplyLanguage(_languageCode);
        LoadSettings();
    }

    // ---------------------------------------------------------------- UI

    private void BuildUi()
    {
        var brand = new Label
        {
            Text = "Nudge",
            Font = new Font("Segoe UI", 20f, FontStyle.Bold),
            ForeColor = TextDark,
            AutoSize = true,
            Location = new Point(18, 8),
        };
        Controls.Add(brand);

        _subtitle = new Label
        {
            Text = string.Empty,
            Font = new Font("Segoe UI", 9f),
            ForeColor = Muted,
            AutoSize = true,
            Location = new Point(20, 45),
        };
        Controls.Add(_subtitle);

        _languageBox = new ComboBox
        {
            DropDownStyle = ComboBoxStyle.DropDownList,
            Location = new Point(274, 10),
            Width = 132,
            Font = new Font("Segoe UI", 9f),
        };
        foreach (var language in L.Languages)
            _languageBox.Items.Add(language.NativeName);
        _languageBox.SelectedIndex = 0;
        Controls.Add(_languageBox);

        _hotkeyLabel = new Label
        {
            Text = string.Empty,
            Font = new Font("Segoe UI", 9f),
            ForeColor = Muted,
            AutoSize = false,
            Size = new Size(132, 18),
            TextAlign = ContentAlignment.MiddleRight,
            Location = new Point(274, 38),
        };
        Controls.Add(_hotkeyLabel);

        _intervalGroup = NewGroup(16, 70, 392, 66);
        _hours = NewNumber(14, 24, 62, 0, 99, 0);
        _minutes = NewNumber(94, 24, 62, 0, 59, 0);
        _seconds = NewNumber(174, 24, 62, 0, 59, 0);
        _millis = NewNumber(254, 24, 70, 0, 999, 100);
        _intervalGroup.Controls.AddRange(new Control[]
        {
            _hours, Separator(80, 25), _minutes, Separator(160, 25),
            _seconds, Separator(240, 25), _millis,
        });
        Controls.Add(_intervalGroup);

        _mouseGroup = NewGroup(16, 146, 392, 66);
        _buttonBox = new ComboBox
        {
            DropDownStyle = ComboBoxStyle.DropDownList,
            Location = new Point(14, 24),
            Width = 178,
            Font = new Font("Segoe UI", 10f),
        };
        _typeBox = new ComboBox
        {
            DropDownStyle = ComboBoxStyle.DropDownList,
            Location = new Point(206, 24),
            Width = 178,
            Font = new Font("Segoe UI", 10f),
        };
        _mouseGroup.Controls.AddRange(new Control[] { _buttonBox, _typeBox });
        Controls.Add(_mouseGroup);

        _repeatGroup = NewGroup(16, 222, 392, 66);
        _limitCheck = new CheckBox
        {
            Text = string.Empty,
            Location = new Point(14, 27),
            AutoSize = true,
        };
        _limitCount = NewNumber(112, 24, 100, 1, 1_000_000, 100);
        _limitCount.Enabled = false;
        _clicksLabel = new Label
        {
            Text = string.Empty,
            Location = new Point(220, 28),
            AutoSize = true,
            ForeColor = Muted,
        };
        _repeatGroup.Controls.AddRange(new Control[] { _limitCheck, _limitCount, _clicksLabel });
        Controls.Add(_repeatGroup);

        _positionGroup = NewGroup(16, 298, 392, 86);
        _fixedPosCheck = new CheckBox
        {
            Text = string.Empty,
            Location = new Point(14, 27),
            AutoSize = true,
        };
        _captureBtn = new Button
        {
            Text = string.Empty,
            Location = new Point(196, 22),
            Size = new Size(120, 28),
            FlatStyle = FlatStyle.Flat,
        };
        _captureBtn.FlatAppearance.BorderColor = Border;
        _posLabel = new Label
        {
            Text = "—",
            Location = new Point(324, 28),
            AutoSize = true,
            ForeColor = Muted,
        };
        _positionGroup.Controls.AddRange(new Control[] { _fixedPosCheck, _captureBtn, _posLabel });
        Controls.Add(_positionGroup);

        _startBtn = new Button
        {
            Text = string.Empty,
            Location = new Point(16, 398),
            Size = new Size(392, 52),
            FlatStyle = FlatStyle.Flat,
            BackColor = Accent,
            ForeColor = Color.White,
            Font = new Font("Segoe UI", 12f, FontStyle.Bold),
            Cursor = Cursors.Hand,
        };
        _startBtn.FlatAppearance.BorderSize = 0;
        _startBtn.FlatAppearance.MouseOverBackColor = AccentHover;
        Controls.Add(_startBtn);

        _statusLabel = new Label
        {
            Text = string.Empty,
            Location = new Point(18, 458),
            AutoSize = true,
            ForeColor = Muted,
            Font = new Font("Segoe UI", 9f),
        };
        Controls.Add(_statusLabel);

        _hintLabel = new Label
        {
            Text = string.Empty,
            Location = new Point(18, 478),
            AutoSize = true,
            ForeColor = Color.FromArgb(148, 163, 184),
            Font = new Font("Segoe UI", 8.25f),
        };
        Controls.Add(_hintLabel);
    }

    private static GroupBox NewGroup(int x, int y, int width, int height) => new()
    {
        Text = string.Empty,
        Location = new Point(x, y),
        Size = new Size(width, height),
        ForeColor = Color.FromArgb(71, 85, 105),
        Font = new Font("Segoe UI", 8.75f),
    };

    private static NumericUpDown NewNumber(int x, int y, int width, decimal min, decimal max, decimal value) => new()
    {
        Location = new Point(x, y),
        Width = width,
        Minimum = min,
        Maximum = max,
        Value = Math.Min(max, Math.Max(min, value)),
        BorderStyle = BorderStyle.FixedSingle,
        TextAlign = HorizontalAlignment.Center,
        Font = new Font("Segoe UI", 10f),
    };

    private static Label Separator(int x, int y) => new()
    {
        Text = ":",
        Location = new Point(x, y),
        AutoSize = true,
        ForeColor = Color.FromArgb(148, 163, 184),
        Font = new Font("Segoe UI", 10f, FontStyle.Bold),
    };

    private void SetupTray()
    {
        var menu = new ContextMenuStrip();
        _trayOpen = new ToolStripMenuItem();
        _trayOpen.Click += (_, _) => RestoreFromTray();
        _trayExit = new ToolStripMenuItem();
        _trayExit.Click += (_, _) => Close();

        menu.Items.Add(_trayOpen);
        menu.Items.Add(new ToolStripSeparator());
        menu.Items.Add(_trayExit);

        _tray = new NotifyIcon
        {
            Icon = SystemIcons.Application,
            Text = "Nudge",
            Visible = true,
            ContextMenuStrip = menu,
        };
        _tray.DoubleClick += (_, _) => RestoreFromTray();
    }

    private void WireEvents()
    {
        _captureTimer.Interval = 1000;
        _captureTimer.Tick += CaptureTick;

        _captureBtn.Click += (_, _) => BeginCapture();
        _startBtn.Click += (_, _) => Toggle();

        _languageBox.SelectedIndexChanged += (_, _) =>
        {
            if (_loading) return;

            int index = _languageBox.SelectedIndex;
            if (index >= 0 && index < L.Languages.Length)
                ApplyLanguage(L.Languages[index].Code);
        };

        _limitCheck.CheckedChanged += (_, _) =>
            _limitCount.Enabled = _limitCheck.Checked && !_engine.IsRunning;

        _fixedPosCheck.CheckedChanged += (_, _) =>
        {
            if (_loading) return;

            if (_fixedPosCheck.Checked && Native.TryGetCursor(out var p))
            {
                _fixedPosition = new Point(p.X, p.Y);
                _posLabel.Text = $"{p.X}, {p.Y}";
            }
            else if (!_fixedPosCheck.Checked)
            {
                _posLabel.Text = "—";
            }
        };

        _engine.Progress += OnEngineProgress;
        _engine.Completed += OnEngineCompleted;
    }

    // --------------------------------------------------------- idiomas

    private void ApplyLanguage(string code)
    {
        L.SetLanguage(code);
        _languageCode = L.Current;

        _subtitle.Text = L.T("subtitle");
        _intervalGroup.Text = L.T("interval.group");
        _mouseGroup.Text = L.T("mouse.group");
        _repeatGroup.Text = L.T("repeat.group");
        _positionGroup.Text = L.T("position.group");

        RebuildCombo(_buttonBox, L.T("mouse.left"), L.T("mouse.right"), L.T("mouse.middle"));
        RebuildCombo(_typeBox, L.T("type.single"), L.T("type.double"));

        _limitCheck.Text = L.T("repeat.limit");
        _clicksLabel.Text = L.T("repeat.clicks");
        _fixedPosCheck.Text = L.T("position.fixed");
        _captureBtn.Text = L.T("position.capture");
        _hotkeyLabel.Text = _hotkeyBusy ? L.T("hotkey.busy") : L.T("hotkey.label");
        _startBtn.Text = _engine.IsRunning ? L.T("stop") : L.T("start");
        _statusLabel.Text = _engine.IsRunning ? L.T("status.running") : L.T("status.ready");
        _hintLabel.Text = L.T("hint");
        _trayOpen.Text = L.T("tray.open");
        _trayExit.Text = L.T("tray.exit");

        int index = Array.FindIndex(L.Languages, l => l.Code == _languageCode);
        _loading = true;
        _languageBox.SelectedIndex = index < 0 ? 0 : index;
        _loading = false;
    }

    private static void RebuildCombo(ComboBox combo, params string[] items)
    {
        int index = combo.SelectedIndex;

        combo.BeginUpdate();
        combo.Items.Clear();
        combo.Items.AddRange(items);
        combo.EndUpdate();

        combo.SelectedIndex = Math.Clamp(index, 0, items.Length - 1);
    }

    // --------------------------------------------------------- acciones

    private void Toggle()
    {
        if (_engine.IsRunning)
            _engine.Stop();
        else
            StartClicker();
    }

    private void StartClicker()
    {
        if (_engine.IsRunning || _captureTimer.Enabled) return;

        decimal total = _hours.Value * 3_600_000m
                      + _minutes.Value * 60_000m
                      + _seconds.Value * 1_000m
                      + _millis.Value;

        _engine.IntervalMs = Math.Max(1, (int)total);
        _engine.Button = (MouseButton)Math.Max(0, _buttonBox.SelectedIndex);
        _engine.DoubleClick = _typeBox.SelectedIndex == 1;
        _engine.RepeatCount = _limitCheck.Checked ? (int)_limitCount.Value : 0;
        _engine.UseFixedPosition = _fixedPosCheck.Checked;
        _engine.FixedPosition = _fixedPosition;

        SetRunningUi(true);
        _statusLabel.Text = L.T("status.running");
        _engine.Start();
    }

    private void BeginCapture()
    {
        if (_engine.IsRunning || _captureTimer.Enabled) return;

        _captureSeconds = 3;
        _captureBtn.Enabled = false;
        _posLabel.Text = L.T("position.capturing", _captureSeconds);
        _captureTimer.Start();
    }

    private void CaptureTick(object? sender, EventArgs e)
    {
        _captureSeconds--;

        if (_captureSeconds > 0)
        {
            _posLabel.Text = L.T("position.capturing", _captureSeconds);
            return;
        }

        _captureTimer.Stop();
        _captureBtn.Enabled = true;

        if (Native.TryGetCursor(out var p))
        {
            _fixedPosCheck.Checked = true;
            _fixedPosition = new Point(p.X, p.Y);
            _posLabel.Text = $"{p.X}, {p.Y}";
        }
    }

    private void SetRunningUi(bool running)
    {
        _startBtn.Text = running ? L.T("stop") : L.T("start");
        _startBtn.BackColor = running ? StopColor : Accent;
        _startBtn.FlatAppearance.MouseOverBackColor = running ? StopHover : AccentHover;

        _hours.Enabled = !running;
        _minutes.Enabled = !running;
        _seconds.Enabled = !running;
        _millis.Enabled = !running;
        _buttonBox.Enabled = !running;
        _typeBox.Enabled = !running;
        _languageBox.Enabled = !running;
        _limitCheck.Enabled = !running;
        _fixedPosCheck.Enabled = !running;
        _captureBtn.Enabled = !running;
        _limitCount.Enabled = !running && _limitCheck.Checked;
    }

    private void OnEngineProgress(int total)
    {
        Post(() =>
        {
            _statusLabel.Text = L.T("status.runningCount", total);
            _tray.Text = $"Nudge · {total}";
        });
    }

    private void OnEngineCompleted(int total)
    {
        Post(() =>
        {
            SetRunningUi(false);
            _statusLabel.Text = L.T("status.stopped", total);
            _tray.Text = "Nudge";
        });
    }

    private void Post(Action action)
    {
        if (IsDisposed || !IsHandleCreated) return;

        try
        {
            BeginInvoke(action);
        }
        catch (ObjectDisposedException) { }
        catch (InvalidOperationException) { }
    }

    private void RestoreFromTray()
    {
        WindowState = FormWindowState.Normal;
        Show();
        Activate();
    }

    // ----------------------------------------------------------- ventana

    protected override void OnHandleCreated(EventArgs e)
    {
        base.OnHandleCreated(e);

        if (!Native.RegisterGlobalHotkey(Handle, HotkeyId, (uint)Keys.F6))
        {
            _hotkeyBusy = true;
            _hotkeyLabel.Text = L.T("hotkey.busy");
        }
    }

    protected override void OnHandleDestroyed(EventArgs e)
    {
        Native.UnregisterGlobalHotkey(Handle, HotkeyId);
        base.OnHandleDestroyed(e);
    }

    protected override void WndProc(ref Message m)
    {
        if (m.Msg == Native.WM_HOTKEY && m.WParam.ToInt32() == HotkeyId)
        {
            long now = Environment.TickCount64;
            if (now - _lastHotkeyTick > 300)
            {
                _lastHotkeyTick = now;
                Toggle();
            }
        }

        base.WndProc(ref m);
    }

    protected override void OnResize(EventArgs e)
    {
        base.OnResize(e);

        if (WindowState == FormWindowState.Minimized)
            Hide();
    }

    protected override void OnFormClosing(FormClosingEventArgs e)
    {
        _captureTimer.Stop();
        _engine.Stop();
        SaveSettings();

        if (_tray is not null)
        {
            _tray.Visible = false;
            _tray.Dispose();
        }

        base.OnFormClosing(e);
    }

    // ---------------------------------------------------------- ajustes

    private static string SettingsPath => Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),
        "Nudge",
        "settings.json");

    private void LoadSettings()
    {
        try
        {
            if (!File.Exists(SettingsPath)) return;

            var settings = JsonSerializer.Deserialize<Settings>(File.ReadAllText(SettingsPath));
            if (settings is null) return;

            if (L.IsSupported(settings.Language) && settings.Language != _languageCode)
                ApplyLanguage(settings.Language);

            _loading = true;

            _hours.Value = Clamp(settings.Hours, _hours);
            _minutes.Value = Clamp(settings.Minutes, _minutes);
            _seconds.Value = Clamp(settings.Seconds, _seconds);
            _millis.Value = Clamp(settings.Millis, _millis);

            if (settings.Button >= 0 && settings.Button < _buttonBox.Items.Count)
                _buttonBox.SelectedIndex = settings.Button;
            if (settings.Type >= 0 && settings.Type < _typeBox.Items.Count)
                _typeBox.SelectedIndex = settings.Type;

            _limitCheck.Checked = settings.Limit;
            _limitCount.Value = Clamp(settings.LimitCount, _limitCount);

            _fixedPosCheck.Checked = settings.Fixed;
            if (settings.Fixed)
            {
                _fixedPosition = new Point(settings.X, settings.Y);
                _posLabel.Text = $"{settings.X}, {settings.Y}";
            }

            _limitCount.Enabled = _limitCheck.Checked;
            _loading = false;
        }
        catch
        {
            _loading = false;
        }
    }

    private void SaveSettings()
    {
        try
        {
            Directory.CreateDirectory(Path.GetDirectoryName(SettingsPath)!);

            var settings = new Settings
            {
                Hours = (int)_hours.Value,
                Minutes = (int)_minutes.Value,
                Seconds = (int)_seconds.Value,
                Millis = (int)_millis.Value,
                Button = _buttonBox.SelectedIndex,
                Type = _typeBox.SelectedIndex,
                Limit = _limitCheck.Checked,
                LimitCount = (int)_limitCount.Value,
                Fixed = _fixedPosCheck.Checked,
                X = _fixedPosition.X,
                Y = _fixedPosition.Y,
                Language = _languageCode,
            };

            File.WriteAllText(SettingsPath,
                JsonSerializer.Serialize(settings, new JsonSerializerOptions { WriteIndented = true }));
        }
        catch
        {
            // guardar ajustes nunca debe romper el cierre
        }
    }

    private static decimal Clamp(decimal value, NumericUpDown box)
        => Math.Min(box.Maximum, Math.Max(box.Minimum, value));

    private sealed class Settings
    {
        public int Hours { get; set; }
        public int Minutes { get; set; }
        public int Seconds { get; set; }
        public int Millis { get; set; } = 100;
        public int Button { get; set; }
        public int Type { get; set; }
        public bool Limit { get; set; }
        public int LimitCount { get; set; } = 100;
        public bool Fixed { get; set; }
        public int X { get; set; }
        public int Y { get; set; }
        public string Language { get; set; } = "en";
    }
}
