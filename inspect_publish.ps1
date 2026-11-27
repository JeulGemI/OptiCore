# publish.ps1 정밀 검사 (읽기 전용)
[Console]::OutputEncoding = [System.Text.Encoding]::UTF8
$ErrorActionPreference = 'Continue'
$root = 'C:\Users\blues\Documents\OptiCore'
function W([string]$m,[string]$c='Gray'){ Write-Host $m -ForegroundColor $c }
function Sec([string]$t){ W ''; W ('===== ' + $t + ' =====') 'Cyan' }

$pub = Join-Path $root 'publish.ps1'
if (-not (Test-Path $pub)) { W ('없음: ' + $pub) 'Red'; exit 1 }

Sec 'A. publish.ps1 전체'
$lines = Get-Content $pub -Encoding utf8
for ($i=0; $i -lt $lines.Count; $i++) {
    W ('  ' + ($i+1).ToString().PadLeft(4) + ': ' + $lines[$i])
}

Sec 'B. 스크립트 요약'
W ('  총 ' + $lines.Count + '행')

Sec 'C. 기존 Publish 폴더 상태'
$pd = Join-Path $root 'Publish'
if (Test-Path $pd) {
    Get-ChildItem $pd -Force | Sort-Object Name | ForEach-Object {
        $t = if ($_.PSIsContainer) { 'DIR ' } else { 'FILE' }
        $sz = if ($_.PSIsContainer) { '' } else { '  (' + [math]::Round(($_.Length/1MB),2) + ' MB)' }
        $mt = $_.LastWriteTime.ToString('yyyy-MM-dd HH:mm')
        W ('  ' + $t + ' ' + $_.Name + $sz + '  ' + $mt)
    }
    # 하위 exe
    $pex = Join-Path $pd 'OptiCore_v3.0.0\OptiCore.exe'
    if (Test-Path $pex) {
        $pz = [math]::Round(((Get-Item $pex).Length/1MB),2)
        $pt = (Get-Item $pex).LastWriteTime.ToString('yyyy-MM-dd HH:mm')
        W ('  현재 게시 exe: ' + $pz + ' MB / ' + $pt) 'Yellow'
    }
} else {
    W '  Publish 폴더 없음' 'Yellow'
}

Sec 'D. 현재 빌드 산출물'
$exe = Join-Path $root 'OptiCore.UI\bin\Release\net8.0-windows10.0.17763.0\OptiCore.exe'
if (Test-Path $exe) {
    $sz = [math]::Round(((Get-Item $exe).Length/1MB),2)
    $t  = (Get-Item $exe).LastWriteTime.ToString('yyyy-MM-dd HH:mm')
    W ('  ' + $sz + ' MB / ' + $t) 'Green'
} else { W '  Release exe 없음' 'Red' }

Sec 'E. dotnet SDK / Runtime'
try {
    $sdk = (dotnet --list-sdks) -join ' | '
    W ('  SDK: ' + $sdk)
} catch { W '  dotnet 없음' 'Red' }
try {
    $rt = (dotnet --list-runtimes | Select-String 'Microsoft.WindowsDesktop.App').Line -join ' | '
    W ('  WPF 런타임: ' + $rt)
} catch { W '  런타임 확인 실패' 'Yellow' }

W ''
W '검사 완료.' 'Green'