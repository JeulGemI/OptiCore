using OptiCore.UI.Themes;
using System;
using System.Collections.ObjectModel;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Windows;
using System.Windows.Input;
using OptiCore.Models.System;
using OptiCore.Services.System;
using OptiCore.UI.Views.Rebuild;

namespace OptiCore.UI.Views.Rebuild.Modals
{
    public partial class VaultManagerModalWindow : Window
    {
        private readonly ObservableCollection<VaultManifestEntry> _entries = new();

        public VaultManagerModalWindow()
        {
            InitializeComponent();
            VaultItemsControl.ItemsSource = _entries;
            TxtVaultPathHint.Text = $"보관 경로: {VaultManagerService.GetVaultRootDirectory()}";
            RefreshList();
        }

        private void RefreshList()
        {
            _entries.Clear();
            var loaded = VaultManagerService.LoadEntries();
            foreach (var item in loaded)
            {
                _entries.Add(item);
            }

            long totalBytes = _entries.Sum(x => x.SizeBytes);
            TxtVaultCountBadge.Text = $"{_entries.Count}개 보관 중";
            EmptyStatePanel.Visibility = _entries.Count == 0 ? Visibility.Visible : Visibility.Collapsed;
            ListScrollViewer.Visibility = _entries.Count > 0 ? Visibility.Visible : Visibility.Collapsed;
            BtnRestoreSelected.IsEnabled = _entries.Count > 0;
            BtnPermanentDelete.IsEnabled = _entries.Count > 0;
            ChkSelectAll.IsChecked = false;
            TxtFooterSummary.Text = _entries.Count > 0
                ? $"총 {_entries.Count}개 파일 ({DuplicateFileEntry.FormatBytes(totalBytes)}) 보관 중"
                : "보관 폴더가 비어 있습니다.";
        }

        private void OnHeaderMouseLeftButtonDown(object sender, MouseButtonEventArgs e)
        {
            if (e.ChangedButton == MouseButton.Left)
            {
                try { DragMove(); } catch { }
            }
        }

        private void OnSelectAllChanged(object sender, RoutedEventArgs e)
        {
            bool check = ChkSelectAll.IsChecked == true;
            foreach (var item in _entries)
            {
                item.IsSelected = check;
            }
            VaultItemsControl.Items.Refresh();
        }

        private void OnOpenExplorerClick(object sender, RoutedEventArgs e)
        {
            try
            {
                string root = VaultManagerService.GetVaultRootDirectory();
                Directory.CreateDirectory(root);
                Process.Start(new ProcessStartInfo("explorer.exe", $"\"{root}\"") { UseShellExecute = true });
            }
            catch (Exception ex)
            {
                MainWindowV2.Instance?.ShowToast($"보관 폴더 열기 실패: {ex.Message}", ToastType.Error);
            }
        }

        private async void OnRestoreSelectedClick(object sender, RoutedEventArgs e)
        {
            var selected = _entries.Where(x => x.IsSelected).ToList();
            if (selected.Count == 0)
            {
                MainWindowV2.Instance?.ShowToast("복원할 파일을 하나 이상 선택해 주세요.", ToastType.Warning);
                return;
            }

            BtnRestoreSelected.IsEnabled = false;
            BtnPermanentDelete.IsEnabled = false;

            try
            {
                var result = await VaultManagerService.RestoreEntriesAsync(selected);
                RefreshList();

                if (result.SuccessCount > 0)
                {
                    MainWindowV2.Instance?.ShowToast(
                        $"{result.SuccessCount}개 파일을 원래 위치로 안전하게 복원했습니다 ({DuplicateFileEntry.FormatBytes(result.TotalBytes)}).",
                        ToastType.Success);
                }
                else if (result.SkippedCount > 0)
                {
                    MainWindowV2.Instance?.ShowToast(
                        "원본 경로 메타데이터가 없는 파일은 자동 복원할 수 없습니다. 탐색기에서 직접 확인해 주세요.",
                        ToastType.Warning);
                }
                else
                {
                    MainWindowV2.Instance?.ShowToast("파일 복원에 실패했습니다.", ToastType.Error);
                }
            }
            catch (Exception ex)
            {
                MainWindowV2.Instance?.ShowToast($"복원 중 오류 발생: {ex.Message}", ToastType.Error);
                RefreshList();
            }
        }

        private async void OnPermanentDeleteClick(object sender, RoutedEventArgs e)
        {
            var selected = _entries.Where(x => x.IsSelected).ToList();
            if (selected.Count == 0)
            {
                MainWindowV2.Instance?.ShowToast("영구 삭제할 파일을 하나 이상 선택해 주세요.", ToastType.Warning);
                return;
            }

            string sizeText = DuplicateFileEntry.FormatBytes(selected.Sum(x => x.SizeBytes));
            var confirm = new DarkConfirmModalWindow(
                title: "보관 파일 영구 삭제 확인",
                message: $"선택한 {selected.Count}개의 보관 파일({sizeText})을 영구 삭제하시겠습니까?\n삭제된 파일은 다시 복구할 수 없습니다.",
                confirmButtonText: "영구 삭제"
            )
            {
                Owner = this
            };

            if (confirm.ShowDialog() != true) return;

            BtnRestoreSelected.IsEnabled = false;
            BtnPermanentDelete.IsEnabled = false;

            try
            {
                var result = await VaultManagerService.DeleteEntriesPermanentlyAsync(selected);
                RefreshList();
                MainWindowV2.Instance?.ShowToast(
                    $"보관 파일 {result.SuccessCount}개를 영구 삭제했습니다 ({DuplicateFileEntry.FormatBytes(result.TotalBytes)} 확보).",
                    ToastType.Success);
            }
            catch (Exception ex)
            {
                MainWindowV2.Instance?.ShowToast($"영구 삭제 중 오류 발생: {ex.Message}", ToastType.Error);
                RefreshList();
            }
        }

        private void OnCloseClick(object sender, RoutedEventArgs e) => Close();
    }
}