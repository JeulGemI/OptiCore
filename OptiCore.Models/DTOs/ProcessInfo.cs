using System.Text.Json.Serialization;

namespace OptiCore.Models.DTOs;

/// <summary>
/// 스캔/부스트 대상 프로세스 한 건. Python v2.2.1 <c>models.ProcessInfo</c> 대응.
/// </summary>
/// <remarks>
/// v2.2.1 Python에서 익명 튜플 <c>(pid, name, 값)</c>을 대체하기 위해 도입된 DTO로,
/// C# 이식 시점에도 런타임 전용이다(설정 파일에 저장되지 않음).
/// </remarks>
public sealed record ProcessInfo
{
    [JsonPropertyName("pid")] public int Pid { get; init; }
    [JsonPropertyName("name")] public string Name { get; init; } = string.Empty;

    /// <summary>물리 메모리 점유량(RSS, MB).</summary>
    [JsonPropertyName("memory_mb")] public double MemoryMb { get; init; }

    /// <summary>
    /// 논리 코어 수로 정규화된 CPU 사용률(%).
    /// <para>
    /// ⚠️ v2.2.1 Python에서는 <c>config.CPU_CORE_COUNT</c> 상수만 남고 실제 정규화 지점은
    /// 폐기된 상태다(무차별 스캔 자체가 v2.2.0에서 삭제됨). 이 필드는 DTO 계약 유지를 위해
    /// 남겨두며, C# 이식 시점에도 실측 경로가 없으면 0으로 채워둔다.
    /// </para>
    /// </summary>
    [JsonPropertyName("cpu_percent")] public double CpuPercent { get; init; }

    [JsonPropertyName("exe_path")] public string ExePath { get; init; } = string.Empty;

    public override string ToString() => $"{Name} (PID {Pid})";
}
