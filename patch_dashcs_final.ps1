$ErrorActionPreference = 'Stop'
$f = 'C:\Users\blues\Documents\OptiCore\OptiCore.UI\Views\Tabs\DashboardTab.xaml.cs'
Copy-Item $f "$f.bak_v310d" -Force
$c = [IO.File]::ReadAllText($f, [Text.Encoding]::UTF8)
$crlf = [char]13 + [char]10
$enc = New-Object System.Text.UTF8Encoding($false)

# 1. using 추가
if (-not $c.Contains('using OptiCore.UI.Views.Controls;')) {
    $anchor = 'using OptiCore.Services.Hardware;'
    if ($c.Contains($anchor)) {
        $c = $c.Replace($anchor, $anchor + $crlf + 'using OptiCore.UI.Views.Controls;')
        Write-Host 'using 추가'
    }
}

# 2. GaugeAnimDuration 필드 제거 (unused warning 방지)
$durOld = '    private static readonly Duration GaugeAnimDuration = new(TimeSpan.FromSeconds(0.3));' + $crlf
if ($c.Contains($durOld)) {
    $c = $c.Replace($durOld, '')
    Write-Host 'GaugeAnimDuration 제거'
}

# 3. OnNext 블록 교체
$onNextOld = '                    AnimateGauge(RamGauge, ref _lastRam, value.RamPercent);' + $crlf +
             '                    AnimateGauge(CommitGauge, ref _lastCommit, value.CommitPercent);' + $crlf +
             '                    AnimateGauge(CpuGauge, ref _lastCpu, value.CpuPercent);' + $crlf +
             $crlf +
             '                    RamPercentLabel.Text = value.RamPercent.ToString("F0") + "%";' + $crlf +
             '                    ApplyRamGaugeColor(value.RamPercent);' + $crlf +
             '                    CommitPercentLabel.Text = value.CommitPercent.ToString("F0") + "%";' + $crlf +
             '                    CpuPercentLabel.Text = value.CpuPercent.ToString("F0") + "%";'
$onNextNew = '                    AnimateGauge(RamGauge, ref _lastRam, value.RamPercent);' + $crlf +
             '                    AnimateGauge(CommitGauge, ref _lastCommit, value.CommitPercent);' + $crlf +
             '                    AnimateGauge(CpuGauge, ref _lastCpu, value.CpuPercent);' + $crlf +
             $crlf +
             '                    ApplyRamGaugeColor(value.RamPercent);'
if ($c.Contains($onNextOld)) {
    $c = $c.Replace($onNextOld, $onNextNew)
    Write-Host 'OnNext 교체'
} else {
    Write-Host 'WARN: OnNext 패턴 없음'
}

# 4. AnimateGauge 메서드 교체 (summary 포함)
$agOld = '    /// <summary>' + $crlf +
         '    /// 게이지 값을 0.3초간 부드럽게 애니메이션한다.' + $crlf +
         '    /// </summary>' + $crlf +
         '    private static void AnimateGauge(ProgressBar gauge, ref double lastValue, double newValue)' + $crlf +
         '    {' + $crlf +
         '        try' + $crlf +
         '        {' + $crlf +
         '            // 최초 호출 시 애니메이션 없이 즉시 반영' + $crlf +
         '            if (double.IsNaN(lastValue)) lastValue = 0;' + $crlf +
         $crlf +
         '            var anim = new DoubleAnimation' + $crlf +
         '            {' + $crlf +
         '                From = lastValue,' + $crlf +
         '                To = newValue,' + $crlf +
         '                Duration = GaugeAnimDuration,' + $crlf +
         '                EasingFunction = new CubicEase { EasingMode = EasingMode.EaseOut },' + $crlf +
         '                FillBehavior = FillBehavior.HoldEnd,' + $crlf +
         '            };' + $crlf +
         $crlf +
         '            gauge.BeginAnimation(ProgressBar.ValueProperty, anim);' + $crlf +
         '            lastValue = newValue;' + $crlf +
         '        }' + $crlf +
         '        catch' + $crlf +
         '        {' + $crlf +
         '            // 애니메이션 실패 시 즉시 값 반영' + $crlf +
         '            gauge.Value = newValue;' + $crlf +
         '            lastValue = newValue;' + $crlf +
         '        }' + $crlf +
         '    }'
$agNew = '    /// <summary>' + $crlf +
         '    /// 게이지 값을 0.25초간 부드럽게 애니메이션한다.' + $crlf +
         '    /// </summary>' + $crlf +
         '    private static void AnimateGauge(CircularGaugeControl gauge, ref double lastValue, double newValue)' + $crlf +
         '    {' + $crlf +
         '        try' + $crlf +
         '        {' + $crlf +
         '            if (double.IsNaN(lastValue)) lastValue = 0;' + $crlf +
         '            gauge.SetValueAnimated(newValue, TimeSpan.FromSeconds(0.25));' + $crlf +
         '            lastValue = newValue;' + $crlf +
         '        }' + $crlf +
         '        catch' + $crlf +
         '        {' + $crlf +
         '            gauge.Value = newValue;' + $crlf +
         '            lastValue = newValue;' + $crlf +
         '        }' + $crlf +
         '    }'
if ($c.Contains($agOld)) {
    $c = $c.Replace($agOld, $agNew)
    Write-Host 'AnimateGauge 교체'
} else {
    Write-Host 'WARN: AnimateGauge 패턴 없음'
}

# 5. ApplyRamGaugeColor 메서드 교체
$arOld = '    private void ApplyRamGaugeColor(double ramPercent)' + $crlf +
         '    {' + $crlf +
         '        try' + $crlf +
         '        {' + $crlf +
         '            System.Windows.Media.Brush brush;' + $crlf +
         '            if (ramPercent >= 90)' + $crlf +
         '            {' + $crlf +
         '                brush = new System.Windows.Media.SolidColorBrush((System.Windows.Media.Color)System.Windows.Media.ColorConverter.ConvertFromString("#EF4444"));' + $crlf +
         '            }' + $crlf +
         '            else if (ramPercent >= 80)' + $crlf +
         '            {' + $crlf +
         '                brush = new System.Windows.Media.SolidColorBrush((System.Windows.Media.Color)System.Windows.Media.ColorConverter.ConvertFromString("#F59E0B"));' + $crlf +
         '            }' + $crlf +
         '            else' + $crlf +
         '            {' + $crlf +
         '                var found = TryFindResource("ProgressBrush") as System.Windows.Media.Brush;' + $crlf +
         '                if (found is null) return;' + $crlf +
         '                brush = found;' + $crlf +
         '            }' + $crlf +
         '            if (brush.CanFreeze) brush.Freeze();' + $crlf +
         '            RamGauge.Foreground = brush;' + $crlf +
         '        }' + $crlf +
         '        catch { }' + $crlf +
         '    }'
$arNew = '    private void ApplyRamGaugeColor(double ramPercent)' + $crlf +
         '    {' + $crlf +
         '        try' + $crlf +
         '        {' + $crlf +
         '            int level = 0;' + $crlf +
         '            if (ramPercent >= 90) level = 2;' + $crlf +
         '            else if (ramPercent >= 80) level = 1;' + $crlf +
         '            RamGauge.SetWarningLevel(level);' + $crlf +
         '        }' + $crlf +
         '        catch { }' + $crlf +
         '    }'
if ($c.Contains($arOld)) {
    $c = $c.Replace($arOld, $arNew)
    Write-Host 'ApplyRamGaugeColor 교체'
} else {
    Write-Host 'WARN: ApplyRamGaugeColor 패턴 없음'
}

[IO.File]::WriteAllText($f, $c, $enc)
Write-Host 'DASHCS_FINAL_OK'