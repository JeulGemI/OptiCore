using System;
using System.Runtime.InteropServices;

namespace OptiCore.Core.Win32;

/// <summary>
/// [v3.4.0] Win32 ClipCursor 마우스 커서 락 헬퍼.
/// </summary>
/// <remarks>
/// [안전] 반드시 Unlock()을 호출해야 함.
/// ProcessExit / UnhandledException / Dispose에서 다중 방어 (CursorLockService에서 담당).
/// </remarks>
public static class CursorLockHelper
{
    private const int SM_CXSCREEN = 0;
    private const int SM_CYSCREEN = 1;

    [StructLayout(LayoutKind.Sequential)]
    internal struct RECT
    {
        public int Left;
        public int Top;
        public int Right;
        public int Bottom;
    }

    [DllImport("user32.dll", EntryPoint = "ClipCursor", SetLastError = true)]
    private static extern bool ClipCursorNative(IntPtr lpRect);

    [DllImport("user32.dll", EntryPoint = "ClipCursor", SetLastError = true)]
    private static extern bool ClipCursorNative(ref RECT lpRect);

    [DllImport("user32.dll", SetLastError = true)]
    private static extern IntPtr GetForegroundWindow();

    [DllImport("user32.dll", SetLastError = true)]
    private static extern bool GetWindowRect(IntPtr hWnd, out RECT lpRect);

    [DllImport("user32.dll")]
    private static extern int GetSystemMetrics(int nIndex);

    private static volatile bool _isLocked;

    /// <summary>현재 락 상태.</summary>
    public static bool IsLocked => _isLocked;

    /// <summary>주 모니터 영역(SM_CXSCREEN × SM_CYSCREEN)으로 커서 클리핑.</summary>
    public static bool LockToPrimaryMonitor()
    {
        try
        {
            int w = GetSystemMetrics(SM_CXSCREEN);
            int h = GetSystemMetrics(SM_CYSCREEN);
            if (w <= 0 || h <= 0) return false;

            var rect = new RECT { Left = 0, Top = 0, Right = w, Bottom = h };
            bool ok = ClipCursorNative(ref rect);
            _isLocked = ok;
            return ok;
        }
        catch { _isLocked = false; return false; }
    }

    /// <summary>포그라운드 윈도우 영역으로 커서 클리핑.</summary>
    public static bool LockToActiveWindow()
    {
        try
        {
            IntPtr hwnd = GetForegroundWindow();
            if (hwnd == IntPtr.Zero) return false;

            if (!GetWindowRect(hwnd, out RECT rect)) return false;
            if (rect.Right <= rect.Left || rect.Bottom <= rect.Top) return false;

            bool ok = ClipCursorNative(ref rect);
            _isLocked = ok;
            return ok;
        }
        catch { _isLocked = false; return false; }
    }

    /// <summary>커서 클리핑 해제. 예외 발생해도 상태는 false로 설정.</summary>
    public static void Unlock()
    {
        try { ClipCursorNative(IntPtr.Zero); }
        catch { /* 무시 */ }
        finally { _isLocked = false; }
    }
}
