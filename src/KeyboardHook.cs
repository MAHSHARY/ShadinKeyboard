using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Runtime.InteropServices;

namespace ShadinKeyboard
{
    public class KeyboardHook : IDisposable
    {
        private IntPtr hookId = IntPtr.Zero;
        private NativeInterop.HookProc hookCallback;
        private readonly LayoutEngine engine;

        private readonly Dictionary<IntPtr, LayoutMode> windowLayouts = new Dictionary<IntPtr, LayoutMode>();
        public bool TrackPerWindow { get; set; }

        public event Action<LayoutMode> ModeChanged;

        private bool passThrough = false;
        private IntPtr lastForegroundHwnd = IntPtr.Zero;

        public KeyboardHook(LayoutEngine layoutEngine)
        {
            if (layoutEngine == null) throw new ArgumentNullException("layoutEngine");
            engine = layoutEngine;
            TrackPerWindow = false;
            hookCallback = HookProcedure;
        }

        public void Install()
        {
            if (hookId != IntPtr.Zero) return;

            using (Process curProcess = Process.GetCurrentProcess())
            using (ProcessModule curModule = curProcess.MainModule)
            {
                IntPtr hModule = NativeInterop.GetModuleHandle(curModule.ModuleName);
                hookId = NativeInterop.SetWindowsHookEx(NativeInterop.WH_KEYBOARD_LL, hookCallback, hModule, 0);
            }
        }

        public void Uninstall()
        {
            if (hookId != IntPtr.Zero)
            {
                NativeInterop.UnhookWindowsHookEx(hookId);
                hookId = IntPtr.Zero;
            }
        }

        public void SwitchMode(LayoutMode newMode)
        {
            engine.CurrentMode = newMode;
            engine.ClearQueue();

            if (TrackPerWindow)
            {
                IntPtr foreground = NativeInterop.GetForegroundWindow();
                if (foreground != IntPtr.Zero)
                {
                    windowLayouts[foreground] = newMode;
                }
            }

            var handler = ModeChanged;
            if (handler != null) handler(newMode);
        }

        private IntPtr HookProcedure(int nCode, IntPtr wParam, IntPtr lParam)
        {
            if (nCode >= 0 && !passThrough)
            {
                int msg = wParam.ToInt32();
                if (msg == NativeInterop.WM_KEYDOWN || msg == NativeInterop.WM_SYSKEYDOWN)
                {
                    var hookStruct = (NativeInterop.KBDLLHOOKSTRUCT)Marshal.PtrToStructure(lParam, typeof(NativeInterop.KBDLLHOOKSTRUCT));

                    if (hookStruct.dwExtraInfo == (UIntPtr)0x51AD)
                    {
                        return NativeInterop.CallNextHookEx(hookId, nCode, wParam, lParam);
                    }

                    bool isCtrl = NativeInterop.IsCtrlDown();
                    bool isAlt = (hookStruct.flags & 0x20) != 0 || NativeInterop.IsAltDown();
                    bool isWin = NativeInterop.IsWinDown();
                    bool isShift = NativeInterop.IsShiftDown();
                    bool isCaps = NativeInterop.IsCapsLockOn();

                    // Global Hotkeys (Ctrl + Alt + Key)
                    if (isCtrl && isAlt)
                    {
                        if (hookStruct.vkCode == 66) // 'B' -> Cycle: English -> Unicode -> Classic -> Avro -> English
                        {
                            if (engine.CurrentMode == LayoutMode.English)
                                SwitchMode(LayoutMode.BijoyUnicode);
                            else if (engine.CurrentMode == LayoutMode.BijoyUnicode)
                                SwitchMode(LayoutMode.BijoyClassic);
                            else if (engine.CurrentMode == LayoutMode.BijoyClassic)
                                SwitchMode(LayoutMode.AvroPhonetic);
                            else
                                SwitchMode(LayoutMode.English);
                            return (IntPtr)1;
                        }
                        else if (hookStruct.vkCode == 65) // 'A' -> Toggle Avro / English
                        {
                            if (engine.CurrentMode == LayoutMode.AvroPhonetic)
                                SwitchMode(LayoutMode.English);
                            else
                                SwitchMode(LayoutMode.AvroPhonetic);
                            return (IntPtr)1;
                        }
                        else if (hookStruct.vkCode == 86) // 'V' -> Toggle Classic / English
                        {
                            if (engine.CurrentMode == LayoutMode.BijoyClassic)
                            {
                                SwitchMode(LayoutMode.English);
                            }
                            else
                            {
                                SwitchMode(LayoutMode.BijoyClassic);
                            }
                            return (IntPtr)1;
                        }
                        else if (hookStruct.vkCode == 69) // 'E' -> English
                        {
                            SwitchMode(LayoutMode.English);
                            return (IntPtr)1;
                        }
                        else if (hookStruct.vkCode == 32) // 'Space' -> Cycle: English -> Unicode -> Classic -> Avro -> English
                        {
                            if (engine.CurrentMode == LayoutMode.English)
                                SwitchMode(LayoutMode.BijoyUnicode);
                            else if (engine.CurrentMode == LayoutMode.BijoyUnicode)
                                SwitchMode(LayoutMode.BijoyClassic);
                            else if (engine.CurrentMode == LayoutMode.BijoyClassic)
                                SwitchMode(LayoutMode.AvroPhonetic);
                            else
                                SwitchMode(LayoutMode.English);
                            return (IntPtr)1;
                        }
                    }

                    IntPtr foreground = NativeInterop.GetForegroundWindow();
                    if (foreground != lastForegroundHwnd)
                    {
                        lastForegroundHwnd = foreground;
                        engine.ClearQueue();
                    }

                    if (TrackPerWindow)
                    {
                        LayoutMode savedMode;
                        if (foreground != IntPtr.Zero && windowLayouts.TryGetValue(foreground, out savedMode))
                        {
                            if (engine.CurrentMode != savedMode)
                            {
                                engine.CurrentMode = savedMode;
                                var handler = ModeChanged;
                                if (handler != null) handler(savedMode);
                            }
                        }
                    }

                    if (engine.CurrentMode != LayoutMode.English && !isCtrl && !isAlt && !isWin)
                    {
                        bool handled = engine.ProcessKey(hookStruct.vkCode, isShift, isCaps, (replacement, backspaces) =>
                        {
                            passThrough = true;
                            try
                            {
                                NativeInterop.SendBackspacesAndString(backspaces, replacement);
                            }
                            finally
                            {
                                passThrough = false;
                            }
                        });

                        if (handled)
                        {
                            return (IntPtr)1;
                        }
                    }
                }
            }

            return NativeInterop.CallNextHookEx(hookId, nCode, wParam, lParam);
        }

        public void Dispose()
        {
            Uninstall();
        }
    }
}
