$ErrorActionPreference = 'Stop'
$f = 'C:\Users\blues\Documents\OptiCore\OptiCore.UI\Views\Dialogs\ColorPaletteDialog.xaml.cs'
Copy-Item $f "$f.bak_wheel" -Force
$c = [IO.File]::ReadAllText($f, [Text.Encoding]::UTF8)
$enc = New-Object System.Text.UTF8Encoding($false)

# 1. OnLoaded의 HueStrip 이벤트를 HueWheel로 교체
$old1 = 'HueStrip.MouseLeftButtonDown += OnHueMouseDown;'
if ($c.Contains($old1)) {
    $c = $c.Replace($old1, 'HueWheel.HueSatChanged += OnWheelChanged;')
    Write-Host 'HueWheel 이벤트 연결'
}
$old2 = 'HueStrip.MouseMove += OnHueMouseMove;'
if ($c.Contains($old2)) { $c = $c.Replace($old2, '') }
$old3 = 'HueStrip.MouseLeftButtonUp += OnHueMouseUp;'
if ($c.Contains($old3)) { $c = $c.Replace($old3, '') }

$old4 = 'HueCursorLayer.Width = HueStrip.ActualWidth;'
if ($c.Contains($old4)) { $c = $c.Replace($old4, '') }
$old5 = 'HueCursorLayer.Height = HueStrip.ActualHeight;'
if ($c.Contains($old5)) { $c = $c.Replace($old5, '') }

# 2. Redraw에서 HueStrip 참조 갱신 (있으면)
$old6 = "HueWheel.Hue = _hue;`r`n                HueWheel.Saturation = _sat;"
# 그냥 추가만

[IO.File]::WriteAllText($f, $c, $enc)
Write-Host 'PALETTE_CS_PART1_OK'
