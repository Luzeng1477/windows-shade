using System;
using System.Collections.Generic;
using System.Windows.Threading;

namespace WindowShade
{
    internal sealed class QuickControls : IDisposable
    {
        private readonly IntPtr _window;
        private readonly ShadeEngine _engine;
        private readonly ShortcutEnvironment _platform;
        private readonly Action _pause;
        private readonly Action _panel;
        private readonly Action _changed;
        private readonly Action<string> _feedback;
        private readonly DispatcherTimer _releaseTimer;
        private readonly HashSet<int> _registered = new HashSet<int>();
        private IntPtr _peekWindow;
        private IntPtr _initialForeground;
        private bool _disposed;
        internal ShortcutOptions Options
        {
            get;
            private set;
        }

        internal readonly List<string> Status = new List<string>();
        internal QuickControls(IntPtr window, ShadeEngine engine, Action pause, Action panel, Action changed, Action<string> feedback, ShortcutEnvironment platform)
        {
            _window = window;
            _engine = engine;
            _pause = pause;
            _panel = panel;
            _changed = changed;
            _feedback = feedback;
            _platform = platform ?? new ShortcutEnvironment
            {
                Target = engine.PointerTarget
            };
            _releaseTimer = new DispatcherTimer
            {
                Interval = AppTimings.Milliseconds(AppTimings.KeyReleaseMilliseconds)
            };
            _releaseTimer.Tick += delegate
            {
                PollRelease();
            };
        }

        internal List<string> Apply(ShortcutOptions options)
        {
            var validation = options.Validate();
            if (validation != null)
            {
                throw new ArgumentException(validation);
            }
            Suspend();
            Options = options.Copy();
            Status.Clear();
            var errors = new List<string>();
            for (int i = 0; i < Options.Bindings.Length; i++)
            {
                var b = Options.Bindings[i];
                if (!b.Enabled)
                {
                    Status.Add("已禁用");
                    continue;
                }
                if (_platform.Register(_window, NativeWindowOptions.FirstHotkeyId + i, b.Modifiers | NativeWindowOptions.NoRepeat, (uint)b.Key))
                {
                    _registered.Add(NativeWindowOptions.FirstHotkeyId + i);
                    Status.Add("可用");
                }
                else
                {
                    Status.Add("被占用或系统不允许");
                    errors.Add(ShortcutOptions.Names[i] + "：" + b.Text + "（注册失败）");
                }
            }
            return errors;
        }

        internal void Suspend()
        {
            EndPeek();
            foreach (var id in _registered)
            {
                _platform.Unregister(_window, id);
            }
            _registered.Clear();
        }

        internal bool Handle(int message, IntPtr w)
        {
            if (message == WindowMessages.SessionChange || message == WindowMessages.PowerBroadcast)
            {
                EndPeek();
                return false;
            }
            if (message != WindowMessages.Hotkey || _disposed || !_registered.Contains(w.ToInt32()))
            {
                return false;
            }
            ShortcutAction action = (ShortcutAction)(w.ToInt32() - NativeWindowOptions.FirstHotkeyId);
            if (action == ShortcutAction.Pause)
            {
                EndPeek();
                _pause();
            }
            else if (action == ShortcutAction.Panel)
            {
                EndPeek();
                _panel();
            }
            else if (action == ShortcutAction.Peek)
            {
                BeginPeek();
            }
            else
            {
                Adjust(action == ShortcutAction.Lighter ? -Options.Step : Options.Step);
            }
            return true;
        }

        private bool Held(HotkeyBinding b)
        {
            return _platform.Down(b.Key) && ((b.Modifiers & ModifierMasks.Control) == 0 || _platform.Down(VirtualKeys.Control)) && ((b.Modifiers & ModifierMasks.Alt) == 0 || _platform.Down(VirtualKeys.Alt)) && ((b.Modifiers & ModifierMasks.Shift) == 0 || _platform.Down(VirtualKeys.Shift)) && ((b.Modifiers & ModifierMasks.Windows) == 0 || _platform.Down(VirtualKeys.LeftWindows) || _platform.Down(VirtualKeys.RightWindows));
        }

        private bool Eligible(IntPtr target)
        {
            var rule = _engine.RuleFor(target);
            return !_engine.Paused && rule != null && rule.Enabled && _engine.EditingRule != rule.Id && Native.Usable(target);
        }

        private void BeginPeek()
        {
            if (_peekWindow != IntPtr.Zero || !Held(Options.Peek))
            {
                return;
            }
            var target = _platform.Target();
            if (!Eligible(target))
            {
                _feedback("请将鼠标移到已启用遮罩的窗口");
                return;
            }
            _peekWindow = target;
            _initialForeground = _platform.Foreground();
            _engine.SetPeek(target);
            _releaseTimer.Start();
            _feedback("临时看清 · 松键恢复");
        }

        internal void PollRelease()
        {
            if (_peekWindow == IntPtr.Zero)
            {
                return;
            }
            if (!Held(Options.Peek) || _platform.Foreground() != _initialForeground || !Eligible(_peekWindow) || !_engine.IsPeeking)
            {
                EndPeek();
            }
        }

        internal void EndPeek()
        {
            _releaseTimer.Stop();
            _peekWindow = IntPtr.Zero;
            if (_engine.IsPeeking)
            {
                _engine.SetPeek(IntPtr.Zero);
            }
        }

        private void Adjust(int amount)
        {
            var target = _platform.Target();
            if (!Eligible(target))
            {
                _feedback("请将鼠标移到已启用遮罩的窗口");
                return;
            }
            EndPeek();
            var rule = _engine.RuleFor(target);
            bool foreground = _engine.IsForegroundRule(rule);
            int darkness = rule.AdjustDarkness(foreground, amount);
            _engine.Tick();
            _changed();
            string mode = rule.AutoDimming?.Enabled == true ? (foreground ? "正在使用" : "后台") + " · " : "";
            _feedback(rule.Name + " · " + mode + "暗度 " + darkness + "%");
        }

        public void Dispose()
        {
            if (_disposed)
            {
                return;
            }
            Suspend();
            _disposed = true;
        }
    }
}
