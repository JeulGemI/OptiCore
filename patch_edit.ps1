$ErrorActionPreference = 'Stop'
$f = 'C:\Users\blues\Documents\OptiCore\OptiCore.UI\Views\Tabs\SettingsTab.xaml.cs'
Copy-Item $f "$f.bak_edit" -Force
$L = [IO.File]::ReadAllLines($f)
$enc = New-Object System.Text.UTF8Encoding($false)

$has = $false
foreach ($line in $L) { if ($line -match 'OnEditCustomThemeClick') { $has = $true; break } }
if ($has) { Write-Host '이미 적용'; exit 0 }

$endIdx = -1
for ($i = $L.Count - 1; $i -ge 0; $i--) { if ($L[$i].Trim() -eq '}') { $endIdx = $i; break } }
if ($endIdx -lt 0) { Write-Host 'FAIL: 클래스 끝 없음'; exit 1 }

$methods = @(
    ''
    '    private void OnEditCustomThemeClick(object sender, RoutedEventArgs e)'
    '    {'
    '        try'
    '        {'
    '            int idx = CustomThemeCombo.SelectedIndex;'
    '            if (idx < 0 || _mainWindow is null) return;'
    '            if (idx >= _mainWindow.Settings.CustomThemes.Count) return;'
    '            var original = _mainWindow.Settings.CustomThemes[idx];'
    ''
    '            var dlg = new OptiCore.UI.Views.Dialogs.ColorPaletteDialog(original.BaseColorHex);'
    '            dlg.Owner = Window.GetWindow(this);'
    '            if (dlg.ShowDialog() != true || dlg.Result is null) return;'
    ''
    '            var updated = dlg.Result;'
    '            updated.Name = original.Name;'
    '            _mainWindow.Settings.CustomThemes[idx] = updated;'
    '            _mainWindow.SaveSettings();'
    '            RefreshCustomThemeList();'
    '            _mainWindow.AddHistoryEntry("[테마] 커스텀 프로필 수정: " + updated.Name);'
    '        }'
    '        catch { }'
    '    }'
)
$L = @($L[0..($endIdx-1)]) + $methods + @($L[$endIdx..($L.Count-1)])
[IO.File]::WriteAllLines($f, $L, $enc)
Write-Host 'EDIT_OK'
