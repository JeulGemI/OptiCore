$ErrorActionPreference = 'Stop'
$f = 'C:\Users\blues\Documents\OptiCore\OptiCore.UI\Views\Dialogs\ColorPaletteDialog.xaml.cs'
Copy-Item $f "$f.bak_cleanup" -Force
$L = [IO.File]::ReadAllLines($f)
$enc = New-Object System.Text.UTF8Encoding($false)

$s = -1
for ($i = 0; $i -lt $L.Count; $i++) {
    if ($L[$i] -match 'private void OnHueMouseDown') { $s = $i; break }
}
$u = -1
for ($i = 0; $i -lt $L.Count; $i++) {
    if ($L[$i] -match 'private void UpdateHueFromMouse') { $u = $i; break }
}
if ($s -lt 0) { Write-Host 'FAIL: OnHueMouseDown 없음'; exit 1 }
if ($u -lt 0) { Write-Host 'FAIL: UpdateHueFromMouse 없음'; exit 1 }

if ($s -gt 0 -and $L[$s-1].Trim() -match '^//\s*====') { $s = $s - 1 }

$depth = 0
$e = -1
for ($i = $u; $i -lt $L.Count; $i++) {
    foreach ($ch in $L[$i].ToCharArray()) {
        if ($ch -eq [char]123) { $depth++ }
        elseif ($ch -eq [char]125) { $depth-- }
    }
    if ($depth -eq 0 -and $i -gt $u) { $e = $i; break }
}
if ($e -lt 0) { Write-Host 'FAIL: UpdateHueFromMouse 끝 없음'; exit 1 }

if ($e + 1 -lt $L.Count -and [string]::IsNullOrWhiteSpace($L[$e+1])) { $e = $e + 1 }
Write-Host "삭제 범위: $s ~ $e"

$L2 = @($L[0..($s-1)]) + @($L[($e+1)..($L.Count-1)])
[IO.File]::WriteAllLines($f, $L2, $enc)
Write-Host 'CLEANUP_OK'
