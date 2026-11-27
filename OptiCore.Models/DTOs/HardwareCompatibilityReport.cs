using System.Collections.Generic;
using System.Text.Json.Serialization;

namespace OptiCore.Models.DTOs;

/// <summary>[v3.5.0_gamma] G-2 — 하드웨어 사양 + 게임 호환성 결과.</summary>
public sealed class HardwareCompatibilityReport
{
    [JsonPropertyName("cpu_threads")] public int CpuThreads { get; init; }
    [JsonPropertyName("ram_gb_actual")] public double RamGbActual { get; init; }
    [JsonPropertyName("ram_gb_spec")] public int RamGbSpec { get; init; }
    [JsonPropertyName("gpu_name")] public string GpuName { get; init; } = string.Empty;
    [JsonPropertyName("vram_gb")] public double VramGb { get; init; }
    [JsonPropertyName("free_disk_gb")] public double FreeDiskGb { get; init; }
    [JsonPropertyName("os_build")] public string OsBuild { get; init; } = string.Empty;
    [JsonPropertyName("tier_label")] public string TierLabel { get; init; } = string.Empty;
    [JsonPropertyName("games")] public IReadOnlyList<GameCompatibilityEntry> Games { get; init; }
        = global::System.Array.Empty<GameCompatibilityEntry>();
}

/// <summary>게임 1건 호환성 판정.</summary>
public sealed class GameCompatibilityEntry
{
    [JsonPropertyName("name")] public string Name { get; init; } = string.Empty;
    [JsonPropertyName("verdict")] public string Verdict { get; init; } = "unknown";
    [JsonPropertyName("req_ram_gb")] public int ReqRamGb { get; init; }
    [JsonPropertyName("req_vram_gb")] public int ReqVramGb { get; init; }
}

/// <summary>5대 게임 사양 프리셋.</summary>
public static class GameSpecPresets
{
    public static readonly IReadOnlyList<(string Name, int MinRam, int RecRam, int MinVram, int RecVram)> Games
        = new[]
        {
            ("리그 오브 레전드 (LoL)",     4,  8,  1, 2),
            ("발로란트 (VALORANT)",        4,  8,  1, 2),
            ("오버워치 2 (Overwatch 2)",   6, 16,  2, 4),
            ("배틀그라운드 (PUBG)",         8, 16,  3, 6),
            ("사이버펑크 2077 (AAA)",      8, 16,  6, 8),
        };
}
