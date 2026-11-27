$ErrorActionPreference = 'Stop'
$f = 'C:\Users\blues\Documents\OptiCore\OptiCore.UI\Views\Dialogs\ColorPaletteDialog.xaml.cs'
$L = [IO.File]::ReadAllLines($f)
$enc = New-Object System.Text.UTF8Encoding($false)

# Redraw에서 HueWheel 값 동기화 (HueStrip 커서 로직 대체)
$hueCursorIdx = -1
for ($i = 0; $i -lt $L.Count; $i++) {
    if ($L[$i] -match 'HueCursor\.SetValue') { $hueCursorIdx = $i; break }
}
if ($hueCursorIdx -ge 0) {
    # HueCursor 라인들을 HueWheel 동기화로 교체 (블록 찾기)
    $blockStart = -1
    for ($i = $hueCursorIdx; $i -ge 0; $i--) {
        if ($L[$i] -match 'double w = HueStrip\.ActualWidth') { $blockStart = $i; break }
    }
    if ($blockStart -ge 0) {
        # w=0 부터 HueCursor.SetValue 다음 } 까지
        $blockEnd = -1
        for ($i = $blockStart; $i -lt $L.Count; $i++) {
            if ($L[$i].Trim() -eq '}') { $blockEnd = $i; break }
        }
        if ($blockEnd -gt $blockStart) {
            $newBlock = @(
                '            // v3.1.0: HueWheel 값 동기화',
                '            if (HueWheel is not null)',
                '            {',
                '                HueWheel.Hue = _hue;',
                '                HueWheel.Saturation = _sat;',
                '            }'
            )
            $L = @($L[0..($blockStart-1)]) + $newBlock + @($L[($blockEnd+1)..($L.Count-1)])
            Write-Host 'Redraw HueWheel 동기화로 교체'
        }
    }
}

# OnWheelChanged 메서드 추가 (OnSatChanged 앞)
$satIdx = -1
for ($i = 0; $i -lt $L.Count; $i++) {
    if ($L[$i] -match 'private void OnSatChanged') { $satIdx = $i; break }
}
if ($satIdx -ge 0) {
    $newMethod = @(
        '    private void OnWheelChanged(object? sender, EventArgs e)',
        '    {',
        '        if (_suppress) return;',
        '        try',
        '        {',
        '            _hue = HueWheel.Hue;',
        '            _sat = HueWheel.Saturation;',
        '            Redraw();',
        '        }',
        '        catch { }',
        '    }',
        ''
    )
    $L = @($L[0..($satIdx-1)]) + $newMethod + @($L[$satIdx..($L.Count-1)])
    Write-Host 'OnWheelChanged 메서드 추가'
}

[IO.File]::WriteAllLines($f, $L, $enc)
Write-Host 'PALETTE_CS2_OK'
