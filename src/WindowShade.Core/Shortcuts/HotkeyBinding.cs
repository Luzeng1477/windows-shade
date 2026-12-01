using System;
using System.Collections.Generic;
using System.Runtime.Serialization;

namespace WindowShade
{
    [DataContract]
    internal sealed class HotkeyBinding
    {
        [DataMember] public bool Enabled = true;
        [DataMember] public uint Modifiers = ModifierMasks.Default;
        [DataMember] public int Key;
        internal HotkeyBinding Copy()
        {
            return new HotkeyBinding
            {
                Enabled = Enabled,
                Modifiers = Modifiers,
                Key = Key
            };
        }

        internal bool Valid
        {
            get
            {
                return (Modifiers & ~ModifierMasks.Supported) == 0 && (Modifiers & ModifierMasks.Required) != 0 && ((Key >= VirtualKeys.Digit0 && Key <= VirtualKeys.Digit9) || (Key >= VirtualKeys.LetterA && Key <= VirtualKeys.LetterZ) || (Key >= VirtualKeys.F1 && Key <= VirtualKeys.F24) || (Key >= VirtualKeys.PageUp && Key <= VirtualKeys.Down) || Key == VirtualKeys.Space);
            }
        }

        internal string Text
        {
            get
            {
                var parts = new List<string>();
                if ((Modifiers & ModifierMasks.Control) != 0)
                {
                    parts.Add("Ctrl");
                }
                if ((Modifiers & ModifierMasks.Alt) != 0)
                {
                    parts.Add("Alt");
                }
                if ((Modifiers & ModifierMasks.Shift) != 0)
                {
                    parts.Add("Shift");
                }
                if ((Modifiers & ModifierMasks.Windows) != 0)
                {
                    parts.Add("Win");
                }
                parts.Add(Key == VirtualKeys.Up ? "↑" : Key == VirtualKeys.Down ? "↓" : KeyNames.Format(Key));
                return String.Join(" + ", parts);
            }
        }
    }
}
