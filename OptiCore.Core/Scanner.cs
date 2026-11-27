using System.Diagnostics;
using OptiCore.Models.Constants;
using OptiCore.Models.DTOs;
using OptiCore.Models.Enums;

namespace OptiCore.Core;

/// <summary>
/// 프로세스 스캔 + 3단계 안전 등급 분류기. v2.2.1 core/scanner.py 이식.
/// 이 클래스의 모든 메서드는 "읽기 전용"이다.
/// </summary>
public static class Scanner
{
    // Tier 0: 절대 제외/보호 (PROTECTED_PROCESSES + 안티치트/오디오/전용 유틸리티)
    private static readonly HashSet<string> Tier0Names = new(StringComparer.OrdinalIgnoreCase)
    {
        "vanguard.exe", "vgc.exe", "vgtray.exe",
        "easyanticheat.exe", "easyanticheat_eos.exe", "eac_launcher.exe",
        "beservice.exe", "battleye.exe",
        "icue.exe", "lghub.exe", "synapse3.exe",
        "razer synapse service.exe", "logioverlay.exe",
    };

    private static readonly HashSet<string> Tier1Names = new(StringComparer.OrdinalIgnoreCase)
    {
        "code.exe", "photoshop.exe", "winword.exe", "excel.exe", "powerpnt.exe",
        "outlook.exe", "devenv.exe", "pycharm64.exe", "idea64.exe",
        "discord.exe", "kakaotalk.exe", "slack.exe", "telegram.exe",
    };

    private static readonly HashSet<string> Tier2Names = new(StringComparer.OrdinalIgnoreCase)
    {
        "chrome.exe", "msedge.exe", "firefox.exe", "whale.exe", "opera.exe",
        "steam.exe", "steamwebhelper.exe", "epicgameslauncher.exe",
        "battle.net.exe", "origin.exe", "onedrive.exe", "dropbox.exe",
        "googledrivefs.exe",
    };

    /// <summary>
    /// 프로세스 이름/설치 경로만으로 3단계 안전 등급을 판정한다.
    /// 우선순위: 등급 DB 조회 → 설치 경로 휴리스틱 → 판정 불가 시 Tier1.
    /// </summary>
    public static ProcessTier ClassifyProcess(string name, string exePath = "")
    {
        string lower = (name ?? string.Empty).ToLowerInvariant();
        if (GlobalConstants.ProtectedProcesses.Contains(lower) || Tier0Names.Contains(lower))
            return ProcessTier.Tier0;
        if (Tier1Names.Contains(lower)) return ProcessTier.Tier1;
        if (Tier2Names.Contains(lower)) return ProcessTier.Tier2;

        string pathLower = (exePath ?? string.Empty).ToLowerInvariant();
        if (pathLower.Length > 0)
        {
            if (pathLower.Contains(@"\windows\system32\") || pathLower.Contains(@"\windows\syswow64\"))
                return ProcessTier.Tier0;
            if (pathLower.Contains(@"\appdata\") || pathLower.Contains(@"\steamapps\"))
                return ProcessTier.Tier2;
        }

        return ProcessTier.Tier1; // 보수적 기본값
    }

    /// <summary>
    /// '프로세스 &amp; 정책' 탭에 표시할 전체 프로세스 목록을 등급과 함께 반환한다.
    /// 태그는 비워둔 채로 돌아오며, UI가 settings의 process_tags와 병합한다.
    /// </summary>
    /// <param name="excludedSet">화이트리스트(제외) 프로세스 이름(소문자). 이 이름은 결과에서 제외된다.</param>
    public static List<ProcessClassification> ListClassifiedProcesses(IReadOnlySet<string>? excludedSet = null)
    {
        excludedSet ??= new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        var results = new List<ProcessClassification>();

        foreach (var proc in Process.GetProcesses())
        {
            try
            {
                string name = string.IsNullOrEmpty(proc.ProcessName) ? "unknown" : proc.ProcessName;
                string nameWithExe = name.EndsWith(".exe", StringComparison.OrdinalIgnoreCase) ? name : name + ".exe";
                if (excludedSet.Contains(nameWithExe)) continue;

                double memMb = 0;
                try { memMb = Math.Round(proc.WorkingSet64 / 1024.0 / 1024.0, 1); }
                catch { /* 권한 부족 */ }

                string exePath = string.Empty;
                try { exePath = proc.MainModule?.FileName ?? string.Empty; }
                catch { /* 권한 부족 */ }

                var tier = ClassifyProcess(nameWithExe, exePath);
                results.Add(new ProcessClassification
                {
                    Pid = proc.Id,
                    Name = nameWithExe,
                    MemoryMb = memMb,
                    ExePath = exePath,
                    Tier = tier,
                    Tag = null,
                });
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

        results.Sort((a, b) =>
        {
            int cmp = a.Tier.CompareTo(b.Tier);
            return cmp != 0 ? cmp : b.MemoryMb.CompareTo(a.MemoryMb);
        });
        return results;
    }

    /// <summary>현재 포커스된 창의 PID. 실패 시 null.</summary>
    public static int? GetForegroundPid()
    {
        try
        {
            IntPtr hwnd = Win32.User32.GetForegroundWindow();
            if (hwnd == IntPtr.Zero) return null;
            Win32.User32.GetWindowThreadProcessId(hwnd, out uint pid);
            return pid == 0 ? null : (int)pid;
        }
        catch
        {
            return null;
        }
    }

    /// <summary>사용자가 마지막으로 키보드/마우스를 조작한 뒤 흐른 분.</summary>
    public static double GetIdleMinutes()
    {
        try
        {
            var info = new Win32.User32.LASTINPUTINFO
            {
                cbSize = (uint)System.Runtime.InteropServices.Marshal.SizeOf<Win32.User32.LASTINPUTINFO>(),
            };
            if (Win32.User32.GetLastInputInfo(ref info))
            {
                uint millisIdle = Win32.Kernel32.GetTickCount() - info.dwTime;
                return millisIdle / 60000.0;
            }
        }
        catch { /* 무시 */ }
        return 0.0;
    }
}
