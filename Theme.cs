using System.Drawing;

namespace Nudge;

/// <summary>Paleta central para el modo claro y oscuro.</summary>
internal static class Theme
{
    public static bool Dark { get; set; }

    public static Color Back => Dark ? Color.FromArgb(15, 23, 42) : Color.FromArgb(246, 248, 251);
    public static Color Card => Dark ? Color.FromArgb(30, 41, 59) : Color.White;
    public static Color Text => Dark ? Color.FromArgb(226, 232, 240) : Color.FromArgb(15, 23, 42);
    public static Color Muted => Dark ? Color.FromArgb(148, 163, 184) : Color.FromArgb(100, 116, 139);
    public static Color Border => Dark ? Color.FromArgb(51, 65, 85) : Color.FromArgb(226, 232, 240);
    public static Color Input => Dark ? Color.FromArgb(15, 23, 42) : Color.White;
    public static Color Hover => Dark ? Color.FromArgb(51, 65, 85) : Color.FromArgb(241, 245, 249);
    public static Color Accent => Color.FromArgb(37, 99, 235);
    public static Color AccentHover => Color.FromArgb(29, 78, 216);
    public static Color Stop => Color.FromArgb(220, 38, 38);
    public static Color StopHover => Color.FromArgb(185, 28, 28);
}
