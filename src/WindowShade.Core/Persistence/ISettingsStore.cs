using System.Collections.Generic;

namespace WindowShade
{
    internal interface ISettingsStore
    {
        string Warning
        {
            get;
        }
        bool IsWriteProtected
        {
            get;
        }
        Settings Load();
        void Save(IEnumerable<Rule> rules, ShortcutOptions shortcuts);
    }
}
