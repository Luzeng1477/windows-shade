using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows;
using System.Windows.Controls;

namespace WindowShade
{
    /// <summary>Rebuild from current rules on each open; callbacks use explicit darkness slots.</summary>
    internal sealed class TrayRuleMenu
    {
        private readonly IList<RuleViewModel> _rules;
        private readonly Func<bool> _paused;
        private readonly Action _open;
        private readonly Action _pause;
        private readonly Action _exit;
        private readonly Action<RuleViewModel> _openRule;
        private readonly Action _changed;

        internal TrayRuleMenu(IList<RuleViewModel> rules, Func<bool> paused, Action open, Action pause, Action exit, Action<RuleViewModel> openRule, Action changed)
        {
            _rules = rules;
            _paused = paused;
            _open = open;
            _pause = pause;
            _exit = exit;
            _openRule = openRule;
            _changed = changed;
        }

        internal ContextMenu Build()
        {
            var menu = new ContextMenu { MaxHeight = TrayMenuDefaults.MaximumMenuHeight };
            menu.Items.Add(Command("打开窗影", _open));
            menu.Items.Add(Command(_paused() ? "恢复全部遮罩" : "暂停全部遮罩", _pause));
            if (_paused())
            {
                menu.Items.Add(new MenuItem { Header = "全部暂停中，规则修改将在恢复后生效", IsEnabled = false });
            }
            menu.Items.Add(new Separator());
            var software = new MenuItem { Header = "关联的软件", MaxHeight = TrayMenuDefaults.MaximumMenuHeight };
            foreach (var rule in _rules.ToArray())
            {
                software.Items.Add(BuildRule(rule));
            }
            if (software.Items.Count == 0)
            {
                software.Items.Add(new MenuItem { Header = "尚未关联软件，请先打开面板添加", IsEnabled = false });
            }
            menu.Items.Add(software);
            menu.Items.Add(new Separator());
            menu.Items.Add(Command("退出窗影（移除全部遮罩）", _exit));
            return menu;
        }

        private MenuItem BuildRule(RuleViewModel rule)
        {
            var root = new MenuItem
            {
                Header = new TextBlock
                {
                    Text = rule.Name,
                    MaxWidth = TrayMenuDefaults.RuleHeaderWidth,
                    TextTrimming = TextTrimming.CharacterEllipsis
                },
                ToolTip = rule.Name + "\n" + rule.ProcessName + " · " + rule.Info
            };
            root.Items.Add(CheckedCommand("启用遮罩", rule.Enabled, () => Change(rule, () => rule.Enabled = !rule.Enabled)));
            root.Items.Add(new MenuItem { Header = rule.Info, IsEnabled = false });
            root.Items.Add(new Separator());
            bool automatic = rule.AutoDimming?.Enabled == true;
            var mode = new MenuItem { Header = "暗度模式" };
            mode.Items.Add(CheckedCommand("固定暗度", !automatic, () => SetMode(rule, false)));
            mode.Items.Add(CheckedCommand("前后台自动", automatic, () => SetMode(rule, true)));
            root.Items.Add(mode);
            if (automatic)
            {
                root.Items.Add(DarknessMenu(rule, "正在使用", rule.AutoDimming.ForegroundDarkness, true));
                root.Items.Add(DarknessMenu(rule, "切到后台", rule.AutoDimming.BackgroundDarkness, false));
            }
            else
            {
                root.Items.Add(DarknessMenu(rule, "固定暗度", rule.Darkness, null));
            }
            root.Items.Add(new Separator());
            root.Items.Add(Command("在面板中编辑", () =>
            {
                if (_rules.Contains(rule))
                {
                    _openRule(rule);
                }
            }));
            return root;
        }

        private void SetMode(RuleViewModel rule, bool automatic)
        {
            if ((rule.AutoDimming?.Enabled == true) == automatic)
            {
                return;
            }
            Change(rule, () =>
            {
                rule.AutoDimming = rule.AutoDimming ?? new AutoDimmingOptions();
                rule.AutoDimming.Enabled = automatic;
            });
        }

        private MenuItem DarknessMenu(RuleViewModel rule, string label, int current, bool? foreground)
        {
            var menu = new MenuItem { Header = label + " · " + current + "%" };
            var values = TrayMenuDefaults.DarknessPresets.Concat(new[] { current }).Distinct().OrderBy(value => value);
            foreach (int value in values)
            {
                menu.Items.Add(CheckedCommand(value == 0 ? "0%（无遮罩）" : value + "%", value == current, () => Change(rule, () =>
                {
                    // The menu captures an explicit slot, never the focus at click time.
                    if (foreground.HasValue)
                    {
                        rule.AutoDimming = rule.AutoDimming ?? new AutoDimmingOptions();
                        if (foreground.Value)
                        {
                            rule.AutoDimming.ForegroundDarkness = value;
                        }
                        else
                        {
                            rule.AutoDimming.BackgroundDarkness = value;
                        }
                    }
                    else
                    {
                        rule.Darkness = value;
                    }
                })));
            }
            return menu;
        }

        private void Change(RuleViewModel rule, Action change)
        {
            // A removed rule must not be resurrected by an old open menu.
            if (!_rules.Contains(rule))
            {
                return;
            }
            change();
            rule.Normalize();
            _changed();
        }

        private static MenuItem CheckedCommand(string header, bool selected, Action action)
        {
            var item = Command(header, action);
            item.IsCheckable = true;
            item.IsChecked = selected;
            return item;
        }

        private static MenuItem Command(string header, Action action)
        {
            var item = new MenuItem { Header = header };
            item.Click += delegate
            {
                action();
            };
            return item;
        }
    }
}
