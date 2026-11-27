# OptiCore 안전 재빌드 헬퍼
# - OptiCore 프로세스 전부 강제 종료 (관리자 권한 필요)
# - 종료 확인 후 Release 빌드
[Console]::OutputEncoding = [System.Text.Encoding]::UTF8
$ErrorActionPreference = 'Continue'
$root = $PSScriptRoot
$sln = Join-Path $root 'OptiCore.slnx'

Write-Host ''
Write-Host '=============================================================' -ForegroundColor Cyan
Write-Host ' OptiCore 재빌드 (Stop -> Build)' -ForegroundColor Cyan
Write-Host '=============================================================' -ForegroundColor Cyan

# [1] OptiCore 종료
Write-Host ''
Write-Host '[1/3] OptiCore 프로세스 종료 중...' -ForegroundColor Yellow
$procs = Get-Process OptiCore -ErrorAction SilentlyContinue
if ($procs) {
    Write-Host ('  발견: ' + $procs.Count + '개 프로세스')
    foreach ($p in $procs) {
        try { $p.Kill(); $p.WaitForExit(3000) | Out-Null } catch { }
    }
    Start-Sleep -Seconds 2
}
$remain = (Get-Process OptiCore -ErrorAction SilentlyContinue).Count
if ($remain -gt 0) {
    Write-Host ('  [경고] ' + $remain + '개 프로세스가 여전히 실행 중') -ForegroundColor Red
    Write-Host '  관리자 권한이 아니거나 응답 없는 프로세스입니다.' -ForegroundColor Red
    Write-Host '  강제 진행합니다...' -ForegroundColor Yellow
} else {
    Write-Host '  종료 완료 (0개)' -ForegroundColor Green
}

# [2] 잠긴 bin 폴더 정리
Write-Host ''
Write-Host '[2/3] 이전 빌드 산출물 정리...' -ForegroundColor Yellow
$binDirs = @(
    (Join-Path $root 'OptiCore.UI\bin\Release'),
    (Join-Path $root 'OptiCore.Services\bin\Release'),
    (Join-Path $root 'OptiCore.Core\bin\Release'),
    (Join-Path $root 'OptiCore.Models\bin\Release')
)

$objDirs = @(
    (Join-Path $root 'OptiCore.UI\obj\Release'),
    (Join-Path $root 'OptiCore.Services\obj\Release'),
    (Join-Path $root 'OptiCore.Core\obj\Release'),
    (Join-Path $root 'OptiCore.Models\obj\Release')
)
foreach ($d in $objDirs) {
    if (Test-Path $d) {
        try { Remove-Item $d -Recurse -Force -ErrorAction Stop; Write-Host ('  obj 삭제: ' + (Split-Path (Split-Path $d -Parent) -Leaf)) -ForegroundColor Gray } catch { Write-Host ('  obj 스킵: ' + $d) -ForegroundColor Yellow }
    }
}
foreach ($d in $binDirs) {
    if (Test-Path $d) {
        try {
            Remove-Item $d -Recurse -Force -ErrorAction Stop
            Write-Host ('  삭제: ' + (Split-Path $d -Parent | Split-Path -Leaf) + '\bin\Release') -ForegroundColor Gray
        } catch {
            Write-Host ('  스킵 (사용 중): ' + $d) -ForegroundColor Yellow
        }
    }
}

# [3] 빌드
Write-Host ''
Write-Host '[3/3] dotnet build -c Release' -ForegroundColor Yellow
Set-Location $root
$out = dotnet build $sln -c Release --nologo 2>&1
$out | Select-String -Pattern 'error|경고|오류|Build succeeded|빌드 성공|Build FAILED|빌드 실패' | Select-Object -First 20

if ($LASTEXITCODE -ne 0) {
    Write-Host ''
    Write-Host '=============================================================' -ForegroundColor Red
    Write-Host ' 빌드 실패' -ForegroundColor Red
    Write-Host '=============================================================' -ForegroundColor Red
    exit $LASTEXITCODE
}

$exe = Join-Path $root 'OptiCore.UI\bin\Release\net8.0-windows10.0.17763.0\OptiCore.exe'
if (Test-Path $exe) {
    $sz = [math]::Round(((Get-Item $exe).Length / 1MB), 2)
    $t  = (Get-Item $exe).LastWriteTime.ToString('yyyy-MM-dd HH:mm:ss')
    Write-Host ''
    Write-Host '=============================================================' -ForegroundColor Green
    Write-Host ' 빌드 성공' -ForegroundColor Green
    Write-Host '=============================================================' -ForegroundColor Green
    Write-Host ('  exe: ' + $sz + ' MB / ' + $t) -ForegroundColor Green
} else {
    Write-Host '  [경고] 산출물 exe를 찾을 수 없습니다.' -ForegroundColor Yellow
}
