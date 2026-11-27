$ErrorActionPreference = 'Stop'
$f = 'C:\Users\blues\Documents\OptiCore\OptiCore.UI\Views\Tabs\DashboardTab.xaml'
Copy-Item $f "$f.bak_v310" -Force
$c = [IO.File]::ReadAllText($f, [Text.Encoding]::UTF8)
$enc = New-Object System.Text.UTF8Encoding($false)
$nl = if ($c.Contains([char]13 + [char]10)) { [char]13 + [char]10 } else { [char]10 }

# 1. xmlns:ctl 추가
if ($c -notmatch 'xmlns:ctl=') {
    $oldRoot = 'xmlns:x="http://schemas.microsoft.com/winfx/2006/xaml"'
    $newRoot = $oldRoot + $nl + '             xmlns:ctl="clr-namespace:OptiCore.UI.Views.Controls"'
    if ($c.Contains($oldRoot)) {
        $c = $c.Replace($oldRoot, $newRoot)
        Write-Host 'xmlns:ctl 추가'
    }
}

# 2. RamGauge가 있는 Grid 블록 찾기
$L = $c -split [regex]::Escape($nl), 0, 'SimpleMatch'
$ramIdx = -1
for ($i = 0; $i -lt $L.Count; $i++) {
    if ($L[$i] -match 'x:Name="RamGauge"') { $ramIdx = $i; break }
}
if ($ramIdx -lt 0) { Write-Host 'FAIL: RamGauge 없음'; exit 1 }

$gridStart = -1
for ($i = $ramIdx; $i -ge 0; $i--) {
    if ($L[$i] -match '^\s*<Grid\s+Margin="6"') { $gridStart = $i; break }
}
if ($gridStart -lt 0) { Write-Host 'FAIL: Grid 시작 없음'; exit 1 }

$depth = 0
$gridEnd = -1
for ($i = $gridStart; $i -lt $L.Count; $i++) {
    $opens = ([regex]::Matches($L[$i], '<Grid\b')).Count
    $closes = ([regex]::Matches($L[$i], '</Grid>')).Count
    $depth += $opens - $closes
    if ($depth -eq 0 -and $i -gt $gridStart) { $gridEnd = $i; break }
}
if ($gridEnd -lt 0) { Write-Host 'FAIL: Grid 끝 없음'; exit 1 }

$newGrid = @(
    '                <Grid Margin="6">',
    '                    <Grid.ColumnDefinitions>',
    '                        <ColumnDefinition Width="*" />',
    '                        <ColumnDefinition Width="*" />',
    '                        <ColumnDefinition Width="*" />',
    '                    </Grid.ColumnDefinitions>',
    '',
    '                    <ctl:CircularGaugeControl x:Name="RamGauge"',
    '                                              Grid.Column="0"',
    '                                              Title="RAM"',
    '                                              Margin="8" />',
    '',
    '                    <ctl:CircularGaugeControl x:Name="CommitGauge"',
    '                                              Grid.Column="1"',
    '                                              Title="가상 메모리"',
    '                                              Margin="8" />',
    '',
    '                    <ctl:CircularGaugeControl x:Name="CpuGauge"',
    '                                              Grid.Column="2"',
    '                                              Title="CPU"',
    '                                              Margin="8" />',
    '                </Grid>'
)
$L2 = @($L[0..($gridStart-1)]) + $newGrid + @($L[($gridEnd+1)..($L.Count-1)])
$newContent = ($L2 -join $nl)
[IO.File]::WriteAllText($f, $newContent, $enc)
Write-Host "DashXaml OK: Grid $gridStart ~ $gridEnd 대체"
