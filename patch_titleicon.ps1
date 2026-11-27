$ErrorActionPreference = 'Stop'
$f = 'C:\Users\blues\Documents\OptiCore\OptiCore.UI\MainWindow.xaml'
Copy-Item $f "$f.bak_icon" -Force
$L = [IO.File]::ReadAllLines($f)
$enc = New-Object System.Text.UTF8Encoding($false)

$s = -1
for ($i = 0; $i -lt 200; $i++) {
    if ($L[$i] -match 'IconSettings') { $s = $i; break }
}
if ($s -lt 0) { Write-Host 'FAIL: IconSettings 없음'; exit 1 }

$ps = -1
for ($i = $s; $i -ge 0; $i--) { if ($L[$i] -match '<Path Data=') { $ps = $i; break } }
if ($ps -lt 0) { Write-Host 'FAIL: Path 시작 없음'; exit 1 }
$pe = -1
for ($i = $ps; $i -lt $L.Count; $i++) { if ($L[$i] -match 'SnapsToDevicePixels="True" />') { $pe = $i; break } }
if ($pe -lt 0) { Write-Host 'FAIL: Path 끝 없음'; exit 1 }
Write-Host "Path: $ps ~ $pe"

$newImg = @(
    '                    <Image Source="pack://application:,,,/Resources/OptiCore_icon_v2.ico"',
    '                           Width="16" Height="16"',
    '                           RenderOptions.BitmapScalingMode="HighQuality"',
    '                           HorizontalAlignment="Center"',
    '                           VerticalAlignment="Center" />'
)
$L = @($L[0..($ps-1)]) + $newImg + @($L[($pe+1)..($L.Count-1)])
[IO.File]::WriteAllLines($f, $L, $enc)
Write-Host 'TITLEICON_OK'
