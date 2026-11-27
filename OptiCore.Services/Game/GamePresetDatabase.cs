using OptiCore.Models.DTOs;

namespace OptiCore.Services.Game;

/// <summary>
/// [v3.1.0] 5대 인기 게임 프리셋 DB.
/// 스마트 감지 엔진이 미등록 게임 감지 시 이 DB를 조회해 맞춤 최적화 옵션을 자동 제안한다.
/// </summary>
public static class GamePresetDatabase
{
    public sealed record PresetEntry(string ExeName, string DisplayName, GameProfile Profile);

    private static readonly Dictionary<string, PresetEntry> Presets = BuildPresets();

    public static IReadOnlyList<PresetEntry> All => Presets.Values.ToList();

    public static bool IsPresetGame(string exeName)
        => !string.IsNullOrEmpty(exeName) && Presets.ContainsKey(exeName);

    public static PresetEntry? TryGet(string exeName)
    {
        if (string.IsNullOrEmpty(exeName)) return null;
        return Presets.TryGetValue(exeName, out var entry) ? entry : null;
    }

    private static Dictionary<string, PresetEntry> BuildPresets()
    {
        var map = new Dictionary<string, PresetEntry>(StringComparer.OrdinalIgnoreCase);

        void Add(string exe, string name, GameProfile profile)
        {
            map[exe] = new PresetEntry(exe, name, profile);
        }

        // ---- League of Legends ----
        var lol = new GameProfile
        {
            ExeName = "League of Legends.exe",
            DisplayName = "League of Legends",
            Enabled = true,
            HighPerformancePower = true,
            Timer1Ms = true,
            ThrottleBackgroundIo = true,
            BlockWindowsNotifications = true,
            PcoreAffinity = false,
            AutoRamReclaimOnExit = true,
            EnableQos = false,
        };
        Add("League of Legends.exe", "League of Legends", lol);
        Add("LeagueClient.exe", "League of Legends (Client)", lol);

        // ---- VALORANT ----
        var valorant = new GameProfile
        {
            ExeName = "VALORANT.exe",
            DisplayName = "VALORANT",
            Enabled = true,
            HighPerformancePower = true,
            Timer1Ms = true,
            ThrottleBackgroundIo = true,
            BlockWindowsNotifications = true,
            PcoreAffinity = true,
            AutoRamReclaimOnExit = true,
            EnableQos = true,
        };
        Add("VALORANT.exe", "VALORANT", valorant);
        Add("VALORANT-Win64-Shipping.exe", "VALORANT (Shipping)", valorant);

        // ---- PUBG ----
        var pubg = new GameProfile
        {
            ExeName = "TslGame.exe",
            DisplayName = "PUBG: Battlegrounds",
            Enabled = true,
            HighPerformancePower = true,
            Timer1Ms = true,
            ThrottleBackgroundIo = true,
            BlockWindowsNotifications = true,
            PcoreAffinity = true,
            AutoRamReclaimOnExit = true,
            EnableQos = false,
        };
        Add("TslGame.exe", "PUBG: Battlegrounds", pubg);
        Add("TslGame_BE.exe", "PUBG: Battlegrounds (BE)", pubg);

        // ---- Overwatch 2 ----
        var ow2 = new GameProfile
        {
            ExeName = "Overwatch.exe",
            DisplayName = "Overwatch 2",
            Enabled = true,
            HighPerformancePower = true,
            Timer1Ms = true,
            ThrottleBackgroundIo = true,
            BlockWindowsNotifications = true,
            PcoreAffinity = true,
            AutoRamReclaimOnExit = true,
            EnableQos = true,
        };
        Add("Overwatch.exe", "Overwatch 2", ow2);

        // ---- Lost Ark ----
        var lostark = new GameProfile
        {
            ExeName = "LOSTARK.exe",
            DisplayName = "Lost Ark",
            Enabled = true,
            HighPerformancePower = true,
            Timer1Ms = true,
            ThrottleBackgroundIo = true,
            BlockWindowsNotifications = true,
            PcoreAffinity = false,
            AutoRamReclaimOnExit = true,
            EnableQos = false,
        };
        Add("LOSTARK.exe", "Lost Ark", lostark);
        Add("LostArk.exe", "Lost Ark", lostark);

        return map;
    }
}
