using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;
using OptiCore.Models.Enums;
using OptiCore.Models.Json;

namespace OptiCore.Models.Settings;

/// <summary>
/// [v3.1.0] 사용자 정의 테마 프로필.
/// Base64 공유 코드로 다른 사용자와 공유 가능.
/// </summary>
public sealed class CustomThemeProfile
{
    [JsonPropertyName("name")] public string Name { get; set; } = "사용자 테마";
    [JsonPropertyName("base_color_hex")] public string BaseColorHex { get; set; } = "#7C3AED";
    [JsonPropertyName("harmony_rule")] public HarmonyRule HarmonyRule { get; set; } = HarmonyRule.Complementary;
    [JsonPropertyName("is_gradient")] public bool IsGradient { get; set; }
    [JsonPropertyName("secondary_color_hex")] public string SecondaryColorHex { get; set; } = string.Empty;
    [JsonPropertyName("gradient_intensity")] public double GradientIntensity { get; set; } = 0.5;
    [JsonPropertyName("created_at")] public string CreatedAt { get; set; } = DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss");

    /// <summary>프로필을 Base64 공유 코드로 내보낸다.</summary>
    public string ToShareCode()
    {
        try
        {
            string json = JsonSerializer.Serialize(this, OptiCoreJson.Default);
            byte[] bytes = Encoding.UTF8.GetBytes(json);
            return "OC-THEME-v1:" + Convert.ToBase64String(bytes);
        }
        catch
        {
            return string.Empty;
        }
    }

    /// <summary>Base64 공유 코드를 프로필로 복원한다. 실패 시 null.</summary>
    public static CustomThemeProfile? FromShareCode(string code)
    {
        try
        {
            if (string.IsNullOrWhiteSpace(code)) return null;
            string raw = code.Trim();
            const string prefix = "OC-THEME-v1:";
            if (raw.StartsWith(prefix, StringComparison.Ordinal))
            {
                raw = raw.Substring(prefix.Length);
            }
            byte[] bytes = Convert.FromBase64String(raw);
            string json = Encoding.UTF8.GetString(bytes);
            return JsonSerializer.Deserialize<CustomThemeProfile>(json, OptiCoreJson.Default);
        }
        catch
        {
            return null;
        }
    }
}
