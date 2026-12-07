using System;
using System.Linq;
using System.Threading;
using System.Windows;
using System.Windows.Threading;

namespace WindowShade
{
    internal static class Program
    {
        [STAThread]
        private static int Main(string[] args)
        {
            if (args.Length >= 2 && args[0] == "--import-settings")
            {
                try
                {
                    SettingsStore.ForApplication().MigrateFrom(args[1]);
                    return 0;
                }
                catch
                {
                    return 2;
                }
            }
            try
            {
                var app = new System.Windows.Application();
                app.ShutdownMode = ShutdownMode.OnExplicitShutdown;
                if (args.Contains("--demo"))
                {
                    var demo = DemoWindowFactory.Create();
                    app.ShutdownMode = ShutdownMode.OnMainWindowClose;
                    app.Run(demo);
                    return 0;
                }
                bool first;
                using (var mutex = new Mutex(true, ApplicationIdentity.MutexName, out first))
                {
                    if (!first)
                    {
                        System.Windows.MessageBox.Show("窗影正在后台运行。请在右下角通知区域（也可能在上箭头展开区）点击窗影图标打开；右键图标可以暂停或退出。", "窗影");
                        return 0;
                    }
                    var controller = new ApplicationController(app, args.Contains("--tray"));
                    app.DispatcherUnhandledException += delegate (object sender, DispatcherUnhandledExceptionEventArgs e)
                    {
                        controller.EmergencyPause();
                        System.Windows.MessageBox.Show("已暂停遮罩。程序遇到错误：" + e.Exception.Message, "窗影");
                        e.Handled = true;
                    };
                    try
                    {
                        app.Run();
                    }
                    finally
                    {
                        controller.Dispose();
                    }
                }
                return 0;
            }
            catch (Exception ex)
            {
                System.Windows.MessageBox.Show("窗影无法启动：" + ex.Message, "窗影");
                return 1;
            }
        }
    }
}
