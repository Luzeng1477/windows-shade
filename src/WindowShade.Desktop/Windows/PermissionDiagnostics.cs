using System;
using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Security.Principal;

namespace WindowShade
{
    internal enum TargetPermission
    {
        Normal, Higher, AccessDenied, Unknown
    }

    internal static class PermissionDiagnostics
    {
        private const uint ProcessQueryLimitedInformation = 0x1000;
        private const uint TokenQuery = 0x8;
        private const int TokenElevation = 20;
        private const int AccessDenied = 5;
        internal static readonly bool IsElevated = ReadCurrentElevation();
        internal const string RestartInstructions = "请右键右下角窗影托盘图标，选择“退出窗影”，然后右键窗影快捷方式，选择“以管理员身份运行”，并由你确认系统提示。";

        private static bool ReadCurrentElevation()
        {
            using (var identity = WindowsIdentity.GetCurrent())
            {
                return new WindowsPrincipal(identity).IsInRole(WindowsBuiltInRole.Administrator);
            }
        }

        [DllImport("kernel32.dll", SetLastError = true)] private static extern IntPtr OpenProcess(uint access, bool inherit, int processId);
        [DllImport("advapi32.dll", SetLastError = true)] private static extern bool OpenProcessToken(IntPtr process, uint access, out IntPtr token);
        [DllImport("advapi32.dll", SetLastError = true)] private static extern bool GetTokenInformation(IntPtr token, int kind, out int value, int size, out int returned);
        [DllImport("kernel32.dll")] private static extern bool CloseHandle(IntPtr handle);

        internal static TargetPermission Inspect(int processId)
        {
            if (processId <= 0 || processId == Process.GetCurrentProcess().Id)
            {
                return TargetPermission.Normal;
            }

            IntPtr process = OpenProcess(ProcessQueryLimitedInformation, false, processId);
            IntPtr token = IntPtr.Zero;
            if (process == IntPtr.Zero)
            {
                return QueryFailure();
            }

            try
            {
                if (!OpenProcessToken(process, TokenQuery, out token))
                {
                    return QueryFailure();
                }

                int elevated, size;
                if (!GetTokenInformation(token, TokenElevation, out elevated, sizeof(int), out size))
                {
                    return QueryFailure();
                }

                return elevated != 0 && !IsElevated ? TargetPermission.Higher : TargetPermission.Normal;
            }
            finally
            {
                if (token != IntPtr.Zero)
                {
                    CloseHandle(token);
                }

                CloseHandle(process);
            }
        }

        private static TargetPermission QueryFailure()
        {
            return Marshal.GetLastWin32Error() == AccessDenied ? TargetPermission.AccessDenied : TargetPermission.Unknown;
        }

        internal static string Guidance(TargetPermission permission)
        {
            if (permission == TargetPermission.Higher)
            {
                return "目标软件以管理员权限运行，当前窗影权限不足。" + RestartInstructions;
            }

            if (permission == TargetPermission.AccessDenied)
            {
                return IsElevated ? "目标进程拒绝访问；窗影已以管理员身份运行，目标可能受保护，遮罩效果无法确认。" : "目标进程访问受限，可能存在权限差异或进程保护。如果遮罩未生效，" + RestartInstructions;
            }

            return null;
        }

        internal static string PositionFailure(int error)
        {
            return error == AccessDenied ? Guidance(TargetPermission.AccessDenied) : "遮罩定位失败（Windows 错误 " + error + "），未计入正在跟随的窗口。";
        }
    }
}
