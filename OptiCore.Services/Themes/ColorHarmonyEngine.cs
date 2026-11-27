using System;
using System.Collections.Generic;
using OptiCore.Models.Enums;

namespace OptiCore.Services.Themes;

/// <summary>
/// [v3.1.0] 색채 변환 + 조화 + WCAG 명암비 계산 엔진.
/// </summary>
public static class ColorHarmonyEngine
{
    public readonly record struct Rgb(byte R, byte G, byte B);
    public readonly record struct Hsl(double H, double S, double L);
    public readonly record struct Hsv(double H, double S, double V);
    public readonly record struct Cmyk(double C, double M, double Y, double K);

    // =================================================================
    // HEX <-> RGB
    // =================================================================
    public static Rgb HexToRgb(string hex)
    {
        if (string.IsNullOrWhiteSpace(hex)) return new Rgb(0, 0, 0);
        string h = hex.TrimStart('#');
        if (h.Length == 3) h = string.Concat(h[0], h[0], h[1], h[1], h[2], h[2]);
        if (h.Length != 6) return new Rgb(0, 0, 0);
        try
        {
            byte r = Convert.ToByte(h.Substring(0, 2), 16);
            byte g = Convert.ToByte(h.Substring(2, 2), 16);
            byte b = Convert.ToByte(h.Substring(4, 2), 16);
            return new Rgb(r, g, b);
        }
        catch { return new Rgb(0, 0, 0); }
    }

    public static string RgbToHex(Rgb rgb) => "#" + rgb.R.ToString("X2") + rgb.G.ToString("X2") + rgb.B.ToString("X2");

    // =================================================================
    // RGB <-> HSL
    // =================================================================
    public static Hsl RgbToHsl(Rgb rgb)
    {
        double r = rgb.R / 255.0;
        double g = rgb.G / 255.0;
        double b = rgb.B / 255.0;
        double max = Math.Max(r, Math.Max(g, b));
        double min = Math.Min(r, Math.Min(g, b));
        double l = (max + min) / 2.0;
        double h = 0, s = 0;
        double d = max - min;
        if (d > 1e-9)
        {
            s = l > 0.5 ? d / (2.0 - max - min) : d / (max + min);
            if (Math.Abs(max - r) < 1e-9) h = (g - b) / d + (g < b ? 6 : 0);
            else if (Math.Abs(max - g) < 1e-9) h = (b - r) / d + 2;
            else h = (r - g) / d + 4;
            h *= 60.0;
        }
        return new Hsl(h, s * 100.0, l * 100.0);
    }

    public static Rgb HslToRgb(Hsl hsl)
    {
        double h = (((hsl.H % 360.0) + 360.0) % 360.0) / 360.0;
        double s = Math.Clamp(hsl.S / 100.0, 0, 1);
        double l = Math.Clamp(hsl.L / 100.0, 0, 1);
        double r, g, b;
        if (s < 1e-9) { r = g = b = l; }
        else
        {
            double q = l < 0.5 ? l * (1 + s) : l + s - l * s;
            double p = 2 * l - q;
            r = HueToRgb(p, q, h + 1.0 / 3.0);
            g = HueToRgb(p, q, h);
            b = HueToRgb(p, q, h - 1.0 / 3.0);
        }
        return new Rgb(
            (byte)Math.Round(Math.Clamp(r, 0, 1) * 255),
            (byte)Math.Round(Math.Clamp(g, 0, 1) * 255),
            (byte)Math.Round(Math.Clamp(b, 0, 1) * 255));
    }

    private static double HueToRgb(double p, double q, double t)
    {
        if (t < 0) t += 1;
        if (t > 1) t -= 1;
        if (t < 1.0 / 6.0) return p + (q - p) * 6 * t;
        if (t < 1.0 / 2.0) return q;
        if (t < 2.0 / 3.0) return p + (q - p) * (2.0 / 3.0 - t) * 6;
        return p;
    }

    // =================================================================
    // RGB <-> HSV/HSB
    // =================================================================
    public static Hsv RgbToHsv(Rgb rgb)
    {
        double r = rgb.R / 255.0;
        double g = rgb.G / 255.0;
        double b = rgb.B / 255.0;
        double max = Math.Max(r, Math.Max(g, b));
        double min = Math.Min(r, Math.Min(g, b));
        double d = max - min;
        double h = 0;
        if (d > 1e-9)
        {
            if (Math.Abs(max - r) < 1e-9) h = 60 * (((g - b) / d) % 6);
            else if (Math.Abs(max - g) < 1e-9) h = 60 * ((b - r) / d + 2);
            else h = 60 * ((r - g) / d + 4);
        }
        if (h < 0) h += 360;
        double s = max < 1e-9 ? 0 : d / max;
        return new Hsv(h, s * 100.0, max * 100.0);
    }

    public static Rgb HsvToRgb(Hsv hsv)
    {
        double h = (((hsv.H % 360.0) + 360.0) % 360.0);
        double s = Math.Clamp(hsv.S / 100.0, 0, 1);
        double v = Math.Clamp(hsv.V / 100.0, 0, 1);
        double c = v * s;
        double x = c * (1 - Math.Abs(((h / 60.0) % 2) - 1));
        double m = v - c;
        double r = 0, g = 0, b = 0;
        if (h < 60) { r = c; g = x; }
        else if (h < 120) { r = x; g = c; }
        else if (h < 180) { g = c; b = x; }
        else if (h < 240) { g = x; b = c; }
        else if (h < 300) { r = x; b = c; }
        else { r = c; b = x; }
        return new Rgb(
            (byte)Math.Round(Math.Clamp(r + m, 0, 1) * 255),
            (byte)Math.Round(Math.Clamp(g + m, 0, 1) * 255),
            (byte)Math.Round(Math.Clamp(b + m, 0, 1) * 255));
    }

    // =================================================================
    // RGB <-> CMYK
    // =================================================================
    public static Cmyk RgbToCmyk(Rgb rgb)
    {
        double r = rgb.R / 255.0;
        double g = rgb.G / 255.0;
        double b = rgb.B / 255.0;
        double k = 1 - Math.Max(r, Math.Max(g, b));
        if (k >= 1 - 1e-9) return new Cmyk(0, 0, 0, 100);
        double c = (1 - r - k) / (1 - k);
        double m = (1 - g - k) / (1 - k);
        double y = (1 - b - k) / (1 - k);
        return new Cmyk(c * 100.0, m * 100.0, y * 100.0, k * 100.0);
    }

    public static Rgb CmykToRgb(Cmyk cmyk)
    {
        double c = Math.Clamp(cmyk.C / 100.0, 0, 1);
        double m = Math.Clamp(cmyk.M / 100.0, 0, 1);
        double y = Math.Clamp(cmyk.Y / 100.0, 0, 1);
        double k = Math.Clamp(cmyk.K / 100.0, 0, 1);
        double r = (1 - c) * (1 - k);
        double g = (1 - m) * (1 - k);
        double b = (1 - y) * (1 - k);
        return new Rgb(
            (byte)Math.Round(r * 255),
            (byte)Math.Round(g * 255),
            (byte)Math.Round(b * 255));
    }

    // =================================================================
    // 색채 조화 (6대 규칙)
    // =================================================================
    public static string[] GetHarmony(string baseHex, HarmonyRule rule)
    {
        var hsl = RgbToHsl(HexToRgb(baseHex));
        double h = hsl.H, s = hsl.S, l = hsl.L;
        var result = new List<string>();
        switch (rule)
        {
            case HarmonyRule.Complementary:
                result.Add(RgbToHex(HslToRgb(new Hsl((h + 180) % 360, s, l))));
                break;
            case HarmonyRule.SplitComplementary:
                result.Add(RgbToHex(HslToRgb(new Hsl((h + 150) % 360, s, l))));
                result.Add(RgbToHex(HslToRgb(new Hsl((h + 210) % 360, s, l))));
                break;
            case HarmonyRule.Monochromatic:
                result.Add(RgbToHex(HslToRgb(new Hsl(h, s, Math.Clamp(l - 20, 10, 90)))));
                result.Add(RgbToHex(HslToRgb(new Hsl(h, s, Math.Clamp(l + 20, 10, 90)))));
                break;
            case HarmonyRule.Analogous:
                result.Add(RgbToHex(HslToRgb(new Hsl((h + 30) % 360, s, l))));
                result.Add(RgbToHex(HslToRgb(new Hsl((h + 330) % 360, s, l))));
                break;
            case HarmonyRule.Triadic:
                result.Add(RgbToHex(HslToRgb(new Hsl((h + 120) % 360, s, l))));
                result.Add(RgbToHex(HslToRgb(new Hsl((h + 240) % 360, s, l))));
                break;
            case HarmonyRule.Square:
                result.Add(RgbToHex(HslToRgb(new Hsl((h + 90) % 360, s, l))));
                result.Add(RgbToHex(HslToRgb(new Hsl((h + 180) % 360, s, l))));
                result.Add(RgbToHex(HslToRgb(new Hsl((h + 270) % 360, s, l))));
                break;
        }
        return result.ToArray();
    }

    /// <summary>테마의 보조 accent 색상(secondary) 한 개를 반환.</summary>
    public static string GetAccentSecondary(string baseHex, HarmonyRule rule)
    {
        var arr = GetHarmony(baseHex, rule);
        return arr.Length > 0 ? arr[0] : baseHex;
    }

    // =================================================================
    // WCAG 2.1 명암비
    // =================================================================
    public static double GetLuminance(Rgb rgb)
    {
        double r = SrgbToLinear(rgb.R / 255.0);
        double g = SrgbToLinear(rgb.G / 255.0);
        double b = SrgbToLinear(rgb.B / 255.0);
        return 0.2126 * r + 0.7152 * g + 0.0722 * b;
    }

    private static double SrgbToLinear(double c)
    {
        return c <= 0.03928 ? c / 12.92 : Math.Pow((c + 0.055) / 1.055, 2.4);
    }

    public static double GetContrastRatio(string bgHex, string fgHex)
    {
        double l1 = GetLuminance(HexToRgb(bgHex));
        double l2 = GetLuminance(HexToRgb(fgHex));
        double lighter = Math.Max(l1, l2);
        double darker = Math.Min(l1, l2);
        return (lighter + 0.05) / (darker + 0.05);
    }

    /// <summary>배경에 대해 WCAG AA(4.5:1) 이상인 텍스트 색을 자동 선택.</summary>
    public static string GetReadableTextColor(string bgHex)
    {
        double light = GetContrastRatio(bgHex, "#EAEAEA");
        double dark = GetContrastRatio(bgHex, "#1A1A1C");
        return light >= dark ? "#EAEAEA" : "#1A1A1C";
    }

    public static bool MeetsWcagAa(string bgHex, string fgHex)
        => GetContrastRatio(bgHex, fgHex) >= 4.5;

    public static bool MeetsWcagAaa(string bgHex, string fgHex)
        => GetContrastRatio(bgHex, fgHex) >= 7.0;

    /// <summary>글로우/테두리용 반투명 틴트 HEX (알파 채널 8자리).</summary>
    public static string GetTintHex(string baseHex, byte alpha)
    {
        var rgb = HexToRgb(baseHex);
        return "#" + alpha.ToString("X2") + rgb.R.ToString("X2") + rgb.G.ToString("X2") + rgb.B.ToString("X2");
    }
}
