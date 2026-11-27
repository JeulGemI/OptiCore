$ErrorActionPreference = 'Stop'
$f = 'C:\Users\blues\Documents\OptiCore\OptiCore.UI\Views\Dialogs\GameProfileDialog.xaml.cs'
Copy-Item $f "$f.bak_v304" -Force
$c = [IO.File]::ReadAllText($f)

# 생성자: CbFreeze → CbThrottleIo + CbBlockNotif
$c = $c.Replace('        CbFreeze.IsChecked = profile.FreezeBackground;',
    '        CbThrottleIo.IsChecked = profile.ThrottleBackgroundIo;' + "`r`n" +
    '        CbBlockNotif.IsChecked = profile.BlockWindowsNotifications;')

# GetProfile: FreezeBackground → 새 2개
$c = $c.Replace('            FreezeBackground = CbFreeze.IsChecked == true,',
    '            ThrottleBackgroundIo = CbThrottleIo.IsChecked == true,' + "`r`n" +
    '            BlockWindowsNotifications = CbBlockNotif.IsChecked == true,')

[IO.File]::WriteAllText($f, $c, (New-Object System.Text.UTF8Encoding($false)))
Write-Host 'GPD_CS_OK'
