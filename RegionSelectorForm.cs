using System.Drawing;
using System.Windows.Forms;

namespace Nudge;

/// <summary>Superposición para seleccionar una zona de la pantalla arrastrando.</summary>
internal sealed class RegionSelectorForm : Form
{
    private Bitmap? _screen;
    private Point _origin;
    private Rectangle _selection;
    private bool _dragging;

    public Rectangle SelectedRegion { get; private set; } = Rectangle.Empty;

    public RegionSelectorForm()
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

        using var graphics = Graphics.FromImage(_screen);
        graphics.CopyFromScreen(Bounds.Left, Bounds.Top, 0, 0, Bounds.Size);

        Activate();
        Focus();
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        if (_screen is not null)
            e.Graphics.DrawImage(_screen, 0, 0);

        using var shade = new SolidBrush(Color.FromArgb(150, 0, 0, 0));
        e.Graphics.FillRectangle(shade, ClientRectangle);

        if (_selection.Width > 1 && _selection.Height > 1 && _screen is not null)
        {
            e.Graphics.DrawImage(_screen, _selection, _selection, GraphicsUnit.Pixel);

            using var pen = new Pen(Color.FromArgb(37, 99, 235), 2);
            e.Graphics.DrawRectangle(pen, _selection);
        }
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

        if (e.Button != MouseButtons.Left) return;

        _dragging = true;
        _origin = e.Location;
        _selection = Rectangle.Empty;
        Invalidate();
    }

    protected override void OnMouseMove(MouseEventArgs e)
    {
        base.OnMouseMove(e);

        if (!_dragging) return;

        _selection = Rectangle.FromLTRB(
            Math.Min(_origin.X, e.X),
            Math.Min(_origin.Y, e.Y),
            Math.Max(_origin.X, e.X),
            Math.Max(_origin.Y, e.Y));

        Invalidate();
    }

    protected override void OnMouseUp(MouseEventArgs e)
    {
        base.OnMouseUp(e);

        if (!_dragging) return;

        _dragging = false;

        if (_selection.Width < 5 || _selection.Height < 5)
        {
            _selection = Rectangle.Empty;
            Invalidate();
            return;
        }

        SelectedRegion = new Rectangle(
            Bounds.Left + _selection.Left,
            Bounds.Top + _selection.Top,
            _selection.Width,
            _selection.Height);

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
