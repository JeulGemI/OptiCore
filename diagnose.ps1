# OptiCore v3.0.0 현재 상태 진단 (읽기 전용)
$ErrorActionPreference = 'Continue'
$root = 'C:\Users\blues\Documents\OptiCore'
$logDir = Join-Path $root 'logs'
New-Item -ItemType Directory -Force -Path $logDir | Out-Null
$stamp = Get-Date -Format 'yyyyMMdd_HHmmss'
$log = Join-Path $logDir ('diagnose_' + $stamp + '.log')

function W([string]$m,[string]$c='Gray'){ Write-Host $m -ForegroundColor $c; $m | Out-File -FilePath $log -Append -Encoding utf8 }
function Sec([string]$t){ W ''; W ('=== ' + $t + ' ===') 'Cyan' }

W ('진단 시작: ' + (Get-Date -Format 'yyyy-MM-dd HH:mm:ss'))
W ('루트: ' + $root)

Sec '1. 루트/솔루션'
$sln = Join-Path $root 'OptiCore.slnx'
if (Test-Path $sln) { W '  OK  OptiCore.slnx' 'Green' } else { W '  없음 OptiCore.slnx' 'Red' }
$pub = Join-Path $root 'publish.ps1'
if (Test-Path $pub) { W '  OK  publish.ps1' 'Green' } else { W '  없음 publish.ps1' 'Yellow' }

Sec '2. 4개 프로젝트 파일 수'
$projs = @{
  'Models'   = 'src\OptiCore.Models'
  'Core'     = 'src\OptiCore.Core'
  'Services' = 'src\OptiCore.Services'
  'UI'       = 'src\OptiCore.UI'
}
foreach ($k in $projs.Keys) {
  $p = Join-Path $root $projs[$k]
  if (Test-Path $p) {
    $cs = (Get-ChildItem $p -Recurse -Filter *.cs -File | Measure-Object).Count
    $xa = (Get-ChildItem $p -Recurse -Filter *.xaml -File | Measure-Object).Count
    W ('  ' + $k.PadRight(9) + ' cs=' + $cs + ' xaml=' + $xa)
  } else {
    W ('  ' + $k.PadRight(9) + ' 없음: ' + $p) 'Red'
  }
}

Sec '3. SettingsTab 토스트 지속시간 슬라이더'
$st = Join-Path $root 'src\OptiCore.UI\Views\Tabs\SettingsTab.xaml'
$stcs = Join-Path $root 'src\OptiCore.UI\Views\Tabs\SettingsTab.xaml.cs'
if (Test-Path $st) {
  $x = Get-Content $st -Raw -Encoding utf8
  $c1 = ([regex]::Matches($x,'ToastDurationSlider')).Count
  W ('  XAML ToastDurationSlider = ' + $c1) $(if($c1 -ge 1){'Green'}else{'Yellow'})
} else { W ('  없음: ' + $st) 'Red' }
if (Test-Path $stcs) {
  $c = Get-Content $stcs -Raw -Encoding utf8
  $c2 = ([regex]::Matches($c,'OnToastDurationChanged')).Count
  W ('  CS   OnToastDurationChanged = ' + $c2) $(if($c2 -ge 1){'Green'}else{'Yellow'})
} else { W ('  없음: ' + $stcs) 'Red' }

Sec '4. 자동실행 (StartupService / MainWindow --autostart)'
$svc = Join-Path $root 'src\OptiCore.Services\StartupService.cs'
if (-not (Test-Path $svc)) { $svc = (Get-ChildItem (Join-Path $root 'src\OptiCore.Services') -Recurse -Filter 'StartupService.cs' -File -ErrorAction SilentlyContinue | Select-Object -First 1).FullName }
if ($svc -and (Test-Path $svc)) {
  $s = Get-Content $svc -Raw -Encoding utf8
  $hasTask = $s -match 'OptiCoreAutoStart'
  W ('  StartupService: ' + $svc) 'Gray'
  W ('  OptiCoreAutoStart 문자열: ' + $hasTask) $(if($hasTask){'Green'}else{'Yellow'})
} else { W '  StartupService.cs 없음' 'Red' }
$mw = Join-Path $root 'src\OptiCore.UI\MainWindow.xaml.cs'
if (Test-Path $mw) {
  $m = Get-Content $mw -Raw -Encoding utf8
  $hasAuto = $m -match '--autostart'
  W ('  MainWindow --autostart 처리: ' + $hasAuto) $(if($hasAuto){'Green'}else{'Yellow'})
}

Sec '5. 벡터 아이콘 개수'
$vi = Join-Path $root 'src\OptiCore.UI\Themes\VectorIcons.xaml'
if (Test-Path $vi) {
  $v = Get-Content $vi -Raw -Encoding utf8
  $n = ([regex]::Matches($v,'x:Key=')).Count
  W ('  VectorIcons.xaml Key 개수 = ' + $n + ' (기대 35)')
} else { W ('  없음: ' + $vi) 'Red' }

Sec '6. 빌드 산출물'
$exe = Join-Path $root 'src\OptiCore.UI\bin\Release\net8.0-windows10.0.17763.0\OptiCore.exe'
if (Test-Path $exe) {
  $sz=[math]::Round(((Get-Item $exe).Length/1MB),2)
  $t=(Get-Item $exe).LastWriteTime.ToString('yyyy-MM-dd HH:mm')
  W ('  ' + $sz + ' MB / ' + $t) 'Green'
  W ('  ' + $exe) 'Gray'
} else { W '  Release exe 없음 (아직 미빌드)' 'Yellow' }

Sec '7. 게시물'
$pex = Join-Path $root 'Publish\OptiCore_v3.0.0\OptiCore.exe'
if (Test-Path $pex) {
  $pz=[math]::Round(((Get-Item $pex).Length/1MB),2)
  $pt=(Get-Item $pex).LastWriteTime.ToString('yyyy-MM-dd HH:mm')
  W ('  ' + $pz + ' MB / ' + $pt) 'Yellow'
  W '  주의: 신규 기능 반영 전 산출물일 수 있음' 'Yellow'
} else { W '  게시물 없음' 'Gray' }

Sec '8. schtasks 현재 등록 상태'
$out = & schtasks /query /tn "OptiCoreAutoStart" 2>&1
if ($LASTEXITCODE -eq 0) {
  W '  등록됨:' 'Green'
  $out | ForEach-Object { W ('    ' + $_) }
} else {
  W '  미등록 (정상)' 'Gray'
}

W ''
W ('진단 로그: ' + $log) 'Gray'
W '진단 완료.' 'Green'