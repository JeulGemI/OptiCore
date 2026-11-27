using System.Diagnostics;
using OptiCore.Core;
using OptiCore.Models.Constants;
using OptiCore.Models.DTOs;
using OptiCore.Models.Settings;

namespace OptiCore.Services.Game;

/// <summary>폴링 1회 결과. 종료 감지 후 그레이스 대기 중이면 <see cref="PendingExit"/>가 true.</summary>
public sealed record GameBoostPollResult
{
    public bool PendingExit { get; init; }
    public GameBoostStopResult? StopResult { get; init; }
}

/// <summary>세션 종료 결과.</summary>
public sealed record GameBoostStopResult
{
    public bool Active { get; init; }
    public string GameName { get; init; } = string.Empty;
    public bool GameExited { get; init; }
    public int Resumed { get; init; }
    public DeepCleanReport? DeepClean { get; init; }
    public List<string> Notes { get; init; } = new();
}

/// <summary>
/// 게임 한 판(Watcher 감시 시작 ~ Disengage 완료)의 수명을 관리하는 객체.
/// v2.2.1 features/game_booster.GameBoostSession 1:1 이식.
/// </summary>
/// <remarks>
/// <para>
/// [P1 결정 — 3중 안전망 + IAsyncDisposable]
/// 정상 수명주기는 <see cref="DisposeAsync"/>로 우아하게 해제하고, 예기치 못한 종료/충돌에
/// 대비해 <c>AppDomain.ProcessExit</c> + <c>AppDomain.UnhandledException</c> 두 훅에서
/// 타이머 복구·전원 플랜 원복·동결 프로세스 해동을 트리거한다. 세 번째 훅(WPF Application.Exit)은
/// UI 계층이 <see cref="DisposeAsync"/>를 명시 호출하는 방식으로 처리한다
/// (이 프로젝트는 WPF를 참조하지 않으므로 직접 훅을 걸 수 없다).
/// </para>
/// <para>
/// [전역 정적 필드] <c>GlobalFrozen</c>, <c>GlobalOriginalPowerScheme</c>은 여러 세션이
/// 이론적으로 공존할 때에도 안전하도록 lock으로 보호한다. 실제로는 단일 인스턴스 뮤텍스가
/// 다중 실행을 막으므로 경합은 거의 발생하지 않는다.
/// </para>
/// <para>
/// [그레이스 피리어드] 1.5초 그레이스는 poll_interval_sec(최소 5초)의 다음 poll 시점에
/// 자연히 지나가므로 time.sleep/blocking 없이 구현된다.
/// </para>
/// </remarks>
public sealed class GameBoostSession : IAsyncDisposable
{
    // =================================================================
    // 절대 동결하면 안 되는 프로세스 (v2.2.1 NEVER_SUSPEND 그대로)
    // =================================================================
    private static readonly HashSet<string> NeverSuspend = new(StringComparer.OrdinalIgnoreCase)
    {
        // 안티치트
        "easyanticheat.exe", "easyanticheat_eos.exe", "eac_launcher.exe",
        "beservice.exe", "bedaisy.sys", "battleye.exe",
        "vgc.exe", "vgtray.exe", "vanguard.exe",
        "gamemon.des", "gamemon64.des", "npggnt.des",
        "xhunter1.sys", "xigncode.exe",
        "faceitservice.exe", "faceitclient.exe",
        // 오디오
        "audiodg.exe", "rtkngui64.exe", "ravcpl64.exe", "nahimicservice.exe",
        "voicemeeter.exe", "equalizerapo.exe",
        // 그래픽 드라이버 / 오버레이
        "nvcontainer.exe", "nvdisplay.container.exe", "nvidia share.exe",
        "nvsphelper64.exe", "radeonsoftware.exe", "amddvr.exe", "atieclxx.exe",
        "igfxem.exe", "igfxext.exe", "igfxhk.exe",
        // 입력 / 주변기기
        "gamebarpresencewriter.exe", "logioverlay.exe", "lghub.exe",
        "icue.exe", "synapse3.exe", "razer synapse service.exe",
        // 보안
        "msmpeng.exe", "nissrv.exe", "securityhealthservice.exe",
        // 개발/실행 환경
        "opticore.exe", "opticore.py", "python.exe", "pythonw.exe",
    };

    // =================================================================
    // 전역 안전망 (프로세스 전역)
    // =================================================================
    private static readonly object GlobalSyncRoot = new();
    private static readonly List<FrozenProcess> GlobalFrozen = new();
    private static string? GlobalOriginalPowerScheme;
    private static bool _emergencyHookInstalled;

    private static void EnsureEmergencyHook()
    {
        if (_emergencyHookInstalled) return;
        lock (GlobalSyncRoot)
        {
            if (_emergencyHookInstalled) return;
            AppDomain.CurrentDomain.ProcessExit += (_, _) => EmergencyThawAll();
            AppDomain.CurrentDomain.UnhandledException += (_, _) => EmergencyThawAll();
            _emergencyHookInstalled = true;
        }
    }

    /// <summary>최후의 안전망: 남아 있는 동결/전원 변경을 전부 되돌린다.</summary>
    private static void EmergencyThawAll()
    {
        FrozenProcess[] frozenSnapshot;
        string? originalScheme;
        lock (GlobalSyncRoot)
        {
            frozenSnapshot = GlobalFrozen.ToArray();
            GlobalFrozen.Clear();
            originalScheme = GlobalOriginalPowerScheme;
            GlobalOriginalPowerScheme = null;
        }

        foreach (var item in frozenSnapshot)
        {
            try { ProcessSuspender.Resume(item.Pid); } catch { /* 무시 */ }
        }

        if (!string.IsNullOrEmpty(originalScheme))
        {
            try { PowerScheme.SetActiveScheme(originalScheme); } catch { /* 무시 */ }
        }
    }

    // =================================================================
    // 인스턴스 상태
    // =================================================================
    private readonly GameBoostOptions _options;
    private readonly object _syncRoot = new();

    private GameBoostState _state = new();
    private GameProfile _profile = new();
    private TimerResolution? _timer;
    private MmcssTask? _mmcss;
    private DateTime? _exitDetectedAt;
    private readonly BackgroundIoThrottler _ioThrottler = new();
    private readonly NotificationBlocker _notificationBlocker = new();

    private bool _disposed;

    private const double GracePeriodSeconds = 1.5;

    public GameBoostSession(GameBoostOptions? options = null)
    {
        _options = options ?? new GameBoostOptions();
        EnsureEmergencyHook();
    }

    /// <summary>현재 세션 상태(참조). UI가 진행 상황을 조회한다.</summary>
    public GameBoostState State
    {
        get { lock (_syncRoot) return _state; }
    }

    /// <summary>감시 대상 프로필.</summary>
    public GameProfile Profile
    {
        get { lock (_syncRoot) return _profile; }
    }

    // =================================================================
    // Engage (시작)
    // =================================================================
    public GameBoostState Start(int pid, string name, GameProfile? profile = null)
    {
        _profile = profile ?? new GameProfile { ExeName = name, DisplayName = name };
        _state = new GameBoostState
        {
            Active = true,
            Pid = pid,
            Name = name,
            ProfileName = string.IsNullOrEmpty(_profile.DisplayName) ? name : _profile.DisplayName,
            StartedAt = DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss"),
        };
        _exitDetectedAt = null;
        var notes = _state.Notes;
        var opt = _options;
        var prof = _profile;

        // ---- 1) 고성능 전원 플랜 ----
        if (prof.HighPerformancePower)
        {
            string? originalGuid = PowerScheme.GetActiveSchemeGuid();
            if (!string.IsNullOrEmpty(originalGuid) &&
                !string.Equals(originalGuid, GlobalConstants.HighPerformancePowerGuid, StringComparison.OrdinalIgnoreCase))
            {
                var (ok, msg) = PowerScheme.SetActiveScheme(GlobalConstants.HighPerformancePowerGuid);
                if (ok)
                {
                    _state.PowerSchemeApplied = true;
                    _state.OriginalPowerSchemeGuid = originalGuid;
                    lock (GlobalSyncRoot) GlobalOriginalPowerScheme = originalGuid;
                }
                notes.Add("전원 플랜: " + msg);
            }
            else if (!string.IsNullOrEmpty(originalGuid))
            {
                notes.Add("전원 플랜: 이미 고성능 플랜입니다.");
            }
        }

        // ---- 2) 우선순위 안정화 (Above Normal 이하) ----
        if (opt.StabilizePriority)
        {
            var (ok, msg) = StabilizePriority(pid, opt.AllowAboveNormal);
            notes.Add("우선순위: " + msg);
        }

        // ---- 3) P-Core 바인딩 ----
        if (prof.PcoreAffinity)
        {
            var (ok, msg, original) = BindToPerformanceCores(pid);
            _state.PcoreApplied = ok && original.Count > 0;
            _state.OriginalAffinity = original;
            notes.Add("P-Core: " + msg);
        }

        // ---- 4) 백그라운드 I/O 억제 (v3.0.4) ----
        if (prof.ThrottleBackgroundIo)
        {
            var targets = opt.EffectiveBackgroundApps;
            var (ioCount, ioNotes) = _ioThrottler.Begin(targets, new HashSet<int> { pid });
            if (ioCount > 0) notes.Add("I/O 억제: " + ioCount + "개 프로세스");
            notes.AddRange(ioNotes.Take(5));
        }

        // ---- 4-1) Windows 알림 차단 (v3.0.4) ----
        if (prof.BlockWindowsNotifications)
        {
            if (_notificationBlocker.Begin())
            {
                notes.Add("윈도우 알림 차단 적용");
            }
        }

        // ---- 5) 1ms 타이머 ----
        if (prof.Timer1Ms)
        {
            _timer = new TimerResolution(1);
            if (_timer.Begin())
            {
                _state.TimerApplied = true;
                notes.Add("1ms 고해상도 타이머 적용");
            }
        }

        // ---- 6) MMCSS 등록 ----
        if (opt.MmcssGames)
        {
            _mmcss = new MmcssTask("Games");
            if (_mmcss.Begin())
            {
                _state.MmcssApplied = true;
                notes.Add("MMCSS 'Games' 등록 (감시 스레드)");
            }
        }

        return _state;
    }

    // =================================================================
    // Watch (감시)
    // =================================================================
    public bool IsGameRunning()
    {
        int? pid;
        string name;
        lock (_syncRoot)
        {
            if (!_state.Active || _state.Pid is null) return false;
            pid = _state.Pid;
            name = _state.Name;
        }

        try
        {
            using var proc = Process.GetProcessById(pid.Value);
            string procName = proc.ProcessName;
            string procNameWithExe = procName.EndsWith(".exe", StringComparison.OrdinalIgnoreCase)
                ? procName : procName + ".exe";
            if (!string.Equals(procNameWithExe, name, StringComparison.OrdinalIgnoreCase))
            {
                return false; // PID 재사용 — 다른 프로그램이다
            }
            return !proc.HasExited;
        }
        catch (ArgumentException)
        {
            return false; // 프로세스 없음
        }
        catch
        {
            return false;
        }
    }

    /// <summary>
    /// 감시 주기마다 호출. 게임이 살아 있으면 null, 종료 감지 후 그레이스 대기 중이면
    /// <see cref="GameBoostPollResult.PendingExit"/>=true, 그레이스 만료 시 Stop 결과를 담아 반환한다.
    /// </summary>
    public GameBoostPollResult? Poll(IReadOnlyCollection<string>? taggedAlwaysClean = null)
    {
        lock (_syncRoot)
        {
            if (!_state.Active) return null;
        }

        if (IsGameRunning())
        {
            _exitDetectedAt = null;
            lock (_syncRoot) _state.Exiting = false;
            return null;
        }

        // ---- 여기부터는 프로세스가 더 이상 보이지 않음 ----
        if (_exitDetectedAt is null)
        {
            _exitDetectedAt = DateTime.Now;
            lock (_syncRoot) _state.Exiting = true;
            return new GameBoostPollResult { PendingExit = true };
        }

        double elapsed = (DateTime.Now - _exitDetectedAt.Value).TotalSeconds;
        if (elapsed < GracePeriodSeconds)
        {
            return new GameBoostPollResult { PendingExit = true };
        }

        var stopResult = StopInternal(gameExited: true, taggedAlwaysClean: taggedAlwaysClean);
        return new GameBoostPollResult { StopResult = stopResult };
    }

    // =================================================================
    // Disengage (종료 / 원복)
    // =================================================================
    public GameBoostStopResult Stop(bool gameExited = false, IReadOnlyCollection<string>? taggedAlwaysClean = null)
    {
        return StopInternal(gameExited, taggedAlwaysClean);
    }

    private GameBoostStopResult StopInternal(bool gameExited, IReadOnlyCollection<string>? taggedAlwaysClean)
    {
        lock (_syncRoot)
        {
            if (!_state.Active)
            {
                return new GameBoostStopResult { Active = false, Notes = new List<string>() };
            }
        }

        var notes = new List<string>();
        int? pid = _state.Pid;
        string name = _state.Name;
        DeepCleanReport? deepClean = null;

        // ---- 2) 커널 대기 메모리 플러시 + 딥 클린 (게임 종료 + 옵션) ----
        if (gameExited && _profile.AutoRamReclaimOnExit)
        {
            deepClean = RunDeepCleanPipeline(taggedAlwaysClean);
            notes.Add("딥 클린: 약 " + deepClean.RamFreedMb + "MB 확보");
        }

        // ---- 3) I/O 억제 해제 + 알림 차단 해제 (v3.0.4) ----
        int resumed = _ioThrottler.End();
        if (resumed > 0) notes.Add("I/O 우선순위 원복: " + resumed + "개");
        if (_notificationBlocker.IsActive)
        {
            if (_notificationBlocker.End()) notes.Add("윈도우 알림 차단 해제");
        }

        // ---- affinity 원복 (게임이 아직 살아있는 수동 중지) ----
        if (_state.PcoreApplied && pid.HasValue && !gameExited)
        {
            var (_, msg) = RestoreAffinity(pid.Value, _state.OriginalAffinity);
            notes.Add("affinity: " + msg);
        }
        _state.PcoreApplied = false;
        _state.OriginalAffinity = new List<int>();

        // ---- 우선순위 원복 ----
        if (pid.HasValue && !gameExited && _options.StabilizePriority)
        {
            try
            {
                using var p = Process.GetProcessById(pid.Value);
                p.PriorityClass = ProcessPriorityClass.Normal;
            }
            catch { /* 무시 */ }
        }

        // ---- 4) 타이머 / MMCSS / 전원 플랜 원복 ----
        if (_timer is not null)
        {
            _timer.End();
            _timer.Dispose();
            _timer = null;
        }
        _state.TimerApplied = false;

        if (_mmcss is not null)
        {
            _mmcss.End();
            _mmcss.Dispose();
            _mmcss = null;
        }
        _state.MmcssApplied = false;

        if (_state.PowerSchemeApplied && !string.IsNullOrEmpty(_state.OriginalPowerSchemeGuid))
        {
            var (_, msg) = PowerScheme.SetActiveScheme(_state.OriginalPowerSchemeGuid);
            notes.Add("전원 플랜 복원: " + msg);
            lock (GlobalSyncRoot) GlobalOriginalPowerScheme = null;
        }
        _state.PowerSchemeApplied = false;
        _state.OriginalPowerSchemeGuid = string.Empty;

        _state.Active = false;
        _state.Exiting = false;
        _state.Pid = null;
        _exitDetectedAt = null;

        return new GameBoostStopResult
        {
            Active = false,
            GameName = name,
            GameExited = gameExited,
            Resumed = resumed,
            DeepClean = deepClean,
            Notes = notes,
        };
    }

    /// <inheritdoc/>
    public ValueTask DisposeAsync()
    {
        if (_disposed) return ValueTask.CompletedTask;
        _disposed = true;

        try { StopInternal(gameExited: false, taggedAlwaysClean: null); }
        catch { /* 무시 */ }

        return ValueTask.CompletedTask;
    }

    // =================================================================
    // 헬퍼 — 우선순위 / P-Core / 동결 / 해동
    // =================================================================
    private static (bool Ok, string Message) StabilizePriority(int pid, bool allowAboveNormal)
    {
        try
        {
            using var proc = Process.GetProcessById(pid);
            var target = allowAboveNormal ? ProcessPriorityClass.AboveNormal : ProcessPriorityClass.Normal;
            if (proc.PriorityClass == target)
            {
                return (true, "이미 안정적인 우선순위입니다.");
            }
            proc.PriorityClass = target;
            string label = allowAboveNormal ? "Above Normal" : "Normal";
            return (true, "우선순위를 " + label + " 로 안정화했습니다.");
        }
        catch (ArgumentException)
        {
            return (false, "프로세스를 찾을 수 없습니다.");
        }
        catch (global::System.ComponentModel.Win32Exception)
        {
            return (false, "권한이 부족합니다 (관리자 권한으로 실행해보세요).");
        }
        catch (Exception ex)
        {
            return (false, ex.Message);
        }
    }

    private static (bool Ok, string Message, List<int> OriginalAffinity) BindToPerformanceCores(int pid)
    {
        if (!CpuTopology.IsHybridCpu())
        {
            return (false, "하이브리드 CPU가 아니므로 P-Core 바인딩을 건너뜁니다.", new List<int>());
        }
        var pCores = CpuTopology.GetPerformanceCoreIds();
        if (pCores.Count == 0)
        {
            return (false, "P-Core 목록을 확인할 수 없습니다.", new List<int>());
        }
        try
        {
            using var proc = Process.GetProcessById(pid);
            var originalMask = (long)proc.ProcessorAffinity;
            var original = MaskToList(originalMask);
            var targetMask = ListToMask(pCores);
            if (originalMask == targetMask)
            {
                return (true, "이미 P-Core 에만 바인딩되어 있습니다.", original);
            }
            proc.ProcessorAffinity = (IntPtr)targetMask;
            return (true, "P-Core " + pCores.Count + "개에 바인딩했습니다: [" + string.Join(", ", pCores) + "]", original);
        }
        catch (ArgumentException)
        {
            return (false, "프로세스를 찾을 수 없습니다.", new List<int>());
        }
        catch (global::System.ComponentModel.Win32Exception)
        {
            return (false, "권한이 부족합니다.", new List<int>());
        }
        catch (Exception ex)
        {
            return (false, "P-Core 바인딩 실패: " + ex.Message, new List<int>());
        }
    }

    private static (bool Ok, string Message) RestoreAffinity(int pid, IReadOnlyList<int> original)
    {
        if (original.Count == 0) return (true, "되돌릴 affinity 기록이 없습니다.");
        try
        {
            using var proc = Process.GetProcessById(pid);
            proc.ProcessorAffinity = (IntPtr)ListToMask(original);
            return (true, "CPU affinity 를 원래대로 복구했습니다.");
        }
        catch (ArgumentException)
        {
            return (true, "프로세스가 이미 종료되어 복구가 필요 없습니다.");
        }
        catch (Exception ex)
        {
            return (false, ex.Message);
        }
    }

    private static List<int> MaskToList(long mask)
    {
        var list = new List<int>();
        for (int i = 0; i < 64; i++)
        {
            if ((mask & (1L << i)) != 0) list.Add(i);
        }
        return list;
    }

    private static long ListToMask(IReadOnlyList<int> cpus)
    {
        long mask = 0;
        foreach (var c in cpus)
        {
            if (c >= 0 && c < 64) mask |= 1L << c;
        }
        return mask;
    }

    private static (List<FrozenProcess> Frozen, List<string> Notes) FreezeBackgroundApps(
        IReadOnlyList<string> targetNames, HashSet<int> protectPids)
    {
        var wanted = new HashSet<string>(
            targetNames.Where(n => !string.IsNullOrEmpty(n)),
            StringComparer.OrdinalIgnoreCase);
        if (wanted.Count == 0)
        {
            return (new List<FrozenProcess>(), new List<string> { "동결 대상으로 지정된 앱이 없습니다." });
        }

        var frozen = new List<FrozenProcess>();
        var notes = new List<string>();
        int myPid = Environment.ProcessId;

        foreach (var proc in Process.GetProcesses())
        {
            try
            {
                string name = proc.ProcessName;
                if (string.IsNullOrEmpty(name)) continue;
                string nameWithExe = name.EndsWith(".exe", StringComparison.OrdinalIgnoreCase)
                    ? name : name + ".exe";

                if (!wanted.Contains(nameWithExe)) continue;
                if (!IsFreezable(nameWithExe, proc.Id, protectPids, myPid))
                {
                    notes.Add(nameWithExe + ": 보호 대상이라 건너뜀");
                    continue;
                }

                var (ok, msg) = ProcessSuspender.Suspend(proc.Id);
                if (ok)
                {
                    var item = new FrozenProcess { Pid = proc.Id, Name = nameWithExe };
                    frozen.Add(item);
                    lock (GlobalSyncRoot) GlobalFrozen.Add(item);
                }
                else
                {
                    notes.Add(nameWithExe + "(PID " + proc.Id + "): " + msg);
                }
            }
            catch
            {
                // 권한/종료 프로세스는 조용히 건너뛴다
            }
            finally
            {
                proc.Dispose();
            }
        }
        return (frozen, notes);
    }

    private static bool IsFreezable(string name, int pid, HashSet<int> protectPids, int myPid)
    {
        if (string.IsNullOrEmpty(name)) return false;
        if (pid == myPid) return false;
        if (protectPids.Contains(pid)) return false;
        if (GlobalConstants.ProtectedProcesses.Contains(name)) return false;
        if (NeverSuspend.Contains(name)) return false;
        return true;
    }

    private static (int Resumed, List<string> Notes) ThawProcesses(IReadOnlyList<FrozenProcess> frozen)
    {
        int resumed = 0;
        var notes = new List<string>();
        foreach (var item in frozen)
        {
            try
            {
                bool exists;
                try
                {
                    using var _ = Process.GetProcessById(item.Pid);
                    exists = true;
                }
                catch (ArgumentException) { exists = false; }

                if (!exists)
                {
                    notes.Add(item.Name + "(PID " + item.Pid + "): 이미 종료됨");
                }
                else
                {
                    var (ok, msg) = ProcessSuspender.Resume(item.Pid);
                    if (ok) resumed++;
                    else notes.Add(item.Name + "(PID " + item.Pid + "): " + msg);
                }
            }
            catch (Exception ex)
            {
                notes.Add(item.Name + ": " + ex.Message);
            }
            finally
            {
                lock (GlobalSyncRoot) GlobalFrozen.Remove(item);
            }
        }
        return (resumed, notes);
    }

    // =================================================================
    // 딥 클린 파이프라인 (v2.2.1 core/actions.run_deep_clean_pipeline 이식)
    // =================================================================
    private static DeepCleanReport RunDeepCleanPipeline(IReadOnlyCollection<string>? alwaysCleanNames)
    {
        var memBefore = OptiCore.Core.SystemMetrics.SystemMemoryInfo.GetPhysical();
        var report = new DeepCleanReport();

        // 1) 잔여 워킹셋 정돈 — 이 세션에서는 대상 PID가 없으므로 skip

        // 2) 시스템 대기 메모리 플러시
        var (ok2, msg2) = MemoryPurger.PurgeStandbyList();
        report = report with { StandbyFlushOk = ok2, StandbyFlushMessage = msg2 };

        // 3) 시스템 파일 캐시 워킹셋 정돈
        var (ok3, msg3) = MemoryPurger.TrimSystemFileCache();
        report = report with { FileCacheTrimOk = ok3, FileCacheTrimMessage = msg3 };

        // 4) [항상 정리] 태그 대상만 워킹셋 정돈
        int taggedTrimCount = 0;
        if (alwaysCleanNames is not null && alwaysCleanNames.Count > 0)
        {
            var wanted = new HashSet<string>(
                alwaysCleanNames.Where(n => !string.IsNullOrEmpty(n)),
                StringComparer.OrdinalIgnoreCase);
            foreach (var proc in Process.GetProcesses())
            {
                try
                {
                    string name = proc.ProcessName;
                    if (string.IsNullOrEmpty(name)) continue;
                    string nameWithExe = name.EndsWith(".exe", StringComparison.OrdinalIgnoreCase)
                        ? name : name + ".exe";
                    if (!wanted.Contains(nameWithExe)) continue;
                    if (MemoryPurger.EmptyWorkingSet(proc.Id)) taggedTrimCount++;
                }
                catch { /* 무시 */ }
                finally { proc.Dispose(); }
            }
        }
        report = report with { TaggedTrimCount = taggedTrimCount };

        // 대기 후 RAM 변화 측정
        Thread.Sleep(1000);
        var memAfter = OptiCore.Core.SystemMetrics.SystemMemoryInfo.GetPhysical();
        long freed = Math.Max(0, memAfter.AvailMb - memBefore.AvailMb);

        report = report with
        {
            RamBeforeMb = memBefore.UsedMb,
            RamAfterMb = memAfter.UsedMb,
            RamFreedMb = freed,
            Timestamp = DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss"),
        };
        return report;
    }

    // =================================================================
    // 정보 조회
    // =================================================================
    /// <summary>현재 세션 상태를 사람이 읽는 한 줄 요약으로.</summary>
    public string Describe()
    {
        lock (_syncRoot)
        {
            if (!_state.Active) return "감시 중이 아닙니다.";
            if (_state.Exiting) return "🟡 종료 확인 중: " + _state.Name + " (PID " + _state.Pid + ")";

            var parts = new List<string> { "🟢 감시 중: " + _state.Name + " (PID " + _state.Pid + ")" };
            if (_state.Frozen.Count > 0) parts.Add("동결 " + _state.Frozen.Count + "개");
            if (_state.PcoreApplied) parts.Add("P-Core 바인딩");
            if (_state.TimerApplied) parts.Add("1ms 타이머");
            if (_state.PowerSchemeApplied) parts.Add("고성능 전원");
            return string.Join(" · ", parts);
        }
    }

    /// <summary>하드웨어 스냅샷과 무관하게 현재 활성 세션에서 동결된 프로세스 목록을 반환.</summary>
    public IReadOnlyList<FrozenProcess> GetFrozenProcesses()
    {
        lock (_syncRoot)
        {
            return _state.Frozen.ToArray();
        }
    }
}

