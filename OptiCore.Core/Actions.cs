using System.Diagnostics;
using System.Runtime.InteropServices;
using OptiCore.Core.Win32;

namespace OptiCore.Core;

/// <summary>
/// 시스템을 실제로 "변경"하는 저수준 동작. v2.2.1 core/actions.py 이식.
/// UI를 전혀 알지 못하며, 결과는 (Ok, Message) 튜플로만 돌려준다.
/// </summary>
public static class Actions
{
    // =================================================================
    // 정적 초기화 — CP949(OEM 한글 콘솔) 인코딩 지원 등록
    // =================================================================
    static Actions()
    {
        try
        {
            System.Text.Encoding.RegisterProvider(
                System.Text.CodePagesEncodingProvider.Instance);
        }
        catch { /* 이미 등록된 경우 무시 */ }
    }

    /// <summary>
    /// 콘솔 출력 인코딩을 결정한다.
    /// 한글 Windows는 OEM 코드페이지 949를 사용하므로 CP949로 디코딩해야
    /// 한글이 외계어로 깨지지 않는다.
    /// </summary>
    private static System.Text.Encoding GetConsoleEncoding()
    {
        try { return System.Text.Encoding.GetEncoding(949); }
        catch { return System.Text.Encoding.UTF8; }
    }
    private const uint CREATE_NO_WINDOW = 0x08000000;

    /// <summary>
    /// 공용 CLI 실행 래퍼. v2.2.1 core/actions._run_cli 이식.
    /// </summary>
    public static (bool Ok, string Output) RunCli(
        IReadOnlyList<string> args, int timeoutSeconds = 30, bool shell = false)
    {
        if (args.Count == 0) return (false, "실행할 명령이 없습니다.");

        try
        {
            var psi = new ProcessStartInfo
            {
                FileName = shell ? "cmd.exe" : args[0],
                RedirectStandardOutput = true,
                RedirectStandardError = true,
                UseShellExecute = false,
                CreateNoWindow = true,
                StandardOutputEncoding = GetConsoleEncoding(),
                StandardErrorEncoding = GetConsoleEncoding(),
            };

            if (shell)
            {
                var sb = new System.Text.StringBuilder("/c ");
                for (int i = 0; i < args.Count; i++)
                {
                    if (i > 0) sb.Append(' ');
                    sb.Append(args[i]);
                }
                psi.Arguments = sb.ToString();
            }
            else
            {
                for (int i = 1; i < args.Count; i++) psi.ArgumentList.Add(args[i]);
            }

            using var proc = new Process { StartInfo = psi };
            if (!proc.Start()) return (false, "프로세스를 시작할 수 없습니다.");

            string stdout = proc.StandardOutput.ReadToEnd();
            string stderr = proc.StandardError.ReadToEnd();
            if (!proc.WaitForExit(timeoutSeconds * 1000))
            {
                try { proc.Kill(entireProcessTree: true); } catch { /* 무시 */ }
                return (false, "명령 실행 시간이 초과되었습니다.");
            }

            string combined = (stdout + stderr).Trim();
            return (proc.ExitCode == 0, combined);
        }
        catch (System.ComponentModel.Win32Exception)
        {
            return (false, "명령을 찾을 수 없습니다 (해당 기능이 이 시스템에 없을 수 있습니다).");
        }
        catch (Exception ex)
        {
            return (false, $"실행 오류: {ex.Message}");
        }
    }

    /// <summary>Windows DNS 캐시를 초기화한다 (ipconfig /flushdns).</summary>
    public static (bool Ok, string Message) FlushDns()
    {
        var (ok, output) = RunCli(new[] { "ipconfig", "/flushdns" }, timeoutSeconds: 10);
        return (ok, string.IsNullOrWhiteSpace(output) ? (ok ? "완료" : "실패") : output);
    }

    /// <summary>
    /// PowerShell을 통해 시스템 복구 지점을 생성한다. 관리자 권한 필요.
    /// v2.2.1 create_restore_point 이식(유일하게 PowerShell을 유지하는 항목).
    /// </summary>
    public static (bool Ok, string Message) CreateRestorePoint()
    {
        var (ok, output) = RunCli(new[]
        {
            "powershell", "-NoProfile", "-NonInteractive", "-Command",
            "Checkpoint-Computer -Description 'OptiCore' -RestorePointType 'MODIFY_SETTINGS'",
        }, timeoutSeconds: 60);

        if (ok) return (true, "복구 지점을 생성했습니다.");
        return (false,
            $"복구 지점 생성에 실패했습니다:\n{output}\n\n" +
            "참고: Windows는 기본적으로 24시간에 1번만 복구 지점 생성을 허용합니다.");
    }

    /// <summary>파일을 영구 삭제하지 않고 휴지통으로 이동한다(SHFileOperationW 기반).</summary>
    public static bool MoveFileToTrash(string filepath)
    {
        if (string.IsNullOrEmpty(filepath)) return false;
        try
        {
            // SHFileOperationW의 pFrom은 "이중 null 종료" 문자열이어야 한다.
            var op = new Shell32.SHFILEOPSTRUCT
            {
                hwnd = IntPtr.Zero,
                wFunc = Shell32.FO_DELETE,
                pFrom = filepath + "\0\0",
                pTo = null,
                fFlags = (ushort)(Shell32.FOF_ALLOWUNDO
                                  | Shell32.FOF_NOCONFIRMATION
                                  | Shell32.FOF_SILENT
                                  | Shell32.FOF_NOERRORUI),
                fAnyOperationsAborted = false,
                hNameMappings = IntPtr.Zero,
                lpszProgressTitle = null,
            };
            int result = Shell32.SHFileOperation(ref op);
            return result == 0 && !op.fAnyOperationsAborted;
        }
        catch
        {
            return false;
        }
    }

    /// <summary>지정 PID의 프로세스를 종료하지 않고 워킹셋만 회수한다(MemoryPurger 위임).</summary>
    public static bool TrimProcessWorkingSet(int pid) => MemoryPurger.EmptyWorkingSet(pid);
}
