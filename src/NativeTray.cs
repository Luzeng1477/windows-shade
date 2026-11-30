using System;
using System.Drawing;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Interop;
using System.Windows.Threading;

namespace WindowShade {
 // A separate, permanently alive native receiver; never tied to main-window visibility.
 internal sealed class NativeTray : IDisposable {
  [StructLayout(LayoutKind.Sequential,CharSet=CharSet.Unicode)] internal struct IconData {
   internal uint Size;internal IntPtr Window;internal uint Id,Flags,Callback;internal IntPtr Icon;
   [MarshalAs(UnmanagedType.ByValTStr,SizeConst=128)] internal string Tip;
   internal uint State,StateMask;
   [MarshalAs(UnmanagedType.ByValTStr,SizeConst=256)] internal string Info;
   internal uint TimeoutOrVersion;
   [MarshalAs(UnmanagedType.ByValTStr,SizeConst=64)] internal string InfoTitle;
   internal uint InfoFlags;internal Guid Guid;internal IntPtr BalloonIcon;
  }
  [StructLayout(LayoutKind.Sequential)] internal struct IconIdentifier {internal uint Size;internal IntPtr Window;internal uint Id;internal Guid Guid;}
  [DllImport("shell32.dll",CharSet=CharSet.Unicode,EntryPoint="Shell_NotifyIconW",SetLastError=true)] private static extern bool Notify(uint command,ref IconData data);
  [DllImport("shell32.dll")] private static extern int Shell_NotifyIconGetRect(ref IconIdentifier icon,out Native.RECT rectangle);
  [DllImport("user32.dll",CharSet=CharSet.Unicode)] private static extern uint RegisterWindowMessage(string text);
  private const int CallbackMessage=0x802A;
  private readonly HwndSource receiver;private readonly Icon icon;private readonly DispatcherTimer retry;private readonly ContextMenu menu;
  private readonly Action open;private readonly Guid identity;private readonly uint taskbarCreated;
  private bool disposed,registered;private string text="窗影 · Window Shade";
  internal bool IsRegistered{get{return registered;}}
  internal bool ShellContainsIcon(){var id=new IconIdentifier{Size=(uint)Marshal.SizeOf(typeof(IconIdentifier)),Window=receiver.Handle,Id=1,Guid=identity};Native.RECT rect;return Shell_NotifyIconGetRect(ref id,out rect)==0;}
  internal NativeTray(Icon source,Action open,Action toggle,Action exit):this(source,open,toggle,exit,new Guid("CAEF696C-231A-421D-A952-7CC15024FB92")){}
  internal NativeTray(Icon source,Action open,Action toggle,Action exit,Guid identity){
   this.identity=identity;this.open=open;icon=(Icon)source.Clone();
   var parameters=new HwndSourceParameters("WindowShade.NotificationReceiver"){Width=0,Height=0,WindowStyle=unchecked((int)0x80000000),ExtendedWindowStyle=0x80,ParentWindow=IntPtr.Zero};
   receiver=new HwndSource(parameters);receiver.AddHook(Message);taskbarCreated=RegisterWindowMessage("TaskbarCreated");
   menu=new ContextMenu();var showItem=new MenuItem{Header="打开窗影"};showItem.Click+=delegate{open();};menu.Items.Add(showItem);
   var pauseItem=new MenuItem{Header="暂停 / 恢复全部遮罩"};pauseItem.Click+=delegate{toggle();};menu.Items.Add(pauseItem);menu.Items.Add(new Separator());
   var quitItem=new MenuItem{Header="退出窗影（移除全部遮罩）"};quitItem.Click+=delegate{exit();};menu.Items.Add(quitItem);
   EnsurePresent();retry=new DispatcherTimer{Interval=TimeSpan.FromSeconds(5)};retry.Tick+=delegate{EnsurePresent();};retry.Start();
  }
  private IconData Data(){return new IconData{Size=(uint)Marshal.SizeOf(typeof(IconData)),Window=receiver.Handle,Id=1,Flags=1|2|4|0x20|0x80,Callback=CallbackMessage,Icon=icon.Handle,Tip=text,Info="",InfoTitle="",Guid=identity};}
  internal bool EnsurePresent(){if(disposed)return false;var data=Data();if(Notify(1,ref data)){registered=true;return true;}registered=Notify(0,ref data);if(registered){data.TimeoutOrVersion=4;Notify(4,ref data);}return registered;}
  internal static bool IsOpenNotification(int notification){return notification==0x400||notification==0x401||notification==0x202;}
  internal string Text{get{return text;}set{if(text==value)return;text=String.IsNullOrEmpty(value)?"窗影":value.Substring(0,Math.Min(127,value.Length));if(registered){var data=Data();registered=Notify(1,ref data);}}}
  internal void ShowBalloonTip(int timeout,string title,string body){if(!EnsurePresent())return;var data=Data();data.Flags|=0x10;data.InfoTitle=title;data.Info=body;data.InfoFlags=1;data.TimeoutOrVersion=(uint)timeout;Notify(1,ref data);}
  private IntPtr Message(IntPtr h,int message,IntPtr w,IntPtr l,ref bool handled){
   if(disposed)return IntPtr.Zero;
   if((uint)message==taskbarCreated){registered=false;receiver.Dispatcher.BeginInvoke(new Action(delegate{EnsurePresent();}));}
   if(message==CallbackMessage){int notification=(int)(l.ToInt64()&0xffff);if(IsOpenNotification(notification)){receiver.Dispatcher.BeginInvoke(new Action(delegate{open();}));}
    else if(notification==0x7b||notification==0x205){receiver.Dispatcher.BeginInvoke(new Action(delegate{menu.Placement=PlacementMode.MousePoint;menu.IsOpen=true;}));}handled=true;}
   return IntPtr.Zero;
  }
  public void Dispose(){if(disposed)return;disposed=true;retry.Stop();menu.IsOpen=false;var data=Data();Notify(2,ref data);registered=false;receiver.RemoveHook(Message);receiver.Dispose();icon.Dispose();}
 }
}
