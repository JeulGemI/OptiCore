using System;
using System.Windows;
using System.Windows.Controls;

namespace OptiCore.UI.Views.Dialogs
{
    public partial class GameProfileDialog : Window
    {
        public GameProfileDialog()
        {
            InitializeComponent();
        }

        private void OnRefreshClick(object sender, System.Windows.RoutedEventArgs e) { }
        private void OnBrowseClick(object sender, System.Windows.RoutedEventArgs e) { }
        private void OnOkClick(object sender, System.Windows.RoutedEventArgs e) { }
        private void OnCancelClick(object sender, System.Windows.RoutedEventArgs e) {
    }
    }

        // [Phase 0.5] 전역 자동 주입 스텁 (CS1061 방지)
        private void OnWindowSelectionChanged(object sender, System.Windows.RoutedEventArgs e) { }
    }
}