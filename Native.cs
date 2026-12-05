using System.Runtime.InteropServices;

namespace Nudge;

internal enum MouseButton
{
    Left = 0,
    Right = 1,
    Middle = 2,
}

/// <summary>Llamadas nativas mínimas: clics, teclado, cursor y atajo global.</summary>
internal static class Native
{
    public const int WM_HOTKEY = 0x0312;

    public const uint MOD_ALT = 0x0001;
    public const uint MOD_CONTROL = 0x0002;
    public const uint MOD_SHIFT = 0x0004;
    public const uint MOD_WIN = 0x0008;

    private const uint MOD_NOREPEAT = 0x4000;

    private const uint INPUT_MOUSE = 0;
    private const uint INPUT_KEYBOARD = 1;

    private const uint MOUSEEVENTF_LEFTDOWN = 0x0002;
    private const uint MOUSEEVENTF_LEFTUP = 0x0004;
    private const uint MOUSEEVENTF_RIGHTDOWN = 0x0008;
    private const uint MOUSEEVENTF_RIGHTUP = 0x0010;
    private const uint MOUSEEVENTF_MIDDLEDOWN = 0x0020;
    private const uint MOUSEEVENTF_MIDDLEUP = 0x0040;
    private const uint MOUSEEVENTF_WHEEL = 0x0800;
    private const uint MOUSEEVENTF_MOVE = 0x0001;
    private const uint MOUSEEVENTF_ABSOLUTE = 0x8000;
    private const uint MOUSEEVENTF_VIRTUALDESK = 0x4000;

    private const uint KEYEVENTF_KEYUP = 0x0002;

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

    [StructLayout(LayoutKind.Sequential)]
    private struct KEYBDINPUT
    {
        public ushort wVk;
        public ushort wScan;
        public uint dwFlags;
        public uint time;
        public IntPtr dwExtraInfo;
    }

    [StructLayout(LayoutKind.Explicit)]
    private struct InputUnion
    {
        [FieldOffset(0)] public MOUSEINPUT mi;
        [FieldOffset(0)] public KEYBDINPUT ki;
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

    [DllImport("user32.dll")]
    private static extern int GetSystemMetrics(int nIndex);

    [DllImport("user32.dll", SetLastError = true)]
    private static extern bool GetCursorPos(out POINT lpPoint);

    [DllImport("user32.dll", SetLastError = true)]
    private static extern bool RegisterHotKey(IntPtr hWnd, int id, uint fsModifiers, uint vk);

    [DllImport("user32.dll", SetLastError = true)]
    private static extern bool UnregisterHotKey(IntPtr hWnd, int id);

    [DllImport("user32.dll", CharSet = CharSet.Unicode)]
    private static extern uint RegisterWindowMessage(string lpString);

    [DllImport("user32.dll")]
    private static extern bool PostMessage(IntPtr hWnd, uint msg, IntPtr wParam, IntPtr lParam);

    /// <summary>Mensaje propio para que una segunda copia pida abrir la ventana existente.</summary>
    public static readonly int ShowExistingMessage = (int)RegisterWindowMessage("Nudge.ShowExistingWindow");

    public static void BroadcastShowExisting()
    {
        if (ShowExistingMessage == 0) return;
        PostMessage(new IntPtr(0xFFFF), (uint)ShowExistingMessage, IntPtr.Zero, IntPtr.Zero);
    }

    public static bool TryGetCursor(out POINT point) => GetCursorPos(out point);

    public static void MoveCursor(int x, int y) => SetCursorPos(x, y);

    /// <summary>Mueve el cursor generando un evento real de ratón (mejor en juegos que SetCursorPos).</summary>
    public static void MoveTo(int x, int y)
    {
        int left = GetSystemMetrics(76);
        int top = GetSystemMetrics(77);
        int width = Math.Max(1, GetSystemMetrics(78));
        int height = Math.Max(1, GetSystemMetrics(79));

        int nx = (int)Math.Round((x - left) * 65535.0 / Math.Max(1, width - 1));
        int ny = (int)Math.Round((y - top) * 65535.0 / Math.Max(1, height - 1));

        var input = new INPUT
        {
            type = INPUT_MOUSE,
            U = new InputUnion
            {
                mi = new MOUSEINPUT
                {
                    dx = nx,
                    dy = ny,
                    dwFlags = MOUSEEVENTF_MOVE | MOUSEEVENTF_ABSOLUTE | MOUSEEVENTF_VIRTUALDESK,
                },
            },
        };

        Send(input);
    }

    public static bool RegisterGlobalHotkey(IntPtr handle, int id, uint modifiers, uint virtualKey)
        => RegisterHotKey(handle, id, modifiers | MOD_NOREPEAT, virtualKey);

    public static bool RegisterGlobalHotkey(IntPtr handle, int id, uint virtualKey)
        => RegisterGlobalHotkey(handle, id, 0, virtualKey);

    public static void UnregisterGlobalHotkey(IntPtr handle, int id)
        => UnregisterHotKey(handle, id);

    public static void Click(MouseButton button, int clickCount)
    {
        clickCount = Math.Clamp(clickCount, 1, 3);

        var inputs = new INPUT[clickCount * 2];
        for (int i = 0; i < clickCount; i++)
        {
            inputs[i * 2] = MouseInput(button, true);
            inputs[i * 2 + 1] = MouseInput(button, false);
        }

        Send(inputs);
    }

    public static void MouseDown(MouseButton button) => Send(MouseInput(button, true));

    public static void MouseUp(MouseButton button) => Send(MouseInput(button, false));

    public static void Wheel(int delta)
    {
        var input = new INPUT
        {
            type = INPUT_MOUSE,
            U = new InputUnion
            {
                mi = new MOUSEINPUT
                {
                    mouseData = (uint)delta,
                    dwFlags = MOUSEEVENTF_WHEEL,
                },
            },
        };

        Send(input);
    }

    public static void Key(uint virtualKey, bool up)
    {
        var input = new INPUT
        {
            type = INPUT_KEYBOARD,
            U = new InputUnion
            {
                ki = new KEYBDINPUT
                {
                    wVk = (ushort)virtualKey,
                    dwFlags = up ? KEYEVENTF_KEYUP : 0,
                },
            },
        };

        Send(input);
    }

    private static void Send(params INPUT[] inputs)
        => SendInput((uint)inputs.Length, inputs, Marshal.SizeOf<INPUT>());

    private static INPUT MouseInput(MouseButton button, bool down)
    {
        uint flags = button switch
        {
            MouseButton.Right => down ? MOUSEEVENTF_RIGHTDOWN : MOUSEEVENTF_RIGHTUP,
            MouseButton.Middle => down ? MOUSEEVENTF_MIDDLEDOWN : MOUSEEVENTF_MIDDLEUP,
            _ => down ? MOUSEEVENTF_LEFTDOWN : MOUSEEVENTF_LEFTUP,
        };

        return new INPUT
        {
            type = INPUT_MOUSE,
            U = new InputUnion { mi = new MOUSEINPUT { dwFlags = flags } },
        };
    }
}
