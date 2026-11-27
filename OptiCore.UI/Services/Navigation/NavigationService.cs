using System.Windows;
using System.Windows.Controls;
using System.Threading;
using System.Runtime.InteropServices;
using System.Windows.Interop;

namespace OptiCore.UI.Services.Navigation;

/// <summary>
/// <see cref="INavigationService"/> 기본 구현. MainWindow의 TabControl을 조작한다.
/// </summary>
/// <remarks>
/// [순환 참조 방지] 이 클래스는 MainWindow를 생성자로 받지만, MainWindow가
/// 이 클래스를 소유하므로 실제로는 1:1 결합이다. 인터페이스를 통해 ViewModel이
/// MainWindow를 직접 참조하지 않게 하는 것이 목적이다.
/// </remarks>
public sealed class NavigationService : INavigationService
{
    private readonly Func<Window?> _windowAccessor;
    private readonly Func<TabControl?> _tabControlAccessor;
    private int _openDialogCount;

    // [v3.3.1] Win32 P/Invoke — HWND 상태 강제 복원 (WPF WindowState 동기화 우회)
    private const int SW_RESTORE = 9;
    [DllImport("user32.dll", SetLastError = true)] private static extern bool ShowWindow(IntPtr hWnd, int nCmdShow);
    [DllImport("user32.dll", SetLastError = true)] private static extern bool SetForegroundWindow(IntPtr hWnd);

    public NavigationService(
        Func<Window?> windowAccessor,
        Func<TabControl?> tabControlAccessor)
    {
        _windowAccessor = windowAccessor ?? throw new ArgumentNullException(nameof(windowAccessor));
        _tabControlAccessor = tabControlAccessor ?? throw new ArgumentNullException(nameof(tabControlAccessor));
    }

    /// <inheritdoc/>
    public int OpenDialogCount => Volatile.Read(ref _openDialogCount);

    /// <inheritdoc/>
    public event EventHandler<int>? OpenDialogCountChanged;

    /// <inheritdoc/>
    public void NavigateTo(int tabIndex)
    {
        var tabControl = _tabControlAccessor();
        if (tabControl is null) return;
        if (tabIndex < 0 || tabIndex >= tabControl.Items.Count) return;
        tabControl.SelectedIndex = tabIndex;
    }

    /// <inheritdoc/>
    public void NavigateTo(string tabKey)
    {
        NavigateTo(TabKeys.ToIndex(tabKey));
    }

    /// <inheritdoc/>
    public void ShowMainWindow()
    {
        var window = _windowAccessor();
        if (window is null) return;

        try { OptiCore.Services.Logging.LogService.Instance.Write(
            "[복원] ShowMainWindow 시작 IsVisible=" + window.IsVisible +
            " WindowState=" + window.WindowState +
            " ShowInTaskbar=" + window.ShowInTaskbar); } catch { }

        window.ShowInTaskbar = true;

        // [v3.3.1] 순서 재배치: Show() 먼저 → HWND visible 확보 후 WindowState
        if (!window.IsVisible) window.Show();
        window.WindowState = WindowState.Normal;
        window.Activate();

        // [v3.3.1] Win32 SW_RESTORE — WPF HWND 상태 동기화 우회
        try
        {
            var hwnd = new System.Windows.Interop.WindowInteropHelper(window).Handle;
            if (hwnd != IntPtr.Zero)
            {
                ShowWindow(hwnd, SW_RESTORE);
                SetForegroundWindow(hwnd);
            }
        }
        catch { }

        window.Dispatcher.InvokeAsync(() =>
        {
            try { window.Topmost = true; window.Topmost = false; } catch { }
            try { window.Focus(); } catch { }
        }, System.Windows.Threading.DispatcherPriority.Send);

        try { OptiCore.Services.Logging.LogService.Instance.Write(
            "[복원] ShowMainWindow 완료 IsVisible=" + window.IsVisible +
            " WindowState=" + window.WindowState); } catch { }
    }

    /// <inheritdoc/>
    public void HideMainWindow()
    {
        var window = _windowAccessor();
        window?.Hide();
    }

    /// <summary>다이얼로그가 열릴 때 호출된다.</summary>
    public void NotifyDialogOpened()
    {
        int newCount = Interlocked.Increment(ref _openDialogCount);
        OpenDialogCountChanged?.Invoke(this, newCount);
    }

    /// <summary>다이얼로그가 닫힐 때 호출된다.</summary>
    public void NotifyDialogClosed()
    {
        int newCount = Interlocked.Decrement(ref _openDialogCount);
        if (newCount < 0)
        {
            Interlocked.Increment(ref _openDialogCount);
            newCount = 0;
        }
        OpenDialogCountChanged?.Invoke(this, newCount);
    }
}
