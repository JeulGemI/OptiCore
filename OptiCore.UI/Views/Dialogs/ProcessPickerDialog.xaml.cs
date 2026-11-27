using System;
using System.Windows;
using System.Windows.Controls;

namespace OptiCore.UI.Views.Dialogs
{
    public partial class ProcessPickerDialog : Window
    {
        public ProcessPickerDialog()
        {
            InitializeComponent();
        }

        private void OnRefreshClick(object sender, System.Windows.RoutedEventArgs e) { }

        private void OnClearAllClick(object sender, System.Windows.RoutedEventArgs e) { }

        private void OnOkClick(object sender, System.Windows.RoutedEventArgs e) { }

        private void OnCancelClick(object sender, System.Windows.RoutedEventArgs e) {
        }

        private void OnFilterChanged(object sender, System.Windows.Controls.TextChangedEventArgs e) { }
    }
}