using System;
using System.Collections.Generic;
using System.Drawing;
using System.IO;
using System.Reflection;
using System.Windows;
using System.Windows.Threading;

namespace WindowShade
{
    internal static class TraySelfTest
    {
        // Tests only this process's own window and notification icon. No user settings or rules.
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
            var panel = new Window
            {
                Title = "窗影托盘验证",
                Width = 360,
                Height = 160,
                Content = new System.Windows.Controls.TextBlock
                {
                    Text = "正在验证关闭面板后托盘图标仍存在。\n不会读取或修改你的软件规则。",
                    Margin = new Thickness(20)
                },
                WindowStartupLocation = WindowStartupLocation.CenterScreen
            };
            NativeTray tray = null;
            try
            {
                using (var stream = Assembly.GetExecutingAssembly().GetManifestResourceStream("WindowShade.ico"))
                using (var icon = new Icon(stream))
                {
                    tray = new NativeTray(icon, delegate
                    {
                        panel.ShowInTaskbar = true;
                        panel.Show();
                    }, delegate
                    {
                    }, delegate
                    {
                    }, new Guid("C95295BE-E7F1-4C34-A631-654160CA3A7F"));
                }
                tray.Text = "窗影 · 托盘验证";
                panel.Show();
                int step = 0;
                var timer = new DispatcherTimer
                {
                    Interval = TimeSpan.FromMilliseconds(500)
                };
                timer.Tick += delegate
                {
                    try
                    {
                        step++;
                        if (step == 1)
                        {
                            TrayRuleMenuSelfTest.Run(tray, new System.Windows.Interop.WindowInteropHelper(panel).Handle, check);
                            check(tray.IsRegistered && tray.ShellContainsIcon(), "Windows Shell confirms notification icon exists");
                            panel.Hide();
                            panel.ShowInTaskbar = false;
                        }
                        else if (step == 2)
                        {
                            check(!panel.IsVisible && tray.ShellContainsIcon(), "notification icon survives hidden panel and removed taskbar button");
                            check(tray.EnsurePresent(), "notification registration can be refreshed while panel is hidden");
                            panel.ShowInTaskbar = true;
                            panel.Show();
                        }
                        else
                        {
                            check(panel.IsVisible && tray.ShellContainsIcon(), "panel can return without losing notification icon");
                            check(NativeTray.IsOpenNotification(0x400) && NativeTray.IsOpenNotification(0x401) && NativeTray.IsOpenNotification(0x202) && !NativeTray.IsOpenNotification(0x7b), "single-click and keyboard selection are open events; right-click stays separate");
                            timer.Stop();
                            tray.Dispose();
                            check(!tray.IsRegistered, "exit removes notification registration");
                            panel.Close();
                            app.Shutdown();
                        }
                    }
                    catch (Exception ex)
                    {
                        results.Add("FAIL " + ex.Message);
                        failures++;
                        timer.Stop();
                        if (tray != null)
                        {
                            tray.Dispose();
                        }
                        panel.Close();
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
                if (tray != null)
                {
                    tray.Dispose();
                }
            }
            results.Add("Failures: " + failures);
            File.WriteAllLines(Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "tray-self-test-result.txt"), results.ToArray());
            return failures == 0 ? 0 : 1;
        }
    }
}
