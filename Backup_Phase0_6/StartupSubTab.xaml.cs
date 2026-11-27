using System;
using System.Windows;
using System.Windows.Controls;

namespace OptiCore.UI.Views.Tabs.SubTabs
{
    public partial class StartupSubTab : UserControl
    {
        public StartupSubTab()
        {
            InitializeComponent();
            // TODO: Part 1-B-3 이후 각 서비스 컨테이너를 통한 의존성 주입 예정
        }
    }

        // [Phase 0.5] 전역 자동 주입 스텁 (CS1061 방지)
        private void OnStartupSelectionChanged(object sender, System.Windows.RoutedEventArgs e) { }
        // [Phase 0.5] 전역 자동 주입 스텁 (CS1061 방지)
        private void OnRowToggleChanged(object sender, System.Windows.RoutedEventArgs e) { }
        // [Phase 0.5] 전역 자동 주입 스텁 (CS1061 방지)
        private void OnScanClick(object sender, System.Windows.RoutedEventArgs e) { }
        // [Phase 0.5] 전역 자동 주입 스텁 (CS1061 방지)
        private void OnDeleteClick(object sender, System.Windows.RoutedEventArgs e) { }
        // [Phase 0.5] 전역 자동 주입 스텁 (CS1061 방지)
        private void OnOpenLocationClick(object sender, System.Windows.RoutedEventArgs e) { }
    }
}