using Microsoft.Win32;
using OptiCore.Core;
using OptiCore.Models.DTOs;

namespace OptiCore.Services.System;

/// <summary>
/// AppX 블로트웨어 스캔/제거 + 텔레메트리 차단. v2.2.1 features/debloat.py 이식.
/// </summary>
/// <remarks>
/// <para>
/// [관리자 권한] 텔레메트리 차단은 관리자 권한 필요. AppX 스캔은 사용자 권한으로 가능하나
/// 제거는 패키지에 따라 관리자 권한이 필요할 수 있다.
/// </para>
/// <para>
/// [UI 격리] 팝업/메시지박스를 띄우지 않고 (bool, string) 또는 결과 리스트로만 반환한다.
/// </para>
/// </remarks>
public sealed class DebloatService
{
    /// <summary>
    /// 안전하게 제거 가능한 대표 AppX(사용자 확인 후에만 삭제).
    /// Python v2.2.1 features/debloat.py REMOVABLE_APPX_HINTS와 1:1 대응.
    /// </summary>
    private static readonly IReadOnlyList<(string Label, string Key)> RemovableAppxHints = new[]
    {
        ("Cortana", "Microsoft.549981C3F5F10"),
        ("Xbox Game Bar / Overlay", "Microsoft.XboxGamingOverlay"),
        ("Xbox App", "Microsoft.GamingApp"),
        ("당신의 휴대폰(Your Phone/Link to Windows)", "Microsoft.YourPhone"),
        ("뉴스 및 관심사(News & Interests)", "Microsoft.BingNews"),
        ("날씨(Weather)", "Microsoft.BingWeather"),
        ("3D Viewer", "Microsoft.Microsoft3DViewer"),
        ("Mixed Reality Portal", "Microsoft.MixedReality.Portal"),
        ("Skype", "Microsoft.SkypeApp"),
        ("Solitaire Collection", "Microsoft.MicrosoftSolitaireCollection"),
        ("Get Help", "Microsoft.GetHelp"),
        ("Feedback Hub", "Microsoft.WindowsFeedbackHub"),
    };

    /// <summary>v2.2.1 TELEMETRY_SERVICES와 동일.</summary>
    private static readonly string[] TelemetryServices = { "DiagTrack", "dmwappushservice" };

    /// <summary>알려진 블로트웨어 AppX 목록을 스캔한다. 실패 시 빈 리스트.</summary>
    public Task<IReadOnlyList<AppxPackage>> ListInstalledAppxAsync(CancellationToken ct = default)
    {
        return Task.Run<IReadOnlyList<AppxPackage>>(() =>
        {
            ct.ThrowIfCancellationRequested();
            var (ok, output) = Actions.RunCli(new[]
            {
                "powershell", "-NoProfile", "-Command",
                "Get-AppxPackage | Select-Object -ExpandProperty PackageFullName",
            }, timeoutSeconds: 30);
            if (!ok || string.IsNullOrWhiteSpace(output))
            {
                return Array.Empty<AppxPackage>();
            }

            var installed = output.Split('\n')
                .Select(l => l.Trim())
                .Where(l => l.Length > 0)
                .ToList();

            var found = new List<AppxPackage>();
            foreach (var (label, key) in RemovableAppxHints)
            {
                var match = installed.FirstOrDefault(p =>
                    p.IndexOf(key, StringComparison.OrdinalIgnoreCase) >= 0);
                if (match is not null)
                {
                    found.Add(new AppxPackage { Label = label, FullName = match });
                }
            }
            return found;
        }, ct);
    }

    /// <summary>AppX 패키지 하나를 제거한다.</summary>
    public Task<(bool Ok, string Message)> RemoveAppxPackageAsync(string fullName, CancellationToken ct = default)
    {
        return Task.Run(() =>
        {
            ct.ThrowIfCancellationRequested();
            if (string.IsNullOrWhiteSpace(fullName))
            {
                return (false, "패키지 이름이 비어 있습니다.");
            }
            var (ok, output) = Actions.RunCli(new[]
            {
                "powershell", "-NoProfile", "-Command",
                "Remove-AppxPackage -Package \"" + fullName + "\" -ErrorAction Stop",
            }, timeoutSeconds: 60);

            if (ok) return (true, "제거 완료");
            return (false, string.IsNullOrWhiteSpace(output) ? "제거 실패" : output);
        }, ct);
    }

    /// <summary>
    /// DiagTrack / dmwappushservice 서비스 + AllowTelemetry 레지스트리를 설정한다.
    /// 관리자 권한 필요. 각 단계 실패해도 나머지는 계속 진행한다.
    /// </summary>
    public Task<(bool Ok, string Message)> SetTelemetryDisabledAsync(bool disable, CancellationToken ct = default)
    {
        return Task.Run(() =>
        {
            ct.ThrowIfCancellationRequested();
            var results = new List<string>();

            foreach (var svc in TelemetryServices)
            {
                string startMode = disable ? "disabled" : "demand";
                var (ok, output) = Actions.RunCli(
                    new[] { "sc", "config", svc, "start=", startMode }, timeoutSeconds: 15);
                string status = ok ? "성공" : "실패(" + Truncate(output, 80) + ")";
                results.Add(svc + " 서비스 시작유형=" + startMode + ": " + status);

                if (disable)
                {
                    Actions.RunCli(new[] { "net", "stop", svc }, timeoutSeconds: 15);
                }
            }

            const string policyPath = @"SOFTWARE\Policies\Microsoft\Windows\DataCollection";
            if (disable)
            {
                var (ok, msg) = RegistryHelper.SetValue(
                    RegistryHive.LocalMachine, policyPath, "AllowTelemetry", 0, RegistryValueKind.DWord);
                results.Add("AllowTelemetry 레지스트리: " + msg);
            }
            else
            {
                var (ok, msg) = RegistryHelper.DeleteValue(
                    RegistryHive.LocalMachine, policyPath, "AllowTelemetry");
                results.Add("AllowTelemetry 레지스트리: " + msg);
            }

            return (true, string.Join("\n", results));
        }, ct);
    }

    /// <summary>
    /// [v3.1.3] 시스템에 실제로 텔레메트리 차단이 적용돼 있는지 감지한다.
    /// DiagTrack/dmwappushservice 중 하나라도 DISABLED이거나 AllowTelemetry=0이면 차단으로 판단.
    /// </summary>
    public bool DetectTelemetryDisabled()
    {
        try
        {
            bool serviceDisabled = false;
            foreach (var svc in TelemetryServices)
            {
                var (ok, output) = Actions.RunCli(new[] { "sc", "qc", svc }, timeoutSeconds: 5);
                if (ok && output.IndexOf("DISABLED", StringComparison.OrdinalIgnoreCase) >= 0)
                {
                    serviceDisabled = true;
                    break;
                }
            }

            var (regOk, regVal, _) = RegistryHelper.ReadValue(
                RegistryHive.LocalMachine,
                @"SOFTWARE\Policies\Microsoft\Windows\DataCollection",
                "AllowTelemetry");
            bool regBlocked = false;
            if (regOk && regVal is not null)
            {
                try { regBlocked = Convert.ToInt64(regVal) == 0; }
                catch { regBlocked = false; }
            }

            return serviceDisabled || regBlocked;
        }
        catch
        {
            return false;
        }
    }

    private static string Truncate(string s, int max)
        => string.IsNullOrEmpty(s) ? string.Empty : (s.Length <= max ? s : s.Substring(0, max));
}
