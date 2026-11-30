using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Drawing;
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
   if(!Visible)Show();
   IntPtr previous=Native.GetWindow(Target,3); // GW_HWNDPREV: window immediately above target.
   if(previous==Handle){if(Bounds!=bounds)Native.SetWindowPos(Handle,IntPtr.Zero,bounds.X,bounds.Y,bounds.Width,bounds.Height,Native.NoActivate|Native.NoOwnerZOrder|4);}
   else Native.SetWindowPos(Handle,previous==IntPtr.Zero?(targetTop?new IntPtr(-1):IntPtr.Zero):previous,bounds.X,bounds.Y,bounds.Width,bounds.Height,Native.NoActivate|Native.NoOwnerZOrder);
  }
 }
 internal sealed class ShadeEngine : IDisposable {
  private readonly ObservableCollection<Rule> rules;private readonly Dictionary<IntPtr,ShadeForm> shades=new Dictionary<IntPtr,ShadeForm>();private readonly DispatcherTimer timer;private List<WindowInfo> candidates=new List<WindowInfo>();private DateTime lastDiscovery=DateTime.MinValue;
  internal bool Paused;internal string EditingRule;internal int ActiveCount;internal string LastError;
  internal ShadeEngine(ObservableCollection<Rule> rules){this.rules=rules;timer=new DispatcherTimer{Interval=TimeSpan.FromMilliseconds(70)};timer.Tick+=delegate{Tick();};timer.Start();}
  internal void Rescan(){lastDiscovery=DateTime.MinValue;Tick();}
  internal IntPtr TargetFor(Rule rule){var found=candidates.Where(rule.Matches).OrderByDescending(w=>w.Handle==rule.PreferredHandle).ThenByDescending(w=>w.Area).FirstOrDefault();return found==null?IntPtr.Zero:found.Handle;}
  internal void Tick(){try{
   if((DateTime.UtcNow-lastDiscovery).TotalMilliseconds>800){candidates=Native.Windows(false);lastDiscovery=DateTime.UtcNow;}
   var desired=new HashSet<IntPtr>();ActiveCount=0;
   foreach(var rule in rules){int count=0;var matches=candidates.Where(rule.Matches).OrderByDescending(w=>w.Handle==rule.PreferredHandle).ThenByDescending(w=>w.Area);IEnumerable<WindowInfo> targets=rule.AllWindows?matches:matches.Take(1);
    foreach(var target in targets){if(!Native.IsWindow(target.Handle))continue;desired.Add(target.Handle);ShadeForm shade;
     if(!shades.TryGetValue(target.Handle,out shade)){if(Paused||!rule.Enabled||rule.Darkness==0||EditingRule==rule.Id)continue;shade=new ShadeForm(target.Handle,rule.Id);shades[target.Handle]=shade;}
     if(Paused||!rule.Enabled||rule.Darkness==0||EditingRule==rule.Id){shade.Hide();continue;}
     shade.Follow(rule);if(shade.Visible){count++;ActiveCount++;}
    }
    rule.Info=Paused?"已全部暂停":!rule.Enabled?"规则已停用":rule.Darkness==0?"暗度 0% · 无遮罩":count>0?"暗度 "+rule.Darkness+"% · 跟随 "+count+" 个窗口":"等待窗口 / 窗口已最小化";
   }
   foreach(var h in shades.Keys.ToList()){if(!desired.Contains(h)||!Native.IsWindow(h)){shades[h].Dispose();shades.Remove(h);}}
  }catch(Exception ex){LastError="窗口跟随异常："+ex.GetType().Name;foreach(var shade in shades.Values)shade.Hide();}}
  internal void HideAll(){foreach(var shade in shades.Values)shade.Hide();ActiveCount=0;}
  public void Dispose(){timer.Stop();foreach(var shade in shades.Values)shade.Dispose();shades.Clear();}
 }
 internal sealed class RegionEditor : Forms.Form {
  private readonly Rectangle targetBounds;internal Rectangle Chosen;internal bool Accepted;
  internal RegionEditor(Rectangle targetBounds,Rectangle initial){this.targetBounds=targetBounds;Text="拖动或缩放蓝框 · 按 Enter 保存 · Esc 取消";StartPosition=Forms.FormStartPosition.Manual;FormBorderStyle=Forms.FormBorderStyle.SizableToolWindow;ShowInTaskbar=false;BackColor=Color.FromArgb(95,125,255);Opacity=.52;TopMost=true;MinimumSize=new Size(80,70);Bounds=initial;KeyPreview=true;}
  protected override void OnKeyDown(Forms.KeyEventArgs e){if(e.KeyCode==Forms.Keys.Enter){Chosen=Rectangle.Intersect(Bounds,targetBounds);Accepted=true;Close();}else if(e.KeyCode==Forms.Keys.Escape){Accepted=false;Close();}base.OnKeyDown(e);}
  protected override void OnFormClosing(Forms.FormClosingEventArgs e){if(!Accepted){/* Closing the editor without Enter cancels. */}base.OnFormClosing(e);}
 }
}
