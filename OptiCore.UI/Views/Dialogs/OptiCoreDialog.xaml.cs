using System;
using System.Windows;
using System.Windows.Controls;

namespace OptiCore.UI.Views.Dialogs
{
    public partial class OptiCoreDialog : Window
    {
        public OptiCoreDialog()
        {
            InitializeComponent();
        }

        private void OnCloseClick(object sender, System.Windows.RoutedEventArgs e) { }
        private void OnNeverClick(object sender, System.Windows.RoutedEventArgs e) { }
        private void OnCancelClick(object sender, System.Windows.RoutedEventArgs e) { }
        private void OnOkClick(object sender, System.Windows.RoutedEventArgs e) {
    }
    }
}