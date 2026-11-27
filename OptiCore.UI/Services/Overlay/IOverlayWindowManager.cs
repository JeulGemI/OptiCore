namespace OptiCore.UI.Services.Overlay;

/// <summary>
/// 오버레이 창 종류.
/// </summary>
public enum OverlayKind
{
    /// <summary>v3.0.0: 실시간 CPU/RAM OSD (화면 우측 상단, 드래그 가능).</summary>
    Osd,

    /// <summary>v3.1.0: 4모서리 HUD 카드.</summary>
    CornerHud,

    /// <summary>v3.2.0: 미니 원형 링 게이지.</summary>
    RingGauge,
}

/// <summary>
/// 바탕화면 최상위에 뜨는 오버레이 창들을 통합 관리하는 계약.
/// </summary>
/// <remarks>
/// <para>
/// [Gemini 리뷰 반영 — v3.1.0/v3.2.0 대비]
/// v3.1.0의 '4모서리 HUD 카드'와 v3.2.0의 '미니 원형 링 게이지'는 클릭 관통
/// (WS_EX_TRANSPARENT), 다중 모니터 위치 제어, 가시성 상태가 공통으로 필요하다.
/// 각 창이 개별적으로 Win32를 다루면 중복 코드와 상태 불일치가 생기므로,
/// 이 인터페이스 하나가 통합 관리한다.
/// </para>
/// <para>
/// [스레드 규칙] 모든 메서드는 UI 스레드에서 호출되어야 한다.
/// </para>
/// </remarks>
public interface IOverlayWindowManager
{
    /// <summary>지정한 종류의 오버레이가 현재 표시 중인지.</summary>
    bool IsVisible(OverlayKind kind);

    /// <summary>지정한 종류의 오버레이를 표시한다. 이미 표시 중이면 아무 동작도 하지 않는다.</summary>
    void Show(OverlayKind kind);

    /// <summary>지정한 종류의 오버레이를 숨긴다.</summary>
    void Hide(OverlayKind kind);

    /// <summary>모든 오버레이를 숨긴다.</summary>
    void HideAll();

    /// <summary>오버레이의 가시성 상태가 바뀔 때 발화.</summary>
    event EventHandler<OverlayKind>? VisibilityChanged;

    /// <summary>
    /// 클릭 관통(click-through) 모드를 설정한다.
    /// v3.1.0 HUD 카드가 게임 위에 떠 있을 때 마우스 클릭이 게임으로 통과되도록 한다.
    /// </summary>
    void SetClickThrough(OverlayKind kind, bool enabled);
}
