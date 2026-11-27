# OptiCore v3.0.0 안전 재게시 (백업 -> publish.ps1 -> zip 재생성)
[Console]::OutputEncoding = [System.Text.Encoding]::UTF8
$ErrorActionPreference = 'Stop'

$root = 'C:\Users\blues\Documents\OptiCore'
$publishRoot = Join-Path $root 'Publish'
$publishDir  = Join-Path $publishRoot 'OptiCore_v3.1.0'
$zipPath     = Join-Path $publishRoot 'OptiCore_v3.1.0.zip'
$pubScript   = Join-Path $root 'publish.ps1'
$logDir      = Join-Path $root 'logs'
New-Item -ItemType Directory -Force -Path $logDir | Out-Null
$stamp = Get-Date -Format 'yyyyMMdd_HHmmss'
$log = Join-Path $logDir ('republish_' + $stamp + '.log')

function W([string]$m,[string]$c='Gray'){ Write-Host $m -ForegroundColor $c; $m | Out-File -FilePath $log -Append -Encoding utf8 }
function Sec([string]$t){ W ''; W ('===== ' + $t + ' =====') 'Cyan' }

$OldNotesPath = $null

W ('재게시 시작: ' + (Get-Date -Format 'yyyy-MM-dd HH:mm:ss'))

Sec '[1] 기존 Publish 백업'
if (Test-Path $publishRoot) {
    $backupRoot = Join-Path $root ('Publish_backup_' + $stamp)
    Move-Item -Path $publishRoot -Destination $backupRoot -Force
    W ('  백업: ' + $backupRoot) 'Green'
    W ('  파일 수: ' + ((Get-ChildItem $backupRoot -Recurse -File).Count))
    $old = Join-Path $backupRoot 'RELEASE_NOTES_v3.1.0.md'
    if (Test-Path $old) { $OldNotesPath = $old; W '  RELEASE_NOTES 보존 대상 확인' 'Green' }
} else {
    W '  기존 Publish 없음' 'Yellow'
}


# ---- 백업 개수 제한 (최근 5개만 유지) ----
$BACKUP_LIMIT = 5
try
{
    $all = Get-ChildItem $root -Directory -Filter 'Publish_backup_*' | Sort-Object LastWriteTime -Descending
    $all | Select-Object -Skip $BACKUP_LIMIT | ForEach-Object {
        try { Remove-Item $_.FullName -Recurse -Force; W ('  오래된 백업 삭제: ' + $_.Name) 'Gray' } catch { }
    }
}
catch { }
Sec '[2] publish.ps1 실행 (SelfContained)'
if (-not (Test-Path $pubScript)) { W ('  없음: ' + $pubScript) 'Red'; exit 1 }
& powershell -ExecutionPolicy Bypass -File $pubScript 2>&1 |
    Tee-Object -FilePath $log -Append | Out-Null
if ($LASTEXITCODE -ne 0) { W ('  실패 (ExitCode=' + $LASTEXITCODE + ')') 'Red'; exit $LASTEXITCODE }
W '  [Done]' 'Green'

Sec '[3] 산출물 검증'
$exePath = Join-Path $publishDir 'OptiCore.exe'
if (-not (Test-Path $exePath)) { W ('  실패: ' + $exePath) 'Red'; exit 1 }
$exeSz = [math]::Round(((Get-Item $exePath).Length/1MB),2)
$exeT  = (Get-Item $exePath).LastWriteTime.ToString('yyyy-MM-dd HH:mm:ss')
W ('  exe: ' + $exeSz + ' MB / ' + $exeT) 'Green'
W ('  파일 수: ' + (Get-ChildItem $publishDir -Recurse -File).Count)
$pdbCount = (Get-ChildItem $publishDir -Recurse -Filter '*.pdb' -ErrorAction SilentlyContinue).Count
W ('  PDB: ' + $pdbCount + ' (기대 0)') $(if($pdbCount -eq 0){'Green'}else{'Yellow'})

Sec '[4] RELEASE_NOTES 복원 (모든 버전)'
if ($OldNotesPath -and (Test-Path $OldNotesPath)) {
    $srcDir = Split-Path $OldNotesPath -Parent
    $copied = 0
    Get-ChildItem $srcDir -Filter 'RELEASE_NOTES_*.md' -File | ForEach-Object {
        Copy-Item $_.FullName (Join-Path $publishRoot $_.Name) -Force
        $copied++
        W ('  복원: ' + $_.Name) 'Green'
    }
    if ($copied -eq 0) { W '  복원 대상 없음' 'Yellow' }
} else { W '  복원 대상 없음' 'Yellow' }

Sec '[5] zip 재생성'
if (Test-Path $zipPath) { Remove-Item $zipPath -Force }
Compress-Archive -Path $publishDir -DestinationPath $zipPath -CompressionLevel Optimal
W ('  zip: ' + [math]::Round(((Get-Item $zipPath).Length/1MB),2) + ' MB') 'Green'

Sec '[6] 최종 Publish 상태'
Get-ChildItem $publishRoot -Force | Sort-Object Name | ForEach-Object {
    $t = if ($_.PSIsContainer) { 'DIR ' } else { 'FILE' }
    $sz = if ($_.PSIsContainer) { '' } else { '  (' + [math]::Round(($_.Length/1MB),2) + ' MB)' }
    $mt = $_.LastWriteTime.ToString('yyyy-MM-dd HH:mm')
    W ('  ' + $t + ' ' + $_.Name + $sz + '  ' + $mt)
}

W ''
W ('로그: ' + $log) 'Gray'
W '재게시 완료.' 'Green'
