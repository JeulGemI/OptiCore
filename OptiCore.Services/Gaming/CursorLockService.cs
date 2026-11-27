using System;
using System.Threading;
using OptiCore.Core.Win32;

namespace OptiCore.Services.Gaming;

/// <summary>커서 락 모드.</summary>
public enum CursorLockMode
{
    PrimaryMonitor,
    ActiveWindow,
}

/// <summary>
/// [v3.4.0] 커서 락 서비스. ClipCursor 다중 방어.
/// </summary>
/// <remarks>
/// [안전]
/// 1. AppDomain.ProcessExit / UnhandledException → Unlock
/// 2. IDisposable → Unlock
/// 3. IdleTimeout (5분) → 자동 Unlock
/// 4. Unlock은 try/finally로 상태 강제 초기화
/// </remarks>
public sealed class CursorLockService : IDisposable
{
    private static readonly TimeSpan IdleTimeout = TimeSpan.FromMinutes(5);

    private readonly object _sync = new();
    private readonly Timer _idleTimer;
    private bool _disposed;
    private bool _isActive;
    private CursorLockMode _currentMode = CursorLockMode.PrimaryMonitor;

    public CursorLockService()
    {
        _idleTimer = new Timer(OnIdleTimeout, null, Timeout.Infinite, Timeout.Infinite);
        AppDomain.CurrentDomain.ProcessExit += OnProcessExit;
        AppDomain.CurrentDomain.UnhandledException += OnUnhandledException;
    }

    public bool IsActive { get { lock (_sync) return _isActive; } }
    public CursorLockMode CurrentMode { get { lock (_sync) return _currentMode; } }

    /// <summary>[v3.4.0 Phase 4-C] 락 상태 변경 알림 (Enable/Disable 후 발화).</summary>
    public event Action? StateChanged;

    /// <summary>락 활성화. 이미 활성이면 모드만 갱신.</summary>
    public bool Enable(CursorLockMode mode)
    {
        lock (_sync)
        {
            if (_disposed) return false;
            _currentMode = mode;

            bool ok = mode == CursorLockMode.ActiveWindow
                ? CursorLockHelper.LockToActiveWindow()
                : CursorLockHelper.LockToPrimaryMonitor();

            if (!ok) { _isActive = false; return false; }

            _isActive = true;
            StateChanged?.Invoke();
            _idleTimer.Change(IdleTimeout, Timeout.InfiniteTimeSpan);
            return true;
        }
    }

    /// <summary>락 해제 + Idle 타이머 정지.</summary>
    public void Disable()
    {
        lock (_sync)
        {
            _idleTimer.Change(Timeout.Infinite, Timeout.Infinite);
            try { CursorLockHelper.Unlock(); } catch { }
            _isActive = false;
            StateChanged?.Invoke();
        }
    }

    /// <summary>토글. 활성이면 해제, 비활성이면 지정 모드로 활성.</summary>
    public bool Toggle(CursorLockMode mode)
    {
        if (IsActive) { Disable(); return false; }
        return Enable(mode);
    }

    private void OnIdleTimeout(object? state)
    {
        try { Disable(); } catch { }
    }

    private void OnProcessExit(object? sender, EventArgs e) { try { Disable(); } catch { } }
    private void OnUnhandledException(object? sender, UnhandledExceptionEventArgs e) { try { Disable(); } catch { } }

    public void Dispose()
    {
        lock (_sync)
        {
            if (_disposed) return;
            _disposed = true;
        }
        try { Disable(); } catch { }
        try { _idleTimer.Dispose(); } catch { }
        try { AppDomain.CurrentDomain.ProcessExit -= OnProcessExit; } catch { }
        try { AppDomain.CurrentDomain.UnhandledException -= OnUnhandledException; } catch { }
    }
}
