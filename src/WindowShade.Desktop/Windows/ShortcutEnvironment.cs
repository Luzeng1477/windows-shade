using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows.Threading;

namespace WindowShade
{
    internal class ShortcutEnvironment
    {
        internal Func<IntPtr, int, uint, uint, bool> Register = Native.RegisterHotKey;
        internal Action<IntPtr, int> Unregister = delegate (IntPtr h, int id)
        {
            Native.UnregisterHotKey(h, id);
        };
        internal Func<int, bool> Down = delegate (int key)
        {
            return (Native.GetAsyncKeyState(key) & NativeWindowOptions.KeyDownMask) != 0;
        };
        internal Func<IntPtr> Foreground = Native.GetForegroundWindow;
        internal Func<IntPtr> Target;
    }
}
