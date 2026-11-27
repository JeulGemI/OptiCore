$ErrorActionPreference = 'Stop'
$f = 'C:\Users\blues\Documents\OptiCore\OptiCore.UI\MainWindow.xaml.cs'
Copy-Item $f "$f.bak_restore" -Force
$L = [IO.File]::ReadAllLines($f)
$enc = New-Object System.Text.UTF8Encoding($false)

# A. 필드 추가 (TweakService 필드 옆)
$fIdx = -1
for ($i = 0; $i -lt $L.Count; $i++) {
    if ($L[$i] -match 'private readonly GameDetectionService _gameDetectionService') { $fIdx = $i; break }
}
$hasField = $false
foreach ($line in $L) { if ($line -match '_restoreEvent\s*=\s*new') { $hasField = $true; break } }
if ($fIdx -ge 0 -and -not $hasField) {
    $ins = @(
        '    private readonly OptiCore.Core.RestoreEvent _restoreEvent = new();'
    )
    $L = @($L[0..$fIdx]) + $ins + @($L[($fIdx+1)..($L.Count-1)])
    Write-Host 'A: 필드 추가'
}

# B. OnWindowLoaded에 StartListening 삽입
$s = -1
for ($i = 0; $i -lt $L.Count; $i++) {
    if ($L[$i] -match 'private void OnWindowLoaded') { $s = $i; break }
}
$depth = 0
$e = -1
for ($i = $s; $i -lt $L.Count; $i++) {
    foreach ($ch in $L[$i].ToCharArray()) {
        if ($ch -eq [char]123) { $depth++ }
        elseif ($ch -eq [char]125) { $depth-- }
    }
    if ($depth -eq 0 -and $i -gt $s) { $e = $i; break }
}
$hasListen = $false
foreach ($line in $L) { if ($line -match '_restoreEvent\.StartListening') { $hasListen = $true; break } }
if (-not $hasListen) {
    $ins2 = @(
        '',
        '        // v3.1.0: 두 번째 인스턴스 복원 신호 수신',
        '        try',
        '        {',
        '            _restoreEvent.StartListening(() =>',
        '            {',
        '                Dispatcher.InvokeAsync(() => RestoreFromTray(),',
        '                    System.Windows.Threading.DispatcherPriority.Send);',
        '            });',
        '        }',
        '        catch { }'
    )
    $L = @($L[0..($e-1)]) + $ins2 + @($L[$e..($L.Count-1)])
    Write-Host 'B: StartListening 삽입'
}

# C. RestoreFromTray + Dispose 정리 (클래스 끝)
$endIdx = -1
for ($i = $L.Count - 1; $i -ge 0; $i--) { if ($L[$i].Trim() -eq '}') { $endIdx = $i; break } }
$hasMethod = $false
foreach ($line in $L) { if ($line -match 'private void RestoreFromTray\(\)') { $hasMethod = $true; break } }
if (-not $hasMethod) {
    $methods = @(
        '',
        '    // =================================================================',
        '    // [v3.1.0] 트레이 복원 (WPF 레벨)',
        '    // =================================================================',
        '    private void RestoreFromTray()',
        '    {',
        '        try',
        '        {',
        '            ShowInTaskbar = true;',
        '            if (!IsVisible) Show();',
        '            if (WindowState == WindowState.Minimized)',
        '                WindowState = WindowState.Normal;',
        '            Activate();',
        '            UpdateLayout();',
        '',
        '            // Mica 백드롭 재적용 (검은 화면 방지)',
        '            try { ApplyBackdrop(_settings.WindowBackdrop); } catch { }',
        '            try { ApplyDarkModeToTitleBar(IsSystemDarkMode()); } catch { }',
        '',
        '            // DWM 재구성 강제',
        '            try',
        '            {',
        '                var hwnd = new System.Windows.Interop.WindowInteropHelper(this).Handle;',
        '                if (hwnd != IntPtr.Zero)',
        '                {',
        '                    SetWindowPos(hwnd, IntPtr.Zero, 0, 0, 0, 0,',
        '                        SWP_NOMOVE | SWP_NOSIZE | SWP_NOZORDER | SWP_NOACTIVATE | SWP_FRAMECHANGED);',
        '                }',
        '            }',
        '            catch { }',
        '',
        '            InvalidateVisual();',
        '            UpdateLayout();',
        '        }',
        '        catch { }',
        '    }'
    )
    $L = @($L[0..($endIdx-1)]) + $methods + @($L[$endIdx..($L.Count-1)])
    Write-Host 'C: RestoreFromTray 삽입'
}

[IO.File]::WriteAllLines($f, $L, $enc)
Write-Host 'MW_RESTORE_OK'
