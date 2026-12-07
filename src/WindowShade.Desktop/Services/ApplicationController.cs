using System;
using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Diagnostics;
using System.Drawing;
using System.Linq;
using System.Reflection;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Interop;
using System.Windows.Threading;

namespace WindowShade
{
    internal sealed class ApplicationController : IDisposable
    {
        private readonly System.Windows.Application _app;
        private readonly Window _window;
        private readonly ObservableCollection<RuleViewModel> _rules;
        private readonly ISettingsStore _store;
        private readonly MainWindowControls _controls;
        private readonly ShadeEngine _engine;
        private readonly NativeTray _tray;
        private readonly DispatcherTimer _saveTimer;
        private readonly DispatcherTimer _statusTimer;
        private QuickControls _quick;
        private readonly QuickFeedback _feedback = new QuickFeedback();
        private ShortcutOptions _shortcuts;
        private bool _sessionRegistered;
        private bool _disposed;
        private HwndSource _source;
        private bool _updating;
        private bool _exiting;
        private bool _balloonShown;
        private IntPtr _hwnd;
        private readonly string _defaultNotice;
        private readonly System.Windows.Media.Brush _defaultNoticeBrush;
        private string _generalNotice;
        private ListBox RuleList
        {
            get
            {
                return _controls.RulesList;
            }
        }

        private RuleViewModel Selected
        {
            get
            {
                return RuleList.SelectedItem as RuleViewModel;
            }
        }

        internal ApplicationController(System.Windows.Application app, bool startHidden)
        {
            try
            {
                _app = app;
                _window = EmbeddedAssets.LoadMainWindow();
                _controls = new MainWindowControls(_window);
                _defaultNotice = _controls.NoticeLabel.Text;
                _defaultNoticeBrush = _controls.NoticeLabel.Foreground;
                _controls.DarknessSlider.Minimum = AppDefaults.MinimumDarkness;
                _controls.DarknessSlider.Maximum = AppDefaults.MaximumDarkness;
                _controls.DarknessSlider.TickFrequency = AppDefaults.DarknessStep;
                foreach (var slider in new[] { _controls.ForegroundSlider, _controls.BackgroundSlider })
                {
                    slider.Minimum = AppDefaults.MinimumDarkness;
                    slider.Maximum = AppDefaults.MaximumDarkness;
                    slider.TickFrequency = AppDefaults.DarknessStep;
                }
                _controls.DarknessMinLabel.Text = AppDefaults.MinimumDarkness + "% · 原始亮度";
                _controls.DarknessMaxLabel.Text = AppDefaults.MaximumDarkness + "% · 深度调暗";
                app.MainWindow = _window;
                _window.Icon = EmbeddedAssets.LoadWindowIcon();
                _controls.BrandImage.Source = EmbeddedAssets.LoadBrandImage();
                _store = SettingsStore.ForApplication();
                var loaded = _store.Load();
                _shortcuts = loaded.Shortcuts ?? new ShortcutOptions();
                _shortcuts.Normalize();
                if (_shortcuts.Validate() != null)
                {
                    _shortcuts = new ShortcutOptions();
                }
                _rules = new ObservableCollection<RuleViewModel>(loaded.Rules.Select(RuleViewModel.FromRule));
                _engine = new ShadeEngine(_rules);
                RuleList.ItemsSource = _rules;
                _saveTimer = new DispatcherTimer
                {
                    Interval = AppTimings.Milliseconds(AppTimings.SaveDebounceMilliseconds)
                };
                _saveTimer.Tick += delegate
                {
                    _saveTimer?.Stop();
                    Save();
                };
                _statusTimer = new DispatcherTimer
                {
                    Interval = AppTimings.Milliseconds(AppTimings.StatusRefreshMilliseconds)
                };
                _statusTimer.Tick += delegate
                {
                    UpdateStatus();
                };
                _statusTimer.Start();
                using (var trayIcon = EmbeddedAssets.LoadTrayIcon())
                {
                    _tray = new NativeTray(trayIcon, ShowMain, TogglePause, Exit);
                }
                _tray.MenuFactory = new TrayRuleMenu(_rules, () => _engine.Paused, ShowMain, TogglePause, Exit, rule =>
                {
                    RuleList.SelectedItem = rule;
                    ShowMain();
                }, ApplyTrayChange).Build;
                _controls.AddButton.Click += delegate
                {
                    AddRule(false);
                };
                _controls.RebindButton.Click += delegate
                {
                    AddRule(true);
                };
                _controls.PauseButton.Click += delegate
                {
                    TogglePause();
                };
                _controls.TrayButton.Click += delegate
                {
                    HideMain();
                };
                _controls.RemoveButton.Click += delegate
                {
                    var rule = Selected;
                    if (rule != null)
                    {
                        _rules.Remove(rule);
                        _engine.Rescan();
                        ScheduleSave();
                        SelectFirst();
                    }
                };
                _controls.DemoButton.Click += delegate
                {
                    Process.Start(new ProcessStartInfo(Assembly.GetExecutingAssembly().Location, "--demo")
                    {
                        UseShellExecute = true
                    });
                };
                _controls.ImportButton.Click += delegate
                {
                    ImportSettings();
                };
                _controls.SettingsButton.Click += delegate
                {
                    ConfigureShortcuts();
                };
                _controls.RegionButton.Click += delegate
                {
                    EditRegion();
                };
                _controls.ResetRegionButton.Click += delegate
                {
                    var r = Selected;
                    if (r != null)
                    {
                        r.X = r.Y = 0;
                        r.Width = r.Height = 1;
                        UpdateDetails();
                        ScheduleSave();
                        _engine.Rescan();
                    }
                };
                RuleList.SelectionChanged += delegate
                {
                    UpdateDetails();
                };
                _controls.DarknessSlider.ValueChanged += delegate
                {
                    if (_updating || Selected == null)
                    {
                        return;
                    }
                    Selected.Darkness = (int)_controls.DarknessSlider.Value;
                    _controls.DarknessLabel.Text = Selected.Darkness + "%";
                    ScheduleSave();
                    _engine.Tick();
                };
                _controls.EnabledCheck.Checked += EnabledChanged;
                _controls.AutoDimmingCheck.Checked += AutoDimmingChanged;
                _controls.AutoDimmingCheck.Unchecked += AutoDimmingChanged;
                _controls.ForegroundSlider.ValueChanged += AutoDarknessChanged;
                _controls.BackgroundSlider.ValueChanged += AutoDarknessChanged;
                _controls.EnabledCheck.Unchecked += EnabledChanged;
                _controls.AllWindowsCheck.Checked += AllWindowsChanged;
                _controls.AllWindowsCheck.Unchecked += AllWindowsChanged;
                _controls.AreaCombo.SelectionChanged += delegate
                {
                    if (_updating || Selected == null)
                    {
                        return;
                    }
                    Selected.ClientOnly = _controls.AreaCombo.SelectedIndex == 1;
                    Selected.X = Selected.Y = 0;
                    Selected.Width = Selected.Height = 1;
                    ScheduleSave();
                    UpdateDetails();
                    _engine.Rescan();
                };
                _window.SourceInitialized += delegate
                {
                    _hwnd = new WindowInteropHelper(_window).Handle;
                    _source = HwndSource.FromHwnd(_hwnd);
                    _source.AddHook(WindowMessage);
                    _quick = new QuickControls(_hwnd, _engine, TogglePause, ShowMain, delegate
                    {
                        ScheduleSave();
                        UpdateDetails();
                    }, _feedback.Present, null);
                    _sessionRegistered = Native.WTSRegisterSessionNotification(_hwnd, NativeWindowOptions.CurrentSession);
                    ApplyShortcuts(false);
                };
                _window.Closing += delegate (object sender, CancelEventArgs e)
                {
                    if (!_exiting)
                    {
                        e.Cancel = true;
                        HideMain();
                    }
                };
                _window.Show();
                SelectFirst();
                if (startHidden)
                {
                    HideMain();
                }
                if (_store.Warning != null)
                {
                    SetGeneralNotice(_store.Warning);
                }
            }
            catch
            {
                Dispose();
                throw;
            }
        }

        private IntPtr WindowMessage(IntPtr h, int msg, IntPtr w, IntPtr l, ref bool handled)
        {
            if (_quick != null && _quick.Handle(msg, w))
            {
                handled = true;
            }
            return IntPtr.Zero;
        }

        private void EnabledChanged(object sender, RoutedEventArgs e)
        {
            if (_updating || Selected == null)
            {
                return;
            }
            Selected.Enabled = _controls.EnabledCheck.IsChecked == true;
            ScheduleSave();
            _engine.Tick();
        }

        private void AutoDimmingChanged(object sender, RoutedEventArgs e)
        {
            if (_updating || Selected == null)
            {
                return;
            }
            Selected.AutoDimming = Selected.AutoDimming ?? new AutoDimmingOptions();
            Selected.AutoDimming.Enabled = _controls.AutoDimmingCheck.IsChecked == true;
            _quick?.EndPeek();
            UpdateDetails();
            ScheduleSave();
            _engine.Tick();
        }

        private void AutoDarknessChanged(object sender, RoutedPropertyChangedEventArgs<double> e)
        {
            if (_updating || Selected?.AutoDimming?.Enabled != true)
            {
                return;
            }
            Selected.AutoDimming.ForegroundDarkness = (int)_controls.ForegroundSlider.Value;
            Selected.AutoDimming.BackgroundDarkness = (int)_controls.BackgroundSlider.Value;
            _controls.ForegroundLabel.Text = Selected.AutoDimming.ForegroundDarkness + "%";
            _controls.BackgroundLabel.Text = Selected.AutoDimming.BackgroundDarkness + "%";
            ScheduleSave();
            _engine.Tick();
        }

        private void AllWindowsChanged(object sender, RoutedEventArgs e)
        {
            if (_updating || Selected == null)
            {
                return;
            }
            Selected.AllWindows = _controls.AllWindowsCheck.IsChecked == true;
            ScheduleSave();
            _engine.Rescan();
        }

        private void SelectFirst()
        {
            if (_rules.Count > 0)
            {
                RuleList.SelectedIndex = 0;
            }
            UpdateDetails();
        }

        private void UpdateDetails()
        {
            _updating = true;
            try
            {
                var r = Selected;
                _controls.EmptyPanel.Visibility = r == null ? Visibility.Visible : Visibility.Collapsed;
                _controls.DetailPanel.Visibility = r == null ? Visibility.Collapsed : Visibility.Visible;
                _controls.RuleCount.Text = _rules.Count + " 个规则";
                if (r == null)
                {
                    return;
                }
                _controls.SelectedName.Text = r.DisplayName;
                _controls.SelectedProcess.Text = r.ProcessName + " · 鼠标穿透已开启";
                _controls.EnabledCheck.IsChecked = r.Enabled;
                _controls.DarknessSlider.Value = r.Darkness;
                _controls.DarknessLabel.Text = r.Darkness + "%";
                bool automatic = r.AutoDimming?.Enabled == true;
                var options = r.AutoDimming ?? new AutoDimmingOptions();
                _controls.AutoDimmingCheck.IsChecked = automatic;
                _controls.DarknessSlider.IsEnabled = !automatic;
                _controls.AutoDimmingPanel.Visibility = automatic ? Visibility.Visible : Visibility.Collapsed;
                _controls.ForegroundSlider.Value = options.ForegroundDarkness;
                _controls.BackgroundSlider.Value = options.BackgroundDarkness;
                _controls.ForegroundLabel.Text = options.ForegroundDarkness + "%";
                _controls.BackgroundLabel.Text = options.BackgroundDarkness + "%";
                _controls.AllWindowsCheck.IsChecked = r.AllWindows;
                _controls.AreaCombo.SelectedIndex = r.ClientOnly ? 1 : 0;
                _controls.RegionLabel.Text = r.X == 0 && r.Y == 0 && r.Width == 1 && r.Height == 1 ? "当前覆盖完整范围，可框选聊天内容或视频区域。" : String.Format("局部范围：左 {0:0}% · 上 {1:0}% · 宽 {2:0}% · 高 {3:0}%", r.X * 100, r.Y * 100, r.Width * 100, r.Height * 100);
            }
            finally
            {
                _updating = false;
            }
        }

        private void AddRule(bool rebind)
        {
            var picker = new PickerDialog(_window);
            if (picker.ShowDialog() != true)
            {
                return;
            }
            var selected = picker.Selected;
            if (selected == null)
            {
                return;
            }
            RuleViewModel rule = rebind ? Selected : _rules.FirstOrDefault(r => String.Equals(r.ProcessName, selected.ProcessName, StringComparison.OrdinalIgnoreCase) && String.Equals(r.ExecutablePath, selected.Path, StringComparison.OrdinalIgnoreCase));
            if (rule == null)
            {
                rule = new RuleViewModel();
                _rules.Add(rule);
            }
            rule.ProcessName = selected.ProcessName;
            rule.ExecutablePath = selected.Path;
            rule.WindowClass = selected.ClassName;
            rule.DisplayName = FriendlyName(selected.ProcessName);
            rule.PreferredHandle = selected.Handle;
            rule.Enabled = true;
            rule.Changed(nameof(RuleViewModel.Name));
            RuleList.SelectedItem = rule;
            UpdateDetails();
            _engine.Rescan();
            ScheduleSave();
        }

        private string FriendlyName(string name)
        {
            if (name.Equals("WeChat", StringComparison.OrdinalIgnoreCase) || name.Equals("Weixin", StringComparison.OrdinalIgnoreCase))
            {
                return "微信";
            }
            if (name.IndexOf("QQLive", StringComparison.OrdinalIgnoreCase) >= 0 || name.IndexOf("TencentVideo", StringComparison.OrdinalIgnoreCase) >= 0)
            {
                return "腾讯视频";
            }
            return name;
        }

        private void EditRegion()
        {
            if (_quick != null)
            {
                _quick.EndPeek();
            }
            var r = Selected;
            if (r == null)
            {
                return;
            }
            _engine.Rescan();
            IntPtr target = _engine.TargetFor(r);
            if (target == IntPtr.Zero || !Native.Usable(target))
            {
                System.Windows.MessageBox.Show(_window, "请先打开并还原目标窗口，再框选区域。", "窗影");
                return;
            }
            Rectangle bounds = Native.Bounds(target, r.ClientOnly);
            if (bounds.Width < WindowGeometry.MinimumEditorWidth || bounds.Height < WindowGeometry.MinimumEditorHeight)
            {
                System.Windows.MessageBox.Show(_window, "目标窗口太小，请先放大窗口。", "窗影");
                return;
            }
            _engine.EditingRule = r.Id;
            _engine.Tick();
            try
            {
                Native.SetForegroundWindow(target);
                using (var editor = new RegionEditor(bounds, r.Region(bounds)))
                {
                    editor.ShowDialog();
                    if (editor.Accepted)
                    {
                        r.SetRegion(editor.Chosen, bounds);
                        ScheduleSave();
                    }
                }
            }
            finally
            {
                _engine.EditingRule = null;
                ShowMain();
                UpdateDetails();
                _engine.Rescan();
            }
        }

        private void UpdateStatus()
        {
            _controls.StatusLabel.Text = _engine.Paused ? "全部已暂停 · 所有窗口恢复原始亮度" : "运行中 · " + _engine.ActiveCount + " 个窗口正在跟随" + (_engine.AttentionCount > 0 ? " · " + _engine.AttentionCount + " 条规则需要检查权限或遮罩状态" : "");
            _controls.PauseButton.Content = _engine.Paused ? "恢复全部" : "暂停全部";
            _tray.Text = _engine.Paused ? "窗影 · 已暂停" : "窗影 · " + _engine.ActiveCount + " 个窗口";
            string issue = _engine.AccessNotice ?? _engine.LastError;
            _controls.NoticeLabel.Text = issue == null ? (_generalNotice ?? _defaultNotice) : issue + (_generalNotice == null ? "" : "\n" + _generalNotice);
            _controls.NoticeLabel.Foreground = _engine.AttentionCount > 0 ? System.Windows.Media.Brushes.DarkOrange : _defaultNoticeBrush;
            _controls.NoticeLabel.FontWeight = _engine.AttentionCount > 0 ? FontWeights.SemiBold : FontWeights.Normal;
        }

        private void SetGeneralNotice(string message)
        {
            _generalNotice = message;
            UpdateStatus();
        }

        private void ApplyShortcuts(bool showErrors)
        {
            var errors = _quick.Apply(_shortcuts);
            _controls.ShortcutLabel.Text = "快捷键：" + String.Join("　 ·　 ", _shortcuts.Bindings.Select((b, i) => ShortcutOptions.Names[i] + " " + (b.Enabled ? b.Text : "已禁用")).ToArray());
            if (errors.Count > 0)
            {
                string text = String.Join("\n", errors.ToArray()) + "\n请在快捷键设置中修改；仍可通过托盘操作。";
                SetGeneralNotice(text);
                if (showErrors)
                {
                    System.Windows.MessageBox.Show(_window, text, "部分快捷键不可用");
                }
            }
        }

        private void ConfigureShortcuts()
        {
            var status = _quick.Status.ToArray();
            _quick.Suspend();
            try
            {
                var dialog = new ShortcutDialog(_window, _shortcuts, status);
                if (dialog.ShowDialog() == true)
                {
                    var previous = _shortcuts;
                    _shortcuts = dialog.Result;
                    if (!Save())
                    {
                        _shortcuts = previous;
                    }
                }
            }
            finally
            {
                ApplyShortcuts(true);
            }
        }

        private void ScheduleSave()
        {
            _saveTimer?.Stop();
            _saveTimer.Start();
        }

        private void ImportSettings()
        {
            var dialog = new Microsoft.Win32.OpenFileDialog
            {
                Title = "导入旧版窗影设置",
                Filter = "窗影设置 (settings.json)|settings.json|JSON 文件 (*.json)|*.json",
                CheckFileExists = true
            };
            if (dialog.ShowDialog(_window) != true)
            {
                return;
            }
            try
            {
                var imported = SettingsStore.ReadImport(dialog.FileName);
                int count = 0;
                foreach (var candidate in imported.Rules)
                {
                    if (!_rules.Any(existing => String.Equals(existing.ProcessName, candidate.ProcessName, StringComparison.OrdinalIgnoreCase) && String.Equals(existing.ExecutablePath, candidate.ExecutablePath, StringComparison.OrdinalIgnoreCase)))
                    {
                        candidate.Id = Guid.NewGuid().ToString("N");
                        _rules.Add(RuleViewModel.FromRule(candidate));
                        count++;
                    }
                }
                bool saved = Save();
                _engine.Rescan();
                SelectFirst();
                if (!saved)
                {
                    return;
                }

                SetGeneralNotice("已导入 " + count + " 条规则；已有软件规则保持不变。旧版文件未改动。");
            }
            catch (Exception ex)
            {
                System.Windows.MessageBox.Show(_window, "无法导入：" + ex.Message + "。原文件未改动。", "窗影");
            }
        }

        private bool Save()
        {
            try
            {
                _store.Save(_rules.Select(r => r.ToRule()), _shortcuts);
                return true;
            }
            catch (Exception ex)
            {
                DiagnosticLog.Write("settings.save", ex);
                SetGeneralNotice("设置暂未保存：" + ex.Message);
                return false;
            }
        }

        private void TogglePause()
        {
            if (_quick != null)
            {
                _quick.EndPeek();
            }
            _engine.Paused = !_engine.Paused;
            if (_engine.Paused)
            {
                _engine.HideAll();
            }
            else
            {
                _engine.Rescan();
            }
            UpdateStatus();
        }

        private void ApplyTrayChange()
        {
            _quick?.EndPeek();
            _engine.Tick();
            UpdateDetails();
            _saveTimer.Stop();
            if (!Save())
            {
                _tray.ShowBalloonTip(AppTimings.TrayTipMilliseconds, "设置未保存", "本次修改仅在当前运行中生效，请打开窗影面板查看原因。");
            }
            UpdateStatus();
        }

        internal void EmergencyPause()
        {
            if (_quick != null)
            {
                _quick.EndPeek();
            }
            _engine.Paused = true;
            _engine.HideAll();
            UpdateStatus();
        }

        private void ShowMain()
        {
            if (_quick != null)
            {
                _quick.EndPeek();
            }
            _window.ShowInTaskbar = true;
            _window.Show();
            if (_window.WindowState == WindowState.Minimized)
            {
                _window.WindowState = WindowState.Normal;
            }
            _window.Activate();
            Native.SetForegroundWindow(new WindowInteropHelper(_window).Handle);
        }

        private void HideMain()
        {
            if (!_tray.EnsurePresent())
            {
                _window.ShowInTaskbar = true;
                _window.Show();
                SetGeneralNotice("托盘图标尚未创建成功，面板保持可见，避免失去操作入口。请稍后重试收起。");
                return;
            }
            _window.ShowInTaskbar = false;
            _window.Hide();
            if (!_balloonShown)
            {
                _balloonShown = true;
                _tray.ShowBalloonTip(AppTimings.TrayTipMilliseconds, "窗影仍在通知区域运行", "点击右下角或上箭头展开区的窗影图标打开；右键可以暂停或退出并移除遮罩。");
            }
        }

        private void Exit()
        {
            if (_quick != null)
            {
                _quick.Dispose();
            }
            if (_sessionRegistered)
            {
                Native.WTSUnRegisterSessionNotification(_hwnd);
                _sessionRegistered = false;
            }
            _exiting = true;
            _engine.HideAll();
            Save();
            _window.Close();
            _app.Shutdown();
        }

        public void Dispose()
        {
            if (_disposed)
            {
                return;
            }

            _disposed = true;
            _statusTimer?.Stop();
            _saveTimer?.Stop();
            if (_quick != null)
            {
                _quick.Dispose();
            }
            _feedback?.Dispose();
            _engine?.Dispose();
            if (_sessionRegistered)
            {
                Native.WTSUnRegisterSessionNotification(_hwnd);
            }
            if (_source != null)
            {
                _source.RemoveHook(WindowMessage);
            }
            _tray?.Dispose();
        }
    }
}
