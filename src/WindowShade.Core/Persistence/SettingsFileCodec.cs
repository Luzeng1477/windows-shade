using System;
using System.IO;
using System.Runtime.Serialization.Json;

namespace WindowShade
{
    internal static class SettingsFileCodec
    {
        private const long MaximumFileBytes = 1024 * 1024;
        internal static Settings Read(string path)
        {
            using (var stream = File.OpenRead(path))
            {
                if (stream.Length > MaximumFileBytes)
                {
                    throw new InvalidDataException("配置文件过大。");
                }
                var result = (Settings)new DataContractJsonSerializer(typeof(Settings)).ReadObject(stream);
                if (result == null || result.Rules == null)
                {
                    throw new InvalidDataException("配置文件结构无效。");
                }
                if (result.Version != AppDefaults.SettingsVersion)
                {
                    throw new NotSupportedException("配置版本不受支持，请使用对应版本的窗影。");
                }
                result.Rules.RemoveAll(rule => rule == null || string.IsNullOrWhiteSpace(rule.ProcessName));
                foreach (Rule rule in result.Rules)
                {
                    rule.Normalize();
                    if (string.IsNullOrEmpty(rule.Id))
                    {
                        rule.Id = Guid.NewGuid().ToString("N");
                    }
                    if (string.IsNullOrEmpty(rule.DisplayName))
                    {
                        rule.DisplayName = rule.ProcessName;
                    }
                }
                return result;
            }
        }

        internal static void Write(string path, Settings settings)
        {
            using (var stream = new FileStream(path, FileMode.CreateNew, FileAccess.Write, FileShare.None))
            {
                new DataContractJsonSerializer(typeof(Settings)).WriteObject(stream, settings);
                stream.Flush(true);
            }
        }
    }
}
