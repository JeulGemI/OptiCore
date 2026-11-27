$ErrorActionPreference = 'Stop'
$f = 'C:\Users\blues\Documents\OptiCore\OptiCore.UI\MainWindow.xaml'
Copy-Item $f "$f.bak_img2" -Force
$L = [IO.File]::ReadAllLines($f)
$enc = New-Object System.Text.UTF8Encoding($false)

$s = -1
for ($i = 100; $i -lt 130; $i++) {
    if ($L[$i] -match '<Image Source="pack://application:,,,/Resources/OptiCore_icon_v2.ico"') { $s = $i; break }
}
if ($s -lt 0) { Write-Host 'FAIL: Image 시작 없음'; exit 1 }

$e = -1
for ($i = $s; $i -lt $L.Count; $i++) { if ($L[$i] -match 'VerticalAlignment="Center" />') { $e = $i; break } }
if ($e -lt 0) { Write-Host 'FAIL: Image 끝 없음'; exit 1 }
Write-Host "Image: $s ~ $e"

$newImg = @(
    '                    <Image Width="16" Height="16"',
    '                           RenderOptions.BitmapScalingMode="HighQuality"',
    '                           HorizontalAlignment="Center"',
    '                           VerticalAlignment="Center">',
    '                        <Image.Source>',
    '                            <BitmapImage UriSource="pack://application:,,,/Resources/OptiCore_icon_v2.ico"',
    '                                         DecodePixelWidth="16"',
    '                                         DecodePixelHeight="16"',
    '                                         CreateOptions="IgnoreImageCache" />',
    '                        </Image.Source>',
    '                    </Image>'
)
$L = @($L[0..($s-1)]) + $newImg + @($L[($e+1)..($L.Count-1)])
[IO.File]::WriteAllLines($f, $L, $enc)
Write-Host 'IMG_OK'
