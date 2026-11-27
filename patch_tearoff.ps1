$ErrorActionPreference = 'Stop'
$f = 'C:\Users\blues\Documents\OptiCore\OptiCore.UI\MainWindow.xaml.cs'
Copy-Item $f "$f.bak_tearoff" -Force
$L = [IO.File]::ReadAllLines($f)
$enc = New-Object System.Text.UTF8Encoding($false)

$s = -1
for ($i = 0; $i -lt $L.Count; $i++) {
    if ($L[$i] -match 'private void OnTitleBarMouseDown') { $s = $i; break }
}
if ($s -lt 0) { Write-Host 'FAIL: OnTitleBarMouseDown 없음'; exit 1 }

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

$newBody = @(
    '    private void OnTitleBarMouseDown(object sender, System.Windows.Input.MouseButtonEventArgs e)',
    '    {',
    '        try',
    '        {',
    '            if (e.ClickCount == 2)',
    '            {',
    '                OnMaximizeRestoreClick(sender, e);',
    '                return;',
    '            }',
    '            if (e.ButtonState != System.Windows.Input.MouseButtonState.Pressed) return;',
    '',
    '            // v3.1.0: Chrome-style tear-off',
    '            if (WindowState == WindowState.Maximized)',
    '            {',
    '                var posInWindow = e.GetPosition(this);',
    '                var screenPt = PointToScreen(posInWindow);',
    '                double relX = ActualWidth > 0 ? posInWindow.X / ActualWidth : 0.5;',
    '                relX = Math.Clamp(relX, 0.0, 1.0);',
    '',
    '                WindowState = WindowState.Normal;',
    '                UpdateLayout();',
    '',
    '                double newLeft = screenPt.X - (ActualWidth * relX);',
    '                double newTop = screenPt.Y - 18.0;',
    '',
    '                // 화면 경계 보정',
    '                double maxLeft = SystemParameters.WorkArea.Right - ActualWidth;',
    '                double maxTop = SystemParameters.WorkArea.Bottom - 40;',
    '                if (newLeft < SystemParameters.WorkArea.Left) newLeft = SystemParameters.WorkArea.Left;',
    '                if (newLeft > maxLeft) newLeft = maxLeft;',
    '                if (newTop < SystemParameters.WorkArea.Top) newTop = SystemParameters.WorkArea.Top;',
    '                if (newTop > maxTop) newTop = maxTop;',
    '',
    '                Left = newLeft;',
    '                Top = newTop;',
    '            }',
    '            DragMove();',
    '        }',
    '        catch { }',
    '    }'
)
$L = @($L[0..($s-1)]) + $newBody + @($L[($e+1)..($L.Count-1)])
[IO.File]::WriteAllLines($f, $L, $enc)
Write-Host 'TEAROFF_OK'
