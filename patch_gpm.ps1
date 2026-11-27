$ErrorActionPreference = 'Stop'
$f = 'C:\Users\blues\Documents\OptiCore\OptiCore.Services\Game\GameProfileManager.cs'
Copy-Item $f "$f.bak_v304" -Force
$c = [IO.File]::ReadAllText($f)
$old = '        FreezeBackground = src.FreezeBackground,'
$new = '        ThrottleBackgroundIo = src.ThrottleBackgroundIo,' + "`r`n" + '        BlockWindowsNotifications = src.BlockWindowsNotifications,'
if (-not $c.Contains($old)) { Write-Host 'FAIL: old 없음'; exit 1 }
$c = $c.Replace($old, $new)
[IO.File]::WriteAllText($f, $c, (New-Object System.Text.UTF8Encoding($false)))
Write-Host 'GPM_OK'
