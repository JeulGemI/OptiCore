$ErrorActionPreference = 'Stop'
$f = 'C:\Users\blues\Documents\OptiCore\OptiCore.UI\Views\Dialogs\OptiCoreDialog.xaml.cs'
Copy-Item $f "$f.bak_bool" -Force
$c = [IO.File]::ReadAllText($f)
$c = $c.Replace('public static bool ShowInfo', 'public static MessageBoxResult ShowInfo')
$c = $c.Replace('public static bool ShowWarning', 'public static MessageBoxResult ShowWarning')
$c = $c.Replace('public static bool ShowError', 'public static MessageBoxResult ShowError')
$c = $c.Replace('public static bool ShowConfirm', 'public static MessageBoxResult ShowConfirm')
$c = $c.Replace('private static bool ShowCore', 'private static MessageBoxResult ShowCore')
$c = $c.Replace('return result == true;', 'return result == true ? MessageBoxResult.Yes : MessageBoxResult.No;')
$c = $c.Replace('return false;' + "`r`n" + '        }' + "`r`n" + '    }', 'return MessageBoxResult.No;' + "`r`n" + '        }' + "`r`n" + '    }')
[IO.File]::WriteAllText($f, $c, (New-Object System.Text.UTF8Encoding($false)))
Write-Host 'DLG OK'
