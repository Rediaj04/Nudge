using System.Diagnostics;
using System.Drawing;
using System.IO;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Windows.Forms;

namespace Nudge;

internal sealed partial class MainForm : Form
{
    internal static bool RestartRequested { get; private set; }

    private const int HotkeyId = 0xB001;
    private const int EmergencyHotkeyId = 0xB002;
    private const int EmergencyHotkeyId2 = 0xB003;
    private const int VkPause = 0x13;
    private const int VkScrollLock = 0x91;
    private const int WM_NCLBUTTONDOWN = 0xA1;
    private const int HTCAPTION = 0x2;

    [DllImport("dwmapi.dll", PreserveSig = true)]
    private static extern int DwmSetWindowAttribute(IntPtr hwnd, int attribute, ref int value, int size);

    [DllImport("user32.dll")]
    private static extern bool ReleaseCapture();

    [DllImport("user32.dll")]
    private static extern IntPtr SendMessage(IntPtr hWnd, int msg, IntPtr wParam, IntPtr lParam);

    private readonly ClickerEngine _engine = new();
    private readonly MacroEngine _macro = new();
    private readonly ColorEngine _color = new();
    private readonly System.Windows.Forms.Timer _captureTimer = new();
    private readonly List<Point> _points = new();

    private Icon _appIcon = null!;
    private Icon _trayIcon = null!;
    private Image? _brandImage;
    private ToastForm? _toast;

    private AppSettings _settings = new();
    private ProfileStore _profiles = ProfileStore.Load();

    // --- shell -------------------------------------------------------
    private Panel _shell = null!;
    private Panel _sidebar = null!;
    private Panel _content = null!;
    private Panel _titleBar = null!;
    private MacroActivityBadge _macroBadge = null!;
    private Panel _pageHost = null!;
    private Button _minimizeBtn = null!;
    private Button _closeBtn = null!;
    private Panel _resizeGrip = null!;
    private Label _pageTitle = null!;
    private Label _pageSubtitle = null!;
    private Label _statusLabel = null!;
    private Label _activeLabel = null!;
    private SelectorButton _languageButton = null!;
    private SelectorButton _themeButton = null!;
    private Button[] _navButtons = Array.Empty<Button>();
    private Panel[] _pages = Array.Empty<Panel>();
    private string[] _pageTitleKeys = Array.Empty<string>();
    private string[] _pageSubtitleKeys = Array.Empty<string>();
    private int _pageIndex;

    // --- página de clic ----------------------------------------------
    private Panel _clickPage = null!;
    private NumericUpDown _hours = null!;
    private NumericUpDown _minutes = null!;
    private NumericUpDown _seconds = null!;
    private NumericUpDown _millis = null!;
    private SelectorButton _buttonButton = null!;
    private SelectorButton _typeButton = null!;
    private CheckBox _limitCheck = null!;
    private NumericUpDown _limitCount = null!;
    private Label _clicksLabel = null!;
    private ListBox _pointsBox = null!;
    private Label _pointsHint = null!;
    private Button _addPointBtn = null!;
    private Button _addPointClickBtn = null!;
    private Button _removePointBtn = null!;
    private Button _clearPointBtn = null!;
    private Button _hotkeyBtn = null!;
    private Label _hotkeyHint = null!;
    private Button _startBtn = null!;

    // --- estado ------------------------------------------------------
    private int _captureSeconds;
    private long _lastHotkeyTick;
    private bool _hotkeyBusy;
    private bool _capturingHotkey;
    private bool _loading;
    private bool _dark;
    private int _themeMode = 2;
    private bool _reallyExit;
    private bool _resetting;
    private bool _resizing;
    private Point _resizeStartCursor;
    private Size _resizeStartSize;
    private Keys _hotkeyKey = Keys.F6;
    private uint _hotkeyModifiers;
    private string _languageCode = "en";

    public MainForm()
    {
        _settings = AppSettingsStore.Load();

        int savedMode = _settings.ThemeMode;
        _themeMode = ThemeModeResolver.Resolve(savedMode, AppSettingsStore.Exists, _settings.Dark);
        _dark = ThemeModeResolver.IsDark(_themeMode, SystemPrefersDark);
        Theme.Dark = _dark;

        _appIcon = LoadAppIcon();
        _trayIcon = LoadTrayIcon(SystemPrefersDark()) ?? _appIcon;
        _brandImage = LoadBrandImage();

        if (AppSettingsStore.Exists && L.IsSupported(_settings.Language))
            _languageCode = _settings.Language;
        else
            _languageCode = L.DetectFromSystem();

        Text = "Nudge";
        StartPosition = FormStartPosition.CenterScreen;
        FormBorderStyle = FormBorderStyle.None;
        MaximizeBox = false;
        KeyPreview = true;
        AutoScaleMode = AutoScaleMode.Dpi;
        ClientSize = new Size(920, 676);
        MinimumSize = new Size(920, 676);
        Padding = new Padding(1);
        BackColor = Theme.Border;
        DoubleBuffered = true;
        Font = new Font("Segoe UI", 9.75f);
        Icon = _appIcon;

        BuildShell();
        BuildClickPage();
        BuildMacroPage();
        BuildColorPage();
        BuildProfilesPage();
        BuildAboutPage();

        _pages = new[] { _clickPage, _macroPage, _colorPage, _profilesPage, _aboutPage };
        _pageTitleKeys = new[] { "page.click.title", "page.macros.title", "page.color.title", "page.profiles.title", "page.about.title" };
        _pageSubtitleKeys = new[] { "page.click.subtitle", "page.macros.subtitle", "page.color.subtitle", "page.profiles.subtitle", "page.about.subtitle" };

        SetupTray();
        WireEvents();
        Microsoft.Win32.SystemEvents.UserPreferenceChanged += OnUserPreferenceChanged;

        ApplyLanguage(_languageCode);
        ApplySettings(_settings);
        ApplyStartupProfile();
        ApplyTheme();
        ApplyWindowBounds();
        ShowPage(0);
        SetStatus(L.T("status.ready"));
    }

    // ---------------------------------------------------------------- shell

    private void BuildShell()
    {
        _shell = new Panel
        {
            Dock = DockStyle.Fill,
            Size = new Size(918, 638),
            Tag = "shell",
            BackColor = Theme.Back,
        };
        Controls.Add(_shell);

        _content = new Panel
        {
            Dock = DockStyle.Fill,
            Size = new Size(718, 638),
            Tag = "content",
            BackColor = Theme.Back,
        };
        _shell.Controls.Add(_content);

        _sidebar = new Panel
        {
            Dock = DockStyle.Left,
            Width = 200,
            Height = 638,
            Tag = "sidebar",
            BackColor = Theme.Card,
        };
        _shell.Controls.Add(_sidebar);

        _titleBar = new Panel
        {
            Dock = DockStyle.Top,
            Width = 918,
            Height = 36,
            Tag = "titlebar",
            BackColor = Theme.Card,
        };
        Controls.Add(_titleBar);

        if (_brandImage is not null)
        {
            var logo = new PictureBox
            {
                Image = _brandImage,
                Location = new Point(12, 6),
                Size = new Size(24, 24),
                SizeMode = PictureBoxSizeMode.Zoom,
                BackColor = Color.Transparent,
            };
            logo.MouseDown += BeginWindowDrag;
            _titleBar.Controls.Add(logo);
        }

        var brand = new Label
        {
            Text = "Nudge",
            Font = new Font("Segoe UI", 12f, FontStyle.Bold),
            ForeColor = Theme.Text,
            AutoSize = true,
            Location = new Point(44, 7),
        };
        brand.MouseDown += BeginWindowDrag;
        _titleBar.Controls.Add(brand);

        var titleVersion = new Label
        {
            Text = "v" + VersionText,
            Tag = "muted",
            Font = new Font("Segoe UI", 8f),
            ForeColor = Theme.Muted,
            AutoSize = true,
            Location = new Point(112, 14),
        };
        titleVersion.MouseDown += BeginWindowDrag;
        _titleBar.Controls.Add(titleVersion);

        var windowButtons = new FlowLayoutPanel
        {
            Dock = DockStyle.Right,
            Width = 80,
            Height = 36,
            FlowDirection = FlowDirection.RightToLeft,
            WrapContents = false,
            BackColor = Theme.Card,
            Tag = "titlebar",
        };
        _closeBtn = NewTitleButton("×", true);
        _minimizeBtn = NewTitleButton("—", false);
        windowButtons.Controls.Add(_closeBtn);
        windowButtons.Controls.Add(_minimizeBtn);
        _titleBar.Controls.Add(windowButtons);

        _macroBadge = new MacroActivityBadge
        {
            Location = new Point(530, 5),
            Anchor = AnchorStyles.Top | AnchorStyles.Right,
        };
        _macroBadge.MouseDown += BeginWindowDrag;
        _titleBar.Controls.Add(_macroBadge);

        _closeBtn.Click += (_, _) => Close();
        _minimizeBtn.Click += (_, _) => WindowState = FormWindowState.Minimized;

        _titleBar.MouseDown += BeginWindowDrag;
        _titleBar.Paint += (_, e) =>
        {
            using var pen = new Pen(Theme.Border);
            e.Graphics.DrawLine(pen, 0, _titleBar.Height - 1, _titleBar.Width, _titleBar.Height - 1);
        };

        var navKeys = new[] { "nav.click", "nav.macros", "nav.color", "nav.profiles", "nav.about" };
        _navButtons = new Button[navKeys.Length];

        for (int i = 0; i < navKeys.Length; i++)
        {
            int index = i;
            var button = new Button
            {
                Text = string.Empty,
                Location = new Point(14, 16 + i * 44),
                Size = new Size(172, 38),
                FlatStyle = FlatStyle.Flat,
                TextAlign = ContentAlignment.MiddleLeft,
                Padding = new Padding(14, 0, 0, 0),
                Font = new Font("Segoe UI", 10f),
                Cursor = Cursors.Hand,
                Tag = "nav",
            };
            button.FlatAppearance.BorderSize = 0;
            button.Click += (_, _) => ShowPage(index);

            _navButtons[i] = button;
            _sidebar.Controls.Add(button);
        }

        _statusLabel = new Label
        {
            Text = string.Empty,
            Tag = "muted",
            Location = new Point(18, 500),
            Size = new Size(164, 40),
            ForeColor = Theme.Muted,
            Font = new Font("Segoe UI", 8.75f),
        };
        _sidebar.Controls.Add(_statusLabel);
        _statusLabel.Anchor = AnchorStyles.Bottom | AnchorStyles.Left;

        _activeLabel = new Label
        {
            Text = string.Empty,
            Tag = "muted",
            Location = new Point(18, 466),
            Size = new Size(164, 30),
            ForeColor = Theme.Muted,
            Font = new Font("Segoe UI", 8.25f),
        };
        _sidebar.Controls.Add(_activeLabel);
        _activeLabel.Anchor = AnchorStyles.Bottom | AnchorStyles.Left;

        _languageButton = new SelectorButton
        {
            Location = new Point(14, 556),
            Size = new Size(172, 28),
            Font = new Font("Segoe UI", 9f),
            TabStop = false,
        };
        _languageButton.SetItems(L.Languages.Select(l => l.NativeName).ToArray());
        _languageButton.Select(0, false);
        _sidebar.Controls.Add(_languageButton);
        _languageButton.Anchor = AnchorStyles.Bottom | AnchorStyles.Left;

        _themeButton = new SelectorButton
        {
            Location = new Point(14, 590),
            Size = new Size(172, 28),
            Font = new Font("Segoe UI", 9f),
            TabStop = false,
        };
        _themeButton.SetItems(L.T("theme.light"), L.T("theme.dark"), L.T("theme.auto"));
        _themeButton.Select(_themeMode, false);
        _sidebar.Controls.Add(_themeButton);
        _themeButton.Anchor = AnchorStyles.Bottom | AnchorStyles.Left;

        _pageTitle = new Label
        {
            Text = string.Empty,
            Font = new Font("Segoe UI", 16f, FontStyle.Bold),
            ForeColor = Theme.Text,
            AutoSize = true,
            Location = new Point(24, 16),
        };
        _content.Controls.Add(_pageTitle);

        _pageSubtitle = new Label
        {
            Text = string.Empty,
            Tag = "muted",
            Font = new Font("Segoe UI", 9f),
            ForeColor = Theme.Muted,
            AutoSize = true,
            Location = new Point(26, 48),
        };
        _content.Controls.Add(_pageSubtitle);

        var divider = new Panel
        {
            Location = new Point(24, 76),
            Size = new Size(672, 1),
            Tag = "divider",
        };
        _content.Controls.Add(divider);

        _pageHost = new Panel
        {
            Location = new Point(16, 84),
            Size = new Size(688, 540),
            Tag = "page",
            BackColor = Theme.Back,
            Anchor = AnchorStyles.Top | AnchorStyles.Bottom | AnchorStyles.Left | AnchorStyles.Right,
        };
        _content.Controls.Add(_pageHost);

        _resizeGrip = new Panel
        {
            Size = new Size(16, 16),
            Location = new Point(ClientSize.Width - 17, ClientSize.Height - 17),
            Anchor = AnchorStyles.Bottom | AnchorStyles.Right,
            Tag = "grip",
            BackColor = Theme.Back,
            Cursor = Cursors.SizeNWSE,
        };
        _resizeGrip.Paint += (_, e) =>
        {
            using var pen = new Pen(Theme.Muted);
            e.Graphics.DrawLine(pen, 5, 13, 13, 5);
            e.Graphics.DrawLine(pen, 9, 13, 13, 9);
        };
        _resizeGrip.MouseDown += ResizeGripMouseDown;
        _resizeGrip.MouseMove += ResizeGripMouseMove;
        _resizeGrip.MouseUp += ResizeGripMouseUp;
        Controls.Add(_resizeGrip);
        _resizeGrip.BringToFront();
    }


    // ------------------------------------------------------------ click page

    private void BuildClickPage()
    {
        _clickPage = NewPage();

        var interval = NewCard(_clickPage, "interval.group", 0, 0, 672, 78);
        interval.Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right;
        _hours = NewNumber(16, 34, 130, 0, 99, 0);
        _minutes = NewNumber(164, 34, 130, 0, 59, 0);
        _seconds = NewNumber(312, 34, 130, 0, 59, 0);
        _millis = NewNumber(460, 34, 130, 0, 999, 100);
        interval.Controls.AddRange(new Control[]
        {
            _hours, Separator(148, 35), _minutes, Separator(296, 35),
            _seconds, Separator(444, 35), _millis,
        });

        var click = NewCard(_clickPage, "mouse.group", 0, 90, 672, 78);
        click.Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right;
        _buttonButton = new SelectorButton
        {
            Location = new Point(16, 34),
            Size = new Size(300, 28),
        };
        _typeButton = new SelectorButton
        {
            Location = new Point(332, 34),
            Size = new Size(300, 28),
        };
        click.Controls.AddRange(new Control[] { _buttonButton, _typeButton });

        var repeat = NewCard(_clickPage, "repeat.group", 0, 180, 672, 78);
        repeat.Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right;
        _limitCheck = new CheckBox
        {
            Text = string.Empty,
            Location = new Point(16, 40),
            AutoSize = true,
        };
        _limitCount = NewNumber(150, 36, 120, 1, 1_000_000, 100);
        _limitCount.Enabled = false;
        _clicksLabel = new Label
        {
            Text = string.Empty,
            Tag = "muted",
            Location = new Point(284, 42),
            AutoSize = true,
            ForeColor = Theme.Muted,
        };
        repeat.Controls.AddRange(new Control[] { _limitCheck, _limitCount, _clicksLabel });

        var points = NewCard(_clickPage, "points.group", 0, 270, 672, 160);
        points.Anchor = AnchorStyles.Top | AnchorStyles.Bottom | AnchorStyles.Left | AnchorStyles.Right;
        _pointsBox = new ListBox
        {
            Location = new Point(16, 32),
            Size = new Size(420, 112),
            BorderStyle = BorderStyle.FixedSingle,
            IntegralHeight = false,
            Font = new Font("Segoe UI", 9.5f),
        };
        _pointsBox.Anchor = AnchorStyles.Top | AnchorStyles.Bottom | AnchorStyles.Left | AnchorStyles.Right;
        _pointsHint = new Label
        {
            Location = new Point(16, 32),
            Size = new Size(420, 112),
            TextAlign = ContentAlignment.MiddleCenter,
            BorderStyle = BorderStyle.FixedSingle,
            Font = new Font("Segoe UI", 8.25f),
            Tag = "inputbox",
            ForeColor = Theme.Muted,
        };
        _pointsHint.Anchor = AnchorStyles.Top | AnchorStyles.Bottom | AnchorStyles.Left | AnchorStyles.Right;
        _addPointClickBtn = NewButton(string.Empty, 456, 28, 200, 28);
        _addPointClickBtn.Anchor = AnchorStyles.Top | AnchorStyles.Right;
        _addPointBtn = NewButton(string.Empty, 456, 60, 200, 28);
        _addPointBtn.Anchor = AnchorStyles.Top | AnchorStyles.Right;
        _removePointBtn = NewButton(string.Empty, 456, 92, 200, 28);
        _removePointBtn.Anchor = AnchorStyles.Top | AnchorStyles.Right;
        _clearPointBtn = NewButton(string.Empty, 456, 124, 200, 28);
        _clearPointBtn.Anchor = AnchorStyles.Top | AnchorStyles.Right;
        points.Controls.AddRange(new Control[]
        {
            _pointsHint, _pointsBox, _addPointClickBtn, _addPointBtn, _removePointBtn, _clearPointBtn,
        });

        var hotkey = NewCard(_clickPage, "hotkey.group", 0, 452, 360, 72);
        hotkey.Anchor = AnchorStyles.Bottom | AnchorStyles.Left;
        _hotkeyBtn = NewButton(string.Empty, 16, 32, 150, 30);
        _hotkeyHint = new Label
        {
            Text = string.Empty,
            Tag = "muted",
            Location = new Point(180, 34),
            Size = new Size(164, 36),
            Font = new Font("Segoe UI", 8.25f),
            ForeColor = Theme.Muted,
        };
        hotkey.Controls.AddRange(new Control[] { _hotkeyBtn, _hotkeyHint });

        _startBtn = new Button
        {
            Text = string.Empty,
            Location = new Point(372, 452),
            Size = new Size(300, 72),
            FlatStyle = FlatStyle.Flat,
            BackColor = Theme.Accent,
            ForeColor = Color.White,
            Font = new Font("Segoe UI", 12f, FontStyle.Bold),
            Cursor = Cursors.Hand,
            Tag = "accent",
        };
        _startBtn.FlatAppearance.BorderSize = 0;
        _startBtn.FlatAppearance.MouseOverBackColor = Theme.AccentHover;
        _startBtn.Anchor = AnchorStyles.Bottom | AnchorStyles.Left | AnchorStyles.Right;
        _clickPage.Controls.Add(_startBtn);
    }

    // ------------------------------------------------------------- helpers

    private Panel NewPage()
    {
        var page = new Panel
        {
            Location = new Point(0, 0),
            Size = new Size(688, 540),
            Dock = DockStyle.Fill,
            Tag = "page",
            BackColor = Theme.Back,
            Visible = false,
        };
        _pageHost.Controls.Add(page);
        return page;
    }

    private Panel NewCard(Control parent, string titleKey, int x, int y, int width, int height)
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
        parent.Controls.Add(card);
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

    private void ShowPage(int index)
    {
        _pageIndex = index;

        for (int i = 0; i < _pages.Length; i++)
            _pages[i].Visible = i == index;

        for (int i = 0; i < _navButtons.Length; i++)
            _navButtons[i].Tag = i == index ? "navactive" : "nav";

        _pageTitle.Text = L.T(_pageTitleKeys[index]);
        _pageSubtitle.Text = L.T(_pageSubtitleKeys[index]);


        ApplyTheme();
    }

    private void ToggleActivePage()
    {
        switch (_pageIndex)
        {
            case 0:
                ToggleClicker();
                break;
            case 1:
                ToggleMacro();
                break;
            case 2:
                ToggleColor();
                break;
        }
    }

    private void SetStatus(string text) => _statusLabel.Text = text;

    private void UpdateRunningIndicator()
    {
        var parts = new List<string>();

        if (_engine.IsRunning) parts.Add(L.T("nav.click"));
        if (_macro.IsRecording || _macro.IsPlaying) parts.Add(L.T("nav.macros"));
        if (_color.IsRunning) parts.Add(L.T("nav.color"));

        _activeLabel.Text = parts.Count == 0
            ? string.Empty
            : L.T("status.active", string.Join(", ", parts));

        string trayText = parts.Count == 0
            ? "Nudge"
            : "Nudge · " + string.Join(", ", parts);

        _tray.Text = trayText.Length > 63 ? trayText[..63] : trayText;
    }

    // ------------------------------------------------------------ idiomas

    private void ApplyLanguage(string code)
    {
        L.SetLanguage(code);
        _languageCode = L.Current;


        int themeIndex = _themeButton.SelectedIndex;
        _themeButton.SetItems(L.T("theme.light"), L.T("theme.dark"), L.T("theme.auto"));
        _themeButton.Select(themeIndex, false);
        _limitCheck.Text = L.T("repeat.limit");
        _clicksLabel.Text = L.T("repeat.clicks");
        _hotkeyHint.Text = L.T("hotkey.hint");

        var navKeys = new[] { "nav.click", "nav.macros", "nav.color", "nav.profiles", "nav.about" };
        for (int i = 0; i < _navButtons.Length; i++)
            _navButtons[i].Text = L.T(navKeys[i]);

        UpdateCardTitles(this);

        int buttonIndex = _buttonButton.SelectedIndex;
        int typeIndex = _typeButton.SelectedIndex;

        _buttonButton.SetItems(L.T("mouse.left"), L.T("mouse.right"), L.T("mouse.middle"));
        _buttonButton.Select(buttonIndex, false);

        _typeButton.SetItems(L.T("type.single"), L.T("type.double"), L.T("mouse.triple"), L.T("mouse.hold"));
        _typeButton.Select(typeIndex, false);

        _addPointClickBtn.Text = L.T("points.addClick");
        _addPointBtn.Text = L.T("points.add");
        _removePointBtn.Text = L.T("points.remove");
        _clearPointBtn.Text = L.T("points.clear");
        _startBtn.Text = _engine.IsRunning ? L.T("stop") : L.T("start");

        ApplyMacroLanguage();
        ApplyColorLanguage();
        ApplyProfilesLanguage();
        ApplyAboutLanguage();

        if (_tray is not null)
        {
            _trayOpen.Text = L.T("tray.open");
            _trayDataFolder.Text = L.T("tray.dataFolder");
            _trayReset.Text = L.T("tray.reset");
            _trayExit.Text = L.T("tray.exit");
        }

        UpdateHotkeyUi();
        RefreshPoints();
        UpdateRunningIndicator();

        _pageTitle.Text = L.T(_pageTitleKeys[_pageIndex]);
        _pageSubtitle.Text = L.T(_pageSubtitleKeys[_pageIndex]);

        int index = Array.FindIndex(L.Languages, l => l.Code == _languageCode);
        _loading = true;
        _languageButton.Select(index < 0 ? 0 : index, false);
        _loading = false;
    }

    private void UpdateCardTitles(Control parent)
    {
        foreach (Control control in parent.Controls)
        {
            if (control is Panel panel && panel.Tag is string key && IsCardTag(key))
            {
                var found = panel.Controls.Find("title", false);
                if (found.Length > 0 && found[0] is Label title)
                    title.Text = L.T(key);
            }

            UpdateCardTitles(control);
        }
    }

    private static bool IsCardTag(string tag)
        => tag is not ("page" or "sidebar" or "content" or "divider" or "swatch" or "inputbox" or "accent" or "nav" or "navactive");

    // -------------------------------------------------------------- tema

    private void OnUserPreferenceChanged(object sender, Microsoft.Win32.UserPreferenceChangedEventArgs e)
    {
        if (_themeMode != ThemeModeResolver.Auto || IsDisposed) return;

        try
        {
            BeginInvoke(new Action(SyncSystemTheme));
        }
        catch (InvalidOperationException)
        {
            // la ventana aún no tiene handle o ya se cerró
        }
    }

    private void SyncSystemTheme()
    {
        if (_themeMode != ThemeModeResolver.Auto || IsDisposed) return;

        bool dark = SystemPrefersDark();
        if (dark == _dark) return;

        _dark = dark;
        Theme.Dark = dark;
        ApplyTheme();
    }

    private void ApplyTheme()
    {        BackColor = Theme.Border;
        StyleControl(this);

        _startBtn.BackColor = _engine.IsRunning ? Theme.Stop : Theme.Accent;
        _startBtn.FlatAppearance.MouseOverBackColor = _engine.IsRunning ? Theme.StopHover : Theme.AccentHover;

        foreach (var selector in AllSelectors(this))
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
        ApplyWindowChrome();
    }

    private static IEnumerable<SelectorButton> AllSelectors(Control parent)
    {
        foreach (Control control in parent.Controls)
        {
            if (control is SelectorButton selector)
                yield return selector;

            foreach (var child in AllSelectors(control))
                yield return child;
        }
    }

    private static void StyleControl(Control parent)
    {
        foreach (Control control in parent.Controls)
        {
            switch (control)
            {
                case Panel panel:
                    panel.BackColor = (panel.Tag as string) switch
                    {
                        "page" or "content" or "shell" => Theme.Back,
                        "grip" => Theme.Back,
                        "divider" => Theme.Border,
                        "swatch" => panel.BackColor,
                        _ => Theme.Card,
                    };
                    break;

                case LinkLabel link:
                    link.BackColor = Color.Transparent;
                    link.ForeColor = Theme.Text;
                    link.LinkColor = Theme.Accent;
                    link.ActiveLinkColor = Theme.AccentHover;
                    link.VisitedLinkColor = Theme.Accent;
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

                case ListBox:
                    control.BackColor = Theme.Input;
                    control.ForeColor = Theme.Text;
                    break;

                case TextBox:
                    control.BackColor = Theme.Input;
                    control.ForeColor = Theme.Text;
                    break;

                case Button button:
                    if (TagIs(button, "nav") || TagIs(button, "navactive"))
                    {
                        bool active = TagIs(button, "navactive");
                        button.BackColor = active ? Theme.Hover : Theme.Card;
                        button.ForeColor = active ? Theme.Accent : Theme.Text;
                        button.FlatAppearance.BorderSize = 0;
                    }
                    else if (TagIs(button, "accent"))
                    {
                        button.BackColor = Theme.Accent;
                        button.ForeColor = Color.White;
                    }
                    else if (TagIs(button, "titlebutton") || TagIs(button, "closebutton"))
                    {
                        bool close = TagIs(button, "closebutton");
                        button.BackColor = Theme.Card;
                        button.ForeColor = Theme.Text;
                        button.FlatAppearance.BorderSize = 0;
                        button.FlatAppearance.MouseOverBackColor = close ? Theme.Stop : Theme.Hover;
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

    // -------------------------------------------------------------- atajo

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
            SetStatus(L.T("status.ready"));
        }
        else
        {
            _hotkeyKey = oldKey;
            _hotkeyModifiers = oldModifiers;
            _hotkeyBusy = !RegisterCurrentHotkey();
            UpdateHotkeyUi();
            SetStatus(L.T("hotkey.unavailable"));
        }
    }

    // -------------------------------------------------- puntos de clic

    private void AddPointByClick()
    {
        if (_engine.IsRunning || _captureTimer.Enabled) return;

        using var picker = new PointPickerForm();
        if (picker.ShowDialog(this) != DialogResult.OK) return;

        _points.Add(picker.SelectedPoint);
        RefreshPoints();
    }

    private void BeginAddPoint()
    {
        if (_engine.IsRunning || _captureTimer.Enabled) return;

        _captureSeconds = 3;
        _addPointBtn.Enabled = false;
        _addPointClickBtn.Enabled = false;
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
        _addPointClickBtn.Enabled = !_engine.IsRunning;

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

    // -------------------------------------------------------- clic engine

    private void ToggleClicker()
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
        _engine.Hold = _typeButton.SelectedIndex == 3;
        _engine.RepeatCount = _limitCheck.Checked ? (int)_limitCount.Value : 0;
        _engine.Points = _points.ToArray();

        SetClickRunningUi(true);
        SetStatus(L.T("status.running"));
        _engine.Start();
        UpdateRunningIndicator();
    }

    private void SetClickRunningUi(bool running)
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
        _limitCheck.Enabled = !running;
        _hotkeyBtn.Enabled = !running;
        _addPointBtn.Enabled = !running;
        _addPointClickBtn.Enabled = !running;
        _limitCount.Enabled = !running && _limitCheck.Checked;
        _removePointBtn.Enabled = !running && _points.Count > 0;
        _clearPointBtn.Enabled = !running && _points.Count > 0;
    }

    private void OnEngineProgress(int total)
    {
        Post(() =>
        {
            SetStatus(L.T("status.runningCount", total));
        });
    }

    private void OnEngineCompleted(int total)
    {
        Post(() =>
        {
            SetClickRunningUi(false);
            SetStatus(L.T("status.stopped", total));
            UpdateRunningIndicator();
        });
    }

    // ---------------------------------------------------------- eventos

    private void WireEvents()
    {
        _captureTimer.Interval = 1000;
        _captureTimer.Tick += CaptureTick;

        _addPointClickBtn.Click += (_, _) => AddPointByClick();
        _addPointBtn.Click += (_, _) => BeginAddPoint();
        _removePointBtn.Click += (_, _) => RemovePoint();
        _clearPointBtn.Click += (_, _) => ClearPoints();
        _hotkeyBtn.Click += (_, _) => BeginHotkeyCapture();
        _startBtn.Click += (_, _) => ToggleClicker();

        _languageButton.SelectionChanged += (_, _) =>
        {
            if (_loading) return;

            int index = _languageButton.SelectedIndex;
            if (index >= 0 && index < L.Languages.Length)
                ApplyLanguage(L.Languages[index].Code);
        };

        _themeButton.SelectionChanged += (_, _) =>
        {
            if (_loading) return;

            _themeMode = _themeButton.SelectedIndex;
            _dark = ThemeModeResolver.IsDark(_themeMode, SystemPrefersDark);
            Theme.Dark = _dark;
            ApplyTheme();
        };

        _limitCheck.CheckedChanged += (_, _) =>
        {
            if (_loading) return;
            _limitCount.Enabled = _limitCheck.Checked && !_engine.IsRunning;
        };

        _engine.Progress += OnEngineProgress;
        _engine.Completed += OnEngineCompleted;

        WireMacroEvents();
        WireColorEvents();
        WireProfileEvents();
    }

    private void SetupTray()
    {
        var menu = new ContextMenuStrip();
        var open = new ToolStripMenuItem();
        open.Click += (_, _) => RestoreFromTray();
        var dataFolder = new ToolStripMenuItem();
        dataFolder.Click += (_, _) => OpenDataFolder();
        var reset = new ToolStripMenuItem();
        reset.Click += (_, _) => ResetSettings();
        var exit = new ToolStripMenuItem();
        exit.Click += (_, _) =>
        {
            _reallyExit = true;
            Close();
        };

        menu.Items.Add(open);
        menu.Items.Add(new ToolStripSeparator());
        menu.Items.Add(dataFolder);
        menu.Items.Add(reset);
        menu.Items.Add(new ToolStripSeparator());
        menu.Items.Add(exit);

        _tray = new NotifyIcon
        {
            Icon = _trayIcon,
            Text = "Nudge",
            Visible = true,
            ContextMenuStrip = menu,
        };
        _tray.DoubleClick += (_, _) => RestoreFromTray();
        _tray.MouseClick += (_, e) =>
        {
            if (e.Button == MouseButtons.Left)
                RestoreFromTray();
        };

        _trayOpen = open;
        _trayDataFolder = dataFolder;
        _trayReset = reset;
        _trayExit = exit;
    }

    private NotifyIcon _tray = null!;
    private ToolStripMenuItem _trayOpen = null!;
    private ToolStripMenuItem _trayDataFolder = null!;
    private ToolStripMenuItem _trayReset = null!;
    private ToolStripMenuItem _trayExit = null!;

    private void RestoreFromTray()
    {
        WindowState = FormWindowState.Normal;
        Show();
        Activate();
    }

    private static void OpenDataFolder()
    {
        try
        {
            string folder = Path.Combine(
                Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),
                "Nudge");

            Directory.CreateDirectory(folder);
            Process.Start(new ProcessStartInfo("explorer.exe", $"\"{folder}\"") { UseShellExecute = true });
        }
        catch (Exception exception)
        {
            Log.Write("OpenDataFolder", exception);
        }
    }

    private void ResetSettings()
    {
        var result = MessageBox.Show(
            L.T("reset.confirm"),
            L.T("reset.title"),
            MessageBoxButtons.YesNo,
            MessageBoxIcon.Warning);

        if (result != DialogResult.Yes) return;

        try
        {
            if (File.Exists(AppSettingsStore.FilePath))
                File.Delete(AppSettingsStore.FilePath);
        }
        catch (Exception exception)
        {
            Log.Write("ResetSettings", exception);
            MessageBox.Show(
                L.T("reset.failed"),
                L.T("reset.title"),
                MessageBoxButtons.OK,
                MessageBoxIcon.Error);
            return;
        }

        _resetting = true;
        RestartRequested = true;
        _reallyExit = true;
        Close();
    }

    private void ShowBackgroundNotification()
    {
        try
        {
            _toast?.Close();

            var toast = new ToastForm("Nudge", L.T("tray.background"), _brandImage, RestoreFromTray);
            toast.FormClosed += (_, _) =>
            {
                if (ReferenceEquals(_toast, toast))
                    _toast = null;
            };

            _toast = toast;
            toast.Show();
            toast.BringToFront();
        }
        catch
        {
            _tray.ShowBalloonTip(3000, "Nudge", L.T("tray.background"), ToolTipIcon.None);
        }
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

    // ------------------------------------------------------------ ventana

    protected override void OnHandleCreated(EventArgs e)
    {
        base.OnHandleCreated(e);

        _hotkeyBusy = !RegisterCurrentHotkey();
        Native.RegisterGlobalHotkey(Handle, EmergencyHotkeyId, 0, VkPause);
        Native.RegisterGlobalHotkey(Handle, EmergencyHotkeyId2, 0, VkScrollLock);
        UpdateHotkeyUi();
        ApplyWindowChrome();
    }

    protected override void OnHandleDestroyed(EventArgs e)
    {
        Native.UnregisterGlobalHotkey(Handle, HotkeyId);
        Native.UnregisterGlobalHotkey(Handle, EmergencyHotkeyId);
        Native.UnregisterGlobalHotkey(Handle, EmergencyHotkeyId2);
        base.OnHandleDestroyed(e);
    }

    protected override void WndProc(ref Message m)
    {
        if (m.Msg == Native.WM_HOTKEY)
        {
            int id = m.WParam.ToInt32();

            if (id == EmergencyHotkeyId || id == EmergencyHotkeyId2)
            {
                EmergencyStopAll();
                return;
            }

            if (id == HotkeyId)
            {
                long now = Environment.TickCount64;
                if (now - _lastHotkeyTick > 300)
                {
                    _lastHotkeyTick = now;
                    ToggleActivePage();
                }
            }
        }

        if (m.Msg == Native.ShowExistingMessage)
        {
            RestoreFromTray();
            return;
        }

        base.WndProc(ref m);
    }

    private void EmergencyStopAll()
    {
        bool active = _macroCountdownActive
            || _macro.IsRecording
            || _macro.IsPlaying
            || _engine.IsRunning
            || _color.IsRunning;

        if (!active) return;

        CancelMacroCountdown();
        if (_macro.IsRecording) _macro.StopRecording();
        if (_macro.IsPlaying) _macro.StopPlayback();
        _engine.Stop();
        _color.Stop();

        _macroUiTimer.Stop();
        _macroBadge.HideState();
        _macroStatusLabel.Text = L.T("macro.emergencyStopped");
        SetStatus(L.T("macro.emergencyStopped"));
        UpdateMacroButtons();
    }

    protected override void OnShown(EventArgs e)
    {
        base.OnShown(e);
        ActiveControl = null;
    }

    protected override void OnFormClosing(FormClosingEventArgs e)
    {
        if (!_reallyExit)
        {
            e.Cancel = true;
            SaveSettings();
            Hide();
            ShowBackgroundNotification();
            return;
        }

        _captureTimer.Stop();
        _colorPickTimer.Stop();
        _toast?.Close();
        _engine.Stop();
        _macro.StopPlayback();
        _macro.StopRecording();
        _color.Stop();
        if (!_resetting) SaveSettings();

        Microsoft.Win32.SystemEvents.UserPreferenceChanged -= OnUserPreferenceChanged;

        if (_tray is not null)
        {
            _tray.Visible = false;
            _tray.Dispose();
        }

        base.OnFormClosing(e);
    }

    // ------------------------------------------------------------ ajustes

    private void ApplySettings(AppSettings settings)
    {
        MigrateLegacy(settings);
        _hotkeyKey = Enum.IsDefined(typeof(Keys), settings.HotkeyKey) ? (Keys)settings.HotkeyKey : Keys.F6;
        _hotkeyModifiers = (uint)(settings.HotkeyModifiers & 0xF);

        ApplyClickSettings(settings.Click);
        ApplyColorSettings(settings.Color);

        _macro.Events.Clear();
        _macro.Events.AddRange(settings.Macro);
        RefreshMacroList();

        _loading = true;
        _themeButton.Select(_themeMode, false);
        _loading = false;

        UpdateHotkeyUi();
        RefreshPoints();
        UpdateColorUi();
    }

    private void ApplyClickSettings(ClickSettings settings)
    {        _loading = true;

        _hours.Value = Clamp(settings.Hours, _hours);
        _minutes.Value = Clamp(settings.Minutes, _minutes);
        _seconds.Value = Clamp(settings.Seconds, _seconds);
        _millis.Value = Clamp(settings.Millis, _millis);

        _buttonButton.Select(Math.Clamp(settings.ButtonIndex, 0, 2), false);
        _typeButton.Select(Math.Clamp(settings.TypeIndex, 0, 3), false);

        _limitCheck.Checked = settings.Limit;
        _limitCount.Value = Clamp(settings.LimitCount, _limitCount);

        _points.Clear();
        foreach (var point in settings.Points)
            _points.Add(new Point(point.X, point.Y));

        _limitCount.Enabled = _limitCheck.Checked;
        _loading = false;
    }

    private void SaveSettings()
    {
        _settings.Language = _languageCode;
        _settings.ThemeMode = _themeMode;
        _settings.Dark = Theme.Dark;
        _settings.HotkeyKey = (int)_hotkeyKey;
        _settings.HotkeyModifiers = (int)_hotkeyModifiers;
        _settings.Click = CaptureClickSettings();
        _settings.Macro = _macro.Events.ToList();
        _settings.Color = CaptureColorSettings();
        _settings.LastProfile = _activeProfile;

        var bounds = WindowState == FormWindowState.Normal ? Bounds : RestoreBounds;
        _settings.WindowWidth = bounds.Width;
        _settings.WindowHeight = bounds.Height;
        _settings.WindowX = bounds.X;
        _settings.WindowY = bounds.Y;

        if (_activeProfile is not null)
        {
            var active = _profiles.Profiles.Find(p => p.Name == _activeProfile);
            if (active is not null)
            {
                active.Click = CaptureClickSettings();
                active.Macro = _macro.Events.ToList();
                active.Color = CaptureColorSettings();
                _profiles.Save();
            }
        }

        AppSettingsStore.Save(_settings);
    }

    private void ApplyWindowBounds()
    {
        if (_settings.WindowWidth <= 0 || _settings.WindowHeight <= 0) return;

        var size = new Size(
            Math.Max(MinimumSize.Width, _settings.WindowWidth),
            Math.Max(MinimumSize.Height, _settings.WindowHeight));

        var wanted = new Rectangle(new Point(_settings.WindowX, _settings.WindowY), size);
        var screen = Screen.AllScreens.FirstOrDefault(s => s.WorkingArea.IntersectsWith(wanted));

        if (screen is null)
        {
            Size = size;
            StartPosition = FormStartPosition.CenterScreen;
            return;
        }

        var area = screen.WorkingArea;
        var location = WindowPlacement.ClampToArea(wanted.Location, size, area);

        StartPosition = FormStartPosition.Manual;
        Size = size;
        Location = location;
    }

    private ClickSettings CaptureClickSettings() => new()
    {
        Hours = (int)_hours.Value,
        Minutes = (int)_minutes.Value,
        Seconds = (int)_seconds.Value,
        Millis = (int)_millis.Value,
        ButtonIndex = _buttonButton.SelectedIndex,
        TypeIndex = _typeButton.SelectedIndex,
        Limit = _limitCheck.Checked,
        LimitCount = (int)_limitCount.Value,
        Points = _points.Select(p => new PointSetting { X = p.X, Y = p.Y }).ToList(),
    };

    private static decimal Clamp(decimal value, NumericUpDown box)
        => Math.Min(box.Maximum, Math.Max(box.Minimum, value));

    private static string VersionText => Application.ProductVersion.Split('+')[0];

    private void ApplyWindowChrome()
    {
        if (!IsHandleCreated) return;

        int corner = 2;
        DwmSetWindowAttribute(Handle, 33, ref corner, sizeof(int)); // DWMWA_WINDOW_CORNER_PREFERENCE

        int border = ColorRef(Theme.Border);
        DwmSetWindowAttribute(Handle, 34, ref border, sizeof(int)); // DWMWA_BORDER_COLOR
    }

    private static Button NewTitleButton(string glyph, bool close)
    {
        var button = new Button
        {
            Text = glyph,
            Size = new Size(40, 36),
            Margin = Padding.Empty,
            FlatStyle = FlatStyle.Flat,
            Font = new Font("Segoe UI", 12f),
            ForeColor = Theme.Text,
            BackColor = Theme.Card,
            TabStop = false,
            Tag = close ? "closebutton" : "titlebutton",
            Cursor = Cursors.Hand,
        };

        button.FlatAppearance.BorderSize = 0;
        button.FlatAppearance.MouseOverBackColor = close ? Theme.Stop : Theme.Hover;

        if (close)
        {
            button.MouseEnter += (_, _) => button.ForeColor = Color.White;
            button.MouseLeave += (_, _) => button.ForeColor = Theme.Text;
        }

        return button;
    }

    private void BeginWindowDrag(object? sender, MouseEventArgs e)
    {
        if (e.Button != MouseButtons.Left) return;

        ReleaseCapture();
        SendMessage(Handle, WM_NCLBUTTONDOWN, (IntPtr)HTCAPTION, IntPtr.Zero);
    }

    private void ResizeGripMouseDown(object? sender, MouseEventArgs e)
    {
        if (e.Button != MouseButtons.Left) return;

        _resizing = true;
        _resizeStartCursor = Cursor.Position;
        _resizeStartSize = Size;
        _resizeGrip.Capture = true;
    }

    private void ResizeGripMouseMove(object? sender, MouseEventArgs e)
    {
        if (!_resizing) return;

        var delta = new Size(
            Cursor.Position.X - _resizeStartCursor.X,
            Cursor.Position.Y - _resizeStartCursor.Y);

        Size = new Size(
            Math.Max(MinimumSize.Width, _resizeStartSize.Width + delta.Width),
            Math.Max(MinimumSize.Height, _resizeStartSize.Height + delta.Height));
    }

    private void ResizeGripMouseUp(object? sender, MouseEventArgs e)
    {
        _resizing = false;
        _resizeGrip.Capture = false;
    }

    protected override CreateParams CreateParams
    {
        get
        {
            var parameters = base.CreateParams;
            parameters.ClassStyle |= 0x00020000; // CS_DROPSHADOW
            return parameters;
        }
    }

    private static int ColorRef(Color color) => color.R | (color.G << 8) | (color.B << 16);

    private static Icon LoadAppIcon()
    {
        try
        {
            using var stream = Assembly.GetExecutingAssembly()
                .GetManifestResourceStream("Nudge.app.ico");

            if (stream is not null)
                return (Icon)new Icon(stream).Clone();
        }
        catch
        {
            // seguimos con el icono del ejecutable
        }

        try
        {
            var icon = Icon.ExtractAssociatedIcon(Application.ExecutablePath);
            if (icon is not null)
                return icon;
        }
        catch
        {
            // seguimos con el icono del sistema
        }

        return (Icon)SystemIcons.Application.Clone();
    }

    private static Icon? LoadTrayIcon(bool dark)
    {
        string resource = dark ? "Nudge.tray-white.ico" : "Nudge.tray-black.ico";

        try
        {
            using var stream = Assembly.GetExecutingAssembly()
                .GetManifestResourceStream(resource);

            if (stream is not null)
                return (Icon)new Icon(stream, SystemInformation.SmallIconSize).Clone();
        }
        catch
        {
            // fallback al icono de la app
        }

        return null;
    }

    private static Image? LoadBrandImage()
    {
        try
        {
            using var stream = Assembly.GetExecutingAssembly()
                .GetManifestResourceStream("Nudge.docs.logo.png");

            if (stream is null) return null;

            using var image = Image.FromStream(stream);
            return new Bitmap(image);
        }
        catch
        {
            return null;
        }
    }

    private static void MigrateLegacy(AppSettings settings)
    {
        var click = settings.Click;

        bool clickIsDefault = click.Hours == 0 && click.Minutes == 0 && click.Seconds == 0
                              && click.Millis == 100 && click.Points.Count == 0
                              && !click.Limit && click.TypeIndex == 0;

        if (!clickIsDefault) return;
        if (!settings.Fixed && settings.Points.Count == 0
            && settings.Hours == 0 && settings.Minutes == 0 && settings.Seconds == 0
            && settings.Millis == 0 && !settings.Limit)
            return;

        click.Hours = settings.Hours;
        click.Minutes = settings.Minutes;
        click.Seconds = settings.Seconds;
        click.Millis = settings.Millis == 0 ? 100 : settings.Millis;
        click.ButtonIndex = Math.Clamp(settings.Button, 0, 2);
        click.TypeIndex = Math.Clamp(settings.Type, 0, 3);
        click.Limit = settings.Limit;
        click.LimitCount = settings.LimitCount <= 0 ? 100 : settings.LimitCount;

        if (settings.Points.Count > 0)
            click.Points = settings.Points;
        else if (settings.Fixed)
            click.Points.Add(new PointSetting { X = settings.X, Y = settings.Y });
    }
}
