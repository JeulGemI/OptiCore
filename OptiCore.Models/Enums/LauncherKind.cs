namespace OptiCore.Models.Enums;

/// <summary>
/// [v3.5.0_delta-2] 게임 실행 시 사용할 상위 런처 종류.
/// exe 직접 실행은 안티치트 위반 위험이 있어 런처 경유를 원칙으로 한다.
/// </summary>
public enum LauncherKind
{
    /// <summary>런처 없이 exe 직접 실행 (인디 게임, 포터블)</summary>
    Direct = 0,

    /// <summary>Steam 클라이언트 경유 (steam://rungameid/{appId})</summary>
    Steam = 1,

    /// <summary>Riot Client 경유 (RiotClientServices.exe --launch-product=...)</summary>
    Riot = 2,

    /// <summary>Battle.net 클라이언트 경유 (게임 자동 시작 X, 클라이언트만 실행)</summary>
    BattleNet = 3,

    /// <summary>Epic Games Launcher 경유 (향후 확장)</summary>
    Epic = 4,
}