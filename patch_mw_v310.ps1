$ErrorActionPreference = 'Stop'
$root = 'C:\Users\blues\Documents\OptiCore\OptiCore.UI'
$enc = New-Object System.Text.UTF8Encoding($false)

# ===== MainWindow.xaml: 최상위 Grid에 x:Name 추가 =====
$p = Join-Path $root 'MainWindow.xaml'
Copy-Item $p "$p.bak_v310b" -Force
$L = [IO.File]::ReadAllLines($p)
$idx = -1
for ($i = 0; $i -lt $L.Count; $i++) {
    if ($L[$i] -eq '    <Grid>') { $idx = $i; break }
}
if ($idx -lt 0) { Write-Host 'FAIL: 최상위 Grid 없음' } else {
    $L[$idx] = '    <Grid x:Name="RootGrid">'
    [IO.File]::WriteAllLines($p, $L, $enc)
    Write-Host "MWXAML OK: line $idx"
}

# ===== MainWindow.xaml.cs =====
$f = Join-Path $root 'MainWindow.xaml.cs'
Copy-Item $f "$f.bak_v310b" -Force
$L = [IO.File]::ReadAllLines($f)

# 1) OnWindowLoaded 위치 찾기
$s = -1
for ($i = 0; $i -lt $L.Count; $i++) {
    if ($L[$i] -match 'private void OnWindowLoaded\(object sender') { $s = $i; break }
}
if ($s -lt 0) { Write-Host 'FAIL: OnWindowLoaded 없음'; exit 1 }

# 2) 짝 맞는 닫는 } 찾기
$depth = 0
$e = -1
for ($i = $s; $i -lt $L.Count; $i++) {
    foreach ($ch in $L[$i].ToCharArray()) {
        if ($ch -eq [char]123) { $depth++ }
        elseif ($ch -eq [char]125) { $depth-- }
    }
    if ($depth -eq 0 -and $i -gt $s) { $e = $i; break }
}
if ($e -lt 0) { Write-Host 'FAIL: OnWindowLoaded 끝 없음'; exit 1 }
Write-Host "OnWindowLoaded: $s ~ $e"

# 3) StateChanged 바인딩 삽입 (닫는 } 직전)
$ins = @(
    '',
    '        // v3.1.0: 커스텀 타이틀바 최대화 아이콘 동기화',
    '        try',
    '        {',
    '            StateChanged += OnWindowStateChanged;',
    '            UpdateMaximizeIcon();',
    '        }',
    '        catch { }'
)
$L = @($L[0..($e-1)]) + $ins + @($L[$e..($L.Count-1)])
Write-Host 'OnWindowLoaded 이벤트 바인딩 삽입'

# 4) 클래스 끝 찾기
$endIdx = -1
for ($i = $L.Count - 1; $i -ge 0; $i--) { if ($L[$i].Trim() -eq '}') { $endIdx = $i; break } }
if ($endIdx -lt 0) { Write-Host 'FAIL: 클래스 끝 없음'; exit 1 }

# 5) 5개 메서드 삽입
$methods = @(
    '',
    '    // =================================================================',
    '    // [v3.1.0] 커스텀 타이틀바 핸들러',
    '    // =================================================================',
    '    private void OnMinimizeClick(object sender, RoutedEventArgs e)',
    '    {',
    '        try { WindowState = WindowState.Minimized; } catch { }',
    '    }',
    '',
    '    private void OnMaximizeRestoreClick(object sender, RoutedEventArgs e)',
    '    {',
    '        try',
    '        {',
    '            WindowState = WindowState == WindowState.Maximized',
    '                ? WindowState.Normal',
    '                : WindowState.Maximized;',
    '        }',
    '        catch { }',
    '    }',
    '',
    '    private void OnCloseClick(object sender, RoutedEventArgs e)',
    '    {',
    '        try { Close(); } catch { }',
    '    }',
    '',
    '    private void OnWindowStateChanged(object? sender, EventArgs e)',
    '    {',
    '        try',
    '        {',
    '            if (WindowState == WindowState.Maximized)',
    '            {',
    '                var border = SystemParameters.WindowResizeBorderThickness;',
    '                var frame = SystemParameters.WindowNonClientFrameThickness;',
    '                RootGrid.Margin = new Thickness(',
    '                    border.Left + frame.Left,',
    '                    border.Top + frame.Top,',
    '                    border.Right + frame.Right,',
    '                    border.Bottom + frame.Bottom);',
    '            }',
    '            else',
    '            {',
    '                RootGrid.Margin = new Thickness(0);',
    '            }',
    '        }',
    '        catch { }',
    '        UpdateMaximizeIcon();',
    '    }',
    '',
    '    private void UpdateMaximizeIcon()',
    '    {',
    '        try',
    '        {',
    '            if (MaximizeIcon is null || RestoreIcon is null) return;',
    '            bool isMax = WindowState == WindowState.Maximized;',
    '            MaximizeIcon.Visibility = isMax ? Visibility.Collapsed : Visibility.Visible;',
    '            RestoreIcon.Visibility = isMax ? Visibility.Visible : Visibility.Collapsed;',
    '        }',
    '        catch { }',
    '    }'
)
$L = @($L[0..($endIdx-1)]) + $methods + @($L[$endIdx..($L.Count-1)])
Write-Host '5개 메서드 삽입'

[IO.File]::WriteAllLines($f, $L, $enc)
Write-Host 'MWCS_OK'
