using System.Drawing;
using System.IO;
using System.Text.Json;
using System.Windows.Forms;

namespace Nudge;

internal sealed class MainForm : Form
{
    private const int HotkeyId = 0xB001;

    private readonly ClickerEngine _engine = new();
    private readonly System.Windows.Forms.Timer _captureTimer = new();
    private readonly List<Point> _points = new();

    private NumericUpDown _hours = null!;
    private NumericUpDown _minutes = null!;
    private NumericUpDown _seconds = null!;
    private NumericUpDown _millis = null!;
    private SelectorButton _buttonButton = null!;
    private SelectorButton _typeButton = null!;
    private SelectorButton _languageButton = null!;
    private CheckBox _limitCheck = null!;
    private CheckBox _themeCheck = null!;
    private NumericUpDown _limitCount = null!;
    private ListBox _pointsBox = null!;
    private Label _pointsHint = null!;
    private Button _addPointBtn = null!;
    private Button _removePointBtn = null!;
    private Button _clearPointBtn = null!;
    private Button _hotkeyBtn = null!;
    private Button _startBtn = null!;
    private Label _statusLabel = null!;
    private Label _hotkeyHint = null!;
    private Label _subtitle = null!;
    private Label _clicksLabel = null!;
    private ToolStripMenuItem _trayOpen = null!;
    private ToolStripMenuItem _trayExit = null!;
    private NotifyIcon _tray = null!;

    private int _captureSeconds;
    private long _lastHotkeyTick;
    private bool _hotkeyBusy;
    private bool _capturingHotkey;
    private bool _loading;
    private bool _dark;
    private Keys _hotkeyKey = Keys.F6;
    private uint _hotkeyModifiers;
    private string _languageCode = L.DetectFromSystem();

    public MainForm()
    {
        _dark = SystemPrefersDark();
        Theme.Dark = _dark;

        Text = "Nudge";
        StartPosition = FormStartPosition.CenterScreen;
        FormBorderStyle = FormBorderStyle.FixedSingle;
        MaximizeBox = false;
        KeyPreview = true;
        AutoScaleMode = AutoScaleMode.Dpi;
        ClientSize = new Size(460, 644);
        BackColor = Theme.Back;
        Font = new Font("Segoe UI", 9.75f);
        Icon = SystemIcons.Application;

        BuildUi();
        SetupTray();
        WireEvents();
        ApplyLanguage(_languageCode);
        LoadSettings();
        ApplyTheme();
    }

    // ---------------------------------------------------------------- UI

    private void BuildUi()
    {
        var brand = new Label
        {
            Text = "Nudge",
            Font = new Font("Segoe UI", 22f, FontStyle.Bold),
            ForeColor = Theme.Text,
            AutoSize = true,
            Location = new Point(20, 4),
        };
        Controls.Add(brand);

        _subtitle = new Label
        {
            Text = string.Empty,
            Tag = "muted",
            Font = new Font("Segoe UI", 9f),
            ForeColor = Theme.Muted,
            AutoSize = true,
            Location = new Point(22, 43),
        };
        Controls.Add(_subtitle);

        _languageButton = new SelectorButton
        {
            Location = new Point(294, 8),
            Size = new Size(150, 26),
            Font = new Font("Segoe UI", 9f),
            TabStop = false,
        };
        _languageButton.SetItems(L.Languages.Select(l => l.NativeName).ToArray());
        _languageButton.Select(0, false);
        Controls.Add(_languageButton);

        _themeCheck = new CheckBox
        {
            Text = string.Empty,
            Location = new Point(294, 37),
            Size = new Size(150, 22),
            Font = new Font("Segoe UI", 9f),
            Checked = _dark,
        };
        Controls.Add(_themeCheck);

        // --- Intervalo -------------------------------------------------
        var interval = NewCard("interval.group", 16, 72, 428, 74);
        _hours = NewNumber(16, 32, 80, 0, 99, 0);
        _minutes = NewNumber(116, 32, 80, 0, 59, 0);
        _seconds = NewNumber(216, 32, 80, 0, 59, 0);
        _millis = NewNumber(316, 32, 80, 0, 999, 100);
        interval.Controls.AddRange(new Control[]
        {
            _hours, Separator(102, 33), _minutes, Separator(202, 33),
            _seconds, Separator(302, 33), _millis,
        });

        // --- Botón y tipo ----------------------------------------------
        var click = NewCard("mouse.group", 16, 154, 428, 74);
        _buttonButton = new SelectorButton
        {
            Location = new Point(16, 32),
            Size = new Size(186, 26),
        };
        _typeButton = new SelectorButton
        {
            Location = new Point(214, 32),
            Size = new Size(186, 26),
        };
        click.Controls.AddRange(new Control[] { _buttonButton, _typeButton });

        // --- Repeticiones ----------------------------------------------
        var repeat = NewCard("repeat.group", 16, 236, 428, 74);
        _limitCheck = new CheckBox
        {
            Text = string.Empty,
            Location = new Point(16, 36),
            AutoSize = true,
        };
        _limitCount = NewNumber(130, 32, 110, 1, 1_000_000, 100);
        _limitCount.Enabled = false;
        _clicksLabel = new Label
        {
            Text = string.Empty,
            Tag = "muted",
            Location = new Point(252, 38),
            AutoSize = true,
            ForeColor = Theme.Muted,
        };
        repeat.Controls.AddRange(new Control[] { _limitCheck, _limitCount, _clicksLabel });

        // --- Puntos de clic --------------------------------------------
        var points = NewCard("points.group", 16, 318, 428, 152);
        _pointsBox = new ListBox
        {
            Location = new Point(16, 32),
            Size = new Size(244, 100),
            BorderStyle = BorderStyle.FixedSingle,
            IntegralHeight = false,
            Font = new Font("Segoe UI", 9.5f),
        };
        _pointsHint = new Label
        {
            Location = new Point(16, 32),
            Size = new Size(244, 100),
            TextAlign = ContentAlignment.MiddleCenter,
            BorderStyle = BorderStyle.FixedSingle,
            Font = new Font("Segoe UI", 8.25f),
            Tag = "inputbox",
            ForeColor = Theme.Muted,
        };
        _addPointBtn = NewButton(string.Empty, 276, 32, 136, 28);
        _removePointBtn = NewButton(string.Empty, 276, 66, 136, 28);
        _clearPointBtn = NewButton(string.Empty, 276, 100, 136, 28);
        points.Controls.AddRange(new Control[]
        {
            _pointsHint, _pointsBox, _addPointBtn, _removePointBtn, _clearPointBtn,
        });

        // --- Atajo ------------------------------------------------------
        var hotkey = NewCard("hotkey.group", 16, 478, 428, 72);
        _hotkeyBtn = NewButton(string.Empty, 16, 32, 160, 30);
        _hotkeyHint = new Label
        {
            Text = string.Empty,
            Tag = "muted",
            Location = new Point(188, 34),
            Size = new Size(224, 38),
            Font = new Font("Segoe UI", 8.25f),
            ForeColor = Theme.Muted,
        };
        hotkey.Controls.AddRange(new Control[] { _hotkeyBtn, _hotkeyHint });

        // --- Inicio y estado -------------------------------------------
        _startBtn = new Button
        {
            Text = string.Empty,
            Location = new Point(16, 558),
            Size = new Size(428, 52),
            FlatStyle = FlatStyle.Flat,
            BackColor = Theme.Accent,
            ForeColor = Color.White,
            Font = new Font("Segoe UI", 12f, FontStyle.Bold),
            Cursor = Cursors.Hand,
            Tag = "accent",
        };
        _startBtn.FlatAppearance.BorderSize = 0;
        _startBtn.FlatAppearance.MouseOverBackColor = Theme.AccentHover;
        Controls.Add(_startBtn);

        _statusLabel = new Label
        {
            Text = string.Empty,
            Tag = "muted",
            Location = new Point(18, 618),
            AutoSize = true,
            ForeColor = Theme.Muted,
            Font = new Font("Segoe UI", 9f),
        };
        Controls.Add(_statusLabel);
    }

    private Panel NewCard(string titleKey, int x, int y, int width, int height)
    {
        var card = new Panel
        {
            Location = new Point(x, y),
            Size = new Size(width, height),
            BackColor = Theme.Card,
            Tag = titleKey,
        };

        card.Paint += (_, e) =>
        {
            using var pen = new Pen(Theme.Border);
            e.Graphics.DrawRectangle(pen, 0, 0, card.Width - 1, card.Height - 1);
        };

        var title = new Label
        {
            Name = "title",
            Text = string.Empty,
            Font = new Font("Segoe UI", 9f, FontStyle.Bold),
            ForeColor = Theme.Text,
            AutoSize = true,
            BackColor = Color.Transparent,
            Location = new Point(14, 9),
        };
        card.Controls.Add(title);

        Controls.Add(card);
        return card;
    }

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

    private static Button NewButton(string text, int x, int y, int width, int height)
    {
        var button = new Button
        {
            Text = text,
            Location = new Point(x, y),
            Size = new Size(width, height),
            FlatStyle = FlatStyle.Flat,
            BackColor = Theme.Card,
            ForeColor = Theme.Text,
            Font = new Font("Segoe UI", 9.25f),
            Cursor = Cursors.Hand,
        };
        button.FlatAppearance.BorderColor = Theme.Border;
        button.FlatAppearance.MouseOverBackColor = Theme.Hover;
        return button;
    }

    private static Label Separator(int x, int y) => new()
    {
        Text = ":",
        Location = new Point(x, y),
        AutoSize = true,
        ForeColor = Theme.Muted,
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

        _addPointBtn.Click += (_, _) => BeginAddPoint();
        _removePointBtn.Click += (_, _) => RemovePoint();
        _clearPointBtn.Click += (_, _) => ClearPoints();
        _hotkeyBtn.Click += (_, _) => BeginHotkeyCapture();
        _startBtn.Click += (_, _) => Toggle();

        _languageButton.SelectionChanged += (_, _) =>
        {
            if (_loading) return;

            int index = _languageButton.SelectedIndex;
            if (index >= 0 && index < L.Languages.Length)
                ApplyLanguage(L.Languages[index].Code);
        };

        _themeCheck.CheckedChanged += (_, _) =>
        {
            if (_loading) return;

            Theme.Dark = _themeCheck.Checked;
            ApplyTheme();
        };

        _limitCheck.CheckedChanged += (_, _) =>
        {
            if (_loading) return;
            _limitCount.Enabled = _limitCheck.Checked && !_engine.IsRunning;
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
        _themeCheck.Text = L.T("theme.dark");
        _limitCheck.Text = L.T("repeat.limit");
        _clicksLabel.Text = L.T("repeat.clicks");
        _hotkeyHint.Text = L.T("hotkey.hint");

        foreach (Control control in Controls)
        {
            if (control is Panel card && card.Tag is string key)
            {
                var title = card.Controls.Find("title", false);
                if (title.Length > 0 && title[0] is Label label)
                    label.Text = L.T(key);
            }
        }

        int buttonIndex = _buttonButton.SelectedIndex;
        int typeIndex = _typeButton.SelectedIndex;

        _buttonButton.SetItems(L.T("mouse.left"), L.T("mouse.right"), L.T("mouse.middle"));
        _buttonButton.Select(buttonIndex, false);

        _typeButton.SetItems(L.T("type.single"), L.T("type.double"), L.T("mouse.triple"));
        _typeButton.Select(typeIndex, false);

        _addPointBtn.Text = L.T("points.add");
        _removePointBtn.Text = L.T("points.remove");
        _clearPointBtn.Text = L.T("points.clear");
        _startBtn.Text = _engine.IsRunning ? L.T("stop") : L.T("start");
        _statusLabel.Text = _engine.IsRunning ? L.T("status.running") : L.T("status.ready");
        _trayOpen.Text = L.T("tray.open");
        _trayExit.Text = L.T("tray.exit");

        UpdateHotkeyUi();
        RefreshPoints();

        int index = Array.FindIndex(L.Languages, l => l.Code == _languageCode);
        _loading = true;
        _languageButton.Select(index < 0 ? 0 : index, false);
        _loading = false;
    }

    // ------------------------------------------------------------ tema

    private void ApplyTheme()
    {
        BackColor = Theme.Back;

        StyleControl(this);

        _startBtn.BackColor = Theme.Accent;
        _startBtn.FlatAppearance.MouseOverBackColor = Theme.AccentHover;
        if (_engine.IsRunning)
        {
            _startBtn.BackColor = Theme.Stop;
            _startBtn.FlatAppearance.MouseOverBackColor = Theme.StopHover;
        }

        foreach (var selector in new[] { _buttonButton, _typeButton, _languageButton })
        {
            selector.Menu.Renderer = new ToolStripProfessionalRenderer(new ThemedColorTable());
            selector.Menu.BackColor = Theme.Card;
            selector.Menu.ForeColor = Theme.Text;

            foreach (ToolStripItem item in selector.Menu.Items)
            {
                item.BackColor = Theme.Card;
                item.ForeColor = Theme.Text;
            }
        }

        Invalidate(true);
    }

    private static void StyleControl(Control parent)
    {
        foreach (Control control in parent.Controls)
        {
            switch (control)
            {
                case Panel:
                    control.BackColor = Theme.Card;
                    break;

                case Label:
                    control.BackColor = TagIs(control, "inputbox") ? Theme.Input : Color.Transparent;
                    control.ForeColor = TagIs(control, "muted") || TagIs(control, "inputbox")
                        ? Theme.Muted
                        : Theme.Text;
                    break;

                case CheckBox:
                    control.BackColor = Color.Transparent;
                    control.ForeColor = Theme.Text;
                    break;

                case NumericUpDown:
                    control.BackColor = Theme.Input;
                    control.ForeColor = Theme.Text;
                    break;

                case ComboBox combo:
                    combo.BackColor = Theme.Input;
                    combo.ForeColor = Theme.Text;
                    combo.FlatStyle = FlatStyle.Flat;
                    break;

                case ListBox:
                    control.BackColor = Theme.Input;
                    control.ForeColor = Theme.Text;
                    break;

                case Button button:
                    if (TagIs(button, "accent"))
                    {
                        button.BackColor = Theme.Accent;
                        button.ForeColor = Color.White;
                    }
                    else
                    {
                        button.BackColor = Theme.Card;
                        button.ForeColor = Theme.Text;
                        button.FlatAppearance.BorderColor = Theme.Border;
                        button.FlatAppearance.MouseOverBackColor = Theme.Hover;
                    }
                    break;
            }

            StyleControl(control);
        }
    }

    private static bool TagIs(Control control, string tag) => control.Tag as string == tag;

    private static bool SystemPrefersDark()
    {
        try
        {
            using var key = Microsoft.Win32.Registry.CurrentUser.OpenSubKey(
                @"Software\Microsoft\Windows\CurrentVersion\Themes\Personalize");
            return Convert.ToInt32(key?.GetValue("AppsUseLightTheme") ?? 1) == 0;
        }
        catch
        {
            return false;
        }
    }

    // ------------------------------------------------------- atajo

    private string HotkeyText()
    {
        var parts = new List<string>();
        if ((_hotkeyModifiers & Native.MOD_CONTROL) != 0) parts.Add("Ctrl");
        if ((_hotkeyModifiers & Native.MOD_ALT) != 0) parts.Add("Alt");
        if ((_hotkeyModifiers & Native.MOD_SHIFT) != 0) parts.Add("Shift");
        if ((_hotkeyModifiers & Native.MOD_WIN) != 0) parts.Add("Win");
        parts.Add(new KeysConverter().ConvertToString(_hotkeyKey) ?? _hotkeyKey.ToString());
        return string.Join("+", parts);
    }

    private void UpdateHotkeyUi()
    {
        if (_capturingHotkey)
        {
            _hotkeyBtn.Text = L.T("hotkey.press");
            return;
        }

        _hotkeyBtn.Text = _hotkeyBusy ? L.T("hotkey.unavailable") : HotkeyText();
        _hotkeyHint.Text = L.T("hotkey.hint");
    }

    private void BeginHotkeyCapture()
    {
        if (_engine.IsRunning || _capturingHotkey) return;

        _capturingHotkey = true;
        Native.UnregisterGlobalHotkey(Handle, HotkeyId);
        _hotkeyBtn.Text = L.T("hotkey.press");
        _hotkeyBtn.Focus();
    }

    private bool RegisterCurrentHotkey()
    {
        Native.UnregisterGlobalHotkey(Handle, HotkeyId);
        return Native.RegisterGlobalHotkey(Handle, HotkeyId, _hotkeyModifiers, (uint)_hotkeyKey);
    }

    protected override void OnKeyDown(KeyEventArgs e)
    {
        if (!_capturingHotkey)
        {
            base.OnKeyDown(e);
            return;
        }

        e.Handled = true;
        e.SuppressKeyPress = true;

        if (e.KeyCode == Keys.Escape)
        {
            _capturingHotkey = false;
            _hotkeyBusy = !RegisterCurrentHotkey();
            UpdateHotkeyUi();
            return;
        }

        if (e.KeyCode is Keys.ControlKey or Keys.ShiftKey or Keys.Menu or Keys.LWin or Keys.RWin)
            return;

        uint modifiers = 0;
        if (e.Control) modifiers |= Native.MOD_CONTROL;
        if (e.Alt) modifiers |= Native.MOD_ALT;
        if (e.Shift) modifiers |= Native.MOD_SHIFT;

        var oldKey = _hotkeyKey;
        var oldModifiers = _hotkeyModifiers;

        _hotkeyKey = e.KeyCode;
        _hotkeyModifiers = modifiers;
        _capturingHotkey = false;

        if (RegisterCurrentHotkey())
        {
            _hotkeyBusy = false;
            UpdateHotkeyUi();
            _statusLabel.Text = L.T("status.ready");
        }
        else
        {
            _hotkeyKey = oldKey;
            _hotkeyModifiers = oldModifiers;
            _hotkeyBusy = !RegisterCurrentHotkey();
            UpdateHotkeyUi();
            _statusLabel.Text = L.T("hotkey.unavailable");
        }
    }

    // --------------------------------------------------- puntos de clic

    private void BeginAddPoint()
    {
        if (_engine.IsRunning || _captureTimer.Enabled) return;

        _captureSeconds = 3;
        _addPointBtn.Enabled = false;
        _pointsBox.Visible = false;
        _pointsHint.Visible = true;
        _pointsHint.Text = L.T("position.capturing", _captureSeconds);
        _captureTimer.Start();
    }

    private void CaptureTick(object? sender, EventArgs e)
    {
        _captureSeconds--;

        if (_captureSeconds > 0)
        {
            _pointsHint.Text = L.T("position.capturing", _captureSeconds);
            return;
        }

        _captureTimer.Stop();
        _addPointBtn.Enabled = !_engine.IsRunning;

        if (Native.TryGetCursor(out var point))
        {
            _points.Add(new Point(point.X, point.Y));
            RefreshPoints();
        }
    }

    private void RemovePoint()
    {
        if (_points.Count == 0) return;

        int index = _pointsBox.SelectedIndex;
        if (index < 0 || index >= _points.Count)
            index = _points.Count - 1;

        _points.RemoveAt(index);
        RefreshPoints();
    }

    private void ClearPoints()
    {
        if (_points.Count == 0) return;

        _points.Clear();
        RefreshPoints();
    }

    private void RefreshPoints()
    {
        _pointsBox.BeginUpdate();
        _pointsBox.Items.Clear();
        for (int i = 0; i < _points.Count; i++)
            _pointsBox.Items.Add($"{i + 1}.   {_points[i].X}, {_points[i].Y}");
        _pointsBox.EndUpdate();

        bool empty = _points.Count == 0;
        _pointsBox.Visible = !empty;
        _pointsHint.Visible = empty;
        if (empty)
            _pointsHint.Text = L.T("points.empty");

        _removePointBtn.Visible = !empty;
        _clearPointBtn.Visible = !empty;
        _removePointBtn.Enabled = !empty && !_engine.IsRunning;
        _clearPointBtn.Enabled = !empty && !_engine.IsRunning;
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
        if (_engine.IsRunning || _captureTimer.Enabled || _capturingHotkey) return;

        decimal total = _hours.Value * 3_600_000m
                      + _minutes.Value * 60_000m
                      + _seconds.Value * 1_000m
                      + _millis.Value;

        _engine.IntervalMs = Math.Max(1, (int)total);
        _engine.Button = (MouseButton)Math.Max(0, _buttonButton.SelectedIndex);
        _engine.ClickCount = Math.Clamp(_typeButton.SelectedIndex + 1, 1, 3);
        _engine.RepeatCount = _limitCheck.Checked ? (int)_limitCount.Value : 0;
        _engine.Points = _points.ToArray();

        SetRunningUi(true);
        _statusLabel.Text = L.T("status.running");
        _engine.Start();
    }

    private void SetRunningUi(bool running)
    {
        _startBtn.Text = running ? L.T("stop") : L.T("start");
        _startBtn.BackColor = running ? Theme.Stop : Theme.Accent;
        _startBtn.FlatAppearance.MouseOverBackColor = running ? Theme.StopHover : Theme.AccentHover;

        _hours.Enabled = !running;
        _minutes.Enabled = !running;
        _seconds.Enabled = !running;
        _millis.Enabled = !running;
        _buttonButton.Enabled = !running;
        _typeButton.Enabled = !running;
        _languageButton.Enabled = !running;
        _limitCheck.Enabled = !running;
        _hotkeyBtn.Enabled = !running;
        _addPointBtn.Enabled = !running;
        _limitCount.Enabled = !running && _limitCheck.Checked;
        _removePointBtn.Enabled = !running && _points.Count > 0;
        _clearPointBtn.Enabled = !running && _points.Count > 0;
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

        _hotkeyBusy = !RegisterCurrentHotkey();
        UpdateHotkeyUi();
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

    protected override void OnShown(EventArgs e)
    {
        base.OnShown(e);
        ActiveControl = null;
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

            if (settings.Button >= 0 && settings.Button < 3)
                _buttonButton.Select(settings.Button, false);
            if (settings.Type >= 0 && settings.Type < 3)
                _typeButton.Select(settings.Type, false);

            _limitCheck.Checked = settings.Limit;
            _limitCount.Value = Clamp(settings.LimitCount, _limitCount);

            _points.Clear();
            if (settings.Points is { Count: > 0 })
            {
                foreach (var point in settings.Points)
                    _points.Add(new Point(point.X, point.Y));
            }
            else if (settings.Fixed)
            {
                // compatibilidad con la versión anterior
                _points.Add(new Point(settings.X, settings.Y));
            }

            if (Enum.IsDefined(typeof(Keys), settings.HotkeyKey))
                _hotkeyKey = (Keys)settings.HotkeyKey;
            _hotkeyModifiers = (uint)(settings.HotkeyModifiers & 0xF);

            _dark = settings.Dark;
            Theme.Dark = _dark;
            _themeCheck.Checked = _dark;

            _limitCount.Enabled = _limitCheck.Checked;
            _loading = false;

            RefreshPoints();
            UpdateHotkeyUi();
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
                Button = _buttonButton.SelectedIndex,
                Type = _typeButton.SelectedIndex,
                Limit = _limitCheck.Checked,
                LimitCount = (int)_limitCount.Value,
                Points = _points.Select(p => new PointSetting { X = p.X, Y = p.Y }).ToList(),
                HotkeyKey = (int)_hotkeyKey,
                HotkeyModifiers = (int)_hotkeyModifiers,
                Dark = _themeCheck.Checked,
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
        public List<PointSetting> Points { get; set; } = new();
        public int HotkeyKey { get; set; } = (int)Keys.F6;
        public int HotkeyModifiers { get; set; }
        public bool Dark { get; set; }
        public string Language { get; set; } = "en";

        // compatibilidad con versiones anteriores
        public bool Fixed { get; set; }
        public int X { get; set; }
        public int Y { get; set; }
    }

    private sealed class PointSetting
    {
        public int X { get; set; }
        public int Y { get; set; }
    }
}
