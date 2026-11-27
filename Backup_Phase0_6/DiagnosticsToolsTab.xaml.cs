using System;
using System.Windows;
using System.Windows.Controls;

namespace OptiCore.UI.Views.Tabs
{
    public partial class DiagnosticsToolsTab : UserControl
    {
        public DiagnosticsToolsTab()
        {
            InitializeComponent();
            // TODO: Part 1-B-3 이후 각 서비스 컨테이너를 통한 의존성 주입 예정
        }
    }

        // [Phase 0.5] 전역 자동 주입 스텁 (CS1061 방지)
        private void OnCursorLockToggleClick(object sender, System.Windows.RoutedEventArgs e) { }
        // [Phase 0.5] 전역 자동 주입 스텁 (CS1061 방지)
        private void OnSensitivityInputChanged(object sender, System.Windows.RoutedEventArgs e) { }
        // [Phase 0.5] 전역 자동 주입 스텁 (CS1061 방지)
        private void OnCopySensClick(object sender, System.Windows.RoutedEventArgs e) { }
    }
}