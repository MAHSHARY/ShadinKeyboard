using System;
using System.Runtime.InteropServices;

namespace ShadinKeyboard
{
    public static class NativeInterop
    {
        public const int WH_KEYBOARD_LL = 13;
        public const int WM_KEYDOWN = 0x0100;
        public const int WM_KEYUP = 0x0101;
        public const int WM_SYSKEYDOWN = 0x0104;
        public const int WM_SYSKEYUP = 0x0105;

        public const int WM_NCLBUTTONDOWN = 0x00A1;
        public const int WM_MOVING = 0x0216;
        public const int HTCAPTION = 2;

        public const int VK_BACK = 0x08;
        public const int VK_TAB = 0x09;
        public const int VK_RETURN = 0x0D;
        public const int VK_SHIFT = 0x10;
        public const int VK_CONTROL = 0x11;
        public const int VK_MENU = 0x12; // Alt
        public const int VK_PAUSE = 0x13;
        public const int VK_CAPITAL = 0x14;
        public const int VK_ESCAPE = 0x1B;
        public const int VK_SPACE = 0x20;
        public const int VK_DELETE = 0x2E;

        public const uint INPUT_KEYBOARD = 1;
        public const uint KEYEVENTF_EXTENDEDKEY = 0x0001;
        public const uint KEYEVENTF_KEYUP = 0x0002;
        public const uint KEYEVENTF_UNICODE = 0x0004;
        public const uint KEYEVENTF_SCANCODE = 0x0008;

        public delegate IntPtr HookProc(int nCode, IntPtr wParam, IntPtr lParam);

        [DllImport("user32.dll", CharSet = CharSet.Auto, SetLastError = true)]
        public static extern IntPtr SetWindowsHookEx(int idHook, HookProc lpfn, IntPtr hMod, uint dwThreadId);

        [DllImport("user32.dll", CharSet = CharSet.Auto, SetLastError = true)]
        [return: MarshalAs(UnmanagedType.Bool)]
        public static extern bool UnhookWindowsHookEx(IntPtr hhk);

        [DllImport("user32.dll", CharSet = CharSet.Auto, SetLastError = true)]
        public static extern IntPtr CallNextHookEx(IntPtr hhk, int nCode, IntPtr wParam, IntPtr lParam);

        [DllImport("kernel32.dll", CharSet = CharSet.Auto, SetLastError = true)]
        public static extern IntPtr GetModuleHandle(string lpModuleName);

        public const int WM_HOTKEY = 0x0312;
        public const uint MOD_ALT = 0x0001;
        public const uint MOD_CONTROL = 0x0002;
        public const uint MOD_SHIFT = 0x0004;
        public const uint MOD_NOREPEAT = 0x4000;

        [DllImport("user32.dll", SetLastError = true)]
        public static extern bool RegisterHotKey(IntPtr hWnd, int id, uint fsModifiers, uint vk);

        [DllImport("user32.dll", SetLastError = true)]
        public static extern bool UnregisterHotKey(IntPtr hWnd, int id);

        [DllImport("user32.dll")]
        public static extern IntPtr GetForegroundWindow();

        [DllImport("user32.dll")]
        public static extern short GetAsyncKeyState(int vKey);

        [DllImport("user32.dll")]
        public static extern short GetKeyState(int vKey);

        [DllImport("user32.dll", SetLastError = true)]
        public static extern uint SendInput(uint nInputs, [In] INPUT[] pInputs, int cbSize);

        [DllImport("user32.dll")]
        public static extern bool ReleaseCapture();

        [DllImport("user32.dll")]
        public static extern IntPtr SendMessage(IntPtr hWnd, int Msg, int wParam, int lParam);

        public static readonly IntPtr HWND_BROADCAST = new IntPtr(0xffff);
        public const uint MSGFLT_ADD = 1;

        [DllImport("user32.dll", SetLastError = true, CharSet = CharSet.Auto)]
        public static extern uint RegisterWindowMessage(string lpString);

        [DllImport("user32.dll", SetLastError = true)]
        public static extern bool PostMessage(IntPtr hWnd, uint Msg, IntPtr wParam, IntPtr lParam);

        [DllImport("user32.dll", SetLastError = true)]
        public static extern bool ChangeWindowMessageFilter(uint message, uint dwFlag);

        public static readonly uint WM_SHADIN_ACTIVATE = RegisterWindowMessage("SHADIN_KEYBOARD_ACTIVATE_2026");

        [DllImport("user32.dll")]
        public static extern bool SetProcessDPIAware();

        [DllImport("user32.dll")]
        public static extern bool SetProcessDpiAwarenessContext(IntPtr value);

        [DllImport("dwmapi.dll")]
        public static extern int DwmSetWindowAttribute(IntPtr hwnd, int attr, ref int attrValue, int attrSize);

        [DllImport("user32.dll", SetLastError = true)]
        public static extern uint GetWindowThreadProcessId(IntPtr hWnd, out uint lpdwProcessId);

        [DllImport("user32.dll", SetLastError = true, CharSet = CharSet.Auto)]
        public static extern int GetClassName(IntPtr hWnd, System.Text.StringBuilder lpClassName, int nMaxCount);

        [StructLayout(LayoutKind.Sequential)]
        public struct RECT
        {
            public int Left;
            public int Top;
            public int Right;
            public int Bottom;
        }

        private static readonly uint CurrentProcessId = (uint)System.Diagnostics.Process.GetCurrentProcess().Id;

        /// <summary>
        /// Returns true only when the user is on the Windows Desktop / Shell (or interacting with ShadinKeyboard itself),
        /// and false when another application (browser, Word, Notepad, etc.) is focused.
        /// </summary>
        public static bool IsDesktopOrSelfForeground()
        {
            try
            {
                IntPtr fg = GetForegroundWindow();
                if (fg == IntPtr.Zero) return true;

                uint pid;
                GetWindowThreadProcessId(fg, out pid);
                if (pid == CurrentProcessId) return true;

                System.Text.StringBuilder cls = new System.Text.StringBuilder(256);
                if (GetClassName(fg, cls, cls.Capacity) > 0)
                {
                    string name = cls.ToString();
                    if (name == "Progman" ||
                        name == "WorkerW" ||
                        name == "Shell_TrayWnd" ||
                        name == "Shell_SecondaryTrayWnd" ||
                        name == "NotifyIconOverflowWindow" ||
                        name == "TopLevelWindowForOverflowXamlIsland")
                    {
                        return true;
                    }
                }
                return false;
            }
            catch
            {
                return true;
            }
        }

        public static void EnableDpiAwareness()
        {
            try
            {
                // DPI_AWARENESS_CONTEXT_PER_MONITOR_AWARE_V2 = -4
                if (SetProcessDpiAwarenessContext(new IntPtr(-4))) return;
            }
            catch { }
            try { SetProcessDPIAware(); } catch { }
        }

        public static bool ApplyCrispRoundedWindow(IntPtr hwnd, System.Drawing.Color borderColor, bool smallCorner = false)
        {
            if (hwnd == IntPtr.Zero) return false;
            try
            {
                int pref = smallCorner ? 3 : 2; // 2 = DWMWCP_ROUND, 3 = DWMWCP_ROUNDSMALL
                int hr = DwmSetWindowAttribute(hwnd, 33, ref pref, 4);
                if (hr == 0)
                {
                    int bgr = (borderColor.B << 16) | (borderColor.G << 8) | borderColor.R;
                    DwmSetWindowAttribute(hwnd, 34, ref bgr, 4);
                    return true;
                }
            }
            catch { }
            return false;
        }

        [StructLayout(LayoutKind.Sequential)]
        public struct KBDLLHOOKSTRUCT
        {
            public uint vkCode;
            public uint scanCode;
            public uint flags;
            public uint time;
            public UIntPtr dwExtraInfo;
        }

        [StructLayout(LayoutKind.Sequential)]
        public struct INPUT
        {
            public uint type;
            public InputUnion u;
        }

        [StructLayout(LayoutKind.Explicit)]
        public struct InputUnion
        {
            [FieldOffset(0)]
            public MOUSEINPUT mi;
            [FieldOffset(0)]
            public KEYBDINPUT ki;
            [FieldOffset(0)]
            public HARDWAREINPUT hi;
        }

        [StructLayout(LayoutKind.Sequential)]
        public struct KEYBDINPUT
        {
            public ushort wVk;
            public ushort wScan;
            public uint dwFlags;
            public uint time;
            public UIntPtr dwExtraInfo;
        }

        [StructLayout(LayoutKind.Sequential)]
        public struct MOUSEINPUT
        {
            public int dx;
            public int dy;
            public uint mouseData;
            public uint dwFlags;
            public uint time;
            public UIntPtr dwExtraInfo;
        }

        [StructLayout(LayoutKind.Sequential)]
        public struct HARDWAREINPUT
        {
            public uint uMsg;
            public ushort wParamL;
            public ushort wParamH;
        }

        public static bool IsCtrlDown()
        {
            return (GetAsyncKeyState(VK_CONTROL) & 0x8000) != 0 ||
                   (GetAsyncKeyState(0xA2) & 0x8000) != 0 || // VK_LCONTROL
                   (GetAsyncKeyState(0xA3) & 0x8000) != 0 || // VK_RCONTROL
                   (GetKeyState(VK_CONTROL) & 0x8000) != 0;
        }

        public static bool IsAltDown()
        {
            return (GetAsyncKeyState(VK_MENU) & 0x8000) != 0 ||
                   (GetAsyncKeyState(0xA4) & 0x8000) != 0 || // VK_LMENU
                   (GetAsyncKeyState(0xA5) & 0x8000) != 0 || // VK_RMENU
                   (GetKeyState(VK_MENU) & 0x8000) != 0;
        }

        public static bool IsShiftDown()
        {
            return (GetAsyncKeyState(VK_SHIFT) & 0x8000) != 0 ||
                   (GetAsyncKeyState(0xA0) & 0x8000) != 0 || // VK_LSHIFT
                   (GetAsyncKeyState(0xA1) & 0x8000) != 0 || // VK_RSHIFT
                   (GetKeyState(VK_SHIFT) & 0x8000) != 0;
        }

        public static bool IsCapsLockOn()
        {
            return (GetKeyState(VK_CAPITAL) & 0x0001) != 0;
        }

        public static void SendUnicodeChar(char c)
        {
            INPUT[] inputs = new INPUT[2];

            inputs[0] = new INPUT();
            inputs[0].type = INPUT_KEYBOARD;
            inputs[0].u.ki.wVk = 0;
            inputs[0].u.ki.wScan = (ushort)c;
            inputs[0].u.ki.dwFlags = KEYEVENTF_UNICODE;
            inputs[0].u.ki.time = 0;
            inputs[0].u.ki.dwExtraInfo = (UIntPtr)0x51AD; // Shadin signature

            inputs[1] = new INPUT();
            inputs[1].type = INPUT_KEYBOARD;
            inputs[1].u.ki.wVk = 0;
            inputs[1].u.ki.wScan = (ushort)c;
            inputs[1].u.ki.dwFlags = KEYEVENTF_UNICODE | KEYEVENTF_KEYUP;
            inputs[1].u.ki.time = 0;
            inputs[1].u.ki.dwExtraInfo = (UIntPtr)0x51AD;

            SendInput(2, inputs, Marshal.SizeOf(typeof(INPUT)));
        }

        public static void SendBackspace(int count = 1)
        {
            if (count <= 0) return;
            INPUT[] inputs = new INPUT[count * 2];

            for (int i = 0; i < count; i++)
            {
                int idx = i * 2;
                inputs[idx] = new INPUT();
                inputs[idx].type = INPUT_KEYBOARD;
                inputs[idx].u.ki.wVk = (ushort)VK_BACK;
                inputs[idx].u.ki.wScan = 0;
                inputs[idx].u.ki.dwFlags = 0;
                inputs[idx].u.ki.dwExtraInfo = (UIntPtr)0x51AD;

                inputs[idx + 1] = new INPUT();
                inputs[idx + 1].type = INPUT_KEYBOARD;
                inputs[idx + 1].u.ki.wVk = (ushort)VK_BACK;
                inputs[idx + 1].u.ki.wScan = 0;
                inputs[idx + 1].u.ki.dwFlags = KEYEVENTF_KEYUP;
                inputs[idx + 1].u.ki.dwExtraInfo = (UIntPtr)0x51AD;
            }

            SendInput((uint)inputs.Length, inputs, Marshal.SizeOf(typeof(INPUT)));
        }

        public static void SendString(string text)
        {
            SendBackspacesAndString(0, text);
        }

        public static void SendBackspacesAndString(int backspaces, string text)
        {
            int textLen = string.IsNullOrEmpty(text) ? 0 : text.Length;
            int totalEvents = (backspaces > 0 ? backspaces * 2 : 0) + (textLen * 2);
            if (totalEvents == 0) return;

            INPUT[] inputs = new INPUT[totalEvents];
            int idx = 0;

            for (int i = 0; i < backspaces; i++)
            {
                inputs[idx] = new INPUT();
                inputs[idx].type = INPUT_KEYBOARD;
                inputs[idx].u.ki.wVk = (ushort)VK_BACK;
                inputs[idx].u.ki.wScan = 0;
                inputs[idx].u.ki.dwFlags = 0;
                inputs[idx].u.ki.dwExtraInfo = (UIntPtr)0x51AD;
                idx++;

                inputs[idx] = new INPUT();
                inputs[idx].type = INPUT_KEYBOARD;
                inputs[idx].u.ki.wVk = (ushort)VK_BACK;
                inputs[idx].u.ki.wScan = 0;
                inputs[idx].u.ki.dwFlags = KEYEVENTF_KEYUP;
                inputs[idx].u.ki.dwExtraInfo = (UIntPtr)0x51AD;
                idx++;
            }

            if (textLen > 0)
            {
                foreach (char c in text)
                {
                    inputs[idx] = new INPUT();
                    inputs[idx].type = INPUT_KEYBOARD;
                    inputs[idx].u.ki.wVk = 0;
                    inputs[idx].u.ki.wScan = (ushort)c;
                    inputs[idx].u.ki.dwFlags = KEYEVENTF_UNICODE;
                    inputs[idx].u.ki.dwExtraInfo = (UIntPtr)0x51AD;
                    idx++;

                    inputs[idx] = new INPUT();
                    inputs[idx].type = INPUT_KEYBOARD;
                    inputs[idx].u.ki.wVk = 0;
                    inputs[idx].u.ki.wScan = (ushort)c;
                    inputs[idx].u.ki.dwFlags = KEYEVENTF_UNICODE | KEYEVENTF_KEYUP;
                    inputs[idx].u.ki.dwExtraInfo = (UIntPtr)0x51AD;
                    idx++;
                }
            }

            SendInput((uint)inputs.Length, inputs, Marshal.SizeOf(typeof(INPUT)));
        }
    }
}
