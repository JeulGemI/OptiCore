using System.Text.Json.Serialization;

namespace OptiCore.Models.DTOs;

/// <summary>
/// 성능 &amp; 게이밍 튜닝 항목 하나를 설명하는 메타데이터. Python v2.2.1 <c>models.TweakProfile</c> 대응.
/// </summary>
public sealed record TweakProfile
{
    /// <summary><c>applied_tweaks</c>에 기록되는 식별자.</summary>
    [JsonPropertyName("key")] public string Key { get; init; } = string.Empty;

    [JsonPropertyName("label")] public string Label { get; init; } = string.Empty;
    [JsonPropertyName("description")] public string Description { get; init; } = string.Empty;
    [JsonPropertyName("requires_admin")] public bool RequiresAdmin { get; init; } = true;
    [JsonPropertyName("requires_reboot")] public bool RequiresReboot { get; init; }

    /// <summary>'원클릭 순정 복원'으로 되돌릴 수 있는지 여부.</summary>
    [JsonPropertyName("reversible")] public bool Reversible { get; init; } = true;

    [JsonPropertyName("applied")] public bool Applied { get; init; }
}
