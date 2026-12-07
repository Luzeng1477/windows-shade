using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Windows;
using System.Windows.Threading;
using Forms = System.Windows.Forms;

namespace WindowShade
{
    internal static class ShortcutSelfTest
    {
        // Key state/registration are simulated; no keystrokes are injected into the
        // user's desktop. Only the two native conflict probes use real registration.
        internal static int Run()
        {
            var lines = new List<string>();
            int failed = 0;
            Action<bool, string> check = delegate (bool ok, string name)
            {
                lines.Add((ok ? "PASS " : "FAIL ") + name);
                if (!ok)
                {
                    failed++;
                }
            };
            var app = new Application
            {
                ShutdownMode = ShutdownMode.OnExplicitShutdown
            };
            var target = new Forms.Form
            {
                Text = "窗影快捷操作验证",
                Bounds = new Rectangle(150, 150, 400, 300),
                StartPosition = Forms.FormStartPosition.Manual
            };
            ShadeEngine engine = null;
            QuickControls quick = null;
            var timer = new DispatcherTimer
            {
                Interval = TimeSpan.FromMilliseconds(150)
            };
            string testRoot = Path.Combine(Path.GetTempPath(), "WindowShade-Shortcuts-" + Guid.NewGuid().ToString("N"));
            try
            {
                target.Show();
                Native.ShowWindow(target.Handle, 4);
                var handle = target.Handle;
                var rule = new RuleViewModel
                {
                    ProcessName = "ShortcutTest",
                    DisplayName = "Test",
                    Darkness = 55,
                    PreferredHandle = handle
                };
                var rules = new ObservableCollection<RuleViewModel>
                {
                    rule
                };
                engine = new ShadeEngine(rules, delegate
                {
                    return new List<WindowInfo>
                    {
                        new WindowInfo
                        {
                            Handle = handle, ProcessName = "ShortcutTest", Path = "", ClassName = "", Area = 10000
                        }
                    };
                }, true);
                var options = new ShortcutOptions();
                check(options.Validate() == null, "default shortcuts are valid");
                var duplicate = options.Copy();
                duplicate.Peek = duplicate.Panel.Copy();
                check(duplicate.Validate() != null, "duplicate enabled shortcuts rejected");
                duplicate.Peek.Enabled = false;
                check(duplicate.Validate() == null, "disabled duplicate does not conflict");
                check(!new HotkeyBinding
                {
                    Modifiers = 0,
                    Key = 0x41
                }.Valid, "unmodified text keys rejected");
                var invalid = new ShortcutOptions
                {
                    Peek = null,
                    Step = 999
                };
                invalid.Normalize();
                check(invalid.Peek.Valid && invalid.Step == 20, "missing settings and step normalized");
                var pressed = new HashSet<int>();
                IntPtr foreground = handle, hover = handle;
                int saves = 0, paused = 0, opened = 0;
                bool conflict = false;
                var registrations = new HashSet<int>();
                var env = new ShortcutEnvironment
                {
                    Register = delegate (IntPtr h, int id, uint mods, uint key)
                    {
                        if (conflict && id == 12)
                        {
                            return false;
                        }
                        return registrations.Add(id);
                    },
                    Unregister = delegate (IntPtr h, int id)
                    {
                        registrations.Remove(id);
                    },
                    Down = pressed.Contains,
                    Foreground = delegate
                    {
                        return foreground;
                    },
                    Target = delegate
                    {
                        return hover;
                    }
                };
                quick = new QuickControls(handle, engine, delegate
                {
                    paused++;
                }, delegate
                {
                    opened++;
                }, delegate
                {
                    saves++;
                }, delegate (string text)
                {
                }, env);
                check(quick.Apply(options).Count == 0 && registrations.Count == 5, "all configured actions registered");
                Action press = delegate
                {
                    pressed.Clear();
                    pressed.Add(options.Peek.Key);
                    pressed.Add(0x11);
                    pressed.Add(0x12);
                };
                press();
                quick.Handle(0x312, new IntPtr(12));
                check(engine.IsPeeking && engine.OverlayBounds(handle).IsEmpty, "hold hides only target overlay");
                check(rule.Darkness == 55 && saves == 0, "temporary reveal never changes or saves darkness");
                pressed.Remove(options.Peek.Key);
                quick.PollRelease();
                check(!engine.IsPeeking && !engine.OverlayBounds(handle).IsEmpty, "main key release restores overlay");
                press();
                quick.Handle(0x312, new IntPtr(12));
                pressed.Remove(0x12);
                quick.PollRelease();
                check(!engine.IsPeeking, "modifier release restores overlay");
                press();
                quick.Handle(0x312, new IntPtr(12));
                foreground = IntPtr.Zero;
                quick.PollRelease();
                check(!engine.IsPeeking, "foreground change restores overlay");
                foreground = handle;
                press();
                quick.Handle(0x312, new IntPtr(12));
                quick.Handle(0x2B1, new IntPtr(7));
                check(!engine.IsPeeking, "session lock notification restores overlay");
                press();
                quick.Handle(0x312, new IntPtr(12));
                quick.Handle(0x218, new IntPtr(4));
                check(!engine.IsPeeking, "power suspend notification restores overlay");
                press();
                quick.Handle(0x312, new IntPtr(12));
                target.Hide();
                quick.PollRelease();
                check(!engine.IsPeeking, "target disappearance ends reveal");
                target.Show();
                engine.Rescan();
                press();
                quick.Handle(0x312, new IntPtr(12));
                engine.Paused = true;
                engine.HideAll();
                quick.PollRelease();
                engine.Paused = false;
                engine.Tick();
                check(!engine.IsPeeking, "global pause clears transient state");
                quick.Handle(0x312, new IntPtr(13));
                check(rule.Darkness == 50 && saves == 1, "lighter shortcut saves one step");
                options.Step = 7;
                quick.Apply(options);
                quick.Handle(0x312, new IntPtr(14));
                check(rule.Darkness == 57, "custom darkness step applied");
                rule.Darkness = 94;
                quick.Handle(0x312, new IntPtr(14));
                check(rule.Darkness == 95, "darkness upper limit clamped");
                rule.Darkness = 1;
                quick.Handle(0x312, new IntPtr(13));
                check(rule.Darkness == 0, "darkness lower limit clamped");
                int before = saves;
                hover = IntPtr.Zero;
                quick.Handle(0x312, new IntPtr(14));
                check(saves == before, "unassociated pointer does not change another rule");
                hover = handle;
                rule.Enabled = false;
                quick.Handle(0x312, new IntPtr(14));
                check(saves == before, "disabled rule is not adjusted");
                rule.Enabled = true;
                conflict = true;
                var errors = quick.Apply(options);
                check(errors.Count == 1 && errors[0].Contains("临时看清") && registrations.Count == 4, "conflicts identify action and preserve other registrations");
                check(!quick.Handle(0x312, new IntPtr(12)), "failed registration cannot trigger reveal");
                conflict = false;
                options.Peek.Enabled = false;
                quick.Apply(options);
                check(!registrations.Contains(12), "disabled shortcut is not registered");
                options.Peek.Enabled = true;
                quick.Apply(options);
                quick.Handle(0x312, new IntPtr(10));
                quick.Handle(0x312, new IntPtr(11));
                check(paused == 1 && opened == 1, "pause and panel actions dispatched");
                var store = new SettingsStore(testRoot);
                store.Save(rules.Select(r => r.ToRule()), options);
                var restored = store.Load();
                check(restored.Shortcuts.Step == 7 && restored.Shortcuts.Peek.Key == options.Peek.Key && restored.Rules[0].Darkness == 0, "shortcuts and rules persist together");
                store.Save(rules.Select(r => r.ToRule()));
                check(store.Load().Shortcuts == null, "legacy rules without shortcut settings still load");
                var dialog = new ShortcutDialog(null, options, quick.Status);
                check(dialog.Title.Contains("快捷键"), "settings dialog constructs");
                dialog.Close();
                bool first = Native.RegisterHotKey(handle, 80, 0x4007, 0x87);
                bool second = false;
                try
                {
                    if (first)
                    {
                        second = Native.RegisterHotKey(handle, 81, 0x4007, 0x87);
                    }
                    check(first && !second, "native duplicate registration reports conflict (Ctrl Alt Shift F24)");
                }
                finally
                {
                    Native.UnregisterHotKey(handle, 80);
                    Native.UnregisterHotKey(handle, 81);
                }
                rule.Darkness = 55;
                engine.Tick();
                press();
                quick.Handle(0x312, new IntPtr(12));
                quick.Suspend();
                check(!engine.IsPeeking && registrations.Count == 0, "editing settings releases keys and restores overlay");
                quick.Apply(options);
                press();
                quick.Handle(0x312, new IntPtr(12));
                pressed.Clear();
                timer.Tick += delegate
                {
                    try
                    {
                        check(!engine.IsPeeking, "release polling timer restores without another hotkey event");
                        press();
                        quick.Handle(0x312, new IntPtr(12));
                        quick.Dispose();
                        check(!engine.IsPeeking && registrations.Count == 0, "dispose removes registrations and transient reveal");
                    }
                    catch (Exception ex)
                    {
                        lines.Add("FAIL " + ex);
                        failed++;
                    }
                    finally
                    {
                        timer.Stop();
                        target.Close();
                        app.Shutdown();
                    }
                };
                timer.Start();
                app.Run();
            }
            catch (Exception ex)
            {
                lines.Add("FAIL " + ex);
                failed++;
            }
            finally
            {
                timer.Stop();
                if (quick != null)
                {
                    quick.Dispose();
                }
                if (engine != null)
                {
                    engine.Dispose();
                }
                target.Dispose();
                if (Directory.Exists(testRoot))
                {
                    Directory.Delete(testRoot, true);
                }
            }
            lines.Add("Failures: " + failed);
            File.WriteAllLines(Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "shortcut-self-test-result.txt"), lines.ToArray());
            return failed == 0 ? 0 : 1;
        }
    }
}
