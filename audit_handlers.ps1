# SettingsTab 이벤트 핸들러 감사 (읽기 전용)
[Console]::OutputEncoding = [System.Text.Encoding]::UTF8
$ErrorActionPreference = 'Continue'
$root = 'C:\Users\blues\Documents\OptiCore'
$st   = Join-Path $root 'OptiCore.UI\Views\Tabs\SettingsTab.xaml'
$stcs = Join-Path $root 'OptiCore.UI\Views\Tabs\SettingsTab.xaml.cs'

function W([string]$m,[string]$c='Gray'){ Write-Host $m -ForegroundColor $c }

if (-not (Test-Path $st))   { W ('없음: ' + $st) 'Red'; exit 1 }
if (-not (Test-Path $stcs)) { W ('없음: ' + $stcs) 'Red'; exit 1 }

$xaml = Get-Content $st -Raw -Encoding utf8
$cs   = Get-Content $stcs -Raw -Encoding utf8

W ''
W '=== 1. XAML 이벤트 핸들러 (중복 제거) ===' 'Cyan'
$pattern = '\s(?:Click|Checked|Unchecked|ValueChanged|SelectionChanged|TextChanged|Loaded|Closed|Opened|MouseDown|MouseUp|KeyDown|KeyUp|GotFocus|LostFocus|DragOver|Drop|SizeChanged|StateChanged|ToggleSwitchToggled|Toggled)="([A-Za-z_][A-Za-z0-9_]*)"'
$ms = [regex]::Matches($xaml, $pattern)
$handlers = New-Object System.Collections.Generic.HashSet[string]
foreach ($m in $ms) {
    $h = $m.Groups[1].Value
    if ($h -and $h -notmatch '^(True|False)$') { [void]$handlers.Add($h) }
}
$handlers | Sort-Object | ForEach-Object { W ('  ' + $_) }

W ''
W '=== 2. 코드비하인드 메서드 정의 ===' 'Cyan'
$mp = '(?:private|public|protected|internal)\s+(?:static\s+)?(?:async\s+)?(?:void|Task|Task<[^>]+>|bool|int|string|double|float|long|[A-Z][A-Za-z0-9_]*)\s+([A-Za-z_][A-Za-z0-9_]*)\s*\('
$mm = [regex]::Matches($cs, $mp)
$methods = New-Object System.Collections.Generic.HashSet[string]
foreach ($m in $mm) { [void]$methods.Add($m.Groups[1].Value) }
$methods | Sort-Object | ForEach-Object { W ('  ' + $_) }

W ''
W '=== 3. XAML에 있는데 .cs에 없는 핸들러 (누락) ===' 'Cyan'
$missing = @()
foreach ($h in $handlers) { if (-not $methods.Contains($h)) { $missing += $h; W ('  [누락] ' + $h) 'Red' } }
if ($missing.Count -eq 0) { W '  없음' 'Green' } else { W ('  총 ' + $missing.Count + '건') 'Yellow' }

W ''
W '=== 4. SettingsTab.xaml 250~262행 ===' 'Cyan'
$lines = Get-Content $st -Encoding utf8
$from = 249; $to = [Math]::Min(261, $lines.Count - 1)
for ($i = $from; $i -le $to; $i++) { W ('  ' + ($i+1).ToString().PadLeft(4) + ': ' + $lines[$i]) }

W ''
W '=== 5. 코드비하인드: OnStartWithWindows / OnToastDuration 주변 ===' 'Cyan'
$csLines = Get-Content $stcs -Encoding utf8
for ($i = 0; $i -lt $csLines.Count; $i++) {
    if ($csLines[$i] -match 'OnStartWithWindows|OnToastDuration|StartWithWindows|ToastDuration') {
        W ('  ' + ($i+1).ToString().PadLeft(4) + ': ' + $csLines[$i])
    }
}

W ''
W '=== 6. ToggleSwitch/ToggleButton 주변 (XAML) ===' 'Cyan'
for ($i = 0; $i -lt $lines.Count; $i++) {
    if ($lines[$i] -match 'StartWithWindows|AutoStart|자동 실행|자동실행') {
        W ('  ' + ($i+1).ToString().PadLeft(4) + ': ' + $lines[$i])
    }
}

W ''
W '감사 완료.' 'Green'