using System.Drawing;

namespace Nudge;

/// <summary>Mantiene la ventana dentro de un área visible y con la barra de título accesible.</summary>
internal static class WindowPlacement
{
    public const int KeepVisibleWidth = 160;
    public const int KeepVisibleHeight = 60;

    public static Point ClampToArea(Point location, Size size, Rectangle area)
    {
        int minX = area.Left - size.Width + KeepVisibleWidth;
        int maxX = area.Right - KeepVisibleWidth;
        int minY = area.Top;
        int maxY = area.Bottom - KeepVisibleHeight;

        int x = minX <= maxX ? Math.Clamp(location.X, minX, maxX) : area.Left;
        int y = minY <= maxY ? Math.Clamp(location.Y, minY, maxY) : area.Top;

        return new Point(x, y);
    }
}
