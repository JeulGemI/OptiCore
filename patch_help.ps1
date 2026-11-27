$ErrorActionPreference = 'Stop'
$root = 'C:\Users\blues\Documents\OptiCore\OptiCore.UI'
$enc = New-Object System.Text.UTF8Encoding($false)
$nl = [char]13 + [char]10

# === 3-E: SettingsTab.xaml 도움말 GroupBox 제거 ===
$f = Join-Path $root 'Views\Tabs\SettingsTab.xaml'
Copy-Item $f "$f.bak_v304" -Force
$L = [IO.File]::ReadAllLines($f)
$s = -1
for ($i = 0; $i -lt $L.Count; $i++) { if ($L[$i] -match '<!-- 도움말 -->') { $s = $i; break } }
if ($s -lt 0) { Write-Host 'HelpXaml: start 없음' } else {
    $e = -1
    for ($i = $s; $i -lt $L.Count; $i++) { if ($L[$i] -match '</GroupBox>') { $e = $i; break } }
    if ($e -lt 0) { Write-Host 'HelpXaml: end 없음' } else {
        $rs = $s
        if ($rs -gt 0 -and [string]::IsNullOrWhiteSpace($L[$rs - 1])) { $rs-- }
        $re = $e
        if ($re + 1 -lt $L.Count -and [string]::IsNullOrWhiteSpace($L[$re + 1])) { $re++ }
        $L2 = @($L[0..($rs - 1)]) + @($L[($re + 1)..($L.Count - 1)])
        [IO.File]::WriteAllLines($f, $L2, $enc)
        Write-Host "HelpXaml: $($re - $rs + 1)줄 삭제"
    }
}

# === 3-F: SettingsTab.xaml.cs OnShowHelpClick 제거 ===
$f = Join-Path $root 'Views\Tabs\SettingsTab.xaml.cs'
Copy-Item $f "$f.bak_v304" -Force
$L = [IO.File]::ReadAllLines($f)
$s = -1
for ($i = 0; $i -lt $L.Count; $i++) { if ($L[$i] -match 'private void OnShowHelpClick') { $s = $i; break } }
if ($s -lt 0) { Write-Host 'HelpCs: start 없음' } else {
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
        if ($e + 1 -lt $L.Count -and [string]::IsNullOrWhiteSpace($L[$e + 1])) { $e++ }
        $L2 = @($L[0..($s-1)]) + @($L[($e+1)..($L.Count-1)])
        [IO.File]::WriteAllLines($f, $L2, $enc)
        Write-Host "HelpCs: $($e - $s + 1)줄 삭제"
    } else { Write-Host 'HelpCs: end 못 찾음' }
}

# === 3-G: MainWindow.xaml RowDefinitions 확장 + TabHelpCard 추가 ===
$f = Join-Path $root 'MainWindow.xaml'
Copy-Item $f "$f.bak_v304" -Force
$c = [IO.File]::ReadAllText($f, [Text.Encoding]::UTF8)

$oldRD = '            <RowDefinition Height="Auto" />' + $nl + '            <RowDefinition Height="*" />'
$newRD = '            <RowDefinition Height="Auto" />' + $nl + '            <RowDefinition Height="*" />' + $nl + '            <RowDefinition Height="Auto" />'
if ($c.Contains($oldRD)) { $c = $c.Replace($oldRD, $newRD); Write-Host 'MW RowDef: 확장' } else { Write-Host 'MW RowDef: 패턴 실패' }

$helpXaml = $nl + $nl +
'        <Border x:Name="TabHelpCard"' + $nl +
'                Grid.Row="2"' + $nl +
'                Background="{DynamicResource PanelBrush}"' + $nl +
'                BorderBrush="{DynamicResource BorderBrush}"' + $nl +
'                BorderThickness="1"' + $nl +
'                CornerRadius="8"' + $nl +
'                Padding="14,10"' + $nl +
'                Margin="8,0,8,8">' + $nl +
'            <Grid>' + $nl +
'                <Grid.ColumnDefinitions>' + $nl +
'                    <ColumnDefinition Width="Auto" />' + $nl +
'                    <ColumnDefinition Width="*" />' + $nl +
'                </Grid.ColumnDefinitions>' + $nl +
'                <Path Grid.Column="0"' + $nl +
'                      Data="{StaticResource IconInfo}"' + $nl +
'                      Fill="{DynamicResource AccentBrush}"' + $nl +
'                      Width="20" Height="20"' + $nl +
'                      Stretch="Uniform"' + $nl +
'                      VerticalAlignment="Center"' + $nl +
'                      Margin="0,0,10,0"' + $nl +
'                      SnapsToDevicePixels="True" />' + $nl +
'                <TextBlock x:Name="TabHelpText"' + $nl +
'                           Grid.Column="1"' + $nl +
'                           TextWrapping="Wrap"' + $nl +
'                           FontSize="12"' + $nl +
'                           Foreground="{DynamicResource SubtextBrush}"' + $nl +
'                           VerticalAlignment="Center"' + $nl +
'                           Text="탭을 선택하면 해당 기능의 안내가 표시됩니다." />' + $nl +
'            </Grid>' + $nl +
'        </Border>'
$anchor = '        </TabControl>'
if ($c.Contains($anchor)) { $c = $c.Replace($anchor, $anchor + $helpXaml); Write-Host 'MW HelpCard: 삽입' } else { Write-Host 'MW HelpCard: 앵커 실패' }
[IO.File]::WriteAllText($f, $c, $enc)

# === 3-H: MainWindow.xaml.cs 이벤트 연결 + 메서드 추가 ===
$f = Join-Path $root 'MainWindow.xaml.cs'
Copy-Item $f "$f.bak_v304" -Force
$L = [IO.File]::ReadAllLines($f)

$anchorLine = '_ = CheckForUpdateAtStartupAsync();'
$idx = -1
for ($i = 0; $i -lt $L.Count; $i++) { if ($L[$i].Trim() -eq $anchorLine) { $idx = $i; break } }
if ($idx -lt 0) { Write-Host 'MW.cs: CheckForUpdate 앵커 없음' } else {
    $ins = @(
        '',
        '        // v3.0.4: 탭 연동형 동적 도움말',
        '        try',
        '        {',
        '            MainTabControl.SelectionChanged += OnMainTabChanged;',
        '            UpdateTabHelpCard(MainTabControl.SelectedIndex);',
        '        }',
        '        catch { }'
    )
    $L = @($L[0..$idx]) + $ins + @($L[($idx+1)..($L.Count-1)])
    Write-Host 'MW.cs: 이벤트 연결 삽입'
}

$endIdx = -1
for ($i = $L.Count - 1; $i -ge 0; $i--) { if ($L[$i].Trim() -eq '}') { $endIdx = $i; break } }
if ($endIdx -lt 0) { Write-Host 'MW.cs: 클래스 끝 없음' } else {
    $methods = @(
        '',
        '    // =================================================================',
        '    // [v3.0.4] 탭 연동형 동적 도움말',
        '    // =================================================================',
        '    private void OnMainTabChanged(object sender, System.Windows.Controls.SelectionChangedEventArgs e)',
        '    {',
        '        try { UpdateTabHelpCard(MainTabControl.SelectedIndex); } catch { }',
        '    }',
        '',
        '    private void UpdateTabHelpCard(int index)',
        '    {',
        '        try',
        '        {',
        '            if (TabHelpText is null) return;',
        '            string text = index switch',
        '            {',
        '                0 => "실시간 CPU·RAM·가상 메모리 점유율을 모니터링하고 원클릭으로 메모리 및 대기 캐시를 즉시 최적화합니다.",',
        '                1 => "등록된 게임이 켜지면 1ms 타이머, 전원 플랜, 디스크 I/O 조절, 알림 차단 등 최적화가 자동으로 적용됩니다.",',
        '                2 => "시스템에 구동 중인 프로세스의 안전 등급을 확인하고, 정리 대상과 보호 목록을 관리합니다.",',
        '                3 => "불필요한 Windows 기본 앱, 백그라운드 추적(텔레메트리), 임시 캐시 및 시작 프로그램을 정리합니다.",',
        '                4 => "SFC/DISM 무결성 검사, 드라이버 잔여 파일 정리 및 시스템 응답성 튜닝을 실행합니다.",',
        '                5 => "알림 팝업 위치 및 시간, 부팅 시 자동 실행, RAM 자동 정리 임계치 및 단축키를 설정합니다.",',
        '                _ => "탭을 선택하면 해당 기능의 안내가 표시됩니다.",',
        '            };',
        '            TabHelpText.Text = text;',
        '        }',
        '        catch { }',
        '    }'
    )
    $L = @($L[0..($endIdx-1)]) + $methods + @($L[$endIdx..($L.Count-1)])
    Write-Host 'MW.cs: 새 메서드 삽입'
}
[IO.File]::WriteAllLines($f, $L, $enc)

Write-Host 'HELP_PATCH_DONE'
