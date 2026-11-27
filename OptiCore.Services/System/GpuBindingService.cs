using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Threading.Tasks;
using Microsoft.Win32;
using OptiCore.Core;
using OptiCore.Models.DTOs;
using OptiCore.Services.Game;

namespace OptiCore.Services.System;

/// <summary>[v3.5.0_gamma] G-1 — DirectX GPU 바인딩 + HAGS 진단.</summary>
public sealed class GpuBindingService
{
    private const string HagsPath = @"SYSTEM\CurrentControlSet\Control\GraphicsDrivers";
    private const string UserGpuPrefPath = @"Software\Microsoft\DirectX\UserGpuPreferences";
    private const string GpuPrefValue = "GpuPreference=2;";

    public (string State, int Raw) CheckHags()
    {
        try
        {
            var (ok, value, _) = RegistryHelper.ReadValue(RegistryHive.LocalMachine, HagsPath, "HwSchMode");
            if (!ok || value is null) return ("미지원", -1);
            int raw = Convert.ToInt32(value);
            return raw switch
            {
                2 => ("활성화됨", 2),
                1 => ("비활성화됨", 1),
                _ => ($"알 수 없음({raw})", raw),
            };
        }
        catch { return ("미지원", -1); }
    }

    public int CountBound(IEnumerable<string> fullPaths)
    {
        int count = 0;
        foreach (var path in fullPaths)
        {
            try
            {
                var (ok, value, _) = RegistryHelper.ReadValue(RegistryHive.CurrentUser, UserGpuPrefPath, path);
                if (ok && value is string s && s.Contains("GpuPreference=2")) count++;
            }
            catch { }
        }
        return count;
    }

    public GpuBindingStatusDto GetStatus(GameProfileManager profileManager)
    {
        var (state, raw) = CheckHags();
        var profiles = profileManager.All;
        var runningPaths = new List<string>();
        int pathUnknown = 0;

        foreach (var p in profiles)
        {
            var path = ResolveRunningPath(p.ExeName);
            if (path is null) pathUnknown++;
            else runningPaths.Add(path);
        }

        int bound = CountBound(runningPaths);

        return new GpuBindingStatusDto
        {
            HagsState = state,
            HagsRaw = raw,
            TotalProfiles = profiles.Count,
            BoundCount = bound,
            RunningCount = runningPaths.Count,
            PathUnknown = pathUnknown,
        };
    }

    public async Task<GpuBindingStatusDto> BindAllAsync(GameProfileManager profileManager)
    {
        return await Task.Run(() =>
        {
            var profiles = profileManager.All;
            int newlyBound = 0;
            int pathUnknown = 0;
            var runningPaths = new List<string>();

            foreach (var p in profiles)
            {
                var path = ResolveRunningPath(p.ExeName);
                if (path is null) { pathUnknown++; continue; }
                runningPaths.Add(path);

                try
                {
                    var (ok, cur, _) = RegistryHelper.ReadValue(RegistryHive.CurrentUser, UserGpuPrefPath, path);
                    bool alreadyBound = ok && cur is string s && s.Contains("GpuPreference=2");
                    if (!alreadyBound)
                    {
                        var (sOk, _) = RegistryHelper.SetValue(
                            RegistryHive.CurrentUser, UserGpuPrefPath, path,
                            GpuPrefValue, RegistryValueKind.String);
                        if (sOk) newlyBound++;
                    }
                }
                catch { }
            }

            var (state, raw) = CheckHags();
            int bound = CountBound(runningPaths);
            return new GpuBindingStatusDto
            {
                HagsState = state,
                HagsRaw = raw,
                TotalProfiles = profiles.Count,
                BoundCount = bound,
                RunningCount = runningPaths.Count,
                PathUnknown = pathUnknown,
            };
        });
    }

    private static string? ResolveRunningPath(string exeName)
    {
        try
        {
            string name = Path.GetFileNameWithoutExtension(exeName);
            if (string.IsNullOrEmpty(name)) return null;

            foreach (var p in Process.GetProcessesByName(name))
            {
                try
                {
                    var path = p.MainModule?.FileName;
                    if (!string.IsNullOrEmpty(path) && File.Exists(path)) return path;
                }
                catch { }
                finally { p.Dispose(); }
            }
        }
        catch { }
        return null;
    }
}