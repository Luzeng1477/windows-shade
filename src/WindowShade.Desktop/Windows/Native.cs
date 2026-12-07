using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.Runtime.InteropServices;
using System.Text;

namespace WindowShade
{
    internal static class Native
    {
        internal delegate bool EnumProc(IntPtr handle, IntPtr param);
        internal delegate void WinEventProc(IntPtr hook, uint eventType, IntPtr window, int objectId, int childId, uint thread, uint time);
        [DllImport("user32.dll", SetLastError = true)] internal static extern IntPtr SetWinEventHook(uint first, uint last, IntPtr module, WinEventProc callback, uint process, uint thread, uint flags);
        [DllImport("user32.dll")] internal static extern bool UnhookWinEvent(IntPtr hook);
        [StructLayout(LayoutKind.Sequential)]
        internal struct RECT
        {
            public int Left;
            public int Top;
            public int Right;
            public int Bottom;
            public Rectangle ToRectangle()
            {
                return Rectangle.FromLTRB(Left, Top, Right, Bottom);
            }
        }

        [StructLayout(LayoutKind.Sequential)]
        internal struct POINT
        {
            public int X;
            public int Y;
        }

        [DllImport("user32.dll")] internal static extern bool EnumWindows(EnumProc callback, IntPtr param);
        [DllImport("user32.dll")] internal static extern bool IsWindow(IntPtr h);
        [DllImport("user32.dll")] internal static extern bool IsWindowVisible(IntPtr h);
        [DllImport("user32.dll")] internal static extern bool IsIconic(IntPtr h);
        [DllImport("user32.dll")] internal static extern bool ShowWindow(IntPtr h, int command);
        [DllImport("user32.dll")] internal static extern bool GetWindowRect(IntPtr h, out RECT rect);
        [DllImport("user32.dll")] internal static extern bool GetClientRect(IntPtr h, out RECT rect);
        [DllImport("user32.dll")] internal static extern bool ClientToScreen(IntPtr h, ref POINT point);
        [DllImport("user32.dll", CharSet = CharSet.Unicode)] internal static extern int GetWindowText(IntPtr h, StringBuilder text, int size);
        [DllImport("user32.dll", CharSet = CharSet.Unicode)] internal static extern int GetClassName(IntPtr h, StringBuilder text, int size);
        [DllImport("user32.dll")] internal static extern uint GetWindowThreadProcessId(IntPtr h, out uint processId);
        [DllImport("user32.dll", EntryPoint = "GetWindowLongPtrW")] internal static extern IntPtr GetWindowLongPtr(IntPtr h, int index);
        [DllImport("user32.dll")] internal static extern IntPtr GetWindow(IntPtr h, uint command);
        [DllImport("user32.dll", SetLastError = true)] internal static extern bool SetWindowPos(IntPtr h, IntPtr after, int x, int y, int width, int height, uint flags);
        [DllImport("user32.dll")] internal static extern IntPtr GetForegroundWindow();
        [DllImport("user32.dll")] internal static extern bool SetForegroundWindow(IntPtr h);
        [DllImport("user32.dll")] internal static extern bool RegisterHotKey(IntPtr h, int id, uint modifiers, uint key);
        [DllImport("user32.dll")] internal static extern bool UnregisterHotKey(IntPtr h, int id);
        [DllImport("user32.dll")] internal static extern short GetAsyncKeyState(int key);
        [DllImport("user32.dll")] internal static extern bool GetCursorPos(out POINT point);
        [DllImport("user32.dll")] internal static extern IntPtr WindowFromPoint(POINT point);
        [DllImport("user32.dll")] internal static extern IntPtr GetAncestor(IntPtr window, uint flags);
        [DllImport("wtsapi32.dll", SetLastError = true)] internal static extern bool WTSRegisterSessionNotification(IntPtr window, uint flags);
        [DllImport("wtsapi32.dll")] internal static extern bool WTSUnRegisterSessionNotification(IntPtr window);
        [DllImport("dwmapi.dll")] internal static extern int DwmGetWindowAttribute(IntPtr h, int attribute, out RECT value, int size);
        [DllImport("dwmapi.dll")] internal static extern int DwmGetWindowAttribute(IntPtr h, int attribute, out int value, int size);
        internal const int ExStyle = NativeWindowOptions.ExtendedStyleIndex;
        internal const long Topmost = NativeWindowOptions.TopmostStyle;
        internal const long ToolWindow = NativeWindowStyles.ToolWindow;
        internal const uint NoActivate = NativeWindowOptions.NoActivate;
        internal const uint NoOwnerZOrder = NativeWindowOptions.NoOwnerZOrder;
        internal const uint NoSendChanging = NativeWindowOptions.NoSendChanging;
        internal static string Title(IntPtr h)
        {
            var s = new StringBuilder(WindowGeometry.TitleBufferCharacters);
            GetWindowText(h, s, s.Capacity);
            return s.ToString();
        }

        internal static string ClassName(IntPtr h)
        {
            var s = new StringBuilder(WindowGeometry.ClassBufferCharacters);
            GetClassName(h, s, s.Capacity);
            return s.ToString();
        }

        internal static bool Usable(IntPtr h)
        {
            int cloaked = 0;
            return IsWindow(h) && IsWindowVisible(h) && !IsIconic(h) && (DwmGetWindowAttribute(h, NativeWindowOptions.DwmCloaked, out cloaked, NativeWindowOptions.NativeBooleanBytes) != 0 || cloaked == 0);
        }

        internal static Rectangle Bounds(IntPtr h, bool client)
        {
            RECT r;
            if (client)
            {
                if (!GetClientRect(h, out r))
                {
                    return Rectangle.Empty;
                }
                var p = new POINT();
                if (!ClientToScreen(h, ref p))
                {
                    return Rectangle.Empty;
                }
                return new Rectangle(p.X, p.Y, r.Right - r.Left, r.Bottom - r.Top);
            }
            if (DwmGetWindowAttribute(h, NativeWindowOptions.DwmExtendedFrameBounds, out r, Marshal.SizeOf(typeof(RECT))) == 0)
            {
                return r.ToRectangle();
            }
            return GetWindowRect(h, out r) ? r.ToRectangle() : Rectangle.Empty;
        }

        internal static List<WindowInfo> Windows(bool includeSelf)
        {
            var result = new List<WindowInfo>();
            int self = Process.GetCurrentProcess().Id;
            EnumWindows(delegate (IntPtr h, IntPtr ignored)
            {
                try
                {
                    uint pid;
                    GetWindowThreadProcessId(h, out pid);
                    if (!IsWindowVisible(h) || (!includeSelf && pid == self))
                    {
                        return true;
                    }
                    var rect = Bounds(h, false);
                    if (rect.Width < WindowGeometry.MinimumCandidateWidth || rect.Height < WindowGeometry.MinimumCandidateHeight || (GetWindowLongPtr(h, ExStyle).ToInt64() & ToolWindow) != 0)
                    {
                        return true;
                    }
                    string title = Title(h);
                    if (String.IsNullOrWhiteSpace(title))
                    {
                        return true;
                    }
                    using (var p = Process.GetProcessById((int)pid))
                    {
                        string path = "";
                        try
                        {
                            path = p.MainModule.FileName;
                        }
                        catch
                        {
                        }
                        result.Add(new WindowInfo
                        {
                            Handle = h,
                            ProcessId = (int)pid,
                            ProcessName = p.ProcessName,
                            Path = path,
                            Title = title,
                            ClassName = ClassName(h),
                            Area = (long)rect.Width * rect.Height
                        });
                    }
                }
                catch
                {
                }
                return true;
            }, IntPtr.Zero);
            return result;
        }
    }
}
