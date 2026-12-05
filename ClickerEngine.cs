using System.Diagnostics;
using System.Drawing;

namespace Nudge;

/// <summary>Hilo de fondo que inyecta clics con un intervalo estable.</summary>
internal sealed class ClickerEngine
{
    private Thread? _thread;
    private volatile bool _running;

    public int IntervalMs { get; set; } = 100;
    public int RepeatCount { get; set; }
    public int ClickCount { get; set; } = 1;
    public bool Hold { get; set; }
    public int MoveDelayMs { get; set; } = 12;
    public int HoldDelayMs { get; set; } = 12;
    public MouseButton Button { get; set; } = MouseButton.Left;
    public IReadOnlyList<Point> Points { get; set; } = Array.Empty<Point>();

    public bool IsRunning => _running;

    /// <summary>Se dispara desde el hilo de fondo (como máximo cada 100 ms).</summary>
    public event Action<int>? Progress;

    /// <summary>Se dispara desde el hilo de fondo al terminar.</summary>
    public event Action<int>? Completed;

    public void Start()
    {
        if (_running) return;

        _running = true;
        _thread = new Thread(Run)
        {
            IsBackground = true,
            Name = "NudgeEngine",
            Priority = ThreadPriority.AboveNormal,
        };
        _thread.Start();
    }

    public void Stop()
    {
        _running = false;

        var thread = _thread;
        if (thread is not null && thread != Thread.CurrentThread)
            thread.Join(1000);

        _thread = null;
    }

    private void Run()
    {
        int interval = Math.Max(1, IntervalMs);
        int total = 0;
        int pointIndex = 0;
        long lastReport = 0;
        var clock = Stopwatch.StartNew();

        try
        {
            if (Hold)
            {
                if (Points.Count > 0)
                {
                    Native.MoveTo(Points[0].X, Points[0].Y);
                    if (MoveDelayMs > 0)
                        Thread.Sleep(MoveDelayMs);
                }

                Native.MouseDown(Button);
                try
                {
                    while (_running)
                        Thread.Sleep(20);
                }
                finally
                {
                    Native.MouseUp(Button);
                }

                total = 1;
                return;
            }

            while (_running)
            {
                if (Points.Count > 0)
                {
                    var point = Points[pointIndex % Points.Count];
                    Native.MoveTo(point.X, point.Y);
                    pointIndex++;

                    if (MoveDelayMs > 0)
                        Thread.Sleep(MoveDelayMs);
                }

                for (int click = 0; click < ClickCount; click++)
                {
                    Native.MouseDown(Button);

                    if (HoldDelayMs > 0)
                        Thread.Sleep(HoldDelayMs);

                    Native.MouseUp(Button);

                    if (click < ClickCount - 1 && HoldDelayMs > 0)
                        Thread.Sleep(HoldDelayMs);
                }

                total++;

                long elapsed = clock.ElapsedMilliseconds;
                if (elapsed - lastReport >= 100)
                {
                    lastReport = elapsed;
                    Progress?.Invoke(total);
                }

                if (RepeatCount > 0 && total >= RepeatCount)
                    break;

                long nextAt = (long)total * interval;
                while (_running)
                {
                    long remaining = nextAt - clock.ElapsedMilliseconds;
                    if (remaining <= 0) break;

                    if (remaining > 4)
                        Thread.Sleep((int)Math.Min(remaining - 2, 50));
                    else
                        Thread.SpinWait(150);
                }
            }
        }
        finally
        {
            _running = false;
            Progress?.Invoke(total);
            Completed?.Invoke(total);
        }
    }
}
