using System;
using System.Collections.Generic;
using System.Linq;
using System.Net.NetworkInformation;
using System.Threading;
using System.Threading.Tasks;
using OptiCore.Core.Network;
using OptiCore.Models.Network;

namespace OptiCore.Services.Network;

/// <summary>네트워크 지연 진단 서비스 (v3.4.0_gamma).</summary>
public sealed class NetworkLatencyService
{
    public const int DefaultAttempts = 5;
    public const int DefaultTimeoutMs = 3000;

    /// <summary>사용자 설정 DNS 우선, 없으면 8.8.8.8 폴백.</summary>
    public string[] GetDnsCandidates()
    {
        var list = new List<string>();
        try
        {
            foreach (var nic in NetworkInterface.GetAllNetworkInterfaces())
            {
                if (nic.OperationalStatus != OperationalStatus.Up) continue;
                if (nic.NetworkInterfaceType == NetworkInterfaceType.Loopback) continue;
                foreach (var dns in nic.GetIPProperties().DnsAddresses)
                {
                    var s = dns.ToString();
                    if (!string.IsNullOrWhiteSpace(s) && !list.Contains(s))
                        list.Add(s);
                }
            }
        }
        catch { }
        if (list.Count == 0) list.Add("8.8.8.8");
        return list.ToArray();
    }

    /// <summary>DNS 서버 TCP 53 연결 지연 5회 시도.</summary>
    public async Task<DnsPingResult> MeasureDnsAsync(string dnsServer, CancellationToken ct = default)
    {
        var result = new DnsPingResult
        {
            ServerAddress = dnsServer,
            Attempts = DefaultAttempts
        };
        var rtts = new List<int>();
        for (int i = 0; i < DefaultAttempts && !ct.IsCancellationRequested; i++)
        {
            int rtt = await TcpSocketHelper.PingTcpAsync(dnsServer, 53, DefaultTimeoutMs, ct).ConfigureAwait(false);
            if (rtt >= 0) rtts.Add(rtt);
        }
        result.SuccessCount = rtts.Count;
        result.AverageRttMs = rtts.Count > 0 ? rtts.Average() : 0;
        return result;
    }

    /// <summary>게임 서버 ICMP 5회 시도. ICMP 차단 시 IcmpBlocked=true.</summary>
    public GameServerPingResult MeasureGameServer(string host)
    {
        var result = new GameServerPingResult
        {
            Host = host,
            Attempts = DefaultAttempts
        };
        var rtts = new List<int>();
        bool anyBlocked = false;

        for (int i = 0; i < DefaultAttempts; i++)
        {
            var (success, rtt, blocked) = TcpSocketHelper.PingIcmp(host, DefaultTimeoutMs);
            if (success) rtts.Add(rtt);
            if (blocked) anyBlocked = true;
        }

        result.SuccessCount = rtts.Count;
        result.AverageRttMs = rtts.Count > 0 ? rtts.Average() : 0;
        result.IcmpBlocked = anyBlocked && rtts.Count == 0;
        return result;
    }
}