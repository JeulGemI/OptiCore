using System.Text.Json.Serialization;

namespace OptiCore.Models.Settings;

/// <summary>
/// v2.1.0 이전의 자동 스케줄링 설정. v2.2.0 이후 실제 사용 경로가 사라졌으나
/// v2.2.1 설정 파일과의 스키마 호환을 위해 남겨둔다.
/// </summary>
public sealed class AutoScheduleSettings
{
    [JsonPropertyName("enabled")] public bool Enabled { get; set; }
    [JsonPropertyName("idle_minutes")] public int IdleMinutes { get; set; } = 10;
    [JsonPropertyName("ram_threshold_pct")] public int RamThresholdPct { get; set; } = 85;
}
