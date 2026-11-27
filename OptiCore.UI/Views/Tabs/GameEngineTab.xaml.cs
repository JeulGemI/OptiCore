using System;
using System.Windows;
using System.Windows.Controls;

namespace OptiCore.UI.Views.Tabs
{
    public partial class GameEngineTab : UserControl
    {
        public GameEngineTab()
        {
            InitializeComponent();
        }

        private void OnAlwaysWatchChanged(object sender, System.Windows.RoutedEventArgs e) { }

        private void OnSessionControlClick(object sender, System.Windows.RoutedEventArgs e) { }

        private void OnLaunchGameClick(object sender, System.Windows.RoutedEventArgs e) { }

        private void OnOpenFolderClick(object sender, System.Windows.RoutedEventArgs e) { }

        private void OnScanGamesClick(object sender, System.Windows.RoutedEventArgs e) { }

        private void OnAddProfileClick(object sender, System.Windows.RoutedEventArgs e) { }

        private void OnEditProfileClick(object sender, System.Windows.RoutedEventArgs e) { }

        private void OnToggleProfileClick(object sender, System.Windows.RoutedEventArgs e) { }

        private void OnDeleteProfileClick(object sender, System.Windows.RoutedEventArgs e) { }

        private void OnSaveEngineSettingsClick(object sender, System.Windows.RoutedEventArgs e) { }

        private void OnRestoreSelectedClick(object sender, System.Windows.RoutedEventArgs e) { }

        private void OnProfileDoubleClick(object sender, System.Windows.Input.MouseButtonEventArgs e) { }
    }
}