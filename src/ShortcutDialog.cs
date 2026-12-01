using System;
using System.Collections.Generic;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;

namespace WindowShade {
 internal sealed class ShortcutDialog : Window {
  private ShortcutOptions draft;private readonly List<TextBox> boxes=new List<TextBox>();private readonly List<CheckBox> enabled=new List<CheckBox>();
  private readonly ComboBox step=new ComboBox();private readonly TextBlock error=new TextBlock{Foreground=Brushes.Firebrick,TextWrapping=TextWrapping.Wrap,Margin=new Thickness(0,8,0,8)};
  internal ShortcutOptions Result;
  internal ShortcutDialog(Window owner,ShortcutOptions options,IList<string> status){
   Owner=owner;Title="快捷键设置 · 窗影";Width=670;Height=580;MinWidth=580;MinHeight=480;WindowStartupLocation=WindowStartupLocation.CenterOwner;
   Background=(Brush)new BrushConverter().ConvertFromString("#F4F6FB");FontFamily=new FontFamily("Microsoft YaHei UI");FontSize=14;draft=options.Copy();
   var panel=new StackPanel{Margin=new Thickness(25)};Content=new ScrollViewer{Content=panel,VerticalScrollBarVisibility=ScrollBarVisibility.Auto};
   panel.Children.Add(new TextBlock{Text="快捷键与快速调节",FontSize=23,FontWeight=FontWeights.SemiBold});
   panel.Children.Add(new TextBlock{Text="点击快捷键框，再按下新组合。至少包含 Ctrl 或 Alt。\n取消勾选可禁用；设置期间全局快捷键暂时停用。",TextWrapping=TextWrapping.Wrap,Margin=new Thickness(0,12,0,18),Foreground=Brushes.SlateGray});
   for(int i=0;i<5;i++){
    int index=i;var row=new Grid{Margin=new Thickness(0,0,0,12)};row.ColumnDefinitions.Add(new ColumnDefinition());row.ColumnDefinitions.Add(new ColumnDefinition{Width=new GridLength(220)});
    var cb=new CheckBox{Content=ShortcutOptions.Names[i],VerticalAlignment=VerticalAlignment.Center,IsChecked=draft.Bindings[i].Enabled};enabled.Add(cb);row.Children.Add(cb);
    var box=new TextBox{Text=draft.Bindings[i].Text,IsReadOnly=true,Padding=new Thickness(10,7,10,7)};boxes.Add(box);Grid.SetColumn(box,1);row.Children.Add(box);System.Windows.Automation.AutomationProperties.SetName(box,ShortcutOptions.Names[i]+"快捷键");
    box.PreviewKeyDown+=delegate(object sender,KeyEventArgs e){
     e.Handled=true;var key=e.Key==Key.System?e.SystemKey:e.Key;
     if(key==Key.Tab){box.MoveFocus(new TraversalRequest((Keyboard.Modifiers&ModifierKeys.Shift)!=0?FocusNavigationDirection.Previous:FocusNavigationDirection.Next));return;}
     uint mods=0;var m=Keyboard.Modifiers;if((m&ModifierKeys.Control)!=0)mods|=2;if((m&ModifierKeys.Alt)!=0)mods|=1;if((m&ModifierKeys.Shift)!=0)mods|=4;if((m&ModifierKeys.Windows)!=0)mods|=8;
     var b=new HotkeyBinding{Modifiers=mods,Key=KeyInterop.VirtualKeyFromKey(key),Enabled=enabled[index].IsChecked==true};
     if(!b.Valid){error.Text="请按 Ctrl 或 Alt 加字母、数字、F1～F24、方向键或空格。";return;}
     if(index==0)draft.Pause=b;else if(index==1)draft.Panel=b;else if(index==2)draft.Peek=b;else if(index==3)draft.Lighter=b;else draft.Darker=b;
     box.Text=b.Text;error.Text="";
    };
    panel.Children.Add(row);
    if(status!=null&&status.Count>i&&status[i]!="可用"&&status[i]!="已禁用")panel.Children.Add(new TextBlock{Text=ShortcutOptions.Names[i]+"："+status[i],Foreground=Brushes.Firebrick,Margin=new Thickness(0,0,0,8)});
   }
   var settings=new StackPanel{Orientation=Orientation.Horizontal,Margin=new Thickness(0,4,0,6)};settings.Children.Add(new TextBlock{Text="每次调整暗度",VerticalAlignment=VerticalAlignment.Center,Margin=new Thickness(0,0,15,0)});
   for(int i=1;i<=20;i++)step.Items.Add(i);step.SelectedItem=draft.Step;step.Width=80;settings.Children.Add(step);settings.Children.Add(new TextBlock{Text=" %",VerticalAlignment=VerticalAlignment.Center});panel.Children.Add(settings);
   panel.Children.Add(new TextBlock{Text="临时看清只作用于鼠标所在的已关联窗口；松键、切换软件或锁屏会恢复。\n调整暗度会保存到该软件规则。保存后检测系统占用，托盘入口始终保留。",Foreground=Brushes.SlateGray,TextWrapping=TextWrapping.Wrap,Margin=new Thickness(0,8,0,0)});panel.Children.Add(error);
   var buttons=new StackPanel{Orientation=Orientation.Horizontal,HorizontalAlignment=HorizontalAlignment.Right};
   var reset=new Button{Content="恢复默认",Padding=new Thickness(12,8,12,8),Margin=new Thickness(0,0,10,0)};reset.Click+=delegate{draft=new ShortcutOptions();for(int i=0;i<5;i++){boxes[i].Text=draft.Bindings[i].Text;enabled[i].IsChecked=true;}step.SelectedItem=5;error.Text="已填入默认快捷键，保存后生效。";};
   var cancel=new Button{Content="取消",IsCancel=true,Padding=new Thickness(12,8,12,8),Margin=new Thickness(0,0,10,0)};
   var save=new Button{Content="保存并检测占用",Padding=new Thickness(12,8,12,8)};save.Click+=delegate{for(int i=0;i<5;i++)draft.Bindings[i].Enabled=enabled[i].IsChecked==true;draft.Step=(int)(step.SelectedItem??5);var validation=draft.Validate();error.Text=validation??"";if(validation==null){Result=draft.Copy();DialogResult=true;}};
   buttons.Children.Add(reset);buttons.Children.Add(cancel);buttons.Children.Add(save);panel.Children.Add(buttons);
  }
 }
}
