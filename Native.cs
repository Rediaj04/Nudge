using System.Runtime.InteropServices;

namespace Nudge;

internal enum MouseButton
{
    Left = 0,
    Right = 1,
    Middle = 2,
}

/// <summary>Llamadas nativas mínimas para inyectar clics y registrar el atajo global.</summary>
internal static class Native
{
    public const int WM_HOTKEY = 0x0312;

    private const uint INPUT_MOUSE = 0;

    private const uint MOUSEEVENTF_LEFTDOWN = 0x0002;
    private const uint MOUSEEVENTF_LEFTUP = 0x0004;
    private const uint MOUSEEVENTF_RIGHTDOWN = 0x0008;
    private const uint MOUSEEVENTF_RIGHTUP = 0x0010;
    private const uint MOUSEEVENTF_MIDDLEDOWN = 0x0020;
    private const uint MOUSEEVENTF_MIDDLEUP = 0x0040;

    [StructLayout(LayoutKind.Sequential)]
    private struct MOUSEINPUT
    {
        public int dx;
        public int dy;
        public uint mouseData;
        public uint dwFlags;
        public uint time;
        public IntPtr dwExtraInfo;
    }

    [StructLayout(LayoutKind.Explicit)]
    private struct InputUnion
    {
        [FieldOffset(0)] public MOUSEINPUT mi;
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct INPUT
    {
        public uint type;
        public InputUnion U;
    }

    [StructLayout(LayoutKind.Sequential)]
    public struct POINT
    {
        public int X;
        public int Y;
    }

    [DllImport("user32.dll", SetLastError = true)]
    private static extern uint SendInput(uint nInputs, INPUT[] pInputs, int cbSize);

    [DllImport("user32.dll", SetLastError = true)]
    private static extern bool SetCursorPos(int x, int y);

    [DllImport("user32.dll", SetLastError = true)]
    private static extern bool GetCursorPos(out POINT lpPoint);

    [DllImport("user32.dll", SetLastError = true)]
    private static extern bool RegisterHotKey(IntPtr hWnd, int id, uint fsModifiers, uint vk);

    [DllImport("user32.dll", SetLastError = true)]
    private static extern bool UnregisterHotKey(IntPtr hWnd, int id);

    public static bool TryGetCursor(out POINT point) => GetCursorPos(out point);

    public static void MoveCursor(int x, int y) => SetCursorPos(x, y);

    public static bool RegisterGlobalHotkey(IntPtr handle, int id, uint virtualKey)
        => RegisterHotKey(handle, id, 0, virtualKey);

    public static void UnregisterGlobalHotkey(IntPtr handle, int id)
        => UnregisterHotKey(handle, id);

    public static void Click(MouseButton button, bool doubleClick)
    {
        (uint down, uint up) = button switch
        {
            MouseButton.Right => (MOUSEEVENTF_RIGHTDOWN, MOUSEEVENTF_RIGHTUP),
            MouseButton.Middle => (MOUSEEVENTF_MIDDLEDOWN, MOUSEEVENTF_MIDDLEUP),
            _ => (MOUSEEVENTF_LEFTDOWN, MOUSEEVENTF_LEFTUP),
        };

        var inputs = doubleClick ? new INPUT[4] : new INPUT[2];
        inputs[0] = MouseInput(down);
        inputs[1] = MouseInput(up);
        if (doubleClick)
        {
            inputs[2] = MouseInput(down);
            inputs[3] = MouseInput(up);
        }

        SendInput((uint)inputs.Length, inputs, Marshal.SizeOf<INPUT>());
    }

    private static INPUT MouseInput(uint flags) => new()
    {
        type = INPUT_MOUSE,
        U = new InputUnion { mi = new MOUSEINPUT { dwFlags = flags } },
    };
}
