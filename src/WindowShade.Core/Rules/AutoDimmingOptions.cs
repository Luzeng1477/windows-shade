using System;
using System.Runtime.Serialization;

namespace WindowShade
{
    [DataContract]
    public sealed class AutoDimmingOptions
    {
        [DataMember] public bool Enabled;
        [DataMember] public int ForegroundDarkness = AppDefaults.ForegroundDarkness;
        [DataMember] public int BackgroundDarkness = AppDefaults.BackgroundDarkness;

        public void Normalize()
        {
            ForegroundDarkness = Clamp(ForegroundDarkness);
            BackgroundDarkness = Clamp(BackgroundDarkness);
        }

        public AutoDimmingOptions Copy()
        {
            return new AutoDimmingOptions
            {
                Enabled = Enabled,
                ForegroundDarkness = ForegroundDarkness,
                BackgroundDarkness = BackgroundDarkness
            };
        }

        internal static int Clamp(int darkness)
        {
            return Math.Max(AppDefaults.MinimumDarkness, Math.Min(AppDefaults.MaximumDarkness, darkness));
        }
    }
}
