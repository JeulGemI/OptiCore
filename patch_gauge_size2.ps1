$ErrorActionPreference = 'Stop'
$f = 'C:\Users\blues\Documents\OptiCore\OptiCore.UI\Views\Tabs\DashboardTab.xaml'
Copy-Item $f "$f.bak_size2" -Force
$L = [IO.File]::ReadAllLines($f)
$enc = New-Object System.Text.UTF8Encoding($false)

# 라인 25, 30, 35의 "Margin=\"8\" />" 앞에 3줄 삽입 (역순으로 처리)
$targets = @()
for ($i = 0; $i -lt $L.Count; $i++) {
    if ($L[$i].Trim() -eq 'Margin="8" />') { $targets += $i }
}
Write-Host ('Targets: ' + ($targets -join ', '))

$ins = @(
    '                                              MaxWidth="130" MaxHeight="130"',
    '                                              HorizontalAlignment="Center"',
    '                                              VerticalAlignment="Center"'
)

for ($k = $targets.Count - 1; $k -ge 0; $k--) {
    $idx = $targets[$k]
    $L = @($L[0..($idx-1)]) + $ins + @($L[$idx..($L.Count-1)])
}

[IO.File]::WriteAllLines($f, $L, $enc)
Write-Host 'GAUGE_SIZE2_OK'
