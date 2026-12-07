using System;
using System.Collections.Generic;

namespace WindowShade
{
    internal static class TrayMenuDefaults
    {
        internal static readonly IReadOnlyList<int> DarknessPresets = Array.AsReadOnly(new[] { AppDefaults.MinimumDarkness, 20, 40, 60, 80, AppDefaults.MaximumDarkness });
        internal const double MaximumMenuHeight = 480;
        internal const double RuleHeaderWidth = 260;
    }
}
