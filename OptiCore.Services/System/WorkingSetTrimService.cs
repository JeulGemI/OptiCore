using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using OptiCore.Core;
using OptiCore.Core.SystemMetrics;

namespace OptiCore.Services.System;

/// <summary>[v3.5.0_beta] B-1 — 안전 워킹셋 트림 (화이트리스트 + 30초 쿨다운).</summary>
public sealed class WorkingSetTrimService
{
    public sealed record TrimResult(
        int TrimmedCount,
        int SkippedCount,
        long FreedMb,
        double BeforePercent,
        double AfterPercent,
        bool Cooldown);

    private static readonly HashSet<string> Whitelist = new(StringComparer.OrdinalIgnoreCase)
    {
        "System", "Idle", "csrss", "wininit", "services", "lsass", "winlogon", "smss",
        "explorer", "dwm", "sihost", "taskhostw", "fontdrvhost", "Registry",
        "svchost", "spoolsv", "audiodg",
    };

    private DateTime _lastRunUtc = DateTime.MinValue;
    public static readonly TimeSpan Cooldown = TimeSpan.FromSeconds(30);

    public bool IsCoolingDown => (DateTime.UtcNow - _lastRunUtc) < Cooldown;
    public int RemainingCooldownSeconds =>
        IsCoolingDown ? (int)Math.Ceiling((Cooldown - (DateTime.UtcNow - _lastRunUtc)).TotalSeconds) : 0;

    /// <summary>백그라운드 프로세스의 워킹셋을 안전하게 트림한다.</summary>
    public TrimResult TrimAll()
    {
        if (IsCoolingDown)
        {
            return new TrimResult(0, 0, 0, 0, 0, true);
        }

        var before = SystemMemoryInfo.GetPhysical();
        int trimmed = 0, skipped = 0;

        int selfPid = Environment.ProcessId;
        int foregroundPid = MemoryPurger.GetForegroundProcessId();

        Process[] procs;
        try { procs = Process.GetProcesses(); }
        catch { procs = Array.Empty<Process>(); }

        foreach (var p in procs)
        {
            try
            {
                if (p.Id == selfPid || p.Id == foregroundPid) { skipped++; continue; }
                if (Whitelist.Contains(p.ProcessName)) { skipped++; continue; }
                if (p.WorkingSet64 < 10L * 1024 * 1024) { skipped++; continue; }  // 10MB 미만 스킵

                if (MemoryPurger.EmptyWorkingSet(p.Id)) trimmed++;
                else skipped++;
            }
            catch { skipped++; }
            finally { p.Dispose(); }
        }

        var after = SystemMemoryInfo.GetPhysical();
        long freedMb = Math.Max(0, before.UsedMb - after.UsedMb);

        _lastRunUtc = DateTime.UtcNow;

        return new TrimResult(trimmed, skipped, freedMb, before.Percent, after.Percent, false);
    }
}
