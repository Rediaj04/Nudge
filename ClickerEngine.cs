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
    public MouseButton Button { get; set; } = MouseButton.Left;
    public bool DoubleClick { get; set; }
    public bool UseFixedPosition { get; set; }
    public Point FixedPosition { get; set; }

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
        long lastReport = 0;
        var clock = Stopwatch.StartNew();

        try
        {
            while (_running)
            {
                if (UseFixedPosition)
                    Native.MoveCursor(FixedPosition.X, FixedPosition.Y);

                Native.Click(Button, DoubleClick);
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
