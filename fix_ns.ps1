$files = @(
    'App.xaml.cs',
    'MainWindow.xaml.cs',
    'Views\Tabs\DiagnosticsToolsTab.xaml.cs',
    'Views\Tabs\SettingsTab.xaml.cs',
    'Views\Dialogs\GameProfileDialog.xaml.cs',
    'Views\Dialogs\ProcessPickerDialog.xaml.cs',
    'Views\Tabs\SubTabs\DebloatSubTab.xaml.cs',
    'Views\Tabs\SubTabs\DiskCleanupSubTab.xaml.cs',
    'Views\Tabs\SubTabs\StartupSubTab.xaml.cs'
)
$root = 'C:\Users\blues\Documents\OptiCore\OptiCore.UI'
foreach ($rel in $files) {
    $f = Join-Path $root $rel
    if (-not (Test-Path $f)) { Write-Host "SKIP: $rel"; continue }
    $c = [IO.File]::ReadAllText($f, [Text.Encoding]::UTF8)
    $c = $c.Replace('using OptiCore.UI.Views.Dialogs;namespace', "using OptiCore.UI.Views.Dialogs;`r`nnamespace")
    $c = [regex]::Replace($c, '(namespace\s+([A-Za-z_][\w\.]*);)\r?\nnamespace\s+\2;', '$1')
    [IO.File]::WriteAllText($f, $c, (New-Object System.Text.UTF8Encoding($false)))
    Write-Host "FIXED: $rel"
}
