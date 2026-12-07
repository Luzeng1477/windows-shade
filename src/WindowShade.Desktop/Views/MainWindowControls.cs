using System;
using System.Windows;
using System.Windows.Controls;

namespace WindowShade
{
    internal sealed class MainWindowControls
    {
        internal CheckBox AutoDimmingCheck
        {
            get;
        }
        internal FrameworkElement AutoDimmingPanel
        {
            get;
        }
        internal Slider ForegroundSlider
        {
            get;
        }
        internal Slider BackgroundSlider
        {
            get;
        }
        internal TextBlock ForegroundLabel
        {
            get;
        }
        internal TextBlock BackgroundLabel
        {
            get;
        }
        internal Button AddButton
        {
            get;
        }

        internal CheckBox AllWindowsCheck
        {
            get;
        }

        internal ComboBox AreaCombo
        {
            get;
        }

        internal System.Windows.Controls.Image BrandImage
        {
            get;
        }

        internal TextBlock DarknessLabel
        {
            get;
        }

        internal Slider DarknessSlider
        {
            get;
        }

        internal Button DemoButton
        {
            get;
        }

        internal FrameworkElement DetailPanel
        {
            get;
        }

        internal FrameworkElement EmptyPanel
        {
            get;
        }

        internal CheckBox EnabledCheck
        {
            get;
        }

        internal Button ImportButton
        {
            get;
        }

        internal TextBlock NoticeLabel
        {
            get;
        }

        internal Button PauseButton
        {
            get;
        }

        internal Button RebindButton
        {
            get;
        }

        internal Button RegionButton
        {
            get;
        }

        internal TextBlock RegionLabel
        {
            get;
        }

        internal Button RemoveButton
        {
            get;
        }

        internal Button ResetRegionButton
        {
            get;
        }

        internal TextBlock RuleCount
        {
            get;
        }

        internal ListBox RulesList
        {
            get;
        }

        internal TextBlock SelectedName
        {
            get;
        }

        internal TextBlock SelectedProcess
        {
            get;
        }

        internal Button SettingsButton
        {
            get;
        }

        internal TextBlock ShortcutLabel
        {
            get;
        }

        internal TextBlock StatusLabel
        {
            get;
        }

        internal Button TrayButton
        {
            get;
        }

        internal TextBlock DarknessMinLabel
        {
            get;
        }

        internal TextBlock DarknessMaxLabel
        {
            get;
        }

        internal MainWindowControls(Window window)
        {
            AutoDimmingCheck = Get<CheckBox>(window, nameof(AutoDimmingCheck));
            AutoDimmingPanel = Get<FrameworkElement>(window, nameof(AutoDimmingPanel));
            ForegroundSlider = Get<Slider>(window, nameof(ForegroundSlider));
            BackgroundSlider = Get<Slider>(window, nameof(BackgroundSlider));
            ForegroundLabel = Get<TextBlock>(window, nameof(ForegroundLabel));
            BackgroundLabel = Get<TextBlock>(window, nameof(BackgroundLabel));
            AddButton = Get<Button>(window, nameof(AddButton));
            AllWindowsCheck = Get<CheckBox>(window, nameof(AllWindowsCheck));
            AreaCombo = Get<ComboBox>(window, nameof(AreaCombo));
            BrandImage = Get<System.Windows.Controls.Image>(window, nameof(BrandImage));
            DarknessLabel = Get<TextBlock>(window, nameof(DarknessLabel));
            DarknessMinLabel = Get<TextBlock>(window, nameof(DarknessMinLabel));
            DarknessMaxLabel = Get<TextBlock>(window, nameof(DarknessMaxLabel));
            DarknessSlider = Get<Slider>(window, nameof(DarknessSlider));
            DemoButton = Get<Button>(window, nameof(DemoButton));
            DetailPanel = Get<FrameworkElement>(window, nameof(DetailPanel));
            EmptyPanel = Get<FrameworkElement>(window, nameof(EmptyPanel));
            EnabledCheck = Get<CheckBox>(window, nameof(EnabledCheck));
            ImportButton = Get<Button>(window, nameof(ImportButton));
            NoticeLabel = Get<TextBlock>(window, nameof(NoticeLabel));
            PauseButton = Get<Button>(window, nameof(PauseButton));
            RebindButton = Get<Button>(window, nameof(RebindButton));
            RegionButton = Get<Button>(window, nameof(RegionButton));
            RegionLabel = Get<TextBlock>(window, nameof(RegionLabel));
            RemoveButton = Get<Button>(window, nameof(RemoveButton));
            ResetRegionButton = Get<Button>(window, nameof(ResetRegionButton));
            RuleCount = Get<TextBlock>(window, nameof(RuleCount));
            RulesList = Get<ListBox>(window, nameof(RulesList));
            SelectedName = Get<TextBlock>(window, nameof(SelectedName));
            SelectedProcess = Get<TextBlock>(window, nameof(SelectedProcess));
            SettingsButton = Get<Button>(window, nameof(SettingsButton));
            ShortcutLabel = Get<TextBlock>(window, nameof(ShortcutLabel));
            StatusLabel = Get<TextBlock>(window, nameof(StatusLabel));
            TrayButton = Get<Button>(window, nameof(TrayButton));
        }

        private static T Get<T>(Window window, string name) where T : class
        {
            return window.FindName(name) as T ?? throw new InvalidOperationException("Missing view control: " + name);
        }
    }
}
