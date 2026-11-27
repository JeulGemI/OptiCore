$ErrorActionPreference = 'Stop'
$f = 'C:\Users\blues\Documents\OptiCore\OptiCore.UI\MainWindow.xaml.cs'
Copy-Item $f "$f.bak_redraw" -Force
$L = [IO.File]::ReadAllLines($f)
$enc = New-Object System.Text.UTF8Encoding($false)

# 1. OnWindowVisibleChanged 본문 강화
$s = -1
for ($i = 0; $i -lt $L.Count; $i++) {
    if ($L[$i] -match 'private void OnWindowVisibleChanged') { $s = $i; break }
}
if ($s -lt 0) { Write-Host 'FAIL: OnWindowVisibleChanged 없음'; exit 1 }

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
    '    private void OnWindowVisibleChanged(object? sender, System.Windows.DependencyPropertyChangedEventArgs e)',
    '    {',
    '        try',
    '        {',
    '            if (IsVisible)',
    '            {',
    '                Dispatcher.InvokeAsync(() =>',
    '                {',
    '                    try { ApplyBackdrop(_settings.WindowBackdrop); } catch { }',
    '                    try { ApplyDarkModeToTitleBar(IsSystemDarkMode()); } catch { }',
    '                    try',
    '                    {',
    '                        var hwnd = new System.Windows.Interop.WindowInteropHelper(this).Handle;',
    '                        if (hwnd != IntPtr.Zero)',
    '                        {',
    '                            // DWM 재구성 강제 (검은 화면 방지)',
    '                            SetWindowPos(hwnd, IntPtr.Zero, 0, 0, 0, 0,',
    '                                SWP_NOMOVE | SWP_NOSIZE | SWP_NOZORDER | SWP_NOACTIVATE | SWP_FRAMECHANGED);',
    '                            InvalidateVisual();',
    '                            UpdateLayout();',
    '                        }',
    '                    }',
    '                    catch { }',
    '                }, System.Windows.Threading.DispatcherPriority.Render);',
    '            }',
    '        }',
    '        catch { }',
    '    }',
    '',
    '    [System.Runtime.InteropServices.DllImport("user32.dll")]',
    '    private static extern bool SetWindowPos(IntPtr hWnd, IntPtr hWndInsertAfter, int X, int Y, int cx, int cy, uint uFlags);',
    '',
    '    private const uint SWP_NOMOVE = 0x0002;',
    '    private const uint SWP_NOSIZE = 0x0001;',
    '    private const uint SWP_NOZORDER = 0x0004;',
    '    private const uint SWP_NOACTIVATE = 0x0010;',
    '    private const uint SWP_FRAMECHANGED = 0x0020;'
)
$L = @($L[0..($s-1)]) + $newBody + @($L[($e+1)..($L.Count-1)])
Write-Host 'OnWindowVisibleChanged 강화'

[IO.File]::WriteAllLines($f, $L, $enc)
Write-Host 'REDRAW_OK'
