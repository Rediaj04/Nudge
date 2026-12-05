namespace Nudge;

/// <summary>Cálculo de retardos de reproducción de macros según la velocidad.</summary>
internal static class MacroTiming
{
    public const double MinSpeed = 0.1;
    public const double MaxSpeed = 5.0;

    public static double ClampSpeed(double speed)
        => double.IsNaN(speed) ? 1.0 : Math.Clamp(speed, MinSpeed, MaxSpeed);

    public static int ScaleDelay(int delay, double speed)
    {
        if (delay <= 0) return 0;

        double scaled = delay / ClampSpeed(speed);
        return scaled >= int.MaxValue ? int.MaxValue : (int)scaled;
    }
}
