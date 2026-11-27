$ErrorActionPreference = 'Stop'
$f = 'C:\Users\blues\Documents\OptiCore\OptiCore.UI\MainWindow.xaml.cs'
Copy-Item $f "$f.bak_v304" -Force
$L = [IO.File]::ReadAllLines($f)
$enc = New-Object System.Text.UTF8Encoding($false)

# --- A. 필드 추가 (TweakService 필드 다음) ---
$fIdx = -1
for ($i = 0; $i -lt $L.Count; $i++) {
    if ($L[$i] -match 'private readonly TweakService _tweakService;') { $fIdx = $i; break }
}
if ($fIdx -ge 0) {
    $hasField = $false
    foreach ($line in $L) { if ($line -match '_gameDetectionService') { $hasField = $true; break } }
    if (-not $hasField) {
        $ins = @(
            '    private readonly GameDetectionService _gameDetectionService = new();',
            '    private readonly HashSet<string> _offeredExeNames = new(StringComparer.OrdinalIgnoreCase);'
        )
        $L = @($L[0..$fIdx]) + $ins + @($L[($fIdx+1)..($L.Count-1)])
        Write-Host 'A: 필드 추가'
    } else {
        Write-Host 'A: 이미 적용'
    }
} else {
    Write-Host 'A: 필드 앵커 없음'
}

# --- B. OnWatchTick 끝 매칭 블록 교체 ---
$s = -1
for ($i = 0; $i -lt $L.Count; $i++) {
    if ($L[$i].Trim() -eq 'var match = _profileManager.FindRunningProfile();') { $s = $i; break }
}
if ($s -lt 0) { Write-Host 'B: start 없음' } else {
    $e = -1
    for ($i = $s; $i -lt $L.Count; $i++) {
        if ($L[$i].Trim() -eq '}' -and ($i - $s) -gt 3) {
            $e = $i
            break
        }
    }
    if ($e -gt $s) {
        $newBlock = @(
            '        var match = _profileManager.FindRunningProfile();',
            '        if (match is not null)',
            '        {',
            '            var (pid, name, profile) = match.Value;',
            '            StartSessionFromProfile(pid, name, profile);',
            '            return;',
            '        }',
            '',
            '        // v3.0.4: 신규 게임 스마트 감지 + 등록 제안',
            '        try',
            '        {',
            '            var registered = new HashSet<string>(_profileManager.All.Select(p => p.ExeName), StringComparer.OrdinalIgnoreCase);',
            '            var detected = _gameDetectionService.TryDetect(registered, _offeredExeNames);',
            '            if (detected is not null)',
            '            {',
            '                _offeredExeNames.Add(detected.ExeName);',
            '                _ = PromptRegisterNewGameAsync(detected);',
            '            }',
            '        }',
            '        catch { }'
        )
        $L = @($L[0..($s-1)]) + $newBlock + @($L[($e)..($L.Count-1)])
        Write-Host 'B: OnWatchTick 교체'
    } else {
        Write-Host 'B: end 못 찾음'
    }
}

# --- C. PromptRegisterNewGameAsync 메서드 (클래스 끝 } 앞) ---
$endIdx = -1
for ($i = $L.Count - 1; $i -ge 0; $i--) { if ($L[$i].Trim() -eq '}') { $endIdx = $i; break } }
if ($endIdx -lt 0) { Write-Host 'C: 클래스 끝 없음' } else {
    $hasMethod = $false
    foreach ($line in $L) { if ($line -match 'PromptRegisterNewGameAsync') { $hasMethod = $true; break } }
    if (-not $hasMethod) {
        $methods = @(
            '',
            '    // =================================================================',
            '    // [v3.0.4] 신규 게임 등록 제안',
            '    // =================================================================',
            '    private async System.Threading.Tasks.Task PromptRegisterNewGameAsync(DetectedGame dg)',
            '    {',
            '        try',
            '        {',
            '            var result = await Dispatcher.InvokeAsync(() =>',
            '            {',
            '                try',
            '                {',
            '                    return OptiCoreDialog.ShowConfirm(this,',
            '                        "새로운 게임 감지",',
            '                        dg.DisplayName + "이(가) 실행되었습니다. 게임 부스트 프로필에 등록하고 최적화를 적용하시겠습니까?");',
            '                }',
            '                catch { return System.Windows.MessageBoxResult.No; }',
            '            });',
            '',
            '            if (result != System.Windows.MessageBoxResult.Yes) return;',
            '',
            '            var profile = new GameProfile',
            '            {',
            '                ExeName = dg.ExeName,',
            '                DisplayName = dg.DisplayName,',
            '                Enabled = true,',
            '                HighPerformancePower = true,',
            '                Timer1Ms = true,',
            '                ThrottleBackgroundIo = true,',
            '                BlockWindowsNotifications = true,',
            '                AutoRamReclaimOnExit = true,',
            '            };',
            '            await _profileManager.AddAsync(profile);',
            '            AddHistoryEntry("[게임감지] 신규 프로필 등록: " + dg.ExeName);',
            '        }',
            '        catch { }',
            '    }'
        )
        $L = @($L[0..($endIdx-1)]) + $methods + @($L[$endIdx..($L.Count-1)])
        Write-Host 'C: 메서드 삽입'
    } else {
        Write-Host 'C: 이미 적용'
    }
}

[IO.File]::WriteAllLines($f, $L, $enc)
Write-Host 'DETECT_PATCH_DONE'
