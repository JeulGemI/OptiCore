$ErrorActionPreference = 'Stop'
$root = 'C:\Users\blues\Documents\OptiCore\OptiCore.UI'
$enc = New-Object System.Text.UTF8Encoding($false)

function Remove-Block {
    param([string]$File, [string]$StartPattern, [string]$EndPattern, [string]$Label)
    $f = Join-Path $root $File
    if (-not (Test-Path $f)) { Write-Host "$Label`: 파일 없음"; return }
    Copy-Item $f "$f.bak_v304" -Force
    $L = [IO.File]::ReadAllLines($f)
    $s = -1
    for ($i = 0; $i -lt $L.Count; $i++) {
        if ($L[$i] -match $StartPattern) { $s = $i; break }
    }
    if ($s -lt 0) { Write-Host "$Label`: start 없음"; return }
    $e = -1
    for ($i = $s; $i -lt $L.Count; $i++) {
        if ($L[$i] -match $EndPattern) { $e = $i; break }
    }
    if ($e -lt 0) { Write-Host "$Label`: end 없음"; return }
    $L2 = @($L[0..($s-1)]) + @($L[($e+1)..($L.Count-1)])
    [IO.File]::WriteAllLines($f, $L2, $enc)
    Write-Host "$Label`: $($e - $s + 1)줄 삭제 (line $s ~ $e)"
}

# 3-A: DashboardTab.xaml 오버레이 버튼 제거
Remove-Block 'Views\Tabs\DashboardTab.xaml' '<Button x:Name="OsdToggleButton"' '</Button>' 'DashXaml'

# 3-B: DashboardTab.xaml.cs OnOsdToggleClick 제거
$f = Join-Path $root 'Views\Tabs\DashboardTab.xaml.cs'
Copy-Item $f "$f.bak_v304" -Force
$L = [IO.File]::ReadAllLines($f)
$s = -1
for ($i = 0; $i -lt $L.Count; $i++) {
    if ($L[$i] -match 'private void OnOsdToggleClick') { $s = $i; break }
}
if ($s -ge 0) {
    $depth = 0
    $e = -1
    for ($i = $s; $i -lt $L.Count; $i++) {
        foreach ($ch in $L[$i].ToCharArray()) {
            if ($ch -eq [char]123) { $depth++ }
            elseif ($ch -eq [char]125) { $depth-- }
        }
        if ($depth -eq 0 -and $i -gt $s) { $e = $i; break }
    }
    if ($e -gt $s) {
        # 다음 공백 줄도 함께 제거
        if ($e + 1 -lt $L.Count -and [string]::IsNullOrWhiteSpace($L[$e + 1])) { $e++ }
        $L2 = @($L[0..($s-1)]) + @($L[($e+1)..($L.Count-1)])
        [IO.File]::WriteAllLines($f, $L2, $enc)
        Write-Host "DashCs: $($e - $s + 1)줄 삭제 (line $s ~ $e)"
    } else { Write-Host 'DashCs: end 못 찾음' }
} else { Write-Host 'DashCs: start 없음' }

# 3-C: GameEngineTab.xaml CPU 구성 제거
Remove-Block 'Views\Tabs\GameEngineTab.xaml' '<!-- CPU 구성 -->' '</GroupBox>' 'GameXaml'

# 3-D: GameEngineTab.xaml.cs CPU 토폴로지 블록 제거
$f = Join-Path $root 'Views\Tabs\GameEngineTab.xaml.cs'
Copy-Item $f "$f.bak_v304" -Force
$L = [IO.File]::ReadAllLines($f)
$s = -1
for ($i = 0; $i -lt $L.Count; $i++) {
    if ($L[$i] -match 'string topology = CpuTopology\.DescribeTopology\(\);') { $s = $i; break }
}
if ($s -ge 0) {
    # 이 라인 포함 위쪽 try { 부터 아래 catch 닫는 } 까지 제거
    $ts = $s
    for ($i = $s; $i -ge 0; $i--) {
        if ($L[$i].Trim() -eq 'try') { $ts = $i; break }
    }
    $depth = 0
    $e = -1
    for ($i = $ts; $i -lt $L.Count; $i++) {
        foreach ($ch in $L[$i].ToCharArray()) {
            if ($ch -eq [char]123) { $depth++ }
            elseif ($ch -eq [char]125) { $depth-- }
        }
        if ($depth -eq 0 -and $i -gt $ts) { $e = $i; break }
    }
    if ($e -gt $ts) {
        if ($e + 1 -lt $L.Count -and [string]::IsNullOrWhiteSpace($L[$e + 1])) { $e++ }
        $L2 = @($L[0..($ts-1)]) + @($L[($e+1)..($L.Count-1)])
        [IO.File]::WriteAllLines($f, $L2, $enc)
        Write-Host "GameCs: $($e - $ts + 1)줄 삭제 (line $ts ~ $e)"
    } else { Write-Host 'GameCs: end 못 찾음' }
} else { Write-Host 'GameCs: start 없음' }

Write-Host 'UI_PATCH_DONE'
