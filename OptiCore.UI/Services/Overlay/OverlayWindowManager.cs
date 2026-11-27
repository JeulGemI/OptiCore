using System.Windows;
using OptiCore.UI.Views.Overlays;

namespace OptiCore.UI.Services.Overlay;

/// <summary>
/// <see cref="IOverlayWindowManager"/> 기본 구현.
/// </summary>
/// <remarks>
/// v3.0.0에서는 OSD만 실제 구현한다. CornerHud/RingGauge는 v3.1.0/v3.2.0에서
/// 이 클래스에 분기를 추가하는 방식으로 확장한다.
/// </remarks>
public sealed class OverlayWindowManager : IOverlayWindowManager
{
    private readonly Dictionary<OverlayKind, Window> _windows = new();
    private readonly object _syncRoot = new();

    /// <inheritdoc/>
    public event EventHandler<OverlayKind>? VisibilityChanged;

    /// <inheritdoc/>
    public bool IsVisible(OverlayKind kind)
    {
        lock (_syncRoot)
        {
            return _windows.TryGetValue(kind, out var w) && w.IsVisible;
        }
    }

    /// <inheritdoc/>
    public void Show(OverlayKind kind)
    {
        var app = Application.Current;
        if (app is null) return;

        app.Dispatcher.Invoke(() =>
        {
            lock (_syncRoot)
            {
                if (!_windows.TryGetValue(kind, out var w) || w is null)
                {
                    w = CreateOverlay(kind);
                    if (w is null) return;
                    _windows[kind] = w;
                }
                if (!w.IsVisible) w.Show();
            }
            VisibilityChanged?.Invoke(this, kind);
        });
    }

    /// <inheritdoc/>
    public void Hide(OverlayKind kind)
    {
        var app = Application.Current;
        if (app is null) return;

        app.Dispatcher.Invoke(() =>
        {
            lock (_syncRoot)
            {
                if (_windows.TryGetValue(kind, out var w) && w.IsVisible)
                {
                    w.Hide();
                }
            }
            VisibilityChanged?.Invoke(this, kind);
        });
    }

    /// <inheritdoc/>
    public void HideAll()
    {
        var app = Application.Current;
        if (app is null) return;

        app.Dispatcher.Invoke(() =>
        {
            lock (_syncRoot)
            {
                foreach (var w in _windows.Values)
                {
                    try { if (w.IsVisible) w.Hide(); } catch { /* 무시 */ }
                }
            }
            VisibilityChanged?.Invoke(this, OverlayKind.Osd);
        });
    }

    /// <inheritdoc/>
    public void SetClickThrough(OverlayKind kind, bool enabled)
    {
        // v3.0.0에서는 OSD만 존재하며 클릭 관통 미지원(드래그 가능).
        // v3.1.0 CornerHud부터 실제 Win32 WS_EX_TRANSPARENT 토글이 필요하다.
        _ = kind;
        _ = enabled;
    }

    private static Window? CreateOverlay(OverlayKind kind)
    {
        return kind switch
        {
            OverlayKind.Osd => new OsdWindow(),
            _ => null,
        };
    }
}
