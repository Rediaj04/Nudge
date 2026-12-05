using System.Drawing;
using System.Runtime.InteropServices;
using System.Windows.Forms;

namespace Nudge;

/// <summary>Aviso flotante propio con el logo grande, para la bandeja.</summary>
internal sealed class ToastForm : Form
{
    private readonly Action _onOpen;
    private readonly System.Windows.Forms.Timer _timer = new();

    [DllImport("dwmapi.dll", PreserveSig = true)]
    private static extern int DwmSetWindowAttribute(IntPtr hwnd, int attribute, ref int value, int size);

    public ToastForm(string title, string message, Image? logo, Action onOpen)
    {
        _onOpen = onOpen;

        FormBorderStyle = FormBorderStyle.None;
        StartPosition = FormStartPosition.Manual;
        TopMost = true;
        ShowInTaskbar = false;
        BackColor = Theme.Card;
        DoubleBuffered = true;
        ClientSize = new Size(320, 86);
        Font = new Font("Segoe UI", 9f);

        var area = Screen.FromPoint(Cursor.Position).WorkingArea;
        Location = new Point(area.Right - Width - 12, area.Bottom - Height - 12);

        if (logo is not null)
        {
            var icon = new PictureBox
            {
                Image = logo,
                Location = new Point(12, 24),
                Size = new Size(38, 38),
                SizeMode = PictureBoxSizeMode.Zoom,
                BackColor = Color.Transparent,
                Cursor = Cursors.Hand,
            };
            icon.Click += Open;
            Controls.Add(icon);
        }

        var titleLabel = new Label
        {
            Text = title,
            Font = new Font("Segoe UI", 10f, FontStyle.Bold),
            ForeColor = Theme.Text,
            AutoSize = true,
            Location = new Point(60, 13),
            Cursor = Cursors.Hand,
        };
        titleLabel.Click += Open;
        Controls.Add(titleLabel);

        var messageLabel = new Label
        {
            Text = message,
            ForeColor = Theme.Text,
            Location = new Point(60, 33),
            Size = new Size(234, 44),
            Font = new Font("Segoe UI", 8.25f),
            Cursor = Cursors.Hand,
        };
        messageLabel.Click += Open;
        Controls.Add(messageLabel);

        var close = new Button
        {
            Text = "×",
            Location = new Point(294, 5),
            Size = new Size(20, 20),
            FlatStyle = FlatStyle.Flat,
            ForeColor = Theme.Muted,
            BackColor = Theme.Card,
            Font = new Font("Segoe UI", 9f),
            TabStop = false,
            Cursor = Cursors.Hand,
        };
        close.FlatAppearance.BorderSize = 0;
        close.FlatAppearance.MouseOverBackColor = Theme.Hover;
        close.Click += (_, _) => Close();
        Controls.Add(close);

        Paint += (_, e) =>
        {
            using var pen = new Pen(Theme.Border);
            e.Graphics.DrawRectangle(pen, 0, 0, Width - 1, Height - 1);
        };
        Click += Open;

        _timer.Interval = 6000;
        _timer.Tick += (_, _) => Close();
        MouseEnter += (_, _) => _timer.Stop();
        MouseLeave += (_, _) =>
        {
            if (!IsDisposed) _timer.Start();
        };
    }

    protected override bool ShowWithoutActivation => true;

    protected override CreateParams CreateParams
    {
        get
        {
            var parameters = base.CreateParams;
            parameters.ExStyle |= 0x08000000; // WS_EX_NOACTIVATE
            parameters.ClassStyle |= 0x00020000; // CS_DROPSHADOW
            return parameters;
        }
    }

    protected override void OnHandleCreated(EventArgs e)
    {
        base.OnHandleCreated(e);

        int corner = 2;
        DwmSetWindowAttribute(Handle, 33, ref corner, sizeof(int));
    }

    protected override void OnShown(EventArgs e)
    {
        base.OnShown(e);

        TopMost = true;
        BringToFront();
        _timer.Start();
    }

    protected override void OnFormClosed(FormClosedEventArgs e)
    {
        _timer.Stop();
        _timer.Dispose();
        base.OnFormClosed(e);
    }

    private void Open(object? sender, EventArgs e)
    {
        _onOpen();
        Close();
    }
}
