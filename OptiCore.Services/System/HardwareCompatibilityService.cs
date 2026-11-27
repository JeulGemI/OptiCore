using System;
using System.Collections.Generic;
using System.IO;
using OptiCore.Core.SystemMetrics;
using OptiCore.Models.DTOs;
using OptiCore.Services.Hardware;

namespace OptiCore.Services.System;

/// <summary>[v3.5.0_gamma] G-2 — 하드웨어 사양 + 5대 게임 호환성 진단.</summary>
public sealed class HardwareCompatibilityService
{
    private readonly NvmlGpuService _gpuService = new();

    public HardwareCompatibilityReport Evaluate()
    {
        // CPU (논리 프로세서만, 물리 코어 정보 없음)
        int cpuThreads = Environment.ProcessorCount;

        // RAM (15.6GB → 16GB 규격 보정)
        var (totalMb, _, usedMb, _) = SystemMemoryInfo.GetPhysical();
        double ramGbActual = Math.Round(totalMb / 1024.0, 1);
        int ramGbSpec = ramGbActual >= 15.0 ? 16 :
                        ramGbActual >= 7.0 ? 8 :
                        ramGbActual >= 11.0 ? 12 :
                        ramGbActual >= 3.0 ? 4 : (int)Math.Floor(ramGbActual);

        // GPU (NVML)
        string gpuName = "(감지 안 됨)";
        double vramGb = 0;
        try
        {
            var gpu = _gpuService.Query();
            if (gpu is not null)
            {
                gpuName = gpu.Name;
                vramGb = Math.Round(gpu.TotalVramBytes / 1024.0 / 1024.0 / 1024.0, 1);
            }
        }
        catch { }

        // 디스크 (C 드라이브)
        double freeDiskGb = 0;
        try
        {
            var di = new DriveInfo("C");
            freeDiskGb = Math.Round(di.AvailableFreeSpace / 1024.0 / 1024.0 / 1024.0, 1);
        }
        catch { }

        // OS 빌드
        string osBuild = Environment.OSVersion.Version.Build.ToString();

        // 게임별 판정
        var entries = new List<GameCompatibilityEntry>();
        foreach (var (name, minRam, recRam, minVram, recVram) in GameSpecPresets.Games)
        {
            string verdict;
            if (ramGbSpec >= recRam && vramGb >= recVram) verdict = "권장 사양 충족 (쾌적)";
            else if (ramGbSpec >= minRam && vramGb >= minVram) verdict = "최소 사양 충족 (옵션 타협)";
            else verdict = "사양 미달";

            entries.Add(new GameCompatibilityEntry
            {
                Name = name,
                Verdict = verdict,
                ReqRamGb = recRam,
                ReqVramGb = recVram,
            });
        }

        // 종합 등급 (모두 권장이면 "퍼포먼스", 절반 이상이 최소 이상이면 "표준", 아니면 "제한")
        int recCount = 0, minCount = 0;
        foreach (var e in entries)
        {
            if (e.Verdict.Contains("권장")) recCount++;
            else if (e.Verdict.Contains("최소")) minCount++;
        }
        string tierLabel = recCount >= entries.Count
            ? "퍼포먼스 게이밍 PC (FHD~QHD 144Hz+)"
            : recCount >= entries.Count / 2
                ? "표준 게이밍 PC (FHD 60~144Hz)"
                : "제한적 게이밍 PC (FHD 60Hz)";

        return new HardwareCompatibilityReport
        {
            CpuThreads = cpuThreads,
            RamGbActual = ramGbActual,
            RamGbSpec = ramGbSpec,
            GpuName = gpuName,
            VramGb = vramGb,
            FreeDiskGb = freeDiskGb,
            OsBuild = osBuild,
            TierLabel = tierLabel,
            Games = entries,
        };
    }
}