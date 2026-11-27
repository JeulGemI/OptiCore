using OptiCore.Core.Win32;

namespace OptiCore.Core;

/// <summary>
/// 프로세스를 "종료하지 않고" 완전히 멈추거나 다시 재개한다.
/// v2.2.1 core/win32.suspend_process / resume_process 이식.
/// </summary>
public static class ProcessSuspender
{
    /// <summary>프로세스를 동결한다. 자기 자신은 대상에서 제외한다.</summary>
    public static (bool Ok, string Message) Suspend(int pid)
    {
        if (pid == Environment.ProcessId)
        {
            return (false, "자기 자신은 동결할 수 없습니다.");
        }
        using var handle = SafeProcessHandle.TryOpen(pid, Kernel32.PROCESS_SUSPEND_RESUME);
        if (handle is null || handle.IsInvalid)
        {
            return (false, "프로세스 핸들을 열 수 없습니다 (권한 부족 또는 이미 종료됨).");
        }
        try
        {
            int status = Ntdll.NtSuspendProcess(handle.DangerousGetHandle());
            if (status == 0) return (true, "동결 완료");
            return (false, $"동결 실패 (NTSTATUS 0x{(uint)status:X8})");
        }
        catch (Exception ex)
        {
            return (false, $"NtSuspendProcess 호출 실패: {ex.Message}");
        }
    }

    /// <summary>동결한 프로세스를 다시 실행 상태로 되돌린다.</summary>
    public static (bool Ok, string Message) Resume(int pid)
    {
        using var handle = SafeProcessHandle.TryOpen(pid, Kernel32.PROCESS_SUSPEND_RESUME);
        if (handle is null || handle.IsInvalid)
        {
            return (false, "프로세스 핸들을 열 수 없습니다 (이미 종료되었을 수 있습니다).");
        }
        try
        {
            int status = Ntdll.NtResumeProcess(handle.DangerousGetHandle());
            if (status == 0) return (true, "재개 완료");
            return (false, $"재개 실패 (NTSTATUS 0x{(uint)status:X8})");
        }
        catch (Exception ex)
        {
            return (false, $"NtResumeProcess 호출 실패: {ex.Message}");
        }
    }
}
