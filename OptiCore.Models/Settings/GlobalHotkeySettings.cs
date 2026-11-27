using System.Text.Json.Serialization;

namespace OptiCore.Models.Settings;

/// <summary>
/// <c>optimizer_settings.json</c>의 <c>global_hotkey</c> 노드.
/// Python v2.2.1 <c>config.DEFAULT_SETTINGS["global_hotkey"]</c>과 1:1 대응.
/// </summary>
public sealed class GlobalHotkeySettings
{
    [JsonPropertyName("enabled")] public bool Enabled { get; set; }

    /// <summary>"ctrl" / "alt" / "shift" / "win" 중 부분집합.</summary>
    [JsonPropertyName("modifiers")] public List<string> Modifiers { get; set; } = new() { "ctrl", "alt" };

    /// <summary>단일 문자/숫자 키. 대문자 1글자.</summary>
    [JsonPropertyName("key")] public string Key { get; set; } = "O";

    /// <summary>"toggle_osd" | "deep_clean".</summary>
    [JsonPropertyName("action")] public string Action { get; set; } = "toggle_osd";
}
