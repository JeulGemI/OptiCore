using System;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Input;
using System.Windows.Media.Animation;

namespace OptiCore.UI.Views.Overlays
{
    public partial class NotificationToastWindow : Window
    {
        public NotificationToastWindow()
        {
            InitializeComponent();
        }

        public NotificationToastWindow(string title, string message) : this()
        {
            if (TitleText != null) TitleText.Text = title;
            if (MessageText != null) MessageText.Text = message;

            Loaded += OnLoaded;
        }

        private void OnLoaded(object sender, RoutedEventArgs e)
        {
            try
            {
                UpdateLayout();
                var workArea = SystemParameters.WorkArea;
                double w = ActualWidth > 0 ? ActualWidth : (Width > 0 ? Width : 320);
                double h = ActualHeight > 0 ? ActualHeight : 80;

                Left = workArea.Right - w - 24;
                Top = workArea.Bottom - h - 24;

                var fadeIn = new DoubleAnimation(0.0, 1.0, TimeSpan.FromMilliseconds(200));
                BeginAnimation(OpacityProperty, fadeIn);

                Task.Delay(3000).ContinueWith(_ =>
                {
                    Dispatcher.Invoke(() =>
                    {
                        var fadeOut = new DoubleAnimation(1.0, 0.0, TimeSpan.FromMilliseconds(300));
                        fadeOut.Completed += (s, args) => Close();
                        BeginAnimation(OpacityProperty, fadeOut);
                    });
                });
            }
            catch
            {
                Close();
            }
        }

        private void OnRootClick(object sender, MouseButtonEventArgs e)
        {
            Close();
        }

        public static void ShowToast(string title, string message)
        {
            Application.Current?.Dispatcher.InvokeAsync(() =>
            {
                try
                {
                    var toast = new NotificationToastWindow(title, message);
                    toast.Show();
                }
                catch { }
            });
        }
    }
}