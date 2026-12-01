using System;
using System.Collections.Generic;
using System.Linq;
using System.Runtime.Serialization;
using System.Windows.Input;

namespace WindowShade {
 [DataContract] internal sealed class HotkeyBinding {
  [DataMember] public bool Enabled=true;
  [DataMember] public uint Modifiers=3;
  [DataMember] public int Key;
  internal HotkeyBinding Copy(){return new HotkeyBinding{Enabled=Enabled,Modifiers=Modifiers,Key=Key};}
  internal bool Valid {get{return (Modifiers&~15u)==0&&(Modifiers&3)!=0&&((Key>=0x30&&Key<=0x39)||(Key>=0x41&&Key<=0x5A)||(Key>=0x70&&Key<=0x87)||(Key>=0x21&&Key<=0x28)||Key==0x20);}}
  internal string Text {get{
   var parts=new List<string>();if((Modifiers&2)!=0)parts.Add("Ctrl");if((Modifiers&1)!=0)parts.Add("Alt");if((Modifiers&4)!=0)parts.Add("Shift");if((Modifiers&8)!=0)parts.Add("Win");
   parts.Add(Key==0x26?"↑":Key==0x28?"↓":KeyInterop.KeyFromVirtualKey(Key).ToString());return String.Join(" + ",parts);
  }}
 }
 [DataContract] internal sealed class ShortcutOptions {
  [DataMember] public HotkeyBinding Pause=new HotkeyBinding{Key=0x77};
  [DataMember] public HotkeyBinding Panel=new HotkeyBinding{Key=0x78};
  [DataMember] public HotkeyBinding Peek=new HotkeyBinding{Key=0x79};
  [DataMember] public HotkeyBinding Lighter=new HotkeyBinding{Key=0x26};
  [DataMember] public HotkeyBinding Darker=new HotkeyBinding{Key=0x28};
  [DataMember] public int Step=5;
  internal static readonly string[] Names={"暂停 / 恢复全部","打开面板","按住临时看清","减浅遮罩","加深遮罩"};
  internal HotkeyBinding[] Bindings {get{return new[]{Pause,Panel,Peek,Lighter,Darker};}}
  internal void Normalize(){var defaults=new ShortcutOptions().Bindings;var values=Bindings;for(int i=0;i<values.Length;i++)if(values[i]==null||!values[i].Valid)values[i]=defaults[i];Pause=values[0];Panel=values[1];Peek=values[2];Lighter=values[3];Darker=values[4];Step=Math.Max(1,Math.Min(20,Step));}
  internal ShortcutOptions Copy(){return new ShortcutOptions{Pause=Pause.Copy(),Panel=Panel.Copy(),Peek=Peek.Copy(),Lighter=Lighter.Copy(),Darker=Darker.Copy(),Step=Step};}
  internal string Validate(){var used=new HashSet<string>();foreach(var b in Bindings){if(b==null||!b.Valid)return "请使用 Ctrl 或 Alt 搭配字母、数字、功能键、方向键或空格。";if(b.Enabled&&!used.Add(b.Modifiers+":"+b.Key))return "不同功能不能使用相同的快捷键，请修改或取消启用。";}return Step<1||Step>20?"调整步长应为 1～20%。":null;}
 }
}
