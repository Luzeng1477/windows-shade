using System;
using System.Collections.Generic;
using System.Runtime.Serialization;

namespace WindowShade
{
    [DataContract]
    internal sealed class ShortcutOptions
    {
        [DataMember]
        public HotkeyBinding Pause = new HotkeyBinding
        {
            Key = VirtualKeys.F8
        };
        [DataMember]
        public HotkeyBinding Panel = new HotkeyBinding
        {
            Key = VirtualKeys.F9
        };
        [DataMember]
        public HotkeyBinding Peek = new HotkeyBinding
        {
            Key = VirtualKeys.F10
        };
        [DataMember]
        public HotkeyBinding Lighter = new HotkeyBinding
        {
            Key = VirtualKeys.Up
        };
        [DataMember]
        public HotkeyBinding Darker = new HotkeyBinding
        {
            Key = VirtualKeys.Down
        };
        [DataMember] public int Step = AppDefaults.DarknessStep;
        internal static readonly string[] Names =
        {
            "暂停 / 恢复全部", "打开面板", "按住临时看清", "减浅遮罩", "加深遮罩"
        };
        internal HotkeyBinding[] Bindings
        {
            get
            {
                return new[]
                {
                    Pause, Panel, Peek, Lighter, Darker
                };
            }
        }

        internal void Normalize()
        {
            var defaults = new ShortcutOptions().Bindings;
            var values = Bindings;
            for (int i = 0; i < values.Length; i++)
            {
                if (values[i] == null || !values[i].Valid)
                {
                    values[i] = defaults[i];
                }
            }
            Pause = values[0];
            Panel = values[1];
            Peek = values[2];
            Lighter = values[3];
            Darker = values[4];
            Step = Math.Max(AppDefaults.MinimumStep, Math.Min(AppDefaults.MaximumStep, Step));
        }

        internal ShortcutOptions Copy()
        {
            return new ShortcutOptions
            {
                Pause = Pause.Copy(),
                Panel = Panel.Copy(),
                Peek = Peek.Copy(),
                Lighter = Lighter.Copy(),
                Darker = Darker.Copy(),
                Step = Step
            };
        }

        internal string Validate()
        {
            var used = new HashSet<string>();
            foreach (var b in Bindings)
            {
                if (b == null || !b.Valid)
                {
                    return "请使用 Ctrl 或 Alt 搭配字母、数字、功能键、方向键或空格。";
                }
                if (b.Enabled && !used.Add(b.Modifiers + ":" + b.Key))
                {
                    return "不同功能不能使用相同的快捷键，请修改或取消启用。";
                }
            }
            return Step < AppDefaults.MinimumStep || Step > AppDefaults.MaximumStep ? "调整步长应为 1～20%。" : null;
        }
    }
}
