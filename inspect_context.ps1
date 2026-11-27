# OnStartWithWindowsChanged 패치용 컨텍스트 수집 (읽기 전용)
[Console]::OutputEncoding = [System.Text.Encoding]::UTF8
$ErrorActionPreference = 'Continue'
$root = 'C:\Users\blues\Documents\OptiCore'
function W([string]$m,[string]$c='Gray'){ Write-Host $m -ForegroundColor $c }
function Sec([string]$t){ W ''; W ('===== ' + $t + ' =====') 'Cyan' }

$stcs = Join-Path $root 'OptiCore.UI\Views\Tabs\SettingsTab.xaml.cs'
$mwcs = Join-Path $root 'OptiCore.UI\MainWindow.xaml.cs'
$svc  = Join-Path $root 'OptiCore.Services\System\StartupService.cs'

Sec 'A. SettingsTab.xaml.cs 상단 60행 (using/필드/생성자)'
$lines = Get-Content $stcs -Encoding utf8
for ($i=0; $i -lt [Math]::Min(60,$lines.Count); $i++) { W ('  ' + ($i+1).ToString().PadLeft(4) + ': ' + $lines[$i]) }

Sec 'B. SettingsTab.xaml.cs OnToastDurationChanged 주변 (540~600)'
$from = 539; $to = [Math]::Min(599,$lines.Count-1)
for ($i=$from; $i -le $to; $i++) { W ('  ' + ($i+1).ToString().PadLeft(4) + ': ' + $lines[$i]) }

Sec 'C. SettingsTab.xaml.cs 에서 StartWithWindows / StartupService / Settings 참조 검색'
for ($i=0; $i -lt $lines.Count; $i++) {
    if ($lines[$i] -match 'StartWithWindows|StartupService|_mainWindow\.Settings|MainWindow\s') {
        W ('  ' + ($i+1).ToString().PadLeft(4) + ': ' + $lines[$i])
    }
}

Sec 'D. MainWindow.xaml.cs --autostart 주변 + Settings 속성'
if (Test-Path $mwcs) {
    $ml = Get-Content $mwcs -Encoding utf8
    for ($i=0; $i -lt $ml.Count; $i++) {
        if ($ml[$i] -match '--autostart|Settings\s*\{|public\s+.*Settings|StartupService|StartWithWindows|AutoStart') {
            $s = [Math]::Max(0,$i-2); $e = [Math]::Min($ml.Count-1,$i+2)
            for ($j=$s; $j -le $e; $j++) { W ('  ' + ($j+1).ToString().PadLeft(4) + ': ' + $ml[$j]) }
            W '  ---'
        }
    }
} else { W '  MainWindow.xaml.cs 없음' 'Red' }

Sec 'E. StartupService.cs 전체'
if (Test-Path $svc) {
    $sl = Get-Content $svc -Encoding utf8
    for ($i=0; $i -lt $sl.Count; $i++) { W ('  ' + ($i+1).ToString().PadLeft(4) + ': ' + $sl[$i]) }
} else { W ('  없음: ' + $svc) 'Red' }

Sec 'F. Settings 모델에서 자동실행 관련 프로퍼티'
$settingsFile = Get-ChildItem (Join-Path $root 'OptiCore.Models') -Recurse -Filter '*.cs' -File |
  Where-Object { $_.Name -match 'Setting' -and $_.FullName -notmatch '\\obj\\' } | Select-Object -First 3
foreach ($f in $settingsFile) {
    W ('  파일: ' + $f.FullName.Substring($root.Length).TrimStart('\')) 'Yellow'
    $fl = Get-Content $f.FullName -Encoding utf8
    for ($i=0; $i -lt $fl.Count; $i++) {
        if ($fl[$i] -match 'StartWithWindows|AutoStart|Startup|ToastDuration|Toast') {
            W ('    ' + ($i+1).ToString().PadLeft(4) + ': ' + $fl[$i])
        }
    }
}

W ''
W '컨텍스트 수집 완료.' 'Green'