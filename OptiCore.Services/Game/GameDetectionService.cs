using System.Diagnostics;
using System.IO;
using OptiCore.Models.Constants;

namespace OptiCore.Services.Game;

/// <summary>감지된 게임 후보 한 건.</summary>
public sealed record DetectedGame(int Pid, string ExeName, string FullPath, string DisplayName);

/// <summary>
/// [v3.0.4] 순수 게임 스마트 감지 엔진.
/// 고사양 작업 앱(영상/3D/개발)을 철저히 배제하고 게임 런처 경로에 있는 프로세스만 감지한다.
/// </summary>
public sealed class GameDetectionService
{
    private static readonly HashSet<string> WorkstationExclusionList = new(StringComparer.OrdinalIgnoreCase)
    {
        // 영상 편집 / 합성
        "premiere.exe", "afterfx.exe", "vegas.exe", "resolve.exe", "davinciresolve.exe",
        // 이미지 / 그래픽
        "photoshop.exe", "illustrator.exe", "lightroom.exe", "gimp.exe", "krita.exe", "inkscape.exe",
        // 3D 모델링 / 렌더
        "blender.exe", "3dsmax.exe", "maya.exe", "cinema4d.exe", "cinema.exe", "zbrush.exe", "modo.exe", "rhino.exe",
        // CAD / 엔지니어링
        "autocad.exe", "acad.exe", "revit.exe", "solidworks.exe", "sketchup.exe", "fusion360.exe",
        // 개발 도구
        "devenv.exe", "code.exe", "rider64.exe", "pycharm64.exe", "idea64.exe", "webstorm64.exe",
        "sublime_text.exe", "notepad++.exe", "vim.exe", "emacs.exe",
        // 게임 엔진 (개발용)
        "unrealengine.exe", "ue4editor.exe", "ue5editor.exe", "unrealeditor.exe",
        "unity.exe", "unityhub.exe", "godot.exe",
        // 미디어 / 스트리밍
        "obs64.exe", "obs32.exe", "obs.exe",
        "audition.exe", "audacity.exe", "reaper.exe", "ableton.exe",
        // 사무용
        "excel.exe", "winword.exe", "powerpnt.exe", "outlook.exe",
        // 가상화 / 컨테이너
        "vmware.exe", "virtualbox.exe", "vmplayer.exe", "docker.exe", "docker-desktop.exe",
        // 셸 / 터미널
        "powershell.exe", "pwsh.exe", "cmd.exe", "wsl.exe", "wt.exe",
        // 과학 / 분석
        "matlab.exe", "mathematica.exe", "rstudio.exe", "spyder.exe",
    };

    /// <summary>[v3.5.0_delta] D-1 스캐너가 워크스테이션 앱 제외 판정에 재사용.</summary>
    internal static bool IsWorkstationExclusion(string exeName)
        => WorkstationExclusionList.Contains(exeName);

    private static readonly string[] GamePathHints = new[]
    {
        @"\steamlibrary\",
        @"\steamapps\",
        @"\riot games\",
        @"\epic games\",
        @"\battle.net\",
        @"\blizzard\",
        @"\xboxgames\",
        @"\gog galaxy\",
        @"\gog games\",
        @"\ubisoft\",
        @"\ubisoft game launcher\",
        @"\ea games\",
        @"\origin\",
        @"\electronic arts\",
        @"\rockstar games\",
        @"\bethesda.net launcher\",
        @"\paradox interactive\",
        @"\nexon\",
        @"\ncsoft\",
        @"\kakao games\",
    };

    /// <summary>
    /// 실행 중인 프로세스 중 게임 후보를 1건 반환. 없으면 null.
    /// </summary>
    /// <param name="registeredExeNames">이미 등록된 프로필 exe 이름 집합.</param>
    /// <param name="alreadyOfferedExeNames">이번 세션에서 이미 등록 제안한 exe 이름 집합.</param>
    public DetectedGame? TryDetect(
        IReadOnlySet<string> registeredExeNames,
        IReadOnlySet<string> alreadyOfferedExeNames)
    {
        int myPid = Environment.ProcessId;

        foreach (var proc in Process.GetProcesses())
        {
            try
            {
                string name = proc.ProcessName;
                if (string.IsNullOrEmpty(name)) continue;
                string exeWithExt = name.EndsWith(".exe", StringComparison.OrdinalIgnoreCase)
                    ? name : name + ".exe";

                if (proc.Id == myPid) continue;
                if (GlobalConstants.ProtectedProcesses.Contains(exeWithExt)) continue;
                if (WorkstationExclusionList.Contains(exeWithExt)) continue;
                if (registeredExeNames.Contains(exeWithExt)) continue;
                if (alreadyOfferedExeNames.Contains(exeWithExt)) continue;

                string exePath = string.Empty;
                try { exePath = proc.MainModule?.FileName ?? string.Empty; } catch { }
                if (string.IsNullOrEmpty(exePath)) continue;

                string lowerPath = exePath.ToLowerInvariant();
                bool isGamePath = false;
                foreach (var hint in GamePathHints)
                {
                    if (lowerPath.Contains(hint)) { isGamePath = true; break; }
                }
                if (!isGamePath) continue;

                try
                {
                    if (proc.MainWindowHandle == IntPtr.Zero) continue;
                }
                catch { continue; }

                string displayName = Path.GetFileNameWithoutExtension(exeWithExt);
                return new DetectedGame(proc.Id, exeWithExt, exePath, displayName);
            }
            catch { /* 권한/종료 프로세스 무시 */ }
            finally { proc.Dispose(); }
        }

        return null;
    }
}
