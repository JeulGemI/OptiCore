using OptiCore.UI.Themes;
using System.Windows;

namespace OptiCore.UI.Views.Rebuild.Modals
{
    public partial class DangerousPathWarningModal : Window
    {
        public DangerousPathWarningModal(string targetPath, string reason)
        {
            InitializeComponent();
            TxtTargetPath.Text = targetPath;
            TxtDangerReason.Text = reason;
        }

        private void OnCancelClick(object sender, RoutedEventArgs e)
        {
            DialogResult = false;
            Close();
        }

        private void OnApproveClick(object sender, RoutedEventArgs e)
        {
            if (ChkAcknowledge.IsChecked != true) return;
            DialogResult = true;
            Close();
        }
    }
}