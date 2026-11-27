using System.Text.Json.Serialization;

namespace OptiCore.Models.DTOs;

/// <summary>
/// 대시보드/OSD가 표시하는 한 시점의 시스템 상태 스냅샷. Python v2.2.1 <c>models.SystemStats</c> 대응.
/// </summary>
public sealed record SystemStats
{
    [JsonPropertyName("cpu_percent")] public double CpuPercent { get; init; }
    [JsonPropertyName("ram_percent")] public double RamPercent { get; init; }
    [JsonPropertyName("ram_used_mb")] public long RamUsedMb { get; init; }
    [JsonPropertyName("ram_total_mb")] public long RamTotalMb { get; init; }
    [JsonPropertyName("ram_available_mb")] public long RamAvailableMb { get; init; }

    [JsonPropertyName("timestamp")]
    public string Timestamp { get; init; } = DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss");

    /// <summary>Python v2.2.1 프로퍼티 <c>ram_used_gb</c> 대응(소수점 2자리 반올림).</summary>
    [JsonIgnore]
    public double RamUsedGb => Math.Round(RamUsedMb / 1024.0, 2);

    /// <summary>Python v2.2.1 프로퍼티 <c>ram_total_gb</c> 대응(소수점 2자리 반올림).</summary>
    [JsonIgnore]
    public double RamTotalGb => Math.Round(RamTotalMb / 1024.0, 2);
}
