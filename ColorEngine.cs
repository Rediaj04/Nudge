using System.Drawing;
using System.Drawing.Imaging;
using System.Runtime.InteropServices;

namespace Nudge;

/// <summary>Busca un color en una zona de pantalla y hace clic cuando aparece.</summary>
internal sealed class ColorEngine
{
    private Thread? _thread;
    private volatile bool _running;

    public Rectangle Region { get; set; }
    public Color Target { get; set; } = Color.Red;
    public int Tolerance { get; set; } = 24;
    public int IntervalMs { get; set; } = 250;
    public MouseButton Button { get; set; } = MouseButton.Left;
    public bool StopWhenFound { get; set; } = true;

    public bool IsRunning => _running;

    public event Action<Point>? Found;
    public event Action? Stopped;
    public event Action<string>? Status;

    public void Start()
    {
        if (_running) return;
        if (Region.Width <= 0 || Region.Height <= 0)
        {
            Status?.Invoke(L.T("color.invalidRegion"));
            return;
        }

        _running = true;
        _thread = new Thread(Run)
        {
            IsBackground = true,
            Name = "NudgeColor",
        };
        _thread.Start();
    }

    public void Stop()
    {
        _running = false;

        var thread = _thread;
        if (thread is not null && thread != Thread.CurrentThread)
            thread.Join(1500);

        _thread = null;
    }

    private void Run()
    {
        try
        {
            while (_running)
            {
                try
                {
                    using var bitmap = Capture();
                    var hit = Find(bitmap);

                    if (hit is Point point)
                    {
                        int x = Region.X + point.X;
                        int y = Region.Y + point.Y;

                        Native.MoveTo(x, y);
                        Thread.Sleep(12);
                        Native.MouseDown(Button);
                        Thread.Sleep(12);
                        Native.MouseUp(Button);

                        Found?.Invoke(new Point(x, y));

                        if (StopWhenFound)
                            break;
                    }
                }
                catch (Exception ex)
                {
                    Status?.Invoke(ex.Message);
                }

                SleepInterruptible(IntervalMs);
            }
        }
        finally
        {
            _running = false;
            Stopped?.Invoke();
        }
    }

    private Bitmap Capture()
    {
        var bitmap = new Bitmap(Region.Width, Region.Height, PixelFormat.Format32bppArgb);
        using var graphics = Graphics.FromImage(bitmap);
        graphics.CopyFromScreen(Region.X, Region.Y, 0, 0, Region.Size, CopyPixelOperation.SourceCopy);
        return bitmap;
    }

    private Point? Find(Bitmap bitmap)
    {
        var bounds = new Rectangle(0, 0, bitmap.Width, bitmap.Height);
        var data = bitmap.LockBits(bounds, ImageLockMode.ReadOnly, PixelFormat.Format32bppArgb);

        try
        {
            int stride = Math.Abs(data.Stride);
            int bytes = stride * bitmap.Height;
            var buffer = new byte[bytes];
            Marshal.Copy(data.Scan0, buffer, 0, bytes);

            int targetR = Target.R;
            int targetG = Target.G;
            int targetB = Target.B;

            for (int y = 0; y < bitmap.Height; y++)
            {
                int row = y * stride;

                for (int x = 0; x < bitmap.Width; x++)
                {
                    int index = row + x * 4;
                    int blue = buffer[index];
                    int green = buffer[index + 1];
                    int red = buffer[index + 2];

                    if (Math.Abs(red - targetR) <= Tolerance
                        && Math.Abs(green - targetG) <= Tolerance
                        && Math.Abs(blue - targetB) <= Tolerance)
                    {
                        return new Point(x, y);
                    }
                }
            }
        }
        finally
        {
            bitmap.UnlockBits(data);
        }

        return null;
    }

    private void SleepInterruptible(int milliseconds)
    {
        int elapsed = 0;
        while (elapsed < milliseconds && _running)
        {
            int chunk = Math.Min(25, milliseconds - elapsed);
            Thread.Sleep(chunk);
            elapsed += chunk;
        }
    }

    public static Color? PickPixel(int x, int y)
    {
        try
        {
            using var bitmap = new Bitmap(1, 1);
            using var graphics = Graphics.FromImage(bitmap);
            graphics.CopyFromScreen(x, y, 0, 0, new Size(1, 1));
            return bitmap.GetPixel(0, 0);
        }
        catch
        {
            return null;
        }
    }
}
