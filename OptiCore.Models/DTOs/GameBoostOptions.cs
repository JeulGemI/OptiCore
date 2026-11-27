using System.Text.Json.Serialization;
using OptiCore.Models.Constants;

namespace OptiCore.Models.DTOs;

/// <summary>
/// 게임 라이프사이클 엔진의 '전역' 동작 방식 설정.
/// <c>optimizer_settings.json</c>의 <c>game_booster</c>에 저장된다.
/// Python v2.2.1 <c>models.GameBoostOptions</c> 대응.
/// </summary>
/// <remarks>
/// [v2.1.0 비침습 원칙] 게임 실행 중 주기적 <c>EmptyWorkingSet</c> 호출은 페이지 폴트를 유발해
/// 스터터를 일으키므로 v2.1.0에서 완전히 제거되었다.
/// [v2.2.0] <c>pre_trim_once</c>(게임 시작 직전 강제 트림)를 완전히 폐기했다.
/// 개별 게임별 항목(고성능 전원/1ms 타이머/백그라운드 동결/P-Core/종료 시 자동 회수)은
/// 이 DTO가 아니라 <see cref="GameProfile"/>이 각각 들고 있다.
/// </remarks>
public sealed record GameBoostOptions
{
    /// <summary>감시 폴링 주기(최소 5초).</summary>
    [JsonPropertyName("poll_interval_sec")] public int PollIntervalSec { get; init; } = 5;

    /// <summary>게임 우선순위를 Normal 로 안정화.</summary>
    [JsonPropertyName("stabilize_priority")] public bool StabilizePriority { get; init; } = true;

    /// <summary>True 여도 Above Normal 을 넘지 않음(High/Realtime 코드 경로 자체가 없음).</summary>
    [JsonPropertyName("allow_above_normal")] public bool AllowAboveNormal { get; init; }

    /// <summary>감시 스레드를 MMCSS "Games" 로 등록.</summary>
    [JsonPropertyName("mmcss_games")] public bool MmcssGames { get; init; } = true;

    /// <summary>
    /// 동결 대상 백그라운드 앱 목록. 비어 있으면 <see cref="GlobalConstants.DefaultBackgroundApps"/> 사용.
    /// Python v2.2.1 <c>game_booster.background_apps</c>의 "비우면 DEFAULT_BACKGROUND_APPS 사용" 계약을 유지한다.
    /// </summary>
    [JsonPropertyName("background_apps")]
    public IReadOnlyList<string> BackgroundApps { get; init; } = Array.Empty<string>();

    /// <summary>비어 있으면 기본 목록으로 대체한 유효 목록을 돌려준다(호출부 단순화용).</summary>
    [JsonIgnore]
    public IReadOnlyList<string> EffectiveBackgroundApps =>
        BackgroundApps.Count > 0 ? BackgroundApps : GlobalConstants.DefaultBackgroundApps;
}
