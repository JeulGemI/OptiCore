# OptiCore 빠른 빌드 스크립트 (실행 중 앱 자동 종료 포함)
$ErrorActionPreference = "Continue"

$procs = Get-Process -Name "OptiCore" -ErrorAction SilentlyContinue
if ($procs) {
    Write-Host "실행 중인 OptiCore 종료..." -ForegroundColor Yellow
    $procs | Stop-Process -Force
    Start-Sleep -Seconds 2
}

Write-Host "빌드 시작..." -ForegroundColor Cyan
dotnet build "OptiCore.UI\OptiCore.UI.csproj" --nologo

if ($LASTEXITCODE -eq 0) {
    Write-Host ""
    Write-Host "빌드 성공! 실행하려면:" -ForegroundColor Green
    Write-Host "  .\OptiCore.UI\bin\Debug\net8.0-windows10.0.17763.0\OptiCore.exe" -ForegroundColor Cyan
}
