using System;
using System.Drawing;
using Forms = System.Windows.Forms;

namespace WindowShade
{
    internal sealed class ShadeForm : Forms.Form
    {
        internal readonly IntPtr Target;
        internal readonly string RuleId;
        internal int PositionError;
        internal ShadeForm(IntPtr target, string ruleId)
        {
            Target = target;
            RuleId = ruleId;
            Text = "Window Shade overlay";
            FormBorderStyle = Forms.FormBorderStyle.None;
            StartPosition = Forms.FormStartPosition.Manual;
            ShowInTaskbar = false;
            BackColor = Color.Black;
            Opacity = AppDefaults.Darkness / WindowGeometry.PercentScale;
            AutoScaleMode = Forms.AutoScaleMode.None;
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
                p.ExStyle |= NativeWindowStyles.Layered | NativeWindowStyles.Transparent | NativeWindowStyles.ToolWindow | NativeWindowStyles.NoActivate;
                return p;
            }
        }

        internal void Follow(RuleViewModel rule, int darkness)
        {
            PositionError = 0;
            if (!Native.Usable(Target))
            {
                Hide();
                return;
            }
            var bounds = rule.Region(Native.Bounds(Target, rule.ClientOnly));
            if (bounds.Width < WindowGeometry.MinimumOverlaySize || bounds.Height < WindowGeometry.MinimumOverlaySize)
            {
                Hide();
                return;
            }
            double alpha = darkness / WindowGeometry.PercentScale;
            if (Math.Abs(Opacity - alpha) > .001)
            {
                Opacity = alpha;
            }
            bool targetTop = (Native.GetWindowLongPtr(Target, Native.ExStyle).ToInt64() & Native.Topmost) != 0;
            if (TopMost != targetTop)
            {
                TopMost = targetTop;
            }
            // Position the hidden form before showing it, so a newly created mask never
            // flashes at the default desktop position.
            if (!Visible)
            {
                Bounds = bounds;
                Show();
            }
            IntPtr previous = Native.GetWindow(Target, NativeWindowOptions.PreviousWindow);
            // GW_HWNDPREV: window immediately above target.
            bool positioned = true;
            if (previous == Handle)
            {
                if (Bounds != bounds)
                {
                    positioned = Native.SetWindowPos(Handle, IntPtr.Zero, bounds.X, bounds.Y, bounds.Width, bounds.Height, Native.NoActivate | Native.NoOwnerZOrder | NativeWindowOptions.NoZOrder);
                }
            }
            else
            {
                positioned = Native.SetWindowPos(Handle, previous == IntPtr.Zero ? (targetTop ? NativeWindowOptions.Topmost : IntPtr.Zero) : previous, bounds.X, bounds.Y, bounds.Width, bounds.Height, Native.NoActivate | Native.NoOwnerZOrder);
            }
            if (!positioned)
            {
                int error = System.Runtime.InteropServices.Marshal.GetLastWin32Error();
                PositionError = error == 0 ? -1 : error;
                Hide();
            }
        }
    }
}
