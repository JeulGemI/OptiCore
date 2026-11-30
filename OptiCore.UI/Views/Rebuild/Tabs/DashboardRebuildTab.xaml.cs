using OptiCore.UI.Themes;
using OptiCore.UI.Views.Rebuild.Modals;
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Text.RegularExpressions;
using System.Threading;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Shapes;
using System.Windows.Threading;
using OptiCore.UI.Views.Rebuild;

namespace OptiCore.UI.Views.Rebuild.Tabs
{
    public partial class DashboardRebuildTab : UserControl
    {
        public static DashboardRebuildTab? Instance { get; private set; }

        [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Auto)]
        public class MEMORYSTATUSEX
        {
            public uint dwLength;
            public uint dwMemoryLoad;
            public ulong ullTotalPhys;
            public ulong ullAvailPhys;
            public ulong ullTotalPageFile;
            public ulong ullAvailPageFile;
            public ulong ullTotalVirtual;
            public ulong ullAvailVirtual;
            public ulong ullAvailExtendedVirtual;
            public MEMORYSTATUSEX() { dwLength = (uint)Marshal.SizeOf(typeof(MEMORYSTATUSEX)); }
        }

        [return: MarshalAs(UnmanagedType.Bool)]
        [DllImport("kernel32.dll", CharSet = CharSet.Auto, SetLastError = true)]
        public static extern bool GlobalMemoryStatusEx([In, Out] MEMORYSTATUSEX lpBuffer);

        [DllImport("psapi.dll")]
        public static extern int EmptyWorkingSet(IntPtr hwProc);

        private const string GuidPowerSaver      = "a1841308-3541-4fab-bc81-f71556f20b4a";
        private const string GuidBalanced        = "381b4222-f694-41f0-9685-ff5bb260df2e";
        private const string GuidHighPerformance = "8c5e7fda-e8bf-4a96-9a85-a6e23a8c635c";
        private const string GuidUltimate        = "e9a42b02-d5df-448d-aa00-03f14749eb61";

        private readonly DispatcherTimer _monitorTimer;
        private readonly DispatcherTimer _cooldownTimer;
        private PerformanceCounter? _cpuCounter;
        private readonly List<PerformanceCounter> _gpuCounters = new();
        private DateTime _lastGpuCounterRefresh = DateTime.MinValue;
        private double _latestGpuUsage = 0;
        private int _gpuSampleRunning = 0;
        private int _cooldownSeconds = 0;
        private int _isTrimmingLock = 0;
        private bool _isSyncingPowerPlan = false;

        private readonly List<double> _cpuHistory = new();
        private readonly List<double> _ramHistory = new();
        private readonly List<double> _gpuHistory = new();
        private const int MaxHistory = 60;

        public DashboardRebuildTab()
        {
            InitializeComponent();
            Instance = this;

            try
            {
                _cpuCounter = new PerformanceCounter("Processor", "% Processor Time", "_Total");
                _ = _cpuCounter.NextValue();
            }
            catch
            {
                _cpuCounter = null;
            }

            _monitorTimer = new DispatcherTimer { Interval = TimeSpan.FromSeconds(1) };
            _monitorTimer.Tick += OnMonitorTick;

            _cooldownTimer = new DispatcherTimer { Interval = TimeSpan.FromSeconds(1) };
            _cooldownTimer.Tick += OnCooldownTick;

            Loaded += OnTabLoaded;
            Unloaded += OnTabUnloaded;
            ResourceGraphCanvas.SizeChanged += (_, _) => RenderGraphs();
            FloatingWidgetManager.WidgetStateChanged += OnFloatingWidgetStateChanged;
            FloatingWidgetManager.RequestStartMonitoring += OnWidgetRequestStartMonitoring;
            FloatingWidgetManager.RequestCheckStopMonitoring += OnWidgetRequestCheckStopMonitoring;
        }

        private async void OnTabLoaded(object sender, RoutedEventArgs e)
        {
            if (!_monitorTimer.IsEnabled)
            {
                UpdateMetrics();
                RenderGraphs();
                _monitorTimer.Start();
            }
            SyncFloatingWidgetButtonState();
            await SyncActivePowerPlanAsync();
        }

        private void OnTabUnloaded(object sender, RoutedEventArgs e)
        {
            if (!FloatingWidgetManager.IsOpen) { _monitorTimer.Stop(); }
        }

        private void OnToggleFloatingWidgetClick(object sender, RoutedEventArgs e)
        {
            if (FloatingWidgetManager.IsOpen && FloatingWidgetManager.IsClickThroughActive)
            {
                FloatingWidgetManager.DisableClickThrough();
                return;
            }
            FloatingWidgetManager.Toggle();
        }

        private void OnFloatingWidgetStateChanged(bool isOpen)
        {
            Dispatcher.BeginInvoke(SyncFloatingWidgetButtonState);
        }

        private void OnWidgetRequestStartMonitoring()
        {
            Dispatcher.BeginInvoke(() =>
            {
                if (!_monitorTimer.IsEnabled)
                {
                    UpdateMetrics();
                    RenderGraphs();
                    _monitorTimer.Start();
                }
                else
                {
                    double cpu = _cpuHistory.Count > 0 ? _cpuHistory[^1] : 0;
                    double ram = _ramHistory.Count > 0 ? _ramHistory[^1] : 0;
                    double gpu = _gpuHistory.Count > 0 ? _gpuHistory[^1] : 0;
                    FloatingWidgetManager.PushMetrics(cpu, ram, gpu, _cpuHistory, _ramHistory, _gpuHistory);
                }
            });
        }

        private void OnWidgetRequestCheckStopMonitoring()
        {
            Dispatcher.BeginInvoke(() =>
            {
                if (!IsLoaded && !FloatingWidgetManager.IsOpen && _monitorTimer.IsEnabled)
                {
                    _monitorTimer.Stop();
                }
            });
        }

        private void SyncFloatingWidgetButtonState()
        {
            bool isOpen = FloatingWidgetManager.IsOpen;
            DotWidgetState.Fill = new SolidColorBrush(isOpen
                ? Color.FromRgb(0x38, 0xBD, 0xF8)
                : Color.FromRgb(0x71, 0x71, 0x7A));
            TxtWidgetBtnLabel.Text = isOpen ? "플로팅 위젯 ON" : "플로팅 위젯";
        }

        private void OnMonitorTick(object? sender, EventArgs e)
        {
            UpdateMetrics();
            RenderGraphs();
        }

        private void TriggerGpuUsageSampleAsync()
        {
            if (System.Threading.Interlocked.Exchange(ref _gpuSampleRunning, 1) == 1) return;

            _ = System.Threading.Tasks.Task.Run(() =>
            {
                try
                {
                    if (_gpuCounters.Count == 0 || (DateTime.UtcNow - _lastGpuCounterRefresh).TotalSeconds >= 10)
                    {
                        foreach (var c in _gpuCounters) { try { c.Dispose(); } catch { } }
                        _gpuCounters.Clear();

                        if (PerformanceCounterCategory.Exists("GPU Engine"))
                        {
                            var cat = new PerformanceCounterCategory("GPU Engine");
                            foreach (string inst in cat.GetInstanceNames())
                            {
                                if (inst.EndsWith("engtype_3D", StringComparison.OrdinalIgnoreCase))
                                {
                                    try
                                    {
                                        var pc = new PerformanceCounter("GPU Engine", "Utilization Percentage", inst, true);
                                        _ = pc.NextValue();
                                        _gpuCounters.Add(pc);
                                    }
                                    catch { }
                                }
                            }
                        }
                        _lastGpuCounterRefresh = DateTime.UtcNow;
                    }
                    else
                    {
                        float sum = 0f;
                        for (int i = _gpuCounters.Count - 1; i >= 0; i--)
                        {
                            try
                            {
                                sum += _gpuCounters[i].NextValue();
                            }
                            catch
                            {
                                try { _gpuCounters[i].Dispose(); } catch { }
                                _gpuCounters.RemoveAt(i);
                            }
                        }
                        _latestGpuUsage = Math.Clamp(sum, 0.0, 100.0);
                    }
                }
                catch { }
                finally
                {
                    System.Threading.Interlocked.Exchange(ref _gpuSampleRunning, 0);
                }
            });
        }

        private void UpdateMetrics()
        {
            double cpuVal = 0;
            try
            {
                if (_cpuCounter != null)
                {
                    cpuVal = Math.Clamp(_cpuCounter.NextValue(), 0, 100);
                }
            }
            catch { }

            double ramVal = 0;
            double usedPhysGb = 0;
            double totalPhysGb = 0;
            var mem = new MEMORYSTATUSEX();
            if (GlobalMemoryStatusEx(mem))
            {
                ramVal = mem.dwMemoryLoad;
                totalPhysGb = mem.ullTotalPhys / (1024.0 * 1024.0 * 1024.0);
                double availGb = mem.ullAvailPhys / (1024.0 * 1024.0 * 1024.0);
                usedPhysGb = Math.Max(0, totalPhysGb - availGb);
            }

            double gpuVal = Math.Clamp(_latestGpuUsage, 0, 100);
            TriggerGpuUsageSampleAsync();

            TxtInlineCpuValue.Text = $"{(int)Math.Round(cpuVal)}%";
            TxtInlineRamValue.Text = $"{(int)Math.Round(ramVal)}% ({usedPhysGb:F1}/{totalPhysGb:F1} GB)";
            TxtInlineGpuValue.Text = $"{(int)Math.Round(gpuVal)}%";

            PushHistory(_cpuHistory, cpuVal);
            PushHistory(_ramHistory, ramVal);
            PushHistory(_gpuHistory, gpuVal);
            FloatingWidgetManager.PushMetrics(cpuVal, ramVal, gpuVal, _cpuHistory, _ramHistory, _gpuHistory);
        }

        private static void PushHistory(List<double> list, double value)
        {
            list.Add(Math.Clamp(value, 0, 100));
            if (list.Count > MaxHistory) list.RemoveAt(0);
        }

        private void RenderGraphs()
        {
            double w = ResourceGraphCanvas.ActualWidth > 0 ? ResourceGraphCanvas.ActualWidth : 780;
            double h = ResourceGraphCanvas.ActualHeight > 0 ? ResourceGraphCanvas.ActualHeight : 120;

            RenderLine(CpuLine, _cpuHistory, w, h);
            RenderLine(RamLine, _ramHistory, w, h);
            RenderLine(GpuLine, _gpuHistory, w, h);
        }

        private static void RenderLine(Polyline polyline, List<double> history, double w, double h)
        {
            if (history.Count == 0) return;

            var points = new PointCollection(history.Count);
            double stepX = w / Math.Max(1, MaxHistory - 1);
            int offset = MaxHistory - history.Count;

            for (int i = 0; i < history.Count; i++)
            {
                double x = (offset + i) * stepX;
                double y = h - (history[i] / 100.0) * (h - 6) - 3;
                points.Add(new Point(x, Math.Clamp(y, 2, h - 2)));
            }

            polyline.Points = points;
        }

        public void UpdateGameDetectionStatus(bool isRunning, string gameName)
        {
            Dispatcher.BeginInvoke(() =>
            {
                if (isRunning)
                {
                    GameStatusBadge.Background = new SolidColorBrush(Color.FromRgb(0x06, 0x4E, 0x3B));
                    GameStatusBadge.BorderBrush = new SolidColorBrush(Color.FromRgb(0x10, 0xB9, 0x81));
                    TxtGameStatusBadge.Text = "부스트 활성";
                    TxtGameStatusBadge.Foreground = new SolidColorBrush(Color.FromRgb(0x34, 0xD3, 0x99));
                    TxtGameTitle.Text = gameName;
                    TxtGameAccelerationStatus.Text = "시스템 응답 속도 가속(1ms) 및 MMCSS 게이밍 우선순위 활성 중";
                }
                else
                {
                    GameStatusBadge.Background = new SolidColorBrush(Color.FromRgb(0x06, 0x4E, 0x3B));
                    GameStatusBadge.BorderBrush = new SolidColorBrush(Color.FromRgb(0x10, 0xB9, 0x81));
                    TxtGameStatusBadge.Text = "대기 중";
                    TxtGameStatusBadge.Foreground = new SolidColorBrush(Color.FromRgb(0x34, 0xD3, 0x99));
                    TxtGameTitle.Text = "실행 중인 게임 없음";
                    TxtGameAccelerationStatus.Text = "시스템 응답 속도 가속(1ms) 및 MMCSS 대기 상태입니다.";
                }
            });
        }

        public async Task SyncActivePowerPlanAsync()
        {
            try
            {
                _isSyncingPowerPlan = true;
                string output = await RunPowerCfgAsync("/getactivescheme");
                var match = Regex.Match(output, @"[0-9a-fA-F]{8}-[0-9a-fA-F]{4}-[0-9a-fA-F]{4}-[0-9a-fA-F]{4}-[0-9a-fA-F]{12}");
                int idx = 3; // 기본 균형 조정

                if (output.Contains("OptiCore", StringComparison.OrdinalIgnoreCase))
                {
                    idx = 2;
                }
                else if (match.Success)
                {
                    string guid = match.Value.ToLowerInvariant();
                    idx = guid switch
                    {
                        GuidUltimate        => 0,
                        GuidHighPerformance => 1,
                        GuidBalanced        => 3,
                        GuidPowerSaver      => 4,
                        _                   => 3
                    };
                }

                CboDashboardPowerPlan.SelectedIndex = idx;
            }
            catch { }
            finally
            {
                _isSyncingPowerPlan = false;
            }
        }

        private async void OnDashboardPowerPlanChanged(object sender, SelectionChangedEventArgs e)
        {
            if (_isSyncingPowerPlan || !IsLoaded || CboDashboardPowerPlan.SelectedIndex < 0) return;

            int selected = CboDashboardPowerPlan.SelectedIndex;
            string planName = selected switch
            {
                0 => "최고의 성능",
                1 => "고성능",
                2 => "OptiCore 게이밍 최적화 플랜",
                3 => "균형 조정",
                4 => "절전",
                _ => "균형 조정"
            };

            try
            {
                string targetGuid = GuidBalanced;

                if (selected == 0)
                {
                    string listOutput = await RunPowerCfgAsync("/list");
                    if (!listOutput.Contains(GuidUltimate, StringComparison.OrdinalIgnoreCase))
                    {
                        await RunPowerCfgAsync($"-duplicatescheme {GuidUltimate}");
                    }
                    targetGuid = GuidUltimate;
                }
                else if (selected == 1)
                {
                    targetGuid = GuidHighPerformance;
                }
                else if (selected == 2)
                {
                    string listOutput = await RunPowerCfgAsync("/list");
                    if (!listOutput.Contains("OptiCore", StringComparison.OrdinalIgnoreCase))
                    {
                        string dupOutput = await RunPowerCfgAsync($"-duplicatescheme {GuidHighPerformance}");
                        var dupMatch = Regex.Match(dupOutput, @"[0-9a-fA-F]{8}-[0-9a-fA-F]{4}-[0-9a-fA-F]{4}-[0-9a-fA-F]{4}-[0-9a-fA-F]{12}");
                        if (dupMatch.Success)
                        {
                            targetGuid = dupMatch.Value;
                            await RunPowerCfgAsync($"-changename {targetGuid} \"OptiCore Gaming Turbo\"");
                        }
                        else
                        {
                            targetGuid = GuidHighPerformance;
                        }
                    }
                    else
                    {
                        var existing = Regex.Match(listOutput, @"(?i)([0-9a-fA-F]{8}-[0-9a-fA-F]{4}-[0-9a-fA-F]{4}-[0-9a-fA-F]{4}-[0-9a-fA-F]{12})\s+\(.*?OptiCore.*?\)");
                        targetGuid = existing.Success ? existing.Groups[1].Value : GuidHighPerformance;
                    }
                }
                else if (selected == 3)
                {
                    targetGuid = GuidBalanced;
                }
                else if (selected == 4)
                {
                    targetGuid = GuidPowerSaver;
                }

                await RunPowerCfgAsync($"/setactive {targetGuid}");
                if (SystemTuneRebuildTab.Instance != null)
                {
                    await SystemTuneRebuildTab.Instance.RefreshActivePowerPlanAsync();
                }
                MainWindowV2.Instance?.ShowToast($"전원 플랜이 '{planName}'(으)로 전환되었습니다.", ToastType.Info);
            }
            catch (Exception ex)
            {
                MainWindowV2.Instance?.ShowToast($"전원 플랜 전환 실패: {ex.Message}", ToastType.Error);
            }
        }

        private static async Task<string> RunPowerCfgAsync(string arguments)
        {
            return await Task.Run(() =>
            {
                try
                {
                    var psi = new ProcessStartInfo("powercfg.exe", arguments)
                    {
                        UseShellExecute = false,
                        RedirectStandardOutput = true,
                        CreateNoWindow = true
                    };
                    using var proc = Process.Start(psi);
                    if (proc == null) return string.Empty;
                    string output = proc.StandardOutput.ReadToEnd();
                    proc.WaitForExit(3000);
                    return output;
                }
                catch
                {
                    return string.Empty;
                }
            });
        }

        private async void OnDashboardCleanMemoryClick(object sender, RoutedEventArgs e)
        {
            if (Interlocked.Exchange(ref _isTrimmingLock, 1) == 1) return;

            try
            {
                BtnDashboardCleanMemory.IsEnabled = false;
                BtnDashboardCleanMemory.Content = "메모리 정리 중...";

                int trimmedCount = await Task.Run(() =>
                {
                    int count = 0;
                    int selfPid = Process.GetCurrentProcess().Id;
                    foreach (var proc in Process.GetProcesses())
                    {
                        try
                        {
                            if (proc.Id == selfPid || proc.Id <= 4) continue;
                            if (EmptyWorkingSet(proc.Handle) != 0) count++;
                        }
                        catch { }
                        finally
                        {
                            proc.Dispose();
                        }
                    }
                    return count;
                });

                UpdateMetrics();
                RenderGraphs();
                MainWindowV2.Instance?.ShowToast($"스마트 메모리 최적화 완료 ({trimmedCount}개 프로세스 워킹셋 반환)", ToastType.Success);

                _cooldownSeconds = 30;
                BtnDashboardCleanMemory.Content = $"대기 중 ({_cooldownSeconds}s)";
                _cooldownTimer.Start();
            }
            catch
            {
                BtnDashboardCleanMemory.Content = "메모리 비우기";
                BtnDashboardCleanMemory.IsEnabled = true;
            }
            finally
            {
                Interlocked.Exchange(ref _isTrimmingLock, 0);
            }
        }

        private void OnCooldownTick(object? sender, EventArgs e)
        {
            _cooldownSeconds--;
            if (_cooldownSeconds <= 0)
            {
                _cooldownTimer.Stop();
                BtnDashboardCleanMemory.Content = "메모리 비우기";
                BtnDashboardCleanMemory.IsEnabled = true;
            }
            else
            {
                BtnDashboardCleanMemory.Content = $"대기 중 ({_cooldownSeconds}s)";
            }
        }
    }
}