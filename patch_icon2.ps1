$ErrorActionPreference = 'Stop'
$f = 'C:\Users\blues\Documents\OptiCore\OptiCore.UI\MainWindow.xaml'
Copy-Item $f "$f.bak_icon2" -Force
$L = [IO.File]::ReadAllLines($f)
$enc = New-Object System.Text.UTF8Encoding($false)

$s = -1
for ($i = 100; $i -lt 130; $i++) {
    if ($L[$i] -match '<Image ') { $s = $i; break }
}
if ($s -lt 0) { Write-Host 'SKIP: Image 없음'; exit 0 }

$e = -1
for ($i = $s; $i -lt $L.Count; $i++) {
    if ($L[$i] -match 'VerticalAlignment="Center" />' -or $L[$i].Trim() -eq '</Image>') { $e = $i; break }
}
if ($e -lt 0) { Write-Host 'FAIL: Image 끝 없음'; exit 1 }
Write-Host "Image block: $s ~ $e"

# Image를 Grid + x:Name으로 교체 (코드비하인드에서 채움)
$newBlock = @(
    '                <Grid x:Name="TitleBarIcon" Width="20" Height="20" Margin="0,0,8,0">',
    '                    <Border CornerRadius="4"',
    '                            Background="{DynamicResource AccentBrush}"',
    '                            Opacity="0.2" />',
    '                </Grid>'
)
$L = @($L[0..($s-1)]) + $newBlock + @($L[($e+1)..($L.Count-1)])
[IO.File]::WriteAllLines($f, $L, $enc)
Write-Host 'ICON2_OK'
