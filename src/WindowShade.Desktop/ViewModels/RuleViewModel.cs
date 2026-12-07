using System;
using System.ComponentModel;

namespace WindowShade
{
    /// <summary>Desktop-only state. Persist a plain Rule snapshot, never this view model.</summary>
    internal sealed class RuleViewModel : Rule, INotifyPropertyChanged
    {
        private string _info = "等待窗口";
        internal IntPtr PreferredHandle;
        public string Name
        {
            get
            {
                return DisplayName;
            }
        }

        public string Info
        {
            get
            {
                return _info;
            }
            set
            {
                if (_info != value)
                {
                    _info = value;
                    Changed(nameof(Info));
                }
            }
        }

        public event PropertyChangedEventHandler PropertyChanged;
        internal void Changed(string name)
        {
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(name));
        }

        internal Rule ToRule()
        {
            return Copy(this, new Rule());
        }

        internal static RuleViewModel FromRule(Rule rule)
        {
            return Copy(rule, new RuleViewModel());
        }

        private static T Copy<T>(Rule source, T target) where T : Rule
        {
            target.Id = source.Id;
            target.ProcessName = source.ProcessName;
            target.ExecutablePath = source.ExecutablePath;
            target.WindowClass = source.WindowClass;
            target.DisplayName = source.DisplayName;
            target.Darkness = source.Darkness;
            target.AutoDimming = source.AutoDimming?.Copy();
            target.Enabled = source.Enabled;
            target.AllWindows = source.AllWindows;
            target.ClientOnly = source.ClientOnly;
            target.X = source.X;
            target.Y = source.Y;
            target.Width = source.Width;
            target.Height = source.Height;
            return target;
        }
    }
}
