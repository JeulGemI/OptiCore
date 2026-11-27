$ErrorActionPreference = 'Stop'
$f = 'C:\Users\blues\Documents\OptiCore\OptiCore.UI\Themes\ThemeApplicator.cs'
Copy-Item $f "$f.bak_v310wcag" -Force
$L = [IO.File]::ReadAllLines($f)
$enc = New-Object System.Text.UTF8Encoding($false)

$hasWcag = $false
foreach ($line in $L) { if ($line -match 'ApplyWcagSync') { $hasWcag = $true; break } }
if ($hasWcag) { Write-Host '이미 적용'; exit 0 }

# Apply 메서드 끝 (마지막 } 앞)에 ApplyWcagSync 호출 + 메서드 추가
$endIdx = -1
for ($i = $L.Count - 1; $i -ge 0; $i--) { if ($L[$i].Trim() -eq '}') { $endIdx = $i; break } }
if ($endIdx -lt 0) { Write-Host 'FAIL: 클래스 끝 없음'; exit 1 }

# Apply 메서드의 마지막 로그 호출 이후에 ApplyWcagSync 호출 삽입
$logIdx = -1
for ($i = 0; $i -lt $L.Count; $i++) {
    if ($L[$i] -match 'MergedDictionaries " \+ merged\.Count \+ "개"') { $logIdx = $i; break }
}
if ($logIdx -ge 0) {
    # 로그 호출 후 } catch { } 다음 줄에 삽입
    $afterCatch = -1
    for ($i = $logIdx; $i -lt $logIdx + 6; $i++) {
        if ($L[$i].Trim() -eq 'catch { /* 무시 */ }') { $afterCatch = $i + 1; break }
    }
    if ($afterCatch -ge 0) {
        $ins = @(
            '',
            '        // v3.1.0: WCAG 명암비 자동 동기화',
            '        try { ApplyWcagSync(newDictionary); } catch { }'
        )
        $L = @($L[0..($afterCatch-1)]) + $ins + @($L[$afterCatch..($L.Count-1)])
        Write-Host 'ApplyWcagSync 호출 삽입'
        # 삽입으로 인해 endIdx 증가
        $endIdx += $ins.Count
    }
}

# 메서드 추가 (클래스 끝 }
$methods = @(
    '',
    '    /// <summary>[v3.1.0] 배경 명도 분석 → WCAG 4.5:1 만족 텍스트/테두리 색상 자동 적용.</summary>',
    '    private static void ApplyWcagSync(ResourceDictionary themeDict)',
    '    {',
    '        try',
    '        {',
    '            var app = Application.Current;',
    '            if (app is null) return;',
    '',
    '            string bgHex = "#14151B";',
    '            try',
    '            {',
    '                if (themeDict.Contains("BgColor"))',
    '                {',
    '                    var col = (System.Windows.Media.Color)themeDict["BgColor"];',
    '                    bgHex = "#" + col.R.ToString("X2") + col.G.ToString("X2") + col.B.ToString("X2");',
    '                }',
    '            }',
    '            catch { }',
    '',
    '            string textHex = OptiCore.Services.Themes.ColorHarmonyEngine.GetReadableTextColor(bgHex);',
    '            double contrast = OptiCore.Services.Themes.ColorHarmonyEngine.GetContrastRatio(bgHex, textHex);',
    '',
    '            // 서브텍스트: 알파 낮춘 톤 (60% 밝기)',
    '            string subHex = SubduedColor(textHex);',
    '',
    '            var wcag = new ResourceDictionary();',
    '            var textCol = HexToColor(textHex);',
    '            var subCol = HexToColor(subHex);',
    '',
    '            var textBrush = new System.Windows.Media.SolidColorBrush(textCol);',
    '            textBrush.Freeze();',
    '            var subBrush = new System.Windows.Media.SolidColorBrush(subCol);',
    '            subBrush.Freeze();',
    '',
    '            wcag["WcagTextBrush"] = textBrush;',
    '            wcag["WcagSubtextBrush"] = subBrush;',
    '            wcag["WcagContrastRatio"] = contrast;',
    '            wcag["WcagBgHex"] = bgHex;',
    '',
    '            // 기존 Wcag 사전 제거 후 삽입',
    '            var merged = app.Resources.MergedDictionaries;',
    '            var toRemove = merged.Where(d => d.Contains("WcagBgHex")).ToList();',
    '            foreach (var d in toRemove) merged.Remove(d);',
    '            merged.Insert(0, wcag);',
    '',
    '            try',
    '            {',
    '                OptiCore.Services.Logging.LogService.Instance.Write(',
    '                    "[WCAG] 배경 " + bgHex + " → 텍스트 " + textHex + " (명암비 " + contrast.ToString("F2") + ":1)");',
    '            }',
    '            catch { }',
    '        }',
    '        catch { }',
    '    }',
    '',
    '    private static string SubduedColor(string hex)',
    '    {',
    '        try',
    '        {',
    '            var rgb = OptiCore.Services.Themes.ColorHarmonyEngine.HexToRgb(hex);',
    '            byte r = (byte)Math.Max(60, (rgb.R * 65) / 100);',
    '            byte g = (byte)Math.Max(60, (rgb.G * 65) / 100);',
    '            byte b = (byte)Math.Max(60, (rgb.B * 65) / 100);',
    '            return "#" + r.ToString("X2") + g.ToString("X2") + b.ToString("X2");',
    '        }',
    '        catch { return hex; }',
    '    }',
    '',
    '    private static System.Windows.Media.Color HexToColor(string hex)',
    '    {',
    '        try',
    '        {',
    '            var rgb = OptiCore.Services.Themes.ColorHarmonyEngine.HexToRgb(hex);',
    '            return System.Windows.Media.Color.FromRgb(rgb.R, rgb.G, rgb.B);',
    '        }',
    '        catch { return System.Windows.Media.Colors.White; }',
    '    }'
)
$L = @($L[0..($endIdx-1)]) + $methods + @($L[$endIdx..($L.Count-1)])
[IO.File]::WriteAllLines($f, $L, $enc)
Write-Host 'WCAG_OK'
