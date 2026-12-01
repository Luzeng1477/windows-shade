using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Drawing;
using System.Diagnostics;
using System.Linq;
using System.Windows.Threading;
using Forms=System.Windows.Forms;

namespace WindowShade {
 internal sealed class ShadeForm : Forms.Form {
  internal readonly IntPtr Target; internal readonly string RuleId;
  internal ShadeForm(IntPtr target,string ruleId){Target=target;RuleId=ruleId;Text="Window Shade overlay";FormBorderStyle=Forms.FormBorderStyle.None;StartPosition=Forms.FormStartPosition.Manual;ShowInTaskbar=false;BackColor=Color.Black;Opacity=.55;AutoScaleMode=Forms.AutoScaleMode.None;}
  protected override bool ShowWithoutActivation{get{return true;}}
  protected override Forms.CreateParams CreateParams{get{var p=base.CreateParams;p.ExStyle|=0x80000|0x20|0x80|0x08000000;return p;}}
  internal void Follow(Rule rule){
   if(!Native.Usable(Target)){Hide();return;}var bounds=rule.Region(Native.Bounds(Target,rule.ClientOnly));if(bounds.Width<2||bounds.Height<2){Hide();return;}
   double alpha=(double)rule.Darkness/100;if(Math.Abs(Opacity-alpha)>.001)Opacity=alpha;
   bool targetTop=(Native.GetWindowLongPtr(Target,Native.ExStyle).ToInt64()&Native.Topmost)!=0;
   if(TopMost!=targetTop)TopMost=targetTop;
   // Position the hidden form before showing it, so a newly created mask never
   // flashes at the default desktop position.
   if(!Visible){Bounds=bounds;Show();}
   IntPtr previous=Native.GetWindow(Target,3); // GW_HWNDPREV: window immediately above target.
   if(previous==Handle){if(Bounds!=bounds)Native.SetWindowPos(Handle,IntPtr.Zero,bounds.X,bounds.Y,bounds.Width,bounds.Height,Native.NoActivate|Native.NoOwnerZOrder|4);}
   else Native.SetWindowPos(Handle,previous==IntPtr.Zero?(targetTop?new IntPtr(-1):IntPtr.Zero):previous,bounds.X,bounds.Y,bounds.Width,bounds.Height,Native.NoActivate|Native.NoOwnerZOrder);
  }
 }
 internal sealed class ShadeEngine : IDisposable {
  private readonly ObservableCollection<Rule> rules;
  private readonly Dictionary<IntPtr,ShadeForm> shades=new Dictionary<IntPtr,ShadeForm>();
  private readonly Dictionary<IntPtr,Rule> bindings=new Dictionary<IntPtr,Rule>();
  private readonly HashSet<IntPtr> dirty=new HashSet<IntPtr>();
  private readonly DispatcherTimer timer,frameTimer,discoveryTimer;
  private readonly WindowEvents events;
  private readonly Func<List<WindowInfo>> discover;
  private List<WindowInfo> candidates=new List<WindowInfo>();
  private bool disposed,updating,updateAll;
  private readonly Stopwatch lastFrame=Stopwatch.StartNew();
  private DispatcherOperation pendingFrame;
  internal int DiscoveryCount {get;private set;}
  internal int EventBatchCount {get;private set;}
  internal bool EventHooksAvailable {get{return events.Available;}}
  internal Rectangle OverlayBounds(IntPtr target){ShadeForm shade;return shades.TryGetValue(target,out shade)&&shade.Visible?shade.Bounds:Rectangle.Empty;}
  internal IntPtr OverlayHandle(IntPtr target){ShadeForm shade;return shades.TryGetValue(target,out shade)?shade.Handle:IntPtr.Zero;}
  internal bool Paused;internal string EditingRule;internal int ActiveCount;internal string LastError;
  private IntPtr peekTarget;
  internal bool IsPeeking {get{return peekTarget!=IntPtr.Zero;}}
  internal Rule RuleFor(IntPtr target){Rule rule;return bindings.TryGetValue(target,out rule)?rule:null;}
  internal IntPtr PointerTarget(){Native.POINT point;if(!Native.GetCursorPos(out point))return IntPtr.Zero;var h=Native.GetAncestor(Native.WindowFromPoint(point),2);foreach(var shade in shades.Values)if(shade.IsHandleCreated&&shade.Handle==h)return shade.Target;return h;}
  internal void SetPeek(IntPtr target){peekTarget=target;Tick();}
  internal ShadeEngine(ObservableCollection<Rule> rules):this(rules,delegate{return Native.Windows(false);},false){}
  // The alternate source is for isolated integration checks using only test windows.
  internal ShadeEngine(ObservableCollection<Rule> rules,Func<List<WindowInfo>> discover,bool includeOwnEvents){
   this.rules=rules;this.discover=discover;
   frameTimer=new DispatcherTimer(DispatcherPriority.Render){Interval=TimeSpan.FromMilliseconds(16)};
   frameTimer.Tick+=delegate{frameTimer.Stop();if(disposed)return;EventBatchCount++;Flush();};
   discoveryTimer=new DispatcherTimer(DispatcherPriority.Background){Interval=TimeSpan.FromMilliseconds(250)};
   discoveryTimer.Tick+=delegate{discoveryTimer.Stop();Rescan();};
   events=new WindowEvents(OnWindowEvent,includeOwnEvents);
   // Some applications change styles/Z order without emitting useful WinEvents.
   // Verify cached targets at 4 Hz; expensive discovery remains at 1.5 seconds.
   timer=new DispatcherTimer(DispatcherPriority.Background){Interval=TimeSpan.FromMilliseconds(events.Available?250:70)};
   timer.Tick+=delegate{if(Paused||rules.Count==0)return;if((DateTime.UtcNow-lastFallbackDiscovery).TotalMilliseconds>=1500)Rescan();else Tick();};
   timer.Start();Rescan();
  }
  private DateTime lastFallbackDiscovery=DateTime.MinValue;
  private void OnWindowEvent(IntPtr target,uint kind){
   if(disposed||Paused||rules.Count==0)return;
   if(shades.Values.Any(s=>s.IsHandleCreated&&s.Handle==target))return;
   if(kind==3||kind==0x8004){updateAll=true;QueueFrame();}
   if(bindings.ContainsKey(target)){
    dirty.Add(target);QueueFrame();
    if(kind==0x8001||kind==0x8003||kind==0x8017){ShadeForm shade;if(shades.TryGetValue(target,out shade))shade.Hide();}
   }
   // Discovery is debounced independently: moving a window never scans processes.
   if(kind==0x8000||kind==0x8001||kind==0x8002||kind==0x8018){if(!discoveryTimer.IsEnabled)discoveryTimer.Start();}
  }
  private void QueueFrame(){
   if(frameTimer.IsEnabled||pendingFrame!=null)return;
   double delay=16-lastFrame.Elapsed.TotalMilliseconds;
   if(delay<=0){pendingFrame=frameTimer.Dispatcher.BeginInvoke(DispatcherPriority.Render,new Action(delegate{pendingFrame=null;if(disposed)return;EventBatchCount++;Flush();}));}
   else{frameTimer.Interval=TimeSpan.FromMilliseconds(Math.Max(1,delay));frameTimer.Start();}
  }
  internal void Rescan(){if(disposed)return;try{candidates=rules.Count==0?new List<WindowInfo>():discover();DiscoveryCount++;lastFallbackDiscovery=DateTime.UtcNow;Tick();}catch(Exception ex){Fail(ex);}}
  internal IntPtr TargetFor(Rule rule){var found=candidates.Where(rule.Matches).OrderByDescending(w=>w.Handle==rule.PreferredHandle).ThenByDescending(w=>w.Area).FirstOrDefault();return found==null?IntPtr.Zero:found.Handle;}
  internal void Tick(){if(disposed)return;try{
   bindings.Clear();
   foreach(var rule in rules){
    var matches=candidates.Where(rule.Matches).OrderByDescending(w=>w.Handle==rule.PreferredHandle).ThenByDescending(w=>w.Area);
    foreach(var target in (rule.AllWindows?(IEnumerable<WindowInfo>)matches:matches.Take(1))){if(Native.IsWindow(target.Handle)&&!bindings.ContainsKey(target.Handle))bindings.Add(target.Handle,rule);}
   }
   foreach(var h in shades.Keys.ToList()){if(!bindings.ContainsKey(h)||!Native.IsWindow(h)){shades[h].Dispose();shades.Remove(h);}}
   updateAll=true;Flush();
  }catch(Exception ex){Fail(ex);}}
  private void Flush(){if(disposed||updating)return;updating=true;try{
   // Snapshot before touching native windows; queued callbacks may be reentrant.
   var targets=updateAll?bindings.Keys.ToArray():dirty.ToArray();updateAll=false;dirty.Clear();
   foreach(var target in targets){Rule rule;if(!bindings.TryGetValue(target,out rule))continue;ShadeForm shade;
    bool enabled=!Paused&&rule.Enabled&&rule.Darkness>0&&EditingRule!=rule.Id&&target!=peekTarget&&Native.Usable(target);
    if(!shades.TryGetValue(target,out shade)){if(!enabled)continue;shade=new ShadeForm(target,rule.Id);shades.Add(target,shade);}
    if(enabled)shade.Follow(rule);else shade.Hide();
   }
   ActiveCount=0;
   foreach(var rule in rules){int count=bindings.Count(pair=>pair.Value==rule&&shades.ContainsKey(pair.Key)&&shades[pair.Key].Visible);ActiveCount+=count;
    rule.Info=Paused?"已全部暂停":!rule.Enabled?"规则已停用":RuleFor(peekTarget)==rule?"临时看清 · 松键恢复":rule.Darkness==0?"暗度 0% · 无遮罩":count>0?"暗度 "+rule.Darkness+"% · 跟随 "+count+" 个窗口":"等待窗口 / 窗口已最小化";
   }
   LastError=null;
  }catch(Exception ex){Fail(ex);}finally{lastFrame.Restart();updating=false;if(dirty.Count>0||updateAll)QueueFrame();}}
  private void Fail(Exception ex){LastError="窗口跟随异常："+ex.GetType().Name;HideAll();}
  internal void HideAll(){peekTarget=IntPtr.Zero;frameTimer.Stop();if(pendingFrame!=null){pendingFrame.Abort();pendingFrame=null;}dirty.Clear();updateAll=false;foreach(var shade in shades.Values)shade.Hide();ActiveCount=0;}
  public void Dispose(){if(disposed)return;disposed=true;events.Dispose();timer.Stop();HideAll();discoveryTimer.Stop();foreach(var shade in shades.Values)shade.Dispose();shades.Clear();bindings.Clear();dirty.Clear();}
 }
 internal sealed class RegionEditor : Forms.Form {
  private readonly Rectangle targetBounds;internal Rectangle Chosen;internal bool Accepted;
  internal RegionEditor(Rectangle targetBounds,Rectangle initial){this.targetBounds=targetBounds;Text="拖动或缩放蓝框 · 按 Enter 保存 · Esc 取消";StartPosition=Forms.FormStartPosition.Manual;FormBorderStyle=Forms.FormBorderStyle.SizableToolWindow;ShowInTaskbar=false;BackColor=Color.FromArgb(95,125,255);Opacity=.52;TopMost=true;MinimumSize=new Size(80,70);Bounds=initial;KeyPreview=true;}
  protected override void OnKeyDown(Forms.KeyEventArgs e){if(e.KeyCode==Forms.Keys.Enter){Chosen=Rectangle.Intersect(Bounds,targetBounds);Accepted=true;Close();}else if(e.KeyCode==Forms.Keys.Escape){Accepted=false;Close();}base.OnKeyDown(e);}
  protected override void OnFormClosing(Forms.FormClosingEventArgs e){if(!Accepted){/* Closing the editor without Enter cancels. */}base.OnFormClosing(e);}
 }
}
