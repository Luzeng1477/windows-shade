using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;

namespace WindowShade
{
    internal static class AutoDimmingSelfTest
    {
        internal static void Run(IntPtr target, IntPtr other, Action<bool, string> check)
        {
            var rule = new RuleViewModel
            {
                ProcessName = "AutoDimTest",
                Darkness = 55,
                AllWindows = true,
                AutoDimming = new AutoDimmingOptions { Enabled = true }
            };
            IntPtr foreground = target;
            using (var engine = new ShadeEngine(new ObservableCollection<RuleViewModel> { rule }, () => new List<WindowInfo>
            {
                new WindowInfo { Handle = target, ProcessName = rule.ProcessName, Permission = TargetPermission.Normal },
                new WindowInfo { Handle = other, ProcessName = rule.ProcessName, Permission = TargetPermission.Normal }
            }, true, () => foreground))
            {
                check(engine.OverlayDarkness(target) == 20 && engine.OverlayDarkness(other) == 20, "automatic foreground darkness applies to all windows of a rule");
                using (var popup = new System.Windows.Forms.Form { Owner = (System.Windows.Forms.Form)System.Windows.Forms.Control.FromHandle(target) })
                {
                    popup.Show();
                    foreground = popup.Handle;
                    engine.Tick();
                    check(engine.OverlayDarkness(target) == 20, "owned popup keeps its associated rule in foreground state");
                }
                foreground = IntPtr.Zero;
                engine.Tick();
                check(engine.OverlayDarkness(target) == 80 && engine.OverlayDarkness(other) == 80, "automatic background darkness restores both overlays");
                engine.SetPeek(target);
                foreground = other;
                engine.Tick();
                check(engine.OverlayBounds(target).IsEmpty && engine.OverlayDarkness(other) == 20, "peek hides only its target while automatic focus changes");
                engine.SetPeek(IntPtr.Zero);
                check(engine.OverlayDarkness(target) == 20 && rule.AutoDimming.BackgroundDarkness == 80, "peek release uses current focus without changing saved values");
                rule.AutoDimming.ForegroundDarkness = 0;
                engine.Tick();
                check(engine.ActiveCount == 0 && engine.AccessNotice == null, "zero foreground darkness hides overlays without permission warnings");
                foreground = IntPtr.Zero;
                engine.Tick();
                check(engine.OverlayDarkness(target) == 80, "background overlay returns after zero-darkness foreground");
                engine.Paused = true;
                engine.HideAll();
                foreground = target;
                engine.Tick();
                check(engine.ActiveCount == 0 && engine.OverlayBounds(target).IsEmpty, "pause overrides automatic dimming");
                engine.Paused = false;
                foreground = IntPtr.Zero;
                engine.Tick();
                check(engine.OverlayDarkness(target) == 80, "resume resolves the current foreground state");
                rule.AutoDimming.Enabled = false;
                engine.Tick();
                check(engine.OverlayDarkness(target) == 55 && rule.AutoDimming.BackgroundDarkness == 80, "disabling automation restores unchanged fixed darkness");
                var snapshot = rule.ToRule();
                snapshot.AutoDimming.BackgroundDarkness = 40;
                check(rule.AutoDimming.BackgroundDarkness == 80, "persisted automatic options are independent snapshots");
                rule.AutoDimming.Enabled = true;
                rule.AutoDimming.ForegroundDarkness = 20;
                int saves = 0;
                var environment = new ShortcutEnvironment
                {
                    Register = (window, id, modifiers, key) => true,
                    Unregister = (window, id) => { },
                    Target = () => target,
                    Foreground = () => foreground
                };
                using (var quick = new QuickControls(target, engine, () => { }, () => { }, () => saves++, text => { }, environment))
                {
                    quick.Apply(new ShortcutOptions());
                    foreground = target;
                    quick.Handle(WindowMessages.Hotkey, new IntPtr(NativeWindowOptions.FirstHotkeyId + (int)ShortcutAction.Darker));
                    check(rule.AutoDimming.ForegroundDarkness == 25 && rule.AutoDimming.BackgroundDarkness == 80 && saves == 1, "automatic shortcut adjusts and saves only foreground slot");
                    foreground = IntPtr.Zero;
                    quick.Handle(WindowMessages.Hotkey, new IntPtr(NativeWindowOptions.FirstHotkeyId + (int)ShortcutAction.Darker));
                    check(rule.AutoDimming.BackgroundDarkness == 85 && rule.Darkness == 55 && saves == 2, "automatic shortcut adjusts background slot under pointer");
                    engine.Paused = true;
                    engine.HideAll();
                    quick.Handle(WindowMessages.Hotkey, new IntPtr(NativeWindowOptions.FirstHotkeyId + (int)ShortcutAction.Darker));
                    check(rule.AutoDimming.BackgroundDarkness == 85 && saves == 2, "paused shortcut does not modify automatic darkness");
                }
            }
        }
    }
}
