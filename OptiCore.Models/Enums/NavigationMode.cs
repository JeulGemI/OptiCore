namespace OptiCore.Models.Enums;

/// <summary>
/// [v3.2.0] 메인 창 탭 네비게이션 배치 방식.
/// </summary>
/// <remarks>
/// <para>
/// <see cref="TopHeader"/>: 기존 상단 탭 바 (기본값, 하위 호환).
/// <see cref="LeftSidebar"/>: 좌측 사이드바로 탭 이동 (Discord 스타일).
/// </para>
/// <para>
/// Phase 2A에서는 모델만 정의. 실제 UI 반영은 Phase 3에서 처리.
/// </para>
/// </remarks>
public enum NavigationMode
{
    /// <summary>상단 헤더 탭 (기본).</summary>
    TopHeader = 0,

    /// <summary>좌측 사이드바.</summary>
    LeftSidebar = 1,
}