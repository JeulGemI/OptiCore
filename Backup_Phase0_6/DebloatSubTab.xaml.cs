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
            // TODO: Part 1-B-3 이후 각 서비스 컨테이너를 통한 의존성 주입 예정
        }
    }

        // [Phase 0.5] 전역 자동 주입 스텁 (CS1061 방지)
        private void OnAppxItemChecked(object sender, System.Windows.RoutedEventArgs e) { }
        // [Phase 0.5] 전역 자동 주입 스텁 (CS1061 방지)
        private void OnScanAppxClick(object sender, System.Windows.RoutedEventArgs e) { }
        // [Phase 0.5] 전역 자동 주입 스텁 (CS1061 방지)
        private void OnRemoveAppxClick(object sender, System.Windows.RoutedEventArgs e) { }
        // [Phase 0.5] 전역 자동 주입 스텁 (CS1061 방지)
        private void OnTelemetryToggleClick(object sender, System.Windows.RoutedEventArgs e) { }
    }
}