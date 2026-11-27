$ErrorActionPreference = 'Stop'
$f = 'C:\Users\blues\Documents\OptiCore\OptiCore.UI\App.xaml.cs'
Copy-Item $f "$f.bak_restore" -Force
$c = [IO.File]::ReadAllText($f, [Text.Encoding]::UTF8)
$enc = New-Object System.Text.UTF8Encoding($false)

$old = 'WindowRestoration.RestoreExistingInstance(GlobalConstants.WindowTitlePrefix);'
$new = 'OptiCore.Core.RestoreEvent.Signal();'
if ($c.Contains($old)) {
    $c = $c.Replace($old, $new)
    [IO.File]::WriteAllText($f, $c, $enc)
    Write-Host 'APP_RESTORE_OK'
} else {
    Write-Host 'FAIL: RestoreExistingInstance 패턴 없음'
}
