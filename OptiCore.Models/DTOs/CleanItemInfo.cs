using System.Text.Json.Serialization;

namespace OptiCore.Models.DTOs;

/// <summary>
/// 추가 정리 대상 폴더 한 건. v2.2.1 <c>ui.extended_tabs._on_extra_clean_scan_done()</c>이
/// 다루던 <c>(label, path, need_admin, files, size)</c> 튜플을 DTO로 승격한 것.
/// </summary>
public sealed record CleanItemInfo
{
    [JsonPropertyName("label")] public string Label { get; init; } = string.Empty;
    [JsonPropertyName("path")] public string Path { get; init; } = string.Empty;
    [JsonPropertyName("need_admin")] public bool NeedAdmin { get; init; }

    /// <summary>스캔 시점의 대상 파일 절대 경로 목록. 실제 정리 시 이 목록을 순회한다.</summary>
    [JsonPropertyName("files")] public IReadOnlyList<string> Files { get; init; } = Array.Empty<string>();

    /// <summary>스캔 시점의 총 용량(바이트).</summary>
    [JsonPropertyName("size_bytes")] public long SizeBytes { get; init; }

    /// <summary>표시용 MB 값(소수점 1자리).</summary>
    [JsonIgnore]
    public double SizeMb => Math.Round(SizeBytes / 1024.0 / 1024.0, 1);
}
