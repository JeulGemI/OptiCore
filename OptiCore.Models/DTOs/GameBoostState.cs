using System.Text.Json.Serialization;

namespace OptiCore.Models.DTOs;

/// <summary>
/// 현재 진행 중인 게임 부스트 세션의 실시간 상태.
/// Python v2.2.1 <c>models.GameBoostState</c> 대응.
/// </summary>
/// <remarks>
/// 세션 수명 동안 필드가 계속 갱신되므로 <c>record</c>가 아니라 <c>class</c>로 둔다
/// (Python 원본도 mutable dataclass).
/// </remarks>
public sealed class GameBoostState
{
    [JsonPropertyName("active")] public bool Active { get; set; }
    [JsonPropertyName("pid")] public int? Pid { get; set; }
    [JsonPropertyName("name")] public string Name { get; set; } = string.Empty;
    [JsonPropertyName("profile_name")] public string ProfileName { get; set; } = string.Empty;
    [JsonPropertyName("started_at")] public string StartedAt { get; set; } = string.Empty;

    [JsonPropertyName("frozen")] public List<FrozenProcess> Frozen { get; set; } = new();
    [JsonPropertyName("deprioritized")] public List<FrozenProcess> Deprioritized { get; set; } = new();

    [JsonPropertyName("original_affinity")] public List<int> OriginalAffinity { get; set; } = new();

    [JsonPropertyName("pcore_applied")] public bool PcoreApplied { get; set; }
    [JsonPropertyName("timer_applied")] public bool TimerApplied { get; set; }
    [JsonPropertyName("mmcss_applied")] public bool MmcssApplied { get; set; }
    [JsonPropertyName("power_scheme_applied")] public bool PowerSchemeApplied { get; set; }

    /// <summary>백업해 둔 원래 전원 플랜 GUID. Disengage 시 이 값으로 정확히 원복한다.</summary>
    [JsonPropertyName("original_power_scheme_guid")] public string OriginalPowerSchemeGuid { get; set; } = string.Empty;

    /// <summary>종료 감지 후 유예(grace period) 대기 중 여부.</summary>
    [JsonPropertyName("exiting")] public bool Exiting { get; set; }

    /// <summary>Engage 단계에서 남긴 사람이 읽는 진행 메모.</summary>
    [JsonPropertyName("notes")] public List<string> Notes { get; set; } = new();
}
