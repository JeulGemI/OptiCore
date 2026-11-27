$ErrorActionPreference = 'Stop'
$f = 'C:\Users\blues\Documents\OptiCore\OptiCore.UI\MainWindow.xaml.cs'
Copy-Item $f "$f.bak_watch" -Force
$L = [IO.File]::ReadAllLines($f)
$enc = New-Object System.Text.UTF8Encoding($false)

$s = -1
for ($i = 0; $i -lt $L.Count; $i++) {
    if ($L[$i] -match 'private (void|async void) OnWatchTick') { $s = $i; break }
}
if ($s -lt 0) { Write-Host 'FAIL: OnWatchTick 없음'; exit 1 }

$depth = 0
$e = -1
for ($i = $s; $i -lt $L.Count; $i++) {
    foreach ($ch in $L[$i].ToCharArray()) {
        if ($ch -eq [char]123) { $depth++ }
        elseif ($ch -eq [char]125) { $depth-- }
    }
    if ($depth -eq 0 -and $i -gt $s) { $e = $i; break }
}
if ($e -lt 0) { Write-Host 'FAIL: 끝 없음'; exit 1 }
Write-Host "OnWatchTick: $s ~ $e"

$newBody = @(
    '    private async void OnWatchTick()',
    '    {',
    '        if (_isWatchPausedManually) return;',
    '',
    '        if (_activeSession is not null)',
    '        {',
    '            var alwaysCleanNames = _settings.ProcessTags',
    '                .Where(kv => kv.Value == ProcessTag.AlwaysClean)',
    '                .Select(kv => kv.Key)',
    '                .ToList();',
    '',
    '            GameBoostPollResult? result;',
    '            try { result = _activeSession.Poll(alwaysCleanNames); }',
    '            catch { result = null; }',
    '',
    '            if (result is null) { RefreshGameEngineStatus(); return; }',
    '            if (result.PendingExit) { RefreshGameEngineStatus(); return; }',
    '            if (result.StopResult is not null)',
    '            {',
    '                HandleSessionStopped(result.StopResult, manual: false);',
    '                return;',
    '            }',
    '        }',
    '',
    '        if (!_alwaysWatchEnabled) return;',
    '        if (_activeSession is not null) return;',
    '',
    '        // v3.1.0: 프로세스 열거 백그라운드 이관 (UI 프리즈 방지)',
    '        (int Pid, string Name, GameProfile Profile)? match = null;',
    '        try',
    '        {',
    '            match = await System.Threading.Tasks.Task.Run(',
    '                () => _profileManager.FindRunningProfile());',
    '        }',
    '        catch { match = null; }',
    '',
    '        if (match is not null)',
    '        {',
    '            var (pid, name, profile) = match.Value;',
    '            StartSessionFromProfile(pid, name, profile);',
    '            return;',
    '        }',
    '',
    '        // v3.0.4: 신규 게임 스마트 감지 (백그라운드)',
    '        try',
    '        {',
    '            var registered = new HashSet<string>(',
    '                _profileManager.All.Select(p => p.ExeName),',
    '                StringComparer.OrdinalIgnoreCase);',
    '            var offeredSnapshot = new HashSet<string>(_offeredExeNames, StringComparer.OrdinalIgnoreCase);',
    '',
    '            var detected = await System.Threading.Tasks.Task.Run(',
    '                () => _gameDetectionService.TryDetect(registered, offeredSnapshot));',
    '',
    '            if (detected is not null)',
    '            {',
    '                _offeredExeNames.Add(detected.ExeName);',
    '                _ = PromptRegisterNewGameAsync(detected);',
    '            }',
    '        }',
    '        catch { }',
    '    }'
)
$L = @($L[0..($s-1)]) + $newBody + @($L[($e+1)..($L.Count-1)])
[IO.File]::WriteAllLines($f, $L, $enc)
Write-Host 'WATCHTICK_OK'
