# SettingsTab.xaml.cs 에 OnStartWithWindowsChanged 핸들러 추가 (v2 - $utf8Bom 내부 정의)
[Console]::OutputEncoding = [System.Text.Encoding]::UTF8
$ErrorActionPreference = 'Stop'

# ★ 별도 프로세스이므로 인코딩을 스크립트 내부에서 재정의
$utf8Bom = New-Object System.Text.UTF8Encoding($true)

$root = 'C:\Users\blues\Documents\OptiCore'
$target = Join-Path $root 'OptiCore.UI\Views\Tabs\SettingsTab.xaml.cs'

if (-not (Test-Path $target)) { Write-Host ('없음: ' + $target) -ForegroundColor Red; exit 1 }

# 1) 백업
$stamp = Get-Date -Format 'yyyyMMdd_HHmmss'
$backup = $target + '.bak_' + $stamp
Copy-Item $target $backup -Force
Write-Host ('백업: ' + $backup) -ForegroundColor Gray

# 2) 중복 방지
$content = Get-Content $target -Raw -Encoding utf8
if ($content -match 'OnStartWithWindowsChanged') {
    Write-Host '이미 핸들러 존재. 중단.' -ForegroundColor Yellow
    exit 0
}

# 3) 삽입할 C# 메서드 (기존 OnToastDurationChanged 패턴 준수)
$methodLines = @(
    ''
    '    private async void OnStartWithWindowsChanged(object sender, RoutedEventArgs e)'
    '    {'
    '        try'
    '        {'
    '            if (_suppressEvents || _mainWindow is null) return;'
    '            bool isOn = StartWithWindowsToggle.IsChecked == true;'
    '            var (ok, _) = isOn'
    '                ? await _mainWindow.StartupService.EnableAutoStartAsync()'
    '                : await _mainWindow.StartupService.DisableAutoStartAsync();'
    '            if (ok)'
    '            {'
    '                _mainWindow.Settings.StartWithWindows = isOn;'
    '                _mainWindow.SaveSettings();'
    '            }'
    '        }'
    '        catch { }'
    '    }'
    ''
)
$methodText = ($methodLines -join "`r`n")

# 4) 마지막 '}' (클래스 닫는 중괄호) 앞에 삽입
$idx = $content.LastIndexOf('}')
if ($idx -lt 0) { Write-Host '클래스 닫는 중괄호를 찾지 못함' -ForegroundColor Red; exit 1 }

$before = $content.Substring(0, $idx)
$after  = $content.Substring($idx)
if (-not $before.EndsWith("`n")) { $before += "`r`n" }

$newContent = $before + $methodText + $after

# 5) 저장 (UTF-8 BOM)
[System.IO.File]::WriteAllText($target, $newContent, $utf8Bom)

Write-Host ''
Write-Host ('수정 완료: ' + $target) -ForegroundColor Green
Write-Host ''

# 6) 검증: 마지막 30행
Write-Host '=== 파일 마지막 30행 ===' -ForegroundColor Cyan
$all = Get-Content $target -Encoding utf8
$start = [Math]::Max(0, $all.Count - 30)
for ($i = $start; $i -lt $all.Count; $i++) {
    Write-Host ('  ' + ($i+1).ToString().PadLeft(4) + ': ' + $all[$i])
}

# 7) 카운트 검증
$final = Get-Content $target -Raw -Encoding utf8
$n = ([regex]::Matches($final, 'OnStartWithWindowsChanged')).Count
Write-Host ''
Write-Host ('OnStartWithWindowsChanged 등장 횟수 = ' + $n + ' (기대 1)') $(if($n -eq 1){'Green'}else{'Yellow'})