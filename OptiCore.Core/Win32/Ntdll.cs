using System.Runtime.InteropServices;

namespace OptiCore.Core.Win32;

/// <summary>ntdll.dll P/Invoke. 프로세스 동결/재개, 커널 정보 설정.</summary>
internal static class Ntdll
{
    public const int SystemMemoryListInformation = 0x50; // 80
    public const int MemoryPurgeStandbyList = 4;

    /// <summary>NTSTATUS 0 = 성공.</summary>
    [DllImport("ntdll.dll")]
    public static extern int NtSuspendProcess(IntPtr processHandle);

    [DllImport("ntdll.dll")]
    public static extern int NtResumeProcess(IntPtr processHandle);

    [DllImport("ntdll.dll")]
    public static extern int NtSetSystemInformation(int systemInformationClass, IntPtr systemInformation, uint systemInformationLength);
}
