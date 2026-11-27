$ErrorActionPreference = 'Stop'
$f = 'C:\Users\blues\Documents\OptiCore\OptiCore.Services\Game\GameBoostSession.cs'
$L = [IO.File]::ReadAllLines($f)

# --- A. 필드 추가 (이미 있으면 skip) ---
$hasA = $false
foreach ($line in $L) { if ($line -match '_ioThrottler\s*=\s*new') { $hasA = $true; break } }
if (-not $hasA) {
    for ($i = 0; $i -lt $L.Count; $i++) {
        if ($L[$i].Trim() -eq 'private bool _disposed;') {
            $ins = @(
                '    private readonly BackgroundIoThrottler _ioThrottler = new();',
                '    private readonly NotificationBlocker _notificationBlocker = new();',
                ''
            )
            $L = @($L[0..($i-1)]) + $ins + @($L[$i..($L.Count-1)])
            Write-Host 'A: 필드 추가됨'
            break
        }
    }
} else {
    Write-Host 'A: 이미 적용'
}

# --- B. Start 블록 교체 ---
$startIdx = -1
for ($i = 0; $i -lt $L.Count; $i++) {
    if ($L[$i] -like '*---- 4) 백그라운드 동결 ----*') { $startIdx = $i; break }
}
if ($startIdx -ge 0) {
    $endIdx = -1
    for ($i = $startIdx + 1; $i -lt $L.Count; $i++) {
        if ($L[$i] -like '*---- 5) 1ms 타이머 ----*') { $endIdx = $i; break }
    }
    if ($endIdx -gt $startIdx) {
        $newBlock = @(
            '        // ---- 4) 백그라운드 I/O 억제 (v3.0.4) ----',
            '        if (prof.ThrottleBackgroundIo)',
            '        {',
            '            var targets = opt.EffectiveBackgroundApps;',
            '            var (ioCount, ioNotes) = _ioThrottler.Begin(targets, new HashSet<int> { pid });',
            '            if (ioCount > 0) notes.Add("I/O 억제: " + ioCount + "개 프로세스");',
            '            notes.AddRange(ioNotes.Take(5));',
            '        }',
            '',
            '        // ---- 4-1) Windows 알림 차단 (v3.0.4) ----',
            '        if (prof.BlockWindowsNotifications)',
            '        {',
            '            if (_notificationBlocker.Begin())',
            '            {',
            '                notes.Add("윈도우 알림 차단 적용");',
            '            }',
            '        }',
            ''
        )
        $L = @($L[0..($startIdx-1)]) + $newBlock + @($L[$endIdx..($L.Count-1)])
        Write-Host 'B: Start 블록 교체됨'
    } else {
        Write-Host 'B: end 마커 못 찾음'
    }
} else {
    Write-Host 'B: 이미 적용 또는 시작 마커 없음'
}

# --- C. Stop 블록 교체 ---
$stopStart = -1
for ($i = 0; $i -lt $L.Count; $i++) {
    if ($L[$i] -like '*---- 3) 동결 해동*') { $stopStart = $i; break }
}
if ($stopStart -ge 0) {
    $stopEnd = -1
    for ($i = $stopStart + 1; $i -lt $L.Count; $i++) {
        if ($L[$i].Trim() -eq 'notes.AddRange(thawNotes.Take(5));') { $stopEnd = $i; break }
    }
    if ($stopEnd -gt $stopStart) {
        $newStop = @(
            '        // ---- 3) I/O 억제 해제 + 알림 차단 해제 (v3.0.4) ----',
            '        int resumed = _ioThrottler.End();',
            '        if (resumed > 0) notes.Add("I/O 우선순위 원복: " + resumed + "개");',
            '        if (_notificationBlocker.IsActive)',
            '        {',
            '            if (_notificationBlocker.End()) notes.Add("윈도우 알림 차단 해제");',
            '        }'
        )
        $L = @($L[0..($stopStart-1)]) + $newStop + @($L[($stopEnd+1)..($L.Count-1)])
        Write-Host 'C: Stop 블록 교체됨'
    } else {
        Write-Host 'C: end 마커 못 찾음'
    }
} else {
    Write-Host 'C: 이미 적용 또는 시작 마커 없음'
}

[IO.File]::WriteAllLines($f, $L, (New-Object System.Text.UTF8Encoding($false)))
Write-Host 'GBS2_DONE'
