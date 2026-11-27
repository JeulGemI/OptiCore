using OptiCore.Models.DTOs;

namespace OptiCore.Services.Game;

/// <summary>
/// 등록된 게임 프로필의 CRUD와 실행 중 매칭을 담당하는 서비스 계약.
/// </summary>
/// <remarks>
/// <para>
/// [v3.1.0 대비] v3.1.0의 "다중 프로필 매니저"가 이 인터페이스를 기반으로 확장된다.
/// v3.0.0에서는 단순 리스트 CRUD + 단일 매칭만 제공하고, v3.1.0에서 그룹/우선순위 규칙이
/// 추가될 예정이다.
/// </para>
/// <para>
/// [스레드 안전] 구현체는 모든 상태 변경과 조회를 내부 락으로 보호해야 한다.
/// UI 스레드와 워커 스레드가 동시에 접근하는 경로가 있기 때문이다.
/// </para>
/// </remarks>
public interface IGameProfileManager
{
    /// <summary>현재 등록된 모든 프로필(복사본). 순서는 등록 순서.</summary>
    IReadOnlyList<GameProfile> All { get; }

    /// <summary>프로필 목록이 추가/수정/삭제/토글될 때마다 발화한다.</summary>
    event EventHandler? Changed;

    /// <summary>프로필을 추가한다.</summary>
    Task AddAsync(GameProfile profile);

    /// <summary>지정 인덱스의 프로필을 새 내용으로 교체한다.</summary>
    Task UpdateAsync(int index, GameProfile profile);

    /// <summary>지정 인덱스의 프로필을 삭제한다.</summary>
    Task DeleteAsync(int index);

    /// <summary>지정 인덱스의 표시 이름만 변경한다(실행 파일명은 유지).</summary>
    Task RenameAsync(int index, string displayName);

    /// <summary>지정 인덱스의 활성/비활성 상태를 반전시킨다.</summary>
    Task ToggleEnabledAsync(int index);

    /// <summary>
    /// 등록된 프로필 중 지금 실행 중인 것을 찾는다. 여러 개가 동시에 켜져 있으면
    /// 먼저 발견된 하나만 반환한다(엔진은 한 번에 하나의 세션만 관리).
    /// </summary>
    /// <returns>(Pid, 프로세스 이름, 매칭된 프로필) 또는 null.</returns>
    (int Pid, string Name, GameProfile Profile)? FindRunningProfile();
}
