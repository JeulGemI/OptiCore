using System.Windows.Controls.Primitives;
using System.ComponentModel;
using System.Runtime.InteropServices;
using System.Windows;
using Microsoft.Win32;
using System.Windows.Interop;
using System.Windows.Controls;
using OptiCore.Models.Constants;
using OptiCore.Models.DTOs;
using OptiCore.Models.Enums;
using OptiCore.Models.Settings;
using OptiCore.Services.Game;
using OptiCore.Services.Audio;
using OptiCore.Services.Hardware;
using OptiCore.Services.Hotkey;
using OptiCore.Services.Settings;
using OptiCore.Services.System;
using OptiCore.Services.Themes;
using OptiCore.Services.Update;
using OptiCore.UI.Hotkey;
using OptiCore.UI.Services;
using OptiCore.UI.Services.Navigation;
using OptiCore.UI.Services.Overlay;
using OptiCore.UI.Themes;

using OptiCore.UI.Views.Dialogs;
namespace OptiCore.UI;

/// <summary>
/// OptiCore 메인 윈도우. v2.2.1 ui/main_window.py의 MainWindow 이식.
/// </summary>
public partial class MainWindow : Window
{
    // =================================================================
    // [v3.0.0] Windows 11 Mica / Acrylic 배경 (DWM P/Invoke)
    // =================================================================
    private const int DWMWA_USE_IMMERSIVE_DARK_MODE = 20;
    private const int DWMWA_SYSTEMBACKDROP_TYPE = 38;

    private const int DWMSBT_AUTO = 0;
    private const int DWMSBT_NONE = 1;
    private const int DWMSBT_MAINWINDOW_MICA = 2;
    private const int DWMSBT_TRANSIENTWINDOW_ACRYLIC = 3;
    private const int DWMSBT_TABBEDWINDOW = 4;

    [DllImport("dwmapi.dll")]
    private static extern int DwmSetWindowAttribute(IntPtr hwnd, int attr, ref int attrValue, int attrSize);

    private HwndSource? _hwndSource;
    private bool _isWin11OrGreater;
    private bool _systemEventsHooked;
    private bool _isWatchPausedManually;

    // ===== [v3.0.0] 플로팅 Undo 토스트 =====
    private System.Windows.Threading.DispatcherTimer? _toastTimer;
    private int _toastRemainingMs;
    private Action? _toastUndoAction;
    private const int ToastTotalMs = 5000;

    // ---- 서비스 인스턴스 ----
    private readonly AtomicSettingsStore _settingsStore;
    private readonly ThemeService _themeService;
    private readonly HardwareMonitor _hardwareMonitor;
    private readonly NavigationService _navigationService;
    private readonly OverlayWindowManager _overlayManager;
    private readonly HotkeyService _hotkeyService;
    private readonly SoundService _soundService;
    private readonly QosService _qosService;
    private readonly GameProfileManager _profileManager;
    private readonly StartupService _startupService;
    private readonly DebloatService _debloatService;
    private readonly TweakService _tweakService;
    private readonly GameDetectionService _gameDetectionService = new();
    private readonly OptiCore.Core.RestoreEvent _restoreEvent = new();
    private readonly HashSet<string> _offeredExeNames = new(StringComparer.OrdinalIgnoreCase);
    private readonly DiagnosticsService _diagnosticsService;
    private TrayService? _trayService;
    private HotkeyFilter? _hotkeyFilter;

    // ---- 상태 ----
    private AppSettings _settings;
    private bool _shutdownCompleted;
    private readonly bool _isAutostartMode;
    private bool _deepCleanRunning;
    private readonly List<ActionHistoryEntry> _actionHistory = new();

    // ---- 게임 엔진 ----
    private GameBoostSession? _activeSession;
    private System.Windows.Threading.DispatcherTimer? _watchTimer;
    private System.Windows.Threading.DispatcherTimer? _autoFlushTimer;
    private DateTime? _lastAutoFlushTime;
    private int _lastRamThresholdTier = 0;
    private readonly UpdateService _updateService;
    private bool _alwaysWatchEnabled;

    public MainWindow()
    {
        InitializeComponent();

        // ---- 서비스 초기화 ----
        _settingsStore = new AtomicSettingsStore();
        _settings = _settingsStore.Load();
        // 설정값을 SoundService에 반영 (SoundService 생성 후)
        // (아래 서비스 초기화에서 처리)

        _themeService = new ThemeService(_settings.Theme);
        ThemeApplicator.Apply(_settings.Theme);

        _hardwareMonitor = new HardwareMonitor();
        _hardwareMonitor.Start();

        _navigationService = new NavigationService(() => this, () => MainTabControl);
        _overlayManager = new OverlayWindowManager();
        _hotkeyService = new HotkeyService();
        _soundService = new SoundService();
        _qosService = new QosService();
        _soundService.MasterVolume = _settings.SoundMasterVolume;
        _soundService.IsMuted = _settings.SoundMuted;
        _profileManager = new GameProfileManager(_settingsStore);
        _updateService = new UpdateService();
        _startupService = new StartupService();
        _debloatService = new DebloatService();
        _tweakService = new TweakService();
        _diagnosticsService = new DiagnosticsService(_tweakService, _debloatService);

        // ---- 창 제목 ----
        Title = GlobalConstants.WindowTitlePrefix + GlobalConstants.AppVersion +
                " — 스마트 시스템 최적화 프로그램";

        // ---- 트레이 + 감시 타이머 ----
        SetupWatchTimer();
        SetupAutoFlushTimer();

        // ---- 로드 완료 후 단축키 등록 ----
        Loaded += OnWindowLoaded;

        // ---- v3.0.0: --autostart 인자 감지 ----
        try
        {
            var args = Environment.GetCommandLineArgs();
            _isAutostartMode = false;
            foreach (var a in args)
            {
                if (string.Equals(a, "--autostart", StringComparison.OrdinalIgnoreCase))
                {
                    _isAutostartMode = true;
                    break;
                }
            }
        }
        catch { _isAutostartMode = false; }
        // ---- v3.0.0: OS 빌드 감지 ----
        try
        {
            var osVer = Environment.OSVersion.Version;
            _isWin11OrGreater = osVer.Build >= 22000;
        }
        catch { _isWin11OrGreater = false; }

        // ---- v3.0.0: HwndSource 획득 시점에 Mica 적용 ----
        SourceInitialized += OnSourceInitialized;

        // ---- v3.0.0: 시스템 테마 감지 ----
        SetupSystemThemeWatcher();
    }

    private void OnWindowLoaded(object sender, RoutedEventArgs e)
    {

        // ---- v3.0.0: --autostart 모드에서 트레이로 숨김 + 부팅 토스트 ----
        try
        {
            if (_isAutostartMode)
            {
                Hide();
                ShowToastNotification(
                    "OptiCore 백그라운드 가동",
                    "윈도우 부팅 완료 - 게임 상시 감시 및 백그라운드 최적화가 시작되었습니다.",
                    "IconStartup");
            }
        }
        catch { }

        // v3.0.0: 트레이 초기화를 Loaded 시점으로 이관
        SetupTray();
        ApplyGlobalHotkey();

        // v3.0.2: 시작 시 업데이트 확인 팝업 (--autostart 아닐 때만)
        _ = CheckForUpdateAtStartupAsync();

        // v3.0.4: 탭 연동형 동적 도움말
        try
        {
            MainTabControl.SelectionChanged += OnMainTabChanged;
            UpdateTabHelpCard(MainTabControl.SelectedIndex);
        }
        catch { }

        // v3.1.0: 커스텀 타이틀바 최대화 아이콘 동기화
        try
        {
            StateChanged += OnWindowStateChanged;
            UpdateMaximizeIcon();
        }
        catch { }

        // v3.1.0: 트레이 복귀 시 Mica 백드롭 재적용 (검은 화면 방지)
        try { IsVisibleChanged += OnWindowVisibleChanged; } catch { }
        try { Activated += OnWindowActivated; } catch { }

        // v3.1.0: 타이틀바 아이콘 로드
        try { LoadTitleBarIcon(); } catch { }

        // v3.1.0: 두 번째 인스턴스 복원 신호 수신
        try
        {
            _restoreEvent.StartListening(() =>
            {
                Dispatcher.InvokeAsync(() => RestoreFromTray(),
                    System.Windows.Threading.DispatcherPriority.Send);
            });
        }
        catch { }
    }

    // =================================================================
    // 트레이
    // =================================================================
    private void SetupTray()
    {
        _trayService = new TrayService(
            onOpenWindow: () => _navigationService.ShowMainWindow(),
            onDeepClean: () => RunDeepClean(null),
            onToggleOsd: ToggleOsd,
            onExit: QuitApplication);
        _trayService.Show();
    }

    private void ToggleOsd()
    {
        if (_overlayManager.IsVisible(OverlayKind.Osd))
        {
            _overlayManager.Hide(OverlayKind.Osd);
        }
        else
        {
            _overlayManager.Show(OverlayKind.Osd);
            if (FindOsdWindow() is { } osd)
            {
                osd.AttachMonitor(_hardwareMonitor);
            }
        }
    }

    private Views.Overlays.OsdWindow? FindOsdWindow()
    {
        foreach (Window w in Application.Current.Windows)
        {
            if (w is Views.Overlays.OsdWindow osd) return osd;
        }
        return null;
    }

    // =================================================================
    // 글로벌 단축키
    // =================================================================
    private void ApplyGlobalHotkey()
    {
        try
        {
            var conf = _settings.GlobalHotkey;
            if (!conf.Enabled) return;

            uint mods = HotkeyService.ModifiersFromStrings(conf.Modifiers);
            if (mods == 0) return;

            string key = string.IsNullOrWhiteSpace(conf.Key) ? "O" : conf.Key;
            uint vk = (uint)char.ToUpperInvariant(key[0]);

            var helper = new System.Windows.Interop.WindowInteropHelper(this);
            IntPtr hwnd = helper.Handle;
            const int HotkeyId = 1;

            if (_hotkeyService.Register(hwnd, HotkeyId, mods, vk))
            {
                _hotkeyFilter = new HotkeyFilter(this, OnGlobalHotkeyPressed, HotkeyId);
            }
        }
        catch { /* 무시 */ }
    }

    private void OnGlobalHotkeyPressed()
    {
        var conf = _settings.GlobalHotkey;
        if (conf.Action == "deep_clean") RunDeepClean(null);
        else ToggleOsd();
    }

    // =================================================================
    // 딥 클린 (UI-4)
    // =================================================================
    public async void RunDeepClean(Views.Tabs.DashboardTab? dashboard)
    {
        if (_deepCleanRunning)
        {
            _trayService?.ShowBalloon("안내", "이미 딥 클린이 실행 중입니다.");
            return;
        }
        _deepCleanRunning = true;
        dashboard?.SetDeepCleanButtonEnabled(false);

        try
        {
            TaskbarItemInfo ??= new System.Windows.Shell.TaskbarItemInfo();
            TaskbarItemInfo.ProgressState = System.Windows.Shell.TaskbarItemProgressState.Indeterminate;
        }
        catch { /* 무시 */ }

        DeepCleanReport? report = null;
        try
        {
            report = await System.Threading.Tasks.Task.Run(
                () => RunDeepCleanPipeline(_settings.ProcessTags));
        }
        catch (Exception ex)
        {
            try { OptiCore.Services.Logging.LogService.Instance.Write("[딥클린] 오류: " + ex.Message); }
            catch { /* 무시 */ }
        }
        finally
        {
            _deepCleanRunning = false;
            dashboard?.SetDeepCleanButtonEnabled(true);
            try { TaskbarItemInfo.ProgressState = System.Windows.Shell.TaskbarItemProgressState.None; }
            catch { /* 무시 */ }
        }

        if (report is null) return;

        string lines = string.Join("\n", new[]
        {
            "✅ 실행 시각: " + report.Timestamp,
            "[1] 잔여 워킹셋 정돈: " + report.ResidualTrimCount + "개 프로세스",
            "[2] 대기 메모리 플러시: " + (report.StandbyFlushOk ? "성공" : "실패") + " — " + report.StandbyFlushMessage,
            "[3] 파일 캐시 정돈: " + (report.FileCacheTrimOk ? "성공" : "실패") + " — " + report.FileCacheTrimMessage,
            "[4] [항상 정리] 태그 대상 정돈: " + report.TaggedTrimCount + "개 프로세스",
            "[RAM] " + report.RamBeforeMb + "MB → " + report.RamAfterMb + "MB (약 " + report.RamFreedMb + "MB 확보)",
        });
        dashboard?.SetReportText(lines);
        AddHistoryEntry("딥 클린 실행 — 약 " + report.RamFreedMb + "MB 확보");
        _trayService?.ShowBalloon("딥 클린 완료", "약 " + report.RamFreedMb + "MB 확보했습니다.");
        // [v3.0.0] 플로팅 토스트 (정보성, Undo 없음)
        ShowToast("딥 클린 완료 — 약 " + report.RamFreedMb + "MB 확보");
    }

    private static DeepCleanReport RunDeepCleanPipeline(IReadOnlyDictionary<string, ProcessTag?> processTags)
    {
        var memBefore = OptiCore.Core.SystemMetrics.SystemMemoryInfo.GetPhysical();
        var report = new DeepCleanReport();

        var (ok2, msg2) = OptiCore.Core.MemoryPurger.PurgeStandbyList();
        report = report with { StandbyFlushOk = ok2, StandbyFlushMessage = msg2 };

        var (ok3, msg3) = OptiCore.Core.MemoryPurger.TrimSystemFileCache();
        report = report with { FileCacheTrimOk = ok3, FileCacheTrimMessage = msg3 };

        int taggedTrimCount = 0;
        var alwaysCleanNames = processTags
            .Where(kv => kv.Value == ProcessTag.AlwaysClean)
            .Select(kv => kv.Key)
            .ToHashSet(StringComparer.OrdinalIgnoreCase);

        if (alwaysCleanNames.Count > 0)
        {
            foreach (var proc in System.Diagnostics.Process.GetProcesses())
            {
                try
                {
                    string name = proc.ProcessName;
                    if (string.IsNullOrEmpty(name)) continue;
                    string nameWithExe = name.EndsWith(".exe", StringComparison.OrdinalIgnoreCase)
                        ? name : name + ".exe";
                    if (!alwaysCleanNames.Contains(nameWithExe)) continue;
                    if (OptiCore.Core.MemoryPurger.EmptyWorkingSet(proc.Id)) taggedTrimCount++;
                }
                catch { /* 무시 */ }
                finally { proc.Dispose(); }
            }
        }
        report = report with { TaggedTrimCount = taggedTrimCount };

        System.Threading.Thread.Sleep(1000);
        var memAfter = OptiCore.Core.SystemMetrics.SystemMemoryInfo.GetPhysical();
        long freed = Math.Max(0, memAfter.AvailMb - memBefore.AvailMb);

        return report with
        {
            RamBeforeMb = memBefore.UsedMb,
            RamAfterMb = memAfter.UsedMb,
            RamFreedMb = freed,
            Timestamp = DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss"),
        };
    }

    // =================================================================
    // 조치 내역 (UI-4)
    // =================================================================
    public sealed record ActionHistoryEntry
    {
        public string Time { get; init; } = string.Empty;
        public string Description { get; init; } = string.Empty;
    }

    public void AddHistoryEntry(string description)
    {
        _actionHistory.Insert(0, new ActionHistoryEntry
        {
            Time = DateTime.Now.ToString("HH:mm:ss"),
            Description = description,
        });
        if (_actionHistory.Count > 50) _actionHistory.RemoveRange(50, _actionHistory.Count - 50);
        RefreshHistoryList(null);
    }

    public void RefreshHistoryList(System.Windows.Controls.ListBox? listBox)
    {
        var target = listBox ?? FindHistoryListInDashboard();
        if (target is null) return;
        target.Items.Clear();
        foreach (var entry in _actionHistory)
        {
            target.Items.Add("[" + entry.Time + "] " + entry.Description);
        }
    }

    private System.Windows.Controls.ListBox? FindHistoryListInDashboard()
    {
        if (MainTabControl?.SelectedItem is System.Windows.Controls.TabItem tab &&
            tab.Content is System.Windows.Controls.UserControl uc)
        {
            return uc.FindName("HistoryList") as System.Windows.Controls.ListBox;
        }
        return null;
    }

    public void ToggleOsdPublic() => ToggleOsd();

    public void SetGameStatusTextPublic(string text)
    {
        if (MainTabControl?.SelectedItem is System.Windows.Controls.TabItem tab &&
            tab.Content is Views.Tabs.DashboardTab dash)
        {
            dash.SetGameStatusText(text);
        }
    }

    // =================================================================
    // 게임 라이프사이클 엔진 (UI-5)
    // =================================================================
    internal GameProfileManager ProfileManager => _profileManager;

    private void SetupWatchTimer()
    {
        _watchTimer = new System.Windows.Threading.DispatcherTimer
        {
            Interval = TimeSpan.FromMilliseconds(GetWatchIntervalMs()),
        };
        _watchTimer.Tick += (_, _) => OnWatchTick();

        if (_settings.GameBooster.AlwaysWatch)
        {
            _alwaysWatchEnabled = true;
            _watchTimer.Start();
        }
    }

    private int GetWatchIntervalMs()
    {
        int sec = _settings.GameBooster.PollIntervalSec;
        if (sec < 5) sec = 5;
        return sec * 1000;
    }

    internal void UpdateWatchInterval()
    {
        if (_watchTimer is null) return;
        _watchTimer.Interval = TimeSpan.FromMilliseconds(GetWatchIntervalMs());
    }

    internal void SetAlwaysWatch(bool enabled)
    {
        // [v3.0.0] 상시 감시 토글 조작 시 수동 중지 플래그 자동 해제
        _isWatchPausedManually = false;

        _alwaysWatchEnabled = enabled;
        _settings.GameBooster.AlwaysWatch = enabled;
        SaveSettings();

        if (_watchTimer is null) return;
        if (enabled)
        {
            if (!_watchTimer.IsEnabled) _watchTimer.Start();
        }
        else if (_activeSession is null)
        {
            _watchTimer.Stop();
        }
    }

    private async void OnWatchTick()
    {
        if (_isWatchPausedManually) return;

        if (_activeSession is not null)
        {
            var alwaysCleanNames = _settings.ProcessTags
                .Where(kv => kv.Value == ProcessTag.AlwaysClean)
                .Select(kv => kv.Key)
                .ToList();

            GameBoostPollResult? result;
            try { result = _activeSession.Poll(alwaysCleanNames); }
            catch { result = null; }

            if (result is null) { RefreshGameEngineStatus(); return; }
            if (result.PendingExit) { RefreshGameEngineStatus(); return; }
            if (result.StopResult is not null)
            {
                HandleSessionStopped(result.StopResult, manual: false);
                return;
            }
        }

        if (!_alwaysWatchEnabled) return;
        if (_activeSession is not null) return;

        // v3.1.0: 프로세스 열거 백그라운드 이관 (UI 프리즈 방지)
        (int Pid, string Name, GameProfile Profile)? match = null;
        try
        {
            match = await System.Threading.Tasks.Task.Run(
                () => _profileManager.FindRunningProfile());
        }
        catch { match = null; }

        if (match is not null)
        {
            var (pid, name, profile) = match.Value;
            StartSessionFromProfile(pid, name, profile);
            return;
        }

        // v3.0.4: 신규 게임 스마트 감지 (백그라운드)
        try
        {
            var registered = new HashSet<string>(
                _profileManager.All.Select(p => p.ExeName),
                StringComparer.OrdinalIgnoreCase);
            var offeredSnapshot = new HashSet<string>(_offeredExeNames, StringComparer.OrdinalIgnoreCase);

            var detected = await System.Threading.Tasks.Task.Run(
                () => _gameDetectionService.TryDetect(registered, offeredSnapshot));

            if (detected is not null)
            {
                _offeredExeNames.Add(detected.ExeName);
                _ = PromptRegisterNewGameAsync(detected);
            }
        }
        catch { }
    }

    private void StartSessionFromProfile(int pid, string name, GameProfile profile)
    {
        var options = new GameBoostOptions
        {
            PollIntervalSec = Math.Max(5, _settings.GameBooster.PollIntervalSec),
            StabilizePriority = _settings.GameBooster.StabilizePriority,
            AllowAboveNormal = _settings.GameBooster.AllowAboveNormal,
            MmcssGames = _settings.GameBooster.MmcssGames,
            BackgroundApps = _settings.GameBooster.BackgroundApps ?? new List<string>(),
        };

        try
        {
            _activeSession = new GameBoostSession(options);
            var state = _activeSession.Start(pid, name, profile);

            if (state.Frozen.Count > 0)
            {
                AddHistoryEntry("[게임엔진] 백그라운드 " + state.Frozen.Count + "개 일시 동결");
            // [v3.0.0] 플로팅 토스트 (Undo: 세션 즉시 중지)
            try
            {
                ShowToast(
                    "게임 부스트 시작: " + name,
                    undoAction: () => StopActiveSession(manual: true));
            }
            catch { /* 무시 */ }
            }

            RefreshGameEngineStatus();
            SaveSettings();
            _trayService?.UpdateTooltip("게임 부스트 동작 중: " + name);
            _trayService?.ShowBalloon("게임 감지 - 부스트 시작",
                "'" + (string.IsNullOrEmpty(profile.DisplayName) ? name : profile.DisplayName) + "'");

            // ---- QoS (DSCP 46) 적용 ----
            if (profile.EnableQos)
            {
                try
                {
                    var (qosOk, qosMsg) = _qosService.ApplyPolicy(name);
                    if (qosOk)
                    {
                        AddHistoryEntry("[게임엔진] QoS (DSCP 46) 적용: " + name);
                    }
                    else
                    {
                        try { OptiCore.Services.Logging.LogService.Instance.Write(
                            "[게임엔진] QoS 적용 실패: " + qosMsg); } catch { /* 무시 */ }
                    }
                }
                catch (Exception ex)
                {
                    try { OptiCore.Services.Logging.LogService.Instance.Write(
                        "[게임엔진] QoS 예외: " + ex.Message); } catch { /* 무시 */ }
                }
            }

            // ---- 사운드 트리거 ----
            try { ShowToastNotification("게임 감시 가동", name + " 감지됨 — 게임 최적화 적용", "IconGamePad"); }
            catch { /* 무시 */ }

            // ---- 디스크 정리 탭의 Safety Lock 갱신 ----
            try { NotifyGameSessionChanged(); }
            catch { /* 무시 */ }
        }
        catch (Exception ex)
        {
            try { OptiCore.Services.Logging.LogService.Instance.Write("[게임엔진] Engage 실패: " + ex.Message); }
            catch { /* 무시 */ }
            _activeSession = null;
        }
    }

    internal void StopActiveSession(bool manual)
    {
        // [v3.0.0] 수동 중지 시 감시 자동 재개 차단
        if (manual)
        {
            _isWatchPausedManually = true;
            try { _watchTimer?.Stop(); } catch { /* 무시 */ }
        }

        if (_activeSession is null)
        {
            // 세션이 없어도 수동 중지 플래그는 반영
            RefreshGameEngineStatus();
            return;
        }

        GameBoostStopResult? result = null;
        try
        {
            var alwaysCleanNames = _settings.ProcessTags
                .Where(kv => kv.Value == ProcessTag.AlwaysClean)
                .Select(kv => kv.Key)
                .ToList();
            result = _activeSession.Stop(gameExited: false, taggedAlwaysClean: alwaysCleanNames);
        }
        catch (Exception ex)
        {
            try { OptiCore.Services.Logging.LogService.Instance.Write("[게임엔진] Disengage 실패: " + ex.Message); }
            catch { /* 무시 */ }
        }

        try { _activeSession.DisposeAsync().AsTask().GetAwaiter().GetResult(); }
        catch { /* 무시 */ }
        _activeSession = null;

        if (result is not null) HandleSessionStopped(result, manual);
        else
        {
            RefreshGameEngineStatus();
            if (_alwaysWatchEnabled && !_isWatchPausedManually) _watchTimer?.Start();
        }
    }

    private void HandleSessionStopped(GameBoostStopResult result, bool manual)
    {
        _activeSession = null;

        if (_alwaysWatchEnabled && !_isWatchPausedManually)
        {
            UpdateWatchInterval();
            if (_watchTimer?.IsEnabled != true) _watchTimer?.Start();
        }
        else
        {
            _watchTimer?.Stop();
        }

        string msg = manual
            ? "게임 부스터를 중지하고 적용된 설정을 원복했습니다."
            : "'" + result.GameName + "' 종료를 감지해 자동으로 원복했습니다.";
        if (result.Resumed > 0) msg += "\n동결되어 있던 백그라운드 앱 " + result.Resumed + "개를 해동했습니다.";
        if (result.DeepClean is not null)
        {
            msg += "\n딥 클린으로 약 " + result.DeepClean.RamFreedMb + "MB 확보했습니다.";
            AddHistoryEntry("[게임엔진] 종료 후 딥 클린 — 약 " + result.DeepClean.RamFreedMb + "MB 확보");
        }

        RefreshGameEngineStatus();

        if (!manual)
        {
            _trayService?.UpdateTooltip("OptiCore - 대기 중");
            _trayService?.ShowBalloon("게임 종료 감지 - 자동 정리 완료", msg);
        }
        else if (IsVisible)
        {
            OptiCoreDialog.ShowInfo(this, "부스터 중지", msg);
        }
    
        // ===== [v3.0.0] QoS 롤백 =====
        try
        {
            var (qosRemoved, qosMsg) = _qosService.RemoveAllPolicies();
            if (qosRemoved > 0)
            {
                AddHistoryEntry("[게임엔진] QoS 정책 " + qosRemoved + "개 원복");
            }
        }
        catch (Exception ex)
        {
            try { OptiCore.Services.Logging.LogService.Instance.Write(
                "[게임엔진] QoS 롤백 예외: " + ex.Message); } catch { /* 무시 */ }
        }

        // ===== [v3.0.0] 사운드 트리거 (Disengage) =====
        try { ShowToastNotification("게임 감시 종료", result.GameName + " 종료됨 — 시스템 기본 상태 복구", "IconRestore"); }
        catch { /* 무시 */ }

        // ===== [v3.0.0] 디스크 정리 Safety Lock 해제 =====
        try { NotifyGameSessionChanged(); }
        catch { /* 무시 */ }
    }

    internal string GetSessionStatusText()
    {
        if (_activeSession is null) return "감시 중이 아닙니다.";
        try { return _activeSession.Describe(); }
        catch { return "감시 중이 아닙니다."; }
    }

    private void RefreshGameEngineStatus()
    {
        string text;
        if (_isWatchPausedManually)
        {
            text = "감시가 일시 중지되었습니다. ('▶ 감시 시작' 버튼을 누르면 재개됩니다.)";
        }
        else
        {
            text = GetSessionStatusText();
        }
        SetGameStatusTextPublic(text);

        if (MainTabControl?.SelectedItem is System.Windows.Controls.TabItem tab &&
            tab.Content is Views.Tabs.GameEngineTab engineTab)
        {
            engineTab.SetStatusText(text);
        }
    }

    internal void SaveSettings()
    {
        try { _settingsStore.Save(_settings); } catch { /* 무시 */ }
    }

    // =================================================================
    // 안전 해제
    // =================================================================
    public void SafeShutdown()
    {
        if (_shutdownCompleted) return;
        _shutdownCompleted = true;

        try { OptiCore.Services.Logging.LogService.Instance.Write("[앱 종료] SafeShutdown 진입"); }
        catch { /* 무시 */ }

        // 1) 게임 세션 안전 해제 (P1 3중 안전망 중 UI 측)
        try { StopActiveSession(manual: true); } catch { /* 무시 */ }

        // 2) 글로벌 단축키 해제
        try { _hotkeyFilter?.Dispose(); } catch { /* 무시 */ }
        try { _hotkeyService.Dispose(); } catch { /* 무시 */ }

        // 3) 오버레이 창 닫기
        try { _overlayManager.HideAll(); } catch { /* 무시 */ }

        // 4) 하드웨어 모니터 정지
        try { _hardwareMonitor.StopAsync().GetAwaiter().GetResult(); } catch { /* 무시 */ }
        try { _hardwareMonitor.DisposeAsync().AsTask().GetAwaiter().GetResult(); } catch { /* 무시 */ }

        // 5) 감시 타이머 정지
        try { _watchTimer?.Stop(); } catch { /* 무시 */ }

        // 5-1) 자동 플러시 타이머 정지
        try { _autoFlushTimer?.Stop(); } catch { /* 무시 */ }

        // 6) 설정 저장
        SaveSettings();

        // 7) 트레이 아이콘 숨김
        try { _trayService?.Dispose(); } catch { /* 무시 */ }
        // [v3.0.0] Toast 타이머 정지
        try { _toastTimer?.Stop(); _toastTimer = null; } catch { /* 무시 */ }
        // ---- v3.0.0: 시스템 테마 감지 해제 ----
        try
        {
            if (_systemEventsHooked)
            {
                Microsoft.Win32.SystemEvents.UserPreferenceChanged -= OnUserPreferenceChanged;
                _systemEventsHooked = false;
            }
        }
        catch { /* 무시 */ }
        try { OptiCore.Services.Logging.LogService.Instance.Write("[앱 종료] SafeShutdown 완료"); } catch { } 
    }

    private void QuitApplication()
    {
        SafeShutdown();
        Application.Current.Shutdown(0);
    }

    protected override void OnClosing(CancelEventArgs e)
    {
        try
        {
            var action = _settings.CloseButtonAction;
            if (action == OptiCore.Models.Enums.CloseAction.MinimizeTaskbar)
            {
                e.Cancel = true;
                WindowState = WindowState.Minimized;
                return;
            }
            if (action == OptiCore.Models.Enums.CloseAction.MinimizeTray)
            {
                e.Cancel = true;
                try { OptiCore.Services.Logging.LogService.Instance.Write("[앱] 트레이로 숨김 (Hide)"); } catch { }
                Hide();
                return;
            }
            if (action == OptiCore.Models.Enums.CloseAction.Exit)
            {
                try { OptiCore.Services.Logging.LogService.Instance.Write("[앱] 완전 종료 시작"); } catch { }
                try { SafeShutdown(); } catch { /* 무시 */ }
                try { Application.Current.Shutdown(0); } catch { /* 무시 */ }
                return;
            }
        }
        catch { /* 무시 */ }
        try { SafeShutdown(); } catch { /* 무시 */ }
        try { Application.Current.Shutdown(0); } catch { /* 무시 */ }
        base.OnClosing(e);
    }

    // =================================================================
    // 서비스 접근자
    // =================================================================
    internal AtomicSettingsStore SettingsStore => _settingsStore;
    internal AppSettings Settings => _settings;
    internal ThemeService ThemeService => _themeService;
    internal HardwareMonitor HardwareMonitorService => _hardwareMonitor;
    internal INavigationService NavigationService => _navigationService;
    internal IOverlayWindowManager OverlayManager => _overlayManager;

    // ---- UI-7 서비스 접근자 ----
    internal StartupService StartupService => _startupService;
    internal DebloatService DebloatService => _debloatService;
    internal TweakService TweakService => _tweakService;
    internal DiagnosticsService DiagnosticsService => _diagnosticsService;

    // =================================================================
    // UI-9: 설정 액션
    // =================================================================

    // ---- 테마 ----
    internal void ApplyTheme(string themeKey)
    {
        try
        {
            _themeService.Apply(themeKey);
            ThemeApplicator.Apply(themeKey);
            try { ApplyBackdrop(_settings.WindowBackdrop); } catch { }
            try { OptiCore.Services.Logging.LogService.Instance.Write("[테마] 스왑: " + themeKey); } catch { }
            _settings.Theme = themeKey;
            SaveSettings();
        }
        catch (Exception ex)
        {
            try { OptiCore.Services.Logging.LogService.Instance.Write("[테마] 적용 실패: " + ex.Message); }
            catch { /* 무시 */ }
        }
    }

    // ---- 트레이 사용 가능 여부 ----
    internal bool IsTrayAvailable => _trayService is not null;

    // ---- 자동 플러시 ----
    private void SetupAutoFlushTimer()
    {
        _autoFlushTimer = new System.Windows.Threading.DispatcherTimer
        {
            Interval = TimeSpan.FromMinutes(1),
        };
        _autoFlushTimer.Tick += (_, _) => CheckAutoFlush();
        if (_settings.DeepClean.StandbyAutoFlushEnabled)
        {
            _autoFlushTimer.Start();
        }
    }

    internal void SetAutoFlushEnabled(bool enabled)
    {
        _settings.DeepClean.StandbyAutoFlushEnabled = enabled;
        SaveSettings();
        if (_autoFlushTimer is null) return;
        if (enabled)
        {
            if (!_autoFlushTimer.IsEnabled) _autoFlushTimer.Start();
        }
        else
        {
            _autoFlushTimer.Stop();
        }
    }

    internal void SetAutoFlushThreshold(int thresholdPct)
    {
        _settings.DeepClean.StandbyAutoFlushRamThresholdPct = thresholdPct;
        SaveSettings();
    }

    private void CheckAutoFlush()
    {
        try
        {
            if (!_settings.DeepClean.StandbyAutoFlushEnabled) return;
            if (_activeSession is not null) return;
            var dc = _settings.DeepClean;
            var (_, _, _, ramPercent) = OptiCore.Core.SystemMetrics.SystemMemoryInfo.GetPhysical();
            int currentTier = 0;
            if (ramPercent >= dc.StandbyAutoFlushCriticalPct) currentTier = 3;
            else if (ramPercent >= dc.StandbyAutoFlushWarningPct) currentTier = 2;
            else if (ramPercent >= dc.StandbyAutoFlushCautionPct) currentTier = 1;
            int previousTier = _lastRamThresholdTier;
            if (currentTier < previousTier) { _lastRamThresholdTier = currentTier; return; }
            if (currentTier == previousTier) return;
            int cooldown = dc.StandbyAutoFlushCooldownSec < 30 ? 30 : dc.StandbyAutoFlushCooldownSec;
            if (currentTier >= 2)
            {
                if (_lastAutoFlushTime.HasValue && (DateTime.Now - _lastAutoFlushTime.Value).TotalSeconds < cooldown)
                {
                    _lastRamThresholdTier = currentTier;
                    return;
                }
                _lastAutoFlushTime = DateTime.Now;
            }
            _lastRamThresholdTier = currentTier;
            try { OptiCore.Services.Logging.LogService.Instance.Write("[RAM 임계] Tier " + currentTier + " — RAM " + ramPercent.ToString("F1") + "%"); } catch { }
            if (currentTier == 2)
            {
                try { ShowToastNotification("RAM 경고", "메모리 사용률 " + ramPercent.ToString("F0") + "% 도달 — 대기 메모리 플러시 완료", "IconRamGauge"); } catch { }
                RunDeepClean(null);
                AddHistoryEntry("[RAM 임계] 90% 경고 — 선제 대기 메모리 플러시");
            }
            else if (currentTier == 3)
            {
                try { ShowToastNotification("RAM 경고", "메모리 사용률 " + ramPercent.ToString("F0") + "% 도달 — 대기 메모리 플러시 완료", "IconRamGauge"); } catch { }
                RunDeepClean(null);
                AddHistoryEntry("[RAM 임계] 95% 위험 — 비상 딥 클린");
            }
            else if (currentTier == 1)
            {
                AddHistoryEntry("[RAM 임계] 80% 주의");
            }
        }
        catch (Exception ex)
        {
            try { OptiCore.Services.Logging.LogService.Instance.Write("[RAM 임계] CheckAutoFlush 예외: " + ex.Message); } catch { }
        }
    }

    // ---- 글로벌 단축키 재등록 ----
    internal void ReapplyGlobalHotkey()
    {
        try { _hotkeyFilter?.Dispose(); } catch { /* 무시 */ }
        try { _hotkeyService.UnregisterAll(); } catch { /* 무시 */ }
        _hotkeyFilter = null;
        ApplyGlobalHotkey();
    }

    // ---- 업데이트 확인 ----
    internal async System.Threading.Tasks.Task CheckForUpdatesAsync(bool manual, System.Windows.Controls.TextBlock? statusText)
    {
        var (ok, info, message) = await _updateService.CheckLatestReleaseAsync();

        if (!ok || info is null)
        {
            if (statusText is not null)
                statusText.Text = "업데이트 상태: 확인 실패 (" + message + ")";
            if (manual)
            {
                OptiCoreDialog.ShowInfo(this, "업데이트 확인 실패", "GitHub에 연결하지 못했습니다:\n" + message);
            }
            return;
        }

        if (!UpdateService.IsNewerVersion(info.Version, GlobalConstants.AppVersion))
        {
            if (statusText is not null)
                statusText.Text = "업데이트 상태: 최신 버전입니다 (v" + GlobalConstants.AppVersion + ")";
            if (manual)
            {
                OptiCoreDialog.ShowInfo(this, "업데이트 확인", "이미 최신 버전을 사용하고 있습니다.");
            }
            return;
        }

        if (statusText is not null)
            statusText.Text = "업데이트 상태: 새 버전 발견 (v" + info.Version + ")";

        string? assetUrl = UpdateService.PickUpdateAsset(info.Assets);
        if (string.IsNullOrEmpty(assetUrl))
        {
            OptiCoreDialog.ShowInfo(this, "새 버전 발견", "새 버전(v" + info.Version + ")이 있지만 자동으로 받을 파일을 찾지 못했습니다.\n" +
                "GitHub 릴리스 페이지에서 직접 확인해주세요:\n" + info.HtmlUrl);
            return;
        }

        var confirm = OptiCoreDialog.ShowConfirm(this, "새 버전 발견", "새 버전 v" + info.Version + "이 있습니다 (현재: v" + GlobalConstants.AppVersion + ").\n" +
            "지금 내려받아 적용하시겠습니까? (실행 파일이 같은 이름으로 교체됩니다)");
        if (confirm != MessageBoxResult.Yes) return;

        string targetPath = UpdateService.GetRunningProgramPath();
        var (dlOk, newPath, dlMsg) = await _updateService.DownloadNewVersionAsync(assetUrl);
        if (!dlOk || string.IsNullOrEmpty(newPath))
        {
            OptiCoreDialog.ShowInfo(this, "다운로드 실패", dlMsg);
            return;
        }

        int pid = Environment.ProcessId;
        bool launched = UpdateService.LaunchUpdaterAndExit(newPath, targetPath, pid);
        if (!launched)
        {
            OptiCoreDialog.ShowInfo(this, "업데이트 실패", "업데이트 헬퍼를 실행하지 못했습니다. GitHub 릴리스 페이지에서 직접 다운로드해주세요:\n" + info.HtmlUrl);
            return;
        }

        try { OptiCore.Services.Logging.LogService.Instance.Write("[업데이트] 헬퍼 실행 완료. 종료 진입"); } catch { }
        Application.Current.Shutdown(0);
    }

    // ---- v3.0.0 신규 서비스 접근자 ----
    internal SoundService SoundService => _soundService;
    internal QosService QosService => _qosService;

    /// <summary>게임 부스트 세션이 현재 활성 상태인지.</summary>
    internal bool IsGameSessionActive => _activeSession is not null;

    /// <summary>[v3.0.0] 사용자가 수동으로 감시를 일시정지한 상태인지.</summary>
    public bool IsWatchPaused => _isWatchPausedManually;

    // =================================================================
    // 게임 세션 상태 변경 통보 (v3.0.0)
    // =================================================================
    /// <summary>
    /// 게임 세션 시작/종료 시 활성 탭의 DiskCleanupSubTab에 Safety Lock 재평가를 요청한다.
    /// </summary>
    private void NotifyGameSessionChanged()
    {
        try
        {
            Dispatcher.InvokeAsync(() =>
            {
                try
                {
                    if (MainTabControl?.SelectedItem is System.Windows.Controls.TabItem tab &&
                        tab.Content is System.Windows.Controls.UserControl uc)
                    {
                        // UserControl 트리 전체를 순회하며 DiskCleanupSubTab 검색
                        var cleanupTab = FindDescendant<Views.Tabs.SubTabs.DiskCleanupSubTab>(uc);
                        cleanupTab?.OnGameSessionChanged();
                    }
                }
                catch { /* 무시 */ }
            });
        }
        catch { /* 무시 */ }
    }

    /// <summary>VisualTree에서 지정 타입의 자손을 찾는다.</summary>
    private static T? FindDescendant<T>(System.Windows.DependencyObject? parent) where T : System.Windows.DependencyObject
    {
        if (parent is null) return null;
        int count = System.Windows.Media.VisualTreeHelper.GetChildrenCount(parent);
        for (int i = 0; i < count; i++)
        {
            var child = System.Windows.Media.VisualTreeHelper.GetChild(parent, i);
            if (child is T t) return t;
            var result = FindDescendant<T>(child);
            if (result is not null) return result;
        }
        return null;
    }

    // =================================================================
    // [v3.0.0] Mica / Acrylic DWM
    // =================================================================
    private void OnSourceInitialized(object? sender, EventArgs e)
    {
        try
        {
            var helper = new WindowInteropHelper(this);
            IntPtr hwnd = helper.Handle;
            if (hwnd == IntPtr.Zero) return;

            _hwndSource = HwndSource.FromHwnd(hwnd);

            // 저장된 설정 반영
            ApplyBackdrop(_settings.WindowBackdrop);
            ApplyDarkModeToTitleBar(IsSystemDarkMode());
        }
        catch (Exception ex)
        {
            try { OptiCore.Services.Logging.LogService.Instance.Write(
                "[Mica] OnSourceInitialized 예외: " + ex.Message); } catch { /* 무시 */ }
        }

            // v3.1.0: 최대화 시 작업 표시줄 침범 방지
            OptiCore.UI.Win32.WindowMaximizeHelper.Attach(this);
    }

    /// <summary>
    /// 백드롭 종류를 적용한다. "None" / "Mica" / "Acrylic".
    /// </summary>
    internal void ApplyBackdrop(string kind)
    {
        try
        {
            if (_hwndSource is null)
            {
                var helper = new WindowInteropHelper(this);
                IntPtr hwnd0 = helper.Handle;
                if (hwnd0 != IntPtr.Zero) _hwndSource = HwndSource.FromHwnd(hwnd0);
            }
            if (_hwndSource is null) return;

            IntPtr hwnd = _hwndSource.Handle;

            if (!_isWin11OrGreater)
            {
                // Windows 10 이하: Mica 미지원, 기존 테마 배경 유지
                SetResourceReference(BackgroundProperty, "BgBrush");
                return;
            }

            int backdropValue;
            switch ((kind ?? "None").Trim())
            {
                case "Mica":    backdropValue = DWMSBT_MAINWINDOW_MICA; break;
                case "Acrylic": backdropValue = DWMSBT_TRANSIENTWINDOW_ACRYLIC; break;
                default:        backdropValue = DWMSBT_NONE; break;
            }

            int attr = DWMWA_SYSTEMBACKDROP_TYPE;
            int size = sizeof(int);
            int result = DwmSetWindowAttribute(hwnd, attr, ref backdropValue, size);

            // 백드롭이 활성화되면 배경을 투명에 가깝게 만들어 블러를 노출
            if (result == 0 && backdropValue != DWMSBT_NONE)
            {
                // 반투명 오버레이 (테마 색 + 낮은 알파)
                try
                {
                    var bgBrush = FindResource("BgBrush") as System.Windows.Media.Brush;
                    if (bgBrush is System.Windows.Media.SolidColorBrush solid)
                    {
                        Background = new System.Windows.Media.SolidColorBrush(
                            System.Windows.Media.Color.FromArgb(0xB0, solid.Color.R, solid.Color.G, solid.Color.B));
                    }
                    else if (bgBrush is System.Windows.Media.LinearGradientBrush grad)
                    {
                        var g2 = grad.Clone();
                        foreach (var stop in g2.GradientStops)
                        {
                            var c = stop.Color;
                            stop.Color = System.Windows.Media.Color.FromArgb(0xB0, c.R, c.G, c.B);
                        }
                        g2.Freeze();
                        Background = g2;
                    }
                }
                catch { /* 무시 */ }
            }
            else
            {
                SetResourceReference(BackgroundProperty, "BgBrush");
            }
        }
        catch (Exception ex)
        {
            try { OptiCore.Services.Logging.LogService.Instance.Write(
                "[Mica] ApplyBackdrop 예외: " + ex.Message); } catch { /* 무시 */ }
        }
    }

    /// <summary>타이틀바 다크 모드 적용 (Windows 10 1809+).</summary>
    private void ApplyDarkModeToTitleBar(bool dark)
    {
        try
        {
            if (_hwndSource is null) return;
            int value = dark ? 1 : 0;
            int attr = DWMWA_USE_IMMERSIVE_DARK_MODE;
            DwmSetWindowAttribute(_hwndSource.Handle, attr, ref value, sizeof(int));
        }
        catch { /* 무시 */ }
    }

    /// <summary>Windows 시스템이 다크 모드인지 판정한다.</summary>
    private static bool IsSystemDarkMode()
    {
        try
        {
            using var key = Microsoft.Win32.Registry.CurrentUser.OpenSubKey(
                @"Software\Microsoft\Windows\CurrentVersion\Themes\Personalize", false);
            if (key is null) return false;
            var val = key.GetValue("AppsUseLightTheme");
            if (val is int i) return i == 0;
            return false;
        }
        catch { return false; }
    }

    // =================================================================
    // [v3.0.0] 시스템 테마 감지 (다크/라이트 모드 동기화)
    // =================================================================
    private void SetupSystemThemeWatcher()
    {
        try
        {
            if (_systemEventsHooked) return;
            Microsoft.Win32.SystemEvents.UserPreferenceChanged += OnUserPreferenceChanged;
            _systemEventsHooked = true;
        }
        catch (Exception ex)
        {
            try { OptiCore.Services.Logging.LogService.Instance.Write(
                "[테마감지] SetupSystemThemeWatcher 예외: " + ex.Message); } catch { /* 무시 */ }
        }
    }

    private void OnUserPreferenceChanged(object sender, Microsoft.Win32.UserPreferenceChangedEventArgs e)
    {
        // 백그라운드 스레드에서 발생 → UI 스레드로 마샬링
        try
        {
            Dispatcher.InvokeAsync(() =>
            {
                try
                {
                    if (!_settings.SystemThemeSync) return;

                    bool dark = IsSystemDarkMode();
                    ApplyDarkModeToTitleBar(dark);

                    // 시스템 다크 → 퍼플(게임 테마)로, 라이트 → 화이트 테마로 자동 전환
                    string targetTheme = dark ? "purple" : "white";
                    if (!string.Equals(_settings.Theme, targetTheme, StringComparison.OrdinalIgnoreCase))
                    {
                        ApplyTheme(targetTheme);
                    }
                }
                catch (Exception ex)
                {
                    try { OptiCore.Services.Logging.LogService.Instance.Write(
                        "[테마감지] UserPreferenceChanged 예외: " + ex.Message); } catch { /* 무시 */ }
                }
            });
        }
        catch { /* 무시 */ }
    }

    /// <summary>설정 탭에서 백드롭/테마 동기화 변경 시 호출.</summary>
    internal void ApplyBackdropSetting(string kind)
    {
        try
        {
            _settings.WindowBackdrop = kind ?? "None";
            SaveSettings();
            ApplyBackdrop(_settings.WindowBackdrop);
        }
        catch { /* 무시 */ }
    }

    internal void SetSystemThemeSync(bool enabled)
    {
        try
        {
            _settings.SystemThemeSync = enabled;
            SaveSettings();
        }
        catch { /* 무시 */ }
    }

    // =================================================================
    // [v3.0.0] 플로팅 Undo 토스트
    // =================================================================
    /// <summary>
    /// 플로팅 토스트를 우측 하단에 표시한다. 5초 후 자동으로 사라진다.
    /// </summary>
    /// <param name="message">표시할 메시지</param>
    /// <param name="undoAction">Undo 버튼 클릭 시 실행할 액션 (null이면 버튼 숨김)</param>
    internal void ShowToast(string message, Action? undoAction = null)
    {
        try
        {
            if (ToastOverlay is null) return;

            _toastUndoAction = undoAction;
            ToastMessage.Text = message ?? string.Empty;

            if (ToastUndoButton is not null)
            {
                ToastUndoButton.Visibility = undoAction is not null
                    ? Visibility.Visible : Visibility.Collapsed;
            }
            if (ToastProgress is not null) ToastProgress.Value = 100;

            // 표시
            ToastOverlay.Visibility = Visibility.Visible;

            // FadeIn + SlideUp
            var fadeIn = new System.Windows.Media.Animation.DoubleAnimation(0.0, 1.0,
                TimeSpan.FromMilliseconds(220))
            {
                EasingFunction = new System.Windows.Media.Animation.CubicEase
                    { EasingMode = System.Windows.Media.Animation.EasingMode.EaseOut },
            };
            ToastOverlay.BeginAnimation(OpacityProperty, fadeIn);

            if (ToastTransform is not null)
            {
                var slideUp = new System.Windows.Media.Animation.DoubleAnimation(20.0, 0.0,
                    TimeSpan.FromMilliseconds(220))
                {
                    EasingFunction = new System.Windows.Media.Animation.CubicEase
                        { EasingMode = System.Windows.Media.Animation.EasingMode.EaseOut },
                };
                ToastTransform.BeginAnimation(System.Windows.Media.TranslateTransform.YProperty, slideUp);
            }

            // 카운트다운 타이머 재시작
            _toastTimer?.Stop();
            _toastRemainingMs = ToastTotalMs;
            _toastTimer = new System.Windows.Threading.DispatcherTimer
            {
                Interval = TimeSpan.FromMilliseconds(50),
            };
            _toastTimer.Tick += OnToastTick;
            _toastTimer.Start();
        }
        catch (Exception ex)
        {
            try { OptiCore.Services.Logging.LogService.Instance.Write(
                "[Toast] ShowToast 예외: " + ex.Message); } catch { /* 무시 */ }
        }
    }

    private void OnToastTick(object? sender, EventArgs e)
    {
        try
        {
            _toastRemainingMs -= 50;
            if (_toastRemainingMs < 0) _toastRemainingMs = 0;

            if (ToastProgress is not null)
            {
                ToastProgress.Value = _toastRemainingMs * 100.0 / ToastTotalMs;
            }

            if (_toastRemainingMs <= 0)
            {
                HideToast();
            }
        }
        catch { /* 무시 */ }
    }

    internal void HideToast()
    {
        try
        {
            _toastTimer?.Stop();
            _toastTimer = null;

            if (ToastOverlay is null) return;

            var fadeOut = new System.Windows.Media.Animation.DoubleAnimation(1.0, 0.0,
                TimeSpan.FromMilliseconds(200));
            fadeOut.Completed += (_, _) =>
            {
                try
                {
                    if (ToastOverlay is not null) ToastOverlay.Visibility = Visibility.Collapsed;
                }
                catch { /* 무시 */ }
            };
            ToastOverlay.BeginAnimation(OpacityProperty, fadeOut);
        }
        catch { /* 무시 */ }
    }

    private void OnToastUndoClick(object sender, RoutedEventArgs e)
    {
        try
        {
            var action = _toastUndoAction;
            _toastUndoAction = null;
            HideToast();

            if (action is not null)
            {
                try
                {
                    action();
                    AddHistoryEntry("[토스트] 사용자 실행 취소 (Undo)");
                }
                catch (Exception ex)
                {
                    try { OptiCore.Services.Logging.LogService.Instance.Write(
                        "[Toast] Undo 액션 예외: " + ex.Message); } catch { /* 무시 */ }
                }
            }
        }
        catch { /* 무시 */ }
    }

    // =================================================================
    // [v3.0.0] 수동 감시 재개
    // =================================================================
    /// <summary>
    /// 수동 일시정지 상태에서 감시를 재개한다. 상시 감시가 켜져 있으면
    /// 타이머를 재가동하고 즉시 1회 감시 틱을 실행한다.
    /// </summary>
    public void ResumeWatchManually()
    {
        try
        {
            _isWatchPausedManually = false;

            if (_alwaysWatchEnabled)
            {
                UpdateWatchInterval();
                if (_watchTimer?.IsEnabled != true) _watchTimer?.Start();

                // 즉시 1회 감시 틱 실행 (재개 후 지연 방지)
                try { OnWatchTick(); }
                catch (Exception ex) { try { OptiCore.Services.Logging.LogService.Instance.Write(
                    "[게임엔진] ResumeWatchManually.OnWatchTick 예외: " + ex.Message); } catch { /* 무시 */ } }
            }

            RefreshGameEngineStatus();
        }
        catch (Exception ex)
        {
            try { OptiCore.Services.Logging.LogService.Instance.Write(
                "[게임엔진] ResumeWatchManually 예외: " + ex.Message); } catch { /* 무시 */ }
        }
    }

    // =================================================================
    // [v3.0.0] 알림 팝업 호출 (SoundService 대체)
    // =================================================================
    public void ShowToastNotification(string title, string message, string iconKey)
    {
        try
        {
            if (!_settings.EnableNotificationToast) return;
            Dispatcher.InvokeAsync(() =>
            {
                try
                {
                    var toast = new Views.Overlays.NotificationToastWindow();
                    toast.SetContent(title, message, iconKey, _settings.ToastDurationSeconds);
                    toast.SetCornerPosition(_settings.PopupPosition);
                    toast.Show();
                }
                catch (Exception ex)
                {
                    try { OptiCore.Services.Logging.LogService.Instance.Write("[Toast] " + ex.Message); } catch { }
                }
            });
        }
        catch { }
    }

    // =================================================================
    // [v3.0.2] 시작 시 업데이트 확인 + 팝업 처리
    // =================================================================
    private async System.Threading.Tasks.Task CheckForUpdateAtStartupAsync()
    
{
        if (_isAutostartMode) return;
        if (!_settings.AutoCheckUpdate) return;
        try
        
{
            var (ok, info, _) = await _updateService.CheckLatestReleaseAsync();
            if (!ok || info is null) return;
            if (!UpdateService.IsNewerVersion(info.Version, GlobalConstants.AppVersion)) return;
            if (string.Equals(_settings.SkippedUpdateVersion, info.Version, StringComparison.OrdinalIgnoreCase)) return;
            await Dispatcher.InvokeAsync(() =>
            
{
                try
                
{
                    var dlg = new Views.Dialogs.UpdatePromptDialog(info, GlobalConstants.AppVersion) 
{
 Owner = this 
}
;
                    dlg.ShowDialog();
                    if (dlg.Choice == Views.Dialogs.UpdatePromptChoice.UpdateNow)
                    
{
                        _ = PerformUpdateFromDialogAsync(info);
                    
}
                    else if (dlg.RememberSkip)
                    
{
                        _settings.SkippedUpdateVersion = info.Version;
                        SaveSettings();
                    
}
                
}
                catch { }
            
}
);
        
}
        catch { }
    
}

    internal async System.Threading.Tasks.Task PerformUpdateFromDialogAsync(ReleaseInfo info)
    
{
        try
        
{
            string? assetUrl = UpdateService.PickUpdateAsset(info.Assets);
            if (string.IsNullOrEmpty(assetUrl))
            
{
                OptiCoreDialog.ShowInfo(this, "새 버전 발견", "새 버전(v" + info.Version + ")이 있지만 자동으로 받을 파일을 찾지 못했습니다.\\n" +
                    "GitHub 릴리스 페이지에서 직접 확인해주세요:\\n" + info.HtmlUrl);
                return;
            
}
            var (dlOk, newPath, dlMsg) = await _updateService.DownloadNewVersionAsync(assetUrl);
            if (!dlOk || string.IsNullOrEmpty(newPath))
            
{
                OptiCoreDialog.ShowInfo(this, "다운로드 실패", dlMsg);
                return;
            
}
            string targetPath = UpdateService.GetRunningProgramPath();
            int pid = Environment.ProcessId;
            bool launched = UpdateService.LaunchUpdaterAndExit(newPath, targetPath, pid);
            if (!launched)
            
{
                OptiCoreDialog.ShowInfo(this, "업데이트 실패", "업데이트 헬퍼를 실행하지 못했습니다. GitHub 릴리스 페이지에서 직접 다운로드해주세요:\\n" + info.HtmlUrl);
                return;
            
}
            try 
{
 OptiCore.Services.Logging.LogService.Instance.Write("[업데이트] 헬퍼 실행 완료. 종료 진입"); 
}
 catch 
{
 
}
            Application.Current.Shutdown(0);
        
}
        catch (Exception ex)
        
{
            OptiCoreDialog.ShowInfo(this, "오류", "업데이트 중 오류: " + ex.Message);
        
}
    
}

    // =================================================================
    // [v3.0.4] 탭 연동형 동적 도움말
    // =================================================================
    private void OnMainTabChanged(object sender, System.Windows.Controls.SelectionChangedEventArgs e)
    {
        try { UpdateTabHelpCard(MainTabControl.SelectedIndex); } catch { }
    }

    private void UpdateTabHelpCard(int index)
    {
        try
        {
            if (TabHelpText is null) return;
            string text = index switch
            {
                0 => "실시간 CPU·RAM·가상 메모리 점유율을 모니터링하고 원클릭으로 메모리 및 대기 캐시를 즉시 최적화합니다.",
                1 => "등록된 게임이 켜지면 1ms 타이머, 전원 플랜, 디스크 I/O 조절, 알림 차단 등 최적화가 자동으로 적용됩니다.",
                2 => "시스템에 구동 중인 프로세스의 안전 등급을 확인하고, 정리 대상과 보호 목록을 관리합니다.",
                3 => "불필요한 Windows 기본 앱, 백그라운드 추적(텔레메트리), 임시 캐시 및 시작 프로그램을 정리합니다.",
                4 => "SFC/DISM 무결성 검사, 드라이버 잔여 파일 정리 및 시스템 응답성 튜닝을 실행합니다.",
                5 => "알림 팝업 위치 및 시간, 부팅 시 자동 실행, RAM 자동 정리 임계치 및 단축키를 설정합니다.",
                _ => "탭을 선택하면 해당 기능의 안내가 표시됩니다.",
            };
            TabHelpText.Text = text;
        }
        catch { }
    }

    // =================================================================
    // [v3.0.4] 신규 게임 등록 제안
    // =================================================================
    private async System.Threading.Tasks.Task PromptRegisterNewGameAsync(DetectedGame dg)
    {
        try
        {
            // v3.1.0: 프리셋 DB 조회
            var preset = GamePresetDatabase.TryGet(dg.ExeName);
            string message;
            if (preset is not null)
            {
                message = dg.DisplayName + "이(가) 실행되었습니다." + Environment.NewLine + Environment.NewLine +
                    "인기 게임 맞춤 최적화 프리셋이 자동으로 적용됩니다." + Environment.NewLine +
                    "게임 부스트 프로필에 등록하시겠습니까?";
            }
            else
            {
                message = dg.DisplayName + "이(가) 실행되었습니다. 게임 부스트 프로필에 등록하고 최적화를 적용하시겠습니까?";
            }

            var result = await Dispatcher.InvokeAsync(() =>
            {
                try
                {
                    return OptiCoreDialog.ShowConfirm(this,
                        "새로운 게임 감지",
                        message);
                }
                catch { return System.Windows.MessageBoxResult.No; }
            });

            if (result != System.Windows.MessageBoxResult.Yes) return;

            GameProfile profile;
            if (preset is not null)
            {
                // 프리셋 DB 프로필 복사 (원본 오염 방지)
                var src = preset.Profile;
                profile = new GameProfile
                {
                    ExeName = dg.ExeName,
                    DisplayName = dg.DisplayName,
                    Enabled = true,
                    HighPerformancePower = src.HighPerformancePower,
                    Timer1Ms = src.Timer1Ms,
                    ThrottleBackgroundIo = src.ThrottleBackgroundIo,
                    BlockWindowsNotifications = src.BlockWindowsNotifications,
                    PcoreAffinity = src.PcoreAffinity,
                    AutoRamReclaimOnExit = src.AutoRamReclaimOnExit,
                    EnableQos = src.EnableQos,
                };
                AddHistoryEntry("[게임감지] 프리셋 적용: " + dg.ExeName);
            }
            else
            {
                profile = new GameProfile
                {
                    ExeName = dg.ExeName,
                    DisplayName = dg.DisplayName,
                    Enabled = true,
                    HighPerformancePower = true,
                    Timer1Ms = true,
                    ThrottleBackgroundIo = true,
                    BlockWindowsNotifications = true,
                    AutoRamReclaimOnExit = true,
                };
            }

            await _profileManager.AddAsync(profile);
            AddHistoryEntry("[게임감지] 신규 프로필 등록: " + dg.ExeName);
        }
        catch { }
    }

    // =================================================================
    // [v3.1.0] 커스텀 타이틀바 핸들러
    // =================================================================
    private void OnMinimizeClick(object sender, RoutedEventArgs e)
    {
        try { WindowState = WindowState.Minimized; } catch { }
    }

    private void OnMaximizeRestoreClick(object sender, RoutedEventArgs e)
    {
        try
        {
            WindowState = WindowState == WindowState.Maximized
                ? WindowState.Normal
                : WindowState.Maximized;
        }
        catch { }
    }

    private void OnCloseClick(object sender, RoutedEventArgs e)
    {
        try { Close(); } catch { }
    }

    private void OnWindowStateChanged(object? sender, EventArgs e)
    {
        UpdateMaximizeIcon();
    }

    private void UpdateMaximizeIcon()
    {
        try
        {
            if (MaximizeIcon is null || RestoreIcon is null) return;
            bool isMax = WindowState == WindowState.Maximized;
            MaximizeIcon.Visibility = isMax ? Visibility.Collapsed : Visibility.Visible;
            RestoreIcon.Visibility = isMax ? Visibility.Visible : Visibility.Collapsed;
        }
        catch { }
    }

    // =================================================================
    // [v3.1.0] 커스텀 타이틀바 수동 드래그
    // =================================================================
    private void OnTitleBarMouseDown(object sender, System.Windows.Input.MouseButtonEventArgs e)
    {
        try
        {
            if (e.ClickCount == 2)
            {
                OnMaximizeRestoreClick(sender, e);
                return;
            }
            if (e.ButtonState != System.Windows.Input.MouseButtonState.Pressed) return;

            // v3.1.0: Chrome-style tear-off
            if (WindowState == WindowState.Maximized)
            {
                var posInWindow = e.GetPosition(this);
                var screenPt = PointToScreen(posInWindow);
                double relX = ActualWidth > 0 ? posInWindow.X / ActualWidth : 0.5;
                relX = Math.Clamp(relX, 0.0, 1.0);

                WindowState = WindowState.Normal;
                UpdateLayout();

                double newLeft = screenPt.X - (ActualWidth * relX);
                double newTop = screenPt.Y - 18.0;

                // 화면 경계 보정
                double maxLeft = SystemParameters.WorkArea.Right - ActualWidth;
                double maxTop = SystemParameters.WorkArea.Bottom - 40;
                if (newLeft < SystemParameters.WorkArea.Left) newLeft = SystemParameters.WorkArea.Left;
                if (newLeft > maxLeft) newLeft = maxLeft;
                if (newTop < SystemParameters.WorkArea.Top) newTop = SystemParameters.WorkArea.Top;
                if (newTop > maxTop) newTop = maxTop;

                Left = newLeft;
                Top = newTop;
            }
            DragMove();
        }
        catch { }
    }

    // =================================================================
    // [v3.1.0] Mica 백드롭 재적용 (트레이 복귀)
    // =================================================================
    private void OnWindowVisibleChanged(object? sender, System.Windows.DependencyPropertyChangedEventArgs e)
    {
        try
        {
            if (IsVisible)
            {
                Dispatcher.InvokeAsync(() =>
                {
                    try { ApplyBackdrop(_settings.WindowBackdrop); } catch { }
                    try { ApplyDarkModeToTitleBar(IsSystemDarkMode()); } catch { }
                    try
                    {
                        var hwnd = new System.Windows.Interop.WindowInteropHelper(this).Handle;
                        if (hwnd != IntPtr.Zero)
                        {
                            // DWM 재구성 강제 (검은 화면 방지)
                            SetWindowPos(hwnd, IntPtr.Zero, 0, 0, 0, 0,
                                SWP_NOMOVE | SWP_NOSIZE | SWP_NOZORDER | SWP_NOACTIVATE | SWP_FRAMECHANGED);
                            InvalidateVisual();
                            UpdateLayout();
                        }
                    }
                    catch { }
                }, System.Windows.Threading.DispatcherPriority.Render);
            }
        }
        catch { }
    }

    [System.Runtime.InteropServices.DllImport("user32.dll")]
    private static extern bool SetWindowPos(IntPtr hWnd, IntPtr hWndInsertAfter, int X, int Y, int cx, int cy, uint uFlags);

    private const uint SWP_NOMOVE = 0x0002;
    private const uint SWP_NOSIZE = 0x0001;
    private const uint SWP_NOZORDER = 0x0004;
    private const uint SWP_NOACTIVATE = 0x0010;
    private const uint SWP_FRAMECHANGED = 0x0020;

    private void OnWindowActivated(object? sender, EventArgs e)
    {
        try
        {
            if (_settings.WindowBackdrop != "None")
            {
                Dispatcher.InvokeAsync(() =>
                {
                    try { ApplyBackdrop(_settings.WindowBackdrop); } catch { }
                }, System.Windows.Threading.DispatcherPriority.Background);
            }
            UpdateMaximizeIcon();
        }
        catch { }
    }

    // =================================================================
    // [v3.1.0] 타이틀바 OptiCore 아이콘 동적 로드
    // =================================================================
    private void LoadTitleBarIcon()
    {
        try
        {
            if (TitleBarIcon is null) return;

            System.Windows.Media.Imaging.BitmapImage? bmp = null;

            // 1순위: WPF pack URI
            try
            {
                var uri = new Uri("pack://application:,,,/Resources/OptiCore_icon_v2.ico", UriKind.Absolute);
                var info = System.Windows.Application.GetResourceStream(uri);
                if (info is not null && info.Stream is not null)
                {
                    bmp = new System.Windows.Media.Imaging.BitmapImage();
                    bmp.BeginInit();
                    bmp.StreamSource = info.Stream;
                    bmp.CacheOption = System.Windows.Media.Imaging.BitmapCacheOption.OnLoad;
                    bmp.DecodePixelWidth = 32;
                    bmp.EndInit();
                    bmp.Freeze();
                }
            }
            catch { bmp = null; }

            // 2순위: 파일 시스템
            if (bmp is null)
            {
                try
                {
                    string baseDir = AppContext.BaseDirectory;
                    string path = System.IO.Path.Combine(baseDir, "Resources", "OptiCore_icon_v2.ico");
                    if (System.IO.File.Exists(path))
                    {
                        bmp = new System.Windows.Media.Imaging.BitmapImage();
                        bmp.BeginInit();
                        bmp.UriSource = new Uri(path, UriKind.Absolute);
                        bmp.CacheOption = System.Windows.Media.Imaging.BitmapCacheOption.OnLoad;
                        bmp.DecodePixelWidth = 32;
                        bmp.EndInit();
                        bmp.Freeze();
                    }
                }
                catch { bmp = null; }
            }

            if (bmp is null) return;

            var img = new System.Windows.Controls.Image
            {
                Source = bmp,
                Width = 16,
                Height = 16,
                Stretch = System.Windows.Media.Stretch.Uniform,
                HorizontalAlignment = System.Windows.HorizontalAlignment.Center,
                VerticalAlignment = System.Windows.VerticalAlignment.Center,
            };
            System.Windows.Media.RenderOptions.SetBitmapScalingMode(img, System.Windows.Media.BitmapScalingMode.HighQuality);

            TitleBarIcon.Children.Add(img);
        }
        catch { }
    }

    // =================================================================
    // [v3.1.0] 트레이 복원 (WPF 레벨)
    // =================================================================
    private void RestoreFromTray()
    {
        try
        {
            ShowInTaskbar = true;
            if (!IsVisible) Show();
            if (WindowState == WindowState.Minimized)
                WindowState = WindowState.Normal;
            Activate();
            UpdateLayout();

            // Mica 백드롭 재적용 (검은 화면 방지)
            try { ApplyBackdrop(_settings.WindowBackdrop); } catch { }
            try { ApplyDarkModeToTitleBar(IsSystemDarkMode()); } catch { }

            // DWM 재구성 강제
            try
            {
                var hwnd = new System.Windows.Interop.WindowInteropHelper(this).Handle;
                if (hwnd != IntPtr.Zero)
                {
                    SetWindowPos(hwnd, IntPtr.Zero, 0, 0, 0, 0,
                        SWP_NOMOVE | SWP_NOSIZE | SWP_NOZORDER | SWP_NOACTIVATE | SWP_FRAMECHANGED);
                }
            }
            catch { }

            InvalidateVisual();
            UpdateLayout();
        }
        catch { }
    }
}
