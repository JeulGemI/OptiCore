using System.Text.Json.Serialization;

namespace OptiCore.Models.DTOs;

/// <summary>
/// 제거 후보 AppX 패키지 한 건. v2.2.1 <c>features.debloat.list_installed_appx()</c>가
/// 반환하던 <c>(label, full_name)</c> 튜플을 DTO로 승격한 것.
/// </summary>
public sealed record AppxPackage
{
    /// <summary>사용자에게 표시할 이름(예: "Cortana").</summary>
    [JsonPropertyName("label")] public string Label { get; init; } = string.Empty;

    /// <summary>PowerShell에 그대로 넘길 PackageFullName.</summary>
    [JsonPropertyName("full_name")] public string FullName { get; init; } = string.Empty;
}
