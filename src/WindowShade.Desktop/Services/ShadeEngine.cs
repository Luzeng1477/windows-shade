using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Diagnostics;
using System.Drawing;
using System.Linq;
using System.Windows.Threading;
using Forms = System.Windows.Forms;

namespace WindowShade
{
    internal sealed class ShadeEngine : IDisposable
    {
        private readonly ObservableCollection<RuleViewModel> _rules;
        private readonly Dictionary<IntPtr, ShadeForm> _shades = new Dictionary<IntPtr, ShadeForm>();
        private readonly Dictionary<IntPtr, RuleViewModel> _bindings = new Dictionary<IntPtr, RuleViewModel>();
        private readonly Dictionary<IntPtr, TargetPermission> _permissions = new Dictionary<IntPtr, TargetPermission>();
        private readonly Dictionary<IntPtr, string> _targetIssues = new Dictionary<IntPtr, string>();
        internal string AccessNotice;
        internal int AttentionCount;
        private readonly HashSet<IntPtr> _dirty = new HashSet<IntPtr>();
        private readonly DispatcherTimer _timer;
        private readonly DispatcherTimer _frameTimer;
        private readonly DispatcherTimer _discoveryTimer;
        private readonly WindowEvents _events;
        private readonly Func<List<WindowInfo>> _discover;
        private readonly Func<IntPtr> _foreground;
        private List<WindowInfo> _candidates = new List<WindowInfo>();
        private bool _disposed;
        private bool _updating;
        private bool _updateAll;
        private readonly Stopwatch _lastFrame = Stopwatch.StartNew();
        private DispatcherOperation _pendingFrame;
        internal int DiscoveryCount
        {
            get;
            private set;
        }

        internal int EventBatchCount
        {
            get;
            private set;
        }

        internal bool EventHooksAvailable
        {
            get
            {
                return _events.Available;
            }
        }

        internal Rectangle OverlayBounds(IntPtr target)
        {
            ShadeForm shade;
            return _shades.TryGetValue(target, out shade) && shade.Visible ? shade.Bounds : Rectangle.Empty;
        }

        internal IntPtr OverlayHandle(IntPtr target)
        {
            ShadeForm shade;
            return _shades.TryGetValue(target, out shade) ? shade.Handle : IntPtr.Zero;
        }

        internal bool Paused;
        internal string EditingRule;
        internal int ActiveCount;
        internal string LastError;
        private IntPtr _peekTarget;
        internal bool IsPeeking
        {
            get
            {
                return _peekTarget != IntPtr.Zero;
            }
        }

        internal RuleViewModel RuleFor(IntPtr target)
        {
            RuleViewModel rule;
            return _bindings.TryGetValue(target, out rule) ? rule : null;
        }

        internal IntPtr PointerTarget()
        {
            Native.POINT point;
            if (!Native.GetCursorPos(out point))
            {
                return IntPtr.Zero;
            }
            var h = Native.GetAncestor(Native.WindowFromPoint(point), NativeWindowOptions.RootAncestor);
            foreach (var shade in _shades.Values)
            {
                if (shade.IsHandleCreated && shade.Handle == h)
                {
                    return shade.Target;
                }
            }
            return h;
        }

        internal void SetPeek(IntPtr target)
        {
            _peekTarget = target;
            Tick();
        }

        internal ShadeEngine(ObservableCollection<RuleViewModel> rules) : this(rules, delegate
        {
            return Native.Windows(false);
        }, false)
        {
        }
        // The alternate source is for isolated integration checks using only test windows.
        internal ShadeEngine(ObservableCollection<RuleViewModel> rules, Func<List<WindowInfo>> discover, bool includeOwnEvents, Func<IntPtr> foreground = null)
        {
            _rules = rules;
            _discover = discover;
            _foreground = foreground ?? Native.GetForegroundWindow;
            _frameTimer = new DispatcherTimer(DispatcherPriority.Render)
            {
                Interval = AppTimings.Milliseconds(AppTimings.FrameMilliseconds)
            };
            _frameTimer.Tick += delegate
            {
                _frameTimer.Stop();
                if (_disposed)
                {
                    return;
                }
                EventBatchCount++;
                Flush();
            };
            _discoveryTimer = new DispatcherTimer(DispatcherPriority.Background)
            {
                Interval = AppTimings.Milliseconds(AppTimings.CachedWindowCheckMilliseconds)
            };
            _discoveryTimer.Tick += delegate
            {
                _discoveryTimer.Stop();
                Rescan();
            };
            _events = new WindowEvents(OnWindowEvent, includeOwnEvents);
            // Some applications change styles/Z order without emitting useful WinEvents.
            // Verify cached targets at 4 Hz; expensive discovery remains at 1.5 seconds.
            _timer = new DispatcherTimer(DispatcherPriority.Background)
            {
                Interval = TimeSpan.FromMilliseconds(_events.Available ? AppTimings.CachedWindowCheckMilliseconds : AppTimings.FallbackFollowMilliseconds)
            };
            _timer.Tick += delegate
            {
                if (Paused || rules.Count == 0)
                {
                    return;
                }
                if ((DateTime.UtcNow - _lastFallbackDiscovery).TotalMilliseconds >= AppTimings.WindowDiscoveryMilliseconds)
                {
                    Rescan();
                }
                else
                {
                    Tick();
                }
            };
            _timer.Start();
            Rescan();
        }

        private DateTime _lastFallbackDiscovery = DateTime.MinValue;
        private void OnWindowEvent(IntPtr target, uint kind)
        {
            if (_disposed || Paused || _rules.Count == 0)
            {
                return;
            }
            if (_shades.Values.Any(s => s.IsHandleCreated && s.Handle == target))
            {
                return;
            }
            if (kind == WindowEventIds.Foreground || kind == WindowEventIds.Reorder)
            {
                _updateAll = true;
                QueueFrame();
            }
            if (_bindings.ContainsKey(target))
            {
                _dirty.Add(target);
                QueueFrame();
                if (kind == WindowEventIds.Destroy || kind == WindowEventIds.Hide || kind == WindowEventIds.Cloaked)
                {
                    ShadeForm shade;
                    if (_shades.TryGetValue(target, out shade))
                    {
                        shade.Hide();
                    }
                }
            }
            // Discovery is debounced independently: moving a window never scans processes.
            if (kind == WindowEventIds.Create || kind == WindowEventIds.Destroy || kind == WindowEventIds.Show || kind == WindowEventIds.Uncloaked)
            {
                if (!_discoveryTimer.IsEnabled)
                {
                    _discoveryTimer.Start();
                }
            }
        }

        private void QueueFrame()
        {
            if (_frameTimer.IsEnabled || _pendingFrame != null)
            {
                return;
            }
            double delay = AppTimings.FrameMilliseconds - _lastFrame.Elapsed.TotalMilliseconds;
            if (delay <= 0)
            {
                _pendingFrame = _frameTimer.Dispatcher.BeginInvoke(DispatcherPriority.Render, new Action(delegate
                {
                    _pendingFrame = null;
                    if (_disposed)
                    {
                        return;
                    }
                    EventBatchCount++;
                    Flush();
                }));
            }
            else
            {
                _frameTimer.Interval = TimeSpan.FromMilliseconds(Math.Max(1, delay));
                _frameTimer.Start();
            }
        }

        internal void Rescan()
        {
            if (_disposed)
            {
                return;
            }
            try
            {
                _candidates = _rules.Count == 0 ? new List<WindowInfo>() : _discover();
                DiscoveryCount++;
                _lastFallbackDiscovery = DateTime.UtcNow;
                Tick();
            }
            catch (Exception ex)
            {
                Fail(ex);
            }
        }

        internal IntPtr TargetFor(RuleViewModel rule)
        {
            var found = _candidates.Where(rule.Matches).OrderByDescending(w => w.Handle == rule.PreferredHandle).ThenByDescending(w => w.Area).FirstOrDefault();
            return found == null ? IntPtr.Zero : found.Handle;
        }

        internal bool IsForegroundRule(RuleViewModel rule)
        {
            return ForegroundRule() == rule;
        }

        private RuleViewModel ForegroundRule()
        {
            var foreground = _foreground();
            var visited = new HashSet<IntPtr>();
            while (foreground != IntPtr.Zero && visited.Add(foreground))
            {
                var rule = RuleFor(foreground);
                if (rule != null)
                {
                    return rule;
                }
                foreground = Native.GetWindow(foreground, NativeWindowOptions.OwnerWindow);
            }
            return null;
        }

        internal int OverlayDarkness(IntPtr target)
        {
            ShadeForm shade;
            return _shades.TryGetValue(target, out shade) && shade.Visible
                ? (int)Math.Round(shade.Opacity * WindowGeometry.PercentScale) : 0;
        }

        internal void Tick()
        {
            if (_disposed)
            {
                return;
            }
            try
            {
                _bindings.Clear();
                _permissions.Clear();
                foreach (var rule in _rules)
                {
                    var matches = _candidates.Where(rule.Matches).OrderByDescending(w => w.Handle == rule.PreferredHandle).ThenByDescending(w => w.Area);
                    foreach (var target in (rule.AllWindows ? (IEnumerable<WindowInfo>)matches : matches.Take(1)))
                    {
                        if (Native.IsWindow(target.Handle) && !_bindings.ContainsKey(target.Handle))
                        {
                            _bindings.Add(target.Handle, rule);
                            if (!target.Permission.HasValue)
                            {
                                target.Permission = PermissionDiagnostics.Inspect(target.ProcessId);
                            }

                            _permissions[target.Handle] = target.Permission.Value;
                        }
                    }
                }
                foreach (var h in _shades.Keys.ToList())
                {
                    if (!_bindings.ContainsKey(h) || !Native.IsWindow(h))
                    {
                        _shades[h].Dispose();
                        _shades.Remove(h);
                    }
                }
                foreach (var h in _targetIssues.Keys.ToList())
                {
                    if (!_bindings.ContainsKey(h))
                    {
                        _targetIssues.Remove(h);
                    }
                }
                _updateAll = true;
                Flush();
            }
            catch (Exception ex)
            {
                Fail(ex);
            }
        }

        private void Flush()
        {
            if (_disposed || _updating)
            {
                return;
            }
            _updating = true;
            try
            {
                // Snapshot before touching native windows; queued callbacks may be reentrant.
                var targets = _updateAll ? _bindings.Keys.ToArray() : _dirty.ToArray();
                _updateAll = false;
                _dirty.Clear();
                var foregroundRule = ForegroundRule();
                foreach (var target in targets)
                {
                    RuleViewModel rule;
                    if (!_bindings.TryGetValue(target, out rule))
                    {
                        continue;
                    }
                    ShadeForm shade;
                    int darkness = rule.EffectiveDarkness(rule == foregroundRule);
                    bool enabled = !Paused && rule.Enabled && darkness > 0 && EditingRule != rule.Id && target != _peekTarget && Native.Usable(target);
                    _targetIssues.Remove(target);
                    TargetPermission permission = _permissions[target];
                    if (enabled && permission == TargetPermission.Higher)
                    {
                        _targetIssues[target] = PermissionDiagnostics.Guidance(permission);
                        enabled = false;
                    }
                    if (!_shades.TryGetValue(target, out shade))
                    {
                        if (!enabled)
                        {
                            continue;
                        }
                        shade = new ShadeForm(target, rule.Id);
                        _shades.Add(target, shade);
                    }
                    if (enabled)
                    {
                        shade.Follow(rule, darkness);
                        if (shade.PositionError != 0)
                        {
                            _targetIssues[target] = PermissionDiagnostics.PositionFailure(shade.PositionError);
                        }
                        else if (permission == TargetPermission.AccessDenied)
                        {
                            _targetIssues[target] = PermissionDiagnostics.Guidance(permission);
                        }
                    }
                    else
                    {
                        shade.Hide();
                    }
                }
                ActiveCount = 0;
                AttentionCount = 0;
                AccessNotice = null;
                foreach (var rule in _rules)
                {
                    int count = _bindings.Count(pair => pair.Value == rule && _shades.ContainsKey(pair.Key) && _shades[pair.Key].Visible && !_targetIssues.ContainsKey(pair.Key));
                    ActiveCount += count;
                    var issue = _bindings.Where(pair => pair.Value == rule && _targetIssues.ContainsKey(pair.Key)).Select(pair => _targetIssues[pair.Key]).FirstOrDefault();
                    int darkness = rule.EffectiveDarkness(rule == foregroundRule);
                    bool attention = !Paused && rule.Enabled && darkness > 0 && EditingRule != rule.Id && issue != null;
                    if (attention)
                    {
                        AttentionCount++;
                        if (AccessNotice == null)
                        {
                            AccessNotice = rule.DisplayName + "：" + issue;
                        }
                    }
                    string mode = rule.AutoDimming?.Enabled == true ? (rule == foregroundRule ? "正在使用" : "后台") + " · " : "";
                    rule.Info = Paused ? "已全部暂停" : !rule.Enabled ? "规则已停用" : RuleFor(_peekTarget) == rule ? "临时看清 · 松键恢复" : attention ? "遮罩未确认 · 请查看底部提示" : !_bindings.Any(pair => pair.Value == rule && Native.Usable(pair.Key)) ? "等待窗口 / 窗口已最小化" : mode + "暗度 " + darkness + "%" + (darkness == 0 ? " · 无遮罩" : " · 跟随 " + count + " 个窗口");
                }
                LastError = null;
            }
            catch (Exception ex)
            {
                Fail(ex);
            }
            finally
            {
                _lastFrame.Restart();
                _updating = false;
                if (_dirty.Count > 0 || _updateAll)
                {
                    QueueFrame();
                }
            }
        }

        private void Fail(Exception ex)
        {
            DiagnosticLog.Write("window.follow", ex);
            LastError = "窗口跟随异常：" + ex.GetType().Name;
            HideAll();
        }

        internal void HideAll()
        {
            _peekTarget = IntPtr.Zero;
            _frameTimer.Stop();
            if (_pendingFrame != null)
            {
                _pendingFrame.Abort();
                _pendingFrame = null;
            }
            _dirty.Clear();
            _updateAll = false;
            foreach (var shade in _shades.Values)
            {
                shade.Hide();
            }
            ActiveCount = 0;
            AccessNotice = null;
            AttentionCount = 0;
            if (Paused)
            {
                foreach (var rule in _rules)
                {
                    rule.Info = "已全部暂停";
                }
            }
        }

        public void Dispose()
        {
            if (_disposed)
            {
                return;
            }
            _disposed = true;
            _events.Dispose();
            _timer.Stop();
            HideAll();
            _discoveryTimer.Stop();
            foreach (var shade in _shades.Values)
            {
                shade.Dispose();
            }
            _shades.Clear();
            _bindings.Clear();
            _dirty.Clear();
        }
    }
}
