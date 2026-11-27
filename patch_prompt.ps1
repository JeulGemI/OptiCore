$ErrorActionPreference = 'Stop'
$f = 'C:\Users\blues\Documents\OptiCore\OptiCore.UI\MainWindow.xaml.cs'
Copy-Item $f "$f.bak_prompt" -Force
$L = [IO.File]::ReadAllLines($f)
$enc = New-Object System.Text.UTF8Encoding($false)

$hasDef = $false
foreach ($line in $L) { if ($line -match 'private async .*PromptRegisterNewGameAsync') { $hasDef = $true; break } }
if ($hasDef) { Write-Host '이미 정의됨'; exit 0 }

$endIdx = -1
for ($i = $L.Count - 1; $i -ge 0; $i--) { if ($L[$i].Trim() -eq '}') { $endIdx = $i; break } }
if ($endIdx -lt 0) { Write-Host 'FAIL'; exit 1 }

$methods = @(
    '',
    '    // =================================================================',
    '    // [v3.0.4] 신규 게임 등록 제안',
    '    // =================================================================',
    '    private async System.Threading.Tasks.Task PromptRegisterNewGameAsync(DetectedGame dg)',
    '    {',
    '        try',
    '        {',
    '            var result = await Dispatcher.InvokeAsync(() =>',
    '            {',
    '                try',
    '                {',
    '                    return OptiCoreDialog.ShowConfirm(this,',
    '                        "새로운 게임 감지",',
    '                        dg.DisplayName + "이(가) 실행되었습니다. 게임 부스트 프로필에 등록하고 최적화를 적용하시겠습니까?");',
    '                }',
    '                catch { return System.Windows.MessageBoxResult.No; }',
    '            });',
    '',
    '            if (result != System.Windows.MessageBoxResult.Yes) return;',
    '',
    '            var profile = new GameProfile',
    '            {',
    '                ExeName = dg.ExeName,',
    '                DisplayName = dg.DisplayName,',
    '                Enabled = true,',
    '                HighPerformancePower = true,',
    '                Timer1Ms = true,',
    '                ThrottleBackgroundIo = true,',
    '                BlockWindowsNotifications = true,',
    '                AutoRamReclaimOnExit = true,',
    '            };',
    '            await _profileManager.AddAsync(profile);',
    '            AddHistoryEntry("[게임감지] 신규 프로필 등록: " + dg.ExeName);',
    '        }',
    '        catch { }',
    '    }'
)
$L2 = @($L[0..($endIdx-1)]) + $methods + @($L[$endIdx..($L.Count-1)])
[IO.File]::WriteAllLines($f, $L2, $enc)
Write-Host 'PROMPT_OK'
