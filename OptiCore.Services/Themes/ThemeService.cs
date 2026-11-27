using System.Collections.ObjectModel;

namespace OptiCore.Services.Themes;

/// <summary>
/// 테마 하나의 정의. 색상 토큰은 v2.2.1 themes.THEME_QSS_TEMPLATE의
/// 변수명과 1:1 매핑되며, UI 계층이 XAML 리소스 사전으로 변환한다.
/// </summary>
/// <param name="Key">설정 파일의 theme 값과 동일한 식별자(예: "purple").</param>
/// <param name="Label">UI 콤보박스에 표시할 한국어 라벨(이모지 포함).</param>
/// <param name="Colors">QSS 토큰 이름 → HEX 색상값. 순서는 v2.2.1과 동일.</param>
public sealed record ThemeDefinition(
    string Key,
    string Label,
    IReadOnlyDictionary<string, string> Colors);

/// <summary>
/// 다중 테마 시스템. v2.2.1 themes.py의 8종 테마 정의 + apply_theme 계약을 이식한다.
/// </summary>
/// <remarks>
/// <para>
/// [책임 분리] 이 서비스는 "테마 토큰"만 관리한다. 실제 WPF 리소스 사전 적용은
/// UI 계층(ThemeApplicator)이 담당한다 — 이 프로젝트는 WPF를 전혀 참조하지 않는다.
/// </para>
/// <para>
/// [색상 토큰 계약] v2.2.1 QSS 변수명과 완전히 동일한 16개 키를 유지한다:
/// bg, bg_main, panel, panel_hover, border, border_strong, text, subtext, accent,
/// accent_hover, accent_pressed, accent_text, button_text, tab_selected_text,
/// disabled_bg, disabled_text, progress.
/// </para>
/// </remarks>
public sealed class ThemeService
{
    /// <summary>v2.2.1과 동일한 기본 테마 키.</summary>
    public const string DefaultThemeKey = "purple";

    private static readonly IReadOnlyDictionary<string, ThemeDefinition> ThemeMap = BuildThemes();

    private static readonly IReadOnlyList<ThemeDefinition> ThemeList =
        new ReadOnlyCollection<ThemeDefinition>(ThemeMap.Values.ToList());

    private string _currentKey = DefaultThemeKey;
    private readonly object _syncRoot = new();

    /// <summary>현재 적용 중인 테마 키. 설정 파일의 <c>theme</c> 값과 동일.</summary>
    public string CurrentKey
    {
        get { lock (_syncRoot) return _currentKey; }
    }

    /// <summary>등록 순서가 유지된 전체 테마 목록(콤보박스 순서와 동일).</summary>
    public IReadOnlyList<ThemeDefinition> Themes => ThemeList;

    /// <summary>테마 키가 바뀔 때마다 발화. UI가 XAML 리소스 사전을 갱신한다.</summary>
    public event EventHandler<string>? ThemeChanged;

    public ThemeService(string? initialKey = null)
    {
        _currentKey = Normalize(initialKey);
    }

    /// <summary>키로 테마를 조회한다. 알 수 없는 키는 기본 테마로 대체한다.</summary>
    public ThemeDefinition Get(string? key)
    {
        string normalized = Normalize(key);
        return ThemeMap.TryGetValue(normalized, out var def) ? def : ThemeMap[DefaultThemeKey];
    }

    /// <summary>지정 테마로 전환한다. 실제 키가 바뀐 경우에만 이벤트를 발화한다.</summary>
    public void Apply(string? key)
    {
        string normalized = Normalize(key);
        lock (_syncRoot)
        {
            if (string.Equals(_currentKey, normalized, StringComparison.Ordinal)) return;
            _currentKey = normalized;
        }
        ThemeChanged?.Invoke(this, normalized);
    }

    /// <summary>알 수 없는/비어 있는 키를 기본값으로 정규화한다(v2.2.1 apply_theme 폴백 계약).</summary>
    public static string Normalize(string? key)
    {
        if (string.IsNullOrWhiteSpace(key)) return DefaultThemeKey;
        string k = key.Trim().ToLowerInvariant();
        return ThemeMap.ContainsKey(k) ? k : DefaultThemeKey;
    }

    // =================================================================
    // 테마 정의 — v2.2.1 THEMES 딕셔너리를 순서까지 그대로 승계
    // =================================================================
    private static IReadOnlyDictionary<string, ThemeDefinition> BuildThemes()
    {
        var ordered = new List<ThemeDefinition>
        {
            Make("black",  "블랙", new()
            {
                ["bg"] = "#0d0d0f", ["bg_main"] = "#0a0a0b", ["panel"] = "#19191c",
                ["panel_hover"] = "#242427", ["border"] = "#2c2c30", ["border_strong"] = "#3f3f45",
                ["text"] = "#eaeaea", ["subtext"] = "#9a9a9f", ["accent"] = "#3b82f6",
                ["accent_hover"] = "#5b9bfa", ["accent_pressed"] = "#2f68c9", ["accent_text"] = "#93c5fd",
                ["button_text"] = "#ffffff", ["tab_selected_text"] = "#ffffff",
                ["disabled_bg"] = "#2a2a2e", ["disabled_text"] = "#77777c", ["progress"] = "#22d3ee",
            }),
            Make("gray",   "그레이", new()
            {
                ["bg"] = "#28292d", ["bg_main"] = "#222327", ["panel"] = "#323338",
                ["panel_hover"] = "#3c3d43", ["border"] = "#46474e", ["border_strong"] = "#5a5b63",
                ["text"] = "#f2f2f3", ["subtext"] = "#b7b8bf", ["accent"] = "#14b8a6",
                ["accent_hover"] = "#2dd4bf", ["accent_pressed"] = "#0f9488", ["accent_text"] = "#5eead4",
                ["button_text"] = "#0a0a0a", ["tab_selected_text"] = "#0a0a0a",
                ["disabled_bg"] = "#3a3b41", ["disabled_text"] = "#8a8b92", ["progress"] = "#38bdf8",
            }),
            Make("white",  "화이트", new()
            {
                ["bg"] = "#f4f5f7", ["bg_main"] = "#eceef1", ["panel"] = "#ffffff",
                ["panel_hover"] = "#eef0f4", ["border"] = "#d8dae0", ["border_strong"] = "#b9bcc4",
                ["text"] = "#20222a", ["subtext"] = "#5b5e69", ["accent"] = "#4f46e5",
                ["accent_hover"] = "#6366f1", ["accent_pressed"] = "#4338ca", ["accent_text"] = "#4338ca",
                ["button_text"] = "#ffffff", ["tab_selected_text"] = "#ffffff",
                ["disabled_bg"] = "#e4e5e9", ["disabled_text"] = "#a0a2aa", ["progress"] = "#06b6d4",
            }),
            Make("purple", "퍼플 (게이밍)", new()
            {
                ["bg"] = "#14151b", ["bg_main"] = "#101116", ["panel"] = "#1a1c26",
                ["panel_hover"] = "#262838", ["border"] = "#2a2c3d", ["border_strong"] = "#45475a",
                ["text"] = "#e6e6e6", ["subtext"] = "#9a9ab0", ["accent"] = "#7c3aed",
                ["accent_hover"] = "#9061f9", ["accent_pressed"] = "#6425d0", ["accent_text"] = "#c4b5fd",
                ["button_text"] = "#ffffff", ["tab_selected_text"] = "#ffffff",
                ["disabled_bg"] = "#33354a", ["disabled_text"] = "#888888", ["progress"] = "#00e5ff",
            }),
            Make("blue",   "블루", new()
            {
                ["bg"] = "#0b1220", ["bg_main"] = "#080e1a", ["panel"] = "#101a2e",
                ["panel_hover"] = "#182541", ["border"] = "#1f2b45", ["border_strong"] = "#33456b",
                ["text"] = "#e4e9f2", ["subtext"] = "#8b98b3", ["accent"] = "#2563eb",
                ["accent_hover"] = "#3b82f6", ["accent_pressed"] = "#1d4ed8", ["accent_text"] = "#93c5fd",
                ["button_text"] = "#ffffff", ["tab_selected_text"] = "#ffffff",
                ["disabled_bg"] = "#25324d", ["disabled_text"] = "#7c879e", ["progress"] = "#38bdf8",
            }),
            Make("green",  "그린", new()
            {
                ["bg"] = "#0e1512", ["bg_main"] = "#0a100d", ["panel"] = "#16211b",
                ["panel_hover"] = "#1e2e26", ["border"] = "#26362c", ["border_strong"] = "#3c5245",
                ["text"] = "#e4efe7", ["subtext"] = "#93a89b", ["accent"] = "#16a34a",
                ["accent_hover"] = "#22c55e", ["accent_pressed"] = "#15803d", ["accent_text"] = "#86efac",
                ["button_text"] = "#ffffff", ["tab_selected_text"] = "#ffffff",
                ["disabled_bg"] = "#243830", ["disabled_text"] = "#7e9186", ["progress"] = "#4ade80",
            }),
            Make("red",    "레드", new()
            {
                ["bg"] = "#160d0f", ["bg_main"] = "#100a0b", ["panel"] = "#221317",
                ["panel_hover"] = "#2e1a20", ["border"] = "#3a1e23", ["border_strong"] = "#57303a",
                ["text"] = "#f1e4e6", ["subtext"] = "#b08890", ["accent"] = "#dc2626",
                ["accent_hover"] = "#ef4444", ["accent_pressed"] = "#b91c1c", ["accent_text"] = "#fca5a5",
                ["button_text"] = "#ffffff", ["tab_selected_text"] = "#ffffff",
                ["disabled_bg"] = "#3a2328", ["disabled_text"] = "#93777c", ["progress"] = "#fb7185",
            }),
            Make("orange", "오렌지", new()
            {
                ["bg"] = "#181209", ["bg_main"] = "#120d07", ["panel"] = "#241a0d",
                ["panel_hover"] = "#302512", ["border"] = "#3a2a14", ["border_strong"] = "#5a4020",
                ["text"] = "#f3e9d8", ["subtext"] = "#c2a173", ["accent"] = "#ea580c",
                ["accent_hover"] = "#f97316", ["accent_pressed"] = "#c2410c", ["accent_text"] = "#fdba74",
                ["button_text"] = "#ffffff", ["tab_selected_text"] = "#ffffff",
                ["disabled_bg"] = "#3d2e18", ["disabled_text"] = "#9c8560", ["progress"] = "#fbbf24",
            }),
        };

        var map = new Dictionary<string, ThemeDefinition>(StringComparer.OrdinalIgnoreCase);
        foreach (var t in ordered) map[t.Key] = t;
        return new ReadOnlyDictionary<string, ThemeDefinition>(map);
    }

    private static ThemeDefinition Make(string key, string label, Dictionary<string, string> colors)
        => new(key, label, new ReadOnlyDictionary<string, string>(colors));
}
