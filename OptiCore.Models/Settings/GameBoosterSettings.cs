using System.Text.Json.Serialization;

namespace OptiCore.Models.Settings;

/// <summary>
/// <c>optimizer_settings.json</c>의 <c>game_booster</c> 노드.
/// Python v2.2.1 <c>config.DEFAULT_SETTINGS["game_booster"]</c>와 1:1 대응.
/// </summary>
/// <remarks>
/// 이 클래스는 "설정 파일 표현"이고, 런타임 시 <c>DTOs.GameBoostOptions</c>로 변환되어
/// 서비스 계층에 전달된다. 두 표현을 나눠 두는 이유는 (1) UI가 파일을 직접 만지지 않게 하고
/// (2) 서비스가 JSON 속성을 알 필요가 없게 하기 위함이다.
/// </remarks>
public sealed class GameBoosterSettings
{
    /// <summary>[v2.2.0] 상시 감시 스위치.</summary>
    [JsonPropertyName("always_watch")] public bool AlwaysWatch { get; set; }

    /// <summary>감시 폴링 주기(5초 미만으로 내려가지 않음).</summary>
    [JsonPropertyName("poll_interval_sec")] public int PollIntervalSec { get; set; } = 5;

    [JsonPropertyName("stabilize_priority")] public bool StabilizePriority { get; set; } = true;

    /// <summary>켜도 Above Normal 을 넘지 않음.</summary>
    [JsonPropertyName("allow_above_normal")] public bool AllowAboveNormal { get; set; }

    [JsonPropertyName("mmcss_games")] public bool MmcssGames { get; set; } = true;

    /// <summary>비우면 기본 목록 사용.</summary>
    [JsonPropertyName("background_apps")] public List<string> BackgroundApps { get; set; } = new();

    /// <summary>[v3.2.0] 게임 감지 알림을 표시하지 않을 exe 이름 목록.</summary>
    [JsonPropertyName("suppressed_game_detection")]
    public List<string> SuppressedGameDetection { get; set; } = new();
}
