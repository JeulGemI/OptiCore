$ErrorActionPreference = 'Stop'
$f = 'C:\Users\blues\Documents\OptiCore\OptiCore.Models\Settings\AppSettings.cs'
Copy-Item $f "$f.bak_v310themes" -Force
$L = [IO.File]::ReadAllLines($f)
$enc = New-Object System.Text.UTF8Encoding($false)

$hasField = $false
foreach ($line in $L) { if ($line -match 'CustomThemes') { $hasField = $true; break } }
if ($hasField) { Write-Host '이미 적용'; exit 0 }

# 'theme' 필드 다음에 CustomThemes 삽입
$idx = -1
for ($i = 0; $i -lt $L.Count; $i++) {
    if ($L[$i] -match 'JsonPropertyName\("theme"\)') { $idx = $i; break }
}
if ($idx -lt 0) { Write-Host 'FAIL: theme 필드 없음'; exit 1 }

$ins = @(
    '',
    '    /// <summary>[v3.1.0] 사용자 정의 테마 프로필 (무제한). 키 = 프로필 이름.</summary>',
    '    [JsonPropertyName("custom_themes")] public List<CustomThemeProfile> CustomThemes { get; set; } = new();'
)
$L = @($L[0..$idx]) + $ins + @($L[($idx+1)..($L.Count-1)])
[IO.File]::WriteAllLines($f, $L, $enc)
Write-Host 'APPSETTINGS_OK'
