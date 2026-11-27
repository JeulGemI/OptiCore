using System.Text.Json.Serialization;

namespace OptiCore.Models.DTOs;

/// <summary>[v3.5.0_gamma] G-1 — GPU 바인딩/HAGS 상태 DTO.</summary>
public sealed class GpuBindingStatusDto
{
    [JsonPropertyName("hags_state")] public string HagsState { get; init; } = "미지원";
    [JsonPropertyName("hags_raw")] public int HagsRaw { get; init; } = -1;
    [JsonPropertyName("total_profiles")] public int TotalProfiles { get; init; }
    [JsonPropertyName("bound_count")] public int BoundCount { get; init; }
    [JsonPropertyName("running_count")] public int RunningCount { get; init; }
    [JsonPropertyName("path_unknown")] public int PathUnknown { get; init; }
}