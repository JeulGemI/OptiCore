using System;
using System.Collections.Generic;
using System.Windows;
using System.Windows.Media;

namespace OptiCore.UI.Themes
{
    public static class RebuildThemeManager
    {
        public static int CurrentThemeIndex { get; private set; } = 0;
        public static event Action<int>? ThemeChanged;

        public static string GetThemeDisplayName(int themeIndex) => themeIndex switch
        {
            1 => "다크 그레이",
            2 => "라이트 (화이트)",
            _ => "딥 블랙 (OLED)"
        };

        public static SolidColorBrush GetBrush(string key, string fallbackHex)
        {
            if (Application.Current?.TryFindResource(key) is SolidColorBrush sb) return sb;
            var fb = new SolidColorBrush((Color)ColorConverter.ConvertFromString(fallbackHex));
                        return fb;
        }

        public static void ApplyTheme(int themeIndex)
        {
            int normalized = (themeIndex is 1 or 2) ? themeIndex : 0;
            CurrentThemeIndex = normalized;

            var res = Application.Current?.Resources;
            if (res == null) return;

            var palette = normalized switch
            {
                // 1: 다크 그레이
                1 => new Dictionary<string, string>
                {
                    ["ThemeBgBase"]           = "#FF181A1F",
                    ["ThemeBgSidebar"]        = "#FF1F2229",
                    ["ThemeBgSubtle"]         = "#FF252932",
                    ["ThemeBgCard"]           = "#FF2B303B",
                    ["ThemeBgHover"]          = "#FF363C4A",
                    ["ThemeBorderSubtle"]     = "#FF323846",
                    ["ThemeBorderMuted"]      = "#FF3B4252",
                    ["ThemeBorderDefault"]    = "#FF434C5E",
                    ["ThemeBorderStrong"]     = "#FF525D73",
                    ["ThemeTextPrimary"]      = "#FFF8FAFC",
                    ["ThemeTextBody"]         = "#FFE2E8F0",
                    ["ThemeTextSecondary"]    = "#FFCBD5E1",
                    ["ThemeTextMuted"]        = "#FF94A3B8",
                    ["ThemeAccentBg"]         = "#FF1E3A5F",
                    ["ThemeAccentSoftBg"]     = "#FF273449",
                    ["ThemeAccentBorder"]     = "#FF2563EB",
                    ["ThemeAccentText"]       = "#FF60A5FA",
                    ["ThemeScrollThumb"]      = "#FF475569",
                    ["ThemeScrollThumbHover"] = "#FF64748B"
                },
                // 2: 라이트 (화이트 고대비 + 부드러운 회색 스크롤/호버 + 밝은 블루 강조)
                2 => new Dictionary<string, string>
                {
                    ["ThemeBgBase"]           = "#FFF1F5F9",
                    ["ThemeBgSidebar"]        = "#FFE2E8F0",
                    ["ThemeBgSubtle"]         = "#FFF8FAFC",
                    ["ThemeBgCard"]           = "#FFFFFFFF",
                    ["ThemeBgHover"]          = "#FFCBD5E1",
                    ["ThemeBorderSubtle"]     = "#FFE2E8F0",
                    ["ThemeBorderMuted"]      = "#FFCBD5E1",
                    ["ThemeBorderDefault"]    = "#FFCBD5E1",
                    ["ThemeBorderStrong"]     = "#FF94A3B8",
                    ["ThemeTextPrimary"]      = "#FF0F172A",
                    ["ThemeTextBody"]         = "#FF1E293B",
                    ["ThemeTextSecondary"]    = "#FF475569",
                    ["ThemeTextMuted"]        = "#FF64748B",
                    ["ThemeAccentBg"]         = "#FFBFDBFE",
                    ["ThemeAccentSoftBg"]     = "#FFE0F2FE",
                    ["ThemeAccentBorder"]     = "#FF2563EB",
                    ["ThemeAccentText"]       = "#FF1E40AF",
                    ["ThemeScrollThumb"]      = "#FFCBD5E1",
                    ["ThemeScrollThumbHover"] = "#FF94A3B8"
                },
                // 0: 딥 블랙 (OLED / 기본값)
                _ => new Dictionary<string, string>
                {
                    ["ThemeBgBase"]           = "#FF09090B",
                    ["ThemeBgSidebar"]        = "#FF0F0F12",
                    ["ThemeBgSubtle"]         = "#FF111114",
                    ["ThemeBgCard"]           = "#FF18181B",
                    ["ThemeBgHover"]          = "#FF27272A",
                    ["ThemeBorderSubtle"]     = "#FF232328",
                    ["ThemeBorderMuted"]      = "#FF27272A",
                    ["ThemeBorderDefault"]    = "#FF2E2E33",
                    ["ThemeBorderStrong"]     = "#FF3F3F46",
                    ["ThemeTextPrimary"]      = "#FFFFFFFF",
                    ["ThemeTextBody"]         = "#FFE4E4E7",
                    ["ThemeTextSecondary"]    = "#FFA1A1AA",
                    ["ThemeTextMuted"]        = "#FF71717A",
                    ["ThemeAccentBg"]         = "#FF1E293B",
                    ["ThemeAccentSoftBg"]     = "#FF242B38",
                    ["ThemeAccentBorder"]     = "#FF2563EB",
                    ["ThemeAccentText"]       = "#FF60A5FA",
                    ["ThemeScrollThumb"]      = "#FF3F3F46",
                    ["ThemeScrollThumbHover"] = "#FF52525B"
                }
            };

            foreach (var kv in palette)
            {
                var color = (Color)ColorConverter.ConvertFromString(kv.Value);
                if (res.Contains(kv.Key) && res[kv.Key] is SolidColorBrush existing && !existing.IsFrozen)
                {
                    existing.Color = color;
                }
                else
                {
                    res[kv.Key] = new SolidColorBrush(color);
                }
            }

            // Window 로컬 브러시 키(CardBackgroundBrush 등)도 함께 동기화
            if (Application.Current?.Windows != null)
            {
                foreach (Window win in Application.Current.Windows)
                {
                    if (win.Resources.Contains("CardBackgroundBrush"))
                        win.Resources["CardBackgroundBrush"] = res["ThemeAccentBg"];
                    if (win.Resources.Contains("TextPrimaryBrush"))
                        win.Resources["TextPrimaryBrush"] = res["ThemeTextPrimary"];
                    if (win.Resources.Contains("TextSecondaryBrush"))
                        win.Resources["TextSecondaryBrush"] = res["ThemeTextSecondary"];
                }
            }

            ThemeChanged?.Invoke(normalized);
        }
    }
}