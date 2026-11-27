# OptiCore 컨텍스트 팩 v2 (읽기 전용)
[Console]::OutputEncoding = [System.Text.Encoding]::UTF8
$ErrorActionPreference = 'Stop'

# ★ 별도 프로세스 실행이므로 인코딩 재정의
$utf8Bom = New-Object System.Text.UTF8Encoding($true)

$root = 'C:\Users\blues\Documents\OptiCore'
$stamp = Get-Date -Format 'yyyyMMdd_HHmmss'
$outFile = Join-Path $root ('OptiCore_context_' + $stamp + '.txt')
$sb = New-Object System.Text.StringBuilder

function Add([string]$text) { [void]$sb.AppendLine($text) }

# 제외 규칙
$excludePatterns = @(
    '\\obj\\', '\\bin\\', '\\.vs\\', '\\Publish\\', '\\Publish_backup_',
    '\\logs\\', '\\packages\\', '\\.git\\'
)
function IsExcluded([string]$p) {
    foreach ($e in $excludePatterns) { if ($p -match $e) { return $true } }
    return $false
}

$exts = @('.cs','.xaml','.csproj','.slnx','.json','.md','.ps1','.bat','.props','.targets','.config','.resx')
$maxLines = 4000
$keepHead = 2000
$keepTail = 1000

Add '# OptiCore 컨텍스트 팩'
Add ('# 생성: ' + (Get-Date -Format 'yyyy-MM-dd HH:mm:ss'))
Add ('# 루트: ' + $root)
Add ('# 상한: 파일당 ' + $maxLines + '줄')
Add ''

# 1) 파일 트리
Add '## 1. 파일 트리 (obj/bin/.vs/Publish/logs 제외)'
Add '```'
$all = Get-ChildItem $root -Recurse -File -Force -ErrorAction SilentlyContinue |
       Where-Object { -not (IsExcluded $_.FullName) -and ($exts -contains $_.Extension) }
foreach ($f in $all | Sort-Object FullName) {
    Add ('  ' + $f.FullName.Substring($root.Length).TrimStart('\'))
}
Add '```'
Add ('총 ' + $all.Count + '개 파일')
Add ''

# 2) 파일 내용
Add '## 2. 파일 내용'
Add ''
$totalLines = 0
foreach ($f in $all | Sort-Object FullName) {
    $rel = $f.FullName.Substring($root.Length).TrimStart('\')
    $lines = @(Get-Content $f.FullName -Encoding utf8 -ErrorAction SilentlyContinue)
    $cnt = $lines.Count
    $totalLines += $cnt
    Add ('===== ' + $rel + ' (' + $cnt + '줄) =====')
    if ($cnt -le $maxLines) {
        foreach ($l in $lines) { Add $l }
    } else {
        for ($i = 0; $i -lt $keepHead; $i++) { Add $lines[$i] }
        Add ('... [생략 ' + ($cnt - $keepHead - $keepTail) + '줄] ...')
        for ($i = $cnt - $keepTail; $i -lt $cnt; $i++) { Add $lines[$i] }
    }
    Add ''
}

# 3) 저장
[System.IO.File]::WriteAllText($outFile, $sb.ToString(), $utf8Bom)

# 4) 검증
$info = Get-Item $outFile
$sizeKb = [math]::Round(($info.Length / 1KB), 1)
$sizeMb = [math]::Round(($info.Length / 1MB), 2)

# 5) 클립보드 (실패해도 계속)
$clipOk = $false
try { Set-Clipboard -Value $sb.ToString(); $clipOk = $true } catch { $clipOk = $false }

Write-Host ''
Write-Host '=============================================================' -ForegroundColor Green
Write-Host ' 컨텍스트 팩 v2 생성 완료' -ForegroundColor Green
Write-Host '=============================================================' -ForegroundColor Green
Write-Host ''
Write-Host ('  파일 수:   ' + $all.Count) -ForegroundColor Cyan
Write-Host ('  원본 줄수: ' + $totalLines)
Write-Host ('  결과 크기: ' + $sizeKb + ' KB (' + $sizeMb + ' MB)')
Write-Host ('  결과 파일: ' + $outFile) -ForegroundColor Cyan
if ($clipOk) {
    Write-Host '  클립보드:  복사 완료 (Ctrl+V)' -ForegroundColor Green
} else {
    Write-Host '  클립보드:  복사 실패 (파일로 사용)' -ForegroundColor Yellow
}
Write-Host ''
Write-Host '  다음: 이 채팅에 Ctrl+V 로 붙여넣기' -ForegroundColor Yellow
Write-Host ''