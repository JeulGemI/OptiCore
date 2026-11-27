namespace OptiCore.UI.Services.Navigation;

/// <summary>
/// 탭 전환 · 다이얼로그 호출 · 트레이 창 활성화를 한 곳에서 통제하는 계약.
/// </summary>
/// <remarks>
/// <para>
/// [Gemini 리뷰 반영 — v3.1.0/v3.2.0 대비]
/// v3.1.0의 서브 패널 확장(다중 프로필 매니저, HUD 카드 설정 등)과 v3.2.0의
/// 무두 서비스 GUI 프록시를 이 인터페이스 하나로 흡수할 수 있다.
/// UI 컨트롤러/ViewModel은 이 인터페이스만 참조하고, 실제 구현체(NavigationService)는
/// MainWindow를 알고 있는 어댑터다.
/// </para>
/// <para>
/// [스레드 규칙] 모든 메서드는 UI 스레드에서만 호출되어야 한다. 백그라운드에서
/// 호출해야 하는 경우 호출자가 Dispatcher.InvokeAsync로 감싼다.
/// </para>
/// </remarks>
public interface INavigationService
{
    /// <summary>
    /// 지정한 탭 인덱스로 전환한다.
    /// </summary>
    /// <param name="tabIndex">0=대시보드, 1=게임엔진, 2=프로세스, 3=윈도우정리, 4=진단, 5=설정.</param>
    void NavigateTo(int tabIndex);

    /// <summary>탭 키로 전환한다(문자열 키는 TabKeys 상수 참조).</summary>
    void NavigateTo(string tabKey);

    /// <summary>트레이에서 메인 창을 복원하고 최상단으로 끌어올린다.</summary>
    void ShowMainWindow();

    /// <summary>메인 창을 숨긴다(트레이 모드).</summary>
    void HideMainWindow();

    /// <summary>현재 열려 있는 다이얼로그 개수(중복 열기 방지용).</summary>
    int OpenDialogCount { get; }

    /// <summary>다이얼로그 열림/닫힘 시 카운트가 바뀔 때 발화.</summary>
    event EventHandler<int>? OpenDialogCountChanged;
}

/// <summary>
/// <see cref="INavigationService.NavigateTo(string)"/>에 쓰이는 탭 키 상수.
/// 대시보드/게임엔진/프로세스/윈도우정리/진단도구/설정 6종.
/// </summary>
public static class TabKeys
{
    public const string Dashboard = "dashboard";
    public const string GameEngine = "game_engine";
    public const string ProcessPolicy = "process_policy";
    public const string WindowsCleanup = "windows_cleanup";
    public const string DiagnosticsTools = "diagnostics_tools";
    public const string Settings = "settings";

    /// <summary>키 → 인덱스 매핑.</summary>
    public static int ToIndex(string key) => key switch
    {
        Dashboard => 0,
        GameEngine => 1,
        ProcessPolicy => 2,
        WindowsCleanup => 3,
        DiagnosticsTools => 4,
        Settings => 5,
        _ => 0,
    };
}
