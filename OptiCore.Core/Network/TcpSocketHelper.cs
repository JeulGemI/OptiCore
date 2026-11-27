using System;
using System.Diagnostics;
using System.Net.NetworkInformation;
using System.Net.Sockets;
using System.Threading;
using System.Threading.Tasks;

namespace OptiCore.Core.Network;

/// <summary>TCP 연결 지연 및 ICMP 핑 유틸 (v3.4.0_gamma).</summary>
public static class TcpSocketHelper
{
    /// <summary>
    /// TCP 포트 연결 후 RTT(ms) 반환. 실패/타임아웃 시 -1.
    /// 기본 타임아웃 3초(선대 확정, Gemini 원안 1000ms에서 상향).
    /// </summary>
    public static async Task<int> PingTcpAsync(string host, int port, int timeoutMs = 3000, CancellationToken ct = default)
    {
        var sw = Stopwatch.StartNew();
        using var client = new TcpClient();
        try
        {
            var connectTask = client.ConnectAsync(host, port);
            var delayTask = Task.Delay(timeoutMs, ct);
            var winner = await Task.WhenAny(connectTask, delayTask).ConfigureAwait(false);
            if (winner != connectTask) return -1;
            if (!client.Connected) return -1;
            sw.Stop();
            return (int)sw.ElapsedMilliseconds;
        }
        catch
        {
            return -1;
        }
    }

    /// <summary>
    /// ICMP 핑 1회. 반환: (성공 여부, RTT ms, ICMP 차단 의심 여부).
    /// 차단 의심 시 UI는 "핑 측정 불가"로 정직하게 표기해야 한다(TCP 값으로 대체 금지).
    /// </summary>
    public static (bool success, int rttMs, bool icmpBlocked) PingIcmp(string host, int timeoutMs = 3000)
    {
        try
        {
            using var ping = new Ping();
            var reply = ping.Send(host, timeoutMs);
            if (reply.Status == IPStatus.Success)
                return (true, (int)reply.RoundtripTime, false);
            if (reply.Status == IPStatus.TimedOut || reply.Status == IPStatus.DestinationHostUnreachable)
                return (false, -1, true);
            return (false, -1, false);
        }
        catch
        {
            return (false, -1, true);
        }
    }
}