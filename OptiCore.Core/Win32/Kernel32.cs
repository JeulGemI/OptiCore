using System.Runtime.InteropServices;

namespace OptiCore.Core.Win32;

/// <summary>
/// kernel32.dll P/Invoke. v2.2.1 core/win32.py의 kernel32 관련 시그니처를 1:1 이식한다.
/// </summary>
internal static class Kernel32
{
    // ---- OpenProcess 접근 권한 ----
    public const int PROCESS_QUERY_INFORMATION = 0x0400;
    public const int PROCESS_QUERY_LIMITED_INFORMATION = 0x1000;
    public const int PROCESS_SET_QUOTA = 0x0100;
    public const int PROCESS_SUSPEND_RESUME = 0x0800;
    public const int PROCESS_SET_INFORMATION = 0x0200;

    // ---- GetLastError 값 ----
    public const int ERROR_ALREADY_EXISTS = 183;
    public const int ERROR_NOT_ALL_ASSIGNED = 1300;

    [DllImport("kernel32.dll", SetLastError = true)]
    public static extern IntPtr OpenProcess(int dwDesiredAccess, [MarshalAs(UnmanagedType.Bool)] bool bInheritHandle, int dwProcessId);

    [DllImport("kernel32.dll", SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    public static extern bool CloseHandle(IntPtr hObject);

    [DllImport("kernel32.dll", SetLastError = true, CharSet = CharSet.Unicode, EntryPoint = "CreateMutexW")]
    public static extern IntPtr CreateMutex(IntPtr lpMutexAttributes, [MarshalAs(UnmanagedType.Bool)] bool bInitialOwner, string lpName);

    [DllImport("kernel32.dll", SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    public static extern bool ReleaseMutex(IntPtr hMutex);

    [DllImport("kernel32.dll")]
    public static extern IntPtr GetCurrentProcess();

    /// <summary>
    /// 시스템 파일 캐시(Cache Manager)의 워킹셋 크기 제한을 설정한다.
    /// 최소/최대에 (UIntPtr)(-1) 두 개를 넘기면 "제한 없음"이 되며, 그 과정에서 현재
    /// 캐시 워킹셋이 즉시 정돈된다(v2.2.1 trim_system_file_cache 계약).
    /// </summary>
    [DllImport("kernel32.dll", SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    public static extern bool SetSystemFileCacheSize(UIntPtr minimumFileCacheSize, UIntPtr maximumFileCacheSize, uint flags);

    [DllImport("kernel32.dll")]
    public static extern IntPtr LocalFree(IntPtr hMem);

    [DllImport("kernel32.dll")]
    public static extern uint GetTickCount();

    [DllImport("kernel32.dll", SetLastError = true)]
    public static extern int GetLastError();

    // ---- [v3.0.4] 프로세스 I/O 우선순위 제어 ----
    /// <summary>PROCESS_INFORMATION_CLASS 값: ProcessIoPriority = 33.</summary>
    public const int ProcessIoPriority = 33;

    /// <summary>I/O 우선순위 힌트 (LOW = 1, NORMAL = 2).</summary>
    public const uint IoPriorityVeryLow = 0;
    public const uint IoPriorityLow = 1;
    public const uint IoPriorityNormal = 2;
    public const uint IoPriorityHigh = 3;
    public const uint IoPriorityCritical = 4;

    [DllImport("kernel32.dll", SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    public static extern bool SetProcessInformation(
        IntPtr hProcess,
        int ProcessInformationClass,
        ref uint ProcessInformation,
        uint ProcessInformationSize);
}
