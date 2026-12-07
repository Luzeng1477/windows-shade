using System;
using System.IO;
using System.Linq;
using Xunit;

namespace WindowShade.Tests
{
    public sealed class SettingsStoreTests : IDisposable
    {
        private readonly string _root = Path.Combine(Path.GetTempPath(), "WindowShade-CoreTests-" + Guid.NewGuid().ToString("N"));
        private SettingsStore CreateStore(string name = "current")
        {
            return new SettingsStore(Path.Combine(_root, name));
        }

        [Fact]
        public void RulesAndShortcutPreferencesRoundTripWithoutRuntimeState()
        {
            var store = CreateStore();
            store.Save(new[]
            {
                new Rule
                {
                    ProcessName = "Test", Darkness = 65
                }
            }, new ShortcutOptions
            {
                Step = 7
            });
            var settings = store.Load();
            Assert.Equal(65, settings.Rules.Single().Darkness);
            Assert.Equal(7, settings.Shortcuts.Step);
            string json = File.ReadAllText(store.FilePath);
            Assert.DoesNotContain("PreferredHandle", json);
            Assert.DoesNotContain("Title", json);
            Assert.DoesNotContain("Info", json);
        }

        [Fact]
        public void LegacyConfigurationHasNoRequiredShortcutField()
        {
            var store = CreateStore();
            store.Save(new[]
            {
                new Rule
                {
                    ProcessName = "Legacy"
                }
            });
            Assert.Null(store.Load().Shortcuts);
        }

        [Fact]
        public void CorruptPrimaryRecoversBackupAndPreservesBothOriginalsOnSave()
        {
            var store = CreateStore();
            store.Save(new[]
            {
                new Rule
                {
                    ProcessName = "ValidBackup", Darkness = 65
                }
            });
            store.Save(new[]
            {
                new Rule
                {
                    ProcessName = "Newer"
                }
            });
            string backup = File.ReadAllText(store.FilePath + ".bak");
            File.WriteAllText(store.FilePath, "broken-primary");
            var recovered = store.Load();
            Assert.False(store.IsWriteProtected);
            Assert.Equal("ValidBackup", recovered.Rules.Single().ProcessName);
            store.Save(recovered.Rules);
            Assert.Equal(backup, File.ReadAllText(store.FilePath + ".bak"));
            string preserved = Directory.GetFiles(store.DirectoryPath, "settings.json.unreadable-*").Single();
            Assert.Equal("broken-primary", File.ReadAllText(preserved));
            Assert.Equal("ValidBackup", store.Load().Rules.Single().ProcessName);
        }

        [Fact]
        public void TwoCorruptFilesPreventAutosaveAndRemainUnchanged()
        {
            var store = CreateStore();
            Directory.CreateDirectory(store.DirectoryPath);
            File.WriteAllText(store.FilePath, "broken-primary");
            File.WriteAllText(store.FilePath + ".bak", "broken-backup");
            Assert.Empty(store.Load().Rules);
            Assert.True(store.IsWriteProtected);
            Assert.Throws<InvalidOperationException>(() => store.Save(Array.Empty<Rule>()));
            Assert.Equal("broken-primary", File.ReadAllText(store.FilePath));
            Assert.Equal("broken-backup", File.ReadAllText(store.FilePath + ".bak"));
        }

        [Fact]
        public void NewerSchemaIsNotReplacedWithAnOlderBackup()
        {
            var store = CreateStore();
            store.Save(new[]
            {
                new Rule
                {
                    ProcessName = "Older"
                }
            });
            store.Save(new[]
            {
                new Rule
                {
                    ProcessName = "Current"
                }
            });
            const string newer = "{\"Version\":99,\"Rules\":[]}";
            File.WriteAllText(store.FilePath, newer);
            store.Load();
            Assert.True(store.IsWriteProtected);
            Assert.Throws<InvalidOperationException>(() => store.Save(Array.Empty<Rule>()));
            Assert.Equal(newer, File.ReadAllText(store.FilePath));
        }

        [Fact]
        public void MissingPrimaryCanRecoverExistingBackup()
        {
            var store = CreateStore();
            store.Save(new[]
            {
                new Rule
                {
                    ProcessName = "Backup"
                }
            });
            store.Save(new[]
            {
                new Rule
                {
                    ProcessName = "Primary"
                }
            });
            File.Delete(store.FilePath);
            Assert.Equal("Backup", store.Load().Rules.Single().ProcessName);
        }

        [Fact]
        public void InvalidMigrationDoesNotCreateDestination()
        {
            var source = CreateStore("source");
            Directory.CreateDirectory(source.DirectoryPath);
            File.WriteAllText(source.FilePath, "invalid");
            var destination = CreateStore();
            Assert.ThrowsAny<Exception>(() => destination.MigrateFrom(source.FilePath));
            Assert.False(File.Exists(destination.FilePath));
        }

        [Fact]
        public void MigrationDoesNotOverwriteExistingPreferences()
        {
            var source = CreateStore("source");
            source.Save(new[]
            {
                new Rule
                {
                    ProcessName = "Legacy"
                }
            });
            var destination = CreateStore();
            destination.Save(new[]
            {
                new Rule
                {
                    ProcessName = "Keep"
                }
            });
            Assert.False(destination.MigrateFrom(source.FilePath));
            Assert.Equal("Keep", destination.Load().Rules.Single().ProcessName);
            Assert.True(File.Exists(source.FilePath));
        }

        public void Dispose()
        {
            string expectedRoot = Path.GetFullPath(Path.GetTempPath());
            if (!_root.StartsWith(expectedRoot, StringComparison.OrdinalIgnoreCase))
            {
                throw new InvalidOperationException("Unexpected test directory.");
            }
            if (Directory.Exists(_root))
            {
                Directory.Delete(_root, true);
            }
        }
    }
}
