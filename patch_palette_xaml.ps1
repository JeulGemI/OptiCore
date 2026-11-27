$ErrorActionPreference = 'Stop'
$f = 'C:\Users\blues\Documents\OptiCore\OptiCore.UI\Views\Dialogs\ColorPaletteDialog.xaml'
Copy-Item $f "$f.bak_wheel" -Force
$L = [IO.File]::ReadAllLines($f)
$enc = New-Object System.Text.UTF8Encoding($false)

$hasWheel = $false
foreach ($line in $L) { if ($line -match 'HueWheelControl') { $hasWheel = $true; break } }
if ($hasWheel) { Write-Host '이미 적용'; exit 0 }

# xmlns:controls 추가
$rootLine = -1
for ($i = 0; $i -lt 6; $i++) {
    if ($L[$i] -match 'xmlns:x="http://schemas\.microsoft\.com/winfx/2006/xaml"') { $rootLine = $i; break }
}
if ($rootLine -lt 0) { Write-Host 'FAIL: root'; exit 1 }
if ($L[$rootLine] -notmatch 'xmlns:controls=') {
    $L[$rootLine] = $L[$rootLine] + "`r`n        xmlns:controls=`"clr-namespace:OptiCore.UI.Views.Controls`""
    Write-Host 'xmlns:controls 추가'
}

# HueStrip Border 블록 찾기 (~57 ~ 끝 Border 닫힘)
$s = -1
for ($i = 0; $i -lt $L.Count; $i++) {
    if ($L[$i] -match '<Border Height="28"') { $s = $i; break }
}
if ($s -lt 0) { Write-Host 'FAIL: HueStrip Border 시작 없음'; exit 1 }

# 여는 <Border> 카운트로 닫힘 위치 찾기
$depth = 0
$e = -1
for ($i = $s; $i -lt $L.Count; $i++) {
    foreach ($ch in $L[$i].ToCharArray()) {
        if ($ch -eq [char]60) { } # < 무시
    }
    $opens = ([regex]::Matches($L[$i], '<Border\b')).Count
    $closes = ([regex]::Matches($L[$i], '</Border>')).Count
    $depth += $opens - $closes
    if ($depth -eq 0 -and $i -gt $s) { $e = $i; break }
}
if ($e -lt 0) { Write-Host 'FAIL: Border 끝 없음'; exit 1 }
Write-Host "HueStrip Border: $s ~ $e"

$newWheel = @(
    '                <Grid HorizontalAlignment="Center" Margin="0,0,0,8">',
    '                    <controls:HueWheelControl x:Name="HueWheel" />',
    '                </Grid>'
)
$L = @($L[0..($s-1)]) + $newWheel + @($L[($e+1)..($L.Count-1)])

# "색조 (Hue)" 라벨 → "색상환 (Hue / 채도)"
for ($i = 0; $i -lt $L.Count; $i++) {
    if ($L[$i] -match 'Text="색조 \(Hue\)"') {
        $L[$i] = $L[$i].Replace('Text="색조 (Hue)"', 'Text="색상환 (Hue / 채도)"')
        break
    }
}

[IO.File]::WriteAllLines($f, $L, $enc)
Write-Host 'PALETTE_XAML_OK'
