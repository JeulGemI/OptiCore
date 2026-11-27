$ErrorActionPreference = 'Stop'
$f = 'C:\Users\blues\Documents\OptiCore\OptiCore.UI\MainWindow.xaml.cs'
Copy-Item $f "$f.bak_preset" -Force
$L = [IO.File]::ReadAllLines($f)
$enc = New-Object System.Text.UTF8Encoding($false)

$s = -1
for ($i = 0; $i -lt $L.Count; $i++) {
    if ($L[$i] -match 'private async System\.Threading\.Tasks\.Task PromptRegisterNewGameAsync') { $s = $i; break }
}
if ($s -lt 0) { Write-Host 'FAIL: PromptRegisterNewGameAsync 없음'; exit 1 }

$depth = 0
$e = -1
for ($i = $s; $i -lt $L.Count; $i++) {
    foreach ($ch in $L[$i].ToCharArray()) {
        if ($ch -eq [char]123) { $depth++ }
        elseif ($ch -eq [char]125) { $depth-- }
    }
    if ($depth -eq 0 -and $i -gt $s) { $e = $i; break }
}
if ($e -lt 0) { Write-Host 'FAIL: 끝 없음'; exit 1 }
Write-Host "Prompt: $s ~ $e"

$newBody = @(
    '    private async System.Threading.Tasks.Task PromptRegisterNewGameAsync(DetectedGame dg)',
    '    {',
    '        try',
    '        {',
    '            // v3.1.0: 프리셋 DB 조회',
    '            var preset = GamePresetDatabase.TryGet(dg.ExeName);',
    '            string message;',
    '            if (preset is not null)',
    '            {',
    '                message = dg.DisplayName + "이(가) 실행되었습니다." + Environment.NewLine + Environment.NewLine +',
    '                    "인기 게임 맞춤 최적화 프리셋이 자동으로 적용됩니다." + Environment.NewLine +',
    '                    "게임 부스트 프로필에 등록하시겠습니까?";',
    '            }',
    '            else',
    '            {',
    '                message = dg.DisplayName + "이(가) 실행되었습니다. 게임 부스트 프로필에 등록하고 최적화를 적용하시겠습니까?";',
    '            }',
    '',
    '            var result = await Dispatcher.InvokeAsync(() =>',
    '            {',
    '                try',
    '                {',
    '                    return OptiCoreDialog.ShowConfirm(this,',
    '                        "새로운 게임 감지",',
    '                        message);',
    '                }',
    '                catch { return System.Windows.MessageBoxResult.No; }',
    '            });',
    '',
    '            if (result != System.Windows.MessageBoxResult.Yes) return;',
    '',
    '            GameProfile profile;',
    '            if (preset is not null)',
    '            {',
    '                // 프리셋 DB 프로필 복사 (원본 오염 방지)',
    '                var src = preset.Profile;',
    '                profile = new GameProfile',
    '                {',
    '                    ExeName = dg.ExeName,',
    '                    DisplayName = dg.DisplayName,',
    '                    Enabled = true,',
    '                    HighPerformancePower = src.HighPerformancePower,',
    '                    Timer1Ms = src.Timer1Ms,',
    '                    ThrottleBackgroundIo = src.ThrottleBackgroundIo,',
    '                    BlockWindowsNotifications = src.BlockWindowsNotifications,',
    '                    PcoreAffinity = src.PcoreAffinity,',
    '                    AutoRamReclaimOnExit = src.AutoRamReclaimOnExit,',
    '                    EnableQos = src.EnableQos,',
    '                };',
    '                AddHistoryEntry("[게임감지] 프리셋 적용: " + dg.ExeName);',
    '            }',
    '            else',
    '            {',
    '                profile = new GameProfile',
    '                {',
    '                    ExeName = dg.ExeName,',
    '                    DisplayName = dg.DisplayName,',
    '                    Enabled = true,',
    '                    HighPerformancePower = true,',
    '                    Timer1Ms = true,',
    '                    ThrottleBackgroundIo = true,',
    '                    BlockWindowsNotifications = true,',
    '                    AutoRamReclaimOnExit = true,',
    '                };',
    '            }',
    '',
    '            await _profileManager.AddAsync(profile);',
    '            AddHistoryEntry("[게임감지] 신규 프로필 등록: " + dg.ExeName);',
    '        }',
    '        catch { }',
    '    }'
)
$L = @($L[0..($s-1)]) + $newBody + @($L[($e+1)..($L.Count-1)])
[IO.File]::WriteAllLines($f, $L, $enc)
Write-Host 'PRESET_OK'
