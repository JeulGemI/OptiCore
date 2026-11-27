# ==================================================================
# OptiCore v3.5.0_delta Release 게시 스크립트 (publish.ps1)
# ------------------------------------------------------------------
# 사용법 (관리자 PowerShell):
#   powershell -ExecutionPolicy Bypass -File .\publish.ps1
#   powershell -ExecutionPolicy Bypass -File .\publish.ps1 -Mode FrameworkDependent
# ==================================================================

param(
    [ValidateSet("SelfContained", "FrameworkDependent")]
    [string]$Mode = "SelfContained"
)

$ErrorActionPreference = "Stop"

# ---- 경로 ----
$root = $PSScriptRoot
$uiProject = Join-Path $root "OptiCore.UI\OptiCore.UI.csproj"
$publishRoot = Join-Path $root "Publish"
$publishDir = Join-Path $publishRoot "OptiCore_v3.5.0_delta"
$exeName = "OptiCore.exe"

Write-Host "=============================================================" -ForegroundColor Cyan
Write-Host " OptiCore v3.5.0_delta Release Publish (Mode: $Mode)" -ForegroundColor Cyan
Write-Host "=============================================================" -ForegroundColor Cyan
Write-Host ""

# ---- [0] 실행 중 프로세스 종료 (obj 잠금 방지) ----
Write-Host "[0] Stopping OptiCore processes..." -ForegroundColor Yellow
$killed = 0
foreach ($p in @(Get-Process -Name 'OptiCore*' -ErrorAction SilentlyContinue)) {
    try { $p.Kill(); $p.WaitForExit(3000) | Out-Null; $killed++ } catch { }
}
Start-Sleep -Milliseconds 800
foreach ($p in @(Get-Process -Name 'OptiCore*' -ErrorAction SilentlyContinue)) {
    try { Stop-Process -Id $p.Id -Force; $killed++ } catch { }
}
# MSBuild/VBCSCompiler 잔존 프로세스 정리 (obj 잠금 원인)
foreach ($n in @('MSBuild','VBCSCompiler')) {
    foreach ($p in @(Get-Process -Name $n -ErrorAction SilentlyContinue)) {
        try { $p.Kill() } catch { }
    }
}
Start-Sleep -Milliseconds 500
Write-Host ("  [Killed] " + $killed + " OptiCore processes") -ForegroundColor Gray

# ---- [1] 기존 Publish 폴더 클린업 ----
Write-Host "[1] Clean old Publish folder..." -ForegroundColor Yellow
if (Test-Path $publishDir) {
    Remove-Item -Path $publishDir -Recurse -Force -ErrorAction SilentlyContinue
    Write-Host "  [Deleted] $publishDir" -ForegroundColor Gray
}
New-Item -ItemType Directory -Force -Path $publishDir | Out-Null
Write-Host "  [Created] $publishDir" -ForegroundColor Gray

# ---- [2] dotnet clean + restore ----
Write-Host ""
Write-Host "[2] dotnet clean + restore..." -ForegroundColor Yellow
dotnet clean $uiProject --configuration Release --nologo | Out-Null
dotnet restore $uiProject --nologo | Out-Null
Write-Host "  [Done]" -ForegroundColor Gray

# ---- [3] dotnet publish ----
Write-Host ""
Write-Host "[3] dotnet publish (Release, win-x64)..." -ForegroundColor Yellow
Write-Host "  SingleFile=true, ReadyToRun=true, Trimmed=false" -ForegroundColor Gray

$selfContained = if ($Mode -eq "SelfContained") { "true" } else { "false" }

$publishArgs = @(
    "publish", $uiProject,
    "-c", "Release",
    "-r", "win-x64",
    "--self-contained", $selfContained,
    "-p:PublishSingleFile=true",
    "-p:IncludeNativeLibrariesForSelfExtract=true",
    "-p:PublishReadyToRun=true",
    "-p:PublishTrimmed=false",
    "-p:DebugType=None",
    "-p:DebugSymbols=false",
    "-p:EnableCompressionInSingleFile=true",
    "-o", $publishDir,
    "--nologo"
)

$sw = [System.Diagnostics.Stopwatch]::StartNew()
& dotnet @publishArgs
$exit = $LASTEXITCODE
$sw.Stop()

if ($exit -ne 0) {
    Write-Host ""
    Write-Host "ERROR: dotnet publish failed (ExitCode=$exit)" -ForegroundColor Red
    exit $exit
}

Write-Host ""
Write-Host ("  [Done] Elapsed: " + [Math]::Round($sw.Elapsed.TotalSeconds, 1) + " sec") -ForegroundColor Gray

# ---- [4] 산출물 검증 ----
Write-Host ""
Write-Host "[4] Verifying output..." -ForegroundColor Yellow

$exePath = Join-Path $publishDir $exeName
if (-not (Test-Path $exePath)) {
    Write-Host ("  ERROR: exe not found: " + $exePath) -ForegroundColor Red
    exit 1
}

$exeInfo = Get-Item $exePath
$exeSizeMb = [Math]::Round($exeInfo.Length / 1MB, 1)
Write-Host ("  [OK] " + $exeName + " (" + $exeSizeMb + " MB)") -ForegroundColor Green

$totalBytes = (Get-ChildItem -Path $publishDir -Recurse -File | Measure-Object -Property Length -Sum).Sum
$totalMb = [Math]::Round($totalBytes / 1MB, 1)
Write-Host ("  [OK] Total size: " + $totalMb + " MB") -ForegroundColor Green

$fileCount = (Get-ChildItem -Path $publishDir -Recurse -File).Count
Write-Host ("  [OK] File count: " + $fileCount) -ForegroundColor Green

$pdbCount = (Get-ChildItem -Path $publishDir -Recurse -Filter '*.pdb' -ErrorAction SilentlyContinue).Count
if ($pdbCount -gt 0) {
    Write-Host ("  WARN: PDB files found: " + $pdbCount) -ForegroundColor Yellow
} else {
    Write-Host "  [OK] No PDB (release optimized)" -ForegroundColor Green
}

# ---- [5] 완료 안내 ----
Write-Host ""
Write-Host "=============================================================" -ForegroundColor Green
Write-Host " Release Publish Complete" -ForegroundColor Green
Write-Host "=============================================================" -ForegroundColor Green
Write-Host ""
Write-Host "  Executable: $exePath" -ForegroundColor Cyan
Write-Host "  Mode:       $Mode" -ForegroundColor Cyan
Write-Host "  Total size: $totalMb MB" -ForegroundColor Cyan
Write-Host ""

if ($Mode -eq "FrameworkDependent") {
    Write-Host "  NOTE: Framework-Dependent mode requires .NET 8 Desktop Runtime" -ForegroundColor Yellow
    Write-Host "        Download: https://dotnet.microsoft.com/download/dotnet/8.0" -ForegroundColor Yellow
} else {
    Write-Host "  Self-Contained: No .NET installation needed on target PC" -ForegroundColor Green
}

Write-Host ""
Write-Host "  Next steps:" -ForegroundColor Cyan
Write-Host "    1. Compress this folder to zip" -ForegroundColor Gray
Write-Host "    2. Upload to GitHub Releases" -ForegroundColor Gray
Write-Host ""

# ---- [6] ZIP 패키지 자동 생성 ----
Write-Host "[6] Creating ZIP package..." -ForegroundColor Yellow
$zipPath = Join-Path $publishRoot "OptiCore_v3.5.0_delta.zip"
if (Test-Path $zipPath) { Remove-Item $zipPath -Force }
Compress-Archive -Path "$publishDir\*" -DestinationPath $zipPath -Force
$zipMb = [Math]::Round((Get-Item $zipPath).Length / 1MB, 2)
Write-Host ("  [OK] " + $zipPath + " (" + $zipMb + " MB)") -ForegroundColor Green

# ---- [7] C:\OptiCore 동기화 (실사용 폴더) ----
Write-Host "[7] Syncing to C:\OptiCore..." -ForegroundColor Yellow
$deployDir = "C:\OptiCore"
$deployExe = Join-Path $deployDir "OptiCore.exe"

if (-not (Test-Path $deployDir)) {
    New-Item -ItemType Directory -Force -Path $deployDir | Out-Null
    Write-Host ("  [Created] " + $deployDir) -ForegroundColor Gray
}

# 실행 중인 OptiCore 프로세스 종료 (자기 자신 보호)
$killed = 0
$procs = @(Get-Process -Name 'OptiCore*' -ErrorAction SilentlyContinue)
foreach ($p in $procs) {
    try {
        $p.Kill()
        $p.WaitForExit(3000) | Out-Null
        $killed++
    } catch { }
}
if ($killed -gt 0) {
    Start-Sleep -Milliseconds 800
    Write-Host ("  [Killed] " + $killed + " processes") -ForegroundColor Gray
}

# 기존 exe 백업
if (Test-Path $deployExe) {
    $stamp = Get-Date -Format 'yyyyMMdd_HHmmss'
    $deployBak = "$deployExe.bak_$stamp"
    try {
        Copy-Item $deployExe $deployBak -Force
        Write-Host ("  [Backup] " + $deployBak) -ForegroundColor Gray
    } catch {
        Write-Host ("  [WARN] Backup failed: " + $_.Exception.Message) -ForegroundColor Yellow
    }
}

# 새 exe 복사
try {
    Copy-Item $exePath $deployExe -Force -ErrorAction Stop
    $deployInfo = Get-Item $deployExe
    $deployMb = [Math]::Round($deployInfo.Length / 1MB, 2)
    $deployTime = $deployInfo.LastWriteTime.ToString('yyyy-MM-dd HH:mm:ss')
    Write-Host ("  [OK] " + $deployExe + " (" + $deployMb + " MB / " + $deployTime + ")") -ForegroundColor Green
} catch {
    Write-Host ("  [ERROR] Sync failed: " + $_.Exception.Message) -ForegroundColor Red
}
