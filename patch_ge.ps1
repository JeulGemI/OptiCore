$ErrorActionPreference = 'Stop'
$f = 'C:\Users\blues\Documents\OptiCore\OptiCore.UI\Views\Tabs\GameEngineTab.xaml.cs'
Copy-Item $f "$f.bak_v304" -Force
$c = [IO.File]::ReadAllText($f)

$c = $c.Replace('                if (p.FreezeBackground) flags.Add("백그라운드동결");',
    '                if (p.ThrottleBackgroundIo) flags.Add("I/O억제");' + "`r`n" +
    '                if (p.BlockWindowsNotifications) flags.Add("알림차단");')

[IO.File]::WriteAllText($f, $c, (New-Object System.Text.UTF8Encoding($false)))
Write-Host 'GE_OK'
