using OptiCore.UI.Themes;
using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Diagnostics;
using System.Linq;
using System.Runtime.InteropServices;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
using System.Windows.Threading;

namespace OptiCore.UI.Views.Rebuild.Tabs
{
    public class ProcessItemModel
    {
        public int Pid { get; set; }
        public string ProcessName { get; set; } = string.Empty;
        public double WorkingSetMb { get; set; }
        public string WorkingSetText => $"{WorkingSetMb:F1} MB";
        public double CpuPercent { get; set; }
        public string CpuText => $"{CpuPercent:F1}%";
        public int Tier { get; set; } // 0: 시스템 보호, 1: 상주 앱, 2: 정리 권장, 3: 집중 정리
        public string TierText { get; set; } = string.Empty;
        public string TierBg { get; set; } = string.Empty;
        public string TierBorder { get; set; } = string.Empty;
        public string TierFg { get; set; } = string.Empty;
        public bool IsActionEnabled => Tier != 0;
        public bool IsTier0 => Tier == 0;
    }

    public partial class ProcessPolicyRebuildTab : UserControl
    {
        [DllImport("psapi.dll", SetLastError = true)]
        private static extern bool EmptyWorkingSet(IntPtr hProcess);

        private readonly ObservableCollection<ProcessItemModel> _processes = new();
        private ICollectionView? _collectionView;
        private readonly DispatcherTimer _autoRefreshTimer;
        private bool _isRefreshing = false;
        private Window? _parentWindow;

        // Tier 0: 시스템 필수 (조작 잠금)
        private static readonly HashSet<string> ProtectedSystemProcesses = new(StringComparer.OrdinalIgnoreCase)
        {
            "System", "Registry", "smss", "csrss", "wininit", "services", "lsass", "svchost",
            "fontdrvhost", "winlogon", "dwm", "sihost", "taskhostw", "explorer", "RuntimeBroker",
            "SecurityHealthService", "SearchHost", "StartMenuExperienceHost", "OptiCore"
        };

        // Tier 1: 상주 앱 (게임 런처, 메신저 등 사용자 핵심 앱)
        private static readonly HashSet<string> CautionCoreProcesses = new(StringComparer.OrdinalIgnoreCase)
        {
            "Steam", "steamwebhelper", "RiotClientServices", "VALORANT", "VALORANT-Win64-Shipping",
            "Discord", "EpicGamesLauncher", "Battle.net"
        };

        // Tier 2: 정리 권장 (백그라운드 웹 브라우저 등)
        private static readonly HashSet<string> BrowserProcesses = new(StringComparer.OrdinalIgnoreCase)
        {
            "chrome", "msedge", "whale", "firefox", "brave", "opera", "iexplore"
        };

        public ProcessPolicyRebuildTab()
        {
            InitializeComponent();

            _autoRefreshTimer = new DispatcherTimer
            {
                Interval = TimeSpan.FromSeconds(5)
            };
            _autoRefreshTimer.Tick += OnAutoRefreshTimerTick;

            Loaded += OnLoaded;
            Unloaded += OnUnloaded;
            IsVisibleChanged += OnIsVisibleChanged;
        }

        private async void OnLoaded(object sender, RoutedEventArgs e)
        {
            if (_collectionView == null)
            {
                _collectionView = CollectionViewSource.GetDefaultView(_processes);
                _collectionView.Filter = FilterPredicate;
                ApplyMultiSort();
                ProcessDataGrid.ItemsSource = _collectionView;
            }

            _parentWindow = Window.GetWindow(this);
            if (_parentWindow != null)
            {
                _parentWindow.Activated += OnWindowActivated;
                _parentWindow.Deactivated += OnWindowDeactivated;
            }

            await RefreshProcessesAsync();
            UpdateTimerState();
        }

        private void OnUnloaded(object sender, RoutedEventArgs e)
        {
            _autoRefreshTimer.Stop();
            if (_parentWindow != null)
            {
                _parentWindow.Activated -= OnWindowActivated;
                _parentWindow.Deactivated -= OnWindowDeactivated;
            }
        }

        private void OnWindowActivated(object? sender, EventArgs e)
        {
            UpdateTimerState();
        }

        private void OnWindowDeactivated(object? sender, EventArgs e)
        {
            UpdateTimerState();
        }

        private void OnIsVisibleChanged(object sender, DependencyPropertyChangedEventArgs e)
        {
            UpdateTimerState();
            if (IsVisible)
            {
                _ = RefreshProcessesAsync();
            }
        }

        /// <summary>
        /// 조건부 스마트 타이머 제어: 창이 활성화되어 있고 현재 탭이 표출 중일 때만 5초 타이머 기동
        /// </summary>
        private void UpdateTimerState()
        {
            bool isWinActive = _parentWindow != null && _parentWindow.IsActive;
            bool isTabVisible = IsVisible;

            if (isWinActive && isTabVisible)
            {
                if (!_autoRefreshTimer.IsEnabled)
                {
                    _autoRefreshTimer.Start();
                }
            }
            else
            {
                if (_autoRefreshTimer.IsEnabled)
                {
                    _autoRefreshTimer.Stop();
                }
            }
        }

        private async void OnAutoRefreshTimerTick(object? sender, EventArgs e)
        {
            bool isWinActive = _parentWindow != null && _parentWindow.IsActive;
            if (isWinActive && IsVisible)
            {
                await RefreshProcessesAsync();
            }
            else
            {
                _autoRefreshTimer.Stop();
            }
        }

        private async void OnRefreshProcessesClick(object sender, RoutedEventArgs e)
        {
            _autoRefreshTimer.Stop();
            await RefreshProcessesAsync();
            UpdateTimerState();
        }

        private async Task RefreshProcessesAsync()
        {
            if (_isRefreshing) return;
            _isRefreshing = true;

            try
            {
                BtnRefreshProcesses.IsEnabled = false;

                var list = await Task.Run(async () =>
                {
                    var result = new List<ProcessItemModel>();
                    var procList = Process.GetProcesses();

                    var initialTimes = new Dictionary<int, TimeSpan>();
                    foreach (var p in procList)
                    {
                        try
                        {
                            initialTimes[p.Id] = p.TotalProcessorTime;
                        }
                        catch { }
                    }

                    var sw = Stopwatch.StartNew();
                    await Task.Delay(150);
                    sw.Stop();

                    double elapsedMs = sw.Elapsed.TotalMilliseconds;
                    double totalCpuCapacityMs = elapsedMs * Environment.ProcessorCount;

                    foreach (var p in procList)
                    {
                        try
                        {
                            double mb = p.WorkingSet64 / (1024.0 * 1024.0);
                            int tier = 3;
                            string text = "집중 정리";
                            string bg = "#064E3B";
                            string border = "#059669";
                            string fg = "#34D399";

                            if (ProtectedSystemProcesses.Contains(p.ProcessName) || p.Id <= 4)
                            {
                                tier = 0;
                                text = "보호";
                                bg = "#4C0519";
                                border = "#E11D48";
                                fg = "#FB7185";
                            }
                            else if (CautionCoreProcesses.Contains(p.ProcessName))
                            {
                                tier = 1;
                                text = "주의 대상";
                                bg = "#451A03";
                                border = "#D97706";
                                fg = "#FBBF24";
                            }
                            else if (BrowserProcesses.Contains(p.ProcessName))
                            {
                                tier = 2;
                                text = "정리 권장";
                                bg = "#3F2C06";
                                border = "#B45309";
                                fg = "#FDE047";
                            }

                            double cpu = 0.0;
                            if (initialTimes.TryGetValue(p.Id, out var prevTime))
                            {
                                try
                                {
                                    var curTime = p.TotalProcessorTime;
                                    double deltaMs = (curTime - prevTime).TotalMilliseconds;
                                    if (totalCpuCapacityMs > 0 && deltaMs > 0)
                                    {
                                        cpu = Math.Max(0.0, Math.Min(100.0, (deltaMs / totalCpuCapacityMs) * 100.0));
                                    }
                                }
                                catch
                                {
                                    cpu = 0.0;
                                }
                            }

                            result.Add(new ProcessItemModel
                            {
                                Pid = p.Id,
                                ProcessName = p.ProcessName,
                                WorkingSetMb = mb,
                                CpuPercent = cpu,
                                Tier = tier,
                                TierText = text,
                                TierBg = bg,
                                TierBorder = border,
                                TierFg = fg
                            });
                        }
                        catch { }
                    }

                    return result;
                });

                _processes.Clear();
                foreach (var item in list)
                {
                    _processes.Add(item);
                }

                TxtProcessCountBadge.Text = $"({_processes.Count}개)";
                UpdateTotalMemorySummary();
                ApplyMultiSort();
            }
            catch (Exception ex)
            {
                Debug.WriteLine($"[OptiCore] Process Refresh Failed: {ex.Message}");
            }
            finally
            {
                BtnRefreshProcesses.IsEnabled = true;
                _isRefreshing = false;
            }
        }

        private async void OnRowTrimClick(object sender, RoutedEventArgs e)
        {
            if (sender is not FrameworkElement fe || fe.DataContext is not ProcessItemModel item) return;
            if (item.Tier == 0) return;

            _autoRefreshTimer.Stop();
            try
            {
                string targetLabel = item.ProcessName;
                var confirmModal = new OptiCore.UI.Views.Rebuild.Modals.DarkConfirmModalWindow(
                    "프로세스 메모리 회수 확인",
                    $"[Tier {item.Tier}] {targetLabel} (PID: {item.Pid})\n현재 점유 메모리: {item.WorkingSetMb:F1} MB\n\n이 프로세스의 유휴 워킹셋 메모리를 수동 회수하시겠습니까?",
                    "메모리 회수")
                {
                    Owner = Window.GetWindow(this)
                };
                if (confirmModal.ShowDialog() != true) return;
            }
            finally
            {
                UpdateTimerState();
            }

            try
            {
                await Task.Run(() =>
                {
                    try
                    {
                        using var p = Process.GetProcessById(item.Pid);
                        EmptyWorkingSet(p.Handle);
                        p.Refresh();
                        item.WorkingSetMb = p.WorkingSet64 / (1024.0 * 1024.0);
                    }
                    catch { }
                });

                _collectionView?.Refresh();
                UpdateTotalMemorySummary();
            }
            catch (Exception ex)
            {
                Debug.WriteLine($"[OptiCore] Row Trim Error: {ex.Message}");
            }
        }

        private async void OnRowKillClick(object sender, RoutedEventArgs e)
        {
            if (sender is not FrameworkElement fe || fe.DataContext is not ProcessItemModel item) return;
            if (item.Tier == 0) return;

            _autoRefreshTimer.Stop();
            try
            {
                string targetLabel = item.ProcessName;
                string tierNotice = item.Tier == 1
                    ? "주의: Tier 1(상주 런처/주의 대상) 프로세스입니다. 실행 중인 게임이나 런처 연결이 끊어질 수 있습니다."
                    : "강제 종료 시 해당 프로그램의 저장되지 않은 작업 내용이 손실될 수 있습니다.";
                var confirmModal = new OptiCore.UI.Views.Rebuild.Modals.DarkConfirmModalWindow(
                    "프로세스 강제 종료 확인",
                    $"[Tier {item.Tier}] {targetLabel} (PID: {item.Pid})\n\n{tierNotice}\n정말 이 프로세스를 강제 종료하시겠습니까?",
                    "프로세스 종료")
                {
                    Owner = Window.GetWindow(this)
                };
                if (confirmModal.ShowDialog() != true) return;
            }
            finally
            {
                UpdateTimerState();
            }

            try
            {
                await Task.Run(() =>
                {
                    try
                    {
                        using var p = Process.GetProcessById(item.Pid);
                        p.Kill();
                        p.WaitForExit(1000);
                    }
                    catch { }
                });

                _processes.Remove(item);
                TxtProcessCountBadge.Text = $"({_processes.Count}개)";
                UpdateTotalMemorySummary();
            }
            catch (Exception ex)
            {
                Debug.WriteLine($"[OptiCore] Row Kill Error: {ex.Message}");
            }
        }

        private void UpdateTotalMemorySummary()
        {
            double totalMb = _processes.Sum(x => x.WorkingSetMb);
            TxtTotalMemorySummary.Text = $"총 감시 프로세스 메모리: {totalMb:N1} MB";
        }

        private bool FilterPredicate(object obj)
        {
            if (obj is not ProcessItemModel item) return false;

            bool showTier0 = ToggleTier0?.IsChecked == true;
            bool showTier1 = ToggleTier1?.IsChecked == true;
            bool showTier2 = ToggleTier2?.IsChecked == true;
            bool showTier3 = ToggleTier3?.IsChecked == true;

            if (item.Tier == 0) return showTier0;
            if (item.Tier == 1) return showTier1;
            if (item.Tier == 2) return showTier2;
            if (item.Tier == 3) return showTier3;

            return true;
        }

        private void OnTierToggleClick(object sender, RoutedEventArgs e)
        {
            _collectionView?.Refresh();
        }

        private void OnSortCriteriaChanged(object sender, SelectionChangedEventArgs e)
        {
            ApplyMultiSort();
        }

        private void ApplyMultiSort()
        {
            if (_collectionView == null || ComboSortCriteria == null) return;

            _collectionView.SortDescriptions.Clear();
            _collectionView.SortDescriptions.Add(new SortDescription("Tier", ListSortDirection.Ascending));

            switch (ComboSortCriteria.SelectedIndex)
            {
                case 0:
                    _collectionView.SortDescriptions.Add(new SortDescription("WorkingSetMb", ListSortDirection.Descending));
                    break;
                case 1:
                    _collectionView.SortDescriptions.Add(new SortDescription("WorkingSetMb", ListSortDirection.Ascending));
                    break;
                case 2:
                    _collectionView.SortDescriptions.Add(new SortDescription("CpuPercent", ListSortDirection.Descending));
                    break;
                case 3:
                    _collectionView.SortDescriptions.Add(new SortDescription("CpuPercent", ListSortDirection.Ascending));
                    break;
                case 4:
                    _collectionView.SortDescriptions.Add(new SortDescription("ProcessName", ListSortDirection.Ascending));
                    break;
            }
        }
    }
}