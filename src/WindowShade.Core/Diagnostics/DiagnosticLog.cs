using System;
using System.Collections.Generic;
using System.IO;

namespace WindowShade
{
    internal static class DiagnosticLog
    {
        private const long MaximumLogBytes = 512 * 1024;
        private const int RepeatedErrorIntervalSeconds = 5;
        private static readonly Dictionary<string, DateTime> s_lastWrite = new Dictionary<string, DateTime>();
        private static readonly object s_sync = new object();
        internal static void Write(string operation, Exception exception)
        {
            // Do not include exception messages, window titles, input, or configuration contents.
            try
            {
                lock (s_sync)
                {
                    string key = operation + ":" + exception.GetType().FullName + ":" + exception.HResult;
                    DateTime previousWrite;
                    if (s_lastWrite.TryGetValue(key, out previousWrite) &&
                    (DateTime.UtcNow - previousWrite).TotalSeconds < RepeatedErrorIntervalSeconds)
                    {
                        return;
                    }

                    s_lastWrite[key] = DateTime.UtcNow;
                    string directory = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), AppDefaults.ApplicationFolder, "logs");
                    Directory.CreateDirectory(directory);
                    string path = Path.Combine(directory, "diagnostics.log");
                    if (File.Exists(path) && new FileInfo(path).Length > MaximumLogBytes)
                    {
                        string previous = path + AppDefaults.BackupSuffix;
                        if (File.Exists(previous))
                        {
                            File.Delete(previous);
                        }
                        File.Move(path, previous);
                    }
                    string entry = string.Format("{0:O} {1} {2} HRESULT=0x{3:X8}{4}{5}{4}", DateTime.UtcNow, operation, exception.GetType().FullName, exception.HResult, Environment.NewLine, exception.StackTrace);
                    File.AppendAllText(path, entry);
                }
            }
            catch
            {
                // Logging must never prevent pause, cleanup, or configuration protection.
            }
        }
    }
}
