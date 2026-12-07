namespace WindowShade
{
    internal static class AppDefaults
    {
        internal const int SettingsVersion = 1;
        internal const int MinimumDarkness = 0;
        internal const int MaximumDarkness = 95;
        internal const int Darkness = 55;
        internal const int ForegroundDarkness = 20;
        internal const int BackgroundDarkness = 80;
        internal const int DarknessStep = 5;
        internal const int MinimumStep = 1;
        internal const int MaximumStep = 20;
        internal const double MinimumRegionFraction = 0.03;
        internal const int MinimumSelectedRegionPixels = 10;
        internal const string DataFolder = "data";
        internal const string SettingsFile = "settings.json";
        internal const string BackupSuffix = ".bak";
        internal const string TemporarySuffix = ".tmp";
        internal const string ApplicationFolder = "WindowShade";
    }
}
