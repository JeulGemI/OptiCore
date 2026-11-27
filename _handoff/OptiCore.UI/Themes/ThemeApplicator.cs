using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows;
using System.Windows.Media;
using OptiCore.Models.Settings;
using OptiCore.Services.Themes;

namespace OptiCore.UI.Themes;

public static class ThemeApplicator
{
    private const string ThemeSuffix = "Theme.xaml";
    private const string PlaceholderSuffix = "ThemeDictionary.xaml";
    private const string CustomMarker = "__OptiCoreCustomTheme";
    private const string WcagMarker = "WcagBgHex";

    public static void Apply(string themeKey)
    {
        string normalized = ThemeService.Normalize(themeKey);
        string capitalized = char.ToUpperInvariant(normalized[0]) + normalized.Substring(1).ToLowerInvariant();
        string sourcePath = "Themes/" + capitalized + ThemeSuffix;

        var app = Application.Current;
        if (app is null) return;
        var merged = app.Resources.MergedDictionaries;

        RemoveCustomDictionaries(merged);
        RemoveWcagDictionary(merged);
        RemoveBaseThemeDictionaries(merged);

        var newDictionary = new ResourceDictionary { Source = new Uri(sourcePath, UriKind.Relative) };
        merged.Insert(0, newDictionary);

        try
        {
            OptiCore.Services.Logging.LogService.Instance.Write("[테마] 기본 적용: " + normalized + " (사전 " + merged.Count + "개)");
        }
        catch { }
    }

    public static void ApplyCustom(CustomThemeProfile profile)
    {
        if (profile is null) return;
        var app = Application.Current;
        if (app is null) return;
        var merged = app.Resources.MergedDictionaries;

        RemoveCustomDictionaries(merged);
        RemoveWcagDictionary(merged);
        RemoveBaseThemeDictionaries(merged);

        var dict = BuildCustomDictionary(profile);
        if (dict is null) return;
        merged.Insert(0, dict);

        ApplyWcagSync(dict);

        try
        {
            OptiCore.Services.Logging.LogService.Instance.Write("[테마] 커스텀 적용: " + profile.Name + " / " + profile.BaseColorHex);
        }
        catch { }
    }

    private static void RemoveBaseThemeDictionaries(IList<ResourceDictionary> merged)
    {
        var toRemove = merged.Where(d =>
        {
            string src = d.Source?.OriginalString ?? string.Empty;
            return src.EndsWith(ThemeSuffix, StringComparison.OrdinalIgnoreCase)
                && !src.EndsWith(PlaceholderSuffix, StringComparison.OrdinalIgnoreCase);
        }).ToList();
        foreach (var d in toRemove) merged.Remove(d);
    }

    private static void RemoveCustomDictionaries(IList<ResourceDictionary> merged)
    {
        var toRemove = merged.Where(d => d.Contains(CustomMarker)).ToList();
        foreach (var d in toRemove) merged.Remove(d);
    }

    private static void RemoveWcagDictionary(IList<ResourceDictionary> merged)
    {
        var toRemove = merged.Where(d => d.Contains(WcagMarker)).ToList();
        foreach (var d in toRemove) merged.Remove(d);
    }

    private static ResourceDictionary? BuildCustomDictionary(CustomThemeProfile p)
    {
        try
        {
            var dict = new ResourceDictionary();
            dict[CustomMarker] = true;

            var baseRgb = ColorHarmonyEngine.HexToRgb(p.BaseColorHex);
            var baseHsl = ColorHarmonyEngine.RgbToHsl(baseRgb);
            bool isLight = ColorHarmonyEngine.GetLuminance(baseRgb) > 0.55;

            string bgHex, bgMainHex, panelHex, panelHoverHex, borderHex, borderStrongHex;
            string textHex, subtextHex, disabledBgHex, disabledTextHex;

            if (isLight)
            {
                bgHex = "#F4F5F7"; bgMainHex = "#ECEEF1"; panelHex = "#FFFFFF";
                panelHoverHex = "#EEF0F4"; borderHex = "#D8DAE0"; borderStrongHex = "#B9BCC4";
                textHex = "#20222A"; subtextHex = "#5B5E69";
                disabledBgHex = "#E4E5E9"; disabledTextHex = "#A0A2AA";
            }
            else
            {
                bgHex = ColorHarmonyEngine.RgbToHex(ColorHarmonyEngine.HslToRgb(new ColorHarmonyEngine.Hsl(baseHsl.H, Math.Min(baseHsl.S, 25), 9)));
                bgMainHex = ColorHarmonyEngine.RgbToHex(ColorHarmonyEngine.HslToRgb(new ColorHarmonyEngine.Hsl(baseHsl.H, Math.Min(baseHsl.S, 25), 7)));
                panelHex = ColorHarmonyEngine.RgbToHex(ColorHarmonyEngine.HslToRgb(new ColorHarmonyEngine.Hsl(baseHsl.H, Math.Min(baseHsl.S, 30), 13)));
                panelHoverHex = ColorHarmonyEngine.RgbToHex(ColorHarmonyEngine.HslToRgb(new ColorHarmonyEngine.Hsl(baseHsl.H, Math.Min(baseHsl.S, 30), 20)));
                borderHex = ColorHarmonyEngine.RgbToHex(ColorHarmonyEngine.HslToRgb(new ColorHarmonyEngine.Hsl(baseHsl.H, Math.Min(baseHsl.S, 30), 22)));
                borderStrongHex = ColorHarmonyEngine.RgbToHex(ColorHarmonyEngine.HslToRgb(new ColorHarmonyEngine.Hsl(baseHsl.H, Math.Min(baseHsl.S, 30), 32)));
                textHex = "#EAEAEA"; subtextHex = "#9A9AB0";
                disabledBgHex = "#33354A"; disabledTextHex = "#888888";
            }

            string accentHex = p.BaseColorHex;
            double hoverL = isLight ? Math.Max(baseHsl.L - 8, 25) : Math.Min(baseHsl.L + 12, 80);
            double pressedL = isLight ? Math.Max(baseHsl.L - 18, 18) : Math.Max(baseHsl.L - 12, 20);
            double accentTextL = isLight ? Math.Max(baseHsl.L - 25, 18) : Math.Min(baseHsl.L + 30, 88);

            string accentHoverHex = ColorHarmonyEngine.RgbToHex(ColorHarmonyEngine.HslToRgb(new ColorHarmonyEngine.Hsl(baseHsl.H, baseHsl.S, hoverL)));
            string accentPressedHex = ColorHarmonyEngine.RgbToHex(ColorHarmonyEngine.HslToRgb(new ColorHarmonyEngine.Hsl(baseHsl.H, baseHsl.S, pressedL)));
            string accentTextHex = ColorHarmonyEngine.RgbToHex(ColorHarmonyEngine.HslToRgb(new ColorHarmonyEngine.Hsl(baseHsl.H, Math.Min(baseHsl.S + 10, 90), accentTextL)));
            string buttonTextHex = ColorHarmonyEngine.GetReadableTextColor(accentHex);
            string secondaryHex = string.IsNullOrEmpty(p.SecondaryColorHex) ? ColorHarmonyEngine.GetAccentSecondary(p.BaseColorHex, p.HarmonyRule) : p.SecondaryColorHex;

            dict["BgColor"] = HexToColor(bgHex);
            dict["BgMainColor"] = HexToColor(bgMainHex);
            dict["PanelColor"] = HexToColor(panelHex);
            dict["PanelHoverColor"] = HexToColor(panelHoverHex);
            dict["BorderColor"] = HexToColor(borderHex);
            dict["BorderStrongColor"] = HexToColor(borderStrongHex);
            dict["TextColor"] = HexToColor(textHex);
            dict["SubtextColor"] = HexToColor(subtextHex);
            dict["AccentColor"] = HexToColor(accentHex);
            dict["AccentHoverColor"] = HexToColor(accentHoverHex);
            dict["AccentPressedColor"] = HexToColor(accentPressedHex);
            dict["AccentTextColor"] = HexToColor(accentTextHex);
            dict["ButtonTextColor"] = HexToColor(buttonTextHex);
            dict["TabSelectedTextColor"] = HexToColor(buttonTextHex);
            dict["DisabledBgColor"] = HexToColor(disabledBgHex);
            dict["DisabledTextColor"] = HexToColor(disabledTextHex);
            dict["ProgressColor"] = HexToColor(secondaryHex);

            if (p.IsGradient) { dict["BgBrush"] = MakeGradientBrush(bgHex, secondaryHex, p.GradientIntensity); } else { dict["BgBrush"] = MakeBrush(bgHex); }
            dict["BgMainBrush"] = MakeBrush(bgMainHex);
            dict["PanelBrush"] = MakeBrush(panelHex);
            dict["PanelHoverBrush"] = MakeBrush(panelHoverHex);
            dict["BorderBrush"] = MakeBrush(borderHex);
            dict["BorderStrongBrush"] = MakeBrush(borderStrongHex);
            dict["TextBrush"] = MakeBrush(textHex);
            dict["SubtextBrush"] = MakeBrush(subtextHex);
            dict["AccentBrush"] = MakeBrush(accentHex);
            dict["AccentHoverBrush"] = MakeBrush(accentHoverHex);
            dict["AccentPressedBrush"] = MakeBrush(accentPressedHex);
            dict["AccentTextBrush"] = MakeBrush(accentTextHex);
            dict["ButtonTextBrush"] = MakeBrush(buttonTextHex);
            dict["TabSelectedTextBrush"] = MakeBrush(buttonTextHex);
            dict["DisabledBgBrush"] = MakeBrush(disabledBgHex);
            dict["DisabledTextBrush"] = MakeBrush(disabledTextHex);
            dict["ProgressBrush"] = MakeBrush(secondaryHex);

            dict["CardBackgroundBrush"] = MakeBrush(panelHex);
            dict["PanelBorderBrush"] = MakeBrush(borderHex);
            dict["HighlightBrush"] = MakeBrush(accentHex);
            dict["GaugeBrush"] = MakeBrush(secondaryHex);

            return dict;
        }
        catch { return null; }
    }

    private static SolidColorBrush MakeBrush(string hex)
    {
        var c = HexToColor(hex);
        var b = new SolidColorBrush(c);
        b.Freeze();
        return b;
    }

    private static Color HexToColor(string hex)
    {
        try
        {
            var rgb = ColorHarmonyEngine.HexToRgb(hex);
            return Color.FromRgb(rgb.R, rgb.G, rgb.B);
        }
        catch { return Colors.White; }
    }

    private static void ApplyWcagSync(ResourceDictionary themeDict)
    {
        try
        {
            var app = Application.Current;
            if (app is null) return;
            string bgHex = "#14151B";
            try
            {
                if (themeDict.Contains("BgColor"))
                {
                    var col = (Color)themeDict["BgColor"];
                    bgHex = "#" + col.R.ToString("X2") + col.G.ToString("X2") + col.B.ToString("X2");
                }
            }
            catch { }

            string textHex = ColorHarmonyEngine.GetReadableTextColor(bgHex);
            double contrast = ColorHarmonyEngine.GetContrastRatio(bgHex, textHex);

            var wcag = new ResourceDictionary();
            wcag["WcagTextBrush"] = MakeBrush(textHex);
            wcag[WcagMarker] = bgHex;
            wcag["WcagContrastRatio"] = contrast;

            var merged = app.Resources.MergedDictionaries;
            var toRemove = merged.Where(d => d.Contains(WcagMarker)).ToList();
            foreach (var d in toRemove) merged.Remove(d);
            merged.Insert(0, wcag);
        }
        catch { }
    }

    private static LinearGradientBrush MakeGradientBrush(string hexA, string hexB, double intensity)
    {
        string hexB2 = LerpHex(hexA, hexB, intensity);
        var ca = HexToColor(hexA);
        var cb = HexToColor(hexB2);
        var gb = new LinearGradientBrush(ca, cb, new Point(0, 0), new Point(1, 1));
        gb.Freeze();
        return gb;
    }

    private static string LerpHex(string hexA, string hexB, double t)
    {
        t = Math.Clamp(t, 0, 1);
        var a = ColorHarmonyEngine.HexToRgb(hexA);
        var b = ColorHarmonyEngine.HexToRgb(hexB);
        byte r = (byte)Math.Round(a.R + (b.R - a.R) * t);
        byte g = (byte)Math.Round(a.G + (b.G - a.G) * t);
        byte bl = (byte)Math.Round(a.B + (b.B - a.B) * t);
        return "#" + r.ToString("X2") + g.ToString("X2") + bl.ToString("X2");
    }
}
