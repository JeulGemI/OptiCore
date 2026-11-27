$ErrorActionPreference = 'Stop'
$f = 'C:\Users\blues\Documents\OptiCore\OptiCore.Services\Logging\LogService.cs'
Copy-Item $f "$f.bak_v302" -Force
$c = [IO.File]::ReadAllText($f)
$anchor = '        sb.AppendLine("[v3.0.1] 버그픽스 — 2026-10-03");'
if (-not $c.Contains($anchor)) { Write-Host 'FAIL anchor'; exit 1 }
$nl = [char]13 + [char]10
$ins = '        sb.AppendLine("[v3.0.2] 자동 업데이트 재설계 + zip 지원 — 2026-10-03");' + $nl
$ins += '        sb.AppendLine("---------------------------------------------------------------------");' + $nl
$ins += '        sb.AppendLine("· 자동 업데이트 자기 교체 실패 수정 (외부 PowerShell 헬퍼 분리 기동)");' + $nl
$ins += '        sb.AppendLine("· .zip 배포 자산 인식 + 자동 추출 (PickUpdateAsset 듀얼 지원)");' + $nl
$ins += '        sb.AppendLine("· 시작 시 업데이트 안내 팝업 (지금 업데이트 / 나중에 / 다시는 표시하지 않음)");' + $nl
$ins += '        sb.AppendLine("· 건너뛴 버전 자동 초기화 (신규 버전 발견 시 팝업 재표시)");' + $nl
$ins += '        sb.AppendLine();' + $nl
$c = $c.Replace($anchor, $ins + $anchor)
[IO.File]::WriteAllText($f, $c, (New-Object System.Text.UTF8Encoding($false)))
Write-Host 'V4 OK'
