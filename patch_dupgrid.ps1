$ErrorActionPreference = 'Stop'
$f = 'C:\Users\blues\Documents\OptiCore\OptiCore.UI\MainWindow.xaml'
Copy-Item $f "$f.bak_dupgrid" -Force
$L = [IO.File]::ReadAllLines($f)
$enc = New-Object System.Text.UTF8Encoding($false)

# 외부 Grid 시작 라인 찾기 (Width="20" Height="20" Margin="0,0,8,0" + 다음 3줄이 Border)
$s = -1
for ($i = 100; $i -lt 130; $i++) {
    if ($L[$i].Trim() -eq '<Grid Width="20" Height="20" Margin="0,0,8,0">') { $s = $i; break }
}
if ($s -lt 0) { Write-Host 'FAIL: 외부 Grid 없음'; exit 1 }

# 다음 라인이 TitleBarIcon Grid인지 확인
$nextGrid = -1
for ($i = $s; $i -lt [Math]::Min($s + 8, $L.Count); $i++) {
    if ($L[$i] -match 'x:Name="TitleBarIcon"') { $nextGrid = $i; break }
}
if ($nextGrid -lt 0) { Write-Host 'FAIL: TitleBarIcon Grid 없음'; exit 1 }

# 외부 Grid (s) ~ TitleBarIcon Grid 직전 (nextGrid-1) 삭제
$L2 = @($L[0..($s-1)]) + @($L[$nextGrid..($L.Count-1)])
[IO.File]::WriteAllLines($f, $L2, $enc)
Write-Host "외부 Grid $s ~ $($nextGrid-1) 삭제"
Write-Host 'DUPGRID_OK'
