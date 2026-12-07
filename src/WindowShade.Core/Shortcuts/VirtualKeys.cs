namespace WindowShade
{
    // Windows virtual-key identifiers are protocol constants, not user configuration.
    internal static class VirtualKeys
    {
        internal const int Shift = 0x10;
        internal const int Control = 0x11;
        internal const int Alt = 0x12;
        internal const int Space = 0x20;
        internal const int PageUp = 0x21;
        internal const int PageDown = 0x22;
        internal const int End = 0x23;
        internal const int Home = 0x24;
        internal const int Left = 0x25;
        internal const int Up = 0x26;
        internal const int Right = 0x27;
        internal const int Down = 0x28;
        internal const int Digit0 = 0x30;
        internal const int Digit9 = 0x39;
        internal const int LetterA = 0x41;
        internal const int LetterZ = 0x5A;
        internal const int LeftWindows = 0x5B;
        internal const int RightWindows = 0x5C;
        internal const int F1 = 0x70;
        internal const int F8 = 0x77;
        internal const int F9 = 0x78;
        internal const int F10 = 0x79;
        internal const int F24 = 0x87;
    }
    internal static class ModifierMasks
    {
        internal const uint Alt = 0x0001;
        internal const uint Control = 0x0002;
        internal const uint Shift = 0x0004;
        internal const uint Windows = 0x0008;
        internal const uint Supported = Alt | Control | Shift | Windows;
        internal const uint Required = Alt | Control;
        internal const uint Default = Alt | Control;
    }
    internal enum ShortcutAction
    {
        Pause,
        Panel,
        Peek,
        Lighter,
        Darker
    }
}
