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
    internal sealed class PickerDialog : Window
    {
        private readonly TextBox _search;
        private readonly ListBox _list;
        private List<WindowInfo> _windows;
        internal WindowInfo Selected;
        internal PickerDialog(Window owner)
        {
            Owner = owner;
            Title = "选择要调暗的窗口";
            Width = 740;
            Height = 530;
            MinWidth = 520;
            MinHeight = 370;
            WindowStartupLocation = WindowStartupLocation.CenterOwner;
            Background = (System.Windows.Media.Brush)new BrushConverter().ConvertFromString("#F5F7FC");
            FontFamily = new System.Windows.Media.FontFamily("Microsoft YaHei UI");
            FontSize = 14;
            var grid = new Grid
            {
                Margin = new Thickness(25)
            };
            grid.RowDefinitions.Add(new RowDefinition
            {
                Height = GridLength.Auto
            });
            grid.RowDefinitions.Add(new RowDefinition
            {
                Height = GridLength.Auto
            });
            grid.RowDefinitions.Add(new RowDefinition());
            grid.RowDefinitions.Add(new RowDefinition
            {
                Height = GridLength.Auto
            });
            var heading = new TextBlock
            {
                Text = "选择窗口",
                FontSize = 23,
                FontWeight = FontWeights.SemiBold,
                Margin = new Thickness(0, 0, 0, 15)
            };
            grid.Children.Add(heading);
            _search = new TextBox
            {
                Padding = new Thickness(10),
                Margin = new Thickness(0, 0, 0, 14)
            };
            System.Windows.Automation.AutomationProperties.SetName(_search, "搜索软件或窗口标题");
            Grid.SetRow(_search, 1);
            grid.Children.Add(_search);
            _list = new ListBox
            {
                Padding = new Thickness(7),
                BorderThickness = new Thickness(1),
                BorderBrush = Brushes.LightGray
            };
            System.Windows.Automation.AutomationProperties.SetName(_list, "可关联窗口");
            Grid.SetRow(_list, 2);
            grid.Children.Add(_list);
            var buttons = new StackPanel
            {
                Orientation = Orientation.Horizontal,
                HorizontalAlignment = HorizontalAlignment.Right,
                Margin = new Thickness(0, 18, 0, 0)
            };
            var refresh = new Button
            {
                Content = "刷新窗口列表",
                Padding = new Thickness(14, 9, 14, 9),
                Margin = new Thickness(0, 0, 10, 0)
            };
            var add = new Button
            {
                Content = "关联所选窗口",
                Padding = new Thickness(18, 9, 18, 9),
                IsDefault = true
            };
            buttons.Children.Add(refresh);
            buttons.Children.Add(add);
            Grid.SetRow(buttons, 3);
            grid.Children.Add(buttons);
            Content = grid;
            _search.TextChanged += delegate
            {
                Filter();
            };
            refresh.Click += delegate
            {
                Refresh();
            };
            add.Click += delegate
            {
                Accept();
            };
            _list.MouseDoubleClick += delegate
            {
                Accept();
            };
            Refresh();
        }

        private void Refresh()
        {
            _windows = Native.Windows(false);
            Filter();
        }

        private void Filter()
        {
            if (_windows == null)
            {
                return;
            }
            string q = _search.Text.Trim();
            _list.ItemsSource = _windows.Where(w => String.IsNullOrEmpty(q) || w.ToString().IndexOf(q, StringComparison.CurrentCultureIgnoreCase) >= 0).ToList();
            if (_list.Items.Count > 0)
            {
                _list.SelectedIndex = 0;
            }
        }

        private void Accept()
        {
            Selected = _list.SelectedItem as WindowInfo;
            if (Selected != null)
            {
                DialogResult = true;
            }
        }
    }
}
