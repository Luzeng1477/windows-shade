using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Diagnostics;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Threading;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Interop;
using System.Windows.Markup;
using System.Windows.Media;
using System.Windows.Threading;
using Brushes = System.Windows.Media.Brushes;
using Forms = System.Windows.Forms;

namespace WindowShade
{
    internal static class BasicSelfTest
    {
        internal static int Run()
        {
            var lines = new List<string>();
            int failed = 0;
            Action<bool, string> check = delegate (bool passed, string name)
            {
                lines.Add((passed ? "PASS " : "FAIL ") + name);
                if (!passed)
                {
                    failed++;
                }
            };
            try
            {
                var window = EmbeddedAssets.LoadMainWindow();
                var controls = new MainWindowControls(window);
                check(controls.AutoDimmingCheck.IsChecked != true && controls.AutoDimmingPanel.Visibility == Visibility.Collapsed, "automatic dimming controls load disabled by default");
                window.Close();
                var rule = new Rule();
                var bounds = new Rectangle(-1920, 100, 1000, 800);
                check(rule.Region(bounds) == bounds, "full overlay handles negative monitor coordinates");
                rule.SetRegion(new Rectangle(-1820, 180, 400, 320), bounds);
                check(Math.Abs(rule.X - .1) < .0001 && Math.Abs(rule.Y - .1) < .0001, "region converts physical bounds to relative coordinates");
                var resized = rule.Region(new Rectangle(100, 200, 2000, 1600));
                check(resized == new Rectangle(300, 360, 800, 640), "relative region follows window resizing");
                rule.X = 5;
                rule.Y = -2;
                rule.Width = 4;
                rule.Height = Double.NaN;
                rule.Darkness = 500;
                rule.Normalize();
                check(rule.X == 0 && rule.Y == 0 && rule.Width == 1 && rule.Height == .03 && rule.Darkness == 95, "corrupt geometry and opacity are clamped");
                var match = new Rule
                {
                    ProcessName = "Weixin",
                    ExecutablePath = "C:\\Apps\\Weixin.exe",
                    WindowClass = "Chat"
                };
                check(match.Matches(new WindowInfo
                {
                    ProcessName = "weixin",
                    Path = "C:\\Apps\\Weixin.exe",
                    ClassName = "Chat"
                }), "executable and class matching");
                check(!match.Matches(new WindowInfo
                {
                    ProcessName = "Weixin",
                    Path = "C:\\Other\\Weixin.exe",
                    ClassName = "Chat"
                }), "same process name at a different known path is excluded");
                check(!match.Matches(new WindowInfo
                {
                    ProcessName = "Weixin",
                    Path = match.ExecutablePath,
                    ClassName = "Popup"
                }), "single-window rule excludes other window classes");
                match.AllWindows = true;
                check(match.Matches(new WindowInfo
                {
                    ProcessName = "Weixin",
                    Path = match.ExecutablePath,
                    ClassName = "Popup"
                }), "all-windows rule includes owned popup classes");
                using (var memory = new MemoryStream())
                {
                    new System.Runtime.Serialization.Json.DataContractJsonSerializer(typeof(Settings)).WriteObject(memory, new Settings
                    {
                        Rules = new List<Rule>
                        {
                            match
                        }
                    });
                    string json = System.Text.Encoding.UTF8.GetString(memory.ToArray());
                    check(!json.Contains("PreferredHandle") && !json.Contains("Title"), "settings omit transient handles and window titles");
                    memory.Position = 0;
                    var restored = (Settings)new System.Runtime.Serialization.Json.DataContractJsonSerializer(typeof(Settings)).ReadObject(memory);
                    check(restored.Rules.Count == 1 && restored.Rules[0].ExecutablePath == match.ExecutablePath, "settings round-trip");
                }
                using (var iconStream = Assembly.GetExecutingAssembly().GetManifestResourceStream("WindowShade.ico"))
                using (var icon = new System.Drawing.Icon(iconStream))
                {
                    check(icon.Width > 0 && icon.Height > 0, "embedded tray icon decodes");
                }
                using (var pngStream = Assembly.GetExecutingAssembly().GetManifestResourceStream("WindowShade.png"))
                {
                    var bitmap = System.Windows.Media.Imaging.BitmapFrame.Create(pngStream, System.Windows.Media.Imaging.BitmapCreateOptions.None, System.Windows.Media.Imaging.BitmapCacheOption.OnLoad);
                    check(bitmap.PixelWidth > 0, "embedded app image decodes");
                }
                string testRoot = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "migration-test-" + Guid.NewGuid().ToString("N"));
                try
                {
                    var oldStore = new SettingsStore(Path.Combine(testRoot, "old"));
                    oldStore.Save(new[]
                    {
                        new Rule
                        {
                            ProcessName = "MigrationTest", Darkness = 65
                        }
                    });
                    var newStore = new SettingsStore(Path.Combine(testRoot, "new"));
                    check(newStore.MigrateFrom(oldStore.FilePath), "legacy settings migrate when destination is absent");
                    check(File.Exists(oldStore.FilePath) && newStore.Load().Rules[0].Darkness == 65, "migration preserves original and rule values");
                    newStore.Save(new[]
                    {
                        new Rule
                        {
                            ProcessName = "KeepExisting", Darkness = 30
                        }
                    });
                    check(!newStore.MigrateFrom(oldStore.FilePath) && newStore.Load().Rules[0].Darkness == 30, "upgrade does not overwrite existing settings");
                    File.WriteAllText(Path.Combine(testRoot, "invalid.json"), "not-json");
                    bool rejected = false;
                    try
                    {
                        new SettingsStore(Path.Combine(testRoot, "invalid-target")).MigrateFrom(Path.Combine(testRoot, "invalid.json"));
                    }
                    catch
                    {
                        rejected = true;
                    }
                    check(rejected, "invalid import is rejected before copying");
                }
                finally
                {
                    if (Directory.Exists(testRoot))
                    {
                        Directory.Delete(testRoot, true);
                    }
                }
            }
            catch (Exception ex)
            {
                lines.Add("FAIL " + ex);
                failed++;
            }
            lines.Add("Failures: " + failed);
            File.WriteAllLines(Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "self-test-result.txt"), lines.ToArray());
            return failed == 0 ? 0 : 1;
        }
    }
}
