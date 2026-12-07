using System;

namespace WindowShade
{
    internal static class DesktopTestProgram
    {
        [STAThread]
        private static int Main(string[] args)
        {
            if (args.Length != 1)
            {
                return 2;
            }
            switch (args[0])
            {
                case "--self-test":
                    return BasicSelfTest.Run();
                case "--tray-self-test":
                    return TraySelfTest.Run();
                case "--follow-self-test":
                    return FollowSelfTest.Run();
                case "--shortcut-self-test":
                    return ShortcutSelfTest.Run();
                default:
                    return 2;
            }
        }
    }
}
