using System.Drawing;
using System.Windows.Forms;

namespace Nudge;

/// <summary>Cuentagotas a pantalla completa: un clic elige el color bajo el cursor.</summary>
internal sealed class ColorPickerForm : Form
{
    private Bitmap? _screen;
    private Point _cursor = new(-1, -1);
    private Rectangle _hintArea = Rectangle.Empty;

    public Color SelectedColor { get; private set; }

    public ColorPickerForm()
    {
        FormBorderStyle = FormBorderStyle.None;
        StartPosition = FormStartPosition.Manual;
        Bounds = SystemInformation.VirtualScreen;
        TopMost = true;
        DoubleBuffered = true;
        Cursor = Cursors.Cross;
        KeyPreview = true;
        BackColor = Color.Black;
    }

    protected override void OnLoad(EventArgs e)
    {
        base.OnLoad(e);

        _screen = new Bitmap(Bounds.Width, Bounds.Height);

        using (var graphics = Graphics.FromImage(_screen))
            graphics.CopyFromScreen(Bounds.Left, Bounds.Top, 0, 0, Bounds.Size);

        _cursor = PointToClient(Cursor.Position);

        var monitor = Screen.FromPoint(Cursor.Position);
        _hintArea = new Rectangle(
            monitor.Bounds.X - Bounds.Left,
            monitor.Bounds.Y - Bounds.Top,
            monitor.Bounds.Width,
            monitor.Bounds.Height);

        Activate();
        Focus();
        Invalidate();
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        if (_screen is not null)
            e.Graphics.DrawImageUnscaled(_screen, 0, 0);

        DrawHint(e.Graphics);

        if (_screen is null || _cursor.X < 0 || _cursor.X >= _screen.Width || _cursor.Y >= _screen.Height)
            return;

        var color = _screen.GetPixel(_cursor.X, _cursor.Y);
        var preview = PreviewRect(_cursor);

        using (var pen = new Pen(Color.FromArgb(37, 99, 235), 1))
        {
            e.Graphics.DrawLine(pen, _cursor.X - 14, _cursor.Y, _cursor.X - 4, _cursor.Y);
            e.Graphics.DrawLine(pen, _cursor.X + 4, _cursor.Y, _cursor.X + 14, _cursor.Y);
            e.Graphics.DrawLine(pen, _cursor.X, _cursor.Y - 14, _cursor.X, _cursor.Y - 4);
            e.Graphics.DrawLine(pen, _cursor.X, _cursor.Y + 4, _cursor.X, _cursor.Y + 14);
        }

        using (var fill = new SolidBrush(color))
            e.Graphics.FillRectangle(fill, preview);

        using (var border = new Pen(Color.White, 2))
            e.Graphics.DrawRectangle(border, preview);

        int luminance = (color.R * 299 + color.G * 587 + color.B * 114) / 1000;
        var textColor = luminance > 140 ? Color.Black : Color.White;

        TextRenderer.DrawText(
            e.Graphics,
            $"#{color.R:X2}{color.G:X2}{color.B:X2}",
            Font,
            preview,
            textColor,
            TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter);
    }

    private void DrawHint(Graphics graphics)
    {
        string hint = L.T("color.pickHint");
        var size = TextRenderer.MeasureText(hint, Font, new Size(int.MaxValue, 40), TextFormatFlags.NoPadding);

        int width = size.Width + 28;
        int height = size.Height + 16;

        var area = _hintArea.IsEmpty ? ClientRectangle : _hintArea;
        int x = area.Left + (area.Width - width) / 2;
        int y = area.Top + 18;

        if (x + width > area.Right - 8)
            x = Math.Max(area.Left + 8, area.Right - width - 8);
        if (x < area.Left + 8)
            x = area.Left + 8;

        var bar = new Rectangle(x, y, width, height);

        using (var background = new SolidBrush(Color.FromArgb(210, 15, 23, 42)))
            graphics.FillRectangle(background, bar);

        TextRenderer.DrawText(
            graphics,
            hint,
            Font,
            bar,
            Color.White,
            TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter);
    }

    private Rectangle PreviewRect(Point point)
    {
        var rect = new Rectangle(point.X + 18, point.Y + 18, 104, 58);

        if (rect.Right > ClientSize.Width - 8)
            rect.X = point.X - rect.Width - 18;
        if (rect.Bottom > ClientSize.Height - 8)
            rect.Y = point.Y - rect.Height - 18;

        return rect;
    }

    protected override void OnMouseMove(MouseEventArgs e)
    {
        base.OnMouseMove(e);

        if (e.Location == _cursor) return;

        _cursor = e.Location;
        Invalidate();
    }

    protected override void OnMouseDown(MouseEventArgs e)
    {
        base.OnMouseDown(e);

        if (e.Button == MouseButtons.Right)
        {
            DialogResult = DialogResult.Cancel;
            Close();
            return;
        }

        if (e.Button != MouseButtons.Left || _screen is null) return;
        if (e.X < 0 || e.Y < 0 || e.X >= _screen.Width || e.Y >= _screen.Height) return;

        SelectedColor = _screen.GetPixel(e.X, e.Y);
        DialogResult = DialogResult.OK;
        Close();
    }

    protected override void OnKeyDown(KeyEventArgs e)
    {
        base.OnKeyDown(e);

        if (e.KeyCode == Keys.Escape)
        {
            DialogResult = DialogResult.Cancel;
            Close();
        }
    }

    protected override void OnFormClosed(FormClosedEventArgs e)
    {
        _screen?.Dispose();
        _screen = null;
        base.OnFormClosed(e);
    }
}
