using System.Text.Json.Serialization;

namespace OptiCore.Models.DTOs;

/// <summary>
/// [v3.1.0 / v3.2.0 대비] 실시간 하드웨어 계측 통합 스냅샷.
/// </summary>
/// <remarks>
/// v3.0.0에서는 <c>IHardwareMonitor</c> 구현이 이 DTO를 <c>IObservable&lt;HardwareSnapshot&gt;</c>로
/// 흘려보내고, 대시보드와 <c>OsdWindow</c> 두 구독자가 소비한다.
/// v3.1.0의 4모서리 HUD 카드, RAM 다중 임계치(80/90/95%), v3.2.0의 원형 링 게이지가
/// 이 스냅샷 하나에서 파생되도록 필드를 미리 넉넉히 잡아둔다.
/// </remarks>
public sealed record HardwareSnapshot
{
    [JsonPropertyName("cpu_percent")] public double CpuPercent { get; init; }
    [JsonPropertyName("ram_percent")] public double RamPercent { get; init; }
    [JsonPropertyName("ram_used_mb")] public long RamUsedMb { get; init; }
    [JsonPropertyName("ram_total_mb")] public long RamTotalMb { get; init; }
    [JsonPropertyName("ram_available_mb")] public long RamAvailableMb { get; init; }

    /// <summary>
    /// 가상 메모리(Commit Charge) 사용률 근사치(%). 대시보드 게이지가 사용한다.
    /// Python v2.2.1 <c>refresh_dashboard_gauges()</c>의 계산식을 그대로 승계한다.
    /// </summary>
    [JsonPropertyName("commit_percent")] public double CommitPercent { get; init; }

    /// <summary>GPU 정보는 NVML 미설치 환경에서 <c>null</c>이다.</summary>
    [JsonPropertyName("gpu")] public GpuSnapshot? Gpu { get; init; }

    [JsonPropertyName("timestamp")]
    public string Timestamp { get; init; } = DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss");
}

/// <summary>
/// <see cref="HardwareSnapshot"/>의 GPU 부분. Python v2.2.1 <c>core.scanner.scan_gpu_info()</c>의
/// 반환 dict를 DTO로 승격한 것.
/// </summary>
public sealed record GpuSnapshot
{
    [JsonPropertyName("gpu_name")] public string GpuName { get; init; } = string.Empty;
    [JsonPropertyName("total_mb")] public double TotalMb { get; init; }
    [JsonPropertyName("used_mb")] public double UsedMb { get; init; }
    [JsonPropertyName("free_mb")] public double FreeMb { get; init; }

    /// <summary>[v3.4.0_delta] GPU 온도(°C). NVML 미지원 시 -1.</summary>
    [JsonPropertyName("temperature_celsius")] public int TemperatureCelsius { get; init; } = -1;

    /// <summary>[v3.4.0_delta] GPU 사용률(%). NVML 미지원 시 -1.</summary>
    [JsonPropertyName("utilization_percent")] public int UtilizationPercent { get; init; } = -1;

    /// <summary>VRAM 사용량 상위 프로세스 목록(최대 5개). 순서는 사용량 내림차순.</summary>
    [JsonPropertyName("top_processes")] public IReadOnlyList<GpuProcessUsage> TopProcesses { get; init; }
        = Array.Empty<GpuProcessUsage>();
}

/// <summary>VRAM을 점유한 프로세스 한 건.</summary>
public sealed record GpuProcessUsage
{
    [JsonPropertyName("name")] public string Name { get; init; } = string.Empty;
    [JsonPropertyName("used_mb")] public double UsedMb { get; init; }
}
