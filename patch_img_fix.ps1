$ErrorActionPreference = 'Stop'
$f = 'C:\Users\blues\Documents\OptiCore\OptiCore.UI\MainWindow.xaml'
Copy-Item $f "$f.bak_imgfix" -Force
$L = [IO.File]::ReadAllLines($f)
$enc = New-Object System.Text.UTF8Encoding($false)

# BitmapImage 블록 찾기 (<Image Width="16"...> 부터 </Image> 까지)
$s = -1
for ($i = 100; $i -lt 130; $i++) {
    if ($L[$i] -match '<Image Width="16" Height="16"') { $s = $i; break }
}
if ($s -lt 0) {
    # 다른 시작 패턴 시도
    for ($i = 100; $i -lt 130; $i++) {
        if ($L[$i] -match '<Image ') { $s = $i; break }
    }
}
if ($s -lt 0) { Write-Host 'FAIL: Image 시작 없음'; exit 1 }

$e = -1
for ($i = $s; $i -lt $L.Count; $i++) {
    if ($L[$i].Trim() -eq '</Image>') { $e = $i; break }
}
if ($e -lt 0) { Write-Host 'FAIL: Image 끝 없음'; exit 1 }
Write-Host "Image block: $s ~ $e"

$newImg = @(
    '                    <Image Source="pack://application:,,,/Resources/OptiCore_icon_v2.ico"',
    '                           Width="16" Height="16"',
    '                           RenderOptions.BitmapScalingMode="HighQuality"',
    '                           HorizontalAlignment="Center"',
    '                           VerticalAlignment="Center" />'
)
$L = @($L[0..($s-1)]) + $newImg + @($L[($e+1)..($L.Count-1)])
[IO.File]::WriteAllLines($f, $L, $enc)
Write-Host 'IMG_FIX_OK'
