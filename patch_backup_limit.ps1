$ErrorActionPreference = 'Stop'
$f = 'C:\Users\blues\Documents\OptiCore\safe_republish.ps1'
Copy-Item $f "$f.bak_limit" -Force
$L = [IO.File]::ReadAllLines($f)
$enc = New-Object System.Text.UTF8Encoding($true)

$hasLimit = $false
foreach ($line in $L) { if ($line -match 'BACKUP_LIMIT') { $hasLimit = $true; break } }
if ($hasLimit) { Write-Host '이미 적용'; exit 0 }

# [1] 블록 뒤에 백업 정리 로직 삽입
$idx = -1
for ($i = 0; $i -lt $L.Count; $i++) {
    if ($L[$i] -match '^Sec .\[1\]') { $idx = $i; break }
}
if ($idx -lt 0) { Write-Host 'FAIL: Sec [1] 없음'; exit 1 }

# Sec [1] 블록의 끝 찾기 (다음 Sec [2])
$end = -1
for ($i = $idx + 1; $i -lt $L.Count; $i++) {
    if ($L[$i] -match '^Sec .\[2\]') { $end = $i - 1; break }
}
if ($end -lt 0) { Write-Host 'FAIL: Sec [2] 없음'; exit 1 }

$ins = @(
    '',
    '# ---- 백업 개수 제한 (최근 5개만 유지) ----',
    '$BACKUP_LIMIT = 5',
    'try',
    '{',
    '    $all = Get-ChildItem $root -Directory -Filter ''Publish_backup_*'' | Sort-Object LastWriteTime -Descending',
    '    $all | Select-Object -Skip $BACKUP_LIMIT | ForEach-Object {',
    '        try { Remove-Item $_.FullName -Recurse -Force; W (''  오래된 백업 삭제: '' + $_.Name) ''Gray'' } catch { }',
    '    }',
    '}',
    'catch { }'
)
$L = @($L[0..$end]) + $ins + @($L[($end+1)..($L.Count-1)])
[IO.File]::WriteAllLines($f, $L, $enc)
Write-Host 'BACKUP_LIMIT_OK'
