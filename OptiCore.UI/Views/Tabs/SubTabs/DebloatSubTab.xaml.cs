using System;
using System.Windows;
using System.Windows.Controls;

namespace OptiCore.UI.Views.Tabs.SubTabs
{
    public partial class DebloatSubTab : UserControl
    {
        public DebloatSubTab()
        {
            InitializeComponent();
        }

        private void OnAppxItemChecked(object sender, System.Windows.RoutedEventArgs e) { }
        private void OnScanAppxClick(object sender, System.Windows.RoutedEventArgs e) { }
        private void OnRemoveAppxClick(object sender, System.Windows.RoutedEventArgs e) { }
        private void OnTelemetryToggleClick(object sender, System.Windows.RoutedEventArgs e) { }
    }
}