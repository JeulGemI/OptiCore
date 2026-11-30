using OptiCore.UI.Themes;
using System.Collections.ObjectModel;
using System.Linq;
using System.Windows;
using System.Windows.Input;
using OptiCore.Models.System;
using OptiCore.Services.Game;
using OptiCore.UI.Views.Rebuild;

namespace OptiCore.UI.Views.Rebuild.Modals
{
    public partial class SuppressedNotificationModalWindow : Window
    {
        private readonly ObservableCollection<SuppressedNotificationEntry> _items = new();

        public SuppressedNotificationModalWindow()
        {
            InitializeComponent();
            SuppressedItemsControl.ItemsSource = _items;
            RefreshList();
        }

        private void RefreshList()
        {
            _items.Clear();
            foreach (var item in SuppressedNotificationService.LoadAll())
            {
                _items.Add(item);
            }

            TxtSuppressedCount.Text = $"{_items.Count}개 차단됨";
            EmptyStatePanel.Visibility = _items.Count == 0 ? Visibility.Visible : Visibility.Collapsed;
            ListScrollViewer.Visibility = _items.Count > 0 ? Visibility.Visible : Visibility.Collapsed;
            BtnRestoreSelected.IsEnabled = _items.Count > 0;
            BtnClearAll.IsEnabled = _items.Count > 0;
        }

        private void OnHeaderMouseLeftButtonDown(object sender, MouseButtonEventArgs e)
        {
            if (e.ChangedButton == MouseButton.Left)
            {
                try { DragMove(); } catch { }
            }
        }

        private void OnRestoreSelectedClick(object sender, RoutedEventArgs e)
        {
            var selected = _items.Where(x => x.IsSelected).ToList();
            if (selected.Count == 0)
            {
                MainWindowV2.Instance?.ShowToast("차단을 해제할 게임을 하나 이상 선택해 주세요.", ToastType.Warning);
                return;
            }

            int removed = SuppressedNotificationService.RemoveByIds(selected.Select(x => x.Id));
            RefreshList();
            MainWindowV2.Instance?.ShowToast($"{removed}개 게임의 감지 알림이 정상 복원되었습니다.", ToastType.Success);
        }

        private void OnClearAllClick(object sender, RoutedEventArgs e)
        {
            if (_items.Count == 0) return;

            var confirm = new DarkConfirmModalWindow(
                title: "전체 알림 차단 해제",
                message: $"등록된 {_items.Count}개 게임의 알림 차단을 모두 해제하시겠습니까?\n해제 즉시 모든 게임 감지 알림이 정상 수신됩니다.",
                confirmButtonText: "전체 해제"
            )
            {
                Owner = this
            };

            if (confirm.ShowDialog() != true) return;

            int count = SuppressedNotificationService.ClearAll();
            RefreshList();
            MainWindowV2.Instance?.ShowToast($"총 {count}개 게임의 알림 차단이 모두 해제되었습니다.", ToastType.Success);
        }

        private void OnCloseClick(object sender, RoutedEventArgs e) => Close();
    }
}