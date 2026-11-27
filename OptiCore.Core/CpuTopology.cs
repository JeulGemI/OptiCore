using System.Runtime.InteropServices;

namespace OptiCore.Core;

/// <summary>
/// 논리 프로세서별 (index, core_index, efficiency_class) 정보.
/// v2.2.1 core/win32.get_cpu_set_info 이식.
/// </summary>
public sealed record CpuSetRecord(byte LogicalIndex, byte CoreIndex, byte EfficiencyClass, ushort Group);

/// <summary>
/// 하이브리드 CPU(P-Core / E-Core) 탐지. Windows가 알려주는 EfficiencyClass 값을 그대로 읽어
/// 추측하지 않는다. v2.2.1 core/win32.py의 CPU Set 관련 함수 4종 이식.
/// </summary>
public static class CpuTopology
{
    private const int CpuSetInformationType = 0;
    private const int CpuSetRecordMinSize = 20;

    [DllImport("kernel32.dll", SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool GetSystemCpuSetInformation(
        IntPtr buffer, uint bufferLength, out uint returnedLength, IntPtr process, uint flags);

    /// <summary>논리 프로세서별 CPU Set 정보를 나열한다. 조회 실패 시 빈 배열.</summary>
    public static IReadOnlyList<CpuSetRecord> GetCpuSetInfo()
    {
        try
        {
            if (!GetSystemCpuSetInformation(IntPtr.Zero, 0, out uint needed, IntPtr.Zero, 0) || needed == 0)
            {
                return Array.Empty<CpuSetRecord>();
            }

            IntPtr buf = Marshal.AllocHGlobal((int)needed);
            try
            {
                if (!GetSystemCpuSetInformation(buf, needed, out uint returned, IntPtr.Zero, 0))
                {
                    return Array.Empty<CpuSetRecord>();
                }

                var results = new List<CpuSetRecord>();
                int offset = 0;
                int total = (int)returned;
                while (offset + CpuSetRecordMinSize <= total)
                {
                    int recSize = Marshal.ReadInt32(buf, offset);
                    int recType = Marshal.ReadInt32(buf, offset + 4);
                    if (recSize <= 0 || offset + recSize > total) break;
                    if (recType == CpuSetInformationType)
                    {
                        byte logical = Marshal.ReadByte(buf, offset + 14);
                        byte core = Marshal.ReadByte(buf, offset + 15);
                        byte efficiency = Marshal.ReadByte(buf, offset + 18);
                        ushort group = (ushort)Marshal.ReadInt16(buf, offset + 12);
                        results.Add(new CpuSetRecord(logical, core, efficiency, group));
                    }
                    offset += recSize;
                }
                return results;
            }
            finally
            {
                Marshal.FreeHGlobal(buf);
            }
        }
        catch
        {
            return Array.Empty<CpuSetRecord>();
        }
    }

    /// <summary>P-Core / E-Core 가 섞인 하이브리드 CPU 인지 판정한다.</summary>
    public static bool IsHybridCpu()
    {
        var info = GetCpuSetInfo();
        if (info.Count == 0) return false;
        return info.Select(r => r.EfficiencyClass).Distinct().Count() > 1;
    }

    /// <summary>
    /// P-Core(성능 코어)에 해당하는 논리 프로세서 번호 목록.
    /// 하이브리드가 아니면 빈 배열을 돌려준다(바인딩할 이유 없음).
    /// </summary>
    public static IReadOnlyList<int> GetPerformanceCoreIds()
    {
        var info = GetCpuSetInfo();
        if (info.Count == 0) return Array.Empty<int>();
        var classes = info.Select(r => r.EfficiencyClass).Distinct().ToList();
        if (classes.Count <= 1) return Array.Empty<int>();
        byte best = classes.Max();
        return info.Where(r => r.EfficiencyClass == best)
                   .Select(r => (int)r.LogicalIndex)
                   .Distinct()
                   .OrderBy(i => i)
                   .ToList();
    }

    /// <summary>설정 화면에 보여줄 CPU 구성 요약 문자열.</summary>
    public static string DescribeTopology()
    {
        var info = GetCpuSetInfo();
        if (info.Count == 0)
        {
            return "CPU 코어 구성을 조회할 수 없습니다 (Windows 10 미만이거나 조회 실패).";
        }
        var classes = info.Select(r => r.EfficiencyClass).Distinct().OrderByDescending(c => c).ToList();
        if (classes.Count <= 1)
        {
            return $"동종 코어 CPU (논리 프로세서 {info.Count}개) — P-Core 바인딩이 필요하지 않습니다.";
        }
        var pCores = GetPerformanceCoreIds();
        int eCount = info.Count - pCores.Count;
        return $"하이브리드 CPU 감지 — 논리 프로세서 {info.Count}개 (P-Core {pCores.Count}개 / E-Core {eCount}개)\n" +
               $"P-Core 번호: [{string.Join(", ", pCores)}]";
    }
}
