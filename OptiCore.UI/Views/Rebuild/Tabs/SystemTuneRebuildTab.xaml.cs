using OptiCore.UI.Themes;
using OptiCore.Services.System;
using OptiCore.UI.Views.Rebuild.Modals;
using OptiCore.UI.Views.Rebuild;
using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using Microsoft.Win32;

namespace OptiCore.UI.Views.Rebuild.Tabs
{
    public class TrayGroupModel
    {
        public string GroupKey { get; set; } = string.Empty;
        public string DisplayName { get; set; } = string.Empty;
        public string PrimaryExePath { get; set; } = string.Empty;
        public string ProcessSummary { get; set; } = string.Empty;
        public string ProcessCountText => $"{Pids.Count}개 프로세스";
        public double TotalMemoryMb { get; set; }
        public string MemoryText => $"{TotalMemoryMb:F1} MB";
        public ImageSource? AppIcon { get; set; }
        public List<int> Pids { get; set; } = new();
        public IntPtr MainWindowHandle { get; set; }
    }

    public partial class SystemTuneRebuildTab : UserControl
    {
        public static SystemTuneRebuildTab? Instance { get; private set; }

        #region [Win32 P/Invoke]

        [DllImport("user32.dll")]
        private static extern bool ShowWindow(IntPtr hWnd, int nCmdShow);

        [DllImport("user32.dll")]
        private static extern bool SetForegroundWindow(IntPtr hWnd);

        [DllImport("user32.dll")]
        private static extern bool EnumWindows(EnumWindowsProc lpEnumFunc, IntPtr lParam);
        private delegate bool EnumWindowsProc(IntPtr hWnd, IntPtr lParam);

        [DllImport("user32.dll", SetLastError = true)]
        private static extern uint GetWindowThreadProcessId(IntPtr hWnd, out uint lpdwProcessId);

        [DllImport("user32.dll")]
        private static extern bool IsWindowVisible(IntPtr hWnd);

        [DllImport("kernel32.dll", SetLastError = true)]
        private static extern IntPtr OpenProcess(int processAccess, bool bInheritHandle, int processId);

        [DllImport("kernel32.dll", SetLastError = true)]
        private static extern bool CloseHandle(IntPtr hObject);

        [DllImport("kernel32.dll", SetLastError = true)]
        private static extern bool QueryFullProcessImageName(IntPtr hProcess, int flags, [Out] StringBuilder text, ref int size);

        [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
        private struct SHQUERYRBINFO
        {
            public int cbSize;
            public long i64Size;
            public long i64NumItems;
        }

        [DllImport("Shell32.dll", CharSet = CharSet.Unicode)]
        private static extern int SHQueryRecycleBin(string? pszRootPath, ref SHQUERYRBINFO pSHQueryRBInfo);

        [DllImport("Shell32.dll", CharSet = CharSet.Unicode)]
        private static extern uint SHEmptyRecycleBin(IntPtr hwnd, string? pszRootPath, uint dwFlags);

        private const uint SHERB_NOCONFIRMATION = 0x00000001;
        private const uint SHERB_NOPROGRESSUI   = 0x00000002;
        private const uint SHERB_NOSOUND        = 0x00000004;
        private const int SW_RESTORE = 9;

        #endregion

        private const string GuidPowerSaver = "a1841308-3541-4fab-bc81-f71556f20b4a";
        private const string GuidBalanced = "381b4222-f694-41f0-9685-ff5bb260df2e";
        private const string GuidHighPerformance = "8c5e7fda-e8bf-4a96-9a85-a6e23a8c635c";
        private const string GuidUltimate = "e9a42b02-d5df-448d-aa00-03f14749eb61";

        private const string MmcssRegistryKeyPath = @"SOFTWARE\Microsoft\Windows NT\CurrentVersion\Multimedia\SystemProfile";

        private readonly ObservableCollection<TrayGroupModel> _trayPrograms = new();
        private Border[] _planBorders = null!;
        private TextBlock[] _planTitles = null!;
        private TextBlock[] _planSubs = null!;
        private int _activePlanIndex = -1;

        private bool _isNetworkThrottlingDisabled = false;
        private bool _isSystemResponsivenessPrioritized = false;

        private static readonly HashSet<string> ExcludedProcesses = new(StringComparer.OrdinalIgnoreCase)
        {
            "System", "Registry", "smss", "csrss", "wininit", "services", "lsass", "svchost",
            "fontdrvhost", "winlogon", "dwm", "sihost", "taskhostw", "explorer", "RuntimeBroker",
            "SecurityHealthService", "SecurityHealthHost", "SecurityHealthSystray", "MsMpEng", "NisSrv",
            "SearchHost", "StartMenuExperienceHost", "OptiCore", "SearchIndexer", "spoolsv",
            "ShellExperienceHost", "TextInputHost", "WmiPrvSE"
        };

        private static readonly HashSet<string> ExcludedBrowsers = new(StringComparer.OrdinalIgnoreCase)
        {
            "chrome", "msedge", "firefox", "whale", "brave", "opera"
        };

        private static readonly string[] ProtectedShaderKeywords = new[]
        {
            "nv_cache", "dxcache", "glcache", "d3dscache", "directxshadercache",
            "shadercache", "nvidia corporation", "amd\\dxcache", "amd\\glcache",
            "unrealengine"
        };

        public SystemTuneRebuildTab()
        {
            InitializeComponent();
            Instance = this;
            TrayProgramListBox.ItemsSource = _trayPrograms;
            Loaded += OnLoaded;
            RebuildThemeManager.ThemeChanged += OnThemeChanged;
        }

        private void OnThemeChanged(int _)
        {
            Dispatcher.BeginInvoke(() =>
            {
                if (_planBorders != null) UpdatePlanButtonStyles();
                UpdateMmcssUi();
            });
        }

        private async void OnLoaded(object sender, RoutedEventArgs e)
        {
            _planBorders = new[] { BdPlanPowerSaver, BdPlanBalanced, BdPlanHighPerformance, BdPlanUltimate, BdPlanOptiCore };
            _planTitles = new[] { TxtPlanTitle0, TxtPlanTitle1, TxtPlanTitle2, TxtPlanTitle3, TxtPlanTitle4 };
            _planSubs = new[] { TxtPlanSub0, TxtPlanSub1, TxtPlanSub2, TxtPlanSub3, TxtPlanSub4 };

            await RefreshActivePowerPlanAsync();
            RefreshMmcssState();
            await RefreshTrayProgramsAsync();
        }

        #region [카드 1: 전원 플랜 파이프라인]

        public async Task RefreshActivePowerPlanAsync()
        {
            try
            {
                string output = await RunPowerCfgAsync("/getactivescheme");
                var match = Regex.Match(output, @"[0-9a-fA-F]{8}-[0-9a-fA-F]{4}-[0-9a-fA-F]{4}-[0-9a-fA-F]{4}-[0-9a-fA-F]{12}");

                if (match.Success)
                {
                    string guid = match.Value.ToLowerInvariant();
                    int idx = -1;
                    string name = "사용자 지정";

                    if (guid == GuidPowerSaver) { idx = 0; name = "절전"; }
                    else if (guid == GuidBalanced) { idx = 1; name = "균형 조정"; }
                    else if (guid == GuidHighPerformance) { idx = 2; name = "고성능"; }
                    else if (guid == GuidUltimate) { idx = 3; name = "최고의 성능"; }
                    else if (output.Contains("OptiCore", StringComparison.OrdinalIgnoreCase)) { idx = 4; name = "OptiCore 커스텀"; }

                    _activePlanIndex = idx;
                    TxtActivePlanBadge.Text = name;
                    UpdatePlanButtonStyles();
                _ = DashboardRebuildTab.Instance?.SyncActivePowerPlanAsync();
                MainWindowV2.Instance?.ShowToast($"전원 플랜이 '{name}'(으)로 전환되었습니다.", ToastType.Info);
                }
            }
            catch (Exception ex)
            {
                Debug.WriteLine($"[OptiCore] Powercfg query failed: {ex.Message}");
            }
        }

        private void UpdatePlanButtonStyles()
        {
            if (_planBorders == null) return;

            var activeBg = RebuildThemeManager.GetBrush("ThemeAccentBg", "#FF1E293B");
            var activeBorder = RebuildThemeManager.GetBrush("ThemeAccentBorder", "#FF2563EB");
            var activeFg = RebuildThemeManager.GetBrush("ThemeAccentText", "#FF60A5FA");
            var activeSub = RebuildThemeManager.CurrentThemeIndex == 2 ? RebuildThemeManager.GetBrush("ThemeAccentText", "#FF1E40AF") : new SolidColorBrush(Color.FromRgb(0x93, 0xC5, 0xFD));

            var inactiveBg = RebuildThemeManager.GetBrush("ThemeBgSubtle", "#FF111114");
            var inactiveBorder = RebuildThemeManager.GetBrush("ThemeBorderDefault", "#FF2E2E33");
            var inactiveFg = RebuildThemeManager.GetBrush("ThemeTextSecondary", "#FFA1A1AA");
            var inactiveSub = RebuildThemeManager.GetBrush("ThemeTextMuted", "#FF71717A");

            for (int i = 0; i < _planBorders.Length; i++)
            {
                if (i == _activePlanIndex)
                {
                    _planBorders[i].Background = activeBg;
                    _planBorders[i].BorderBrush = activeBorder;
                    _planBorders[i].BorderThickness = new Thickness(1.5);
                    _planTitles[i].Foreground = activeFg;
                    _planSubs[i].Foreground = activeSub;
                }
                else
                {
                    _planBorders[i].Background = inactiveBg;
                    _planBorders[i].BorderBrush = inactiveBorder;
                    _planBorders[i].BorderThickness = new Thickness(1);
                    _planTitles[i].Foreground = inactiveFg;
                    _planSubs[i].Foreground = inactiveSub;
                }
            }
        }

        private async void OnPlanPowerSaverClick(object sender, MouseButtonEventArgs e) => await SwitchPowerPlanAsync(GuidPowerSaver, 0, "절전");
        private async void OnPlanBalancedClick(object sender, MouseButtonEventArgs e) => await SwitchPowerPlanAsync(GuidBalanced, 1, "균형 조정");
        private async void OnPlanHighPerformanceClick(object sender, MouseButtonEventArgs e) => await SwitchPowerPlanAsync(GuidHighPerformance, 2, "고성능");

        private async void OnPlanUltimateClick(object sender, MouseButtonEventArgs e)
        {
            string listOutput = await RunPowerCfgAsync("/list");
            if (!listOutput.Contains(GuidUltimate, StringComparison.OrdinalIgnoreCase))
            {
                await RunPowerCfgAsync($"-duplicatescheme {GuidUltimate}");
            }
            await SwitchPowerPlanAsync(GuidUltimate, 3, "최고의 성능");
        }

        private async void OnPlanOptiCoreClick(object sender, MouseButtonEventArgs e)
        {
            string listOutput = await RunPowerCfgAsync("/list");
            string targetGuid = GuidHighPerformance;

            if (!listOutput.Contains("OptiCore", StringComparison.OrdinalIgnoreCase))
            {
                string dupOutput = await RunPowerCfgAsync($"-duplicatescheme {GuidHighPerformance}");
                var match = Regex.Match(dupOutput, @"[0-9a-fA-F]{8}-[0-9a-fA-F]{4}-[0-9a-fA-F]{4}-[0-9a-fA-F]{4}-[0-9a-fA-F]{12}");
                if (match.Success)
                {
                    targetGuid = match.Value;
                    await RunPowerCfgAsync($"-changename {targetGuid} \"OptiCore Gaming Turbo\"");
                }
            }
            else
            {
                var match = Regex.Match(listOutput, @"(?i)([0-9a-fA-F]{8}-[0-9a-fA-F]{4}-[0-9a-fA-F]{4}-[0-9a-fA-F]{4}-[0-9a-fA-F]{12})\s+\(.*?OptiCore.*?\)");
                if (match.Success) targetGuid = match.Groups[1].Value;
            }

            await SwitchPowerPlanAsync(targetGuid, 4, "OptiCore 커스텀");
        }

        private async Task SwitchPowerPlanAsync(string guid, int btnIndex, string name)
        {
            try
            {
                await RunPowerCfgAsync($"/setactive {guid}");
                _activePlanIndex = btnIndex;
                TxtActivePlanBadge.Text = name;
                UpdatePlanButtonStyles();
                _ = DashboardRebuildTab.Instance?.SyncActivePowerPlanAsync();
                MainWindowV2.Instance?.ShowToast($"전원 플랜이 '{name}'(으)로 전환되었습니다.", ToastType.Info);
            }
            catch (Exception ex)
            {
                Debug.WriteLine($"[OptiCore] Power plan switch failed: {ex.Message}");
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
                    using var p = Process.Start(psi);
                    if (p != null)
                    {
                        string output = p.StandardOutput.ReadToEnd();
                        p.WaitForExit(3000);
                        return output;
                    }
                }
                catch { }
                return string.Empty;
            });
        }

        #endregion

        #region [카드 2: MMCSS 저지연 게이밍 스케줄링]

        private void RefreshMmcssState()
        {
            try
            {
                using var baseKey = RegistryKey.OpenBaseKey(RegistryHive.LocalMachine, RegistryView.Registry64);
                using var key = baseKey.OpenSubKey(MmcssRegistryKeyPath, writable: false);
                if (key != null)
                {
                    object? throttVal = key.GetValue("NetworkThrottlingIndex");
                    if (throttVal is int tInt)
                    {
                        _isNetworkThrottlingDisabled = (tInt == -1 || unchecked((uint)tInt) == 0xFFFFFFFF);
                    }

                    object? respVal = key.GetValue("SystemResponsiveness");
                    if (respVal is int rInt)
                    {
                        _isSystemResponsivenessPrioritized = (rInt == 0);
                    }
                }
            }
            catch (Exception ex)
            {
                Debug.WriteLine($"[OptiCore] MMCSS Registry read error: {ex.Message}");
            }

            UpdateMmcssUi();
        }

        private void UpdateMmcssUi()
        {
            var activeBg = RebuildThemeManager.GetBrush("ThemeAccentBg", "#FF1E293B");
            var activeBorder = RebuildThemeManager.GetBrush("ThemeAccentBorder", "#FF2563EB");
            var activeBadgeBg = RebuildThemeManager.GetBrush("ThemeAccentBorder", "#FF2563EB");
            var activeBadgeFg = new SolidColorBrush(Colors.White);

            var inactiveBg = RebuildThemeManager.GetBrush("ThemeBgSubtle", "#FF111114");
            var inactiveBorder = RebuildThemeManager.GetBrush("ThemeBorderDefault", "#FF2E2E33");
            var inactiveBadgeBg = RebuildThemeManager.GetBrush("ThemeBgHover", "#FF27272A");
            var inactiveBadgeFg = RebuildThemeManager.GetBrush("ThemeTextSecondary", "#FFA1A1AA");

            if (_isNetworkThrottlingDisabled)
            {
                BdNetworkThrottling.Background = activeBg;
                BdNetworkThrottling.BorderBrush = activeBorder;
                BadgeNetworkThrottling.Background = activeBadgeBg;
                TxtNetworkThrottlingState.Text = "최적화 적용됨 (ON)";
                TxtNetworkThrottlingState.Foreground = activeBadgeFg;
            }
            else
            {
                BdNetworkThrottling.Background = inactiveBg;
                BdNetworkThrottling.BorderBrush = inactiveBorder;
                BadgeNetworkThrottling.Background = inactiveBadgeBg;
                TxtNetworkThrottlingState.Text = "기본값 (OFF)";
                TxtNetworkThrottlingState.Foreground = inactiveBadgeFg;
            }

            if (_isSystemResponsivenessPrioritized)
            {
                BdSystemResponsiveness.Background = activeBg;
                BdSystemResponsiveness.BorderBrush = activeBorder;
                BadgeSystemResponsiveness.Background = activeBadgeBg;
                TxtSystemResponsivenessState.Text = "최적화 적용됨 (ON)";
                TxtSystemResponsivenessState.Foreground = activeBadgeFg;
            }
            else
            {
                BdSystemResponsiveness.Background = inactiveBg;
                BdSystemResponsiveness.BorderBrush = inactiveBorder;
                BadgeSystemResponsiveness.Background = inactiveBadgeBg;
                TxtSystemResponsivenessState.Text = "기본값 (OFF)";
                TxtSystemResponsivenessState.Foreground = inactiveBadgeFg;
            }
        }

        private void OnToggleNetworkThrottlingClick(object sender, MouseButtonEventArgs e)
        {
            try
            {
                using var baseKey = RegistryKey.OpenBaseKey(RegistryHive.LocalMachine, RegistryView.Registry64);
                using var key = baseKey.OpenSubKey(MmcssRegistryKeyPath, writable: true);
                if (key != null)
                {
                    bool targetState = !_isNetworkThrottlingDisabled;
                    key.SetValue("NetworkThrottlingIndex", targetState ? unchecked((int)0xFFFFFFFF) : 10, RegistryValueKind.DWord);
                    _isNetworkThrottlingDisabled = targetState;
                    UpdateMmcssUi();
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"레지스트리 변경 권한이 필요합니다:\n{ex.Message}", "권한 알림", MessageBoxButton.OK, MessageBoxImage.Warning);
            }
        }

        private void OnToggleSystemResponsivenessClick(object sender, MouseButtonEventArgs e)
        {
            try
            {
                using var baseKey = RegistryKey.OpenBaseKey(RegistryHive.LocalMachine, RegistryView.Registry64);
                using var key = baseKey.OpenSubKey(MmcssRegistryKeyPath, writable: true);
                if (key != null)
                {
                    bool targetState = !_isSystemResponsivenessPrioritized;
                    key.SetValue("SystemResponsiveness", targetState ? 0 : 20, RegistryValueKind.DWord);
                    _isSystemResponsivenessPrioritized = targetState;
                    UpdateMmcssUi();
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"레지스트리 변경 권한이 필요합니다:\n{ex.Message}", "권한 알림", MessageBoxButton.OK, MessageBoxImage.Warning);
            }
        }

        private void OnRestoreMmcssDefaultsClick(object sender, RoutedEventArgs e)
        {
            try
            {
                using var baseKey = RegistryKey.OpenBaseKey(RegistryHive.LocalMachine, RegistryView.Registry64);
                using var key = baseKey.OpenSubKey(MmcssRegistryKeyPath, writable: true);
                if (key != null)
                {
                    key.SetValue("NetworkThrottlingIndex", 10, RegistryValueKind.DWord);
                    key.SetValue("SystemResponsiveness", 20, RegistryValueKind.DWord);
                    _isNetworkThrottlingDisabled = false;
                    _isSystemResponsivenessPrioritized = false;
                    UpdateMmcssUi();
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"기본값 복원 중 오류 발생:\n{ex.Message}", "알림", MessageBoxButton.OK, MessageBoxImage.Warning);
            }
        }

        #endregion

        #region [카드 3: 셰이더 캐시 보존형 안전 디스크 클리너]

        private async void OnAnalyzeDiskClick(object sender, RoutedEventArgs e) => await AnalyzeDiskCleanableAsync();

        private async Task AnalyzeDiskCleanableAsync()
        {
            try
            {
                TxtCleanableSummary.Text = "분석 진행 중...";
                TxtCleanStatusDetail.Text = "안전 정리 대상 파일을 검색하고 있습니다. 셰이더 캐시는 보존됩니다.";

                bool chkWin = ChkWindowsTemp.IsChecked == true;
                bool chkUser = ChkUserTemp.IsChecked == true;
                bool chkDumps = ChkErrorDumps.IsChecked == true;
                bool chkRecycle = ChkRecycleBin.IsChecked == true;

                long totalBytes = await Task.Run(() =>
                {
                    long bytes = 0;
                    if (chkWin)
                    {
                        string winTemp = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.Windows), "Temp");
                        bytes += CalculateDirectorySizeSafe(winTemp, isUserTemp: false);
                    }
                    if (chkUser)
                    {
                        string userTemp = Path.GetTempPath();
                        bytes += CalculateDirectorySizeSafe(userTemp, isUserTemp: true);
                    }
                    if (chkDumps)
                    {
                        string crashDumps = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "CrashDumps");
                        bytes += CalculateDirectorySizeSafe(crashDumps, isUserTemp: false);

                        string wer = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.CommonApplicationData), @"Microsoft\Windows\WER");
                        bytes += CalculateDirectorySizeSafe(wer, isUserTemp: false);
                    }
                    if (chkRecycle)
                    {
                        bytes += GetRecycleBinSize();
                    }
                    return bytes;
                });

                double mb = totalBytes / (1024.0 * 1024.0);
                TxtCleanableSummary.Text = mb >= 1024.0 ? $"{mb / 1024.0:F2} GB" : $"{mb:F1} MB";
                TxtCleanStatusDetail.Text = "분석 완료: [안전 정리 실행]을 클릭하여 불필요한 파일을 안전하게 제거할 수 있습니다.";
            }
            catch (Exception ex)
            {
                TxtCleanableSummary.Text = "분석 실패";
                TxtCleanStatusDetail.Text = $"분석 중 오류 발생: {ex.Message}";
            }
        }

        private void OnOpenVaultFolderClick(object sender, RoutedEventArgs e)
        {
            var modal = new VaultManagerModalWindow
            {
                Owner = Window.GetWindow(this)
            };
            modal.ShowDialog();
        }

        private void OnOpenDuplicateCleanerClick(object sender, RoutedEventArgs e)
        {
            var modal = new DuplicateCleanerModalWindow
            {
                Owner = Window.GetWindow(this)
            };
            modal.ShowDialog();
        }

        private async void OnExecuteCleanDiskClick(object sender, RoutedEventArgs e)
        {
            var restoreResult = await SystemRestorePointService.CreateSafeCleanupSnapshotAsync("OptiCore Safe Cleanup Snapshot");
            MainWindowV2.Instance?.ShowToast(restoreResult.Message, restoreResult.Success ? ToastType.Success : ToastType.Info);
            bool chkWin = ChkWindowsTemp.IsChecked == true;
            bool chkUser = ChkUserTemp.IsChecked == true;
            bool chkDumps = ChkErrorDumps.IsChecked == true;
            bool chkRecycle = ChkRecycleBin.IsChecked == true;

            var selectedTargets = new System.Collections.Generic.List<string>();
            if (chkWin) selectedTargets.Add("Windows 임시 파일");
            if (chkUser) selectedTargets.Add("사용자 임시 파일");
            if (chkDumps) selectedTargets.Add("오류 덤프 및 로그");
            if (chkRecycle) selectedTargets.Add("휴지통 비우기");

            if (selectedTargets.Count == 0)
            {
                TxtCleanStatusDetail.Text = "정리할 항목을 하나 이상 선택해 주세요.";
                return;
            }

            if (!ShowCleanDiskConfirmDialog(string.Join(", ", selectedTargets)))
            {
                return;
            }

            try
            {
                BtnExecuteCleanDisk.IsEnabled = false;
                TxtCleanStatusDetail.Text = "안전 정리가 진행 중입니다. 잠시만 기다려주세요...";

                long freedBytes = await Task.Run(() =>
                {
                    long freed = 0;
                    if (chkWin)
                    {
                        string winTemp = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.Windows), "Temp");
                        freed += DeleteDirectoryContentsSafe(winTemp, isUserTemp: false);
                    }
                    if (chkUser)
                    {
                        string userTemp = Path.GetTempPath();
                        freed += DeleteDirectoryContentsSafe(userTemp, isUserTemp: true);
                    }
                    if (chkDumps)
                    {
                        string crashDumps = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "CrashDumps");
                        freed += DeleteDirectoryContentsSafe(crashDumps, isUserTemp: false);

                        string wer = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.CommonApplicationData), @"Microsoft\Windows\WER");
                        freed += DeleteDirectoryContentsSafe(wer, isUserTemp: false);
                    }
                    if (chkRecycle)
                    {
                        long recBytes = GetRecycleBinSize();
                        try
                        {
                            uint res = SHEmptyRecycleBin(IntPtr.Zero, null, SHERB_NOCONFIRMATION | SHERB_NOPROGRESSUI | SHERB_NOSOUND);
                            if (res == 0) freed += recBytes;
                        }
                        catch { }
                    }
                    return freed;
                });

                double mb = freedBytes / (1024.0 * 1024.0);
                string freedText = mb >= 1024.0 ? $"{mb / 1024.0:F2} GB" : $"{mb:F1} MB";

                TxtCleanableSummary.Text = "정리 완료";
                TxtCleanStatusDetail.Text = $"총 {freedText}의 디스크 공간이 안전하게 회수되었습니다. (셰이더 캐시 보존됨)";
            }
            catch (Exception ex)
            {
                TxtCleanStatusDetail.Text = $"정리 중 오류: {ex.Message}";
            }
            finally
            {
                BtnExecuteCleanDisk.IsEnabled = true;
            }
        }

        private void OnOpenRecycleBinClick(object sender, RoutedEventArgs e)
        {
            try
            {
                Process.Start(new ProcessStartInfo("explorer.exe", "shell:RecycleBinFolder") { UseShellExecute = true });
            }
            catch (Exception ex)
            {
                Debug.WriteLine($"[OptiCore] Open Recycle Bin error: {ex.Message}");
            }
        }

        private static bool IsProtectedShaderPath(string path)
        {
            string lower = path.ToLowerInvariant();
            return ProtectedShaderKeywords.Any(k => lower.Contains(k));
        }

        private static long CalculateDirectorySizeSafe(string dirPath, bool isUserTemp)
        {
            long size = 0;
            if (!Directory.Exists(dirPath)) return 0;

            try
            {
                var dir = new DirectoryInfo(dirPath);
                foreach (var file in dir.EnumerateFiles("*", SearchOption.TopDirectoryOnly))
                {
                    try { size += file.Length; } catch { }
                }
                foreach (var sub in dir.EnumerateDirectories("*", SearchOption.TopDirectoryOnly))
                {
                    try
                    {
                        if (isUserTemp && IsProtectedShaderPath(sub.FullName)) continue;
                        size += CalculateDirectorySizeSafe(sub.FullName, isUserTemp);
                    }
                    catch { }
                }
            }
            catch { }
            return size;
        }

        private static long DeleteDirectoryContentsSafe(string dirPath, bool isUserTemp)
        {
            long freed = 0;
            if (!Directory.Exists(dirPath)) return 0;

            try
            {
                var dir = new DirectoryInfo(dirPath);
                foreach (var file in dir.EnumerateFiles("*", SearchOption.TopDirectoryOnly))
                {
                    try
                    {
                        long len = file.Length;
                        file.Attributes = FileAttributes.Normal;
                        file.Delete();
                        freed += len;
                    }
                    catch { }
                }
                foreach (var sub in dir.EnumerateDirectories("*", SearchOption.TopDirectoryOnly))
                {
                    try
                    {
                        if (isUserTemp && IsProtectedShaderPath(sub.FullName)) continue;
                        freed += DeleteDirectoryContentsSafe(sub.FullName, isUserTemp);
                        try
                        {
                            sub.Attributes = FileAttributes.Normal;
                            sub.Delete(true);
                        }
                        catch { }
                    }
                    catch { }
                }
            }
            catch { }
            return freed;
        }

        private static long GetRecycleBinSize()
        {
            try
            {
                var info = new SHQUERYRBINFO { cbSize = Marshal.SizeOf(typeof(SHQUERYRBINFO)) };
                int res = SHQueryRecycleBin(null, ref info);
                if (res == 0) return info.i64Size;
            }
            catch { }
            return 0;
        }

        #endregion

        #region [카드 4: 트레이 상주 프로그램 통합 관리]

        private async void OnRefreshTrayListClick(object sender, RoutedEventArgs e) => await RefreshTrayProgramsAsync();

        private async Task RefreshTrayProgramsAsync()
        {
            try
            {
                int currentPid = Process.GetCurrentProcess().Id;

                var groups = await Task.Run(() =>
                {
                    var registeredTrayExes = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);

                    try
                    {
                        using var notifyKey = Registry.CurrentUser.OpenSubKey(@"Control Panel\NotifyIconSettings");
                        if (notifyKey != null)
                        {
                            foreach (var subKeyName in notifyKey.GetSubKeyNames())
                            {
                                using var subKey = notifyKey.OpenSubKey(subKeyName);
                                if (subKey != null)
                                {
                                    string? rawPath = subKey.GetValue("ExecutablePath") as string;
                                    string? tooltip = subKey.GetValue("InitialTooltip") as string;

                                    if (!string.IsNullOrEmpty(rawPath))
                                    {
                                        string exeName = Path.GetFileName(rawPath);
                                        if (!registeredTrayExes.ContainsKey(exeName))
                                        {
                                            registeredTrayExes[exeName] = tooltip ?? Path.GetFileNameWithoutExtension(rawPath);
                                        }
                                    }
                                }
                            }
                        }
                    }
                    catch { }

                    var tempItems = new List<(string GroupKey, string DisplayName, Process Proc, string Path, bool IsPrimary)>();
                    var procs = Process.GetProcesses();

                    foreach (var p in procs)
                    {
                        try
                        {
                            if (p.Id == currentPid || p.Id <= 4) continue;
                            if (ExcludedProcesses.Contains(p.ProcessName)) continue;
                            if (ExcludedBrowsers.Contains(p.ProcessName)) continue;

                            string path = GetProcessPath(p);
                            string name = p.ProcessName;
                            string pathLower = path.ToLowerInvariant();

                            // 1. 명조: 워더링 웨이브
                            if (pathLower.Contains("wuthering waves") || pathLower.Contains("krpcsdk") ||
                                name.StartsWith("KRSDK", StringComparison.OrdinalIgnoreCase) ||
                                name.StartsWith("KRInstall", StringComparison.OrdinalIgnoreCase) ||
                                name.Equals("AkiLauncher", StringComparison.OrdinalIgnoreCase) ||
                                (name.Equals("launcher", StringComparison.OrdinalIgnoreCase) && pathLower.Contains("kuro")))
                            {
                                bool isPrimary = name.Equals("launcher", StringComparison.OrdinalIgnoreCase) || name.Contains("Client");
                                tempItems.Add(("WutheringWaves", "명조: 워더링 웨이브", p, path, isPrimary));
                                continue;
                            }

                            // 2. 알약
                            if (name.StartsWith("AYAgent", StringComparison.OrdinalIgnoreCase) ||
                                name.StartsWith("AYUpd", StringComparison.OrdinalIgnoreCase) ||
                                name.StartsWith("AYRTSrv", StringComparison.OrdinalIgnoreCase) ||
                                name.StartsWith("AYMon", StringComparison.OrdinalIgnoreCase) ||
                                name.StartsWith("ALYac", StringComparison.OrdinalIgnoreCase))
                            {
                                bool isPrimary = name.StartsWith("AYAgent", StringComparison.OrdinalIgnoreCase);
                                tempItems.Add(("ALYac", "알약", p, path, isPrimary));
                                continue;
                            }

                            // 3. Steam
                            if (name.Equals("steam", StringComparison.OrdinalIgnoreCase) ||
                                name.Equals("steamwebhelper", StringComparison.OrdinalIgnoreCase) ||
                                name.Equals("steamservice", StringComparison.OrdinalIgnoreCase))
                            {
                                bool isPrimary = name.Equals("steam", StringComparison.OrdinalIgnoreCase);
                                tempItems.Add(("Steam", "Steam", p, path, isPrimary));
                                continue;
                            }

                            // 4. Overwolf
                            if (name.StartsWith("Overwolf", StringComparison.OrdinalIgnoreCase))
                            {
                                bool isPrimary = name.Equals("Overwolf", StringComparison.OrdinalIgnoreCase) || name.Equals("OverwolfLauncher", StringComparison.OrdinalIgnoreCase);
                                tempItems.Add(("Overwolf", "Overwolf", p, path, isPrimary));
                                continue;
                            }

                            // 5. Discord
                            if (name.Equals("Discord", StringComparison.OrdinalIgnoreCase))
                            {
                                bool isPrimary = p.MainWindowHandle != IntPtr.Zero;
                                tempItems.Add(("Discord", "Discord", p, path, isPrimary));
                                continue;
                            }

                            // 6. NVIDIA 설정
                            if (name.StartsWith("nv", StringComparison.OrdinalIgnoreCase) ||
                                name.StartsWith("NVIDIA", StringComparison.OrdinalIgnoreCase) ||
                                pathLower.Contains("nvidia"))
                            {
                                bool isPrimary = name.Contains("app", StringComparison.OrdinalIgnoreCase) ||
                                                 name.Contains("container", StringComparison.OrdinalIgnoreCase) ||
                                                 name.Contains("tray", StringComparison.OrdinalIgnoreCase);
                                tempItems.Add(("NVIDIA", "NVIDIA 설정", p, path, isPrimary));
                                continue;
                            }

                            // 7. KakaoTalk
                            if (name.StartsWith("KakaoTalk", StringComparison.OrdinalIgnoreCase))
                            {
                                bool isPrimary = name.Equals("KakaoTalk", StringComparison.OrdinalIgnoreCase);
                                tempItems.Add(("KakaoTalk", "카카오톡", p, path, isPrimary));
                                continue;
                            }

                            // 8. Gemini
                            if (name.Contains("Gemini", StringComparison.OrdinalIgnoreCase) || (!string.IsNullOrEmpty(p.MainWindowTitle) && p.MainWindowTitle.Contains("Gemini", StringComparison.OrdinalIgnoreCase)))
                            {
                                tempItems.Add(("Gemini", "Google Gemini", p, path, true));
                                continue;
                            }

                            // 9. 레지스트리 등록된 기타 일반 트레이 앱
                            string exeFileName = string.IsNullOrEmpty(path) ? $"{name}.exe" : Path.GetFileName(path);
                            if (registeredTrayExes.ContainsKey(exeFileName) || registeredTrayExes.ContainsKey(name))
                            {
                                registeredTrayExes.TryGetValue(exeFileName, out string? regTooltip);
                                string cleanName = !string.IsNullOrWhiteSpace(regTooltip) && !regTooltip.EndsWith(".exe", StringComparison.OrdinalIgnoreCase)
                                    ? regTooltip
                                    : (!string.IsNullOrWhiteSpace(p.MainWindowTitle) ? p.MainWindowTitle : name);

                                tempItems.Add((name, cleanName, p, path, true));
                            }
                        }
                        catch { }
                    }

                    var resultList = new List<TrayGroupModel>();

                    foreach (var group in tempItems.GroupBy(x => x.GroupKey))
                    {
                        var items = group.ToList();
                        var primary = items.Any(x => x.IsPrimary) ? items.First(x => x.IsPrimary) : items.First();

                        double totalMb = 0.0;
                        var pids = new List<int>();
                        var distinctNames = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
                        IntPtr validHwnd = IntPtr.Zero;

                        foreach (var it in items)
                        {
                            try
                            {
                                totalMb += it.Proc.WorkingSet64 / (1024.0 * 1024.0);
                                pids.Add(it.Proc.Id);
                                distinctNames.Add(it.Proc.ProcessName);

                                if (validHwnd == IntPtr.Zero && it.Proc.MainWindowHandle != IntPtr.Zero)
                                {
                                    validHwnd = it.Proc.MainWindowHandle;
                                }
                            }
                            catch { }
                        }

                        string summary = string.Join(", ", distinctNames.Take(3).Select(n => $"{n}.exe"));
                        if (distinctNames.Count > 3) summary += $" 외 {distinctNames.Count - 3}종";

                        ImageSource? icon = GetIcon(primary.Path);

                        resultList.Add(new TrayGroupModel
                        {
                            GroupKey = group.Key,
                            DisplayName = primary.DisplayName,
                            PrimaryExePath = primary.Path,
                            ProcessSummary = summary,
                            TotalMemoryMb = totalMb,
                            AppIcon = icon,
                            Pids = pids,
                            MainWindowHandle = validHwnd
                        });
                    }

                    return resultList.OrderByDescending(x => x.TotalMemoryMb).ToList();
                });

                _trayPrograms.Clear();
                foreach (var item in groups) _trayPrograms.Add(item);

                TxtTrayCountBadge.Text = $"{_trayPrograms.Count}개 그룹 상주 중";
            }
            catch (Exception ex)
            {
                Debug.WriteLine($"[OptiCore] Tray group scan error: {ex.Message}");
            }
        }

        private static string GetProcessPath(Process process)
        {
            try { return process.MainModule?.FileName ?? string.Empty; }
            catch
            {
                try
                {
                    var buffer = new StringBuilder(1024);
                    int size = buffer.Capacity;
                    IntPtr hProc = OpenProcess(0x1000, false, process.Id);
                    if (hProc != IntPtr.Zero)
                    {
                        try
                        {
                            if (QueryFullProcessImageName(hProc, 0, buffer, ref size)) return buffer.ToString();
                        }
                        finally { CloseHandle(hProc); }
                    }
                }
                catch { }
            }
            return string.Empty;
        }

        private static ImageSource? GetIcon(string filePath)
        {
            try
            {
                if (File.Exists(filePath))
                {
                    using var icon = System.Drawing.Icon.ExtractAssociatedIcon(filePath);
                    if (icon != null)
                    {
                        var bs = System.Windows.Interop.Imaging.CreateBitmapSourceFromHIcon(
                            icon.Handle, Int32Rect.Empty, System.Windows.Media.Imaging.BitmapSizeOptions.FromEmptyOptions());
                        bs.Freeze();
                        return bs;
                    }
                }
            }
            catch { }
            return null;
        }

        private void OnOpenTrayWindowClick(object sender, RoutedEventArgs e)
        {
            if (sender is FrameworkElement fe && fe.Tag is TrayGroupModel item)
            {
                IntPtr targetHwnd = item.MainWindowHandle;

                if (targetHwnd == IntPtr.Zero)
                {
                    IntPtr foundHwnd = IntPtr.Zero;
                    EnumWindows((hWnd, lParam) =>
                    {
                        GetWindowThreadProcessId(hWnd, out uint pid);
                        if (item.Pids.Contains((int)pid) && IsWindowVisible(hWnd))
                        {
                            foundHwnd = hWnd;
                            return false;
                        }
                        return true;
                    }, IntPtr.Zero);

                    targetHwnd = foundHwnd;
                }

                if (targetHwnd != IntPtr.Zero)
                {
                    ShowWindow(targetHwnd, SW_RESTORE);
                    SetForegroundWindow(targetHwnd);
                }
                else
                {
                    try
                    {
                        if (!string.IsNullOrEmpty(item.PrimaryExePath) && File.Exists(item.PrimaryExePath))
                        {
                            Process.Start(new ProcessStartInfo(item.PrimaryExePath) { UseShellExecute = true });
                        }
                    }
                    catch { }
                }
            }
        }

        private async void OnKillTrayProcessClick(object sender, RoutedEventArgs e)
        {
            if (sender is FrameworkElement fe && fe.Tag is TrayGroupModel item)
            {
                if (!ShowDarkConfirmDialog(item.DisplayName, item.Pids.Count)) return;

                await Task.Run(() =>
                {
                    foreach (int pid in item.Pids)
                    {
                        try
                        {
                            using var p = Process.GetProcessById(pid);
                            p.Kill();
                            p.WaitForExit(800);
                        }
                        catch { }
                    }
                });

                _trayPrograms.Remove(item);
                TxtTrayCountBadge.Text = $"{_trayPrograms.Count}개 그룹 상주 중";
            }
        }

        
        private bool ShowCleanDiskConfirmDialog(string targetSummary)
        {
            var parentWindow = Window.GetWindow(this);

            var dialog = new Window
            {
                Title = "디스크 안전 정리 확인",
                Width = 410,
                Height = 190,
                WindowStartupLocation = WindowStartupLocation.CenterOwner,
                Owner = parentWindow,
                ResizeMode = ResizeMode.NoResize,
                WindowStyle = WindowStyle.None,
                AllowsTransparency = true,
                Background = Brushes.Transparent,
                ShowInTaskbar = false
            };

            var rootBorder = new Border
            {
                Background = RebuildThemeManager.GetBrush("ThemeBgCard", "#FF18181B"),
                BorderBrush = RebuildThemeManager.GetBrush("ThemeBorderDefault", "#FF2E2E33"),
                BorderThickness = new Thickness(1),
                CornerRadius = new CornerRadius(8),
                Padding = new Thickness(18, 16, 18, 16)
            };

            var grid = new Grid();
            grid.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
            grid.RowDefinitions.Add(new RowDefinition { Height = new GridLength(1, GridUnitType.Star) });
            grid.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });

            var titleBlock = new TextBlock
            {
                Text = "디스크 안전 정리 실행",
                FontSize = 14,
                FontWeight = FontWeights.Bold,
                Foreground = RebuildThemeManager.GetBrush("ThemeTextPrimary", "#FFFFFFFF"),
                Margin = new Thickness(0, 0, 0, 8)
            };
            Grid.SetRow(titleBlock, 0);
            grid.Children.Add(titleBlock);

            var msgBlock = new TextBlock
            {
                Text = $"선택한 항목({targetSummary})의 파일을 정리하시겠습니까?\n삭제된 파일은 복구할 수 없으며, 게임 셰이더 캐시는 안전하게 보존됩니다.",
                FontSize = 12,
                Foreground = RebuildThemeManager.GetBrush("ThemeTextSecondary", "#FFA1A1AA"),
                TextWrapping = TextWrapping.Wrap,
                VerticalAlignment = VerticalAlignment.Center,
                LineHeight = 18
            };
            Grid.SetRow(msgBlock, 1);
            grid.Children.Add(msgBlock);

            var btnPanel = new StackPanel
            {
                Orientation = Orientation.Horizontal,
                HorizontalAlignment = HorizontalAlignment.Right,
                Margin = new Thickness(0, 14, 0, 0)
            };

            var cancelBtn = new Button
            {
                Content = "취소",
                Width = 68,
                Height = 28,
                Margin = new Thickness(0, 0, 8, 0),
                Foreground = RebuildThemeManager.GetBrush("ThemeTextSecondary", "#FFA1A1AA"),
                FontSize = 11.5,
                FontWeight = FontWeights.SemiBold,
                Cursor = Cursors.Hand
            };
            var cancelTemplate = new ControlTemplate(typeof(Button));
            var cancelBd = new FrameworkElementFactory(typeof(Border), "Bd");
            cancelBd.SetValue(Border.CornerRadiusProperty, new CornerRadius(4));
            cancelBd.SetValue(Border.BackgroundProperty, RebuildThemeManager.GetBrush("ThemeBgHover", "#FF27272A"));
            cancelBd.SetValue(Border.BorderBrushProperty, RebuildThemeManager.GetBrush("ThemeBorderStrong", "#FF3F3F46"));
            cancelBd.SetValue(Border.BorderThicknessProperty, new Thickness(1));
            var cancelPresenter = new FrameworkElementFactory(typeof(ContentPresenter));
            cancelPresenter.SetValue(ContentPresenter.HorizontalAlignmentProperty, HorizontalAlignment.Center);
            cancelPresenter.SetValue(ContentPresenter.VerticalAlignmentProperty, VerticalAlignment.Center);
            cancelBd.AppendChild(cancelPresenter);
            cancelTemplate.VisualTree = cancelBd;
            var cancelHover = new Trigger { Property = Button.IsMouseOverProperty, Value = true };
            cancelHover.Setters.Add(new Setter(Border.BackgroundProperty, RebuildThemeManager.GetBrush("ThemeBorderStrong", "#FF3F3F46"), "Bd"));
            cancelHover.Setters.Add(new Setter(Button.ForegroundProperty, RebuildThemeManager.GetBrush("ThemeTextPrimary", "#FFFFFFFF")));
            cancelTemplate.Triggers.Add(cancelHover);
            cancelBtn.Template = cancelTemplate;
            cancelBtn.Click += (s, ev) => { dialog.DialogResult = false; dialog.Close(); };

            var confirmBtn = new Button
            {
                Content = "정리 실행",
                Width = 84,
                Height = 28,
                Foreground = new SolidColorBrush(Colors.White),
                FontSize = 11.5,
                FontWeight = FontWeights.Bold,
                Cursor = Cursors.Hand
            };
            var confirmTemplate = new ControlTemplate(typeof(Button));
            var confirmBd = new FrameworkElementFactory(typeof(Border), "Bd");
            confirmBd.SetValue(Border.CornerRadiusProperty, new CornerRadius(4));
            confirmBd.SetValue(Border.BackgroundProperty, new SolidColorBrush(Color.FromRgb(0xE1, 0x1D, 0x48)));
            confirmBd.SetValue(Border.BorderThicknessProperty, new Thickness(0));
            var confirmPresenter = new FrameworkElementFactory(typeof(ContentPresenter));
            confirmPresenter.SetValue(ContentPresenter.HorizontalAlignmentProperty, HorizontalAlignment.Center);
            confirmPresenter.SetValue(ContentPresenter.VerticalAlignmentProperty, VerticalAlignment.Center);
            confirmBd.AppendChild(confirmPresenter);
            confirmTemplate.VisualTree = confirmBd;
            var confirmHover = new Trigger { Property = Button.IsMouseOverProperty, Value = true };
            confirmHover.Setters.Add(new Setter(Border.BackgroundProperty, new SolidColorBrush(Color.FromRgb(0xBE, 0x12, 0x3C)), "Bd"));
            confirmTemplate.Triggers.Add(confirmHover);
            confirmBtn.Template = confirmTemplate;
            confirmBtn.Click += (s, ev) => { dialog.DialogResult = true; dialog.Close(); };

            btnPanel.Children.Add(cancelBtn);
            btnPanel.Children.Add(confirmBtn);
            Grid.SetRow(btnPanel, 2);
            grid.Children.Add(btnPanel);

            rootBorder.Child = grid;
            dialog.Content = rootBorder;

            return dialog.ShowDialog() == true;
        }

        private bool ShowDarkConfirmDialog(string appName, int processCount)
        {
            var parentWindow = Window.GetWindow(this);

            var dialog = new Window
            {
                Title = "상주 프로그램 완전 종료",
                Width = 390,
                Height = 175,
                WindowStartupLocation = WindowStartupLocation.CenterOwner,
                Owner = parentWindow,
                ResizeMode = ResizeMode.NoResize,
                WindowStyle = WindowStyle.None,
                AllowsTransparency = true,
                Background = Brushes.Transparent,
                ShowInTaskbar = false
            };

            var rootBorder = new Border
            {
                Background = RebuildThemeManager.GetBrush("ThemeBgCard", "#FF18181B"),
                BorderBrush = RebuildThemeManager.GetBrush("ThemeBorderDefault", "#FF2E2E33"),
                BorderThickness = new Thickness(1),
                CornerRadius = new CornerRadius(8),
                Padding = new Thickness(18, 16, 18, 16)
            };

            var grid = new Grid();
            grid.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
            grid.RowDefinitions.Add(new RowDefinition { Height = new GridLength(1, GridUnitType.Star) });
            grid.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });

            var titleBlock = new TextBlock
            {
                Text = "상주 프로그램 완전 종료",
                FontSize = 14,
                FontWeight = FontWeights.Bold,
                Foreground = RebuildThemeManager.GetBrush("ThemeTextPrimary", "#FFFFFFFF"),
                Margin = new Thickness(0, 0, 0, 8)
            };
            Grid.SetRow(titleBlock, 0);
            grid.Children.Add(titleBlock);

            var msgBlock = new TextBlock
            {
                Text = $"정말 '{appName}'의 모든 프로세스({processCount}개)를 완전히 종료하시겠습니까?\n저장되지 않은 백그라운드 데이터가 손실될 수 있습니다.",
                FontSize = 12,
                Foreground = RebuildThemeManager.GetBrush("ThemeTextSecondary", "#FFA1A1AA"),
                TextWrapping = TextWrapping.Wrap,
                VerticalAlignment = VerticalAlignment.Center,
                LineHeight = 18
            };
            Grid.SetRow(msgBlock, 1);
            grid.Children.Add(msgBlock);

            var btnPanel = new StackPanel
            {
                Orientation = Orientation.Horizontal,
                HorizontalAlignment = HorizontalAlignment.Right,
                Margin = new Thickness(0, 14, 0, 0)
            };

            var cancelBtn = new Button
            {
                Content = "취소",
                Width = 65,
                Height = 28,
                Margin = new Thickness(0, 0, 8, 0),
                Foreground = RebuildThemeManager.GetBrush("ThemeTextSecondary", "#FFA1A1AA"),
                FontSize = 11.5,
                FontWeight = FontWeights.SemiBold,
                Cursor = Cursors.Hand
            };
            var cancelTemplate = new ControlTemplate(typeof(Button));
            var cancelBorderFE = new FrameworkElementFactory(typeof(Border), "Bd");
            cancelBorderFE.SetValue(Border.CornerRadiusProperty, new CornerRadius(4));
            cancelBorderFE.SetValue(Border.BackgroundProperty, RebuildThemeManager.GetBrush("ThemeBgHover", "#FF27272A"));
            cancelBorderFE.SetValue(Border.BorderBrushProperty, RebuildThemeManager.GetBrush("ThemeBorderStrong", "#FF3F3F46"));
            cancelBorderFE.SetValue(Border.BorderThicknessProperty, new Thickness(1));
            var cancelPresenter = new FrameworkElementFactory(typeof(ContentPresenter));
            cancelPresenter.SetValue(ContentPresenter.HorizontalAlignmentProperty, HorizontalAlignment.Center);
            cancelPresenter.SetValue(ContentPresenter.VerticalAlignmentProperty, VerticalAlignment.Center);
            cancelBorderFE.AppendChild(cancelPresenter);
            cancelTemplate.VisualTree = cancelBorderFE;

            var cancelHoverTrigger = new Trigger { Property = Button.IsMouseOverProperty, Value = true };
            cancelHoverTrigger.Setters.Add(new Setter(Border.BackgroundProperty, RebuildThemeManager.GetBrush("ThemeBorderStrong", "#FF3F3F46"), "Bd"));
            cancelHoverTrigger.Setters.Add(new Setter(Button.ForegroundProperty, RebuildThemeManager.GetBrush("ThemeTextPrimary", "#FFFFFFFF")));
            cancelTemplate.Triggers.Add(cancelHoverTrigger);
            cancelBtn.Template = cancelTemplate;
            cancelBtn.Click += (s, ev) => { dialog.DialogResult = false; dialog.Close(); };

            var confirmBtn = new Button
            {
                Content = "완전 종료",
                Width = 75,
                Height = 28,
                Foreground = new SolidColorBrush(Colors.White),
                FontSize = 11.5,
                FontWeight = FontWeights.Bold,
                Cursor = Cursors.Hand
            };
            var confirmTemplate = new ControlTemplate(typeof(Button));
            var confirmBorderFE = new FrameworkElementFactory(typeof(Border), "Bd");
            confirmBorderFE.SetValue(Border.CornerRadiusProperty, new CornerRadius(4));
            confirmBorderFE.SetValue(Border.BackgroundProperty, new SolidColorBrush(Color.FromRgb(0xE1, 0x1D, 0x48)));
            confirmBorderFE.SetValue(Border.BorderThicknessProperty, new Thickness(0));
            var confirmPresenter = new FrameworkElementFactory(typeof(ContentPresenter));
            confirmPresenter.SetValue(ContentPresenter.HorizontalAlignmentProperty, HorizontalAlignment.Center);
            confirmPresenter.SetValue(ContentPresenter.VerticalAlignmentProperty, VerticalAlignment.Center);
            confirmBorderFE.AppendChild(confirmPresenter);
            confirmTemplate.VisualTree = confirmBorderFE;

            var confirmHoverTrigger = new Trigger { Property = Button.IsMouseOverProperty, Value = true };
            confirmHoverTrigger.Setters.Add(new Setter(Border.BackgroundProperty, new SolidColorBrush(Color.FromRgb(0xBE, 0x12, 0x3C)), "Bd"));
            confirmTemplate.Triggers.Add(confirmHoverTrigger);

            var confirmPressTrigger = new Trigger { Property = Button.IsPressedProperty, Value = true };
            confirmPressTrigger.Setters.Add(new Setter(Border.BackgroundProperty, new SolidColorBrush(Color.FromRgb(0x9F, 0x12, 0x39)), "Bd"));
            confirmTemplate.Triggers.Add(confirmPressTrigger);

            confirmBtn.Template = confirmTemplate;
            confirmBtn.Click += (s, ev) => { dialog.DialogResult = true; dialog.Close(); };

            btnPanel.Children.Add(cancelBtn);
            btnPanel.Children.Add(confirmBtn);
            Grid.SetRow(btnPanel, 2);
            grid.Children.Add(btnPanel);

            rootBorder.Child = grid;
            dialog.Content = rootBorder;

            return dialog.ShowDialog() == true;
        }

        #endregion
    }
}