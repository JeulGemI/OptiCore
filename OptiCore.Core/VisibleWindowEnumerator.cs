using System.Diagnostics;
using System.Text;
using OptiCore.Core.Win32;

namespace OptiCore.Core;

/// <summary>
/// 화면에 실제로 보이는 최상위 창 한 건.
/// v2.2.1 core/win32.get_visible_window_processes 반환 튜플의 DTO.
/// </summary>
public sealed record VisibleWindowInfo(IntPtr Hwnd, string Title, string ExeName, string FullPath, int Pid);

/// <summary>
/// OBS 게임 캡처처럼 "화면에 실제로 보이는 창"을 열거해 실제 3D 렌더링 바이너리 이름을 얻는다.
/// v2.2.1 core/win32.get_visible_window_processes 이식. UWP 프레임 호스트 우회 포함.
/// </summary>
public static class VisibleWindowEnumerator
{
    private static readonly HashSet<string> ShellClassBlocklist = new(StringComparer.OrdinalIgnoreCase)
    {
        "progman", "shell_traywnd", "windows.ui.core.corewindow",
        "worker w", "button", "dv2controlhost", "msctfime ui",
    };
    private const int MinVisibleWindowSize = 100;
    private const string UwpFrameHostName = "applicationframehost.exe";
    private const string UwpCoreWindowClass = "windows.ui.core.corewindow";

    public static IReadOnlyList<VisibleWindowInfo> GetVisibleWindowProcesses()
    {
        var results = new List<VisibleWindowInfo>();
        int myPid = Environment.ProcessId;

        User32.EnumWindowsProc callback = (hwnd, _) =>
        {
            try
            {
                if (!User32.IsWindowVisible(hwnd)) return true;

                int len = User32.GetWindowTextLength(hwnd);
                if (len <= 0) return true;
                var titleBuf = new StringBuilder(len + 1);
                User32.GetWindowText(hwnd, titleBuf, titleBuf.Capacity);
                string title = titleBuf.ToString().Trim();
                if (title.Length == 0) return true;

                var classBuf = new StringBuilder(256);
                User32.GetClassName(hwnd, classBuf, classBuf.Capacity);
                if (ShellClassBlocklist.Contains(classBuf.ToString().Trim())) return true;

                if (!User32.GetWindowRect(hwnd, out User32.RECT rect)) return true;
                int width = rect.Right - rect.Left;
                int height = rect.Bottom - rect.Top;
                if (width < MinVisibleWindowSize || height < MinVisibleWindowSize) return true;

                User32.GetWindowThreadProcessId(hwnd, out uint pid);
                if (pid == 0 || pid == (uint)myPid) return true;

                string exeName, fullPath;
                int reportPid = (int)pid;
                try
                {
                    using var proc = Process.GetProcessById((int)pid);
                    exeName = proc.ProcessName + ".exe";
                    try { fullPath = proc.MainModule?.FileName ?? string.Empty; }
                    catch { fullPath = string.Empty; }
                }
                catch
                {
                    return true; // 권한 부족 프로세스는 조용히 건너뛴다
                }

                if (string.IsNullOrEmpty(exeName)) return true;

                if (string.Equals(exeName, UwpFrameHostName, StringComparison.OrdinalIgnoreCase))
                {
                    var resolved = ResolveUwpCoreWindowProcess(hwnd);
                    if (resolved is null) return true;
                    (exeName, fullPath, reportPid) = resolved.Value;
                }

                results.Add(new VisibleWindowInfo(hwnd, title, exeName, fullPath, reportPid));
            }
            catch
            {
                // 창 하나 처리 실패가 전체 열거를 막지 않게 한다
            }
            return true;
        };

        try
        {
            User32.EnumWindows(callback, IntPtr.Zero);
        }
        catch
        {
            return Array.Empty<VisibleWindowInfo>();
        }
        return results;
    }

    /// <summary>
    /// ApplicationFrameHost.exe가 소유한 UWP 프레임 창 아래에서 실제 앱 프로세스(자식 CoreWindow)를 찾는다.
    /// </summary>
    private static (string ExeName, string FullPath, int Pid)? ResolveUwpCoreWindowProcess(IntPtr hwnd)
    {
        int foundPid = 0;
        User32.EnumWindowsProc childCallback = (child, _) =>
        {
            try
            {
                var classBuf = new StringBuilder(256);
                User32.GetClassName(child, classBuf, classBuf.Capacity);
                if (!string.Equals(classBuf.ToString().Trim(), UwpCoreWindowClass, StringComparison.OrdinalIgnoreCase))
                    return true;

                User32.GetWindowThreadProcessId(child, out uint childPid);
                if (childPid != 0)
                {
                    foundPid = (int)childPid;
                    return false; // 찾았으니 자식 열거 중단
                }
            }
            catch { /* 무시 */ }
            return true;
        };

        try
        {
            User32.EnumChildWindows(hwnd, childCallback, IntPtr.Zero);
        }
        catch
        {
            return null;
        }

        if (foundPid == 0) return null;
        try
        {
            using var proc = Process.GetProcessById(foundPid);
            string exe = proc.ProcessName + ".exe";
            string path;
            try { path = proc.MainModule?.FileName ?? string.Empty; }
            catch { path = string.Empty; }
            return (exe, path, foundPid);
        }
        catch
        {
            return null;
        }
    }
}
