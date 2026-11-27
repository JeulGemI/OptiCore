using OptiCore.Core;

namespace OptiCore.Services.Hotkey;

/// <summary>
/// 글로벌 단축키 등록/해제 전담. v2.2.1 core/win32.register_hotkey / unregister_hotkey 이식.
/// </summary>
/// <remarks>
/// <para>
/// [책임 분리 — 중요] 이 서비스는 <c>RegisterHotKey</c> / <c>UnregisterHotKey</c> API 호출만 담당한다.
/// 실제 <c>WM_HOTKEY</c> 메시지 가로채기는 UI 계층의 책임이다(WPF에서는 <c>HwndSource.AddHook</c>).
/// </para>
/// <para>
/// [수정자 문자열] "ctrl"/"alt"/"shift"/"win" 문자열을 Win32 상수(MOD_*)로 변환하는 헬퍼를 제공한다.
/// </para>
/// </remarks>
public sealed class HotkeyService : IDisposable
{
    public const uint MOD_ALT = 0x0001;
    public const uint MOD_CONTROL = 0x0002;
    public const uint MOD_SHIFT = 0x0004;
    public const uint MOD_WIN = 0x0008;

    private readonly List<(IntPtr Hwnd, int Id)> _registered = new();
    private readonly object _syncRoot = new();
    private bool _disposed;

    /// <summary>수정자 문자열 목록을 Win32 비트마스크로 변환한다.</summary>
    public static uint ModifiersFromStrings(IEnumerable<string> modifiers)
    {
        uint result = 0;
        foreach (var m in modifiers)
        {
            switch (m.Trim().ToLowerInvariant())
            {
                case "alt": result |= MOD_ALT; break;
                case "ctrl":
                case "control": result |= MOD_CONTROL; break;
                case "shift": result |= MOD_SHIFT; break;
                case "win": result |= MOD_WIN; break;
            }
        }
        return result;
    }

    /// <summary>단축키를 등록한다. 성공 시 true.</summary>
    public bool Register(IntPtr hwnd, int hotkeyId, uint modifiers, uint virtualKey)
    {
        if (_disposed) return false;
        try
        {
            bool ok = HotkeyBridge.Register(hwnd, hotkeyId, modifiers, virtualKey);
            if (ok)
            {
                lock (_syncRoot) _registered.Add((hwnd, hotkeyId));
            }
            return ok;
        }
        catch
        {
            return false;
        }
    }

    /// <summary>단축키를 해제한다.</summary>
    public bool Unregister(IntPtr hwnd, int hotkeyId)
    {
        try
        {
            bool ok = HotkeyBridge.Unregister(hwnd, hotkeyId);
            lock (_syncRoot) _registered.RemoveAll(t => t.Hwnd == hwnd && t.Id == hotkeyId);
            return ok;
        }
        catch
        {
            return false;
        }
    }

    /// <summary>이 서비스가 등록한 모든 단축키를 해제한다.</summary>
    public void UnregisterAll()
    {
        (IntPtr Hwnd, int Id)[] snapshot;
        lock (_syncRoot)
        {
            snapshot = _registered.ToArray();
            _registered.Clear();
        }
        foreach (var (hwnd, id) in snapshot)
        {
            try { HotkeyBridge.Unregister(hwnd, id); } catch { /* 무시 */ }
        }
    }

    public void Dispose()
    {
        if (_disposed) return;
        _disposed = true;
        UnregisterAll();
    }
}

