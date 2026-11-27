$ErrorActionPreference = 'Stop'
$f = 'C:\Users\blues\Documents\OptiCore\safe_republish.ps1'
$c = [IO.File]::ReadAllText($f, [Text.Encoding]::UTF8)

# 기존 [4] 블록을 찾아 "모든 RELEASE_NOTES 보존"으로 교체
$old = @"
Sec '[4] RELEASE_NOTES 복원'
if (`$OldNotesPath -and (Test-Path `$OldNotesPath)) {
    `$dstNotes = Join-Path `$publishRoot 'RELEASE_NOTES_v3.0.3.md'
    Copy-Item `$OldNotesPath `$dstNotes -Force
    W ('  복원: ' + `$dstNotes) 'Green'
} else { W '  복원 대상 없음' 'Yellow' }
"@
if (-not $c.Contains($old)) { Write-Host 'FAIL anchor'; exit 1 }

$new = @"
Sec '[4] RELEASE_NOTES 복원 (모든 버전)'
if (`$OldNotesPath -and (Test-Path `$OldNotesPath)) {
    `$srcDir = Split-Path `$OldNotesPath -Parent
    `$copied = 0
    Get-ChildItem `$srcDir -Filter 'RELEASE_NOTES_*.md' -File | ForEach-Object {
        Copy-Item `$_.FullName (Join-Path `$publishRoot `$_.Name) -Force
        `$copied++
        W ('  복원: ' + `$_.Name) 'Green'
    }
    if (`$copied -eq 0) { W '  복원 대상 없음' 'Yellow' }
} else { W '  복원 대상 없음' 'Yellow' }
"@

$c = $c.Replace($old, $new)
[IO.File]::WriteAllText($f, $c, (New-Object System.Text.UTF8Encoding($true)))
Write-Host 'FIX_REPUBLISH_OK'
