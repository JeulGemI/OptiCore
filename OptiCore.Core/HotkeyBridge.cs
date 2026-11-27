using OptiCore.Core.Win32;

namespace OptiCore.Core;

/// <summary>
/// 글로벌 단축키 API를 Services/UI 계층에 노출하는 안전 브리지.
/// User32는 internal이므로 외부 어셈블리는 이 브리지를 통해서만 접근한다.
/// </summary>
/// <remarks>
/// [계층 원칙] Core 내부의 P/Invoke 래퍼는 internal로 유지하되, Services가 필요로 하는
/// 최소 API만 이 브리지로 public 노출한다. 이렇게 하면 다른 Win32 래퍼들이 무차별로
/// 외부에 새는 것을 막을 수 있다.
/// </remarks>
public static class HotkeyBridge
{
    /// <summary>지정 창에 글로벌 단축키를 등록한다.</summary>
    public static bool Register(IntPtr hwnd, int hotkeyId, uint modifiers, uint virtualKey)
    {
        try
        {
            return User32.RegisterHotKey(hwnd, hotkeyId, modifiers, virtualKey);
        }
        catch
        {
            return false;
        }
    }

    /// <summary>글로벌 단축키를 해제한다.</summary>
    public static bool Unregister(IntPtr hwnd, int hotkeyId)
    {
        try
        {
            return User32.UnregisterHotKey(hwnd, hotkeyId);
        }
        catch
        {
            return false;
        }
    }

    /// <summary>WM_HOTKEY 메시지 ID(0x0312). UI 계층이 NativeEventFilter/Hook에서 사용.</summary>
    public const int WM_HOTKEY = 0x0312;
}
