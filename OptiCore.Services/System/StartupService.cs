using System.Diagnostics;
using Microsoft.Win32;
using OptiCore.Core;
using OptiCore.Models.DTOs;

namespace OptiCore.Services.System;

/// <summary>
/// 시작 프로그램 스캔/토글/삭제. v2.2.1 features/startup.py 이식.
/// </summary>
/// <remarks>
/// <para>
/// [되돌리기 원칙] 비활성화는 삭제가 아니라 Run 키 → Run_OptiCoreDisabled 키로 "값 이동"이다.
/// 폴더 항목은 파일명 앞에 disabled_ 접두어를 붙이는 방식으로 토글한다.
/// </para>
/// <para>
/// [파일 자체 보존] 삭제는 "자동 실행 등록"만 지우며 프로그램 파일 자체는 건드리지 않는다.
/// </para>
/// <para>
/// [UI 용어 확정] 시작프로그램 스위치 상태는 "사용 / 사용 안 함"으로 표시한다.
/// 이 서비스는 <see cref="StartupItem.Enabled"/> bool만 반환하고 라벨링은 UI 책임이다.
/// </para>
/// </remarks>
public sealed class StartupService
{
    private const string RunKeyPath = @"Software\Microsoft\Windows\CurrentVersion\Run";
    private const string RunDisabledKeyPath = @"Software\Microsoft\Windows\CurrentVersion\Run_OptiCoreDisabled";

    /// <summary>HKCU/HKLM Run 키 + 시작 폴더를 스캔한다.</summary>
    public Task<IReadOnlyList<StartupItem>> ListAsync(CancellationToken ct = default)
    {
        return Task.Run<IReadOnlyList<StartupItem>>(() =>
        {
            ct.ThrowIfCancellationRequested();
            var items = new List<StartupItem>();

            // HKCU / HKLM
            foreach (var (hive, hiveName) in new[]
            {
                (RegistryHive.CurrentUser, StartupSource.Hkcu),
                (RegistryHive.LocalMachine, StartupSource.Hklm),
            })
            {
                foreach (var (keyPath, enabled) in new[]
                {
                    (RunKeyPath, true),
                    (RunDisabledKeyPath, false),
                })
                {
                    var values = RegistryHelper.EnumValues(hive, keyPath);
                    foreach (var (name, value) in values)
                    {
                        items.Add(new StartupItem
                        {
                            Source = hiveName,
                            Name = name,
                            Command = value?.ToString() ?? string.Empty,
                            Enabled = enabled,
                            KeyPath = keyPath,
                        });
                    }
                }
            }

            // 시작 폴더
            string? folder = GetStartupFolderPath();
            if (folder is not null && Directory.Exists(folder))
            {
                try
                {
                    foreach (var file in Directory.GetFiles(folder))
                    {
                        string fname = Path.GetFileName(file);
                        bool enabled = !fname.StartsWith("disabled_", StringComparison.OrdinalIgnoreCase);
                        items.Add(new StartupItem
                        {
                            Source = StartupSource.Folder,
                            Name = fname,
                            Command = file,
                            Enabled = enabled,
                            KeyPath = folder,
                        });
                    }
                }
                catch { /* 권한 부족 무시 */ }
            }

            return (IReadOnlyList<StartupItem>)items;
        }, ct);
    }

    /// <summary>레지스트리/폴더 항목의 활성/비활성을 토글한다.</summary>
    public Task<(bool Ok, string Message)> ToggleAsync(StartupItem item, bool enable, CancellationToken ct = default)
    {
        return Task.Run(() =>
        {
            ct.ThrowIfCancellationRequested();
            try
            {
                if (item.Source is StartupSource.Hkcu or StartupSource.Hklm)
                {
                    var hive = item.Source == StartupSource.Hkcu
                        ? RegistryHive.CurrentUser
                        : RegistryHive.LocalMachine;

                    string srcPath = enable ? RunDisabledKeyPath : RunKeyPath;
                    string dstPath = enable ? RunKeyPath : RunDisabledKeyPath;

                    // 원본 값 읽기
                    var (readOk, value, readMsg) = RegistryHelper.ReadValue(hive, srcPath, item.Name);
                    if (!readOk || value is null)
                    {
                        return (false, "원본 값을 읽지 못했습니다: " + readMsg);
                    }

                    // 대상 키에 쓰기
                    var (writeOk, writeMsg) = RegistryHelper.SetValue(
                        hive, dstPath, item.Name, value, RegistryValueKind.String);
                    if (!writeOk) return (false, writeMsg);

                    // 원본 키에서 삭제
                    RegistryHelper.DeleteValue(hive, srcPath, item.Name);
                    return (true, "완료");
                }

                if (item.Source == StartupSource.Folder)
                {
                    string folder = GetStartupFolderPath() ?? string.Empty;
                    if (string.IsNullOrEmpty(folder)) return (false, "시작 폴더를 찾을 수 없습니다.");

                    string baseName = Path.GetFileName(item.Command);
                    string fullPath = item.Command;

                    if (enable && baseName.StartsWith("disabled_", StringComparison.OrdinalIgnoreCase))
                    {
                        string newName = baseName.Substring("disabled_".Length);
                        string newPath = Path.Combine(folder, newName);
                        File.Move(fullPath, newPath, overwrite: false);
                    }
                    else if (!enable && !baseName.StartsWith("disabled_", StringComparison.OrdinalIgnoreCase))
                    {
                        string newPath = Path.Combine(folder, "disabled_" + baseName);
                        File.Move(fullPath, newPath, overwrite: false);
                    }
                    return (true, "완료");
                }

                return (false, "알 수 없는 항목 유형입니다.");
            }
            catch (UnauthorizedAccessException)
            {
                return (false, "권한이 없습니다. 관리자 권한으로 다시 실행해주세요.");
            }
            catch (Exception ex)
            {
                return (false, "처리 실패: " + ex.Message);
            }
        }, ct);
    }

    /// <summary>시작프로그램 항목을 삭제한다(등록만 삭제, 프로그램 파일 보존).</summary>
    public Task<(bool Ok, string Message)> DeleteAsync(StartupItem item, CancellationToken ct = default)
    {
        return Task.Run(() =>
        {
            ct.ThrowIfCancellationRequested();
            try
            {
                if (item.Source is StartupSource.Hkcu or StartupSource.Hklm)
                {
                    var hive = item.Source == StartupSource.Hkcu
                        ? RegistryHive.CurrentUser
                        : RegistryHive.LocalMachine;
                    return RegistryHelper.DeleteValue(hive, item.KeyPath, item.Name);
                }

                if (item.Source == StartupSource.Folder)
                {
                    return Actions.MoveFileToTrash(item.Command)
                        ? (true, "완료")
                        : (false, "휴지통 이동 실패");
                }

                return (false, "알 수 없는 항목 유형입니다.");
            }
            catch (UnauthorizedAccessException)
            {
                return (false, "권한이 없습니다.");
            }
            catch (FileNotFoundException)
            {
                return (true, "이미 삭제됨");
            }
            catch (Exception ex)
            {
                return (false, "삭제 실패: " + ex.Message);
            }
        }, ct);
    }

    /// <summary>탐색기에서 해당 파일 위치를 연다(선택 상태).</summary>
    public (bool Ok, string Message) OpenInExplorer(string path)
    {
        if (string.IsNullOrWhiteSpace(path)) return (false, "경로를 찾을 수 없습니다.");
        try
        {
            if (File.Exists(path))
            {
                var psi = new ProcessStartInfo
                {
                    FileName = "explorer.exe",
                    Arguments = "/select,\"" + path + "\"",
                    UseShellExecute = true,
                };
                Process.Start(psi);
                return (true, "탐색기를 열었습니다.");
            }
            string? dir = Path.GetDirectoryName(path);
            if (!string.IsNullOrEmpty(dir) && Directory.Exists(dir))
            {
                var psi = new ProcessStartInfo { FileName = "explorer.exe", Arguments = "\"" + dir + "\"", UseShellExecute = true };
                Process.Start(psi);
                return (true, "탐색기를 열었습니다.");
            }
            return (false, "경로를 찾을 수 없습니다.");
        }
        catch (Exception ex)
        {
            return (false, "탐색기 열기 실패: " + ex.Message);
        }
    }

    private static string? GetStartupFolderPath()
    {
        string appData = Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData);
        if (string.IsNullOrEmpty(appData)) return null;
        return Path.Combine(appData, "Microsoft", "Windows", "Start Menu", "Programs", "Startup");
    }

    // =================================================================
    // [v3.0.0] Windows 작업 스케줄러 기반 자동 시작
    //   - schtasks /rl highest 로 UAC 창 없이 관리자 권한 실행
    //   - Run 키 방식(위)과 별개로 운영 (더 강력한 권한)
    // =================================================================
    private const string TaskName = "OptiCoreAutoStart";

    /// <summary>자동 시작 작업을 등록한다. 관리자 권한 필요.</summary>
    public Task<(bool Ok, string Message)> EnableAutoStartAsync(CancellationToken ct = default)
    {
        return Task.Run(() =>
        {
            ct.ThrowIfCancellationRequested();
            try
            {
                string exePath = Environment.ProcessPath ?? string.Empty;
                if (string.IsNullOrEmpty(exePath))
                {
                    return (false, "실행 파일 경로를 확인할 수 없습니다.");
                }

                // /tr "경로" --autostart : 인자까지 포함
                string trValue = "\"" + exePath + "\" --autostart";

                var (ok, output) = OptiCore.Core.Actions.RunCli(new[]
                {
                    "schtasks", "/create",
                    "/tn", TaskName,
                    "/tr", trValue,
                    "/sc", "onlogon",
                    "/rl", "highest",
                    "/f",
                }, timeoutSeconds: 20);

                if (ok)
                {
                    return (true, "자동 시작이 등록되었습니다. (UAC 창 없이 실행)");
                }
                return (false, "자동 시작 등록 실패: " + (string.IsNullOrWhiteSpace(output) ? "알 수 없는 오류" : output));
            }
            catch (Exception ex)
            {
                return (false, "자동 시작 등록 예외: " + ex.Message);
            }
        }, ct);
    }

    /// <summary>자동 시작 작업을 해제한다.</summary>
    public Task<(bool Ok, string Message)> DisableAutoStartAsync(CancellationToken ct = default)
    {
        return Task.Run(() =>
        {
            ct.ThrowIfCancellationRequested();
            try
            {
                var (ok, output) = OptiCore.Core.Actions.RunCli(new[]
                {
                    "schtasks", "/delete",
                    "/tn", TaskName,
                    "/f",
                }, timeoutSeconds: 20);

                if (ok)
                {
                    return (true, "자동 시작이 해제되었습니다.");
                }

                // 이미 없으면 성공으로 간주
                if (!string.IsNullOrEmpty(output) &&
                    (output.Contains("찾을 수 없") || output.Contains("cannot find", StringComparison.OrdinalIgnoreCase)))
                {
                    return (true, "자동 시작이 이미 해제된 상태입니다.");
                }
                return (false, "자동 시작 해제 실패: " + output);
            }
            catch (Exception ex)
            {
                return (false, "자동 시작 해제 예외: " + ex.Message);
            }
        }, ct);
    }

    /// <summary>자동 시작 작업이 현재 등록되어 있는지 확인한다.</summary>
    public Task<bool> IsAutoStartEnabledAsync(CancellationToken ct = default)
    {
        return Task.Run(() =>
        {
            try
            {
                var (ok, output) = OptiCore.Core.Actions.RunCli(new[]
                {
                    "schtasks", "/query",
                    "/tn", TaskName,
                }, timeoutSeconds: 10);
                return ok;
            }
            catch
            {
                return false;
            }
        }, ct);
    }
}
