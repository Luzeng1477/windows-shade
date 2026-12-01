using System.Collections.Generic;
using System.Runtime.Serialization;

namespace WindowShade
{
    [DataContract]
    internal class Settings
    {
        [DataMember] public int Version = AppDefaults.SettingsVersion;
        [DataMember] public List<Rule> Rules = new List<Rule>();
        [DataMember(EmitDefaultValue = false)] public ShortcutOptions Shortcuts;
    }
}
