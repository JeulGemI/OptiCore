using System;
using System.Windows;
using System.Windows.Controls;

namespace OptiCore.UI.Views.Tabs.SubTabs
{
    public partial class DiskCleanupSubTab : UserControl
    {
        public DiskCleanupSubTab()
        {
            InitializeComponent();
        }

        private void OnTempScanClick(object sender, System.Windows.RoutedEventArgs e) { }
        private void OnTempCleanClick(object sender, System.Windows.RoutedEventArgs e) { }
        private void OnTempSelectAllClick(object sender, System.Windows.RoutedEventArgs e) { }
        private void OnTempClearAllClick(object sender, System.Windows.RoutedEventArgs e) { }
        private void OnExtraScanClick(object sender, System.Windows.RoutedEventArgs e) { }
        private void OnExtraCleanClick(object sender, System.Windows.RoutedEventArgs e) { }
        private void OnExtraSelectAllClick(object sender, System.Windows.RoutedEventArgs e) { }
        private void OnExtraClearAllClick(object sender, System.Windows.RoutedEventArgs e) { }
    }
}