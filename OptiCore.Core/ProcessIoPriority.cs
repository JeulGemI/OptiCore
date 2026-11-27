using OptiCore.Core.Win32;

namespace OptiCore.Core;

/// <summary>
/// [v3.0.4] 프로세스 I/O 우선순위 제어 브리지.
/// Services 계층에서 Kernel32 internal에 접근할 수 없으므로 최소 API만 노출한다.
/// </summary>
public static class ProcessIoPriority
{
    /// <summary>지정 PID의 I/O 우선순위를 Low로 낮춘다 (스터터링 방어).</summary>
    public static bool SetLow(int pid) => Set(pid, Kernel32.IoPriorityLow);

    /// <summary>지정 PID의 I/O 우선순위를 Normal로 원복한다.</summary>
    public static bool SetNormal(int pid) => Set(pid, Kernel32.IoPriorityNormal);

    private static bool Set(int pid, uint priority)
    {
        using var handle = SafeProcessHandle.TryOpen(pid, Kernel32.PROCESS_SET_INFORMATION);
        if (handle is null || handle.IsInvalid) return false;
        try
        {
            uint value = priority;
            return Kernel32.SetProcessInformation(
                handle.DangerousGetHandle(),
                Kernel32.ProcessIoPriority,
                ref value,
                sizeof(uint));
        }
        catch
        {
            return false;
        }
    }
}
