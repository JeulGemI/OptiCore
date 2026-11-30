using System;
using System.Diagnostics;

namespace OptiCore.UI.Helpers
{
    public static class WindowsStartupTaskHelper
    {
        private const string TaskName = "OptiCore_AutoStart";

        public static bool IsRegistered()
        {
            try
            {
                var psi = new ProcessStartInfo
                {
                    FileName = "schtasks.exe",
                    Arguments = $"/Query /TN \"{TaskName}\"",
                    CreateNoWindow = true,
                    UseShellExecute = false,
                    RedirectStandardOutput = true,
                    RedirectStandardError = true
                };
                using var proc = Process.Start(psi);
                if (proc == null) return false;
                proc.WaitForExit(4000);
                return proc.ExitCode == 0;
            }
            catch
            {
                return false;
            }
        }

        public static (bool Success, string ErrorMessage) SetStartupEnabled(bool enable)
        {
            try
            {
                if (enable)
                {
                    string? exePath = Environment.ProcessPath;
                    if (string.IsNullOrWhiteSpace(exePath))
                    {
                        exePath = Process.GetCurrentProcess().MainModule?.FileName;
                    }
                    if (string.IsNullOrWhiteSpace(exePath))
                    {
                        return (false, "실행 파일 경로를 확인할 수 없습니다.");
                    }

                    string trValue = $"\\\"{exePath}\\\" --startup";
                    var psi = new ProcessStartInfo
                    {
                        FileName = "schtasks.exe",
                        Arguments = $"/Create /F /TN \"{TaskName}\" /SC ONLOGON /RL HIGHEST /TR \"{trValue}\"",
                        CreateNoWindow = true,
                        UseShellExecute = false,
                        RedirectStandardOutput = true,
                        RedirectStandardError = true
                    };
                    using var proc = Process.Start(psi);
                    if (proc == null) return (false, "작업 스케줄러를 호출하지 못했습니다.");
                    string err = proc.StandardError.ReadToEnd();
                    proc.WaitForExit(5000);
                    return proc.ExitCode == 0
                        ? (true, string.Empty)
                        : (false, string.IsNullOrWhiteSpace(err) ? $"등록 실패 (코드 {proc.ExitCode})" : err.Trim());
                }
                else
                {
                    var psi = new ProcessStartInfo
                    {
                        FileName = "schtasks.exe",
                        Arguments = $"/Delete /F /TN \"{TaskName}\"",
                        CreateNoWindow = true,
                        UseShellExecute = false,
                        RedirectStandardOutput = true,
                        RedirectStandardError = true
                    };
                    using var proc = Process.Start(psi);
                    if (proc == null) return (false, "작업 스케줄러를 호출하지 못했습니다.");
                    proc.WaitForExit(5000);
                    // 이미 삭제되어 없는 경우도 성공 처리
                    return (true, string.Empty);
                }
            }
            catch (Exception ex)
            {
                return (false, ex.Message);
            }
        }
    }
}