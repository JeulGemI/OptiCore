using System.Diagnostics;
using OptiCore.Core;
using OptiCore.Models.Constants;

namespace OptiCore.Services.Game;

/// <summary>
/// [v3.0.4] 백그라운드 대상 앱의 디스크 I/O 우선순위를 Low로 낮춰 스터터링 방어.
/// - NtSuspendProcess(동결)와 달리 대상 프로세스는 정상 실행됨.
/// - Discord 통화, Spotify 음악 재생 등 백그라운드 작업은 정상 유지.
/// </summary>
public sealed class BackgroundIoThrottler
{
    private readonly object _sync = new();
    private readonly List<int> _throttled = new();

    /// <summary>현재 I/O가 억제된 프로세스 수.</summary>
    public int Count
    {
        get { lock (_sync) return _throttled.Count; }
    }

    /// <summary>현재 I/O가 억제된 PID 목록(스냅샷).</summary>
    public IReadOnlyList<int> ThrottledPids
    {
        get { lock (_sync) return _throttled.ToArray(); }
    }

    /// <summary>대상 백그라운드 앱들의 I/O 우선순위를 Low로 설정한다.</summary>
    public (int Count, List<string> Notes) Begin(IReadOnlyList<string> targetNames, HashSet<int> protectPids)
    {
        var notes = new List<string>();
        var wanted = new HashSet<string>(
            targetNames.Where(n => !string.IsNullOrEmpty(n)),
            StringComparer.OrdinalIgnoreCase);
        if (wanted.Count == 0)
        {
            return (0, new List<string> { "I/O 억제 대상 없음" });
        }

        int myPid = Environment.ProcessId;
        int count = 0;

        foreach (var proc in Process.GetProcesses())
        {
            try
            {
                string name = proc.ProcessName;
                if (string.IsNullOrEmpty(name)) continue;
                string nameWithExe = name.EndsWith(".exe", StringComparison.OrdinalIgnoreCase)
                    ? name : name + ".exe";

                if (!wanted.Contains(nameWithExe)) continue;
                if (proc.Id == myPid) continue;
                if (protectPids.Contains(proc.Id)) continue;
                if (GlobalConstants.ProtectedProcesses.Contains(nameWithExe)) continue;

                if (ProcessIoPriority.SetLow(proc.Id))
                {
                    lock (_sync) _throttled.Add(proc.Id);
                    count++;
                }
            }
            catch { /* 권한/종료 프로세스 무시 */ }
            finally { proc.Dispose(); }
        }

        return (count, notes);
    }

    /// <summary>억제된 모든 프로세스의 I/O 우선순위를 Normal로 원복한다.</summary>
    public int End()
    {
        int[] snapshot;
        lock (_sync)
        {
            snapshot = _throttled.ToArray();
            _throttled.Clear();
        }

        int restored = 0;
        foreach (var pid in snapshot)
        {
            try
            {
                if (ProcessIoPriority.SetNormal(pid)) restored++;
            }
            catch { /* 무시 */ }
        }
        return restored;
    }
}
