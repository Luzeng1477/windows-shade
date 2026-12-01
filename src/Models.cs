using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Drawing;
using System.IO;
using System.Runtime.Serialization;
using System.Runtime.Serialization.Json;

namespace WindowShade {
 [DataContract] public class Rule : INotifyPropertyChanged {
  [DataMember] public string Id=Guid.NewGuid().ToString("N");
  [DataMember] public string ProcessName="",ExecutablePath="",WindowClass="",DisplayName="";
  [DataMember] public int Darkness=55;
  [DataMember] public bool Enabled=true,AllWindows=false,ClientOnly=false;
  [DataMember] public double X=0,Y=0,Width=1,Height=1;
  public IntPtr PreferredHandle;
  private string info="等待窗口";
  public string Name {get{return DisplayName;}}
  public string Info {get{return info;}set{if(info!=value){info=value;Changed("Info");}}}
  public event PropertyChangedEventHandler PropertyChanged;
  public void Changed(string name){if(PropertyChanged!=null)PropertyChanged(this,new PropertyChangedEventArgs(name));}
  internal bool Matches(WindowInfo window){if(!String.Equals(ProcessName,window.ProcessName,StringComparison.OrdinalIgnoreCase))return false;if(!String.IsNullOrEmpty(ExecutablePath)&&!String.IsNullOrEmpty(window.Path)&&!String.Equals(ExecutablePath,window.Path,StringComparison.OrdinalIgnoreCase))return false;return AllWindows||String.IsNullOrEmpty(WindowClass)||WindowClass==window.ClassName;}
  public void Normalize(){Darkness=Math.Max(0,Math.Min(95,Darkness));Width=Clamp(Width,.03,1);Height=Clamp(Height,.03,1);X=Clamp(X,0,1-Width);Y=Clamp(Y,0,1-Height);}
  public static double Clamp(double value,double min,double max){if(Double.IsNaN(value)||Double.IsInfinity(value))return min;return Math.Max(min,Math.Min(max,value));}
  public Rectangle Region(Rectangle bounds){Normalize();int x=bounds.Left+(int)Math.Round(X*bounds.Width),y=bounds.Top+(int)Math.Round(Y*bounds.Height);int width=Math.Max(1,(int)Math.Round(Width*bounds.Width)),height=Math.Max(1,(int)Math.Round(Height*bounds.Height));return Rectangle.Intersect(bounds,new Rectangle(x,y,width,height));}
  public void SetRegion(Rectangle selected,Rectangle bounds){if(bounds.Width<1||bounds.Height<1)return;var r=Rectangle.Intersect(selected,bounds);if(r.Width<10||r.Height<10)return;X=(double)(r.X-bounds.X)/bounds.Width;Y=(double)(r.Y-bounds.Y)/bounds.Height;Width=(double)r.Width/bounds.Width;Height=(double)r.Height/bounds.Height;Normalize();}
 }
 [DataContract] internal class Settings { [DataMember] public int Version=1;[DataMember] public List<Rule> Rules=new List<Rule>();[DataMember(EmitDefaultValue=false)] public ShortcutOptions Shortcuts; }
 internal class SettingsStore {
  internal readonly string DirectoryPath,FilePath;internal string Warning;
  internal SettingsStore(string root){DirectoryPath=Path.Combine(root,"data");FilePath=Path.Combine(DirectoryPath,"settings.json");}
  internal static SettingsStore ForApplication(){
   var target=new SettingsStore(Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"WindowShade"));
   try{target.MigrateFrom(Path.Combine(AppDomain.CurrentDomain.BaseDirectory,"data","settings.json"));}catch{target.Warning="旧版设置未能自动导入，原文件保留。";}
   return target;
  }
  internal bool MigrateFrom(string legacyFile){
   if(File.Exists(FilePath)||!File.Exists(legacyFile)||String.Equals(Path.GetFullPath(legacyFile),Path.GetFullPath(FilePath),StringComparison.OrdinalIgnoreCase))return false;
   using(var stream=File.OpenRead(legacyFile)){var old=(Settings)new DataContractJsonSerializer(typeof(Settings)).ReadObject(stream);if(old==null||old.Version!=1||old.Rules==null)throw new SerializationException("旧版设置格式无效");}
   Directory.CreateDirectory(DirectoryPath);File.Copy(legacyFile,FilePath,false);return true;
  }
  internal static Settings ReadImport(string file){using(var stream=File.OpenRead(file)){var result=(Settings)new DataContractJsonSerializer(typeof(Settings)).ReadObject(stream);if(result==null||result.Version!=1||result.Rules==null)throw new SerializationException("设置文件格式不正确");result.Rules.RemoveAll(r=>r==null||String.IsNullOrWhiteSpace(r.ProcessName));foreach(var rule in result.Rules){rule.Normalize();if(String.IsNullOrEmpty(rule.Id))rule.Id=Guid.NewGuid().ToString("N");if(String.IsNullOrEmpty(rule.DisplayName))rule.DisplayName=rule.ProcessName;}return result;}}
  internal Settings Load(){try{if(!File.Exists(FilePath))return new Settings();using(var stream=File.OpenRead(FilePath)){var settings=(Settings)new DataContractJsonSerializer(typeof(Settings)).ReadObject(stream);if(settings==null||settings.Version!=1||settings.Rules==null)throw new SerializationException();settings.Rules.RemoveAll(delegate(Rule r){return r==null||String.IsNullOrWhiteSpace(r.ProcessName);});foreach(var r in settings.Rules){r.Normalize();if(String.IsNullOrEmpty(r.Id))r.Id=Guid.NewGuid().ToString("N");if(String.IsNullOrEmpty(r.DisplayName))r.DisplayName=r.ProcessName;}return settings;}}catch{Warning="设置文件无法读取，已使用空配置。原文件未删除。";return new Settings();}}
  internal void Save(IEnumerable<Rule> rules){Save(rules,null);}
  internal void Save(IEnumerable<Rule> rules,ShortcutOptions shortcuts){Directory.CreateDirectory(DirectoryPath);string temp=FilePath+".tmp";using(var stream=File.Create(temp)){new DataContractJsonSerializer(typeof(Settings)).WriteObject(stream,new Settings{Rules=new List<Rule>(rules),Shortcuts=shortcuts});}if(File.Exists(FilePath))File.Replace(temp,FilePath,FilePath+".bak");else File.Move(temp,FilePath);}
 }
}
