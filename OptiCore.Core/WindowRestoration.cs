using System.Text;
using OptiCore.Core.Win32;

namespace OptiCore.Core;

/// <summary>
/// 이미 실행 중인 OptiCore 창을 찾아 화면 앞으로 복원한다.
/// v2.2.1 core/win32.find_window_by_title / force_foreground_window / restore_existing_instance 이식.
/// </summary>
public static class WindowRestoration
{
    /// <summary>제목이 접두사로 시작하는 다른 프로세스의 가시 창을 찾는다.</summary>
    public static IntPtr FindWindowByTitlePrefix(string titlePrefix)
    {
        IntPtr found = IntPtr.Zero;
        int myPid = Environment.ProcessId;

        User32.EnumWindowsProc callback = (hwnd, _) =>
        {
            try
            {
                // v3.0.0: 숨겨진 창도 복원 가능하도록 IsWindowVisible 체크 제거

                User32.GetWindowThreadProcessId(hwnd, out uint pid);
                if ((int)pid == myPid) return true; // 자기 자신의 창 제외

                int len = User32.GetWindowTextLength(hwnd);
                if (len <= 0) return true;

                var buf = new StringBuilder(len + 1);
                User32.GetWindowText(hwnd, buf, buf.Capacity);
                if (buf.ToString().StartsWith(titlePrefix, StringComparison.Ordinal))
                {
                    found = hwnd;
                    return false; // 첫 번째만
                }
            }
            catch { /* 무시 */ }
            return true;
        };

        try
        {
            User32.EnumWindows(callback, IntPtr.Zero);
        }
        catch { /* 무시 */ }
        return found;
    }

    /// <summary>
    /// 창을 복원(Restore)하고 화면 최상단으로 끌어올린다.
    /// Windows는 다른 프로세스의 SetForegroundWindow를 차단하므로 문서화된 우회 절차를 순서대로 시도한다.
    /// </summary>
    public static bool ForceForegroundWindow(IntPtr hwnd)
    {
        if (hwnd == IntPtr.Zero) return false;
        try
        {
            if (User32.IsIconic(hwnd)) User32.ShowWindow(hwnd, User32.SW_RESTORE);
            else User32.ShowWindow(hwnd, User32.SW_SHOW);

            IntPtr fgHwnd = User32.GetForegroundWindow();
            uint targetThread = User32.GetWindowThreadProcessId(hwnd, IntPtr.Zero);
            uint fgThread = fgHwnd != IntPtr.Zero ? User32.GetWindowThreadProcessId(fgHwnd, IntPtr.Zero) : 0;

            bool attached = false;
            if (fgThread != 0 && targetThread != 0 && fgThread != targetThread)
            {
                attached = User32.AttachThreadInput(fgThread, targetThread, true);
            }

            bool ok = User32.SetForegroundWindow(hwnd);
            User32.BringWindowToTop(hwnd);

            if (attached) User32.AttachThreadInput(fgThread, targetThread, false);

            if (!ok)
            {
                uint flags = User32.SWP_NOMOVE | User32.SWP_NOSIZE | User32.SWP_SHOWWINDOW;
                User32.SetWindowPos(hwnd, User32.HWND_TOPMOST, 0, 0, 0, 0, flags);
                User32.SetWindowPos(hwnd, User32.HWND_NOTOPMOST, 0, 0, 0, 0, flags);
                ok = true;
            }
            return ok;
        }
        catch
        {
            return false;
        }
    }

    /// <summary>이미 떠 있는 OptiCore 창을 찾아 화면 앞으로 복원한다.</summary>
    public static bool RestoreExistingInstance(string titlePrefix)
    {
        IntPtr hwnd = FindWindowByTitlePrefix(titlePrefix);
        return hwnd != IntPtr.Zero && ForceForegroundWindow(hwnd);
    }
}
