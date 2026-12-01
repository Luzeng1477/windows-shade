using System;
using System.Collections.Generic;

namespace WindowShade
{
    // Out-of-context callbacks run on the owning dispatcher thread. Never move windows
    // inside this callback: doing so can cause nested WinEvents and feedback loops.
    internal sealed class WindowEvents : IDisposable
    {
        private readonly Native.WinEventProc _callback;
        private readonly List<IntPtr> _hooks = new List<IntPtr>();
        private readonly Action<IntPtr, uint> _changed;
        private bool _disposed;
        internal bool Available
        {
            get;
            private set;
        }

        internal WindowEvents(Action<IntPtr, uint> changed, bool includeOwnProcess)
        {
            _changed = changed;
            _callback = OnEvent;
            uint flags = includeOwnProcess ? WindowEventIds.OutOfContext : WindowEventIds.SkipOwnProcess;
            // OUTOFCONTEXT, normally SKIPOWNPROCESS.
            uint process = includeOwnProcess ? (uint)System.Diagnostics.Process.GetCurrentProcess().Id : 0u;
            uint[,] ranges =
            {
                {
                    WindowEventIds.Foreground, WindowEventIds.Foreground
                },
                {
                    WindowEventIds.MoveSizeStart, WindowEventIds.MoveSizeEnd
                },
                {
                    WindowEventIds.MinimizeStart, WindowEventIds.MinimizeEnd
                },
                {
                    WindowEventIds.Create, WindowEventIds.Reorder
                },
                {
                    WindowEventIds.LocationChange, WindowEventIds.LocationChange
                },
                {
                    WindowEventIds.Cloaked, WindowEventIds.Uncloaked
                }
            };
            Available = true;
            for (int i = 0; i < ranges.GetLength(0); i++)
            {
                var hook = Native.SetWinEventHook(ranges[i, 0], ranges[i, 1], IntPtr.Zero, _callback, process, 0, flags);
                if (hook == IntPtr.Zero)
                {
                    Available = false;
                }
                else
                {
                    _hooks.Add(hook);
                }
            }
        }

        private void OnEvent(IntPtr hook, uint kind, IntPtr window, int objectId, int childId, uint thread, uint time)
        {
            if (_disposed || window == IntPtr.Zero)
            {
                return;
            }
            if (kind >= WindowEventIds.Create && (objectId != WindowEventIds.WindowObject || childId != WindowEventIds.SelfChild))
            {
                return;
                // Window events only, not caret/accessibility children.
            }
            try
            {
                _changed(window, kind);
            }
            catch (Exception exception) { DiagnosticLog.Write("window.events.callback", exception); }
        }

        public void Dispose()
        {
            if (_disposed)
            {
                return;
            }
            _disposed = true;
            foreach (var hook in _hooks)
            {
                Native.UnhookWinEvent(hook);
            }
            _hooks.Clear();
            GC.KeepAlive(_callback);
        }
    }
}
