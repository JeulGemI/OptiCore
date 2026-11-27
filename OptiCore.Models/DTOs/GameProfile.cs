using System.Text.Json.Serialization;

namespace OptiCore.Models.DTOs;

/// <summary>
/// 사용자가 미리 등록해 둔 게임 한 개의 설정.
/// v3.0.4: 백그라운드 일시 정지(NtSuspendProcess) 폐기. I/O 억제 + 알림 차단으로 대체.
/// </summary>
public sealed class GameProfile
{
    [JsonPropertyName("exe_name")] public string ExeName { get; set; } = string.Empty;
    [JsonPropertyName("display_name")] public string DisplayName { get; set; } = string.Empty;
    [JsonPropertyName("enabled")] public bool Enabled { get; set; } = true;
    [JsonPropertyName("high_performance_power")] public bool HighPerformancePower { get; set; } = true;
    [JsonPropertyName("timer_1ms")] public bool Timer1Ms { get; set; } = true;

    /// <summary>[v3.0.4] 백그라운드 대상 앱의 디스크 I/O 우선순위를 Low로 낮춰 스터터링 방어.</summary>
    [JsonPropertyName("throttle_background_io")] public bool ThrottleBackgroundIo { get; set; } = true;

    /// <summary>[v3.0.4] 게임 중 Windows 알림(토스트)을 차단.</summary>
    [JsonPropertyName("block_windows_notifications")] public bool BlockWindowsNotifications { get; set; } = true;

    [JsonPropertyName("pcore_affinity")] public bool PcoreAffinity { get; set; }
    [JsonPropertyName("auto_ram_reclaim_on_exit")] public bool AutoRamReclaimOnExit { get; set; } = true;
    [JsonPropertyName("enable_qos")] public bool EnableQos { get; set; }

    /// <summary>[v3.5.0_delta] 실행 파일 전체 경로. D-1 스캔 결과 및 D-2 실행·폴더 열기용.</summary>
    [JsonPropertyName("exe_path")] public string ExePath { get; set; } = string.Empty;

    /// <summary>[v3.5.0_delta-2] 게임 실행 시 상위 런처 종류. exe 직접 실행은 안티치트 위반 위험.</summary>
    [JsonPropertyName("launcher_kind")]
    [global::System.Text.Json.Serialization.JsonConverter(typeof(global::System.Text.Json.Serialization.JsonStringEnumConverter))]
    public OptiCore.Models.Enums.LauncherKind LauncherKind { get; set; } = OptiCore.Models.Enums.LauncherKind.Direct;

    /// <summary>[v3.5.0_delta-2] 런처별 실행 식별자 (Steam AppID / Riot product code / Battle.net product).</summary>
    [JsonPropertyName("launcher_id")] public string LauncherId { get; set; } = string.Empty;

    public bool Matches(string? processName)
        => !string.IsNullOrEmpty(ExeName)
           && string.Equals(processName ?? string.Empty, ExeName, StringComparison.OrdinalIgnoreCase);
}
