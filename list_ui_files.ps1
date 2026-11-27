# OptiCore.UI 전체 파일 목록 + 각 폴더 파일 개수
[Console]::OutputEncoding = [System.Text.Encoding]::UTF8
$ErrorActionPreference = 'Continue'
$root = 'C:\Users\blues\Documents\OptiCore'
$ui = Join-Path $root 'OptiCore.UI'

function W([string]$m,[string]$c='Gray'){ Write-Host $m -ForegroundColor $c }

W ''
W '===== A. OptiCore.UI 하위 폴더별 파일 개수 =====' 'Cyan'
Get-ChildItem $ui -Recurse -Directory -Force -ErrorAction SilentlyContinue |
  Where-Object { $_.FullName -notmatch '\\obj\\' -and $_.FullName -notmatch '\\bin\\' } |
  ForEach-Object {
      $files = Get-ChildItem $_.FullName -File -Force -ErrorAction SilentlyContinue |
               Where-Object { $_.Extension -in '.cs','.xaml' }
      if ($files.Count -gt 0) {
          $rel = $_.FullName.Substring($ui.Length).TrimStart('\')
          W ('  ' + $rel.PadRight(45) + ' cs/xaml=' + $files.Count)
      }
  }

W ''
W '===== B. 모든 .cs / .xaml 파일 (경로만) =====' 'Cyan'
Get-ChildItem $ui -Recurse -File -Force -Include *.cs,*.xaml -ErrorAction SilentlyContinue |
  Where-Object { $_.FullName -notmatch '\\obj\\' -and $_.FullName -notmatch '\\bin\\' } |
  Sort-Object FullName |
  ForEach-Object {
      $rel = $_.FullName.Substring($ui.Length).TrimStart('\')
      W ('  ' + $rel)
  }

W ''
W '===== C. csproj 확인 =====' 'Cyan'
$csproj = Join-Path $ui 'OptiCore.UI.csproj'
if (Test-Path $csproj) { W ('  OK: ' + $csproj) 'Green' }
else { W ('  없음: ' + $csproj) 'Red' }

W ''
W '===== D. MainWindow / App 위치 =====' 'Cyan'
foreach ($name in @('MainWindow.xaml','MainWindow.xaml.cs','App.xaml','App.xaml.cs')) {
    $found = Get-ChildItem $ui -Recurse -File -Filter $name -ErrorAction SilentlyContinue |
             Where-Object { $_.FullName -notmatch '\\obj\\' } | Select-Object -First 1
    if ($found) {
        W ('  ' + $name.PadRight(20) + ' -> ' + $found.FullName.Substring($ui.Length).TrimStart('\')) 'Green'
    } else {
        W ('  ' + $name.PadRight(20) + ' -> 못 찾음') 'Red'
    }
}

W ''
W '완료.' 'Green'