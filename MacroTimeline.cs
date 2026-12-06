namespace Nudge;

/// <summary>Estimación de duración y progreso de una reproducción de macro.</summary>
internal static class MacroTimeline
{
    public const int SendOverheadMs = 5;

    public static long EstimateLoopMs(IReadOnlyList<MacroEvent> events, double speed)
    {
        long total = 0;

        foreach (var item in events)
        {
            total += MacroTiming.ScaleDelay(item.Delay, speed);

            if (item.Kind is MacroEventKind.MouseDown or MacroEventKind.MouseUp or MacroEventKind.Wheel)
                total += SendOverheadMs;
        }

        return total;
    }

    public static int Percent(long elapsed, long total)
        => total <= 0 ? 100 : (int)Math.Clamp(elapsed * 100.0 / total, 0, 100);
}
