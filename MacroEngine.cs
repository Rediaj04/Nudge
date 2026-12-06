using System.Diagnostics;
using System.Drawing;
using System.Runtime.InteropServices;

namespace Nudge;

internal enum MacroEventKind
{
    Move,
    MouseDown,
    MouseUp,
    Wheel,
    KeyDown,
    KeyUp,
}

internal sealed class MacroEvent
{
    public int Delay { get; set; }
    public MacroEventKind Kind { get; set; }
    public int X { get; set; }
    public int Y { get; set; }
    public int Data { get; set; }
    public MouseButton Button { get; set; }
}

internal sealed class MacroProgress
{
    public int Loop { get; init; }
    public int TotalLoops { get; init; }
    public int EventIndex { get; init; }
    public int EventCount { get; init; }
    public double Progress { get; init; }
    public TimeSpan Remaining { get; init; }
}

/// <summary>Graba eventos globales de ratón/teclado y los reproduce.</summary>
internal sealed class MacroEngine
{
    private const int WH_MOUSE_LL = 14;
    private const int WH_KEYBOARD_LL = 13;

    private const int WM_LBUTTONDOWN = 0x0201;
    private const int WM_LBUTTONUP = 0x0202;
    private const int WM_RBUTTONDOWN = 0x0204;
    private const int WM_RBUTTONUP = 0x0205;
    private const int WM_MBUTTONDOWN = 0x0207;
    private const int WM_MBUTTONUP = 0x0208;
    private const int WM_MOUSEWHEEL = 0x020A;
    private const int WM_MOUSEMOVE = 0x0200;

    private const int WM_KEYDOWN = 0x0100;
    private const int WM_KEYUP = 0x0101;
    private const int WM_SYSKEYDOWN = 0x0104;
    private const int WM_SYSKEYUP = 0x0105;

    private delegate IntPtr HookProc(int nCode, IntPtr wParam, IntPtr lParam);

    [DllImport("user32.dll", SetLastError = true)]
    private static extern IntPtr SetWindowsHookEx(int idHook, HookProc lpfn, IntPtr hMod, uint dwThreadId);

    [DllImport("user32.dll", SetLastError = true)]
    private static extern bool UnhookWindowsHookEx(IntPtr hhk);

    [DllImport("user32.dll", SetLastError = true)]
    private static extern IntPtr CallNextHookEx(IntPtr hhk, int nCode, IntPtr wParam, IntPtr lParam);

    [DllImport("kernel32.dll", CharSet = CharSet.Unicode)]
    private static extern IntPtr GetModuleHandle(string? lpModuleName);

    [StructLayout(LayoutKind.Sequential)]
    private struct POINT
    {
        public int X;
        public int Y;
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct MSLLHOOKSTRUCT
    {
        public POINT pt;
        public uint mouseData;
        public uint flags;
        public uint time;
        public IntPtr dwExtraInfo;
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct KBDLLHOOKSTRUCT
    {
        public uint vkCode;
        public uint scanCode;
        public uint flags;
        public uint time;
        public IntPtr dwExtraInfo;
    }

    private IntPtr _mouseHook;
    private IntPtr _keyboardHook;
    private HookProc? _mouseProc;
    private HookProc? _keyboardProc;

    private readonly Stopwatch _clock = new();
    private long _lastTick;
    private long _lastMoveTick;

    private Thread? _playThread;
    private volatile bool _stopPlayback;

    public List<MacroEvent> Events { get; } = new();

    public bool IsRecording { get; private set; }
    public bool IsPlaying { get; private set; }

    /// <summary>Zona (pantalla) cuyos clics no se graban, p. ej. la ventana de Nudge.</summary>
    public Rectangle IgnoreRect { get; set; } = Rectangle.Empty;

    /// <summary>Tecla del atajo global que no debe grabarse.</summary>
    public uint IgnoreVirtualKey { get; set; }

    public event Action? EventsChanged;
    public event Action? RecordingStopped;
    public event Action? PlaybackStopped;
    public event Action<MacroProgress>? Progress;
    public event Action<string>? Status;

    public bool StartRecording()
    {
        if (IsRecording) return true;

        Events.Clear();
        _clock.Restart();
        _lastTick = 0;
        _lastMoveTick = 0;

        _mouseProc = MouseHook;
        _keyboardProc = KeyboardHook;

        _mouseHook = SetWindowsHookEx(WH_MOUSE_LL, _mouseProc, GetModuleHandle(null), 0);
        _keyboardHook = SetWindowsHookEx(WH_KEYBOARD_LL, _keyboardProc, GetModuleHandle(null), 0);

        if (_mouseHook == IntPtr.Zero || _keyboardHook == IntPtr.Zero)
        {
            StopRecording();
            Status?.Invoke(L.T("macro.hooksError"));
            return false;
        }

        IsRecording = true;
        return true;
    }

    public void StopRecording()
    {
        if (_mouseHook != IntPtr.Zero)
        {
            UnhookWindowsHookEx(_mouseHook);
            _mouseHook = IntPtr.Zero;
        }

        if (_keyboardHook != IntPtr.Zero)
        {
            UnhookWindowsHookEx(_keyboardHook);
            _keyboardHook = IntPtr.Zero;
        }

        _mouseProc = null;
        _keyboardProc = null;

        if (!IsRecording) return;

        IsRecording = false;
        _clock.Stop();
        RecordingStopped?.Invoke();
    }

    public void Play(int loopCount, double speed)
    {
        if (IsPlaying || IsRecording || Events.Count == 0) return;

        _stopPlayback = false;
        IsPlaying = true;

        _playThread = new Thread(() => Playback(loopCount, speed))
        {
            IsBackground = true,
            Name = "NudgeMacro",
        };
        _playThread.Start();
    }

    public void StopPlayback()
    {
        _stopPlayback = true;

        var thread = _playThread;
        if (thread is not null && thread != Thread.CurrentThread)
            thread.Join(1500);

        _playThread = null;
    }

    private void Playback(int loopCount, double speed)
    {
        try
        {
            var snapshot = Events.ToArray();
            if (snapshot.Length == 0) return;

            int totalLoops = loopCount <= 0 ? 0 : loopCount; // 0 = infinito
            long loopMs = MacroTimeline.EstimateLoopMs(snapshot, speed);
            var clock = Stopwatch.StartNew();
            long loopStartedAt = 0;
            long lastReport = -100;
            int loop = 1;

            while ((totalLoops == 0 || loop <= totalLoops) && !_stopPlayback)
            {
                ReportProgress(loop, totalLoops, 0, snapshot.Length, 0, loopMs);

                for (int index = 0; index < snapshot.Length; index++)
                {
                    if (_stopPlayback) break;

                    var item = snapshot[index];
                    int delay = MacroTiming.ScaleDelay(item.Delay, speed);
                    if (delay > 0)
                        SleepInterruptible(delay);

                    if (_stopPlayback) break;
                    Send(item);

                    long elapsed = clock.ElapsedMilliseconds - loopStartedAt;
                    if (elapsed - lastReport >= 100)
                    {
                        lastReport = elapsed;
                        ReportProgress(loop, totalLoops, index + 1, snapshot.Length, elapsed, loopMs);
                    }
                }

                if (_stopPlayback) break;

                loopStartedAt = clock.ElapsedMilliseconds;
                lastReport = -100;
                loop++;
            }
        }
        finally
        {
            IsPlaying = false;
            PlaybackStopped?.Invoke();
        }
    }

    private void ReportProgress(int loop, int totalLoops, int eventIndex, int eventCount, long elapsed, long loopMs)
    {
        double progress = loopMs <= 0 ? 1 : Math.Clamp((double)elapsed / loopMs, 0, 1);
        long remaining = Math.Max(0, loopMs - elapsed);

        if (totalLoops > 0)
            remaining += (long)Math.Max(0, totalLoops - loop) * loopMs;

        Progress?.Invoke(new MacroProgress
        {
            Loop = loop,
            TotalLoops = totalLoops,
            EventIndex = eventIndex,
            EventCount = eventCount,
            Progress = progress,
            Remaining = TimeSpan.FromMilliseconds(remaining),
        });
    }

    private void SleepInterruptible(int milliseconds)
    {
        int elapsed = 0;
        while (elapsed < milliseconds && !_stopPlayback)
        {
            int chunk = Math.Min(20, milliseconds - elapsed);
            Thread.Sleep(chunk);
            elapsed += chunk;
        }
    }

    private static void Send(MacroEvent item)
    {
        switch (item.Kind)
        {
            case MacroEventKind.Move:
                Native.MoveTo(item.X, item.Y);
                break;

            case MacroEventKind.MouseDown:
                Native.MoveTo(item.X, item.Y);
                Thread.Sleep(5);
                Native.MouseDown(item.Button);
                break;

            case MacroEventKind.MouseUp:
                Native.MoveTo(item.X, item.Y);
                Thread.Sleep(5);
                Native.MouseUp(item.Button);
                break;

            case MacroEventKind.Wheel:
                Native.MoveTo(item.X, item.Y);
                Thread.Sleep(5);
                Native.Wheel(item.Data);
                break;

            case MacroEventKind.KeyDown:
                Native.Key((uint)item.Data, false);
                break;

            case MacroEventKind.KeyUp:
                Native.Key((uint)item.Data, true);
                break;
        }
    }

    private IntPtr MouseHook(int nCode, IntPtr wParam, IntPtr lParam)
    {
        if (nCode >= 0 && IsRecording)
        {
            int message = wParam.ToInt32();

            MacroEventKind? kind = message switch
            {
                WM_MOUSEMOVE => MacroEventKind.Move,
                WM_LBUTTONDOWN => MacroEventKind.MouseDown,
                WM_LBUTTONUP => MacroEventKind.MouseUp,
                WM_RBUTTONDOWN => MacroEventKind.MouseDown,
                WM_RBUTTONUP => MacroEventKind.MouseUp,
                WM_MBUTTONDOWN => MacroEventKind.MouseDown,
                WM_MBUTTONUP => MacroEventKind.MouseUp,
                WM_MOUSEWHEEL => MacroEventKind.Wheel,
                _ => null,
            };

            if (kind is not null)
            {
                var info = Marshal.PtrToStructure<MSLLHOOKSTRUCT>(lParam);
                var point = new Point(info.pt.X, info.pt.Y);

                if ((info.flags & 1) == 0 && !IgnoreRect.Contains(point))
                {
                    if (kind == MacroEventKind.Move)
                    {
                        long now = _clock.ElapsedMilliseconds;
                        if (now - _lastMoveTick < 15)
                            return CallNextHookEx(IntPtr.Zero, nCode, wParam, lParam);

                        _lastMoveTick = now;
                    }

                    var button = message is WM_RBUTTONDOWN or WM_RBUTTONUP
                        ? MouseButton.Right
                        : message is WM_MBUTTONDOWN or WM_MBUTTONUP
                            ? MouseButton.Middle
                            : MouseButton.Left;

                    int data = kind == MacroEventKind.Wheel ? (short)(info.mouseData >> 16) : 0;

                    Events.Add(new MacroEvent
                    {
                        Delay = NextDelay(),
                        Kind = kind.Value,
                        X = info.pt.X,
                        Y = info.pt.Y,
                        Button = button,
                        Data = data,
                    });

                    EventsChanged?.Invoke();
                }
            }
        }

        return CallNextHookEx(IntPtr.Zero, nCode, wParam, lParam);
    }

    private IntPtr KeyboardHook(int nCode, IntPtr wParam, IntPtr lParam)
    {
        if (nCode >= 0 && IsRecording)
        {
            int message = wParam.ToInt32();

            if (message is WM_KEYDOWN or WM_KEYUP or WM_SYSKEYDOWN or WM_SYSKEYUP)
            {
                var info = Marshal.PtrToStructure<KBDLLHOOKSTRUCT>(lParam);

                if ((info.flags & 1) == 0 && info.vkCode != IgnoreVirtualKey)
                {
                    Events.Add(new MacroEvent
                    {
                        Delay = NextDelay(),
                        Kind = message is WM_KEYDOWN or WM_SYSKEYDOWN
                            ? MacroEventKind.KeyDown
                            : MacroEventKind.KeyUp,
                        Data = (int)info.vkCode,
                    });

                    EventsChanged?.Invoke();
                }
            }
        }

        return CallNextHookEx(IntPtr.Zero, nCode, wParam, lParam);
    }

    private int NextDelay()
    {
        long now = _clock.ElapsedMilliseconds;
        int delay = (int)Math.Max(0, now - _lastTick);
        _lastTick = now;
        return delay;
    }
}
