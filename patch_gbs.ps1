$ErrorActionPreference = 'Stop'
$f = 'C:\Users\blues\Documents\OptiCore\OptiCore.Services\Game\GameBoostSession.cs'
Copy-Item $f "$f.bak_v304" -Force
$c = [IO.File]::ReadAllText($f, [Text.Encoding]::UTF8)
$nl = if ($c.Contains([char]13 + [char]10)) { [char]13 + [char]10 } else { [char]10 }
Write-Host ("LineEnding: " + $(if ($nl.Length -eq 2) { 'CRLF' } else { 'LF' }))

# A. 필드 추가
$anchorA = '    private bool _disposed;'
$newA = '    private readonly BackgroundIoThrottler _ioThrottler = new();' + $nl + '    private readonly NotificationBlocker _notificationBlocker = new();' + $nl + $nl + $anchorA
if (-not $c.Contains($anchorA)) { Write-Host 'FAIL A'; exit 1 }
$c = $c.Replace($anchorA, $newA)

# B. Start 메서드 동결 블록 교체
$oldB = '        // ---- 4) 백그라운드 동결 ----' + $nl +
        '        if (prof.FreezeBackground)' + $nl +
        '        {' + $nl +
        '            var targets = opt.EffectiveBackgroundApps;' + $nl +
        '            var (frozen, freezeNotes) = FreezeBackgroundApps(targets, new HashSet<int> { pid });' + $nl +
        '            _state.Frozen = frozen;' + $nl +
        '            if (frozen.Count > 0) notes.Add("동결: " + frozen.Count + "개 프로세스");' + $nl +
        '            notes.AddRange(freezeNotes.Take(5));' + $nl +
        '        }'
if (-not $c.Contains($oldB)) { Write-Host 'FAIL B'; exit 1 }
$newB = '        // ---- 4) 백그라운드 I/O 억제 (v3.0.4) ----' + $nl +
        '        if (prof.ThrottleBackgroundIo)' + $nl +
        '        {' + $nl +
        '            var targets = opt.EffectiveBackgroundApps;' + $nl +
        '            var (ioCount, ioNotes) = _ioThrottler.Begin(targets, new HashSet<int> { pid });' + $nl +
        '            if (ioCount > 0) notes.Add("I/O 억제: " + ioCount + "개 프로세스");' + $nl +
        '            notes.AddRange(ioNotes.Take(5));' + $nl +
        '        }' + $nl + $nl +
        '        // ---- 4-1) Windows 알림 차단 (v3.0.4) ----' + $nl +
        '        if (prof.BlockWindowsNotifications)' + $nl +
        '        {' + $nl +
        '            if (_notificationBlocker.Begin())' + $nl +
        '            {' + $nl +
        '                notes.Add("윈도우 알림 차단 적용");' + $nl +
        '            }' + $nl +
        '        }'
$c = $c.Replace($oldB, $newB)

# C. StopInternal 해동 블록 교체
$oldC = '        // ---- 3) 동결 해동 + 유휴 페이지 정돈 ----' + $nl +
        '        var (resumed, thawNotes) = ThawProcesses(_state.Frozen);' + $nl +
        '        foreach (var item in _state.Frozen)' + $nl +
        '        {' + $nl +
        '            try { MemoryPurger.EmptyWorkingSet(item.Pid); } catch { /* 무시 */ }' + $nl +
        '        }' + $nl +
        '        _state.Frozen = new List<FrozenProcess>();' + $nl +
        '        notes.AddRange(thawNotes.Take(5));'
if (-not $c.Contains($oldC)) { Write-Host 'FAIL C'; exit 1 }
$newC = '        // ---- 3) I/O 억제 해제 + 알림 차단 해제 (v3.0.4) ----' + $nl +
        '        int resumed = _ioThrottler.End();' + $nl +
        '        if (resumed > 0) notes.Add("I/O 우선순위 원복: " + resumed + "개");' + $nl +
        '        if (_notificationBlocker.IsActive)' + $nl +
        '        {' + $nl +
        '            if (_notificationBlocker.End()) notes.Add("윈도우 알림 차단 해제");' + $nl +
        '        }'
$c = $c.Replace($oldC, $newC)

[IO.File]::WriteAllText($f, $c, (New-Object System.Text.UTF8Encoding($false)))
Write-Host 'GBS_OK'
