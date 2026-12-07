using System;

namespace WindowShade
{
    internal static class WindowMessages
    {
        internal const int Hotkey = 0x0312;
        internal const int SessionChange = 0x02B1;
        internal const int PowerBroadcast = 0x0218;
        internal const int ContextMenu = 0x007B;
        internal const int LeftButtonUp = 0x0202;
        internal const int RightButtonUp = 0x0205;
        internal const int TrayCallback = 0x802A;
        // WM_APP + application-owned notification ID.
        internal const int NotificationSelect = 0x0400;
        internal const int NotificationKeySelect = 0x0401;
        internal const int LowWordMask = 0xFFFF;
    }
    internal static class NativeWindowStyles
    {
        internal const int Layered = 0x00080000;
        internal const int Transparent = 0x00000020;
        internal const int ToolWindow = 0x00000080;
        internal const int NoActivate = 0x08000000;
        internal const int Popup = unchecked((int)0x80000000);
    }
    internal static class NativeWindowOptions
    {
        internal const uint OwnerWindow = 4;
        internal const int ExtendedStyleIndex = -20;
        internal const long TopmostStyle = 0x00000008;
        internal const uint NoZOrder = 0x0004;
        internal const uint NoActivate = 0x0010;
        internal const uint NoOwnerZOrder = 0x0200;
        internal const uint NoSendChanging = 0x0400;
        internal const uint PreviousWindow = 3;
        internal const uint RootAncestor = 2;
        internal const int DwmExtendedFrameBounds = 9;
        internal const int DwmCloaked = 14;
        internal const int NativeBooleanBytes = 4;
        internal const uint NoRepeat = 0x4000;
        internal const int KeyDownMask = 0x8000;
        internal const int FirstHotkeyId = 10;
        internal const uint CurrentSession = 0;
        internal const int ShowWithoutActivation = 4;
        internal static readonly IntPtr Topmost = new IntPtr(-1);
    }
    internal static class WindowEventIds
    {
        internal const uint Foreground = 0x0003;
        internal const uint MoveSizeStart = 0x000A;
        internal const uint MoveSizeEnd = 0x000B;
        internal const uint MinimizeStart = 0x0010;
        internal const uint MinimizeEnd = 0x0011;
        internal const uint Create = 0x8000;
        internal const uint Destroy = 0x8001;
        internal const uint Show = 0x8002;
        internal const uint Hide = 0x8003;
        internal const uint Reorder = 0x8004;
        internal const uint LocationChange = 0x800B;
        internal const uint Cloaked = 0x8017;
        internal const uint Uncloaked = 0x8018;
        internal const uint OutOfContext = 0;
        internal const uint SkipOwnProcess = 2;
        internal const int WindowObject = 0;
        internal const int SelfChild = 0;
    }
    internal static class TrayOptions
    {
        internal const uint Add = 0;
        internal const uint Modify = 1;
        internal const uint Delete = 2;
        internal const uint SetVersion = 4;
        internal const uint Version4 = 4;
        internal const uint IconId = 1;
        internal const uint MessageFlag = 0x0001;
        internal const uint IconFlag = 0x0002;
        internal const uint TipFlag = 0x0004;
        internal const uint InfoFlag = 0x0010;
        internal const uint GuidFlag = 0x0020;
        internal const uint ShowTipFlag = 0x0080;
        internal const uint InformationIcon = 1;
        internal const int TipCapacity = 128;
        internal const int InfoCapacity = 256;
        internal const int InfoTitleCapacity = 64;
    }
}
