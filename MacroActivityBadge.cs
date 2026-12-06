using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;

namespace Nudge;

/// <summary>Indicador animado de grabación/reproducción en la barra de título.</summary>
internal sealed class MacroActivityBadge : Control
{
    private readonly System.Windows.Forms.Timer _pulseTimer = new() { Interval = 550 };

    private string _caption = string.Empty;
    private Color _accent = Color.FromArgb(239, 68, 68);
    private double _progress = -1;
    private bool _pulse;

    public MacroActivityBadge()
    {
        SetStyle(
            ControlStyles.AllPaintingInWmPaint
            | ControlStyles.OptimizedDoubleBuffer
            | ControlStyles.UserPaint
            | ControlStyles.SupportsTransparentBackColor,
            true);

        BackColor = Color.Transparent;
        Font = new Font("Segoe UI", 8.25f);
        Size = new Size(300, 26);
        Visible = false;

        _pulseTimer.Tick += (_, _) =>
        {
            _pulse = !_pulse;
            Invalidate();
        };
    }

    public void ShowState(string caption, Color accent, double progress = -1, bool pulse = true)
    {
        _caption = caption;
        _accent = accent;
        _progress = progress;
        _pulse = pulse;

        Visible = true;
        if (pulse)
            _pulseTimer.Start();
        else
            _pulseTimer.Stop();

        Invalidate();
    }

    public void HideState()
    {
        _pulseTimer.Stop();
        Visible = false;
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        var graphics = e.Graphics;
        graphics.SmoothingMode = SmoothingMode.AntiAlias;

        var bounds = new Rectangle(0, 0, Width - 1, Height - 1);
        using var path = Rounded(bounds, 13);

        using (var fill = new SolidBrush(Color.FromArgb(34, _accent)))
            graphics.FillPath(fill, path);

        using (var border = new Pen(Color.FromArgb(110, _accent)))
            graphics.DrawPath(border, path);

        int centerX = 14;
        int centerY = Height / 2;
        int radius = _pulse ? 5 : 4;

        using (var glow = new SolidBrush(Color.FromArgb(_pulse ? 70 : 35, _accent)))
            graphics.FillEllipse(glow, centerX - radius - 3, centerY - radius - 3, (radius + 3) * 2, (radius + 3) * 2);

        using (var dot = new SolidBrush(_accent))
            graphics.FillEllipse(dot, centerX - radius, centerY - radius, radius * 2, radius * 2);

        int bottomPadding = _progress >= 0 ? 4 : 0;
        var textBounds = new Rectangle(28, 0, Width - 36, Height - bottomPadding);
        TextRenderer.DrawText(
            graphics,
            _caption,
            Font,
            textBounds,
            Theme.Text,
            TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPadding);

        if (_progress >= 0)
        {
            int y = Height - 3;
            using var track = new Pen(Color.FromArgb(90, Theme.Border));
            graphics.DrawLine(track, 10, y, Width - 11, y);

            int width = (int)Math.Round((Width - 20) * Math.Clamp(_progress, 0, 1));
            if (width > 0)
            {
                using var fill = new Pen(_accent, 2f);
                graphics.DrawLine(fill, 10, y, 10 + width, y);
            }
        }
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing)
            _pulseTimer.Dispose();

        base.Dispose(disposing);
    }

    private static GraphicsPath Rounded(Rectangle bounds, int radius)
    {
        var path = new GraphicsPath();
        int diameter = radius * 2;

        path.AddArc(bounds.Left, bounds.Top, diameter, diameter, 180, 90);
        path.AddArc(bounds.Right - diameter, bounds.Top, diameter, diameter, 270, 90);
        path.AddArc(bounds.Right - diameter, bounds.Bottom - diameter, diameter, diameter, 0, 90);
        path.AddArc(bounds.Left, bounds.Bottom - diameter, diameter, diameter, 90, 90);
        path.CloseFigure();

        return path;
    }
}
