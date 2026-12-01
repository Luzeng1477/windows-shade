using System;
using System.Drawing;
using System.Windows.Threading;
using Forms=System.Windows.Forms;

namespace WindowShade {
 internal sealed class QuickFeedback : Forms.Form {
  private readonly Forms.Label label;private readonly DispatcherTimer timer;
  internal QuickFeedback(){FormBorderStyle=Forms.FormBorderStyle.None;ShowInTaskbar=false;StartPosition=Forms.FormStartPosition.Manual;AutoScaleMode=Forms.AutoScaleMode.None;Size=new Size(320,52);BackColor=Color.FromArgb(37,50,73);Opacity=.95;
   label=new Forms.Label{Dock=Forms.DockStyle.Fill,TextAlign=ContentAlignment.MiddleCenter,ForeColor=Color.White,Font=new Font("Microsoft YaHei UI",11),Padding=new Forms.Padding(8)};Controls.Add(label);
   timer=new DispatcherTimer{Interval=TimeSpan.FromMilliseconds(1000)};timer.Tick+=delegate{timer.Stop();Hide();};
  }
  protected override bool ShowWithoutActivation {get{return true;}}
  protected override Forms.CreateParams CreateParams {get{var p=base.CreateParams;p.ExStyle|=0x80|0x20|0x08000000;return p;}}
  internal void Present(string message){label.Text=message;Native.POINT p;Native.GetCursorPos(out p);var area=Forms.Screen.FromPoint(new Point(p.X,p.Y)).WorkingArea;Location=new Point(Math.Max(area.Left,area.Right-Width-24),Math.Max(area.Top,area.Bottom-Height-24));Show();Native.SetWindowPos(Handle,new IntPtr(-1),Left,Top,Width,Height,Native.NoActivate);timer.Stop();timer.Start();}
  protected override void Dispose(bool disposing){if(disposing){timer.Stop();label.Font.Dispose();}base.Dispose(disposing);}
 }
}
