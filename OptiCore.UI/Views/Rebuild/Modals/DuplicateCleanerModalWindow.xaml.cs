using OptiCore.UI.Themes;
using System;
using System.Collections.ObjectModel;
using System.ComponentModel;
using System.IO;
using System.Linq;
using System.Threading;
using System.Windows;
using System.Windows.Input;
using Microsoft.Win32;
using OptiCore.Models.System;
using OptiCore.Services.System;
using OptiCore.UI.Views.Rebuild;

namespace OptiCore.UI.Views.Rebuild.Modals
{
    public partial class DuplicateCleanerModalWindow : Window
    {
        private readonly DuplicateFileAnalysisService _service = new();
        private readonly ObservableCollection<DuplicateCandidateGroup> _groups = new();
        private CancellationTokenSource? _cts;
        private string _approvedDangerousPath = string.Empty;
        private bool _isBusy = false;

        public DuplicateCleanerModalWindow()
        {
            InitializeComponent();
            TopCardsItemsControl.ItemsSource = _groups;
            Closing += OnWindowClosing;

            string defaultDownloads = Path.Combine(
                Environment.GetFolderPath(Environment.SpecialFolder.UserProfile),
                "Downloads");
            TxtTargetPath.Text = Directory.Exists(defaultDownloads)
                ? defaultDownloads
                : Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments);

            ChkMoveToVault.ToolTip = $"보관 폴더 경로: {DuplicateFileAnalysisService.GetVaultRootDirectory()}";
        }

        private void OnWindowClosing(object? sender, CancelEventArgs e)
        {
            if (_isBusy)
            {
                e.Cancel = true;
            }
        }

        private void SetBusyState(bool isBusy)
        {
            _isBusy = isBusy;
            TxtTargetPath.IsEnabled = !isBusy;
            BtnBrowseFolder.IsEnabled = !isBusy;
            BtnStartScan.IsEnabled = !isBusy;
            BtnCloseHeader.IsEnabled = !isBusy;
            BtnCloseFooter.IsEnabled = !isBusy;
            ChkMoveToVault.IsEnabled = !isBusy;
            BtnExecuteClean.IsEnabled = !isBusy && _groups.Count > 0;
        }

        private void OnHeaderMouseLeftButtonDown(object sender, MouseButtonEventArgs e)
        {
            if (e.ChangedButton == MouseButton.Left)
            {
                try { DragMove(); } catch { }
            }
        }

        private void OnCloseClick(object sender, RoutedEventArgs e)
        {
            if (_isBusy) return;
            _cts?.Cancel();
            Close();
        }

        private void OnBrowseFolderClick(object sender, RoutedEventArgs e)
        {
            if (_isBusy) return;

            var dialog = new OpenFolderDialog
            {
                Title = "중복 파일 정밀 분석 대상 폴더 선택",
                InitialDirectory = Directory.Exists(TxtTargetPath.Text)
                    ? TxtTargetPath.Text
                    : Environment.GetFolderPath(Environment.SpecialFolder.UserProfile)
            };

            if (dialog.ShowDialog(this) == true && !string.IsNullOrWhiteSpace(dialog.FolderName))
            {
                string selected = dialog.FolderName;
                if (!VerifyPathSafety(selected)) return;

                TxtTargetPath.Text = selected;
                TxtStatusSummary.Text = $"대상 경로 등록 완료: {selected}";
            }
        }

        private bool VerifyPathSafety(string path)
        {
            if (!DuplicateFileAnalysisService.IsDangerousPath(path, out string reason))
                return true;

            if (string.Equals(_approvedDangerousPath, path.TrimEnd('\\'), StringComparison.OrdinalIgnoreCase))
                return true;

            var warningModal = new DangerousPathWarningModal(path, reason)
            {
                Owner = this
            };

            if (warningModal.ShowDialog() == true)
            {
                _approvedDangerousPath = path.TrimEnd('\\');
                MainWindowV2.Instance?.ShowToast("시스템 보호 경고 확인 후 분석 경로가 등록되었습니다.", ToastType.Warning);
                return true;
            }

            MainWindowV2.Instance?.ShowToast("시스템 핵심 경로 등록이 취소되었습니다.", ToastType.Info);
            return false;
        }

        private async void OnStartScanClick(object sender, RoutedEventArgs e)
        {
            if (_isBusy) return;

            string target = TxtTargetPath.Text.Trim();
            if (string.IsNullOrWhiteSpace(target) || !Directory.Exists(target))
            {
                MainWindowV2.Instance?.ShowToast("유효한 폴더 경로를 입력하거나 선택해 주세요.", ToastType.Warning);
                return;
            }

            if (!VerifyPathSafety(target)) return;

            _cts?.Cancel();
            _cts = new CancellationTokenSource();

            try
            {
                _groups.Clear();
                SetBusyState(true);
                TxtScanBtnLabel.Text = "분석 중...";
                CardsScrollViewer.Visibility = Visibility.Collapsed;
                EmptyStatePanel.Visibility = Visibility.Visible;
                ScanProgressPanel.Visibility = Visibility.Visible;
                ScanProgressBar.Value = 0;
                TxtScanPercent.Text = "0%";
                TxtScanProgressDetail.Text = "분석 준비 중...";
                TxtEmptyStateTitle.Text = "중복 파일 정밀 분석 진행 중...";
                TxtEmptyStateSub.Text = "파일명 정규화 · 가변 용량 오차 · 4KB 청크 해시를 비동기로 대조하고 있습니다.";

                var progress = new Progress<DuplicateScanProgress>(p =>
                {
                    int pct = Math.Clamp(p.Percent, 0, 100);
                    ScanProgressBar.Value = pct;
                    TxtScanPercent.Text = $"{pct}%";
                    TxtScanProgressDetail.Text = p.Message;
                    TxtStatusSummary.Text = $"{p.Message} ({pct}%)";
                });

                var summary = await _service.ScanAsync(target, progress, _cts.Token);

                foreach (var group in summary.TopGroups)
                {
                    _groups.Add(group);
                }

                ScanProgressPanel.Visibility = Visibility.Collapsed;

                if (_groups.Count > 0)
                {
                    EmptyStatePanel.Visibility = Visibility.Collapsed;
                    CardsScrollViewer.Visibility = Visibility.Visible;

                    string reclaimText = DuplicateFileEntry.FormatBytes(summary.TotalReclaimableBytes);
                    TxtStatusSummary.Text = $"스캔 {summary.ScannedFileCount:N0}개 · 중복 후보 {summary.TotalMatchedPairs:N0}쌍 중 Top {_groups.Count} 선별 (절감 가능 {reclaimText})";
                    MainWindowV2.Instance?.ShowToast($"중복 파일 분석 완료: Top {_groups.Count} 그룹 발견 (절감 가능 {reclaimText})", ToastType.Success);
                }
                else
                {
                    TxtEmptyStateTitle.Text = "70점 이상의 중복 후보 파일이 발견되지 않았습니다.";
                    TxtEmptyStateSub.Text = $"총 {summary.ScannedFileCount:N0}개 파일을 검사했으며 디스크가 깔끔한 상태입니다.";
                    TxtStatusSummary.Text = $"분석 완료 · 중복 후보 없음 (스캔 {summary.ScannedFileCount:N0}개)";
                    MainWindowV2.Instance?.ShowToast("중복 파일 분석 완료: 정리할 중복 후보가 없습니다.", ToastType.Info);
                }
            }
            catch (OperationCanceledException)
            {
                ScanProgressPanel.Visibility = Visibility.Collapsed;
                TxtStatusSummary.Text = "분석이 취소되었습니다.";
            }
            catch (Exception ex)
            {
                ScanProgressPanel.Visibility = Visibility.Collapsed;
                MainWindowV2.Instance?.ShowToast($"분석 중 오류 발생: {ex.Message}", ToastType.Error);
            }
            finally
            {
                TxtScanBtnLabel.Text = "정밀 분석";
                SetBusyState(false);
            }
        }

        private async void OnExecuteCleanClick(object sender, RoutedEventArgs e)
        {
            if (_isBusy) return;

            var selected = _groups.Where(g => g.IsSelected).ToList();
            if (selected.Count == 0)
            {
                MainWindowV2.Instance?.ShowToast("정리할 중복 항목을 하나 이상 선택해 주세요.", ToastType.Warning);
                return;
            }

            bool moveToVault = ChkMoveToVault.IsChecked == true;
            string modeLabel = moveToVault ? "안전 보관 폴더(.vault)로 이동" : "영구 삭제";
            string totalSize = DuplicateFileEntry.FormatBytes(selected.Sum(x => x.DuplicateFile.SizeBytes));

            var confirm = new DarkConfirmModalWindow(
                title: "중복 파일 정리 확인",
                message: $"선택한 {selected.Count}개의 사본 파일({totalSize})을 {modeLabel} 처리하시겠습니까?\n원본 추정 파일은 안전하게 보존됩니다.",
                confirmButtonText: moveToVault ? "보관 폴더로 이동" : "영구 삭제"
            )
            {
                Owner = this
            };

            if (confirm.ShowDialog() != true) return;

            try
            {
                SetBusyState(true);

                TxtStatusSummary.Text = "Windows 시스템 복원 지점 생성 중...";
                var restoreResult = await SystemRestorePointService.CreateSafeCleanupSnapshotAsync("OptiCore Safe Cleanup Snapshot");
                MainWindowV2.Instance?.ShowToast(restoreResult.Message, restoreResult.Success ? ToastType.Success : ToastType.Info);

                var result = await _service.ExecuteCleanupAsync(selected, moveToVault);
                string freedText = DuplicateFileEntry.FormatBytes(result.FreedBytes);

                foreach (var item in selected)
                {
                    if (!File.Exists(item.DuplicateFile.FullPath))
                    {
                        _groups.Remove(item);
                    }
                }

                if (_groups.Count == 0)
                {
                    CardsScrollViewer.Visibility = Visibility.Collapsed;
                    EmptyStatePanel.Visibility = Visibility.Visible;
                    TxtEmptyStateTitle.Text = "선택한 중복 파일 정리가 완료되었습니다.";
                    TxtEmptyStateSub.Text = moveToVault
                        ? $"보관 폴더 경로: {result.VaultDirectory}"
                        : "선택한 사본 파일이 정상적으로 제거되었습니다.";
                }

                TxtStatusSummary.Text = $"정리 완료 · {result.ProcessedCount}개 처리 ({freedText} 확보)";
                MainWindowV2.Instance?.ShowToast(
                    moveToVault
                        ? $"중복 파일 {result.ProcessedCount}개를 보관 폴더로 이동했습니다 ({freedText})."
                        : $"중복 파일 {result.ProcessedCount}개를 정리했습니다 ({freedText} 확보).",
                    ToastType.Success);
            }
            catch (Exception ex)
            {
                MainWindowV2.Instance?.ShowToast($"정리 작업 중 오류 발생: {ex.Message}", ToastType.Error);
            }
            finally
            {
                SetBusyState(false);
            }
        }
    }
}