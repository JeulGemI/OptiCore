namespace OptiCore.Models.Network;

/// <summary>단일 핑 시도 결과.</summary>
public sealed record PingAttempt(bool Success, int RttMs, string? Error);

/// <summary>DNS 서버 TCP 53 연결 지연 측정 결과 (5회 시도).</summary>
public sealed class DnsPingResult
{
    public string ServerAddress { get; init; } = string.Empty;
    public int SuccessCount { get; set; }
    public int Attempts { get; set; }
    public double AverageRttMs { get; set; }
    public bool AllFailed => SuccessCount == 0;
}

/// <summary>게임 서버 ICMP 핑 결과 (ICMP 차단 감지 포함).</summary>
public sealed class GameServerPingResult
{
    public string Host { get; init; } = string.Empty;
    public int SuccessCount { get; set; }
    public int Attempts { get; set; }
    public double AverageRttMs { get; set; }
    public bool IcmpBlocked { get; set; }
    public bool AllFailed => SuccessCount == 0;
}