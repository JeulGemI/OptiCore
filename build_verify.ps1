# OptiCore 빌드·검증 (실제 구조 반영, Release)
$ErrorActionPreference = 'Stop'
$root = 'C:\Users\blues\Documents\OptiCore'
$logDir = Join-Path $root 'logs'
New-Item -ItemType Directory -Force -Path $logDir | Out-Null
$stamp = Get-Date -Format 'yyyyMMdd_HHmmss'
$buildLog = Join-Path $logDir ('build_' + $stamp + '.log')
$sln = Join-Path $root 'OptiCore.slnx'

Write-Host ''
Write-Host '[1/5] 솔루션 확인' -ForegroundColor Cyan
if (-not (Test-Path $sln)) { Write-Host ('  실패: ' + $sln) -ForegroundColor Red; exit 1 }
Write-Host ('  OK: ' + $sln) -ForegroundColor Green

Set-Location $root

Write-Host '[2/5] dotnet restore' -ForegroundColor Cyan
dotnet restore $sln 2>&1 | Tee-Object -FilePath $buildLog | Out-Null
if ($LASTEXITCODE -ne 0) { Write-Host '  restore 실패' -ForegroundColor Red; exit $LASTEXITCODE }
Write-Host '  OK' -ForegroundColor Green

Write-Host '[3/5] dotnet build -c Release' -ForegroundColor Cyan
$buildOut = dotnet build $sln -c Release --no-restore 2>&1
$buildOut | Tee-Object -FilePath $buildLog -Append | Out-Null
if ($LASTEXITCODE -ne 0) {
    Write-Host '  빌드 실패. 오류 요약:' -ForegroundColor Red
    $buildOut | Select-String -Pattern ': error' | Select-Object -First 30
    Write-Host ('  로그: ' + $buildLog) -ForegroundColor Yellow
    exit $LASTEXITCODE
}
Write-Host '  OK' -ForegroundColor Green

Write-Host '[4/5] 경고 집계' -ForegroundColor Cyan
$warn = $buildOut | Select-String -Pattern ': warning'
if ($warn) { Write-Host ('  경고 ' + $warn.Count + '건') -ForegroundColor Yellow }
else { Write-Host '  경고 없음' -ForegroundColor Green }

Write-Host '[5/5] 산출물 확인' -ForegroundColor Cyan
$exe = Join-Path $root 'OptiCore.UI\bin\Release\net8.0-windows10.0.17763.0\OptiCore.exe'
if (-not (Test-Path $exe)) { Write-Host ('  실패: ' + $exe) -ForegroundColor Red; exit 1 }
$sz = [math]::Round(((Get-Item $exe).Length / 1MB), 2)
$t = (Get-Item $exe).LastWriteTime.ToString('yyyy-MM-dd HH:mm:ss')
Write-Host ('  OK  ' + $sz + ' MB / ' + $t) -ForegroundColor Green
Write-Host ('  ' + $exe) -ForegroundColor Gray

Write-Host ''
Write-Host '빌드 성공. 실사용 검증 순서:' -ForegroundColor Green
Write-Host ('  1) 실행: ' + $exe)
Write-Host '  2) 설정 탭 -> 시작 옵션 GroupBox (자동실행 토글) 존재 확인'
Write-Host '  3) 설정 탭 -> 알림 팝업 설정 -> 지속시간 슬라이더 (2~10초) 확인'
Write-Host '  4) 자동실행 ON -> UAC 승인 -> schtasks /query /tn "OptiCoreAutoStart" /v /fo LIST'
Write-Host '  5) 자동실행 OFF -> schtasks /query /tn "OptiCoreAutoStart" (없음 확인)'
Write-Host '  6) 앱 완전 종료 후 재기동 -> 설정값 유지 확인'
Write-Host ''
Write-Host ('로그: ' + $buildLog) -ForegroundColor Gray