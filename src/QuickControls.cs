using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows.Threading;

namespace WindowShade {
 internal class ShortcutEnvironment {
  internal Func<IntPtr,int,uint,uint,bool> Register=Native.RegisterHotKey;
  internal Action<IntPtr,int> Unregister=delegate(IntPtr h,int id){Native.UnregisterHotKey(h,id);};
  internal Func<int,bool> Down=delegate(int key){return (Native.GetAsyncKeyState(key)&0x8000)!=0;};
  internal Func<IntPtr> Foreground=Native.GetForegroundWindow;
  internal Func<IntPtr> Target;
 }
 internal sealed class QuickControls : IDisposable {
  private readonly IntPtr window;private readonly ShadeEngine engine;private readonly ShortcutEnvironment platform;
  private readonly Action pause,panel,changed;private readonly Action<string> feedback;
  private readonly DispatcherTimer releaseTimer;
  private readonly HashSet<int> registered=new HashSet<int>();
  private IntPtr peekWindow,initialForeground;private bool disposed;
  internal ShortcutOptions Options {get;private set;}
  internal readonly List<string> Status=new List<string>();
  internal QuickControls(IntPtr window,ShadeEngine engine,Action pause,Action panel,Action changed,Action<string> feedback,ShortcutEnvironment platform){
   this.window=window;this.engine=engine;this.pause=pause;this.panel=panel;this.changed=changed;this.feedback=feedback;
   this.platform=platform??new ShortcutEnvironment{Target=engine.PointerTarget};
   releaseTimer=new DispatcherTimer{Interval=TimeSpan.FromMilliseconds(25)};releaseTimer.Tick+=delegate{PollRelease();};
  }
  internal List<string> Apply(ShortcutOptions options){
   var validation=options.Validate();if(validation!=null)throw new ArgumentException(validation);
   Suspend();Options=options.Copy();Status.Clear();var errors=new List<string>();
   for(int i=0;i<Options.Bindings.Length;i++){
    var b=Options.Bindings[i];if(!b.Enabled){Status.Add("已禁用");continue;}
    if(platform.Register(window,10+i,b.Modifiers|0x4000,(uint)b.Key)){registered.Add(10+i);Status.Add("可用");}
    else{Status.Add("被占用或系统不允许");errors.Add(ShortcutOptions.Names[i]+"："+b.Text+"（注册失败）");}
   }
   return errors;
  }
  internal void Suspend(){EndPeek();foreach(var id in registered)platform.Unregister(window,id);registered.Clear();}
  internal bool Handle(int message,IntPtr w){
   if(message==0x2B1||message==0x218){EndPeek();return false;}
   if(message!=0x312||disposed||!registered.Contains(w.ToInt32()))return false;
   int action=w.ToInt32()-10;
   if(action==0){EndPeek();pause();}
   else if(action==1){EndPeek();panel();}
   else if(action==2)BeginPeek();
   else Adjust(action==3?-Options.Step:Options.Step);
   return true;
  }
  private bool Held(HotkeyBinding b){return platform.Down(b.Key)&&((b.Modifiers&2)==0||platform.Down(0x11))&&((b.Modifiers&1)==0||platform.Down(0x12))&&((b.Modifiers&4)==0||platform.Down(0x10))&&((b.Modifiers&8)==0||platform.Down(0x5B)||platform.Down(0x5C));}
  private bool Eligible(IntPtr target){var rule=engine.RuleFor(target);return !engine.Paused&&rule!=null&&rule.Enabled&&engine.EditingRule!=rule.Id&&Native.Usable(target);}
  private void BeginPeek(){
   if(peekWindow!=IntPtr.Zero||!Held(Options.Peek))return;
   var target=platform.Target();if(!Eligible(target)){feedback("请将鼠标移到已启用遮罩的窗口");return;}
   peekWindow=target;initialForeground=platform.Foreground();engine.SetPeek(target);releaseTimer.Start();feedback("临时看清 · 松键恢复");
  }
  internal void PollRelease(){
   if(peekWindow==IntPtr.Zero)return;
   if(!Held(Options.Peek)||platform.Foreground()!=initialForeground||!Eligible(peekWindow)||!engine.IsPeeking)EndPeek();
  }
  internal void EndPeek(){releaseTimer.Stop();peekWindow=IntPtr.Zero;if(engine.IsPeeking)engine.SetPeek(IntPtr.Zero);}
  private void Adjust(int amount){
   var target=platform.Target();if(!Eligible(target)){feedback("请将鼠标移到已启用遮罩的窗口");return;}
   EndPeek();var rule=engine.RuleFor(target);rule.Darkness=Math.Max(0,Math.Min(95,rule.Darkness+amount));engine.Tick();changed();feedback(rule.Name+" · 暗度 "+rule.Darkness+"%");
  }
  public void Dispose(){if(disposed)return;Suspend();disposed=true;}
 }
}
