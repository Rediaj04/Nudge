using System.Drawing;
using System.Windows.Forms;

namespace Nudge;

internal sealed partial class MainForm
{
    private Panel _colorPage = null!;
    private NumericUpDown _colorX = null!;
    private NumericUpDown _colorY = null!;
    private NumericUpDown _colorW = null!;
    private NumericUpDown _colorH = null!;
    private NumericUpDown _colorTolerance = null!;
    private NumericUpDown _colorInterval = null!;
    private Button _colorSelectBtn = null!;
    private Button _colorFullBtn = null!;
    private Button _colorPickBtn = null!;
    private Button _colorPick3sBtn = null!;
    private Button _colorStartBtn = null!;
    private Panel _colorSwatch = null!;
    private Label _colorHex = null!;
    private Label _colorStatus = null!;
    private SelectorButton _colorButton = null!;
    private CheckBox _colorStopCheck = null!;
    private Label _colorTargetLabel = null!;
    private Label _colorXLabel = null!;
    private Label _colorYLabel = null!;
    private Label _colorWidthLabel = null!;
    private Label _colorHeightLabel = null!;
    private Label _colorScanLabel = null!;

    private Color _targetColor = Color.Red;
    private readonly System.Windows.Forms.Timer _colorPickTimer = new();
    private int _colorPickSeconds;

    private void BuildColorPage()
    {
        _colorPage = NewPage();

        var zone = NewCard(_colorPage, "color.zone", 0, 0, 672, 136);
        zone.Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right;
        _colorXLabel = FieldLabel(string.Empty, 16, 32);
        _colorYLabel = FieldLabel(string.Empty, 120, 32);
        _colorWidthLabel = FieldLabel(string.Empty, 224, 32);
        _colorHeightLabel = FieldLabel(string.Empty, 328, 32);
        zone.Controls.AddRange(new Control[] { _colorXLabel, _colorYLabel, _colorWidthLabel, _colorHeightLabel });

        _colorX = NewNumber(16, 50, 90, -100_000, 100_000, 0);
        _colorY = NewNumber(120, 50, 90, -100_000, 100_000, 0);
        _colorW = NewNumber(224, 50, 90, 1, 100_000, 400);
        _colorH = NewNumber(328, 50, 90, 1, 100_000, 300);
        _colorSelectBtn = NewButton(string.Empty, 16, 90, 180, 30);
        _colorFullBtn = NewButton(string.Empty, 204, 90, 180, 30);
        zone.Controls.AddRange(new Control[] { _colorX, _colorY, _colorW, _colorH, _colorSelectBtn, _colorFullBtn });

        var color = NewCard(_colorPage, "color.target", 0, 146, 672, 120);
        color.Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right;
        _colorSwatch = new Panel
        {
            Location = new Point(16, 40),
            Size = new Size(64, 40),
            BorderStyle = BorderStyle.FixedSingle,
            Tag = "swatch",
            BackColor = _targetColor,
        };
        _colorPickBtn = NewButton(string.Empty, 96, 40, 180, 30);
        _colorPick3sBtn = NewButton(string.Empty, 96, 76, 180, 28);
        _colorTargetLabel = FieldLabel(string.Empty, 300, 46);
        _colorTolerance = NewNumber(396, 42, 80, 0, 255, 24);
        _colorHex = new Label
        {
            Text = "#FF0000",
            Tag = "muted",
            Location = new Point(500, 46),
            AutoSize = true,
            ForeColor = Theme.Muted,
            Font = new Font("Consolas", 9.5f),
        };
        color.Controls.AddRange(new Control[]
        {
            _colorSwatch, _colorPickBtn, _colorPick3sBtn, _colorTargetLabel, _colorTolerance, _colorHex,
        });

        var action = NewCard(_colorPage, "color.action", 0, 276, 672, 120);
        action.Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right;
        _colorScanLabel = FieldLabel(string.Empty, 16, 44);
        action.Controls.Add(_colorScanLabel);
        _colorInterval = NewNumber(140, 40, 110, 20, 60_000, 250);
        _colorButton = new SelectorButton { Location = new Point(330, 40), Size = new Size(150, 28) };
        _colorStopCheck = new CheckBox { Text = string.Empty, Location = new Point(500, 44), AutoSize = true };
        action.Controls.AddRange(new Control[] { _colorInterval, _colorButton, _colorStopCheck });

        _colorStatus = new Label
        {
            Text = string.Empty,
            Tag = "muted",
            Location = new Point(0, 410),
            Size = new Size(672, 20),
            ForeColor = Theme.Muted,
            Font = new Font("Segoe UI", 8.75f),
            Anchor = AnchorStyles.Bottom | AnchorStyles.Left | AnchorStyles.Right,
        };
        _colorPage.Controls.Add(_colorStatus);

        _colorStartBtn = new Button
        {
            Text = string.Empty,
            Location = new Point(0, 440),
            Size = new Size(672, 72),
            FlatStyle = FlatStyle.Flat,
            BackColor = Theme.Accent,
            ForeColor = Color.White,
            Font = new Font("Segoe UI", 12f, FontStyle.Bold),
            Cursor = Cursors.Hand,
            Tag = "accent",
        };
        _colorStartBtn.FlatAppearance.BorderSize = 0;
        _colorStartBtn.FlatAppearance.MouseOverBackColor = Theme.AccentHover;
        _colorStartBtn.Anchor = AnchorStyles.Bottom | AnchorStyles.Left | AnchorStyles.Right;
        _colorPage.Controls.Add(_colorStartBtn);
    }

    private static Label FieldLabel(string text, int x, int y) => new()
    {
        Text = text,
        Tag = "muted",
        Location = new Point(x, y),
        AutoSize = true,
        ForeColor = Theme.Muted,
        Font = new Font("Segoe UI", 8.25f),
    };

    private void WireColorEvents()
    {
        _colorPickTimer.Interval = 1000;
        _colorPickTimer.Tick += ColorPickTick;

        _colorSelectBtn.Click += (_, _) => SelectColorRegion();
        _colorFullBtn.Click += (_, _) => UseFullScreen();
        _colorPickBtn.Click += (_, _) => BeginColorPick();
        _colorPick3sBtn.Click += (_, _) => BeginColorPick3s();
        _colorStartBtn.Click += (_, _) => ToggleColor();

        _color.Found += point => Post(() =>
            _colorStatus.Text = L.T("color.found", point.X, point.Y));

        _color.Status += text => Post(() => _colorStatus.Text = text);

        _color.Stopped += () => Post(() =>
        {
            SetColorRunningUi(false);
            SetStatus(L.T("status.ready"));
            UpdateRunningIndicator();
        });

        FormClosing += (_, _) => _colorPickTimer.Stop();
    }

    private void ApplyColorLanguage()
    {
        _colorXLabel.Text = L.T("color.x");
        _colorYLabel.Text = L.T("color.y");
        _colorWidthLabel.Text = L.T("color.width");
        _colorHeightLabel.Text = L.T("color.height");
        _colorTargetLabel.Text = L.T("color.tolerance");
        _colorScanLabel.Text = L.T("color.scan");

        _colorSelectBtn.Text = L.T("color.select");
        _colorFullBtn.Text = L.T("color.fullscreen");
        _colorPickBtn.Text = L.T("color.pick");
        if (!_colorPickTimer.Enabled)
            _colorPick3sBtn.Text = L.T("color.pick3s");
        _colorStopCheck.Text = L.T("color.stopWhenFound");
        _colorStartBtn.Text = _color.IsRunning ? L.T("stop") : L.T("start");

        int index = _colorButton.SelectedIndex;
        _colorButton.SetItems(L.T("mouse.left"), L.T("mouse.right"), L.T("mouse.middle"));
        _colorButton.Select(Math.Clamp(index, 0, 2), false);

        if (!_color.IsRunning)
            UpdateColorUi();
    }

    private void SelectColorRegion()
    {
        using var selector = new RegionSelectorForm();

        if (selector.ShowDialog(this) == DialogResult.OK && !selector.SelectedRegion.IsEmpty)
        {
            var region = selector.SelectedRegion;
            _colorX.Value = Clamp(region.X, _colorX);
            _colorY.Value = Clamp(region.Y, _colorY);
            _colorW.Value = Clamp(region.Width, _colorW);
            _colorH.Value = Clamp(region.Height, _colorH);
        }
    }

    private void UseFullScreen()
    {
        var screen = SystemInformation.VirtualScreen;
        _colorX.Value = Clamp(screen.X, _colorX);
        _colorY.Value = Clamp(screen.Y, _colorY);
        _colorW.Value = Clamp(screen.Width, _colorW);
        _colorH.Value = Clamp(screen.Height, _colorH);
    }

    private void BeginColorPick()
    {
        if (_color.IsRunning) return;

        using var picker = new ColorPickerForm();

        if (picker.ShowDialog(this) != DialogResult.OK) return;

        _targetColor = picker.SelectedColor;
        UpdateColorUi();
    }

    private void BeginColorPick3s()
    {
        if (_color.IsRunning || _colorPickTimer.Enabled) return;

        _colorPickSeconds = 3;
        _colorPick3sBtn.Enabled = false;
        _colorPick3sBtn.Text = L.T("position.capturing", _colorPickSeconds);
        _colorPickTimer.Start();
    }

    private void ColorPickTick(object? sender, EventArgs e)
    {
        _colorPickSeconds--;

        if (_colorPickSeconds > 0)
        {
            _colorPick3sBtn.Text = L.T("position.capturing", _colorPickSeconds);
            return;
        }

        _colorPickTimer.Stop();
        _colorPick3sBtn.Enabled = !_color.IsRunning;
        _colorPick3sBtn.Text = L.T("color.pick3s");

        if (Native.TryGetCursor(out var cursor) && ColorEngine.PickPixel(cursor.X, cursor.Y) is Color picked)
        {
            _targetColor = picked;
            UpdateColorUi();
        }
    }

    private void ToggleColor()
    {
        if (_color.IsRunning)
        {
            _color.Stop();
            UpdateRunningIndicator();
            return;
        }

        var region = new Rectangle(
            (int)_colorX.Value,
            (int)_colorY.Value,
            (int)_colorW.Value,
            (int)_colorH.Value);

        if (region.Width <= 0 || region.Height <= 0)
        {
            SetStatus(L.T("color.invalidRegion"));
            return;
        }

        _color.Region = region;
        _color.Target = _targetColor;
        _color.Tolerance = (int)_colorTolerance.Value;
        _color.IntervalMs = (int)_colorInterval.Value;
        _color.Button = (MouseButton)_colorButton.SelectedIndex;
        _color.StopWhenFound = _colorStopCheck.Checked;

        SetColorRunningUi(true);
        _colorStatus.Text = L.T("color.searching");
        SetStatus(L.T("color.searching"));
        _color.Start();
        UpdateRunningIndicator();
    }

    private void SetColorRunningUi(bool running)
    {
        _colorStartBtn.Text = running ? L.T("stop") : L.T("start");
        _colorStartBtn.BackColor = running ? Theme.Stop : Theme.Accent;
        _colorStartBtn.FlatAppearance.MouseOverBackColor = running ? Theme.StopHover : Theme.AccentHover;

        _colorX.Enabled = !running;
        _colorY.Enabled = !running;
        _colorW.Enabled = !running;
        _colorH.Enabled = !running;
        _colorTolerance.Enabled = !running;
        _colorInterval.Enabled = !running;
        _colorSelectBtn.Enabled = !running;
        _colorFullBtn.Enabled = !running;
        _colorPickBtn.Enabled = !running;
        _colorPick3sBtn.Enabled = !running;
        _colorButton.Enabled = !running;
        _colorStopCheck.Enabled = !running;
    }

    private void ApplyColorSettings(ColorSettings settings)
    {
        _loading = true;

        _colorX.Value = Clamp(settings.X, _colorX);
        _colorY.Value = Clamp(settings.Y, _colorY);
        _colorW.Value = Clamp(settings.Width, _colorW);
        _colorH.Value = Clamp(settings.Height, _colorH);
        _colorTolerance.Value = Clamp(settings.Tolerance, _colorTolerance);
        _colorInterval.Value = Clamp(settings.IntervalMs, _colorInterval);
        _colorButton.Select(Math.Clamp(settings.ButtonIndex, 0, 2), false);
        _colorStopCheck.Checked = settings.StopWhenFound;
        _targetColor = Color.FromArgb(settings.Argb);

        _loading = false;
        UpdateColorUi();
    }

    private ColorSettings CaptureColorSettings() => new()
    {
        X = (int)_colorX.Value,
        Y = (int)_colorY.Value,
        Width = (int)_colorW.Value,
        Height = (int)_colorH.Value,
        Argb = _targetColor.ToArgb(),
        Tolerance = (int)_colorTolerance.Value,
        IntervalMs = (int)_colorInterval.Value,
        ButtonIndex = _colorButton.SelectedIndex,
        StopWhenFound = _colorStopCheck.Checked,
    };

    private void UpdateColorUi()
    {
        _colorSwatch.BackColor = _targetColor;
        _colorHex.Text = $"#{_targetColor.R:X2}{_targetColor.G:X2}{_targetColor.B:X2}";
        _colorStatus.Text = L.T("color.picked", _colorHex.Text);
    }
}
