using System.Runtime.InteropServices;
using OptiCore.Core.Win32;

namespace OptiCore.Core.SystemMetrics;

/// <summary>
/// 물리 메모리/페이지 파일 상태 조회. v2.2.1 core/scanner.py의
/// <c>psutil.virtual_memory()</c> / <c>psutil.swap_memory()</c> 계약을
/// GlobalMemoryStatusEx 기반으로 이식한다.
/// </summary>
/// <remarks>
/// Windows에서 swap_memory()는 페이지 파일(커밋 리밋)에 대응하며,
/// v2.2.1의 Commit Charge 근사식
/// <c>(실사용RAM + 스왑사용) / (총RAM + 총스왑)</c>을 그대로 재현한다.
/// </remarks>
public static class SystemMemoryInfo
{
    /// <summary>물리 메모리 상태(총/여유/사용 MB, 사용률 %).</summary>
    public static (long TotalMb, long AvailMb, long UsedMb, double Percent) GetPhysical()
    {
        var status = NewStatus();
        if (!Kernel32Extras.GlobalMemoryStatusEx(ref status))
        {
            return (0, 0, 0, 0.0);
        }

        long totalMb = (long)(status.ullTotalPhys / (1024UL * 1024UL));
        long availMb = (long)(status.ullAvailPhys / (1024UL * 1024UL));
        long usedMb = totalMb - availMb;
        double percent = totalMb > 0 ? usedMb * 100.0 / totalMb : 0.0;
        return (totalMb, availMb, usedMb, percent);
    }

    /// <summary>페이지 파일(커밋 리밋) 상태(총/사용 MB).</summary>
    public static (long TotalMb, long UsedMb) GetPageFile()
    {
        var status = NewStatus();
        if (!Kernel32Extras.GlobalMemoryStatusEx(ref status))
        {
            return (0, 0);
        }

        long totalMb = (long)(status.ullTotalPageFile / (1024UL * 1024UL));
        long availMb = (long)(status.ullAvailPageFile / (1024UL * 1024UL));
        long usedMb = totalMb - availMb;
        return (totalMb, usedMb);
    }

    private static Kernel32Extras.MEMORYSTATUSEX NewStatus()
        => new() { dwLength = (uint)Marshal.SizeOf<Kernel32Extras.MEMORYSTATUSEX>() };
}
