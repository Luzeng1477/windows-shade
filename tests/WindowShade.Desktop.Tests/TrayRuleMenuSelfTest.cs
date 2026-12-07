using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.IO;
using System.Linq;
using System.Windows;
using System.Windows.Controls;

namespace WindowShade
{
    internal static class TrayRuleMenuSelfTest
    {
        internal static void Run(NativeTray tray, IntPtr target, Action<bool, string> check)
        {
            var originalMenu = tray.PrepareMenu();
            string temporary = Path.Combine(Path.GetTempPath(), "WindowShade-TrayTest-" + Guid.NewGuid().ToString("N"));
            try
            {
                {
                    var rule = new RuleViewModel { DisplayName = "Test_App_微信", ProcessName = "TrayTest", Darkness = 37 };
                    var rules = new ObservableCollection<RuleViewModel> { rule };
                    var store = new SettingsStore(temporary);
                    IntPtr foreground = IntPtr.Zero;
                    using (var engine = new ShadeEngine(rules, () => new List<WindowInfo>
                    {
                        new WindowInfo { Handle = target, ProcessName = rule.ProcessName, Permission = TargetPermission.Normal }
                    }, true, () => foreground))
                    {
                        int saves = 0, opens = 0, exits = 0;
                        RuleViewModel openedRule = null;
                        var builder = new TrayRuleMenu(rules, () => engine.Paused, () => opens++, () =>
                        {
                            engine.Paused = !engine.Paused;
                            engine.Tick();
                        }, () => exits++, selected => openedRule = selected, () =>
                        {
                            engine.Tick();
                            store.Save(rules.Select(value => value.ToRule()));
                            saves++;
                        });
                        tray.MenuFactory = builder.Build;
                        var first = tray.PrepareMenu();
                        var root = RuleRoot(first);
                        check(((TextBlock)root.Header).Text == rule.Name, "tray rule names preserve underscores and Unicode");
                        check(Item(root, "启用遮罩").IsChecked, "tray reflects enabled rule state");
                        check(Item(Item(root, "固定暗度 · 37%"), "37%").IsChecked, "tray includes and checks a custom darkness value");
                        Click(Item(root, "启用遮罩"));
                        check(!rule.Enabled && engine.ActiveCount == 0 && !store.Load().Rules[0].Enabled, "tray disable removes overlay and persists rule");
                        Click(Item(RuleRoot(tray.PrepareMenu()), "启用遮罩"));
                        check(rule.Enabled && engine.ActiveCount == 1, "tray enable restores rule overlay");
                        root = RuleRoot(tray.PrepareMenu());
                        Click(Item(Item(root, "固定暗度 · 37%"), "40%"));
                        check(rule.Darkness == 40 && engine.OverlayDarkness(target) == 40 && store.Load().Rules[0].Darkness == 40, "tray fixed preset updates overlay and saved settings");
                        root = RuleRoot(tray.PrepareMenu());
                        Click(Item(Item(root, "暗度模式"), "前后台自动"));
                        check(rule.AutoDimming.Enabled && rule.Darkness == 40 && engine.OverlayDarkness(target) == 80, "tray automatic mode preserves fixed darkness");
                        root = RuleRoot(tray.PrepareMenu());
                        Click(Item(Item(root, "正在使用 · 20%"), "60%"));
                        check(rule.AutoDimming.ForegroundDarkness == 60 && rule.AutoDimming.BackgroundDarkness == 80 && engine.OverlayDarkness(target) == 80, "tray foreground preset edits explicit slot while target is background");
                        foreground = target;
                        engine.Tick();
                        root = RuleRoot(tray.PrepareMenu());
                        Click(Item(Item(root, "切到后台 · 80%"), "95%"));
                        check(rule.AutoDimming.BackgroundDarkness == 95 && engine.OverlayDarkness(target) == 60, "tray background preset leaves current foreground darkness unchanged");
                        Click(Item(Item(RuleRoot(tray.PrepareMenu()), "暗度模式"), "固定暗度"));
                        check(!rule.AutoDimming.Enabled && engine.OverlayDarkness(target) == 40 && rule.AutoDimming.ForegroundDarkness == 60, "tray fixed mode restores previous value and retains automatic settings");
                        Click(Item(tray.PrepareMenu(), "暂停全部遮罩"));
                        check(engine.Paused && Item(tray.PrepareMenu(), "恢复全部遮罩") != null, "tray pause label reflects global state");
                        Click(Item(Item(RuleRoot(tray.PrepareMenu()), "固定暗度 · 40%"), "80%"));
                        check(engine.Paused && engine.ActiveCount == 0 && rule.Darkness == 80, "tray rule edits never resume global pause");
                        Click(Item(tray.PrepareMenu(), "恢复全部遮罩"));
                        check(!engine.Paused && engine.OverlayDarkness(target) == 80, "tray resume applies edits made while paused");
                        Click(Item(RuleRoot(tray.PrepareMenu()), "在面板中编辑"));
                        check(openedRule == rule, "tray opens the chosen rule without changing settings");
                        Click(Item(tray.PrepareMenu(), "打开窗影"));
                        Click(Item(tray.PrepareMenu(), "退出窗影（移除全部遮罩）"));
                        check(opens == 1 && exits == 1, "tray open and exit commands retain their callbacks");
                        var stale = RuleRoot(tray.PrepareMenu());
                        int before = saves;
                        rules.Remove(rule);
                        Click(Item(stale, "启用遮罩"));
                        check(saves == before && rules.Count == 0, "removed rule cannot be changed by a stale tray menu");
                        check(!Item(Item(tray.PrepareMenu(), "关联的软件"), "尚未关联软件，请先打开面板添加").IsEnabled, "empty rule collection shows guidance");
                        rules.Add(new RuleViewModel { DisplayName = "Added", ProcessName = "Added" });
                        check(((TextBlock)RuleRoot(tray.PrepareMenu()).Header).Text == "Added", "tray rebuild picks up newly added rules");
                        check(!ReferenceEquals(first, tray.PrepareMenu()), "native tray requests a fresh menu each time");
                    }
                }
            }
            finally
            {
                tray.MenuFactory = () => originalMenu;
                tray.PrepareMenu();
                tray.MenuFactory = null;
                if (Directory.Exists(temporary))
                {
                    Directory.Delete(temporary, true);
                }
            }
        }

        private static MenuItem RuleRoot(ContextMenu menu)
        {
            return Item(menu, "关联的软件").Items.OfType<MenuItem>().First();
        }

        private static MenuItem Item(ItemsControl parent, string header)
        {
            return parent.Items.OfType<MenuItem>().Single(item => item.Header as string == header);
        }

        private static void Click(MenuItem item)
        {
            item.RaiseEvent(new RoutedEventArgs(MenuItem.ClickEvent, item));
        }
    }
}
