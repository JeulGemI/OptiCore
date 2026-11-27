using System.Text.Json.Serialization;

namespace OptiCore.Models.DTOs;

/// <summary>
/// '포스트 게임 딥 클린' 4단계 파이프라인 실행 결과 요약.
/// Python v2.2.1 <c>models.DeepCleanReport</c> 대응.
/// </summary>
public sealed record DeepCleanReport
{
    /// <summary>1) 잔여 워킹셋 정돈 대상 개수.</summary>
    [JsonPropertyName("residual_trim_count")] public int ResidualTrimCount { get; init; }

    /// <summary>2) 시스템 대기 메모리 플러시 성공 여부.</summary>
    [JsonPropertyName("standby_flush_ok")] public bool StandbyFlushOk { get; init; }
    [JsonPropertyName("standby_flush_message")] public string StandbyFlushMessage { get; init; } = string.Empty;

    /// <summary>3) 시스템 파일 캐시 워킹셋 정돈 성공 여부.</summary>
    [JsonPropertyName("file_cache_trim_ok")] public bool FileCacheTrimOk { get; init; }
    [JsonPropertyName("file_cache_trim_message")] public string FileCacheTrimMessage { get; init; } = string.Empty;

    /// <summary>4) [항상 정리] 태그 대상 정돈 개수.</summary>
    [JsonPropertyName("tagged_trim_count")] public int TaggedTrimCount { get; init; }

    [JsonPropertyName("ram_before_mb")] public long RamBeforeMb { get; init; }
    [JsonPropertyName("ram_after_mb")] public long RamAfterMb { get; init; }
    [JsonPropertyName("ram_freed_mb")] public long RamFreedMb { get; init; }

    [JsonPropertyName("timestamp")]
    public string Timestamp { get; init; } = DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss");
}
