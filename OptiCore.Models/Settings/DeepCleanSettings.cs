using System.Text.Json.Serialization;

namespace OptiCore.Models.Settings;

/// <summary>
/// <c>optimizer_settings.json</c>의 <c>deep_clean</c> 노드.
/// Python v2.2.1 <c>config.DEFAULT_SETTINGS["deep_clean"]</c>과 1:1 대응.
/// </summary>
public sealed class DeepCleanSettings
{
    [JsonPropertyName("standby_auto_flush_enabled")] public bool StandbyAutoFlushEnabled { get; set; }
    [JsonPropertyName("standby_auto_flush_ram_threshold_pct")] public int StandbyAutoFlushRamThresholdPct { get; set; } = 85;

    /// <summary>1단계: 80% 이상 시 게이지 색상 전환(주의).</summary>
    [JsonPropertyName("standby_auto_flush_caution_pct")] public int StandbyAutoFlushCautionPct { get; set; } = 80;

    /// <summary>2단계: 90% 이상 시 경고음 + 선제 대기 메모리 플러시.</summary>
    [JsonPropertyName("standby_auto_flush_warning_pct")] public int StandbyAutoFlushWarningPct { get; set; } = 90;

    /// <summary>3단계: 95% 이상 시 비상 딥 클린.</summary>
    [JsonPropertyName("standby_auto_flush_critical_pct")] public int StandbyAutoFlushCriticalPct { get; set; } = 95;

    /// <summary>경고/위험 조치 간 최소 간격(초). 기본 180초(3분).</summary>
    [JsonPropertyName("standby_auto_flush_cooldown_sec")] public int StandbyAutoFlushCooldownSec { get; set; } = 180;
}
