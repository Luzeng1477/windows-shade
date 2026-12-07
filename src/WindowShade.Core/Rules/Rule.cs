using System;
using System.Drawing;
using System.Runtime.Serialization;

namespace WindowShade
{
    [DataContract]
    public class Rule
    {
        [DataMember] public string Id = Guid.NewGuid().ToString("N");
        [DataMember] public string ProcessName = "";
        [DataMember] public string ExecutablePath = "";
        [DataMember] public string WindowClass = "";
        [DataMember] public string DisplayName = "";
        [DataMember] public int Darkness = AppDefaults.Darkness;
        [DataMember(EmitDefaultValue = false)] public AutoDimmingOptions AutoDimming;
        [DataMember] public bool Enabled = true;
        [DataMember] public bool AllWindows = false;
        [DataMember] public bool ClientOnly = false;
        [DataMember] public double X = 0;
        [DataMember] public double Y = 0;
        [DataMember] public double Width = 1;
        [DataMember] public double Height = 1;
        internal bool Matches(WindowDescriptor window)
        {
            if (!String.Equals(ProcessName, window.ProcessName, StringComparison.OrdinalIgnoreCase))
            {
                return false;
            }
            if (!String.IsNullOrEmpty(ExecutablePath) && !String.IsNullOrEmpty(window.Path) && !String.Equals(ExecutablePath, window.Path, StringComparison.OrdinalIgnoreCase))
            {
                return false;
            }
            return AllWindows || String.IsNullOrEmpty(WindowClass) || WindowClass == window.ClassName;
        }

        public void Normalize()
        {
            AutoDimming?.Normalize();
            Darkness = Math.Max(AppDefaults.MinimumDarkness, Math.Min(AppDefaults.MaximumDarkness, Darkness));
            Width = Clamp(Width, AppDefaults.MinimumRegionFraction, 1);
            Height = Clamp(Height, AppDefaults.MinimumRegionFraction, 1);
            X = Clamp(X, 0, 1 - Width);
            Y = Clamp(Y, 0, 1 - Height);
        }

        public static double Clamp(double value, double min, double max)
        {
            if (Double.IsNaN(value) || Double.IsInfinity(value))
            {
                return min;
            }
            return Math.Max(min, Math.Min(max, value));
        }

        public int EffectiveDarkness(bool foreground)
        {
            return AutoDimmingOptions.Clamp(AutoDimming?.Enabled == true
                ? (foreground ? AutoDimming.ForegroundDarkness : AutoDimming.BackgroundDarkness)
                : Darkness);
        }

        public int AdjustDarkness(bool foreground, int amount)
        {
            int value = AutoDimmingOptions.Clamp(EffectiveDarkness(foreground) + amount);
            if (AutoDimming?.Enabled == true)
            {
                if (foreground)
                {
                    AutoDimming.ForegroundDarkness = value;
                }
                else
                {
                    AutoDimming.BackgroundDarkness = value;
                }
            }
            else
            {
                Darkness = value;
            }
            return value;
        }

        public Rectangle Region(Rectangle bounds)
        {
            Normalize();
            int x = bounds.Left + (int)Math.Round(X * bounds.Width), y = bounds.Top + (int)Math.Round(Y * bounds.Height);
            int width = Math.Max(1, (int)Math.Round(Width * bounds.Width)), height = Math.Max(1, (int)Math.Round(Height * bounds.Height));
            return Rectangle.Intersect(bounds, new Rectangle(x, y, width, height));
        }

        public void SetRegion(Rectangle selected, Rectangle bounds)
        {
            if (bounds.Width < 1 || bounds.Height < 1)
            {
                return;
            }
            var r = Rectangle.Intersect(selected, bounds);
            if (r.Width < AppDefaults.MinimumSelectedRegionPixels || r.Height < AppDefaults.MinimumSelectedRegionPixels)
            {
                return;
            }
            X = (double)(r.X - bounds.X) / bounds.Width;
            Y = (double)(r.Y - bounds.Y) / bounds.Height;
            Width = (double)r.Width / bounds.Width;
            Height = (double)r.Height / bounds.Height;
            Normalize();
        }
    }
}
