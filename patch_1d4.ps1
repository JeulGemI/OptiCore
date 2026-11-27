$ErrorActionPreference = 'Stop'
$f = 'C:\Users\blues\Documents\OptiCore\OptiCore.UI\MainWindow.xaml.cs'
Copy-Item $f "$f.bak_1d4" -Force
$L = [IO.File]::ReadAllLines($f)
$s = -1
for ($i = 980; $i -lt 1000; $i++) { if ($L[$i].Trim() -eq 'string targetPath = UpdateService.GetRunningProgramPath();') { $s = $i; break } }
if ($s -lt 0) { Write-Host 'FAIL s'; exit 1 }
$e = -1
for ($i = $s; $i -lt $L.Count; $i++) {
    if ($L[$i].Trim() -eq 'Application.Current.Shutdown(0);') {
        $cnt = 0
        for ($j = $i + 1; $j -lt $L.Count; $j++) {
            if ($L[$j].Trim() -eq '}') { $cnt++; if ($cnt -eq 2) { $e = $j; break } }
        }
        break
    }
}
if ($e -lt 0) { Write-Host 'FAIL e'; exit 1 }
$ob = [char]123
$cb = [char]125
$new = @(
    '        string targetPath = UpdateService.GetRunningProgramPath();'
    '        var (dlOk, newPath, dlMsg) = await _updateService.DownloadNewVersionAsync(assetUrl);'
    '        if (!dlOk || string.IsNullOrEmpty(newPath))'
    '        ' + $ob
    '            MessageBox.Show(this, dlMsg, "다운로드 실패", MessageBoxButton.OK, MessageBoxImage.Warning);'
    '            return;'
    '        ' + $cb
    ''
    '        int pid = Environment.ProcessId;'
    '        bool launched = UpdateService.LaunchUpdaterAndExit(newPath, targetPath, pid);'
    '        if (!launched)'
    '        ' + $ob
    '            MessageBox.Show(this,'
    '                "업데이트 헬퍼를 실행하지 못했습니다. GitHub 릴리스 페이지에서 직접 다운로드해주세요:\n" + info.HtmlUrl,'
    '                "업데이트 실패", MessageBoxButton.OK, MessageBoxImage.Warning);'
    '            return;'
    '        ' + $cb
    ''
    '        try { OptiCore.Services.Logging.LogService.Instance.Write("[업데이트] 헬퍼 실행 완료. 종료 진입"); } catch { }'
    '        Application.Current.Shutdown(0);'
)
$L2 = @($L[0..($s - 1)]) + $new + @($L[($e + 1)..($L.Count - 1)])
[IO.File]::WriteAllLines($f, $L2, (New-Object System.Text.UTF8Encoding($false)))
Write-Host '1d4 OK'
