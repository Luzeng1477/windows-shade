using System;
using System.Drawing;
using System.Windows.Threading;
using Forms = System.Windows.Forms;

namespace WindowShade
{
    internal sealed class QuickFeedback : Forms.Form
    {
        private readonly Forms.Label _label;
        private readonly DispatcherTimer _timer;
        internal QuickFeedback()
        {
            FormBorderStyle = Forms.FormBorderStyle.None;
            ShowInTaskbar = false;
            StartPosition = Forms.FormStartPosition.Manual;
            AutoScaleMode = Forms.AutoScaleMode.None;
            Size = new Size(320, 52);
            BackColor = Color.FromArgb(37, 50, 73);
            Opacity = .95;
            _label = new Forms.Label
            {
                Dock = Forms.DockStyle.Fill,
                TextAlign = ContentAlignment.MiddleCenter,
                ForeColor = Color.White,
                Font = new Font("Microsoft YaHei UI", 11),
                Padding = new Forms.Padding(8)
            };
            Controls.Add(_label);
            _timer = new DispatcherTimer
            {
                Interval = AppTimings.Milliseconds(AppTimings.FeedbackMilliseconds)
            };
            _timer.Tick += delegate
            {
                _timer.Stop();
                Hide();
            };
        }

        protected override bool ShowWithoutActivation
        {
            get
            {
                return true;
            }
        }

        protected override Forms.CreateParams CreateParams
        {
            get
            {
                var p = base.CreateParams;
                p.ExStyle |= NativeWindowStyles.ToolWindow | NativeWindowStyles.Transparent | NativeWindowStyles.NoActivate;
                return p;
            }
        }

        internal void Present(string message)
        {
            _label.Text = message;
            Native.POINT p;
            Native.GetCursorPos(out p);
            var area = Forms.Screen.FromPoint(new Point(p.X, p.Y)).WorkingArea;
            Location = new Point(Math.Max(area.Left, area.Right - Width - 24), Math.Max(area.Top, area.Bottom - Height - 24));
            Show();
            Native.SetWindowPos(Handle, NativeWindowOptions.Topmost, Left, Top, Width, Height, Native.NoActivate);
            _timer.Stop();
            _timer.Start();
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing)
            {
                _timer.Stop();
                _label.Font.Dispose();
            }
            base.Dispose(disposing);
        }
    }
}
