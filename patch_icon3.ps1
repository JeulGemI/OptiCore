$ErrorActionPreference = 'Stop'
$f = 'C:\Users\blues\Documents\OptiCore\OptiCore.UI\MainWindow.xaml.cs'
Copy-Item $f "$f.bak_icon3" -Force
$L = [IO.File]::ReadAllLines($f)
$enc = New-Object System.Text.UTF8Encoding($false)

# OnWindowLoaded에 아이콘 로드 호출 삽입
$s = -1
for ($i = 0; $i -lt $L.Count; $i++) {
    if ($L[$i] -match 'private void OnWindowLoaded') { $s = $i; break }
}
$depth = 0
$e = -1
for ($i = $s; $i -lt $L.Count; $i++) {
    foreach ($ch in $L[$i].ToCharArray()) {
        if ($ch -eq [char]123) { $depth++ }
        elseif ($ch -eq [char]125) { $depth-- }
    }
    if ($depth -eq 0 -and $i -gt $s) { $e = $i; break }
}

$hasLoad = $false
foreach ($line in $L) { if ($line -match 'LoadTitleBarIcon\(\)') { $hasLoad = $true; break } }
if (-not $hasLoad) {
    $ins = @(
        '',
        '        // v3.1.0: 타이틀바 아이콘 로드',
        '        try { LoadTitleBarIcon(); } catch { }'
    )
    $L = @($L[0..($e-1)]) + $ins + @($L[$e..($L.Count-1)])
    Write-Host 'OnWindowLoaded 호출 삽입'
}

# 클래스 끝에 LoadTitleBarIcon 메서드 추가
$endIdx = -1
for ($i = $L.Count - 1; $i -ge 0; $i--) { if ($L[$i].Trim() -eq '}') { $endIdx = $i; break } }

$hasMethod = $false
foreach ($line in $L) { if ($line -match 'private void LoadTitleBarIcon') { $hasMethod = $true; break } }
if (-not $hasMethod) {
    $methods = @(
        '',
        '    // =================================================================',
        '    // [v3.1.0] 타이틀바 OptiCore 아이콘 동적 로드',
        '    // =================================================================',
        '    private void LoadTitleBarIcon()',
        '    {',
        '        try',
        '        {',
        '            if (TitleBarIcon is null) return;',
        '',
        '            System.Windows.Media.Imaging.BitmapImage? bmp = null;',
        '',
        '            // 1순위: WPF pack URI',
        '            try',
        '            {',
        '                var uri = new Uri("pack://application:,,,/Resources/OptiCore_icon_v2.ico", UriKind.Absolute);',
        '                var info = System.Windows.Application.GetResourceStream(uri);',
        '                if (info is not null && info.Stream is not null)',
        '                {',
        '                    bmp = new System.Windows.Media.Imaging.BitmapImage();',
        '                    bmp.BeginInit();',
        '                    bmp.StreamSource = info.Stream;',
        '                    bmp.CacheOption = System.Windows.Media.Imaging.BitmapCacheOption.OnLoad;',
        '                    bmp.DecodePixelWidth = 32;',
        '                    bmp.EndInit();',
        '                    bmp.Freeze();',
        '                }',
        '            }',
        '            catch { bmp = null; }',
        '',
        '            // 2순위: 파일 시스템',
        '            if (bmp is null)',
        '            {',
        '                try',
        '                {',
        '                    string baseDir = AppContext.BaseDirectory;',
        '                    string path = System.IO.Path.Combine(baseDir, "Resources", "OptiCore_icon_v2.ico");',
        '                    if (System.IO.File.Exists(path))',
        '                    {',
        '                        bmp = new System.Windows.Media.Imaging.BitmapImage();',
        '                        bmp.BeginInit();',
        '                        bmp.UriSource = new Uri(path, UriKind.Absolute);',
        '                        bmp.CacheOption = System.Windows.Media.Imaging.BitmapCacheOption.OnLoad;',
        '                        bmp.DecodePixelWidth = 32;',
        '                        bmp.EndInit();',
        '                        bmp.Freeze();',
        '                    }',
        '                }',
        '                catch { bmp = null; }',
        '            }',
        '',
        '            if (bmp is null) return;',
        '',
        '            var img = new System.Windows.Controls.Image',
        '            {',
        '                Source = bmp,',
        '                Width = 16,',
        '                Height = 16,',
        '                Stretch = System.Windows.Media.Stretch.Uniform,',
        '                HorizontalAlignment = System.Windows.HorizontalAlignment.Center,',
        '                VerticalAlignment = System.Windows.VerticalAlignment.Center,',
        '            };',
        '            System.Windows.Media.RenderOptions.SetBitmapScalingMode(img, System.Windows.Media.BitmapScalingMode.HighQuality);',
        '',
        '            TitleBarIcon.Children.Add(img);',
        '        }',
        '        catch { }',
        '    }'
    )
    $L = @($L[0..($endIdx-1)]) + $methods + @($L[$endIdx..($L.Count-1)])
    Write-Host 'LoadTitleBarIcon 메서드 삽입'
}

[IO.File]::WriteAllLines($f, $L, $enc)
Write-Host 'ICON3_OK'
