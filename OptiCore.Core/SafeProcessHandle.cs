using Microsoft.Win32.SafeHandles;
using OptiCore.Core.Win32;

namespace OptiCore.Core;

/// <summary>
/// 프로세스 핸들의 RAII 래퍼. v2.2.1 core/win32.ProcessHandle(with 블록)을
/// SafeHandle 파생으로 승격한 것.
/// </summary>
public sealed class SafeProcessHandle : SafeHandleZeroOrMinusOneIsInvalid
{
    private SafeProcessHandle() : base(ownsHandle: true) { }

    private SafeProcessHandle(IntPtr existingHandle) : base(ownsHandle: true)
    {
        SetHandle(existingHandle);
    }

    /// <summary>
    /// OpenProcess로 핸들을 열어 SafeProcessHandle로 감싼다.
    /// 실패(권한 부족/프로세스 없음)하면 null을 돌려준다(예외를 던지지 않는다).
    /// </summary>
    public static SafeProcessHandle? TryOpen(int pid, int access)
    {
        IntPtr raw = Kernel32.OpenProcess(access, false, pid);
        if (raw == IntPtr.Zero) return null;
        return new SafeProcessHandle(raw);
    }

    protected override bool ReleaseHandle() => Kernel32.CloseHandle(handle);
}
