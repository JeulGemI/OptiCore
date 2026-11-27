$ErrorActionPreference = 'Stop'
$f = 'C:\Users\blues\Documents\OptiCore\OptiCore.Services\Update\UpdateService.cs'
Copy-Item $f "$f.bak_1e" -Force
$c = [IO.File]::ReadAllText($f)
$c = $c.Replace('System.IO.Compression.ZipFile', 'global::System.IO.Compression.ZipFile')
$c = $c.Replace('System.IO.Path.Combine', 'global::System.IO.Path.Combine')
$c = $c.Replace('System.IO.Path.GetTempPath', 'global::System.IO.Path.GetTempPath')
$c = $c.Replace('new System.Diagnostics.ProcessStartInfo', 'new global::System.Diagnostics.ProcessStartInfo')
$c = $c.Replace('System.Diagnostics.Process.Start', 'global::System.Diagnostics.Process.Start')
[IO.File]::WriteAllText($f, $c, (New-Object System.Text.UTF8Encoding($false)))
Write-Host '1e-Fix OK'
