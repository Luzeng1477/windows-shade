using System;

namespace WindowShade
{
    internal class WindowInfo : WindowDescriptor
    {
        public IntPtr Handle;
        public int ProcessId;
        public string Title;
        public long Area;
        internal TargetPermission? Permission;
        public override string ToString()
        {
            return ProcessName + "  ·  " + Title;
        }
    }
}
