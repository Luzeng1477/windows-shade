using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Diagnostics;
using System.Drawing;
using System.IO;
using System.Windows;
using System.Windows.Threading;
using Forms = System.Windows.Forms;
using Point = System.Drawing.Point;
using Size = System.Drawing.Size;

namespace WindowShade
{
    internal static class FollowSelfTest
    {
        // A real WinEvent/message-loop integration test. Only its own two windows are
        // moved, minimized or inspected. It does not read user settings or private apps.
        internal static int Run()
        {
            var results = new List<string>();
            int failures = 0;
            Action<bool, string> check = delegate (bool ok, string name)
            {
                results.Add((ok ? "PASS " : "FAIL ") + name);
                if (!ok)
                {
                    failures++;
                }
            };
            var app = new Application
            {
                ShutdownMode = ShutdownMode.OnExplicitShutdown
            };
            var target = new Forms.Form
            {
                Text = "窗影跟随验证",
                StartPosition = Forms.FormStartPosition.Manual,
                Bounds = new Rectangle(100, 100, 420, 300)
            };
            var cover = new Forms.Form
            {
                Text = "窗影遮挡验证",
                StartPosition = Forms.FormStartPosition.Manual,
                Bounds = new Rectangle(130, 130, 250, 160)
            };
            ShadeEngine engine = null;
            var timer = new DispatcherTimer
            {
                Interval = TimeSpan.FromMilliseconds(500)
            };
            int step = 0, discoveryBefore = 0, batchBefore = 0, animationStep = 0;
            var latency = Stopwatch.StartNew();
            double moveLatency = 0;
            try
            {
                target.Show();
                Native.ShowWindow(target.Handle, 4);
                var rule = new RuleViewModel
                {
                    ProcessName = "FollowTest",
                    Darkness = 60,
                    PreferredHandle = target.Handle
                };
                var rules = new ObservableCollection<RuleViewModel>
                {
                    rule
                };
                engine = new ShadeEngine(rules, delegate
                {
                    var list = new List<WindowInfo>();
                    if (!target.IsDisposed && target.Visible)
                    {
                        list.Add(new WindowInfo
                        {
                            Handle = target.Handle,
                            ProcessName = "FollowTest",
                            Path = "",
                            ClassName = Native.ClassName(target.Handle),
                            Area = (long)target.Width * target.Height
                        });
                    }
                    return list;
                }, true);
                engine.Rescan();
                timer.Tick += delegate
                {
                    try
                    {
                        if (step == 0)
                        {
                            check(engine.EventHooksAvailable, "native event hooks registered");
                            results.Add("Initial expected=" + Native.Bounds(target.Handle, false) + " actual=" + engine.OverlayBounds(target.Handle));
                            check(engine.OverlayBounds(target.Handle) == Native.Bounds(target.Handle, false), "initial overlay matches target bounds");
                            discoveryBefore = engine.DiscoveryCount;
                            batchBefore = engine.EventBatchCount;
                            for (int i = 0; i < 30; i++)
                            {
                                target.Location = new Point(180 + i * 3, 160 + i);
                            }
                            latency.Restart();
                            step = 1;
                            timer.Interval = TimeSpan.FromMilliseconds(5);
                        }
                        else if (step == 1)
                        {
                            if (engine.OverlayBounds(target.Handle) != Native.Bounds(target.Handle, false) && latency.ElapsedMilliseconds < 1000)
                            {
                                return;
                            }
                            moveLatency = latency.Elapsed.TotalMilliseconds;
                            results.Add("Moved expected=" + Native.Bounds(target.Handle, false) + " actual=" + engine.OverlayBounds(target.Handle) + " event batches=" + (engine.EventBatchCount - batchBefore));
                            check(engine.EventBatchCount > batchBefore && engine.OverlayBounds(target.Handle) == Native.Bounds(target.Handle, false), "native move events update overlay before periodic fallback");
                            check(engine.DiscoveryCount == discoveryBefore, "moving target does not enumerate windows");
                            check(engine.EventBatchCount - batchBefore < 30, "burst of move events is coalesced");
                            target.Size = new Size(510, 350);
                            step = 2;
                            timer.Interval = TimeSpan.FromMilliseconds(120);
                        }
                        else if (step == 2)
                        {
                            check(engine.OverlayBounds(target.Handle) == Native.Bounds(target.Handle, false), "resize follows new bounds");
                            target.WindowState = Forms.FormWindowState.Minimized;
                            step = 3;
                        }
                        else if (step == 3)
                        {
                            check(engine.OverlayBounds(target.Handle).IsEmpty, "minimize hides overlay");
                            target.WindowState = Forms.FormWindowState.Normal;
                            step = 4;
                        }
                        else if (step == 4)
                        {
                            check(engine.OverlayBounds(target.Handle) == Native.Bounds(target.Handle, false), "restore returns overlay");
                            cover.Show();
                            cover.Activate();
                            step = 5;
                        }
                        else if (step == 5)
                        {
                            var overlay = engine.OverlayHandle(target.Handle);
                            var cursor = Native.GetWindow(target.Handle, 3);
                            bool foundCover = false;
                            for (int i = 0; i < 100 && cursor != IntPtr.Zero; i++, cursor = Native.GetWindow(cursor, 3))
                            {
                                if (cursor == cover.Handle)
                                {
                                    foundCover = true;
                                }
                            }
                            check(Native.GetWindow(target.Handle, 3) == overlay && foundCover, "overlay stays directly above target and below foreground cover");
                            cover.Hide();
                            engine.Paused = true;
                            engine.HideAll();
                            target.Location = new Point(400, 220);
                            step = 6;
                        }
                        else if (step == 6)
                        {
                            check(engine.OverlayBounds(target.Handle).IsEmpty, "movement while paused does not restore overlay");
                            engine.Paused = false;
                            engine.Rescan();
                            rule.SetRegion(new Rectangle(410, 230, 160, 100), Native.Bounds(target.Handle, false));
                            engine.Tick();
                            step = 7;
                        }
                        else if (step == 7)
                        {
                            check(engine.OverlayBounds(target.Handle) == rule.Region(Native.Bounds(target.Handle, false)), "partial region remains correct");
                            target.Hide();
                            step = 8;
                        }
                        else if (step == 8)
                        {
                            check(engine.OverlayBounds(target.Handle).IsEmpty, "hidden target has no overlay");
                            target.Show();
                            step = 9;
                        }
                        else if (step == 9)
                        {
                            // Allow 250 ms discovery debounce after the target returns.
                            step = 10;
                        }
                        else if (step == 10)
                        {
                            check(engine.OverlayBounds(target.Handle) == rule.Region(Native.Bounds(target.Handle, false)), "show event rediscovers target");
                            discoveryBefore = engine.DiscoveryCount;
                            batchBefore = engine.EventBatchCount;
                            step = 11;
                        }
                        else if (step == 11)
                        {
                            check(engine.EventBatchCount == batchBefore, "idle target does not run continuous frame updates");
                            step = 12;
                            timer.Interval = TimeSpan.FromMilliseconds(16);
                        }
                        else if (step == 12)
                        {
                            target.Location = new Point(180 + animationStep * 5, 180 + animationStep * 2);
                            if (++animationStep >= 40)
                            {
                                step = 13;
                                timer.Interval = TimeSpan.FromMilliseconds(120);
                            }
                        }
                        else if (step == 13)
                        {
                            check(engine.OverlayBounds(target.Handle) == rule.Region(Native.Bounds(target.Handle, false)), "continuous movement settles on final partial region");
                            target.WindowState = Forms.FormWindowState.Maximized;
                            step = 14;
                        }
                        else if (step == 14)
                        {
                            check(engine.OverlayBounds(target.Handle) == rule.Region(Native.Bounds(target.Handle, false)), "maximize follows display bounds");
                            target.WindowState = Forms.FormWindowState.Normal;
                            rule.ClientOnly = true;
                            engine.Tick();
                            step = 15;
                        }
                        else if (step == 15)
                        {
                            check(engine.OverlayBounds(target.Handle) == rule.Region(Native.Bounds(target.Handle, true)), "restored client-only region follows correctly");
                            target.TopMost = true;
                            step = 16;
                            timer.Interval = TimeSpan.FromMilliseconds(400);
                        }
                        else if (step == 16)
                        {
                            var h = engine.OverlayHandle(target.Handle);
                            check(h != IntPtr.Zero && (Native.GetWindowLongPtr(h, Native.ExStyle).ToInt64() & Native.Topmost) != 0, "topmost target keeps overlay in same topmost band");
                            target.TopMost = false;
                            engine.HideAll();
                            cover.Show();
                            AutoDimmingSelfTest.Run(target.Handle, cover.Handle, check);
                            cover.Hide();
                            TargetPermission simulatedPermission = TargetPermission.Higher;
                            var permissionRule = new RuleViewModel { ProcessName = "PermissionTest", DisplayName = "权限测试", Darkness = 60 };
                            using (var permissionEngine = new ShadeEngine(new ObservableCollection<RuleViewModel> { permissionRule }, delegate
                            {
                                return new List<WindowInfo> { new WindowInfo { Handle = target.Handle, ProcessName = "PermissionTest", ClassName = Native.ClassName(target.Handle), Permission = simulatedPermission } };
                            }, true))
                            {
                                permissionEngine.Rescan();
                                check(permissionEngine.ActiveCount == 0 && permissionEngine.OverlayBounds(target.Handle).IsEmpty && permissionEngine.AccessNotice.Contains("以管理员身份运行"), "higher-permission target shows guidance without false tracking");
                                simulatedPermission = TargetPermission.AccessDenied;
                                permissionEngine.Rescan();
                                check(permissionEngine.AttentionCount == 1 && permissionEngine.ActiveCount == 0 && permissionEngine.AccessNotice.Contains("拒绝访问") == PermissionDiagnostics.IsElevated, "denied query remains uncertain");
                                permissionRule.Enabled = false;
                                permissionEngine.Tick();
                                check(permissionEngine.AccessNotice == null && permissionEngine.AttentionCount == 0, "disabled rule clears permission guidance");
                                permissionRule.Enabled = true;
                                simulatedPermission = TargetPermission.Normal;
                                permissionEngine.Rescan();
                                check(permissionEngine.AccessNotice == null && permissionEngine.ActiveCount == 1, "resolved permission restores tracking");
                                permissionEngine.SetPeek(target.Handle);
                                check(permissionEngine.ActiveCount == 0 && permissionEngine.IsPeeking && permissionEngine.AccessNotice == null, "temporary peek coexists with permission tracking");
                                permissionEngine.SetPeek(IntPtr.Zero);
                                check(permissionEngine.ActiveCount == 1 && !permissionEngine.IsPeeking, "peek release restores permitted overlay");
                                simulatedPermission = TargetPermission.Higher;
                                permissionEngine.Rescan();
                                permissionEngine.Paused = true;
                                permissionEngine.HideAll();
                                check(permissionEngine.AccessNotice == null && permissionEngine.ActiveCount == 0 && permissionRule.Info == "已全部暂停", "pause clears permission status and rule text");
                            }
                            target.Close();
                            step = 17;
                        }
                        else
                        {
                            check(engine.ActiveCount == 0, "closing target removes visible overlay");
                            engine.Dispose();
                            check(engine.ActiveCount == 0, "engine disposal completes");
                            results.Add("Observed move burst settle latency (not frame benchmark): " + moveLatency.ToString("0.0") + " ms");
                            timer.Stop();
                            cover.Close();
                            app.Shutdown();
                        }
                    }
                    catch (Exception ex)
                    {
                        results.Add("FAIL " + ex);
                        failures++;
                        timer.Stop();
                        if (engine != null)
                        {
                            engine.Dispose();
                        }
                        target.Close();
                        cover.Close();
                        app.Shutdown();
                    }
                };
                timer.Start();
                app.Run();
            }
            catch (Exception ex)
            {
                results.Add("FAIL " + ex);
                failures++;
            }
            finally
            {
                timer.Stop();
                if (engine != null)
                {
                    engine.Dispose();
                }
                target.Dispose();
                cover.Dispose();
            }
            results.Add("Failures: " + failures);
            File.WriteAllLines(Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "follow-self-test-result.txt"), results.ToArray());
            return failures == 0 ? 0 : 1;
        }
    }
}
