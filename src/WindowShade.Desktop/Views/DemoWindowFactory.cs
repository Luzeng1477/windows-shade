using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Diagnostics;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Threading;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Interop;
using System.Windows.Markup;
using System.Windows.Media;
using System.Windows.Threading;
using Brushes = System.Windows.Media.Brushes;
using Forms = System.Windows.Forms;

namespace WindowShade
{
    internal static class DemoWindowFactory
    {
        internal static Window Create()
        {
            var window = new Window
            {
                Title = "窗影演示 — 可移动、缩放、输入",
                Width = 650,
                Height = 500,
                WindowStartupLocation = WindowStartupLocation.CenterScreen,
                Background = Brushes.White,
                FontFamily = new System.Windows.Media.FontFamily("Microsoft YaHei UI")
            };
            var panel = new StackPanel
            {
                Margin = new Thickness(35)
            };
            panel.Children.Add(new TextBlock
            {
                Text = "这是一个安全的演示窗口",
                FontSize = 25,
                Margin = new Thickness(0, 0, 0, 20)
            });
            panel.Children.Add(new TextBlock
            {
                Text = "关联窗影后，移动或缩放本窗口，观察遮罩是否跟随。\n也可以将其他窗口盖在上面，检查它们是否保持原始亮度。",
                TextWrapping = TextWrapping.Wrap,
                FontSize = 15,
                LineHeight = 27,
                Margin = new Thickness(0, 0, 0, 25)
            });
            var field = new TextBox
            {
                Text = "点击这里输入，验证鼠标穿透。",
                FontSize = 18,
                Padding = new Thickness(12),
                Margin = new Thickness(0, 0, 0, 20)
            };
            System.Windows.Automation.AutomationProperties.SetName(field, "演示输入框");
            panel.Children.Add(field);
            var button = new Button
            {
                Content = "点击验证：0",
                FontSize = 17,
                Padding = new Thickness(14),
                Margin = new Thickness(0, 0, 0, 20)
            };
            int clicks = 0;
            button.Click += delegate
            {
                clicks++;
                button.Content = "点击验证：" + clicks;
            };
            panel.Children.Add(button);
            var bars = new StackPanel
            {
                Orientation = Orientation.Horizontal
            };
            foreach (string color in new[]
            {
                "#788FFF", "#66BDA3", "#EDB76D", "#D17D9D"
            })
            {
                bars.Children.Add(new System.Windows.Shapes.Rectangle
                {
                    Fill = (System.Windows.Media.Brush)new BrushConverter().ConvertFromString(color),
                    Width = 110,
                    Height = 60,
                    Margin = new Thickness(0, 0, 10, 0)
                });
            }
            panel.Children.Add(bars);
            window.Content = panel;
            return window;
        }
    }
}
