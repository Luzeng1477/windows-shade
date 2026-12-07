using System;
using System.Collections.Generic;
using System.IO;

namespace WindowShade
{
    internal sealed class SettingsStore : ISettingsStore
    {
        private bool _preserveBackup;
        private readonly Action<string, Exception> _report;
        internal string DirectoryPath
        {
            get;
        }

        internal string FilePath
        {
            get;
        }

        public string Warning
        {
            get;
            private set;
        }

        public bool IsWriteProtected
        {
            get;
            private set;
        }

        private string BackupPath
        {
            get
            {
                return FilePath + AppDefaults.BackupSuffix;
            }
        }

        internal SettingsStore(string root, Action<string, Exception> report = null)
        {
            _report = report ?? delegate
            {
            };
            DirectoryPath = Path.Combine(root, AppDefaults.DataFolder);
            FilePath = Path.Combine(DirectoryPath, AppDefaults.SettingsFile);
        }

        internal static SettingsStore ForApplication()
        {
            var root = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), AppDefaults.ApplicationFolder);
            var target = new SettingsStore(root, DiagnosticLog.Write);
            try
            {
                target.MigrateFrom(Path.Combine(AppDomain.CurrentDomain.BaseDirectory, AppDefaults.DataFolder, AppDefaults.SettingsFile));
            }
            catch (Exception exception)
            {
                target.Warning = "旧版设置未能自动导入，原文件保留。";
                target._report("settings.migrate", exception);
            }
            return target;
        }

        internal bool MigrateFrom(string legacyFile)
        {
            if (File.Exists(FilePath) || !File.Exists(legacyFile) ||
            string.Equals(Path.GetFullPath(legacyFile), Path.GetFullPath(FilePath), StringComparison.OrdinalIgnoreCase))
            {
                return false;
            }
            SettingsFileCodec.Read(legacyFile);
            Directory.CreateDirectory(DirectoryPath);
            File.Copy(legacyFile, FilePath, false);
            return true;
        }

        internal static Settings ReadImport(string file)
        {
            return SettingsFileCodec.Read(file);
        }

        public Settings Load()
        {
            IsWriteProtected = false;
            _preserveBackup = false;
            if (!File.Exists(FilePath) && !File.Exists(BackupPath))
            {
                return new Settings();
            }
            try
            {
                if (File.Exists(FilePath))
                {
                    return SettingsFileCodec.Read(FilePath);
                }
            }
            catch (NotSupportedException exception)
            {
                // Do not replace a newer format with an older backup.
                return ProtectOriginal(exception);
            }
            catch (Exception exception)
            {
                _report("settings.read", exception);
            }
            try
            {
                var recovered = SettingsFileCodec.Read(BackupPath);
                _preserveBackup = true;
                Warning = "主配置不可用，已从备份恢复；下次保存时会另存原文件。";
                return recovered;
            }
            catch (Exception exception)
            {
                return ProtectOriginal(exception);
            }
        }

        private Settings ProtectOriginal(Exception exception)
        {
            _report("settings.protect", exception);
            IsWriteProtected = true;
            Warning = "配置无法安全读取，已停用自动保存。原配置和备份保持不变，请先备份并修复文件。";
            return new Settings();
        }

        internal void Save(IEnumerable<Rule> rules)
        {
            Save(rules, null);
        }

        public void Save(IEnumerable<Rule> rules, ShortcutOptions shortcuts)
        {
            if (IsWriteProtected)
            {
                throw new InvalidOperationException(Warning);
            }
            Directory.CreateDirectory(DirectoryPath);
            string temporaryPath = FilePath + "." + Guid.NewGuid().ToString("N") + AppDefaults.TemporarySuffix;
            try
            {
                SettingsFileCodec.Write(temporaryPath, new Settings
                {
                    Rules = new List<Rule>(rules),
                    Shortcuts = shortcuts
                });
                if (File.Exists(FilePath))
                {
                    if (_preserveBackup)
                    {
                        // Keep both the last valid backup and the unreadable original.
                        string originalCopy = FilePath + ".unreadable-" + Guid.NewGuid().ToString("N");
                        File.Copy(FilePath, originalCopy, false);
                        File.Replace(temporaryPath, FilePath, null);
                    }
                    else
                    {
                        File.Replace(temporaryPath, FilePath, BackupPath);
                    }
                }
                else
                {
                    File.Move(temporaryPath, FilePath);
                }
                _preserveBackup = false;
            }
            finally
            {
                if (File.Exists(temporaryPath))
                {
                    File.Delete(temporaryPath);
                }
            }
        }
    }
}
