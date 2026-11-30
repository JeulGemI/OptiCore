using OptiCore.UI.Themes;
using System.Windows;

namespace OptiCore.UI.Views.Rebuild.Modals
{
    public partial class DarkConfirmModalWindow : Window
    {
        public DarkConfirmModalWindow(string title, string message, string confirmButtonText = "확인")
        {
            InitializeComponent();
            Title = title;
            TxtTitle.Text = title;
            TxtMessage.Text = message;
            BtnConfirm.Content = confirmButtonText;
        }

        private void OnCancelClick(object sender, RoutedEventArgs e)
        {
            DialogResult = false;
            Close();
        }

        private void OnConfirmClick(object sender, RoutedEventArgs e)
        {
            DialogResult = true;
            Close();
        }
    }
}