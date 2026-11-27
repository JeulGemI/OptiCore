$ErrorActionPreference = 'Stop'
$f = 'C:\Users\blues\Documents\OptiCore\OptiCore.UI\Views\Tabs\SettingsTab.xaml.cs'
Copy-Item $f "$f.bak_v310themes" -Force
$L = [IO.File]::ReadAllLines($f)
$enc = New-Object System.Text.UTF8Encoding($false)

$s = -1
for ($i = 0; $i -lt $L.Count; $i++) {
    if ($L[$i] -match 'private void OnLoaded') { $s = $i; break }
}
if ($s -lt 0) { Write-Host 'FAIL: OnLoaded 없음'; exit 1 }

$depth = 0
$e = -1
for ($i = $s; $i -lt $L.Count; $i++) {
    foreach ($ch in $L[$i].ToCharArray()) {
        if ($ch -eq [char]123) { $depth++ }
        elseif ($ch -eq [char]125) { $depth-- }
    }
    if ($depth -eq 0 -and $i -gt $s) { $e = $i; break }
}
if ($e -lt 0) { Write-Host 'FAIL: OnLoaded 끝 없음'; exit 1 }

$hasRefresh = $false
foreach ($line in $L) { if ($line -match 'RefreshCustomThemeList') { $hasRefresh = $true; break } }
if (-not $hasRefresh) {
    $ins = @(
        '',
        '            // v3.1.0: 커스텀 테마 프로필 목록 초기화',
        '            try { RefreshCustomThemeList(); } catch { }'
    )
    $L = @($L[0..($e-1)]) + $ins + @($L[$e..($L.Count-1)])
    Write-Host 'OnLoaded 호출 삽입'
}

$endIdx = -1
for ($i = $L.Count - 1; $i -ge 0; $i--) { if ($L[$i].Trim() -eq '}') { $endIdx = $i; break } }

$hasMethods = $false
foreach ($line in $L) { if ($line -match 'private void RefreshCustomThemeList') { $hasMethods = $true; break } }
if (-not $hasMethods) {
    $methods = @(
        '',
        '    // =================================================================',
        '    // [v3.1.0] 커스텀 테마 프로필',
        '    // =================================================================',
        '    private void RefreshCustomThemeList()',
        '    {',
        '        try',
        '        {',
        '            if (_mainWindow is null || CustomThemeCombo is null) return;',
        '            CustomThemeCombo.Items.Clear();',
        '            foreach (var p in _mainWindow.Settings.CustomThemes)',
        '            {',
        '                CustomThemeCombo.Items.Add(p.Name + " (" + p.BaseColorHex + ")");',
        '            }',
        '            if (CustomThemeCombo.Items.Count > 0) CustomThemeCombo.SelectedIndex = 0;',
        '        }',
        '        catch { }',
        '    }',
        '',
        '    private void OnCreateCustomThemeClick(object sender, RoutedEventArgs e)',
        '    {',
        '        try',
        '        {',
        '            var dlg = new OptiCore.UI.Views.Dialogs.ColorPaletteDialog();',
        '            dlg.Owner = Window.GetWindow(this);',
        '            if (dlg.ShowDialog() != true || dlg.Result is null) return;',
        '            if (_mainWindow is null) return;',
        '            _mainWindow.Settings.CustomThemes.Add(dlg.Result);',
        '            _mainWindow.SaveSettings();',
        '            RefreshCustomThemeList();',
        '            _mainWindow.AddHistoryEntry("[테마] 커스텀 프로필 저장: " + dlg.Result.Name);',
        '        }',
        '        catch { }',
        '    }',
        '',
        '    private void OnApplyCustomThemeClick(object sender, RoutedEventArgs e)',
        '    {',
        '        try',
        '        {',
        '            int idx = CustomThemeCombo.SelectedIndex;',
        '            if (idx < 0 || _mainWindow is null) return;',
        '            if (idx >= _mainWindow.Settings.CustomThemes.Count) return;',
        '            var p = _mainWindow.Settings.CustomThemes[idx];',
        '',
        '            var app = Application.Current;',
        '            if (app is null) return;',
        '            var res = new ResourceDictionary();',
        '            var rgb = OptiCore.Services.Themes.ColorHarmonyEngine.HexToRgb(p.BaseColorHex);',
        '            res["AccentColor"] = Color.FromRgb(rgb.R, rgb.G, rgb.B);',
        '            res["AccentBrush"] = new SolidColorBrush(Color.FromRgb(rgb.R, rgb.G, rgb.B));',
        '            app.Resources.MergedDictionaries.Insert(0, res);',
        '',
        '            _mainWindow.AddHistoryEntry("[테마] 커스텀 프로필 적용: " + p.Name);',
        '        }',
        '        catch { }',
        '    }',
        '',
        '    private void OnDeleteCustomThemeClick(object sender, RoutedEventArgs e)',
        '    {',
        '        try',
        '        {',
        '            int idx = CustomThemeCombo.SelectedIndex;',
        '            if (idx < 0 || _mainWindow is null) return;',
        '            if (idx >= _mainWindow.Settings.CustomThemes.Count) return;',
        '            var p = _mainWindow.Settings.CustomThemes[idx];',
        '            _mainWindow.Settings.CustomThemes.RemoveAt(idx);',
        '            _mainWindow.SaveSettings();',
        '            RefreshCustomThemeList();',
        '            _mainWindow.AddHistoryEntry("[테마] 커스텀 프로필 삭제: " + p.Name);',
        '        }',
        '        catch { }',
        '    }',
        '',
        '    private void OnCopyCustomThemeCodeClick(object sender, RoutedEventArgs e)',
        '    {',
        '        try',
        '        {',
        '            int idx = CustomThemeCombo.SelectedIndex;',
        '            if (idx < 0 || _mainWindow is null) return;',
        '            if (idx >= _mainWindow.Settings.CustomThemes.Count) return;',
        '            string code = _mainWindow.Settings.CustomThemes[idx].ToShareCode();',
        '            if (string.IsNullOrEmpty(code)) return;',
        '            System.Windows.Clipboard.SetText(code);',
        '            _mainWindow.AddHistoryEntry("[테마] 공유 코드 복사");',
        '        }',
        '        catch { }',
        '    }',
        '',
        '    private void OnPasteThemeCodeClick(object sender, RoutedEventArgs e)',
        '    {',
        '        try',
        '        {',
        '            if (_mainWindow is null) return;',
        '            if (!System.Windows.Clipboard.ContainsText()) return;',
        '            string code = System.Windows.Clipboard.GetText();',
        '            var p = OptiCore.Models.Settings.CustomThemeProfile.FromShareCode(code);',
        '            if (p is null) return;',
        '            _mainWindow.Settings.CustomThemes.Add(p);',
        '            _mainWindow.SaveSettings();',
        '            RefreshCustomThemeList();',
        '            _mainWindow.AddHistoryEntry("[테마] 공유 코드 가져오기: " + p.Name);',
        '        }',
        '        catch { }',
        '    }'
    )
    $L = @($L[0..($endIdx-1)]) + $methods + @($L[$endIdx..($L.Count-1)])
    Write-Host '5개 메서드 삽입'
}

[IO.File]::WriteAllLines($f, $L, $enc)
Write-Host 'SETTAB_CS_OK'
