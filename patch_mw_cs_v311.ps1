$ErrorActionPreference = 'Stop'
$f = 'C:\Users\blues\Documents\OptiCore\OptiCore.UI\MainWindow.xaml.cs'
Copy-Item $f "$f.bak_v311" -Force
$L = [IO.File]::ReadAllLines($f)
$enc = New-Object System.Text.UTF8Encoding($false)

# A. OnSourceInitialized에 Attach 호출 삽입
$s = -1
for ($i = 0; $i -lt $L.Count; $i++) {
    if ($L[$i] -match 'private void OnSourceInitialized') { $s = $i; break }
}
if ($s -lt 0) { Write-Host 'FAIL: OnSourceInitialized 없음'; exit 1 }

$depth = 0
$e = -1
for ($i = $s; $i -lt $L.Count; $i++) {
    foreach ($ch in $L[$i].ToCharArray()) {
        if ($ch -eq [char]123) { $depth++ }
        elseif ($ch -eq [char]125) { $depth-- }
    }
    if ($depth -eq 0 -and $i -gt $s) { $e = $i; break }
}
if ($e -lt 0) { Write-Host 'FAIL: OnSourceInitialized 끝 없음'; exit 1 }

$ins = @(
    '',
    '            // v3.1.0: 최대화 시 작업 표시줄 침범 방지',
    '            OptiCore.UI.Win32.WindowMaximizeHelper.Attach(this);'
)
$L = @($L[0..($e-1)]) + $ins + @($L[$e..($L.Count-1)])
Write-Host "OnSourceInitialized Attach 삽입 ($s ~ $e)"

# B. OnWindowStateChanged의 RootGrid.Margin 로직 제거 (있으면)
$ws = -1
for ($i = 0; $i -lt $L.Count; $i++) {
    if ($L[$i] -match 'private void OnWindowStateChanged') { $ws = $i; break }
}
if ($ws -ge 0) {
    $depth2 = 0
    $we = -1
    for ($i = $ws; $i -lt $L.Count; $i++) {
        foreach ($ch in $L[$i].ToCharArray()) {
            if ($ch -eq [char]123) { $depth2++ }
            elseif ($ch -eq [char]125) { $depth2-- }
        }
        if ($depth2 -eq 0 -and $i -gt $ws) { $we = $i; break }
    }
    if ($we -gt $ws) {
        $newWs = @(
            '    private void OnWindowStateChanged(object? sender, EventArgs e)',
            '    {',
            '        UpdateMaximizeIcon();',
            '    }'
        )
        $L = @($L[0..($ws-1)]) + $newWs + @($L[($we+1)..($L.Count-1)])
        Write-Host "OnWindowStateChanged 간소화 ($ws ~ $we)"
    }
}

# C. OnTitleBarMouseDown 메서드 추가 (클래스 끝)
$endIdx = -1
for ($i = $L.Count - 1; $i -ge 0; $i--) { if ($L[$i].Trim() -eq '}') { $endIdx = $i; break } }
if ($endIdx -lt 0) { Write-Host 'FAIL: 클래스 끝 없음'; exit 1 }

$hasTb = $false
foreach ($line in $L) { if ($line -match 'private void OnTitleBarMouseDown') { $hasTb = $true; break } }
if (-not $hasTb) {
    $methods = @(
        '',
        '    // =================================================================',
        '    // [v3.1.0] 커스텀 타이틀바 수동 드래그',
        '    // =================================================================',
        '    private void OnTitleBarMouseDown(object sender, System.Windows.Input.MouseButtonEventArgs e)',
        '    {',
        '        try',
        '        {',
        '            if (e.ClickCount == 2)',
        '            {',
        '                OnMaximizeRestoreClick(sender, e);',
        '                return;',
        '            }',
        '            if (e.ButtonState == System.Windows.Input.MouseButtonState.Pressed)',
        '            {',
        '                DragMove();',
        '            }',
        '        }',
        '        catch { }',
        '    }'
    )
    $L = @($L[0..($endIdx-1)]) + $methods + @($L[$endIdx..($L.Count-1)])
    Write-Host 'OnTitleBarMouseDown 추가'
}

[IO.File]::WriteAllLines($f, $L, $enc)
Write-Host 'MWCS_V311_OK'
