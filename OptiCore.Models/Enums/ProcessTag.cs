namespace OptiCore.Models.Enums;

/// <summary>
/// 사용자가 프로세스를 우클릭해 지정하는 커스텀 태그.
/// <c>optimizer_settings.json</c>의 <c>process_tags</c> 딕셔너리 값으로 저장된다.
/// </summary>
/// <remarks>
/// <para>
/// [JSON 변환 계약 — 중요]
/// 이 enum에는 <c>[JsonConverter]</c> 속성을 붙이지 않는다. 타입 수준 속성은
/// <c>JsonSerializerOptions.Converters</c>보다 우선하므로, 속성을 붙이면
/// <c>OptiCoreJson.Default</c>의 <c>JsonStringEnumConverter(SnakeCaseLower)</c>가 무시되어
/// <c>"AlwaysClean"</c>으로 저장된다. v2.2.1은 <c>"always_clean"</c> 형식을 사용한다.
/// 전역 옵션이 snake_case로 변환하도록 두는 것이 유일하게 올바른 경로다.
/// </para>
/// </remarks>
public enum ProcessTag
{
    /// <summary>[항상 정리] — 딥 클린 4단계 대상.</summary>
    AlwaysClean,

    /// <summary>[게임 중 동결] — 게임 라이프사이클 엔진 Engage 시 백그라운드 동결 대상.</summary>
    FreezeDuringGame,

    /// <summary>[절대 건드리지 않음] — 모든 정리·동결 대상에서 영구 제외.</summary>
    NeverTouch,
}

/// <summary>
/// <see cref="ProcessTag"/>의 표시 라벨·유효값 집합 헬퍼. Python v2.2.1 <c>ProcessTag.LABELS / ALL</c> 대응.
/// </summary>
public static class ProcessTagHelpers
{
    /// <summary>모든 유효 태그. Python v2.2.1 <c>ProcessTag.ALL</c>과 동일 순서.</summary>
    public static readonly IReadOnlyList<ProcessTag> All = new[]
    {
        ProcessTag.AlwaysClean,
        ProcessTag.FreezeDuringGame,
        ProcessTag.NeverTouch,
    };

    /// <summary>UI에 표시할 한국어 라벨(이모지 포함). Python v2.2.1 <c>LABELS</c>와 동일.</summary>
    public static string Label(ProcessTag tag) => tag switch
    {
        ProcessTag.AlwaysClean => "🧹 항상 정리",
        ProcessTag.FreezeDuringGame => "🧊 게임 중 동결",
        ProcessTag.NeverTouch => "🚫 절대 건드리지 않음",
        _ => string.Empty,
    };

    /// <summary>
    /// 문자열을 태그로 안전하게 파싱한다. 알 수 없는 값·빈 문자열이면 <c>null</c>을 돌려준다.
    /// Python v2.2.1이 <c>tags.get(name, "")</c>로 조회한 뒤 <c>in ProcessTag.ALL</c>로 유효성 검사하던 로직을 대체한다.
    /// </summary>
    public static ProcessTag? TryParse(string? value)
    {
        if (string.IsNullOrWhiteSpace(value)) return null;
        return value.Trim().ToLowerInvariant() switch
        {
            "always_clean" => ProcessTag.AlwaysClean,
            "freeze_during_game" => ProcessTag.FreezeDuringGame,
            "never_touch" => ProcessTag.NeverTouch,
            _ => null,
        };
    }
}
