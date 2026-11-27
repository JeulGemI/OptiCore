using System;
using System.Collections.Generic;
using System.IO;

namespace OptiCore.Models.System;

/// <summary>셰이더 캐시 경로 한 건의 정보.</summary>
public sealed record ShaderCachePathInfo(
    string Label,
    string Path,
    bool IsAvailable);

/// <summary>셰이더 캐시 스캔/정리 결과 집계 (v3.4.0_gamma).</summary>
public sealed class ShaderCacheScanResult
{
    public int TotalPathsFound { get; set; }
    public int TotalFilesScanned { get; set; }
    public double TotalSizeBeforeMb { get; set; }
    public double TotalSizeAfterMb { get; set; }
    public int DeletedFiles { get; set; }
    public int SkippedLockedFiles { get; set; }
    public List<string> FailedPaths { get; init; } = new();

    /// <summary>삭제된 총 바이트(추정).</summary>
    public double FreedMb => Math.Max(0, TotalSizeBeforeMb - TotalSizeAfterMb);
}

/// <summary>8대 셰이더 캐시 표준 경로 카탈로그.</summary>
public static class ShaderCachePathCatalog
{
    public static readonly IReadOnlyList<ShaderCachePathInfo> All = BuildAll();

    private static List<ShaderCachePathInfo> BuildAll()
    {
        string local = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);
        var list = new List<ShaderCachePathInfo>
        {
            Make("DirectX 셰이더 캐시", Path.Combine(local, "D3DSCache")),
            Make("NVIDIA DX 캐시",      Path.Combine(local, "NVIDIA", "DXCache")),
            Make("NVIDIA GL 캐시",      Path.Combine(local, "NVIDIA", "GLCache")),
            Make("NVIDIA NV 캐시",      Path.Combine(local, "NVIDIA Corporation", "NV_Cache")),
            Make("AMD DX 캐시",         Path.Combine(local, "AMD", "DxCache")),
            Make("AMD DXC 캐시",        Path.Combine(local, "AMD", "DxcCache")),
            Make("AMD GL 캐시",         Path.Combine(local, "AMD", "GLCache")),
            Make("Intel 셰이더 캐시",   Path.Combine(local, "Intel", "ShaderCache")),
        };
        return list;
    }

    private static ShaderCachePathInfo Make(string label, string path)
        => new(label, path, Directory.Exists(path));
}
