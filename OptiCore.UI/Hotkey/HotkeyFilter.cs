using System.Windows.Interop;
using OptiCore.Core;

namespace OptiCore.UI.Hotkey;

/// <summary>
/// WPF 창에 걸린 글로벌 단축키(WM_HOTKEY) 메시지를 가로채 콜백을 호출한다.
/// </summary>
/// <remarks>
/// <para>
/// [책임 분리] 등록/해제 API 호출은 Services의 HotkeyService가 담당한다.
/// 이 클래스는 메시지 수신(HwndSource.AddHook)만 담당한다.
/// </para>
/// <para>
/// [수명] 창이 닫힐 때 반드시 Dispose를 호출해 Hook을 제거해야 한다.
/// </para>
/// </remarks>
public sealed class HotkeyFilter : IDisposable
{
    private readonly Action _onHotkeyPressed;
    private readonly HwndSource? _source;
    private bool _disposed;

    /// <param name="window">Hook을 걸 WPF 창.</param>
    /// <param name="onHotkeyPressed">WM_HOTKEY 수신 시 실행할 콜백(UI 스레드).</param>
    /// <param name="hotkeyId">Services.HotkeyService.Register에 넘긴 hotkeyId.</param>
    public HotkeyFilter(System.Windows.Window window, Action onHotkeyPressed, int hotkeyId)
    {
        _onHotkeyPressed = onHotkeyPressed ?? throw new ArgumentNullException(nameof(onHotkeyPressed));
        _hotkeyId = hotkeyId;

        var helper = new WindowInteropHelper(window);
        var handle = helper.Handle;
        if (handle == IntPtr.Zero)
        {
            // 창이 아직 로드되지 않은 경우. Loaded 이벤트 이후에 생성해야 한다.
            _source = null;
            return;
        }

        _source = HwndSource.FromHwnd(handle);
        _source?.AddHook(WndProc);
        _hotkeyId = hotkeyId;
    }

    private readonly int _hotkeyId;

    private IntPtr WndProc(IntPtr hwnd, int msg, IntPtr wParam, IntPtr lParam, ref bool handled)
    {
        if (msg == HotkeyBridge.WM_HOTKEY && wParam.ToInt32() == _hotkeyId)
        {
            try { _onHotkeyPressed(); } catch { /* 무시 */ }
            handled = true;
        }
        return IntPtr.Zero;
    }

    public void Dispose()
    {
        if (_disposed) return;
        _disposed = true;
        try { _source?.RemoveHook(WndProc); } catch { /* 무시 */ }
    }
}
