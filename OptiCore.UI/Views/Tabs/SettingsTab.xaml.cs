using System;
using System.Windows;
using System.Windows.Controls;

namespace OptiCore.UI.Views.Tabs
{
    public partial class SettingsTab : UserControl
    {
        public SettingsTab()
        {
            InitializeComponent();
        }

        private void OnThemeChanged(object sender, System.Windows.RoutedEventArgs e) { }
        private void OnApplyCustomThemeClick(object sender, System.Windows.RoutedEventArgs e) { }
        private void OnEditCustomThemeClick(object sender, System.Windows.RoutedEventArgs e) { }
        private void OnDeleteCustomThemeClick(object sender, System.Windows.RoutedEventArgs e) { }
        private void OnCreateCustomThemeClick(object sender, System.Windows.RoutedEventArgs e) { }
        private void OnPasteThemeCodeClick(object sender, System.Windows.RoutedEventArgs e) { }
        private void OnCopyCustomThemeCodeClick(object sender, System.Windows.RoutedEventArgs e) { }
        private void OnCloseActionChanged(object sender, System.Windows.RoutedEventArgs e) { }
        private void OnAutoFlushSettingChanged(object sender, System.Windows.RoutedEventArgs e) { }
        private void OnSaveAutoFlushClick(object sender, System.Windows.RoutedEventArgs e) { }
        private void OnSoundToggleChanged(object sender, System.Windows.RoutedEventArgs e) { }
        private void OnSoundVolumeChanged(object sender, System.Windows.RoutedEventArgs e) { }
        private void OnSoundTestClick(object sender, System.Windows.RoutedEventArgs e) { }
        private void OnToastEnabledChanged(object sender, System.Windows.RoutedEventArgs e) { }
        private void OnToastPositionChanged(object sender, System.Windows.RoutedEventArgs e) { }
        private void OnToastDurationChanged(object sender, System.Windows.RoutedEventArgs e) { }
        private void OnToastTestClick(object sender, System.Windows.RoutedEventArgs e) { }
        private void OnStartWithWindowsChanged(object sender, System.Windows.RoutedEventArgs e) { }
        private void OnSaveHotkeyClick(object sender, System.Windows.RoutedEventArgs e) { }
        private void OnShowChangelogClick(object sender, System.Windows.RoutedEventArgs e) { }
        private void OnShowLogClick(object sender, System.Windows.RoutedEventArgs e) { }
        private void OnAutoUpdateChanged(object sender, System.Windows.RoutedEventArgs e) { }
        private void OnCheckUpdateClick(object sender, System.Windows.RoutedEventArgs e) { }
    }
}