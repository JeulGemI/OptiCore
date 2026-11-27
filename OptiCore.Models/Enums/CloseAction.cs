namespace OptiCore.Models.Enums;

/// <summary>
/// 창 닫기(X) 버튼 동작. <c>optimizer_settings.json</c>의 <c>close_button_action</c> 값으로 저장된다.
/// Python v2.2.1 <c>models.CloseAction</c>과 1:1 대응.
/// </summary>
/// <remarks>
/// [JSON 변환 계약 — 중요] 이 enum에는 <c>[JsonConverter]</c> 속성을 붙이지 않는다.
/// <see cref="ProcessTag"/>의 주석과 동일한 이유다.
/// 다만 <c>AppSettings.CloseButtonActionRaw</c>가 문자열로 저장하므로 실질적으로는
/// 이 enum이 직접 직렬화될 일이 거의 없다. 그래도 원칙은 지킨다.
/// </remarks>
public enum CloseAction
{
    /// <summary>작업 표시줄로 최소화 (기본값).</summary>
    MinimizeTaskbar,

    /// <summary>시스템 트레이로 숨김. 트레이 부재 환경에서는 자동으로 최소화로 대체.</summary>
    MinimizeTray,

    /// <summary>프로그램 완전 종료.</summary>
    Exit,
}

/// <summary>
/// <see cref="CloseAction"/>의 표시 라벨·정규화 헬퍼. Python v2.2.1 <c>CloseAction.LABELS / normalize</c> 대응.
/// </summary>
public static class CloseActionHelpers
{
    public static readonly IReadOnlyList<CloseAction> All = new[]
    {
        CloseAction.MinimizeTaskbar,
        CloseAction.MinimizeTray,
        CloseAction.Exit,
    };

    public static string Label(CloseAction action) => action switch
    {
        CloseAction.MinimizeTaskbar => "작업 표시줄로 최소화 (기본값)",
        CloseAction.MinimizeTray => "시스템 트레이로 숨김",
        CloseAction.Exit => "프로그램 완전 종료",
        _ => string.Empty,
    };

    /// <summary>
    /// 설정 파일에 이상한 값이 들어 있어도 기본값(<see cref="CloseAction.MinimizeTaskbar"/>)으로 안전하게 되돌린다.
    /// </summary>
    public static CloseAction Normalize(string? value)
    {
        if (string.IsNullOrWhiteSpace(value)) return CloseAction.MinimizeTaskbar;
        return value.Trim().ToLowerInvariant() switch
        {
            "minimize_taskbar" => CloseAction.MinimizeTaskbar,
            "minimize_tray" => CloseAction.MinimizeTray,
            "exit" => CloseAction.Exit,
            _ => CloseAction.MinimizeTaskbar,
        };
    }

    /// <summary>JSON 저장 형식 문자열로 변환한다.</summary>
    public static string ToStorageString(CloseAction action) => action switch
    {
        CloseAction.MinimizeTaskbar => "minimize_taskbar",
        CloseAction.MinimizeTray => "minimize_tray",
        CloseAction.Exit => "exit",
        _ => "minimize_taskbar",
    };
}
