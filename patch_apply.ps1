$ErrorActionPreference = 'Stop'
$f = 'C:\Users\blues\Documents\OptiCore\OptiCore.UI\Views\Tabs\SettingsTab.xaml.cs'
Copy-Item $f "$f.bak_apply" -Force
$L = [IO.File]::ReadAllLines($f)
$enc = New-Object System.Text.UTF8Encoding($false)

$s = -1
for ($i = 0; $i -lt $L.Count; $i++) {
    if ($L[$i] -match 'private void OnApplyCustomThemeClick') { $s = $i; break }
}
if ($s -lt 0) { Write-Host 'FAIL: OnApplyCustomThemeClick 없음'; exit 1 }

$depth = 0
$e = -1
for ($i = $s; $i -lt $L.Count; $i++) {
    foreach ($ch in $L[$i].ToCharArray()) {
        if ($ch -eq [char]123) { $depth++ }
        elseif ($ch -eq [char]125) { $depth-- }
    }
    if ($depth -eq 0 -and $i -gt $s) { $e = $i; break }
}
if ($e -lt 0) { Write-Host 'FAIL: 끝 없음'; exit 1 }
Write-Host "OnApplyCustomThemeClick: $s ~ $e"

$newBody = @(
    '    private void OnApplyCustomThemeClick(object sender, RoutedEventArgs e)'
    '    {'
    '        try'
    '        {'
    '            int idx = CustomThemeCombo.SelectedIndex;'
    '            if (idx < 0 || _mainWindow is null) return;'
    '            if (idx >= _mainWindow.Settings.CustomThemes.Count) return;'
    '            var p = _mainWindow.Settings.CustomThemes[idx];'
    ''
    '            OptiCore.UI.Themes.ThemeApplicator.ApplyCustom(p);'
    '            _mainWindow.Settings.Theme = "custom:" + p.Name;'
    '            _mainWindow.SaveSettings();'
    '            _mainWindow.AddHistoryEntry("[테마] 커스텀 프로필 적용: " + p.Name);'
    '        }'
    '        catch { }'
    '    }'
)
$L = @($L[0..($s-1)]) + $newBody + @($L[($e+1)..($L.Count-1)])
[IO.File]::WriteAllLines($f, $L, $enc)
Write-Host 'APPLY_OK'
