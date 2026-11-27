param(
    [Parameter(Mandatory=$true)][string]$RelPath
)
$ErrorActionPreference = 'Stop'
$root = 'C:\Users\blues\Documents\OptiCore\OptiCore.UI'
$f = Join-Path $root $RelPath
if (-not (Test-Path $f)) { Write-Host "NOTFOUND: $f"; exit 1 }
Copy-Item $f "$f.bak_v303" -Force
$content = [IO.File]::ReadAllText($f, [Text.Encoding]::UTF8)

if ($content -notmatch 'using OptiCore\.UI\.Views\.Dialogs;') {
    $content = [regex]::Replace($content, '(namespace\s+[A-Za-z_][\w\.]*;)', "using OptiCore.UI.Views.Dialogs;`r`n`$1", 1)
}

$sb = New-Object System.Text.StringBuilder
$i = 0
$len = $content.Length
$count = 0
while ($i -lt $len) {
    $idx = $content.IndexOf('MessageBox.Show(', $i)
    if ($idx -lt 0) { [void]$sb.Append($content.Substring($i)); break }
    [void]$sb.Append($content.Substring($i, $idx - $i))
    $open = $idx + 'MessageBox.Show('.Length - 1
    $depth = 0
    $j = $open
    while ($j -lt $len) {
        $ch = $content[$j]
        if ($ch -eq '(') { $depth++ }
        elseif ($ch -eq ')') { $depth--; if ($depth -eq 0) { break } }
        elseif ($ch -eq '"') {
            $j++
            while ($j -lt $len) {
                if ($content[$j] -eq '\') { $j += 2; continue }
                if ($content[$j] -eq '"') { break }
                $j++
            }
        }
        $j++
    }
    $argsStr = $content.Substring($open + 1, $j - $open - 1)
    $argsList = New-Object System.Collections.ArrayList
    $curArg = New-Object System.Text.StringBuilder
    $d2 = 0
    $k = 0
    $la = $argsStr.Length
    while ($k -lt $la) {
        $ch = $argsStr[$k]
        if ($ch -eq '"') {
            [void]$curArg.Append($ch); $k++
            while ($k -lt $la) {
                $c2 = $argsStr[$k]
                [void]$curArg.Append($c2)
                if ($c2 -eq '\') { $k++; if ($k -lt $la) { [void]$curArg.Append($argsStr[$k]) }; $k++; continue }
                if ($c2 -eq '"') { break }
                $k++
            }
            $k++; continue
        }
        if ($ch -eq '(') { $d2++; [void]$curArg.Append($ch) }
        elseif ($ch -eq ')') { $d2--; [void]$curArg.Append($ch) }
        elseif ($ch -eq ',' -and $d2 -eq 0) {
            [void]$argsList.Add($curArg.ToString().Trim())
            $curArg = New-Object System.Text.StringBuilder
        } else { [void]$curArg.Append($ch) }
        $k++
    }
    if ($curArg.Length -gt 0) { [void]$argsList.Add($curArg.ToString().Trim()) }

    $owner = 'null'; $msg = ''; $title = '""'; $btn = 'OK'
    if ($argsList.Count -ge 5) {
        $owner = $argsList[0]; $msg = $argsList[1]; $title = $argsList[2]; $btn = $argsList[3]
    } elseif ($argsList.Count -eq 4) {
        $msg = $argsList[0]; $title = $argsList[1]; $btn = $argsList[2]
    } else {
        [void]$sb.Append($content.Substring($idx, $j - $idx + 1)); $i = $j + 1; continue
    }
    $isYes = $btn -match 'YesNo'
    $method = if ($isYes) { 'OptiCoreDialog.ShowConfirm' } else { 'OptiCoreDialog.ShowInfo' }
    [void]$sb.Append("$method($owner, $title, $msg)")
    $count++
    $i = $j + 1
}
[IO.File]::WriteAllText($f, $sb.ToString(), (New-Object System.Text.UTF8Encoding($false)))
Write-Host "OK ($count): $RelPath"
