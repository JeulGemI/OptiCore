$ErrorActionPreference = 'Stop'
$f = 'C:\Users\blues\Documents\OptiCore\OptiCore.UI\MainWindow.xaml.cs'
Copy-Item $f "$f.bak_blackfix" -Force
$L = [IO.File]::ReadAllLines($f)
$enc = New-Object System.Text.UTF8Encoding($false)

# --- A. OnWindowLoaded에 IsVisibleChanged + Activated 재적용 훅 추가 ---
$s = -1
for ($i = 0; $i -lt $L.Count; $i++) {
    if ($L[$i] -match 'private void OnWindowLoaded') { $s = $i; break }
}
if ($s -lt 0) { Write-Host 'FAIL: OnWindowLoaded 없음'; exit 1 }

$depth = 0
$e = -1
for ($i = $s; $i -lt $L.Count; $i++) {
    foreach ($ch in $L[$i].ToCharArray()) {
        if ($ch -eq [char]123) { $depth++ }
        elseif ($ch -eq [char]125) { $depth-- }
    }
    if ($depth -eq 0 -and $i -gt $s) { $e = $i; break }
}

$hasHook = $false
foreach ($line in $L) { if ($line -match 'IsVisibleChanged \+= OnWindowVisibleChanged') { $hasHook = $true; break } }
if (-not $hasHook) {
    $ins = @(
        '',
        '        // v3.1.0: 트레이 복귀 시 Mica 백드롭 재적용 (검은 화면 방지)',
        '        try { IsVisibleChanged += OnWindowVisibleChanged; } catch { }',
        '        try { Activated += OnWindowActivated; } catch { }'
    )
    $L = @($L[0..($e-1)]) + $ins + @($L[$e..($L.Count-1)])
    Write-Host 'A: 재적용 훅 삽입'
}

# --- B. 3개 신규 메서드 (클래스 끝) ---
$endIdx = -1
for ($i = $L.Count - 1; $i -ge 0; $i--) { if ($L[$i].Trim() -eq '}') { $endIdx = $i; break } }

$hasMethod = $false
foreach ($line in $L) { if ($line -match 'private void OnWindowVisibleChanged') { $hasMethod = $true; break } }
if (-not $hasMethod) {
    $methods = @(
        '',
        '    // =================================================================',
        '    // [v3.1.0] Mica 백드롭 재적용 (트레이 복귀)',
        '    // =================================================================',
        '    private void OnWindowVisibleChanged(object? sender, EventArgs e)',
        '    {',
        '        try',
        '        {',
        '            if (IsVisible)',
        '            {',
        '                Dispatcher.InvokeAsync(() => {',
        '                    try { ApplyBackdrop(_settings.WindowBackdrop); } catch { }',
        '                    try { ApplyDarkModeToTitleBar(IsSystemDarkMode()); } catch { }',
        '                }, System.Windows.Threading.DispatcherPriority.Loaded);',
        '            }',
        '        }',
        '        catch { }',
        '    }',
        '',
        '    private void OnWindowActivated(object? sender, EventArgs e)',
        '    {',
        '        try',
        '        {',
        '            if (_settings.WindowBackdrop != "None")',
        '            {',
        '                Dispatcher.InvokeAsync(() =>',
        '                {',
        '                    try { ApplyBackdrop(_settings.WindowBackdrop); } catch { }',
        '                }, System.Windows.Threading.DispatcherPriority.Background);',
        '            }',
        '            UpdateMaximizeIcon();',
        '        }',
        '        catch { }',
        '    }'
    )
    $L = @($L[0..($endIdx-1)]) + $methods + @($L[$endIdx..($L.Count-1)])
    Write-Host 'B: 재적용 메서드 삽입'
}

[IO.File]::WriteAllLines($f, $L, $enc)
Write-Host 'BLACKFIX_OK'
