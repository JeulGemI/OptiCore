$ErrorActionPreference = 'Stop'
$f = 'C:\Users\blues\Documents\OptiCore\OptiCore.UI\Views\Tabs\DashboardTab.xaml'
Copy-Item $f "$f.bak_size" -Force
$c = [IO.File]::ReadAllText($f, [Text.Encoding]::UTF8)
$enc = New-Object System.Text.UTF8Encoding($false)

$c = $c.Replace(
    '                    <ctl:CircularGaugeControl x:Name="RamGauge"' + "`r`n" +
    '                                              Grid.Column="0"' + "`r`n" +
    '                                              Title="RAM"' + "`r`n" +
    '                                              Margin="8" />',
    '                    <ctl:CircularGaugeControl x:Name="RamGauge"' + "`r`n" +
    '                                              Grid.Column="0"' + "`r`n" +
    '                                              Title="RAM"' + "`r`n" +
    '                                              MaxWidth="130" MaxHeight="130"' + "`r`n" +
    '                                              HorizontalAlignment="Center"' + "`r`n" +
    '                                              VerticalAlignment="Center"' + "`r`n" +
    '                                              Margin="8" />'
)

$c = $c.Replace(
    '                    <ctl:CircularGaugeControl x:Name="CommitGauge"' + "`r`n" +
    '                                              Grid.Column="1"' + "`r`n" +
    '                                              Title="가상 메모리"' + "`r`n" +
    '                                              Margin="8" />',
    '                    <ctl:CircularGaugeControl x:Name="CommitGauge"' + "`r`n" +
    '                                              Grid.Column="1"' + "`r`n" +
    '                                              Title="가상 메모리"' + "`r`n" +
    '                                              MaxWidth="130" MaxHeight="130"' + "`r`n" +
    '                                              HorizontalAlignment="Center"' + "`r`n" +
    '                                              VerticalAlignment="Center"' + "`r`n" +
    '                                              Margin="8" />'
)

$c = $c.Replace(
    '                    <ctl:CircularGaugeControl x:Name="CpuGauge"' + "`r`n" +
    '                                              Grid.Column="2"' + "`r`n" +
    '                                              Title="CPU"' + "`r`n" +
    '                                              Margin="8" />',
    '                    <ctl:CircularGaugeControl x:Name="CpuGauge"' + "`r`n" +
    '                                              Grid.Column="2"' + "`r`n" +
    '                                              Title="CPU"' + "`r`n" +
    '                                              MaxWidth="130" MaxHeight="130"' + "`r`n" +
    '                                              HorizontalAlignment="Center"' + "`r`n" +
    '                                              VerticalAlignment="Center"' + "`r`n" +
    '                                              Margin="8" />'
)

[IO.File]::WriteAllText($f, $c, $enc)
Write-Host 'GAUGE_SIZE_OK'
