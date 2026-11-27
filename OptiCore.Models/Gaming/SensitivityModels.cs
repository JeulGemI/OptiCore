namespace OptiCore.Models.Gaming;

/// <summary>
/// [v3.4.0] 게임별 감도 프리셋.
/// Yaw: 마우스 1 카운트당 회전 각도(도). 게임마다 고유값.
/// MinSens/MaxSens/DefaultSens: 해당 게임 감도 슬라이더 범위.
/// </summary>
public sealed record GameSensitivityProfile
{
    public string GameName { get; init; } = string.Empty;
    public double Yaw { get; init; }
    public double MinSens { get; init; }
    public double MaxSens { get; init; }
    public double DefaultSens { get; init; }
}

/// <summary>
/// [v3.4.0] 감도 변환 결과.
/// ConvertedSens: 대상 게임으로 변환된 감도값.
/// TargetEdpi / SourceEdpi: DPI × 감도 (eDPI).
/// CmPer360: 마우스 360도 회전에 필요한 이동 거리(cm).
/// AimStyle: cm/360 기반 에임 스타일 판정.
/// </summary>
public sealed record SensitivityResult
{
    public double ConvertedSens { get; init; }
    public double TargetEdpi { get; init; }
    public double SourceEdpi { get; init; }
    public double CmPer360 { get; init; }
    public string AimStyle { get; init; } = string.Empty;
}

/// <summary>[v3.4.0] 6대 FPS 게임 감도 프리셋.</summary>
public static class SensitivityPresets
{
    public static readonly GameSensitivityProfile Valorant = new()
    {
        GameName = "발로란트 (VALORANT)",
        Yaw = 0.07,
        MinSens = 0.1, MaxSens = 10.0, DefaultSens = 0.5,
    };

    public static readonly GameSensitivityProfile Overwatch2 = new()
    {
        GameName = "오버워치 2 (Overwatch 2)",
        Yaw = 0.0066,
        MinSens = 1.0, MaxSens = 100.0, DefaultSens = 10.0,
    };

    public static readonly GameSensitivityProfile CS2 = new()
    {
        GameName = "카운터 스트라이크 2 (CS2)",
        Yaw = 0.022,
        MinSens = 0.1, MaxSens = 10.0, DefaultSens = 2.5,
    };

    public static readonly GameSensitivityProfile Apex = new()
    {
        GameName = "에이펙스 레전드 (Apex Legends)",
        Yaw = 0.022,
        MinSens = 0.1, MaxSens = 10.0, DefaultSens = 3.0,
    };

    public static readonly GameSensitivityProfile Pubg = new()
    {
        GameName = "배틀그라운드 (PUBG)",
        Yaw = 0.007,
        MinSens = 1.0, MaxSens = 100.0, DefaultSens = 30.0,
    };

    public static readonly GameSensitivityProfile R6S = new()
    {
        GameName = "레인보우 식스 시즈 (R6S)",
        Yaw = 0.00572958,
        MinSens = 1.0, MaxSens = 100.0, DefaultSens = 50.0,
    };

    public static IReadOnlyList<GameSensitivityProfile> All { get; } = new[]
    {
        Valorant, Overwatch2, CS2, Apex, Pubg, R6S,
    };
}
