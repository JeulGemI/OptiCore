# OptiCore 버그 패치 #1 (C1~C5, H1~H3)
[Console]::OutputEncoding = [System.Text.Encoding]::UTF8
$ErrorActionPreference = 'Stop'
$utf8Bom = New-Object System.Text.UTF8Encoding($true)
$root = 'C:\Users\blues\Documents\OptiCore'
$stamp = Get-Date -Format 'yyyyMMdd_HHmmss'

function Patch([string]$relPath, [string]$label, [scriptblock]$fixer) {
    $path = Join-Path $root $relPath
    Write-Host ''
    Write-Host ('[' + $label + '] ' + $relPath) -ForegroundColor Cyan
    if (-not (Test-Path $path)) { Write-Host '  파일 없음' -ForegroundColor Red; return $false }
    $backup = $path + '.bak_' + $stamp
    Copy-Item $path $backup -Force
    Write-Host ('  백업: ' + (Split-Path $backup -Leaf)) -ForegroundColor Gray
    $content = Get-Content $path -Raw -Encoding utf8
    $result = & $fixer $content
    if ($null -eq $result) { Write-Host '  패턴 없음 또는 이미 적용됨' -ForegroundColor Yellow; return $false }
    [System.IO.File]::WriteAllText($path, $result, $utf8Bom)
    Write-Host '  수정 완료' -ForegroundColor Green
    return $true
}

# C1. GameProfileManager — EnableQos 누락
$okC1 = Patch 'OptiCore.Services\Game\GameProfileManager.cs' 'C1' {
    param($c)
    if ($c -match 'EnableQos\s*=\s*src\.EnableQos') { return $null }
    $pattern = '(AutoRamReclaimOnExit = src\.AutoRamReclaimOnExit,)'
    $repl = '$1' + "`r`n        EnableQos = src.EnableQos,"
    return [regex]::Replace($c, $pattern, $repl, 1)
}

# C2. SettingsTab — 자동실행 초기값 반영
$okC2 = Patch 'OptiCore.UI\Views\Tabs\SettingsTab.xaml.cs' 'C2' {
    param($c)
    if ($c -match 'RefreshStartWithWindowsAsync') { return $null }
    $anchor = '            _suppressBackdropEvents = false;'
    if ($c -notmatch [regex]::Escape($anchor)) { return $null }
    $c = $c.Replace($anchor, $anchor + "`r`n`r`n            _ = RefreshStartWithWindowsAsync(mw);")
    $m = "`r`n`r`n    private async global::System.Threading.Tasks.Task RefreshStartWithWindowsAsync(MainWindow mw)`r`n    {`r`n        try { bool en = await mw.StartupService.IsAutoStartEnabledAsync(); _suppressEvents = true; try { StartWithWindowsToggle.IsChecked = en; } finally { _suppressEvents = false; } } catch { }`r`n    }`r`n"
    $i = $c.LastIndexOf('}')
    if ($i -lt 0) { return $null }
    return $c.Substring(0, $i) + $m + '}' + $c.Substring($i + 1)
}

# C3. UpdateService — zip 인식
$okC3 = Patch 'OptiCore.Services\Update\UpdateService.cs' 'C3' {
    param($c)
    if ($c -match 'IsZipFile') { return $null }
    $oldA = '    public static string? PickUpdateAsset(IReadOnlyList<ReleaseAsset> assets)'
    if ($c -notmatch [regex]::Escape($oldA)) { return $null }
    $newBody = "    public static string? PickUpdateAsset(IReadOnlyList<ReleaseAsset> assets)`r`n    {`r`n        foreach (var a in assets) if (a.Name.EndsWith(`".exe`", StringComparison.OrdinalIgnoreCase)) return a.BrowserDownloadUrl;`r`n        foreach (var a in assets) if (a.Name.EndsWith(`".zip`", StringComparison.OrdinalIgnoreCase)) return a.BrowserDownloadUrl;`r`n        foreach (var a in assets) if (a.Name.EndsWith(`".py`", StringComparison.OrdinalIgnoreCase)) return a.BrowserDownloadUrl;`r`n        return null;`r`n    }"
    $pattern = '(?s)    public static string\? PickUpdateAsset\(IReadOnlyList<ReleaseAsset> assets\)\s*\{.*?\r?\n    \}'
    $c = [regex]::Replace($c, $pattern, $newBody, 1)
    $extract = "`r`n`r`n    private static bool IsZipFile(string path)`r`n    {`r`n        try { using var fs = File.OpenRead(path); if (fs.Length < 4) return false; int b0 = fs.ReadByte(), b1 = fs.ReadByte(), b2 = fs.ReadByte(); return b0 == 0x50 && b1 == 0x4B && (b2 == 0x03 || b2 == 0x05 || b2 == 0x07); } catch { return false; }`r`n    }`r`n`r`n    private static string? ExtractExeFromZip(string zipPath)`r`n    {`r`n        try { string dir = Path.Combine(Path.GetTempPath(), `"OptiCoreUpd_`" + Guid.NewGuid().ToString(`"N`")); Directory.CreateDirectory(dir); using var ar = System.IO.Compression.ZipFile.OpenRead(zipPath); var e = ar.Entries.FirstOrDefault(x => x.Name.EndsWith(`"OptiCore.exe`", StringComparison.OrdinalIgnoreCase)); if (e is null) return null; string t = Path.Combine(dir, `"OptiCore.exe`"); e.ExtractToFile(t, overwrite: true); return t; } catch { return null; }`r`n    }`r`n"
    $i = $c.LastIndexOf('}')
    if ($i -lt 0) { return $null }
    $c = $c.Substring(0, $i) + $extract + '}' + $c.Substring($i + 1)
    $oldApply = '            await File.WriteAllBytesAsync(tmpPath, content, ct).ConfigureAwait(false);'
    if ($c -notmatch [regex]::Escape($oldApply)) { return $null }
    $zipCheck = $oldApply + "`r`n`r`n            if (IsZipFile(tmpPath))`r`n            {`r`n                string? ex = await Task.Run(() => ExtractExeFromZip(tmpPath), ct).ConfigureAwait(false);`r`n                if (string.IsNullOrEmpty(ex) || !File.Exists(ex)) { try { File.Delete(tmpPath); } catch { } return (false, `"ZIP 안에 OptiCore.exe가 없습니다.`"); }`r`n                try { File.Delete(tmpPath); } catch { }`r`n                tmpPath = ex;`r`n            }"
    return $c.Replace($oldApply, $zipCheck)
}

# C4. SoundService — SND_NOSTOP 제거
$okC4 = Patch 'OptiCore.Services\Audio\SoundService.cs' 'C4' {
    param($c)
    if ($c -match 'SND_ASYNC\s*=\s*0x0001') { return $null }
    $old = '    private const uint SND_NOSTOP = 0x0010;'
    if ($c -notmatch [regex]::Escape($old)) { return $null }
    $c = $c.Replace($old, $old + "`r`n    private const uint SND_ASYNC = 0x0001;")
    $oldCall = 'PlaySound(ptr, IntPtr.Zero, SND_MEMORY | SND_NODEFAULT | SND_NOSTOP);'
    if ($c -notmatch [regex]::Escape($oldCall)) { return $null }
    return $c.Replace($oldCall, 'PlaySound(ptr, IntPtr.Zero, SND_MEMORY | SND_NODEFAULT | SND_ASYNC);')
}

# C5. HotkeyFilter — _hotkeyId 초기화
$okC5 = Patch 'OptiCore.UI\Hotkey\HotkeyFilter.cs' 'C5' {
    param($c)
    if ($c -match '_hotkeyId = hotkeyId;\s*\r?\n\s*var helper') { return $null }
    $oldA = '        _onHotkeyPressed = onHotkeyPressed ?? throw new ArgumentNullException(nameof(onHotkeyPressed));'
    $oldB = "        _source?.AddHook(WndProc);`r`n        _hotkeyId = hotkeyId;"
    if ($c -notmatch [regex]::Escape($oldA)) { return $null }
    if ($c -notmatch [regex]::Escape($oldB)) { return $null }
    $c = $c.Replace($oldA, $oldA + "`r`n        _hotkeyId = hotkeyId;")
    return $c.Replace($oldB, '        _source?.AddHook(WndProc);')
}

# H1. HardwareMonitor.PollInterval 재가동
$okH1 = Patch 'OptiCore.Services\Hardware\HardwareMonitor.cs' 'H1' {
    param($c)
    if ($c -match 'RestartLoopAsync') { return $null }
    $old = '            lock (_syncRoot) _pollInterval = normalized;'
    if ($c -notmatch [regex]::Escape($old)) { return $null }
    $new = '            bool restart;' + "`r`n" + '            lock (_syncRoot) { if (_pollInterval == normalized) return; _pollInterval = normalized; restart = _loopTask is not null && !_loopTask.IsCompleted; }' + "`r`n" + '            if (restart) { _ = RestartLoopAsync(); }'
    $c = $c.Replace($old, $new)
    $helper = "`r`n`r`n    private async Task RestartLoopAsync() { try { await StopAsync().ConfigureAwait(false); } catch { } try { Start(); } catch { } }`r`n"
    $i = $c.LastIndexOf('}')
    return $c.Substring(0, $i) + $helper + '}' + $c.Substring($i + 1)
}

# H2. OverlayWindowManager.HideAll 이벤트
$okH2 = Patch 'OptiCore.UI\Services\Overlay\OverlayWindowManager.cs' 'H2' {
    param($c)
    if ($c -match 'changedKinds') { return $null }
    $old = "            VisibilityChanged?.Invoke(this, OverlayKind.Osd);"
    if ($c -notmatch [regex]::Escape($old)) { return $null }
    return $c.Replace($old, '')
}

# H3. TrayService Icon Dispose
$okH3 = Patch 'OptiCore.UI\Services\TrayService.cs' 'H3' {
    param($c)
    if ($c -match '_currentIcon') { return $null }
    $oldF = '    private NotifyIcon? _notifyIcon;'
    if ($c -notmatch [regex]::Escape($oldF)) { return $null }
    $c = $c.Replace($oldF, $oldF + "`r`n    private Icon? _currentIcon;")
    $oldS = '        var icon = TryLoadIcon();'
    if ($c -notmatch [regex]::Escape($oldS)) { return $null }
    $c = $c.Replace($oldS, $oldS + "`r`n        _currentIcon = icon;")
    $oldD = '            _notifyIcon = null;' + "`r`n" + '        }'
    if ($c -notmatch [regex]::Escape($oldD)) { return $null }
    return $c.Replace($oldD, $oldD + "`r`n" + '        if (_currentIcon is not null && !ReferenceEquals(_currentIcon, SystemIcons.Application)) { try { _currentIcon.Dispose(); } catch { } }' + "`r`n" + '        _currentIcon = null;')
}

Write-Host ''
Write-Host '=============================================================' -ForegroundColor Green
Write-Host ' 버그 패치 #1 결과' -ForegroundColor Green
Write-Host '=============================================================' -ForegroundColor Green
Write-Host ('  C1 EnableQos:               ' + $okC1)
Write-Host ('  C2 자동실행 초기값:         ' + $okC2)
Write-Host ('  C3 zip 인식:                ' + $okC3)
Write-Host ('  C4 SND_ASYNC:               ' + $okC4)
Write-Host ('  C5 _hotkeyId 초기화:        ' + $okC5)
Write-Host ('  H1 PollInterval 재가동:     ' + $okH1)
Write-Host ('  H2 HideAll 이벤트:          ' + $okH2)
Write-Host ('  H3 Icon Dispose:            ' + $okH3)
