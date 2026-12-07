using System;

namespace WindowShade
{
    internal static class ApplicationIdentity
    {
        // Keep these stable across upgrades: changing them can create duplicate instances/icons.
        internal const string MutexName = "Local\\WindowShade.Portable.v1";
        internal const string Title = "窗影";
        internal const string ProductTitle = "窗影 · Window Shade";
        internal static readonly Guid TrayId = new Guid("CAEF696C-231A-421D-A952-7CC15024FB92");
    }
    internal static class ApplicationResources
    {
        internal const string MainWindow = "MainWindow.xaml";
        internal const string Icon = "WindowShade.ico";
        internal const string Image = "WindowShade.png";
    }
}
