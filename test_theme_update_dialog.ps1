# ============================================================
# test_theme_update_dialog.ps1 (v3.1.2)
# Theme integrity + WCAG 2.1 contrast ratio verification
# ============================================================
[Console]::OutputEncoding = [System.Text.Encoding]::UTF8
$ErrorActionPreference = 'Continue'
$root = "C:\Users\blues\Documents\OptiCore"

Write-Host "=============================================================" -ForegroundColor Cyan
Write-Host " OptiCore Theme/Dialog Integrity Check" -ForegroundColor Cyan
Write-Host "=============================================================" -ForegroundColor Cyan
Write-Host ""

# ---- [1] XAML hardcoded HEX audit ----
Write-Host "[1] XAML hardcoded HEX audit" -ForegroundColor Yellow

$xamlFiles = @(
    "$root\OptiCore.UI\Views\Dialogs\OptiCoreDialog.xaml",
    "$root\OptiCore.UI\Views\Dialogs\UpdateProgressDialog.xaml"
)
$bannedPattern = '#[0-9A-Fa-f]{6,8}'
$failCount = 0

foreach ($xf in $xamlFiles) {
    if (-not (Test-Path $xf)) {
        Write-Host ("  [SKIP] " + (Split-Path $xf -Leaf) + " (not found)") -ForegroundColor Gray
        continue
    }
    $lines = [IO.File]::ReadAllLines($xf)
    $hits = @()
    for ($i=0; $i -lt $lines.Count; $i++) {
        if ($lines[$i] -match 'Background="Transparent"') { continue }
        if ($lines[$i] -match $bannedPattern) {
            $hits += @{Line=($i+1); Text=$lines[$i].Trim()}
        }
    }
    if ($hits.Count -eq 0) {
        Write-Host ("  [PASS] " + (Split-Path $xf -Leaf)) -ForegroundColor Green
    } else {
        Write-Host ("  [FAIL] " + (Split-Path $xf -Leaf) + " - " + $hits.Count + " hardcoded HEX") -ForegroundColor Red
        foreach ($h in $hits) {
            Write-Host ("    [" + $h.Line + "] " + $h.Text) -ForegroundColor Red
            $failCount++
        }
    }
}
Write-Host ""# ---- [2] WCAG 2.1 contrast ratio ----
Write-Host "[2] WCAG 2.1 contrast ratio (8 themes)" -ForegroundColor Yellow

$themes = @(
    @{Name='black';  Panel='#19191c'; Text='#eaeaea'},
    @{Name='gray';   Panel='#323338'; Text='#f2f2f3'},
    @{Name='white';  Panel='#ffffff'; Text='#20222a'},
    @{Name='purple'; Panel='#1a1c26'; Text='#e6e6e6'},
    @{Name='blue';   Panel='#101a2e'; Text='#e4e9f2'},
    @{Name='green';  Panel='#16211b'; Text='#e4efe7'},
    @{Name='red';    Panel='#221317'; Text='#f1e4e6'},
    @{Name='orange'; Panel='#241a0d'; Text='#f3e9d8'}
)

function Get-RelativeLuminance($hex) {
    $h = $hex.TrimStart('#')
    $r = [Convert]::ToInt32($h.Substring(0,2), 16) / 255.0
    $g = [Convert]::ToInt32($h.Substring(2,2), 16) / 255.0
    $b = [Convert]::ToInt32($h.Substring(4,2), 16) / 255.0
    $r = if ($r -le 0.03928) { $r / 12.92 } else { [Math]::Pow(($r + 0.055) / 1.055, 2.4) }
    $g = if ($g -le 0.03928) { $g / 12.92 } else { [Math]::Pow(($g + 0.055) / 1.055, 2.4) }
    $b = if ($b -le 0.03928) { $b / 12.92 } else { [Math]::Pow(($b + 0.055) / 1.055, 2.4) }
    return (0.2126 * $r) + (0.7152 * $g) + (0.0722 * $b)
}

Write-Host ""
$header = "{0,-8} {1,-10} {2,-10} {3,-12} {4}" -f 'theme', 'panel', 'text', 'ratio', 'verdict'
Write-Host $header
Write-Host ("-" * 55)

$wcagFail = 0
foreach ($th in $themes) {
    $lPanel = Get-RelativeLuminance $th.Panel
    $lText  = Get-RelativeLuminance $th.Text
    $l1 = [Math]::Max($lPanel, $lText)
    $l2 = [Math]::Min($lPanel, $lText)
    $ratio = ($l1 + 0.05) / ($l2 + 0.05)
    $ratioStr = $ratio.ToString("F2")
    $verdict = if ($ratio -ge 4.5) { 'PASS' } else { 'FAIL' }
    $color = if ($ratio -ge 4.5) { 'Green' } else { 'Red' }
    $line = "{0,-8} {1,-10} {2,-10} {3,-12} {4}" -f $th.Name, $th.Panel, $th.Text, $ratioStr, $verdict
    Write-Host $line -ForegroundColor $color
    if ($ratio -lt 4.5) { $wcagFail++ }
}

Write-Host ""
Write-Host "=== RESULT ===" -ForegroundColor Cyan
Write-Host ("  XAML hardcoded HEX violations: " + $failCount)
Write-Host ("  WCAG contrast failures: " + $wcagFail + "/8")
if ($failCount -eq 0 -and $wcagFail -eq 0) {
    Write-Host "  Overall: PASS" -ForegroundColor Green
} else {
    Write-Host "  Overall: REVIEW NEEDED" -ForegroundColor Yellow
}