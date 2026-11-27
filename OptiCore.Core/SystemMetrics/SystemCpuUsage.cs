using OptiCore.Core.Win32;

namespace OptiCore.Core.SystemMetrics;

/// <summary>
/// 시스템 전체 CPU 사용률 조회. v2.2.1 core/scanner.py의
/// <c>psutil.cpu_percent(interval=None)</c> 계약을 GetSystemTimes 기반으로 이식한다.
/// </summary>
/// <remarks>
/// <para>
/// [델타 기반] GetSystemTimes는 누적 카운터만 돌려주므로, 직전 호출값을 보관해
/// 델타로 사용률을 계산한다. 첫 호출은 델타가 0이라 0.0%를 돌려준다
/// (psutil의 첫 호출 동작과 동일).
/// </para>
/// <para>
/// [스레드 안전] 내부 락으로 이전 스냅샷 갱신과 델타 계산을 원자화한다.
/// </para>
/// </remarks>
public static class SystemCpuUsage
{
    private static readonly object SyncRoot = new();
    private static ulong _prevIdle;
    private static ulong _prevKernel;
    private static ulong _prevUser;

    /// <summary>직전 호출 이후의 시스템 전체 CPU 사용률(0.0 ~ 100.0).</summary>
    public static double GetUsagePercent()
    {
        if (!Kernel32Extras.GetSystemTimes(out var idle, out var kernel, out var user))
        {
            return 0.0;
        }

        ulong idleNow = ToUlong(idle);
        ulong kernelNow = ToUlong(kernel);
        ulong userNow = ToUlong(user);

        lock (SyncRoot)
        {
            ulong idleDelta = idleNow - _prevIdle;
            ulong kernelDelta = kernelNow - _prevKernel;
            ulong userDelta = userNow - _prevUser;

            _prevIdle = idleNow;
            _prevKernel = kernelNow;
            _prevUser = userNow;

            // kernelTime은 idleTime을 포함한다. 실제 사용 시간 = (kernel + user) - idle.
            ulong total = kernelDelta + userDelta;
            if (total == 0) return 0.0;

            double busy = (double)(total - idleDelta);
            double percent = busy / total * 100.0;
            return Math.Clamp(percent, 0.0, 100.0);
        }
    }

    private static ulong ToUlong(Kernel32Extras.FILETIME ft)
        => ((ulong)ft.dwHighDateTime << 32) | ft.dwLowDateTime;
}
