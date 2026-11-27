using System.Runtime.InteropServices;

namespace OptiCore.Core.Win32;

/// <summary>
/// kernel32.dll의 시스템 전역 계측 P/Invoke. v2.2.1 core/scanner.py가 psutil에
/// 위임했던 CPU/RAM 조회를 .NET BCL만으로 처리하기 위해 추가한다.
/// </summary>
/// <remarks>
/// [왜 별도 파일인가] Kernel32.cs는 프로세스/핸들/뮤텍스 계열만 담당한다.
/// 시스템 전역 계측 API는 책임이 다르므로 이 파일로 분리한다.
/// </remarks>
internal static class Kernel32Extras
{
    [StructLayout(LayoutKind.Sequential)]
    public struct FILETIME
    {
        public uint dwLowDateTime;
        public uint dwHighDateTime;
    }

    [StructLayout(LayoutKind.Sequential)]
    public struct MEMORYSTATUSEX
    {
        public uint dwLength;
        public uint dwMemoryLoad;
        public ulong ullTotalPhys;
        public ulong ullAvailPhys;
        public ulong ullTotalPageFile;
        public ulong ullAvailPageFile;
        public ulong ullTotalVirtual;
        public ulong ullAvailVirtual;
        public ulong ullAvailExtendedVirtual;
    }

    /// <summary>시스템 전체 CPU 시간(유휴/커널/사용자)을 100ns 단위 FILETIME으로 돌려준다.</summary>
    [DllImport("kernel32.dll", SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    public static extern bool GetSystemTimes(
        out FILETIME lpIdleTime, out FILETIME lpKernelTime, out FILETIME lpUserTime);

    /// <summary>물리/가상 메모리 및 페이지 파일 상태를 조회한다.</summary>
    [DllImport("kernel32.dll", SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    public static extern bool GlobalMemoryStatusEx(ref MEMORYSTATUSEX lpBuffer);
}
