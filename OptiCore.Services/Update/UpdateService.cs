using System.Net.Http;
using System.Text.Json;
using OptiCore.Models.Constants;
using OptiCore.Models.Json;

namespace OptiCore.Services.Update;

/// <summary>GitHub 최신 릴리스 정보.</summary>
public sealed record ReleaseInfo
{
    public string Version { get; init; } = string.Empty;
    public string HtmlUrl { get; init; } = string.Empty;
    public string Notes { get; init; } = string.Empty;
    public IReadOnlyList<ReleaseAsset> Assets { get; init; } = Array.Empty<ReleaseAsset>();
}

/// <summary>릴리스에 첨부된 다운로드 에셋.</summary>
public sealed record ReleaseAsset
{
    public string Name { get; init; } = string.Empty;
    public string BrowserDownloadUrl { get; init; } = string.Empty;
}

/// <summary>
/// 공개 GitHub Releases 기반 자동 업데이트. v3.0.2에서 자기 교체 방식을 외부 PowerShell 헬퍼로 재설계.
/// </summary>
public sealed class UpdateService
{
    private static readonly HttpClient HttpClient = new()
    {
        Timeout = TimeSpan.FromSeconds(60),
    };

    static UpdateService()
    {
        try
        {
            HttpClient.DefaultRequestHeaders.UserAgent.ParseAdd("OptiCore-UpdateChecker");
            HttpClient.DefaultRequestHeaders.Accept.ParseAdd("application/vnd.github+json");
        }
        catch { }
    }

    public static bool IsNewerVersion(string remoteVersion, string localVersion)
    {
        var (rParts, rSuffix) = ParseVersion(remoteVersion);
        var (lParts, lSuffix) = ParseVersion(localVersion);
        if (rParts != lParts) return CompareTuples(rParts, lParts) > 0;
        return string.IsNullOrEmpty(rSuffix) && !string.IsNullOrEmpty(lSuffix);
    }

    private static ((int, int, int) Parts, string Suffix) ParseVersion(string v)
    {
        string[] segments = (v ?? string.Empty).Split('_', 2);
        string baseVer = segments[0];
        string suffix = segments.Length > 1 ? segments[1] : string.Empty;
        var parts = baseVer.Split('.');
        int p0 = 0, p1 = 0, p2 = 0;
        if (parts.Length > 0) int.TryParse(parts[0], out p0);
        if (parts.Length > 1) int.TryParse(parts[1], out p1);
        if (parts.Length > 2) int.TryParse(parts[2], out p2);
        return ((p0, p1, p2), suffix);
    }

    private static int CompareTuples((int, int, int) a, (int, int, int) b)
    {
        if (a.Item1 != b.Item1) return a.Item1.CompareTo(b.Item1);
        if (a.Item2 != b.Item2) return a.Item2.CompareTo(b.Item2);
        return a.Item3.CompareTo(b.Item3);
    }

    public static string GetRunningProgramPath()
    {
        try { return Environment.ProcessPath ?? string.Empty; }
        catch { return string.Empty; }
    }

    public async Task<(bool Ok, ReleaseInfo? Info, string Message)> CheckLatestReleaseAsync(
        CancellationToken ct = default)
    {
        try
        {
            using var response = await HttpClient.GetAsync(GlobalConstants.GithubApiLatestRelease, ct).ConfigureAwait(false);
            if (!response.IsSuccessStatusCode) return (false, null, "HTTP " + (int)response.StatusCode);

            string json = await response.Content.ReadAsStringAsync(ct).ConfigureAwait(false);
            using var doc = JsonDocument.Parse(json);
            var root = doc.RootElement;
            string tag = root.TryGetProperty("tag_name", out var tagElem) ? (tagElem.GetString() ?? string.Empty) : string.Empty;
            tag = tag.TrimStart('v', 'V');

            var assets = new List<ReleaseAsset>();
            if (root.TryGetProperty("assets", out var assetsElem) && assetsElem.ValueKind == JsonValueKind.Array)
            {
                foreach (var a in assetsElem.EnumerateArray())
                {
                    assets.Add(new ReleaseAsset
                    {
                        Name = a.TryGetProperty("name", out var n) ? (n.GetString() ?? string.Empty) : string.Empty,
                        BrowserDownloadUrl = a.TryGetProperty("browser_download_url", out var u) ? (u.GetString() ?? string.Empty) : string.Empty,
                    });
                }
            }

            var info = new ReleaseInfo
            {
                Version = tag,
                HtmlUrl = root.TryGetProperty("html_url", out var h) ? (h.GetString() ?? string.Empty) : string.Empty,
                Notes = root.TryGetProperty("body", out var b) ? (b.GetString() ?? string.Empty) : string.Empty,
                Assets = assets,
            };
            return (true, info, "OK");
        }
        catch (Exception ex)
        {
            return (false, null, ex.Message);
        }
    }

    /// <summary>배포 자산 우선순위: .exe (setup 제외) - OptiCore*.zip - 임의 .zip. 없으면 null.</summary>
    public static string? PickUpdateAsset(IReadOnlyList<ReleaseAsset> assets)
    {
        if (assets == null || assets.Count == 0) return null;

        foreach (var a in assets)
        {
            if (string.IsNullOrEmpty(a.Name)) continue;
            if (a.Name.EndsWith(".exe", StringComparison.OrdinalIgnoreCase) &&
                !a.Name.Contains("setup", StringComparison.OrdinalIgnoreCase))
                return a.BrowserDownloadUrl;
        }
        foreach (var a in assets)
        {
            if (string.IsNullOrEmpty(a.Name)) continue;
            if (a.Name.EndsWith(".zip", StringComparison.OrdinalIgnoreCase) &&
                a.Name.StartsWith("OptiCore", StringComparison.OrdinalIgnoreCase))
                return a.BrowserDownloadUrl;
        }
        foreach (var a in assets)
        {
            if (!string.IsNullOrEmpty(a.Name) && a.Name.EndsWith(".zip", StringComparison.OrdinalIgnoreCase))
                return a.BrowserDownloadUrl;
        }
        return null;
    }

    public async Task<(bool Ok, string NewFilePath, string Message)> DownloadNewVersionAsync(
        string downloadUrl, CancellationToken ct = default)
    {
        try
        {
            if (string.IsNullOrEmpty(downloadUrl)) return (false, string.Empty, "다운로드 URL이 비어 있습니다.");

            byte[] content = await HttpClient.GetByteArrayAsync(downloadUrl, ct).ConfigureAwait(false);
            if (content.Length == 0) return (false, string.Empty, "다운로드한 내용이 비어 있습니다.");

            bool zip = IsZipContent(content);
            string tempDir = Path.Combine(Path.GetTempPath(), "OptiCoreUpdate");
            try { Directory.CreateDirectory(tempDir); } catch { }

            if (zip)
            {
                string zipPath = Path.Combine(tempDir, "update.zip");
                await File.WriteAllBytesAsync(zipPath, content, ct).ConfigureAwait(false);

                string extractDir = Path.Combine(tempDir, "extracted");
                try { if (Directory.Exists(extractDir)) Directory.Delete(extractDir, true); } catch { }
                Directory.CreateDirectory(extractDir);
                global::System.IO.Compression.ZipFile.ExtractToDirectory(zipPath, extractDir, true);

                var exeFiles = Directory.GetFiles(extractDir, "OptiCore.exe", SearchOption.AllDirectories);
                if (exeFiles.Length == 0) return (false, string.Empty, "ZIP 안에서 OptiCore.exe를 찾지 못했습니다.");
                return (true, exeFiles[0], "다운로드 완료 (ZIP)");
            }

            string newPath = Path.Combine(tempDir, "OptiCore_new.exe");
            await File.WriteAllBytesAsync(newPath, content, ct).ConfigureAwait(false);
            return (true, newPath, "다운로드 완료 (EXE)");
        }
        catch (Exception ex)
        {
            return (false, string.Empty, "다운로드 실패: " + ex.Message);
        }
    }

    /// <summary>
    /// [v3.1.2] 청크 스트리밍 다운로드. 실시간 진행률(0~100%)을 IProgress로 보고한다.
    /// </summary>
    public async Task<(bool Ok, string Message)> DownloadWithProgressAsync(
        string downloadUrl,
        string targetPath,
        IProgress<(double Percent, double DownloadedMb, double TotalMb)> progress,
        CancellationToken ct = default)
    {
        try
        {
            if (string.IsNullOrEmpty(downloadUrl)) return (false, "다운로드 URL이 비어 있습니다.");
            if (string.IsNullOrEmpty(targetPath)) return (false, "저장 경로가 비어 있습니다.");

            string newPath = targetPath + ".new";
            try { Directory.CreateDirectory(Path.GetDirectoryName(newPath) ?? "."); } catch { }

            using var response = await HttpClient.GetAsync(downloadUrl, HttpCompletionOption.ResponseHeadersRead, ct).ConfigureAwait(false);
            if (!response.IsSuccessStatusCode)
                return (false, "HTTP 오류: " + (int)response.StatusCode + " " + response.ReasonPhrase);

            long totalBytes = response.Content.Headers.ContentLength ?? -1L;

            using (var src = await response.Content.ReadAsStreamAsync(ct).ConfigureAwait(false))
            using (var dst = new FileStream(newPath, FileMode.Create, FileAccess.Write, FileShare.None, 81920, useAsync: true))
            {
                var buffer = new byte[81920];
                long downloaded = 0;
                int read;
                while ((read = await src.ReadAsync(buffer.AsMemory(0, buffer.Length), ct).ConfigureAwait(false)) > 0)
                {
                    await dst.WriteAsync(buffer.AsMemory(0, read), ct).ConfigureAwait(false);
                    downloaded += read;

                    double downloadedMb = downloaded / 1024.0 / 1024.0;
                    double totalMb = totalBytes > 0 ? totalBytes / 1024.0 / 1024.0 : 0;
                    double percent = totalBytes > 0 ? (downloaded * 100.0 / totalBytes) : 0;
                    if (percent > 100.0) percent = 100.0;

                    try { progress?.Report((percent, downloadedMb, totalMb)); } catch { }
                }
            }

            long finalSize = 0;
            try { finalSize = new FileInfo(newPath).Length; } catch { }
            if (finalSize <= 0) return (false, "다운로드한 파일이 0바이트입니다.");

            try
            {
                if (File.Exists(targetPath)) { try { File.Delete(targetPath); } catch { } }
                File.Move(newPath, targetPath, overwrite: true);
            }
            catch (Exception ex)
            {
                return (false, "임시 파일 이동 실패: " + ex.Message);
            }

            return (true, "다운로드 완료: " + (finalSize / 1024.0 / 1024.0).ToString("F2") + " MB");
        }
        catch (OperationCanceledException) { return (false, "다운로드가 취소되었습니다."); }
        catch (Exception ex) { return (false, "다운로드 실패: " + ex.Message); }
    }
    private static bool IsZipContent(byte[] content)
    {
        if (content.Length < 4) return false;
        return content[0] == 0x50 && content[1] == 0x4B &&
               (content[2] == 0x03 || content[2] == 0x05 || content[2] == 0x07);
    }

    /// <summary>
    /// 실행 중인 자기 exe를 새 파일로 교체한 뒤 재기동하는 분리 프로세스를 띄운다.
    /// 호출자는 이어서 Application.Current.Shutdown(0)을 호출해야 한다.
    /// </summary>
    public static bool LaunchUpdaterAndExit(string newFilePath, string targetExePath, int currentPid)
    {
        try
        {
            if (string.IsNullOrEmpty(newFilePath) || !File.Exists(newFilePath)) return false;
            if (string.IsNullOrEmpty(targetExePath)) return false;

            string safeNew = newFilePath.Replace("'", "''");
            string safeTarget = targetExePath.Replace("'", "''");

            string script =
                "$ErrorActionPreference = 'SilentlyContinue'; " +
                "$parentPid = " + currentPid + "; " +
                "$newPath = '" + safeNew + "'; " +
                "$targetPath = '" + safeTarget + "'; " +
                "$deadline = (Get-Date).AddSeconds(10); " +
                "while ((Get-Process -Id $parentPid -ErrorAction SilentlyContinue) -and ((Get-Date) -lt $deadline)) { Start-Sleep -Milliseconds 200 }; " +
                "Start-Sleep -Milliseconds 500; " +
                "for ($i = 0; $i -lt 20; $i++) { " +
                "  try { " +
                "    if (Test-Path $newPath) { " +
                "      Copy-Item -Path $newPath -Destination $targetPath -Force -ErrorAction Stop; " +
                "      Start-Process -FilePath $targetPath -ErrorAction SilentlyContinue; " +
                "      break; " +
                "    } " +
                "  } catch { Start-Sleep -Milliseconds 300 } " +
                "}";

            var psi = new global::System.Diagnostics.ProcessStartInfo
            {
                FileName = "powershell.exe",
                UseShellExecute = false,
                CreateNoWindow = true,
            };
            psi.ArgumentList.Add("-NoProfile");
            psi.ArgumentList.Add("-NonInteractive");
            psi.ArgumentList.Add("-WindowStyle");
            psi.ArgumentList.Add("Hidden");
            psi.ArgumentList.Add("-ExecutionPolicy");
            psi.ArgumentList.Add("Bypass");
            psi.ArgumentList.Add("-Command");
            psi.ArgumentList.Add(script);

            var proc = global::System.Diagnostics.Process.Start(psi);
            return proc is not null;
        }
        catch
        {
            return false;
        }
    }
}
