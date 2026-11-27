using OptiCore.Core;
using OptiCore.Models.DTOs;
using OptiCore.Models.Settings;

namespace OptiCore.Services.System;

/// <summary>
/// SFC/DISM 실행 + 순정 복원 + 디스크 정리+. v2.2.1 features/diagnostics.py 이식.
/// </summary>
/// <remarks>
/// <para>
/// [관리자 터미널] SFC/DISM은 별도 관리자 권한 터미널 창에서 실행한다.
/// UAC 확인창이 뜨면 사용자가 [예]를 눌러야 진행된다.
/// </para>
/// <para>
/// [순정 복원] TweakService / DebloatService를 조합해 이 프로그램이 바꾼 설정을 되돌린다.
/// 부분 실패해도 나머지는 계속 진행하고, 결과를 TweakResult 리스트로 반환한다.
/// </para>
/// </remarks>
public sealed class DiagnosticsService
{
    private readonly TweakService _tweakService;
    private readonly DebloatService _debloatService;

    public DiagnosticsService(TweakService tweakService, DebloatService debloatService)
    {
        _tweakService = tweakService ?? throw new ArgumentNullException(nameof(tweakService));
        _debloatService = debloatService ?? throw new ArgumentNullException(nameof(debloatService));
    }

    // =================================================================
    // 1. SFC / DISM (별도 관리자 터미널)
    // =================================================================

    /// <summary>sfc /scannow를 관리자 터미널 창에서 실행한다.</summary>
    public Task<(bool Ok, string Message)> RunSfcAsync(CancellationToken ct = default)
    {
        return RunAdminTerminalAsync("sfc /scannow", "SFC 무결성 검사", ct);
    }

    /// <summary>DISM 이미지 복구를 관리자 터미널 창에서 실행한다.</summary>
    public Task<(bool Ok, string Message)> RunDismAsync(CancellationToken ct = default)
    {
        return RunAdminTerminalAsync(
            "DISM /Online /Cleanup-Image /RestoreHealth", "DISM 이미지 복구", ct);
    }

    private static Task<(bool Ok, string Message)> RunAdminTerminalAsync(
        string command, string title, CancellationToken ct)
    {
        return Task.Run(() =>
        {
            ct.ThrowIfCancellationRequested();
            try
            {
                var psi = new global::System.Diagnostics.ProcessStartInfo
                {
                    FileName = "powershell",
                    Arguments = "-NoProfile -Command \"Start-Process cmd -ArgumentList '/k " + command + "' -Verb RunAs\"",
                    UseShellExecute = false,
                    CreateNoWindow = true,
                    RedirectStandardOutput = true,
                    RedirectStandardError = true,
                };
                using var proc = global::System.Diagnostics.Process.Start(psi);
                if (proc is not null)
                {
                    proc.WaitForExit(15_000);
                }
                return (true, "관리자 권한 확인창(UAC)이 뜨면 [예]를 눌러 진행하세요.");
            }
            catch (Exception ex)
            {
                return (false, "실행 실패: " + ex.Message);
            }
        }, ct);
    }

    // =================================================================
    // 2. 원클릭 순정 복원
    // =================================================================

    /// <summary>
    /// 이 프로그램으로 변경한 설정을 Windows 기본값으로 되돌린다.
    /// 부분 실패해도 나머지는 계속 진행한다.
    /// </summary>
    public Task<IReadOnlyList<TweakResult>> RestoreAllDefaultsAsync(
        AppSettings settings, CancellationToken ct = default)
    {
        return Task.Run<IReadOnlyList<TweakResult>>(() =>
        {
            ct.ThrowIfCancellationRequested();
            var results = new List<TweakResult>();

            try
            {
                var (ok, msg) = _tweakService.SetPrioritySeparation(gaming: false);
                results.Add(new TweakResult { Label = "CPU 스케줄링 기본값 복원", Ok = ok, Message = msg });
            }
            catch (Exception ex)
            {
                results.Add(new TweakResult { Label = "CPU 스케줄링 기본값 복원", Ok = false, Message = ex.Message });
            }

            try
            {
                var (ok, msg) = _tweakService.SetGameDvrDisabled(disable: false);
                results.Add(new TweakResult { Label = "Game DVR 복원", Ok = ok, Message = msg });
            }
            catch (Exception ex)
            {
                results.Add(new TweakResult { Label = "Game DVR 복원", Ok = false, Message = ex.Message });
            }

            try
            {
                var (ok, msg) = _debloatService.SetTelemetryDisabledAsync(disable: false, ct).GetAwaiter().GetResult();
                results.Add(new TweakResult { Label = "텔레메트리 복원", Ok = ok, Message = msg });
            }
            catch (Exception ex)
            {
                results.Add(new TweakResult { Label = "텔레메트리 복원", Ok = false, Message = ex.Message });
            }

            // applied_tweaks 초기화는 호출부가 저장소에 반영한다.
            settings.AppliedTweaks = new List<string>();

            return results;
        }, ct);
    }

    // =================================================================
    // 3. 디스크 정리 확장
    // =================================================================

    /// <summary>추가 정리 대상 폴더 목록을 반환한다(존재하는 폴더만).</summary>
    public IReadOnlyList<CleanItemInfo> GetExtraCleanupTargets()
    {
        var targets = new List<CleanItemInfo>();
        string windir = Environment.GetEnvironmentVariable("WINDIR") ?? @"C:\Windows";

        AddTarget(targets, "Windows Update 캐시",
            Path.Combine(windir, "SoftwareDistribution", "Download"), needAdmin: true);
        AddTarget(targets, "Prefetch",
            Path.Combine(windir, "Prefetch"), needAdmin: true);

        string localAppData = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);
        if (!string.IsNullOrEmpty(localAppData))
        {
            AddTarget(targets, "Brave 브라우저 캐시",
                Path.Combine(localAppData, "BraveSoftware", "Brave-Browser", "User Data", "Default", "Cache"),
                needAdmin: false);

// [v3.6.0 셰이더 캐시 정리 제거 - 인게임 스터터링 방지]
// [v3.6.0 셰이더 캐시 정리 제거 - 인게임 스터터링 방지]
// [v3.6.0 셰이더 캐시 정리 제거 - 인게임 스터터링 방지]
// [v3.6.0 셰이더 캐시 정리 제거 - 인게임 스터터링 방지]
            AddTarget(targets, "사용자 크래시 덤프",
                Path.Combine(localAppData, "CrashDumps"), needAdmin: false);
        }
        // v3.0.0 A-2: 그래픽 드라이버 설치 잔여물
        AddTarget(targets, "NVIDIA 드라이버 설치 잔여물", @"C:\NVIDIA", needAdmin: true);
        AddTarget(targets, "AMD 드라이버 설치 잔여물", @"C:\AMD", needAdmin: true);

        return targets;
    

    }

    private static void AddTarget(List<CleanItemInfo> list, string label, string path, bool needAdmin)
    {
        if (!Directory.Exists(path)) return;
        var (files, size) = ScanFolder(path);
        if (files.Count == 0) return;
        list.Add(new CleanItemInfo
        {
            Label = label,
            Path = path,
            NeedAdmin = needAdmin,
            Files = files,
            SizeBytes = size,
        });
    }

    /// <summary>폴더 내 파일 목록과 총 용량을 스캔한다. 권한 오류는 건너뛴다.</summary>
    public static (IReadOnlyList<string> Files, long SizeBytes) ScanFolder(string path)
    {
        var files = new List<string>();
        long total = 0;
        try
        {
            foreach (var fpath in Directory.EnumerateFiles(path, "*", SearchOption.AllDirectories))
            {
                try
                {
                    if (new FileInfo(fpath).Attributes.HasFlag(FileAttributes.ReparsePoint)) continue;
                    var info = new FileInfo(fpath);
                    files.Add(fpath);
                    total += info.Length;
                }
                catch { /* 권한/잠금 무시 */ }
            }
        }
        catch { /* 최상위 접근 실패 무시 */ }
        return (files, total);
    }

    /// <summary>
    /// Windows Update 캐시를 비운다. wuauserv 정지 → 삭제 → 재시작.
    /// 관리자 권한 필요.
    /// </summary>
    public Task<(bool Ok, string Message, long FreedBytes)> CleanWindowsUpdateCacheAsync(
        CancellationToken ct = default)
    {
        return Task.Run(() =>
        {
            ct.ThrowIfCancellationRequested();
            string windir = Environment.GetEnvironmentVariable("WINDIR") ?? @"C:\Windows";
            string target = Path.Combine(windir, "SoftwareDistribution", "Download");

            Actions.RunCli(new[] { "net", "stop", "wuauserv" }, timeoutSeconds: 20);
            var (files, total) = ScanFolder(target);
            int deleted = 0;
            foreach (var f in files)
            {
                try { File.Delete(f); deleted++; } catch { /* 무시 */ }
            }
            Actions.RunCli(new[] { "net", "start", "wuauserv" }, timeoutSeconds: 20);

            long freedMb = total / (1024 * 1024);
            return (true, deleted + "개 파일 삭제 (약 " + freedMb + "MB)", total);
        }, ct);
    }

    // =================================================================
    // NVIDIA 제어판 실행 — 구형 + DCH UWP 순차 시도
    // =================================================================
    /// <summary>
    /// NVIDIA 제어판을 실행한다.
    /// 1) 구형 데스크톱 앱(nvcplui.exe)
    /// 2) Windows 10/11 DCH UWP 패키지 (NVIDIACorp.NVIDIAControlPanel)
    /// 순서로 시도하여 어떤 드라이버 버전에서도 정상 실행되도록 한다.
    /// </summary>
    public Task<(bool Ok, string Message)> OpenNvidiaControlPanelAsync(CancellationToken ct = default)
    {
        return Task.Run(() =>
        {
            ct.ThrowIfCancellationRequested();

            // ---- 1) 구형 데스크톱 앱 시도 ----
            try
            {
                var psi = new global::System.Diagnostics.ProcessStartInfo
                {
                    FileName = "nvcplui.exe",
                    UseShellExecute = true,
                };
                global::System.Diagnostics.Process.Start(psi);
                return (true, "NVIDIA 제어판을 실행했습니다.");
            }
            catch { /* 다음 경로 시도 */ }

            // ---- 2) DCH UWP 패키지 시도 ----
            try
            {
                var psi = new global::System.Diagnostics.ProcessStartInfo
                {
                    FileName = "explorer.exe",
                    Arguments = @"shell:AppsFolder\NVIDIACorp.NVIDIAControlPanel_56jybvy8sckqj!NVIDIACorp.NVIDIAControlPanel",
                    UseShellExecute = true,
                };
                global::System.Diagnostics.Process.Start(psi);
                return (true, "NVIDIA 제어판(DCH)을 실행했습니다.");
            }
            catch { /* 다음 경로 시도 */ }

            // ---- 3) ms-settings 경유 ----
            try
            {
                var psi = new global::System.Diagnostics.ProcessStartInfo
                {
                    FileName = "explorer.exe",
                    Arguments = "nvcplui.exe",
                    UseShellExecute = true,
                };
                global::System.Diagnostics.Process.Start(psi);
                return (true, "NVIDIA 제어판을 시도했습니다.");
            }
            catch (Exception ex)
            {
                return (false, "NVIDIA 제어판 실행 실패: " + ex.Message);
            }
        }, ct);
    }
}
