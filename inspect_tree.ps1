# OptiCore 실제 구조 확인 (읽기 전용)
$ErrorActionPreference = 'Continue'
$root = 'C:\Users\blues\Documents\OptiCore'

function W([string]$m,[string]$c='Gray'){ Write-Host $m -ForegroundColor $c }

W ''
W '=== A. 루트 직계 항목 ===' 'Cyan'
Get-ChildItem $root -Force | Sort-Object @{e={$_.PSIsContainer};d=$true},Name |
  ForEach-Object {
    $t = if ($_.PSIsContainer) { 'DIR ' } else { 'FILE' }
    W ('  ' + $t + ' ' + $_.Name)
  }

W ''
W '=== B. .slnx / .sln / .csproj 검색 ===' 'Cyan'
Get-ChildItem $root -Recurse -Force -Include *.slnx,*.sln,*.csproj -File -ErrorAction SilentlyContinue |
  ForEach-Object {
    $rel = $_.FullName.Substring($root.Length).TrimStart('\')
    W ('  ' + $rel)
  }

W ''
W '=== C. src 폴더 존재 여부 ===' 'Cyan'
$src = Join-Path $root 'src'
if (Test-Path $src) {
  W '  src 존재. 하위:'
  Get-ChildItem $src -Directory | ForEach-Object { W ('    ' + $_.Name) }
} else {
  W '  src 없음'
}

W ''
W '=== D. OptiCore.* 프로젝트 폴더 검색 ===' 'Cyan'
Get-ChildItem $root -Recurse -Directory -Filter 'OptiCore.*' -ErrorAction SilentlyContinue |
  ForEach-Object {
    $rel = $_.FullName.Substring($root.Length).TrimStart('\')
    $cs = (Get-ChildItem $_.FullName -Recurse -Filter *.cs -File -ErrorAction SilentlyContinue | Measure-Object).Count
    W ('  ' + $rel + '  (cs=' + $cs + ')')
  }

W ''
W '=== E. publish.ps1 이 가리키는 경로 ===' 'Cyan'
$pub = Join-Path $root 'publish.ps1'
if (Test-Path $pub) {
  $lines = Get-Content $pub -Encoding utf8
  $lines | Select-String -Pattern 'src|OptiCore\.|bin|Publish|-Path|-p ' |
    Select-Object -First 25 |
    ForEach-Object { W ('  ' + $_.Line.Trim()) }
}

W ''
W '=== F. Publish 폴더 트리 ===' 'Cyan'
$pd = Join-Path $root 'Publish'
if (Test-Path $pd) {
  Get-ChildItem $pd -Recurse -File | Select-Object -First 20 |
    ForEach-Object {
      $rel = $_.FullName.Substring($root.Length).TrimStart('\')
      W ('  ' + $rel)
    }
}

W ''
W '=== G. docs / DEEPSEEK_HANDOFF.md 위치 ===' 'Cyan'
Get-ChildItem $root -Recurse -Filter 'DEEPSEEK_HANDOFF.md' -File -ErrorAction SilentlyContinue |
  ForEach-Object { W ('  ' + $_.FullName.Substring($root.Length).TrimStart('\')) }

W ''
W '구조 확인 완료.' 'Green'