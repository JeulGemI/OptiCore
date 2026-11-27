using System.Runtime.InteropServices;
using OptiCore.Core.Win32;

namespace OptiCore.Core;

/// <summary>
/// 딥 클린 파이프라인의 커널/개별 프로세스 메모리 회수 API 모음.
/// v2.2.1 core/win32.empty_working_set / purge_standby_list / trim_system_file_cache 이식.
/// </summary>
/// <remarks>
/// ⚠️ <see cref="EmptyWorkingSet"/>은 게임 실행 중 주기적 호출 금지(하드 페이지 폴트 유발).
/// 게임 세션 시작 직전 1회 또는 포스트 게임 딥 클린 단계에서만 사용한다.
/// </remarks>
public static class MemoryPurger
{
    /// <summary>지정 PID의 물리 워킹셋(RSS)만 회수한다(프로세스 종료 아님).</summary>
    public static bool EmptyWorkingSet(int pid)
    {
        using var handle = SafeProcessHandle.TryOpen(
            pid, Kernel32.PROCESS_QUERY_INFORMATION | Kernel32.PROCESS_SET_QUOTA);
        if (handle is null || handle.IsInvalid) return false;
        try
        {
            return Psapi.EmptyWorkingSet(handle.DangerousGetHandle());
        }
        catch
        {
            return false;
        }
    }

    /// <summary>[v3.5.0_beta] B-1 — 현재 포그라운드 창의 PID. 없거나 실패 시 -1.</summary>
    public static int GetForegroundProcessId()
    {
        try
        {
            IntPtr hwnd = Win32.User32.GetForegroundWindow();
            if (hwnd == IntPtr.Zero) return -1;
            Win32.User32.GetWindowThreadProcessId(hwnd, out uint pid);
            return (int)pid;
        }
        catch
        {
            return -1;
        }
    }

    /// <summary>
    /// 시스템 대기 메모리(Standby List)를 커널 레벨에서 강제 플러시한다.
    /// RAMMap/EmptyStandbyList.exe와 동일 원리.
    /// </summary>
    /// <returns>(성공 여부, 사람이 읽는 메시지)</returns>
    public static (bool Ok, string Message) PurgeStandbyList()
    {
        if (!PrivilegeEnabler.Enable(PrivilegeEnabler.SeProfileSingleProcessPrivilege))
        {
            return (false, "권한 상향에 실패했습니다 (관리자 권한으로 다시 실행해보세요).");
        }
        try
        {
            // unsafe 컨텍스트 없이 안전하게 int를 네이티브 메모리에 기록한다.
            IntPtr buffer = Marshal.AllocHGlobal(sizeof(int));
            try
            {
                Marshal.WriteInt32(buffer, Ntdll.MemoryPurgeStandbyList);
                int status = Ntdll.NtSetSystemInformation(
                    Ntdll.SystemMemoryListInformation,
                    buffer,
                    (uint)sizeof(int));
                if (status == 0)
                {
                    return (true, "대기 메모리(Standby List)를 플러시했습니다.");
                }
                return (false, $"대기 메모리 플러시 실패 (NTSTATUS 0x{(uint)status:X8})");
            }
            finally
            {
                Marshal.FreeHGlobal(buffer);
            }
        }
        catch (Exception ex)
        {
            return (false, $"대기 메모리 플러시 호출 실패: {ex.Message}");
        }
    }

    /// <summary>
    /// 시스템 파일 캐시(Cache Manager) 워킹셋을 즉시 정돈한다.
    /// SeIncreaseQuotaPrivilege 필요.
    /// </summary>
    public static (bool Ok, string Message) TrimSystemFileCache()
    {
        if (!PrivilegeEnabler.Enable(PrivilegeEnabler.SeIncreaseQuotaPrivilege))
        {
            return (false, "권한 상향에 실패했습니다 (관리자 권한으로 다시 실행해보세요).");
        }
        try
        {
            var unlimited = unchecked((UIntPtr)ulong.MaxValue);
            bool ok = Kernel32.SetSystemFileCacheSize(unlimited, unlimited, 0);
            if (ok) return (true, "시스템 파일 캐시 워킹셋을 정돈했습니다.");
            return (false, "시스템 파일 캐시 정돈에 실패했습니다.");
        }
        catch (Exception ex)
        {
            return (false, $"시스템 파일 캐시 정돈 호출 실패: {ex.Message}");
        }
    }
}
