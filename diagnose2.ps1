# OptiCore v3.0.0 재진단 (실제 구조 반영: 루트 직계 프로젝트)
$ErrorActionPreference = 'Continue'
$root = 'C:\Users\blues\Documents\OptiCore'
$logDir = Join-Path $root 'logs'
New-Item -ItemType Directory -Force -Path $logDir | Out-Null
$stamp = Get-Date -Format 'yyyyMMdd_HHmmss'
$log = Join-Path $logDir ('diagnose2_' + $stamp + '.log')

function W([string]$m,[string]$c='Gray'){ Write-Host $m -ForegroundColor $c; $m | Out-File -FilePath $log -Append -Encoding utf8 }
function Sec([string]$t){ W ''; W ('=== ' + $t + ' ===') 'Cyan' }

W ('진단2 시작: ' + (Get-Date -Format 'yyyy-MM-dd HH:mm:ss'))
W ('루트: ' + $root)

Sec '1. 프로젝트 파일 수 (obj/bin 제외)'
$projs = @('OptiCore.Models','OptiCore.Core','OptiCore.Services','OptiCore.UI')
foreach ($k in $projs) {
  $p = Join-Path $root $k
  if (Test-Path $p) {
    $cs = (Get-ChildItem $p -Recurse -Filter *.cs -File -ErrorAction SilentlyContinue |
           Where-Object { $_.FullName -notmatch '\\obj\\' -and $_.FullName -notmatch '\\bin\\' } |
           Measure-Object).Count
    $xa = (Get-ChildItem $p -Recurse -Filter *.xaml -File -ErrorAction SilentlyContinue |
           Where-Object { $_.FullName -notmatch '\\obj\\' -and $_.FullName -notmatch '\\bin\\' } |
           Measure-Object).Count
    W ('  ' + $k.PadRight(20) + ' cs=' + $cs + ' xaml=' + $xa)
  } else {
    W ('  없음: ' + $p) 'Red'
  }
}

Sec '2. SettingsTab 토스트 지속시간 슬라이더'
$stCandidates = @(
  (Join-Path $root 'OptiCore.UI\Views\Tabs\SettingsTab.xaml'),
  (Join-Path $root 'OptiCore.UI\Views\SettingsTab.xaml')
)
$st = $stCandidates | Where-Object { Test-Path $_ } | Select-Object -First 1
if ($st) {
  $x = Get-Content $st -Raw -Encoding utf8
  $c1 = ([regex]::Matches($x,'ToastDurationSlider')).Count
  W ('  XAML: ' + $st.Substring($root.Length).TrimStart('\')) 'Gray'
  W ('  ToastDurationSlider = ' + $c1) $(if($c1 -ge 1){'Green'}else{'Yellow'})
} else {
  W '  SettingsTab.xaml 못 찾음. 아래에서 실제 위치 검색:' 'Yellow'
  Get-ChildItem (Join-Path $root 'OptiCore.UI') -Recurse -Filter 'SettingsTab.xaml' -File -ErrorAction SilentlyContinue |
    ForEach-Object { W ('    ' + $_.FullName.Substring($root.Length).TrimStart('\')) }
}

Sec '3. OnToastDurationChanged 코드비하인드'
Get-ChildItem (Join-Path $root 'OptiCore.UI') -Recurse -Filter 'SettingsTab.xaml.cs' -File -ErrorAction SilentlyContinue |
  ForEach-Object {
    $c = Get-Content $_.FullName -Raw -Encoding utf8
    $n = ([regex]::Matches($c,'OnToastDurationChanged')).Count
    W ('  ' + $_.FullName.Substring($root.Length).TrimStart('\') + '  = ' + $n) $(if($n -ge 1){'Green'}else{'Yellow'})
  }

Sec '4. 자동실행 코드'
$svc = Get-ChildItem (Join-Path $root 'OptiCore.Services') -Recurse -Filter 'StartupService.cs' -File -ErrorAction SilentlyContinue |
       Where-Object { $_.FullName -notmatch '\\obj\\' } | Select-Object -First 1
if ($svc) {
  $s = Get-Content $svc.FullName -Raw -Encoding utf8
  W ('  StartupService: ' + $svc.FullName.Substring($root.Length).TrimStart('\')) 'Gray'
  W ('  OptiCoreAutoStart: ' + ($s -match 'OptiCoreAutoStart')) $(if($s -match 'OptiCoreAutoStart'){'Green'}else{'Yellow'})
} else { W '  StartupService.cs 없음' 'Yellow' }
$mw = Join-Path $root 'OptiCore.UI\MainWindow.xaml.cs'
if (Test-Path $mw) {
  $m = Get-Content $mw -Raw -Encoding utf8
  W ('  MainWindow --autostart: ' + ($m -match '--autostart')) $(if($m -match '--autostart'){'Green'}else{'Yellow'})
} else { W '  MainWindow.xaml.cs 없음' 'Yellow' }

Sec '5. VectorIcons.xaml'
$vi = Get-ChildItem (Join-Path $root 'OptiCore.UI') -Recurse -Filter 'VectorIcons.xaml' -File -ErrorAction SilentlyContinue |
      Where-Object { $_.FullName -notmatch '\\obj\\' } | Select-Object -First 1
if ($vi) {
  $v = Get-Content $vi.FullName -Raw -Encoding utf8
  $n = ([regex]::Matches($v,'x:Key=')).Count
  W ('  ' + $vi.FullName.Substring($root.Length).TrimStart('\')) 'Gray'
  W ('  x:Key 개수 = ' + $n + ' (기대 35)') $(if($n -ge 30){'Green'}else{'Yellow'})
} else { W '  VectorIcons.xaml 없음' 'Yellow' }

Sec '6. Release 산출물'
$exe = Join-Path $root 'OptiCore.UI\bin\Release\net8.0-windows10.0.17763.0\OptiCore.exe'
if (Test-Path $exe) {
  $sz=[math]::Round(((Get-Item $exe).Length/1MB),2)
  $t=(Get-Item $exe).LastWriteTime.ToString('yyyy-MM-dd HH:mm')
  W ('  ' + $sz + ' MB / ' + $t) 'Green'
} else { W '  Release exe 없음 (미빌드)' 'Yellow' }

Sec '7. Publish'
$pex = Join-Path $root 'Publish\OptiCore_v3.0.0\OptiCore.exe'
if (Test-Path $pex) {
  $pz=[math]::Round(((Get-Item $pex).Length/1MB),2)
  $pt=(Get-Item $pex).LastWriteTime.ToString('yyyy-MM-dd HH:mm')
  W ('  exe ' + $pz + ' MB / ' + $pt) 'Yellow'
}
$zip = Join-Path $root 'Publish\OptiCore_v3.0.0.zip'
if (Test-Path $zip) { W ('  zip 존재: ' + [math]::Round(((Get-Item $zip).Length/1MB),2) + ' MB') 'Yellow' }

Sec '8. schtasks'
$out = & schtasks /query /tn "OptiCoreAutoStart" 2>&1
if ($LASTEXITCODE -eq 0) { W '  등록됨' 'Green'; $out | ForEach-Object { W ('    ' + $_) } }
else { W '  미등록 (정상)' 'Gray' }

Sec '9. build.ps1 / publish.ps1 존재'
foreach ($f in @('build.ps1','publish.ps1','build.bat')) {
  $p = Join-Path $root $f
  W ('  ' + $f + ': ' + (Test-Path $p)) $(if(Test-Path $p){'Green'}else{'Gray'})
}

W ''
W ('로그: ' + $log) 'Gray'
W '진단2 완료.' 'Green'