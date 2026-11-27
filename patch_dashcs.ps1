$ErrorActionPreference = 'Stop'
$f = 'C:\Users\blues\Documents\OptiCore\OptiCore.UI\Views\Tabs\DashboardTab.xaml.cs'
Copy-Item $f "$f.bak_v310" -Force
$c = [IO.File]::ReadAllText($f, [Text.Encoding]::UTF8)
$enc = New-Object System.Text.UTF8Encoding($false)
$nl = if ($c.Contains([char]13 + [char]10)) { [char]13 + [char]10 } else { [char]10 }

# 1. using 추가
if ($c -notmatch 'using OptiCore\.UI\.Views\.Controls;') {
    $anchor = 'using OptiCore.Services.Hardware;'
    if ($c.Contains($anchor)) {
        $c = $c.Replace($anchor, $anchor + $nl + 'using OptiCore.UI.Views.Controls;')
        Write-Host 'using 추가'
    }
}

# 2. OnNext 내 AnimateGauge + Label 4줄 교체
$L = $c -split [regex]::Escape($nl), 0, 'SimpleMatch'
$callStart = -1
for ($i = 0; $i -lt $L.Count; $i++) {
    if ($L[$i] -match 'AnimateGauge\(RamGauge') { $callStart = $i; break }
}
if ($callStart -lt 0) { Write-Host 'FAIL: AnimateGauge 호출 없음' } else {
    $callEnd = -1
    for ($i = $callStart; $i -lt $L.Count; $i++) {
        if ($L[$i] -match 'CpuPercentLabel\.Text =') { $callEnd = $i; break }
    }
    if ($callEnd -lt 0) { Write-Host 'FAIL: CpuPercentLabel 끝 없음' } else {
        $newCalls = @(
            '                    AnimateGauge(RamGauge, ref _lastRam, value.RamPercent);',
            '                    AnimateGauge(CommitGauge, ref _lastCommit, value.CommitPercent);',
            '                    AnimateGauge(CpuGauge, ref _lastCpu, value.CpuPercent);',
            '',
            '                    ApplyRamGaugeColor(value.RamPercent);'
        )
        $L = @($L[0..($callStart-1)]) + $newCalls + @($L[($callEnd+1)..($L.Count-1)])
        Write-Host "OnNext 블록 교체 ($callStart ~ $callEnd)"
    }
}

# 3. AnimateGauge 메서드 교체
$agStart = -1
for ($i = 0; $i -lt $L.Count; $i++) {
    if ($L[$i] -match 'private static void AnimateGauge') { $agStart = $i; break }
}
if ($agStart -lt 0) { Write-Host 'FAIL: AnimateGauge 메서드 없음' } else {
    $depth = 0
    $agEnd = -1
    for ($i = $agStart; $i -lt $L.Count; $i++) {
        foreach ($ch in $L[$i].ToCharArray()) {
            if ($ch -eq [char]123) { $depth++ }
            elseif ($ch -eq [char]125) { $depth-- }
        }
        if ($depth -eq 0 -and $i -gt $agStart) { $agEnd = $i; break }
    }
    if ($agEnd -lt 0) { Write-Host 'FAIL: AnimateGauge 끝 없음' } else {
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
        Write-Host "AnimateGauge 교체 ($agStart ~ $agEnd)"
    }
}

# 4. ApplyRamGaugeColor 교체
$arStart = -1
for ($i = 0; $i -lt $L.Count; $i++) {
    if ($L[$i] -match 'private void ApplyRamGaugeColor') { $arStart = $i; break }
}
if ($arStart -lt 0) { Write-Host 'ApplyRamGaugeColor 없음' } else {
    $depth = 0
    $arEnd = -1
    for ($i = $arStart; $i -lt $L.Count; $i++) {
        foreach ($ch in $L[$i].ToCharArray()) {
            if ($ch -eq [char]123) { $depth++ }
            elseif ($ch -eq [char]125) { $depth-- }
        }
        if ($depth -eq 0 -and $i -gt $arStart) { $arEnd = $i; break }
    }
    if ($arEnd -lt 0) { Write-Host 'FAIL: ApplyRamGaugeColor 끝 없음' } else {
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
        Write-Host "ApplyRamGaugeColor 교체 ($arStart ~ $arEnd)"
    }
}

$newContent = ($L -join $nl)
[IO.File]::WriteAllText($f, $newContent, $enc)
Write-Host 'DashCs OK'
