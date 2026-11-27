$ErrorActionPreference = 'Stop'
$f = 'C:\Users\blues\Documents\OptiCore\OptiCore.Services\Logging\LogService.cs'
$c = [IO.File]::ReadAllText($f)
$anchor = '        sb.AppendLine("[v3.0.4] 게임 부스트 고도화 + 스마트 감지 — 2026-10-05");'
if (-not $c.Contains($anchor)) { Write-Host 'FAIL anchor'; exit 1 }
$nl = [char]13 + [char]10
$ins = '        sb.AppendLine("[v3.1.0] 대규모 UI + 테마 엔진 + 원형 게이지 — 2026-10-05");' + $nl
$ins += '        sb.AppendLine("---------------------------------------------------------------------");' + $nl
$ins += '        sb.AppendLine("· 디스코드 스타일 WindowChrome 커스텀 타이틀바 (최소화/최대화/닫기)");' + $nl
$ins += '        sb.AppendLine("· 색채 조화 엔진 (HEX/RGB/HSL/HSV/CMYK + 6대 규칙 + WCAG)");' + $nl
$ins += '        sb.AppendLine("· 전문가급 색상 선택기 (Hue 스트립 + 팔레트 칩 + 공유 코드)");' + $nl
$ins += '        sb.AppendLine("· 무제한 커스텀 테마 프로필 + Base64 공유");' + $nl
$ins += '        sb.AppendLine("· 대시보드 원형 링 게이지 (ArcSegment + 0.25초 애니메이션)");' + $nl
$ins += '        sb.AppendLine("· 5대 인기 게임 프리셋 DB (LoL/VALORANT/PUBG/OW2/Lost Ark)");' + $nl
$ins += '        sb.AppendLine();' + $nl
$c = $c.Replace($anchor, $ins + $anchor)
[IO.File]::WriteAllText($f, $c, (New-Object System.Text.UTF8Encoding($false)))
Write-Host 'V5 OK'
