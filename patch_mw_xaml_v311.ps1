$ErrorActionPreference = 'Stop'
$f = 'C:\Users\blues\Documents\OptiCore\OptiCore.UI\MainWindow.xaml'
Copy-Item $f "$f.bak_v311" -Force
$c = [IO.File]::ReadAllText($f, [Text.Encoding]::UTF8)
$enc = New-Object System.Text.UTF8Encoding($false)

# 1. CaptionHeight 36 -> 0
$old1 = 'CaptionHeight="36"'
if ($c.Contains($old1)) {
    $c = $c.Replace($old1, 'CaptionHeight="0"')
    Write-Host 'CaptionHeight 0 변경'
}

# 2. 타이틀바 Grid에 MouseLeftButtonDown + Cursor 추가
$old2 = '        <Grid Grid.Row="0" Background="{DynamicResource PanelBrush}">'
$new2 = '        <Grid Grid.Row="0" Background="{DynamicResource PanelBrush}"' + "`r`n" + '              MouseLeftButtonDown="OnTitleBarMouseDown"' + "`r`n" + '              Cursor="Arrow">'
if ($c.Contains($old2)) {
    $c = $c.Replace($old2, $new2)
    Write-Host '타이틀바 드래그 이벤트 추가'
}

[IO.File]::WriteAllText($f, $c, $enc)
Write-Host 'MWXAML_V311_OK'
