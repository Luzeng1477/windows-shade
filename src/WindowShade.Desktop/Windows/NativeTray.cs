using System;
using System.Drawing;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Interop;
using System.Windows.Threading;

namespace WindowShade
{
    // A separate, permanently alive native receiver; never tied to main-window visibility.
    internal sealed class NativeTray : IDisposable
    {
        [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
        internal struct IconData
        {
            internal uint Size;
            internal IntPtr Window;
            internal uint Id;
            internal uint Flags;
            internal uint Callback;
            internal IntPtr Icon;
            [MarshalAs(UnmanagedType.ByValTStr, SizeConst = TrayOptions.TipCapacity)] internal string Tip;
            internal uint State;
            internal uint StateMask;
            [MarshalAs(UnmanagedType.ByValTStr, SizeConst = TrayOptions.InfoCapacity)] internal string Info;
            internal uint TimeoutOrVersion;
            [MarshalAs(UnmanagedType.ByValTStr, SizeConst = TrayOptions.InfoTitleCapacity)] internal string InfoTitle;
            internal uint InfoFlags;
            internal Guid Guid;
            internal IntPtr BalloonIcon;
        }

        [StructLayout(LayoutKind.Sequential)]
        internal struct IconIdentifier
        {
            internal uint Size;
            internal IntPtr Window;
            internal uint Id;
            internal Guid Guid;
        }

        [DllImport("shell32.dll", CharSet = CharSet.Unicode, EntryPoint = "Shell_NotifyIconW", SetLastError = true)] private static extern bool Notify(uint command, ref IconData data);
        [DllImport("shell32.dll")] private static extern int Shell_NotifyIconGetRect(ref IconIdentifier icon, out Native.RECT rectangle);
        [DllImport("user32.dll", CharSet = CharSet.Unicode)] private static extern uint RegisterWindowMessage(string text);
        private const int CallbackMessage = WindowMessages.TrayCallback;
        private readonly HwndSource _receiver;
        private readonly Icon _icon;
        private readonly DispatcherTimer _retry;
        private ContextMenu _menu;
        internal Func<ContextMenu> MenuFactory
        {
            get; set;
        }
        private readonly Action _open;
        private readonly Guid _identity;
        private readonly uint _taskbarCreated;
        private bool _disposed;
        private bool _registered;
        private string _text = "窗影 · Window Shade";
        internal bool IsRegistered
        {
            get
            {
                return _registered;
            }
        }

        internal bool ShellContainsIcon()
        {
            var id = new IconIdentifier
            {
                Size = (uint)Marshal.SizeOf(typeof(IconIdentifier)),
                Window = _receiver.Handle,
                Id = TrayOptions.IconId,
                Guid = _identity
            };
            Native.RECT rect;
            return Shell_NotifyIconGetRect(ref id, out rect) == 0;
        }

        internal NativeTray(Icon source, Action open, Action toggle, Action exit) : this(source, open, toggle, exit, ApplicationIdentity.TrayId)
        {
        }

        internal NativeTray(Icon source, Action open, Action toggle, Action exit, Guid identity)
        {
            _identity = identity;
            _open = open;
            _icon = (Icon)source.Clone();
            var parameters = new HwndSourceParameters("WindowShade.NotificationReceiver")
            {
                Width = 0,
                Height = 0,
                WindowStyle = NativeWindowStyles.Popup,
                ExtendedWindowStyle = NativeWindowStyles.ToolWindow,
                ParentWindow = IntPtr.Zero
            };
            _receiver = new HwndSource(parameters);
            _receiver.AddHook(Message);
            _taskbarCreated = RegisterWindowMessage("TaskbarCreated");
            _menu = new ContextMenu();
            var showItem = new MenuItem
            {
                Header = "打开窗影"
            };
            showItem.Click += delegate
            {
                open();
            };
            _menu.Items.Add(showItem);
            var pauseItem = new MenuItem
            {
                Header = "暂停 / 恢复全部遮罩"
            };
            pauseItem.Click += delegate
            {
                toggle();
            };
            _menu.Items.Add(pauseItem);
            _menu.Items.Add(new Separator());
            var quitItem = new MenuItem
            {
                Header = "退出窗影（移除全部遮罩）"
            };
            quitItem.Click += delegate
            {
                exit();
            };
            _menu.Items.Add(quitItem);
            EnsurePresent();
            _retry = new DispatcherTimer
            {
                Interval = TimeSpan.FromSeconds(AppTimings.TrayRetrySeconds)
            };
            _retry.Tick += delegate
            {
                EnsurePresent();
            };
            _retry.Start();
        }

        private IconData Data()
        {
            return new IconData
            {
                Size = (uint)Marshal.SizeOf(typeof(IconData)),
                Window = _receiver.Handle,
                Id = TrayOptions.IconId,
                Flags = TrayOptions.MessageFlag | TrayOptions.IconFlag | TrayOptions.TipFlag | TrayOptions.GuidFlag | TrayOptions.ShowTipFlag,
                Callback = CallbackMessage,
                Icon = _icon.Handle,
                Tip = _text,
                Info = "",
                InfoTitle = "",
                Guid = _identity
            };
        }

        internal bool EnsurePresent()
        {
            if (_disposed)
            {
                return false;
            }
            var data = Data();
            if (Notify(TrayOptions.Modify, ref data))
            {
                _registered = true;
                return true;
            }
            _registered = Notify(TrayOptions.Add, ref data);
            if (_registered)
            {
                data.TimeoutOrVersion = TrayOptions.Version4;
                Notify(TrayOptions.SetVersion, ref data);
            }
            return _registered;
        }

        internal static bool IsOpenNotification(int notification)
        {
            return notification == WindowMessages.NotificationSelect || notification == WindowMessages.NotificationKeySelect || notification == WindowMessages.LeftButtonUp;
        }

        internal string Text
        {
            get
            {
                return _text;
            }
            set
            {
                if (_text == value)
                {
                    return;
                }
                _text = String.IsNullOrEmpty(value) ? "窗影" : value.Substring(0, Math.Min(TrayOptions.TipCapacity - 1, value.Length));
                if (_registered)
                {
                    var data = Data();
                    _registered = Notify(TrayOptions.Modify, ref data);
                }
            }
        }

        internal void ShowBalloonTip(int timeout, string title, string body)
        {
            if (!EnsurePresent())
            {
                return;
            }
            var data = Data();
            data.Flags |= TrayOptions.InfoFlag;
            data.InfoTitle = title;
            data.Info = body;
            data.InfoFlags = TrayOptions.InformationIcon;
            data.TimeoutOrVersion = (uint)timeout;
            Notify(TrayOptions.Modify, ref data);
        }

        private IntPtr Message(IntPtr h, int message, IntPtr w, IntPtr l, ref bool handled)
        {
            if (_disposed)
            {
                return IntPtr.Zero;
            }
            if ((uint)message == _taskbarCreated)
            {
                _registered = false;
                _receiver.Dispatcher.BeginInvoke(new Action(delegate
                {
                    EnsurePresent();
                }));
            }
            if (message == CallbackMessage)
            {
                int notification = (int)(l.ToInt64() & WindowMessages.LowWordMask);
                if (IsOpenNotification(notification))
                {
                    _receiver.Dispatcher.BeginInvoke(new Action(delegate
                    {
                        _open();
                    }));
                }
                else if (notification == WindowMessages.ContextMenu || notification == WindowMessages.RightButtonUp)
                {
                    _receiver.Dispatcher.BeginInvoke(new Action(delegate
                    {
                        if (!_disposed)
                        {
                            PrepareMenu();
                            Native.SetForegroundWindow(_receiver.Handle);
                            _menu.Placement = PlacementMode.MousePoint;
                            _menu.IsOpen = true;
                        }
                    }));
                }
                handled = true;
            }
            return IntPtr.Zero;
        }

        internal ContextMenu PrepareMenu()
        {
            if (MenuFactory != null)
            {
                _menu.IsOpen = false;
                _menu = MenuFactory();
            }
            return _menu;
        }

        public void Dispose()
        {
            if (_disposed)
            {
                return;
            }
            _disposed = true;
            _retry.Stop();
            _menu.IsOpen = false;
            MenuFactory = null;
            var data = Data();
            Notify(TrayOptions.Delete, ref data);
            _registered = false;
            _receiver.RemoveHook(Message);
            _receiver.Dispose();
            _icon.Dispose();
        }
    }
}
