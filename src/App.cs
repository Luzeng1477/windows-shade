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
using Forms=System.Windows.Forms;
using Brushes=System.Windows.Media.Brushes;

namespace WindowShade {
 internal static class Program {
  [STAThread] private static int Main(string[] args){
   if(args.Contains("--shortcut-self-test"))return ShortcutSelfTest.Run();
   if(args.Contains("--self-test"))return SelfTest.Run();
   if(args.Contains("--tray-self-test"))return TraySelfTest.Run();
   if(args.Contains("--follow-self-test"))return FollowSelfTest.Run();
   if(args.Length>=2&&args[0]=="--import-settings"){try{SettingsStore.ForApplication().MigrateFrom(args[1]);return 0;}catch{return 2;}}
   try{
    var app=new System.Windows.Application();app.ShutdownMode=ShutdownMode.OnExplicitShutdown;
    if(args.Contains("--demo")){var demo=CreateDemo();app.ShutdownMode=ShutdownMode.OnMainWindowClose;app.Run(demo);return 0;}
    bool first;using(var mutex=new Mutex(true,"Local\\WindowShade.Portable.v1",out first)){if(!first){System.Windows.MessageBox.Show("窗影正在后台运行。请在右下角通知区域（也可能在上箭头展开区）点击窗影图标打开；右键图标可以暂停或退出。","窗影");return 0;}
     var controller=new Controller(app,args.Contains("--tray"));
     app.DispatcherUnhandledException+=delegate(object sender,DispatcherUnhandledExceptionEventArgs e){controller.EmergencyPause();System.Windows.MessageBox.Show("已暂停遮罩。程序遇到错误："+e.Exception.Message,"窗影");e.Handled=true;};
     app.Run();controller.Dispose();
    }
    return 0;
   }catch(Exception ex){System.Windows.MessageBox.Show("窗影无法启动："+ex.Message,"窗影");return 1;}
  }
  internal static Window CreateDemo(){var window=new Window{Title="窗影演示 — 可移动、缩放、输入",Width=650,Height=500,WindowStartupLocation=WindowStartupLocation.CenterScreen,Background=Brushes.White,FontFamily=new System.Windows.Media.FontFamily("Microsoft YaHei UI")};var panel=new StackPanel{Margin=new Thickness(35)};panel.Children.Add(new TextBlock{Text="这是一个安全的演示窗口",FontSize=25,Margin=new Thickness(0,0,0,20)});panel.Children.Add(new TextBlock{Text="关联窗影后，移动或缩放本窗口，观察遮罩是否跟随。\n也可以将其他窗口盖在上面，检查它们是否保持原始亮度。",TextWrapping=TextWrapping.Wrap,FontSize=15,LineHeight=27,Margin=new Thickness(0,0,0,25)});var field=new TextBox{Text="点击这里输入，验证鼠标穿透。",FontSize=18,Padding=new Thickness(12),Margin=new Thickness(0,0,0,20)};System.Windows.Automation.AutomationProperties.SetName(field,"演示输入框");panel.Children.Add(field);var button=new Button{Content="点击验证：0",FontSize=17,Padding=new Thickness(14),Margin=new Thickness(0,0,0,20)};int clicks=0;button.Click+=delegate{clicks++;button.Content="点击验证："+clicks;};panel.Children.Add(button);var bars=new StackPanel{Orientation=Orientation.Horizontal};foreach(string color in new[]{"#788FFF","#66BDA3","#EDB76D","#D17D9D"})bars.Children.Add(new System.Windows.Shapes.Rectangle{Fill=(System.Windows.Media.Brush)new BrushConverter().ConvertFromString(color),Width=110,Height=60,Margin=new Thickness(0,0,10,0)});panel.Children.Add(bars);window.Content=panel;return window;}
 }

 internal sealed class Controller : IDisposable {
  private readonly System.Windows.Application app;private readonly Window window;private readonly ObservableCollection<Rule> rules;private readonly SettingsStore store;private readonly ShadeEngine engine;private readonly NativeTray tray;private readonly DispatcherTimer saveTimer,statusTimer;private QuickControls quick;private readonly QuickFeedback feedback=new QuickFeedback();private ShortcutOptions shortcuts;private bool sessionRegistered;private HwndSource source;private bool updating,exiting,balloonShown;private IntPtr hwnd;
  private ListBox RuleList{get{return Find<ListBox>("RulesList");}}
  private Rule Selected{get{return RuleList.SelectedItem as Rule;}}
  private T Find<T>(string name) where T:class{return window.FindName(name) as T;}
  internal Controller(System.Windows.Application app,bool startHidden){this.app=app;using(var stream=Assembly.GetExecutingAssembly().GetManifestResourceStream("MainWindow.xaml"))window=(Window)XamlReader.Load(stream);app.MainWindow=window;
   using(var iconStream=Assembly.GetExecutingAssembly().GetManifestResourceStream("WindowShade.ico")){window.Icon=System.Windows.Media.Imaging.BitmapFrame.Create(iconStream,System.Windows.Media.Imaging.BitmapCreateOptions.None,System.Windows.Media.Imaging.BitmapCacheOption.OnLoad);}
   using(var imageStream=Assembly.GetExecutingAssembly().GetManifestResourceStream("WindowShade.png")){var image=new System.Windows.Media.Imaging.BitmapImage();image.BeginInit();image.CacheOption=System.Windows.Media.Imaging.BitmapCacheOption.OnLoad;image.StreamSource=imageStream;image.EndInit();Find<System.Windows.Controls.Image>("BrandImage").Source=image;}
   store=SettingsStore.ForApplication();var loaded=store.Load();shortcuts=loaded.Shortcuts??new ShortcutOptions();shortcuts.Normalize();if(shortcuts.Validate()!=null)shortcuts=new ShortcutOptions();rules=new ObservableCollection<Rule>(loaded.Rules);engine=new ShadeEngine(rules);RuleList.ItemsSource=rules;
   saveTimer=new DispatcherTimer{Interval=TimeSpan.FromMilliseconds(500)};saveTimer.Tick+=delegate{saveTimer.Stop();Save();};
   statusTimer=new DispatcherTimer{Interval=TimeSpan.FromMilliseconds(350)};statusTimer.Tick+=delegate{UpdateStatus();};statusTimer.Start();
   System.Drawing.Icon trayIcon;using(var stream=Assembly.GetExecutingAssembly().GetManifestResourceStream("WindowShade.ico"))using(var icon=new System.Drawing.Icon(stream)){trayIcon=(System.Drawing.Icon)icon.Clone();}
   using(trayIcon){tray=new NativeTray(trayIcon,ShowMain,TogglePause,Exit);}
   Find<Button>("AddButton").Click+=delegate{AddRule(false);};Find<Button>("RebindButton").Click+=delegate{AddRule(true);};Find<Button>("PauseButton").Click+=delegate{TogglePause();};Find<Button>("TrayButton").Click+=delegate{HideMain();};Find<Button>("RemoveButton").Click+=delegate{var rule=Selected;if(rule!=null){rules.Remove(rule);engine.Rescan();ScheduleSave();SelectFirst();}};
   Find<Button>("DemoButton").Click+=delegate{Process.Start(new ProcessStartInfo(Assembly.GetExecutingAssembly().Location,"--demo"){UseShellExecute=true});};
   Find<Button>("ImportButton").Click+=delegate{ImportSettings();};Find<Button>("SettingsButton").Click+=delegate{ConfigureShortcuts();};
   Find<Button>("RegionButton").Click+=delegate{EditRegion();};Find<Button>("ResetRegionButton").Click+=delegate{var r=Selected;if(r!=null){r.X=r.Y=0;r.Width=r.Height=1;UpdateDetails();ScheduleSave();engine.Rescan();}};
   RuleList.SelectionChanged+=delegate{UpdateDetails();};
   Find<Slider>("DarknessSlider").ValueChanged+=delegate{if(updating||Selected==null)return;Selected.Darkness=(int)Find<Slider>("DarknessSlider").Value;Find<TextBlock>("DarknessLabel").Text=Selected.Darkness+"%";ScheduleSave();engine.Tick();};
   Find<CheckBox>("EnabledCheck").Checked+=EnabledChanged;Find<CheckBox>("EnabledCheck").Unchecked+=EnabledChanged;
   Find<CheckBox>("AllWindowsCheck").Checked+=AllWindowsChanged;Find<CheckBox>("AllWindowsCheck").Unchecked+=AllWindowsChanged;
   Find<ComboBox>("AreaCombo").SelectionChanged+=delegate{if(updating||Selected==null)return;Selected.ClientOnly=Find<ComboBox>("AreaCombo").SelectedIndex==1;Selected.X=Selected.Y=0;Selected.Width=Selected.Height=1;ScheduleSave();UpdateDetails();engine.Rescan();};
   window.SourceInitialized+=delegate{hwnd=new WindowInteropHelper(window).Handle;source=HwndSource.FromHwnd(hwnd);source.AddHook(WindowMessage);quick=new QuickControls(hwnd,engine,TogglePause,ShowMain,delegate{ScheduleSave();UpdateDetails();},feedback.Present,null);sessionRegistered=Native.WTSRegisterSessionNotification(hwnd,0);ApplyShortcuts(false);};
   window.Closing+=delegate(object sender,CancelEventArgs e){if(!exiting){e.Cancel=true;HideMain();}};
   window.Show();SelectFirst();if(startHidden)HideMain();if(store.Warning!=null)Find<TextBlock>("NoticeLabel").Text=store.Warning;
  }
  private IntPtr WindowMessage(IntPtr h,int msg,IntPtr w,IntPtr l,ref bool handled){if(quick!=null&&quick.Handle(msg,w))handled=true;return IntPtr.Zero;}
  private void EnabledChanged(object sender,RoutedEventArgs e){if(updating||Selected==null)return;Selected.Enabled=Find<CheckBox>("EnabledCheck").IsChecked==true;ScheduleSave();engine.Tick();}
  private void AllWindowsChanged(object sender,RoutedEventArgs e){if(updating||Selected==null)return;Selected.AllWindows=Find<CheckBox>("AllWindowsCheck").IsChecked==true;ScheduleSave();engine.Rescan();}
  private void SelectFirst(){if(rules.Count>0)RuleList.SelectedIndex=0;UpdateDetails();}
  private void UpdateDetails(){updating=true;try{var r=Selected;Find<FrameworkElement>("EmptyPanel").Visibility=r==null?Visibility.Visible:Visibility.Collapsed;Find<FrameworkElement>("DetailPanel").Visibility=r==null?Visibility.Collapsed:Visibility.Visible;Find<TextBlock>("RuleCount").Text=rules.Count+" 个规则";if(r==null)return;Find<TextBlock>("SelectedName").Text=r.DisplayName;Find<TextBlock>("SelectedProcess").Text=r.ProcessName+" · 鼠标穿透已开启";Find<CheckBox>("EnabledCheck").IsChecked=r.Enabled;Find<Slider>("DarknessSlider").Value=r.Darkness;Find<TextBlock>("DarknessLabel").Text=r.Darkness+"%";Find<CheckBox>("AllWindowsCheck").IsChecked=r.AllWindows;Find<ComboBox>("AreaCombo").SelectedIndex=r.ClientOnly?1:0;Find<TextBlock>("RegionLabel").Text=r.X==0&&r.Y==0&&r.Width==1&&r.Height==1?"当前覆盖完整范围，可框选聊天内容或视频区域。":String.Format("局部范围：左 {0:0}% · 上 {1:0}% · 宽 {2:0}% · 高 {3:0}%",r.X*100,r.Y*100,r.Width*100,r.Height*100);}finally{updating=false;}}
  private void AddRule(bool rebind){var picker=new PickerDialog(window);if(picker.ShowDialog()!=true)return;var selected=picker.Selected;if(selected==null)return;Rule rule=rebind?Selected:rules.FirstOrDefault(r=>String.Equals(r.ProcessName,selected.ProcessName,StringComparison.OrdinalIgnoreCase)&&String.Equals(r.ExecutablePath,selected.Path,StringComparison.OrdinalIgnoreCase));if(rule==null){rule=new Rule();rules.Add(rule);}rule.ProcessName=selected.ProcessName;rule.ExecutablePath=selected.Path;rule.WindowClass=selected.ClassName;rule.DisplayName=FriendlyName(selected.ProcessName);rule.PreferredHandle=selected.Handle;rule.Enabled=true;rule.Changed("Name");RuleList.SelectedItem=rule;UpdateDetails();engine.Rescan();ScheduleSave();}
  private string FriendlyName(string name){if(name.Equals("WeChat",StringComparison.OrdinalIgnoreCase)||name.Equals("Weixin",StringComparison.OrdinalIgnoreCase))return "微信";if(name.IndexOf("QQLive",StringComparison.OrdinalIgnoreCase)>=0||name.IndexOf("TencentVideo",StringComparison.OrdinalIgnoreCase)>=0)return "腾讯视频";return name;}
  private void EditRegion(){if(quick!=null)quick.EndPeek();var r=Selected;if(r==null)return;engine.Rescan();IntPtr target=engine.TargetFor(r);if(target==IntPtr.Zero||!Native.Usable(target)){System.Windows.MessageBox.Show(window,"请先打开并还原目标窗口，再框选区域。","窗影");return;}Rectangle bounds=Native.Bounds(target,r.ClientOnly);if(bounds.Width<80||bounds.Height<70){System.Windows.MessageBox.Show(window,"目标窗口太小，请先放大窗口。","窗影");return;}engine.EditingRule=r.Id;engine.Tick();try{Native.SetForegroundWindow(target);using(var editor=new RegionEditor(bounds,r.Region(bounds))){editor.ShowDialog();if(editor.Accepted){r.SetRegion(editor.Chosen,bounds);ScheduleSave();}}}finally{engine.EditingRule=null;ShowMain();UpdateDetails();engine.Rescan();}}
  private void UpdateStatus(){Find<TextBlock>("StatusLabel").Text=engine.Paused?"全部已暂停 · 所有窗口恢复原始亮度":"运行中 · "+engine.ActiveCount+" 个窗口正在跟随";Find<Button>("PauseButton").Content=engine.Paused?"恢复全部":"暂停全部";tray.Text=engine.Paused?"窗影 · 已暂停":"窗影 · "+engine.ActiveCount+" 个窗口";if(engine.LastError!=null)Find<TextBlock>("NoticeLabel").Text=engine.LastError;}
  private void ApplyShortcuts(bool showErrors){var errors=quick.Apply(shortcuts);Find<TextBlock>("ShortcutLabel").Text="快捷键："+String.Join("　 ·　 ",shortcuts.Bindings.Select((b,i)=>ShortcutOptions.Names[i]+" "+(b.Enabled?b.Text:"已禁用")).ToArray());if(errors.Count>0){string text=String.Join("\n",errors.ToArray())+"\n请在快捷键设置中修改；仍可通过托盘操作。";Find<TextBlock>("NoticeLabel").Text=text;if(showErrors)System.Windows.MessageBox.Show(window,text,"部分快捷键不可用");}}
  private void ConfigureShortcuts(){var status=quick.Status.ToArray();quick.Suspend();try{var dialog=new ShortcutDialog(window,shortcuts,status);if(dialog.ShowDialog()==true){shortcuts=dialog.Result;Save();}}finally{ApplyShortcuts(true);}}
  private void ScheduleSave(){saveTimer.Stop();saveTimer.Start();}
  private void ImportSettings(){var dialog=new Microsoft.Win32.OpenFileDialog{Title="导入旧版窗影设置",Filter="窗影设置 (settings.json)|settings.json|JSON 文件 (*.json)|*.json",CheckFileExists=true};if(dialog.ShowDialog(window)!=true)return;try{var imported=SettingsStore.ReadImport(dialog.FileName);int count=0;foreach(var candidate in imported.Rules){if(!rules.Any(existing=>String.Equals(existing.ProcessName,candidate.ProcessName,StringComparison.OrdinalIgnoreCase)&&String.Equals(existing.ExecutablePath,candidate.ExecutablePath,StringComparison.OrdinalIgnoreCase))){candidate.Id=Guid.NewGuid().ToString("N");rules.Add(candidate);count++;}}Save();engine.Rescan();SelectFirst();Find<TextBlock>("NoticeLabel").Text="已导入 "+count+" 条规则；已有软件规则保持不变。旧版文件未改动。";}catch(Exception ex){System.Windows.MessageBox.Show(window,"无法导入："+ex.Message+"。原文件未改动。","窗影");}}
  private void Save(){try{store.Save(rules,shortcuts);}catch(Exception ex){Find<TextBlock>("NoticeLabel").Text="设置暂未保存："+ex.Message+"。请将程序放到有写入权限的目录。";}}
  private void TogglePause(){if(quick!=null)quick.EndPeek();engine.Paused=!engine.Paused;if(engine.Paused)engine.HideAll();else engine.Rescan();UpdateStatus();}
  internal void EmergencyPause(){if(quick!=null)quick.EndPeek();engine.Paused=true;engine.HideAll();UpdateStatus();}
  private void ShowMain(){if(quick!=null)quick.EndPeek();window.ShowInTaskbar=true;window.Show();if(window.WindowState==WindowState.Minimized)window.WindowState=WindowState.Normal;window.Activate();Native.SetForegroundWindow(new WindowInteropHelper(window).Handle);}
  private void HideMain(){if(!tray.EnsurePresent()){window.ShowInTaskbar=true;window.Show();Find<TextBlock>("NoticeLabel").Text="托盘图标尚未创建成功，面板保持可见，避免失去操作入口。请稍后重试收起。";return;}window.ShowInTaskbar=false;window.Hide();if(!balloonShown){balloonShown=true;tray.ShowBalloonTip(3000,"窗影仍在通知区域运行","点击右下角或上箭头展开区的窗影图标打开；右键可以暂停或退出并移除遮罩。");}}
  private void Exit(){if(quick!=null)quick.Dispose();if(sessionRegistered){Native.WTSUnRegisterSessionNotification(hwnd);sessionRegistered=false;}exiting=true;engine.HideAll();Save();window.Close();app.Shutdown();}
  public void Dispose(){statusTimer.Stop();saveTimer.Stop();if(quick!=null)quick.Dispose();feedback.Dispose();engine.Dispose();if(sessionRegistered)Native.WTSUnRegisterSessionNotification(hwnd);if(source!=null)source.RemoveHook(WindowMessage);tray.Dispose();}
 }

 internal sealed class PickerDialog : Window {
  private readonly TextBox search;private readonly ListBox list;private List<WindowInfo> windows;internal WindowInfo Selected;
  internal PickerDialog(Window owner){Owner=owner;Title="选择要调暗的窗口";Width=740;Height=530;MinWidth=520;MinHeight=370;WindowStartupLocation=WindowStartupLocation.CenterOwner;Background=(System.Windows.Media.Brush)new BrushConverter().ConvertFromString("#F5F7FC");FontFamily=new System.Windows.Media.FontFamily("Microsoft YaHei UI");FontSize=14;var grid=new Grid{Margin=new Thickness(25)};grid.RowDefinitions.Add(new RowDefinition{Height=GridLength.Auto});grid.RowDefinitions.Add(new RowDefinition{Height=GridLength.Auto});grid.RowDefinitions.Add(new RowDefinition());grid.RowDefinitions.Add(new RowDefinition{Height=GridLength.Auto});var heading=new TextBlock{Text="选择窗口",FontSize=23,FontWeight=FontWeights.SemiBold,Margin=new Thickness(0,0,0,15)};grid.Children.Add(heading);search=new TextBox{Padding=new Thickness(10),Margin=new Thickness(0,0,0,14)};System.Windows.Automation.AutomationProperties.SetName(search,"搜索软件或窗口标题");Grid.SetRow(search,1);grid.Children.Add(search);list=new ListBox{Padding=new Thickness(7),BorderThickness=new Thickness(1),BorderBrush=Brushes.LightGray};System.Windows.Automation.AutomationProperties.SetName(list,"可关联窗口");Grid.SetRow(list,2);grid.Children.Add(list);var buttons=new StackPanel{Orientation=Orientation.Horizontal,HorizontalAlignment=HorizontalAlignment.Right,Margin=new Thickness(0,18,0,0)};var refresh=new Button{Content="刷新窗口列表",Padding=new Thickness(14,9,14,9),Margin=new Thickness(0,0,10,0)};var add=new Button{Content="关联所选窗口",Padding=new Thickness(18,9,18,9),IsDefault=true};buttons.Children.Add(refresh);buttons.Children.Add(add);Grid.SetRow(buttons,3);grid.Children.Add(buttons);Content=grid;search.TextChanged+=delegate{Filter();};refresh.Click+=delegate{Refresh();};add.Click+=delegate{Accept();};list.MouseDoubleClick+=delegate{Accept();};Refresh();}
  private void Refresh(){windows=Native.Windows(false);Filter();}
  private void Filter(){if(windows==null)return;string q=search.Text.Trim();list.ItemsSource=windows.Where(w=>String.IsNullOrEmpty(q)||w.ToString().IndexOf(q,StringComparison.CurrentCultureIgnoreCase)>=0).ToList();if(list.Items.Count>0)list.SelectedIndex=0;}
  private void Accept(){Selected=list.SelectedItem as WindowInfo;if(Selected!=null)DialogResult=true;}
 }

 internal static class SelfTest {
  internal static int Run(){var lines=new List<string>();int failed=0;Action<bool,string> check=delegate(bool passed,string name){lines.Add((passed?"PASS ":"FAIL ")+name);if(!passed)failed++;};try{
   var rule=new Rule();var bounds=new Rectangle(-1920,100,1000,800);check(rule.Region(bounds)==bounds,"full overlay handles negative monitor coordinates");
   rule.SetRegion(new Rectangle(-1820,180,400,320),bounds);check(Math.Abs(rule.X-.1)<.0001&&Math.Abs(rule.Y-.1)<.0001,"region converts physical bounds to relative coordinates");
   var resized=rule.Region(new Rectangle(100,200,2000,1600));check(resized==new Rectangle(300,360,800,640),"relative region follows window resizing");
   rule.X=5;rule.Y=-2;rule.Width=4;rule.Height=Double.NaN;rule.Darkness=500;rule.Normalize();check(rule.X==0&&rule.Y==0&&rule.Width==1&&rule.Height==.03&&rule.Darkness==95,"corrupt geometry and opacity are clamped");
   var match=new Rule{ProcessName="Weixin",ExecutablePath="C:\\Apps\\Weixin.exe",WindowClass="Chat"};check(match.Matches(new WindowInfo{ProcessName="weixin",Path="C:\\Apps\\Weixin.exe",ClassName="Chat"}),"executable and class matching");check(!match.Matches(new WindowInfo{ProcessName="Weixin",Path="C:\\Other\\Weixin.exe",ClassName="Chat"}),"same process name at a different known path is excluded");check(!match.Matches(new WindowInfo{ProcessName="Weixin",Path=match.ExecutablePath,ClassName="Popup"}),"single-window rule excludes other window classes");match.AllWindows=true;check(match.Matches(new WindowInfo{ProcessName="Weixin",Path=match.ExecutablePath,ClassName="Popup"}),"all-windows rule includes owned popup classes");
   using(var memory=new MemoryStream()){new System.Runtime.Serialization.Json.DataContractJsonSerializer(typeof(Settings)).WriteObject(memory,new Settings{Rules=new List<Rule>{match}});string json=System.Text.Encoding.UTF8.GetString(memory.ToArray());check(!json.Contains("PreferredHandle")&&!json.Contains("Title"),"settings omit transient handles and window titles");memory.Position=0;var restored=(Settings)new System.Runtime.Serialization.Json.DataContractJsonSerializer(typeof(Settings)).ReadObject(memory);check(restored.Rules.Count==1&&restored.Rules[0].ExecutablePath==match.ExecutablePath,"settings round-trip");}
   using(var iconStream=Assembly.GetExecutingAssembly().GetManifestResourceStream("WindowShade.ico"))using(var icon=new System.Drawing.Icon(iconStream)){check(icon.Width>0&&icon.Height>0,"embedded tray icon decodes");}
   using(var pngStream=Assembly.GetExecutingAssembly().GetManifestResourceStream("WindowShade.png")){var bitmap=System.Windows.Media.Imaging.BitmapFrame.Create(pngStream,System.Windows.Media.Imaging.BitmapCreateOptions.None,System.Windows.Media.Imaging.BitmapCacheOption.OnLoad);check(bitmap.PixelWidth>0,"embedded app image decodes");}
   string testRoot=Path.Combine(AppDomain.CurrentDomain.BaseDirectory,"migration-test-"+Guid.NewGuid().ToString("N"));
   try{var oldStore=new SettingsStore(Path.Combine(testRoot,"old"));oldStore.Save(new[]{new Rule{ProcessName="MigrationTest",Darkness=65}});var newStore=new SettingsStore(Path.Combine(testRoot,"new"));check(newStore.MigrateFrom(oldStore.FilePath),"legacy settings migrate when destination is absent");check(File.Exists(oldStore.FilePath)&&newStore.Load().Rules[0].Darkness==65,"migration preserves original and rule values");newStore.Save(new[]{new Rule{ProcessName="KeepExisting",Darkness=30}});check(!newStore.MigrateFrom(oldStore.FilePath)&&newStore.Load().Rules[0].Darkness==30,"upgrade does not overwrite existing settings");File.WriteAllText(Path.Combine(testRoot,"invalid.json"),"not-json");bool rejected=false;try{new SettingsStore(Path.Combine(testRoot,"invalid-target")).MigrateFrom(Path.Combine(testRoot,"invalid.json"));}catch{rejected=true;}check(rejected,"invalid import is rejected before copying");}
   finally{if(Directory.Exists(testRoot))Directory.Delete(testRoot,true);}
  }catch(Exception ex){lines.Add("FAIL "+ex);failed++;}lines.Add("Failures: "+failed);File.WriteAllLines(Path.Combine(AppDomain.CurrentDomain.BaseDirectory,"self-test-result.txt"),lines.ToArray());return failed==0?0:1;}
 }
}
