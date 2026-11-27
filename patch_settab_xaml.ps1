$ErrorActionPreference = 'Stop'
$f = 'C:\Users\blues\Documents\OptiCore\OptiCore.UI\Views\Tabs\SettingsTab.xaml'
Copy-Item $f "$f.bak_v310themes" -Force
$L = [IO.File]::ReadAllLines($f)
$enc = New-Object System.Text.UTF8Encoding($false)

$hasUI = $false
foreach ($line in $L) { if ($line -match 'CustomThemeCombo') { $hasUI = $true; break } }
if ($hasUI) { Write-Host '이미 적용'; exit 0 }

$idx = -1
for ($i = 0; $i -lt 60; $i++) {
    if ($L[$i] -match 'ComboBox x:Name="ThemeCombo"') { $idx = $i; break }
}
if ($idx -lt 0) { Write-Host 'FAIL: ThemeCombo 없음'; exit 1 }

$cbEnd = -1
for ($i = $idx; $i -lt $L.Count; $i++) {
    if ($L[$i] -match '</ComboBox>') { $cbEnd = $i; break }
}
if ($cbEnd -lt 0) { Write-Host 'FAIL: ComboBox 끝 없음'; exit 1 }

$newUI = @(
    '',
    '                    <Separator Margin="0,10,0,8" />',
    '',
    '                    <TextBlock Text="커스텀 프로필" FontWeight="Bold" Foreground="{DynamicResource AccentTextBrush}" Margin="0,0,0,6" />',
    '',
    '                    <StackPanel Orientation="Horizontal" Margin="0,0,0,6">',
    '                        <ComboBox x:Name="CustomThemeCombo" Width="200" Margin="0,0,6,0" />',
    '                        <Button Content="적용" Padding="12,4" Margin="0,0,6,0" Click="OnApplyCustomThemeClick" />',
    '                        <Button Content="삭제" Padding="12,4" Click="OnDeleteCustomThemeClick" />',
    '                    </StackPanel>',
    '',
    '                    <StackPanel Orientation="Horizontal">',
    '                        <Button Content="+ 새 프로필 만들기" Padding="12,4" Margin="0,0,6,0" Click="OnCreateCustomThemeClick" />',
    '                        <Button Content="붙여넣기" Padding="12,4" Margin="0,0,6,0" Click="OnPasteThemeCodeClick" />',
    '                        <Button Content="공유 코드 복사" Padding="12,4" Click="OnCopyCustomThemeCodeClick" />',
    '                    </StackPanel>'
)
$L = @($L[0..$cbEnd]) + $newUI + @($L[($cbEnd+1)..($L.Count-1)])
[IO.File]::WriteAllLines($f, $L, $enc)
Write-Host 'SETTAB_XAML_OK'
