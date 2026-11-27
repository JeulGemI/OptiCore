using System.Text.Json.Serialization;
using OptiCore.Models.Enums;

namespace OptiCore.Models.DTOs;

/// <summary>
/// '프로세스 &amp; 정책' 탭의 한 행. 등급 뷰어 + 커스텀 태그를 함께 담는다.
/// Python v2.2.1 <c>models.ProcessClassification</c> 대응.
/// </summary>
/// <remarks>
/// 태그는 <c>optimizer_settings["process_tags"]</c>에서 UI가 병합한다.
/// 이 DTO는 <c>core.scanner.list_classified_processes()</c>의 반환값이므로 스캐너가 태그를 직접 알지 못한다.
/// </remarks>
public sealed record ProcessClassification
{
    [JsonPropertyName("pid")] public int Pid { get; init; }
    [JsonPropertyName("name")] public string Name { get; init; } = string.Empty;
    [JsonPropertyName("memory_mb")] public double MemoryMb { get; init; }
    [JsonPropertyName("exe_path")] public string ExePath { get; init; } = string.Empty;
    [JsonPropertyName("tier")] public ProcessTier Tier { get; init; } = ProcessTier.Tier1;

    /// <summary>
    /// <see cref="ProcessTag"/> 또는 <c>null</c>(태그 없음).
    /// Python 원본은 빈 문자열로 "태그 없음"을 표현했으나, C#에서는 nullable enum이 더 안전하다.
    /// </summary>
    [JsonPropertyName("tag")] public ProcessTag? Tag { get; init; }
}
