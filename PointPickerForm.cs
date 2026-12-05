using System.Drawing;
using System.Windows.Forms;

namespace Nudge;

/// <summary>Superposición para añadir un punto de clic con un clic.</summary>
internal sealed class PointPickerForm : Form
{
    private Bitmap? _screen;
    private Point _cursor = new(-1, -1);
    private Rectangle _lastArea = Rectangle.Empty;

    public Point SelectedPoint { get; private set; }

    public PointPickerForm()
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

        BackgroundImage = _screen;
        BackgroundImageLayout = ImageLayout.None;

        _cursor = PointToClient(Cursor.Position);
        _lastArea = ComputeArea(_cursor);

        Activate();
        Focus();
        Invalidate();
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        DrawHint(e.Graphics);

        if (_screen is null || _cursor.X < 0 || _cursor.X >= _screen.Width || _cursor.Y >= _screen.Height)
            return;

        using (var pen = new Pen(Color.FromArgb(37, 99, 235), 1))
        {
            e.Graphics.DrawLine(pen, _cursor.X - 16, _cursor.Y, _cursor.X - 4, _cursor.Y);
            e.Graphics.DrawLine(pen, _cursor.X + 4, _cursor.Y, _cursor.X + 16, _cursor.Y);
            e.Graphics.DrawLine(pen, _cursor.X, _cursor.Y - 16, _cursor.X, _cursor.Y - 4);
            e.Graphics.DrawLine(pen, _cursor.X, _cursor.Y + 4, _cursor.X, _cursor.Y + 16);
        }

        var badge = BadgeRect(_cursor);

        using (var background = new SolidBrush(Color.FromArgb(210, 15, 23, 42)))
            e.Graphics.FillRectangle(background, badge);

        using (var border = new Pen(Color.FromArgb(37, 99, 235), 1))
            e.Graphics.DrawRectangle(border, badge);

        TextRenderer.DrawText(
            e.Graphics,
            $"{Bounds.Left + _cursor.X}, {Bounds.Top + _cursor.Y}",
            Font,
            badge,
            Color.White,
            TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter);
    }

    private void DrawHint(Graphics graphics)
    {
        string hint = L.T("points.pickHint");
        var size = TextRenderer.MeasureText(hint, Font, new Size(int.MaxValue, 40), TextFormatFlags.NoPadding);

        int width = size.Width + 28;
        int height = size.Height + 16;
        var bar = new Rectangle((ClientSize.Width - width) / 2, 18, width, height);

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

    private Rectangle BadgeRect(Point point)
    {
        var rect = new Rectangle(point.X + 18, point.Y + 18, 120, 32);

        if (rect.Right > ClientSize.Width - 8)
            rect.X = point.X - rect.Width - 18;
        if (rect.Bottom > ClientSize.Height - 8)
            rect.Y = point.Y - rect.Height - 18;

        return rect;
    }

    private Rectangle ComputeArea(Point location)
    {
        var cross = new Rectangle(location.X - 18, location.Y - 18, 36, 36);
        return Rectangle.Union(cross, BadgeRect(location));
    }

    protected override void OnMouseMove(MouseEventArgs e)
    {
        base.OnMouseMove(e);

        if (e.Location == _cursor) return;

        var oldArea = _lastArea;
        _cursor = e.Location;
        _lastArea = ComputeArea(_cursor);

        if (!oldArea.IsEmpty)
            Invalidate(oldArea);

        Invalidate(_lastArea);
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

        SelectedPoint = new Point(Bounds.Left + e.X, Bounds.Top + e.Y);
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
        BackgroundImage = null;
        _screen?.Dispose();
        _screen = null;
        base.OnFormClosed(e);
    }
}
