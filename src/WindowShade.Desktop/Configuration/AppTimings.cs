using System;

namespace WindowShade
{
    internal static class AppTimings
    {
        internal const int FrameMilliseconds = 16;
        internal const int CachedWindowCheckMilliseconds = 250;
        internal const int WindowDiscoveryMilliseconds = 1500;
        internal const int FallbackFollowMilliseconds = 70;
        internal const int KeyReleaseMilliseconds = 25;
        internal const int SaveDebounceMilliseconds = 500;
        internal const int StatusRefreshMilliseconds = 350;
        internal const int TrayRetrySeconds = 5;
        internal const int TrayTipMilliseconds = 3000;
        internal const int FeedbackMilliseconds = 1000;
        internal static TimeSpan Milliseconds(int value)
        {
            return TimeSpan.FromMilliseconds(value);
        }
    }
}
