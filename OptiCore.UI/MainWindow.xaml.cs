using System;
using System.Diagnostics;
using System.Threading;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using OptiCore.UI.Services;

namespace OptiCore.UI
{
    public partial class MainWindow : Window
    {
        private TrayService? _trayService;
        private CancellationTokenSource? _telemetryCts;
        private ulong _totalRamBytes;

        public MainWindow()
        {
            InitializeComponent();

            this.Loaded += (s, e) =>
            {
                if (SidebarListBox.SelectedIndex == -1)
                {
                    SidebarListBox.SelectedIndex = 0;
                }
                InitializeTrayService();
                InitializeTelemetry();
            };

            this.Closing += (s, e) =>
            {
                _telemetryCts?.Cancel();
                _telemetryCts?.Dispose();
                _trayService?.Dispose();
            };
        }

        #region 1. 시스템 트레이(^) 서비스 파이프라인
        private void InitializeTrayService()
        {
            try
            {
                _trayService = new TrayService(
                    onOpenWindow: () =>
                    {
                        Dispatcher.Invoke(() =>
                        {
                            Show();
                            WindowState = WindowState.Normal;
                            Activate();
                        });
                    },
                    onDeepClean: () =>
                    {
                        Dispatcher.Invoke(() =>
                        {
                            if (SidebarListBox != null) SidebarListBox.SelectedIndex = 5; // 윈도우 정리
                            Show();
                            WindowState = WindowState.Normal;
                            Activate();
                        });
                    },
                    onToggleOsd: () => { },
                    onExit: () =>
                    {
                        Dispatcher.Invoke(() =>
                        {
                            _trayService?.Dispose();
                            _trayService = null;
                            Application.Current.Shutdown();
                        });
                    }
                );

                _trayService.Show();
            }
            catch (Exception ex)
            {
                Debug.WriteLine($"[MainWindow] TrayService init error: {ex.Message}");
            }
        }
        #endregion

        #region 2. 사이드바 7대 정규 탭 1:1 직결 라우팅
        private void SidebarListBox_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            if (SidebarListBox == null || MainTabControl == null) return;
            int idx = SidebarListBox.SelectedIndex;
            if (idx >= 0 && idx < MainTabControl.Items.Count)
            {
                MainTabControl.SelectedIndex = idx;
            }
        }
        #endregion

        #region 3. 커스텀 타이틀바 윈도우 컨트롤
        private void OnTitleBarMouseDown(object sender, MouseButtonEventArgs e)
        {
            if (e.ChangedButton == MouseButton.Left)
            {
                try { DragMove(); } catch { }
            }
        }

        private void OnMinimizeClick(object sender, RoutedEventArgs e)
        {
            WindowState = WindowState.Minimized;
        }

        private void OnMaximizeRestoreClick(object sender, RoutedEventArgs e)
        {
            if (WindowState == WindowState.Maximized)
            {
                WindowState = WindowState.Normal;
                if (MaximizeIcon != null) MaximizeIcon.Visibility = Visibility.Visible;
                if (RestoreIcon != null) RestoreIcon.Visibility = Visibility.Collapsed;
            }
            else
            {
                WindowState = WindowState.Maximized;
                if (MaximizeIcon != null) MaximizeIcon.Visibility = Visibility.Collapsed;
                if (RestoreIcon != null) RestoreIcon.Visibility = Visibility.Visible;
            }
        }

        private void OnCloseClick(object sender, RoutedEventArgs e)
        {
            Close();
        }
        #endregion

        #region 4. 하드웨어 텔레메트리 파이프라인
        public static event Action<int, int, int>? TelemetryUpdated;

        private void InitializeTelemetry()
        {
            _telemetryCts = new CancellationTokenSource();
            Task.Run(() => LoadStaticSpecsAsync(), _telemetryCts.Token);
            System.Threading.Tasks.Task.Run(() => TelemetryLoopAsync(_telemetryCts.Token), _telemetryCts.Token);
        }

        private async System.Threading.Tasks.Task LoadStaticSpecsAsync()
        {
            string cpuName = "-";
            string coreCount = "-";
            string gpuName = "-";
            string vram = "-";

            try
            {
                using (var searcher = new System.Management.ManagementObjectSearcher("SELECT Name, NumberOfCores FROM Win32_Processor"))
                {
                    foreach (var obj in searcher.Get())
                    {
                        cpuName = obj["Name"]?.ToString()?.Trim() ?? "-";
                        coreCount = obj["NumberOfCores"]?.ToString() ?? "-";
                        break;
                    }
                }

                using (var searcher = new System.Management.ManagementObjectSearcher("SELECT Name, AdapterRAM FROM Win32_VideoController"))
                {
                    foreach (var obj in searcher.Get())
                    {
                        gpuName = obj["Name"]?.ToString() ?? "-";
                        if (ulong.TryParse(obj["AdapterRAM"]?.ToString() ?? "0", out ulong bytes))
                            vram = (bytes / (1024.0 * 1024 * 1024)).ToString("0.##");
                        break;
                    }
                }

                using (var searcher = new System.Management.ManagementObjectSearcher("SELECT TotalVisibleMemorySize FROM Win32_OperatingSystem"))
                {
                    foreach (var obj in searcher.Get())
                    {
                        if (ulong.TryParse(obj["TotalVisibleMemorySize"]?.ToString() ?? "0", out ulong kb))
                            _totalRamBytes = kb * 1024;
                        break;
                    }
                }
            }
            catch { }

            var ramSpec = await OptiCore.Services.Hardware.HardwareSpecService.GetHardwareSpecAsync();
            await Application.Current.Dispatcher.InvokeAsync(() =>
            {
                if (SidebarCpuModelText != null) SidebarCpuModelText.Text = $"{cpuName}\n(Core : {coreCount})";
                if (SidebarGpuModelText != null) SidebarGpuModelText.Text = $"{gpuName}\n(VRAM : {vram}GB)";
                if (SidebarRamSpecText != null) SidebarRamSpecText.Text = !string.IsNullOrWhiteSpace(ramSpec.RamSummary) ? ramSpec.RamSummary : "RAM : System Memory\n16GB (Installed)";
            }, System.Windows.Threading.DispatcherPriority.Background);
        }

        private async System.Threading.Tasks.Task TelemetryLoopAsync(System.Threading.CancellationToken token)
        {
            try
            {
                using var cpuCounter = new System.Diagnostics.PerformanceCounter("Processor Information", "% Processor Utility", "_Total", true);
                using var ramCounter = new System.Diagnostics.PerformanceCounter("Memory", "Available Bytes", true);
                cpuCounter.NextValue(); 

                while (!token.IsCancellationRequested)
                {
                    await System.Threading.Tasks.Task.Delay(2000, token);

                    string cpuUsage = "-";
                    string ramUsage = "-";
                    string gpuUsage = "-"; 

                    try
                    {
                        float cpuVal = cpuCounter.NextValue();
                        cpuUsage = Math.Min(100, Math.Max(0, (int)cpuVal)).ToString();

                        float availableBytes = ramCounter.NextValue();
                        if (_totalRamBytes > 0)
                        {
                            double usedRam = _totalRamBytes - availableBytes;
                            ramUsage = ((int)((usedRam / _totalRamBytes) * 100)).ToString();
                        }
                    }
                    catch { }

                    await System.Windows.Application.Current.Dispatcher.InvokeAsync(() =>
                    {
                        SidebarCpuRamText.Text = $"● CPU {cpuUsage}% · RAM {ramUsage}% · GPU {gpuUsage}%";
                        
                        int.TryParse(cpuUsage, out int c);
                        int.TryParse(ramUsage, out int r);
                        int.TryParse(gpuUsage, out int g);
                        TelemetryUpdated?.Invoke(c, r, g);
                    }, System.Windows.Threading.DispatcherPriority.Background);
                }
            }
            catch (System.Threading.Tasks.TaskCanceledException) { }
            catch { }
        }
        #endregion
    }
}
