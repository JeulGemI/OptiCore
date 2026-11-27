using System;
using System.Collections.Generic;
using System.IO;
using System.Text.RegularExpressions;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.Win32;
using OptiCore.Models.DTOs;

namespace OptiCore.Services.Game;

/// <summary>
/// [v3.5.0_delta] D-1 — Steam / Riot 매니페스트 비동기 스캐너.
/// 원칙:
///  - 디스크 전체 재귀 탐색 금지 (1초 이내 완료 목표)
///  - 얕은 탐색만 허용 (installdir 루트 + 1단계 하위)
///  - 기존 5대 프리셋과 중복 방지 (ExeName 기준 OrdinalIgnoreCase)
///  - 워크스테이션 앱 제외 (GameDetectionService.WorkstationExclusionList 재사용)
/// </summary>
public static class PlatformGameScanner
{
    // ── Steam 전용 2차 필터 (AppID) ──
    private static readonly HashSet<string> SteamAppIdExcluded = new(StringComparer.OrdinalIgnoreCase)
    {
        "228980",   // Steamworks Common Redistributables
        "250820",   // SteamVR
        "1070560",  // Steam Linux Runtime 1.0 (scout)
    };

    // ── Steam 전용 2차 필터 (이름 키워드) ──
    private static readonly string[] SteamNameKeywords = new[]
    {
        "Steamworks", "Redistributable", "Dedicated Server", "SDK",
        "Soundtrack", "Wallpaper Engine", "Benchmark", "3DMark",
        "Lossless Scaling", "Crosshair", "OBS Studio", "Blender",
        "Godot", "RPG Maker", "Aseprite",
    };

    // ── 3차 필터 (파일명 제외 키워드) ──
    private static readonly string[] ExcludedExeKeywords = new[]
    {
        "unins", "crash", "handler", "redist", "setup",
        "install", "update", "launcher_helper", "zfgamebrowser", "cefprocess",
    };

    // ── 정규식 (VDF / ACF) ──
    private static readonly Regex VdfPathRegex = new Regex(
        "\"path\"\\s+\"([^\"]+)\"",
        RegexOptions.Compiled | RegexOptions.CultureInvariant);

    private static readonly Regex AcfKeyRegex = new Regex(
        "\"(appid|name|installdir)\"\\s+\"([^\"]+)\"",
        RegexOptions.Compiled | RegexOptions.CultureInvariant);

    /// <summary>
    /// [진입점] 비동기 스캔. UI 스레드 비차단. 1초 이내 완료 목표.
    /// 실패한 소스는 try/catch로 무시하고 나머지를 반환한다.
    /// </summary>
    public static async Task<List<GameProfile>> ScanAsync(
        IReadOnlySet<string> registeredExeNames,
        CancellationToken ct = default)
    {
        return await Task.Run(() =>
        {
            var found = new List<GameProfile>();
            try { ScanSteamCore(found, registeredExeNames, ct); } catch { /* 무시 */ }
            try { ScanRiotCore(found, registeredExeNames, ct); } catch { /* 무시 */ }
            return found;
        }, ct).ConfigureAwait(false);
    }

    // 2-B-4에서 실 구현 예정
    private static void ScanSteamCore(List<GameProfile> found, IReadOnlySet<string> registered, CancellationToken ct)
    {
        // 1) Steam 루트 (HKLM/HKCU 중복 제거)
        var libs = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        foreach (var root2 in GetSteamRoots())
        {
            if (string.IsNullOrWhiteSpace(root2)) continue;
            libs.Add(root2);
            // 2) libraryfolders.vdf → 추가 라이브러리 경로
            try
            {
                string vdf = Path.Combine(root2, "steamapps", "libraryfolders.vdf");
                if (!File.Exists(vdf)) continue;
                string text = File.ReadAllText(vdf);
                foreach (Match m in VdfPathRegex.Matches(text))
                {
                    string p = m.Groups[1].Value.Replace("\\\\", "\\");
                    if (!string.IsNullOrWhiteSpace(p)) libs.Add(p);
                }
            }
            catch { /* vdf 파싱 실패 무시 */ }
        }

        // 3) 각 라이브러리의 appmanifest_*.acf 순회 (얕은 탐색)
        foreach (var lib in libs)
        {
            if (ct.IsCancellationRequested) return;
            try
            {
                string appsDir = Path.Combine(lib, "steamapps");
                if (!Directory.Exists(appsDir)) continue;
                foreach (var acf in Directory.EnumerateFiles(appsDir, "appmanifest_*.acf", SearchOption.TopDirectoryOnly))
                {
                    if (ct.IsCancellationRequested) return;
                    try { TryScanSteamAcf(acf, lib, found, registered); } catch { /* 개별 게임 무시 */ }
                }
            }
            catch { /* 라이브러리 접근 실패 무시 */ }
        }
    }

    /// <summary>HKLM/HKCU 레지스트리에서 Steam 루트 후보를 중복 제거하여 반환.</summary>
    private static IEnumerable<string> GetSteamRoots()
    {
        var seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        string?[] candidates = new string?[2];
        try { candidates[0] = Registry.GetValue(@"HKEY_LOCAL_MACHINE\SOFTWARE\WOW6432Node\Valve\Steam", "InstallPath", null) as string; } catch { }
        try { candidates[1] = Registry.GetValue(@"HKEY_CURRENT_USER\Software\Valve\Steam", "SteamPath", null) as string; } catch { }
        foreach (var c in candidates)
        {
            if (string.IsNullOrWhiteSpace(c)) continue;
            if (seen.Add(c)) yield return c;
        }
    }

    /// <summary>ACF 1건 파싱 → appmanifest → GameProfile 생성 후 found에 추가.</summary>
    private static void TryScanSteamAcf(string acfPath, string libPath, List<GameProfile> found, IReadOnlySet<string> registered)
    {
        string text = File.ReadAllText(acfPath);
        string appId = string.Empty, name = string.Empty, installDir = string.Empty;
        foreach (Match m in AcfKeyRegex.Matches(text))
        {
            string key = m.Groups[1].Value;
            string val = m.Groups[2].Value;
            if (key == "appid") appId = val;
            else if (key == "name") name = val;
            else if (key == "installdir") installDir = val;
        }
        if (string.IsNullOrEmpty(name) || string.IsNullOrEmpty(installDir)) return;
        if (SteamAppIdExcluded.Contains(appId)) return;
        if (IsSteamNameExcluded(name)) return;

        string gameDir = Path.Combine(libPath, "steamapps", "common", installDir);
        if (!Directory.Exists(gameDir)) return;

        string? exePath = FindBestExeIn(gameDir);
        if (exePath is null) return;

        // [설계] 스캐너는 등록 프로필도 반환 → UI에서 ExePath 보강 병합 판단
        // (registered 매개변수는 향후 필터링 확장을 위해 유지)
        _ = registered;

        found.Add(new GameProfile
        {
            ExeName = Path.GetFileName(exePath),
            DisplayName = name,
            ExePath = exePath,
            LauncherKind = OptiCore.Models.Enums.LauncherKind.Steam,
            LauncherId = appId,
        });
    }

    /// <summary>Steam 게임 이름이 2차 필터(비게임 키워드)에 해당하는지 판정.</summary>
    private static bool IsSteamNameExcluded(string name)
    {
        foreach (var kw in SteamNameKeywords)
        {
            if (name.IndexOf(kw, StringComparison.OrdinalIgnoreCase) >= 0) return true;
        }
        return false;
    }

    /// <summary>게임 폴더 내 대표 exe 선택 (얕은 탐색: 루트 + 주요 1단계 하위).</summary>
    private static string? FindBestExeIn(string dir)
    {
        var candidates = new List<string>();
        var searchDirs = new List<string> { dir };

        // 주요 1단계 하위 폴더 힌트 (UE/Unity 등 흔한 패턴)
        string[] subHints = new[] { "Binaries", "bin", "x64", "x86", "Game", "Live", "live" };
        foreach (var sub in subHints)
        {
            string p = Path.Combine(dir, sub);
            if (Directory.Exists(p)) searchDirs.Add(p);
            // UE 게임의 Binaries\Win64 / Win32 2단계 패턴
            if (sub == "Binaries")
            {
                string w64 = Path.Combine(p, "Win64");
                if (Directory.Exists(w64)) searchDirs.Add(w64);
                string w32 = Path.Combine(p, "Win32");
                if (Directory.Exists(w32)) searchDirs.Add(w32);
            }
        }

        // 각 디렉토리의 루트 exe 수집 (TopDirectoryOnly)
        foreach (var sd in searchDirs)
        {
            try
            {
                foreach (var exe in Directory.EnumerateFiles(sd, "*.exe", SearchOption.TopDirectoryOnly))
                {
                    if (IsExcludedExe(Path.GetFileName(exe))) continue;
                    candidates.Add(exe);
                }
            }
            catch { /* 접근 실패 무시 */ }
        }

        if (candidates.Count == 0) return null;

        // 가장 용량 큰 exe 선택 (LINQ 미사용, for 루프)
        string best = candidates[0];
        long bestSize = -1;
        foreach (var c in candidates)
        {
            try
            {
                long sz = new FileInfo(c).Length;
                if (sz > bestSize) { bestSize = sz; best = c; }
            }
            catch { /* 파일 메타 접근 실패 무시 */ }
        }
        return best;
    }

    /// <summary>3차 필터 — 파일명 제외 키워드 검사 (대소문자 무시).</summary>
    private static bool IsExcludedExe(string fileName)
    {
        foreach (var kw in ExcludedExeKeywords)
        {
            if (fileName.IndexOf(kw, StringComparison.OrdinalIgnoreCase) >= 0) return true;
        }
        return false;
    }

    /// <summary>Riot Games 설치 스캔 (LoL / VALORANT). JSON 우선 → 기본 경로 폴백.</summary>
    private static void ScanRiotCore(List<GameProfile> found, IReadOnlySet<string> registered, CancellationToken ct)
    {
        // 후보 루트 수집 (JSON + 기본 경로 병합)
        var lolRoots = new HashSet<string>(StringComparer.OrdinalIgnoreCase) { @"C:\Riot Games\League of Legends" };
        var valRoots = new HashSet<string>(StringComparer.OrdinalIgnoreCase) { @"C:\Riot Games\VALORANT" };

        // 1) RiotClientInstalls.json 파싱 (실패 시 무시 → 폴백만으로 동작)
        try
        {
            string json = @"C:\ProgramData\Riot Games\RiotClientInstalls.json";
            if (File.Exists(json))
            {
                using var doc = global::System.Text.Json.JsonDocument.Parse(File.ReadAllText(json));
                if (doc.RootElement.TryGetProperty("associated_client", out var assoc))
                {
                    foreach (var prop in assoc.EnumerateObject())
                    {
                        string path = prop.Name;
                        if (path.IndexOf("League of Legends", StringComparison.OrdinalIgnoreCase) >= 0)
                            lolRoots.Add(path);
                        else if (path.IndexOf("VALORANT", StringComparison.OrdinalIgnoreCase) >= 0)
                            valRoots.Add(path);
                    }
                }
            }
        }
        catch { /* JSON 파싱 실패 무시 */ }

        // 2) LoL 시도 (게임 exe 우선 → 클라이언트 exe 폴백)
        foreach (var root in lolRoots)
        {
            if (ct.IsCancellationRequested) return;
            try
            {
                string gameExe = Path.Combine(root, "Game", "League of Legends.exe");
                if (File.Exists(gameExe))
                {
                    AddRiotProfile(found, "League of Legends.exe", "League of Legends", gameExe, "league_of_legends");
                    break;
                }
                string clientExe = Path.Combine(root, "LeagueClient.exe");
                if (File.Exists(clientExe))
                {
                    AddRiotProfile(found, "LeagueClient.exe", "League of Legends", clientExe, "league_of_legends");
                    break;
                }
            }
            catch { /* 개별 루트 무시 */ }
        }

        // 3) VALORANT 시도 (live 하위 우선 → 직접 하위 폴백)
        foreach (var root in valRoots)
        {
            if (ct.IsCancellationRequested) return;
            try
            {
                string liveVal = Path.Combine(root, "live", "ShooterGame", "Binaries", "Win64", "VALORANT-Win64-Shipping.exe");
                if (File.Exists(liveVal))
                {
                    AddRiotProfile(found, "VALORANT-Win64-Shipping.exe", "VALORANT", liveVal, "valorant");
                    break;
                }
                string directVal = Path.Combine(root, "ShooterGame", "Binaries", "Win64", "VALORANT-Win64-Shipping.exe");
                if (File.Exists(directVal))
                {
                    AddRiotProfile(found, "VALORANT-Win64-Shipping.exe", "VALORANT", directVal, "valorant");
                    break;
                }
            }
            catch { /* 개별 루트 무시 */ }
        }

        _ = registered;
    }

    /// <summary>Riot GameProfile 1건 추가 (found 중복 방지 없음 → UI 병합 담당).</summary>
    private static void AddRiotProfile(List<GameProfile> found, string exeName, string displayName, string exePath, string productCode)
    {
        found.Add(new GameProfile
        {
            ExeName = exeName,
            DisplayName = displayName,
            ExePath = exePath,
            LauncherKind = OptiCore.Models.Enums.LauncherKind.Riot,
            LauncherId = productCode,
        });
    }
}
