using System;
using System.Collections.Generic;
using global::System.IO;
using global::System.Linq;
using OptiCore.Models.System;

namespace OptiCore.Services.System;

/// <summary>셰이더 캐시 스캔/정리 서비스 (v3.4.0_gamma).</summary>
public sealed class ShaderCacheCleanerService
{
    /// <summary>8대 경로 스캔. 실재 경로만 집계.</summary>
    public ShaderCacheScanResult Scan(IProgress<double>? progress = null)
    {
        var result = new ShaderCacheScanResult();
        var paths = ShaderCachePathCatalog.All;
        int available = 0;
        double totalMb = 0;

        foreach (var info in paths)
        {
            if (!info.IsAvailable) continue;
            available++;
            result.TotalPathsFound++;

            try
            {
                var dirInfo = new DirectoryInfo(info.Path);
                foreach (var file in dirInfo.EnumerateFiles("*", SearchOption.AllDirectories))
                {
                    result.TotalFilesScanned++;
                    try { totalMb += file.Length / (1024.0 * 1024.0); }
                    catch { /* 크기 조회 실패 — 무시 */ }
                }
            }
            catch (DirectoryNotFoundException) { /* 스캔 중 사라짐 */ }
            catch (UnauthorizedAccessException) { result.FailedPaths.Add(info.Path); }
            catch (IOException) { result.FailedPaths.Add(info.Path); }

            progress?.Report((double)available / paths.Count);
        }

        result.TotalSizeBeforeMb = totalMb;
        result.TotalSizeAfterMb = totalMb;
        return result;
    }

    /// <summary>8대 경로 정리. 잠금/권한 예외는 집계 후 계속.</summary>
    public ShaderCacheScanResult Clean(IProgress<double>? progress = null)
    {
        var result = new ShaderCacheScanResult();
        var paths = ShaderCachePathCatalog.All.Where(p => p.IsAvailable).ToList();
        int idx = 0;
        double totalBefore = 0;
        double totalDeleted = 0;

        foreach (var info in paths)
        {
            idx++;
            result.TotalPathsFound++;

            try
            {
                var dirInfo = new DirectoryInfo(info.Path);
                foreach (var file in dirInfo.EnumerateFiles("*", SearchOption.AllDirectories))
                {
                    result.TotalFilesScanned++;
                    long len = 0;
                    try { len = file.Length; } catch { }
                    double mb = len / (1024.0 * 1024.0);
                    totalBefore += mb;

                    try
                    {
                        file.Delete();
                        result.DeletedFiles++;
                        totalDeleted += mb;
                    }
                    catch (IOException) { result.SkippedLockedFiles++; }
                    catch (UnauthorizedAccessException) { result.SkippedLockedFiles++; }
                    catch { result.FailedPaths.Add(file.FullName); }
                }
            }
            catch (DirectoryNotFoundException) { }
            catch (UnauthorizedAccessException) { result.FailedPaths.Add(info.Path); }
            catch (IOException) { result.FailedPaths.Add(info.Path); }

            progress?.Report((double)idx / paths.Count);
        }

        result.TotalSizeBeforeMb = totalBefore;
        result.TotalSizeAfterMb = Math.Max(0, totalBefore - totalDeleted);
        return result;
    }
}