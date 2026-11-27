$ErrorActionPreference = 'Stop'
$root = 'C:\Users\blues\Documents\OptiCore\OptiCore.UI'
$enc = New-Object System.Text.UTF8Encoding($false)

# ===== DashboardTab.xaml =====
$f = Join-Path $root 'Views\Tabs\DashboardTab.xaml'
Copy-Item $f "$f.bak_v310b2" -Force
$L = [IO.File]::ReadAllLines($f)

$hasCtl = $false
foreach ($line in $L) { if ($line -match 'xmlns:ctl=') { $hasCtl = $true; break } }
if (-not $hasCtl) {
    for ($i = 0; $i -lt $L.Count; $i++) {
        if ($L[$i] -match 'xmlns:x="http://schemas\.microsoft\.com/winfx/2006/xaml"') {
            $ins = @('             xmlns:ctl="clr-namespace:OptiCore.UI.Views.Controls"')
            $L = @($L[0..$i]) + $ins + @($L[($i+1)..($L.Count-1)])
            Write-Host 'xmlns:ctl 추가'
            break
        }
    }
}

$ramIdx = -1
for ($i = 0; $i -lt $L.Count; $i++) {
    if ($L[$i] -match 'x:Name="RamGauge"') { $ramIdx = $i; break }
}
if ($ramIdx -lt 0) { Write-Host 'FAIL: RamGauge 없음'; exit 1 }
Write-Host "RamGauge: $ramIdx"

$gridStart = -1
for ($i = $ramIdx; $i -ge 0; $i--) {
    if ($L[$i] -match '^\s*<Grid\s+Margin="6"') { $gridStart = $i; break }
}
if ($gridStart -lt 0) { Write-Host 'FAIL: Grid 시작 없음'; exit 1 }
Write-Host "GridStart: $gridStart"

$depth = 0
$gridEnd = -1
for ($i = $gridStart; $i -lt $L.Count; $i++) {
    $t = $L[$i].Trim()
    if ($t.StartsWith('<Grid ') -or $t -eq '<Grid>' -or $t.StartsWith('<Grid>')) { $depth++ }
    if ($t -eq '</Grid>') { $depth-- }
    if ($depth -eq 0 -and $i -gt $gridStart) { $gridEnd = $i; break }
}
if ($gridEnd -lt 0) { Write-Host 'FAIL: Grid 끝 없음'; exit 1 }
Write-Host "GridEnd: $gridEnd"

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
[IO.File]::WriteAllLines($f, $L2, $enc)
Write-Host "DashXaml OK: $gridStart ~ $gridEnd"

# ===== DashboardTab.xaml.cs =====
$f = Join-Path $root 'Views\Tabs\DashboardTab.xaml.cs'
Copy-Item $f "$f.bak_v310c2" -Force
$L = [IO.File]::ReadAllLines($f)

$hasUsing = $false
foreach ($line in $L) { if ($line -match 'using OptiCore\.UI\.Views\.Controls;') { $hasUsing = $true; break } }
if (-not $hasUsing) {
    for ($i = 0; $i -lt $L.Count; $i++) {
        if ($L[$i] -match '^using OptiCore\.Services\.Hardware;') {
            $ins = @('using OptiCore.UI.Views.Controls;')
            $L = @($L[0..$i]) + $ins + @($L[($i+1)..($L.Count-1)])
            Write-Host 'using 추가'
            break
        }
    }
}

$callStart = -1
for ($i = 0; $i -lt $L.Count; $i++) {
    if ($L[$i] -match 'AnimateGauge\(RamGauge') { $callStart = $i; break }
}
if ($callStart -lt 0) { Write-Host 'FAIL: AnimateGauge 호출 없음'; exit 1 }

$callEnd = -1
for ($i = $callStart; $i -lt $L.Count; $i++) {
    if ($L[$i] -match 'CpuPercentLabel\.Text =') { $callEnd = $i; break }
}
if ($callEnd -lt 0) { Write-Host 'FAIL: CpuPercentLabel 끝 없음'; exit 1 }

$newCalls = @(
    '                    AnimateGauge(RamGauge, ref _lastRam, value.RamPercent);',
    '                    AnimateGauge(CommitGauge, ref _lastCommit, value.CommitPercent);',
    '                    AnimateGauge(CpuGauge, ref _lastCpu, value.CpuPercent);',
    '',
    '                    ApplyRamGaugeColor(value.RamPercent);'
)
$L = @($L[0..($callStart-1)]) + $newCalls + @($L[($callEnd+1)..($L.Count-1)])
Write-Host "OnNext 교체: $callStart ~ $callEnd"

$agStart = -1
for ($i = 0; $i -lt $L.Count; $i++) {
    if ($L[$i] -match 'private static void AnimateGauge') { $agStart = $i; break }
}
if ($agStart -ge 0) {
    $depth = 0; $agEnd = -1
    for ($i = $agStart; $i -lt $L.Count; $i++) {
        foreach ($ch in $L[$i].ToCharArray()) {
            if ($ch -eq [char]123) { $depth++ }
            elseif ($ch -eq [char]125) { $depth-- }
        }
        if ($depth -eq 0 -and $i -gt $agStart) { $agEnd = $i; break }
    }
    if ($agEnd -gt $agStart) {
        $newAg = @(
            '    private static void AnimateGauge(CircularGaugeControl gauge, ref double lastValue, double newValue)',
            '    {',
            '        try',
            '        {',
            '            if (double.IsNaN(lastValue)) lastValue = 0;',
            '            gauge.SetValueAnimated(newValue, TimeSpan.FromSeconds(0.25));',
            '            lastValue = newValue;',
            '        }',
            '        catch',
            '        {',
            '            gauge.Value = newValue;',
            '            lastValue = newValue;',
            '        }',
            '    }'
        )
        $L = @($L[0..($agStart-1)]) + $newAg + @($L[($agEnd+1)..($L.Count-1)])
        Write-Host "AnimateGauge 교체: $agStart ~ $agEnd"
    }
}

$arStart = -1
for ($i = 0; $i -lt $L.Count; $i++) {
    if ($L[$i] -match 'private void ApplyRamGaugeColor') { $arStart = $i; break }
}
if ($arStart -ge 0) {
    $depth = 0; $arEnd = -1
    for ($i = $arStart; $i -lt $L.Count; $i++) {
        foreach ($ch in $L[$i].ToCharArray()) {
            if ($ch -eq [char]123) { $depth++ }
            elseif ($ch -eq [char]125) { $depth-- }
        }
        if ($depth -eq 0 -and $i -gt $arStart) { $arEnd = $i; break }
    }
    if ($arEnd -gt $arStart) {
        $newAr = @(
            '    private void ApplyRamGaugeColor(double ramPercent)',
            '    {',
            '        try',
            '        {',
            '            int level = 0;',
            '            if (ramPercent >= 90) level = 2;',
            '            else if (ramPercent >= 80) level = 1;',
            '            RamGauge.SetWarningLevel(level);',
            '        }',
            '        catch { }',
            '    }'
        )
        $L = @($L[0..($arStart-1)]) + $newAr + @($L[($arEnd+1)..($L.Count-1)])
        Write-Host "ApplyRamGaugeColor 교체: $arStart ~ $arEnd"
    }
}

[IO.File]::WriteAllLines($f, $L, $enc)
Write-Host 'DashCs OK'