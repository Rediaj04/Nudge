using System.Drawing;

namespace Nudge;

/// <summary>Comparación de color con tolerancia por canal.</summary>
internal static class ColorMatch
{
    public static bool IsMatch(int red, int green, int blue, Color target, int tolerance)
        => Math.Abs(red - target.R) <= tolerance
            && Math.Abs(green - target.G) <= tolerance
            && Math.Abs(blue - target.B) <= tolerance;
}
