using System;
using System.Windows;
using System.Windows.Controls;

namespace OptiCore.UI.Views.Tabs.SubTabs
{
    public partial class StartupSubTab : UserControl
    {
        public StartupSubTab()
        {
            InitializeComponent();
        }

        private void OnStartupSelectionChanged(object sender, System.Windows.RoutedEventArgs e) { }
        private void OnRowToggleChanged(object sender, System.Windows.RoutedEventArgs e) { }
        private void OnScanClick(object sender, System.Windows.RoutedEventArgs e) { }
        private void OnDeleteClick(object sender, System.Windows.RoutedEventArgs e) { }
        private void OnOpenLocationClick(object sender, System.Windows.RoutedEventArgs e) { }
    }
}