using System;
using System.Windows;
using System.Windows.Controls;

namespace OptiCore.UI.Views.Dialogs
{
    public partial class ColorPaletteDialog : Window
    {
        public ColorPaletteDialog()
        {
            InitializeComponent();
        }

        private void OnSaveProfileClick(object sender, System.Windows.RoutedEventArgs e) { }

        private void OnCopyShareClick(object sender, System.Windows.RoutedEventArgs e) { }

        private void OnPasteShareClick(object sender, System.Windows.RoutedEventArgs e) { }

        private void OnCancelClick(object sender, System.Windows.RoutedEventArgs e) {
        }

        private void OnSatChanged(object sender, System.Windows.RoutedEventArgs e) { }

        private void OnLightChanged(object sender, System.Windows.RoutedEventArgs e) { }

        private void OnHarmonyChanged(object sender, System.Windows.RoutedEventArgs e) { }

        private void OnGradientIntensityChanged(object sender, System.Windows.RoutedEventArgs e) { }

        private void OnHexChanged(object sender, System.Windows.RoutedEventArgs e) { }
    }
}