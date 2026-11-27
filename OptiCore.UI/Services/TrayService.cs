using System.Drawing;
using System.Windows;
using System.Windows.Forms;
using OptiCore.Models.Constants;

namespace OptiCore.UI.Services;

/// <summary>
/// 시스템 트레이 아이콘 관리. v2.2.1 ui/main_window.py의 _setup_tray_icon 이식.
/// </summary>
/// <remarks>
/// <para>
/// [WinForms NotifyIcon] WPF는 트레이 아이콘 API가 없어 WinForms NotifyIcon을 사용한다.
/// 이 파일에서만 System.Windows.Forms / System.Drawing을 명시적으로 using한다.
/// (csproj의 Using Remove로 인해 프로젝트 전역에서는 자동 using이 없다.)
/// </para>
/// <para>
/// [메뉴 구성] 창 열기 / 지금 딥 클린 / 오버레이 토글 / 완전 종료 4종.
/// </para>
/// </remarks>
public sealed class TrayService : IDisposable
{
    private NotifyIcon? _notifyIcon;
    private Icon? _currentIcon;
    private readonly Action _onOpenWindow;
    private readonly Action _onDeepClean;
    private readonly Action _onToggleOsd;
    private readonly Action _onExit;
    private bool _disposed;

    public TrayService(
        Action onOpenWindow,
        Action onDeepClean,
        Action onToggleOsd,
        Action onExit)
    {
        _onOpenWindow = onOpenWindow ?? throw new ArgumentNullException(nameof(onOpenWindow));
        _onDeepClean = onDeepClean ?? throw new ArgumentNullException(nameof(onDeepClean));
        _onToggleOsd = onToggleOsd ?? throw new ArgumentNullException(nameof(onToggleOsd));
        _onExit = onExit ?? throw new ArgumentNullException(nameof(onExit));
    }

    /// <summary>트레이 아이콘을 표시한다.</summary>
    public void Show()
    {
        if (_disposed) return;
        if (_notifyIcon is not null) return;

        try { OptiCore.Services.Logging.LogService.Instance.Write("[트레이] Show 시작"); } catch { }
        var icon = TryLoadIcon();
        try { OptiCore.Services.Logging.LogService.Instance.Write("[트레이] 아이콘 로드: "+icon.GetType().Name); } catch { }
        _currentIcon = icon;
        _notifyIcon = new NotifyIcon
        {
            Icon = icon,
            Visible = true,
            Text = "OptiCore - 대기 중",
        };

        var menu = new ContextMenuStrip();
        menu.Items.Add("창 열기", null, (_, _) => _onOpenWindow());
        menu.Items.Add("지금 딥 클린 실행", null, (_, _) => _onDeepClean());
        menu.Items.Add("실시간 오버레이 켜기/끄기", null, (_, _) => _onToggleOsd());
        menu.Items.Add(new ToolStripSeparator());
        menu.Items.Add("완전 종료", null, (_, _) => _onExit());
        _notifyIcon.ContextMenuStrip = menu;

        _notifyIcon.DoubleClick += (_, _) => _onOpenWindow();
        try { OptiCore.Services.Logging.LogService.Instance.Write("[트레이] Show 완료 visible=" + _notifyIcon.Visible); } catch { }
    }

    /// <summary>트레이 아이콘을 숨긴다(창을 닫지 않음).</summary>
    public void Hide()
    {
        if (_notifyIcon is not null) _notifyIcon.Visible = false;
    }

    /// <summary>트레이 풍선 메시지를 표시한다.</summary>
    public void ShowBalloon(string title, string text, int timeoutMs = 3000)
    {
        if (_notifyIcon is null) return;
        try
        {
            _notifyIcon.ShowBalloonTip(timeoutMs, title, text, ToolTipIcon.Info);
        }
        catch { /* 무시 */ }
    }

    /// <summary>트레이 아이콘의 툴팁을 갱신한다.</summary>
    public void UpdateTooltip(string text)
    {
        if (_notifyIcon is null) return;
        try { _notifyIcon.Text = text.Length > 63 ? text.Substring(0, 63) : text; } catch { /* 무시 */ }
    }

    private static Icon TryLoadIcon()
    
{
        // 1순위: WPF pack URI (Self-Contained Single File 안전)
        try
        
{
            var uri = new Uri("pack://application:,,,/Resources/OptiCore_icon_v2.ico", UriKind.Absolute);
            var info = System.Windows.Application.GetResourceStream(uri);
            if (info is not null) return new Icon(info.Stream);
        
}
        catch 
{
 
}
        try
        
{
            var uri = new Uri("pack://application:,,,/Resources/icon.ico", UriKind.Absolute);
            var info = System.Windows.Application.GetResourceStream(uri);
            if (info is not null) return new Icon(info.Stream);
        
}
        catch 
{
 
}
        // 2순위: 파일 시스템 경로 (일반 빌드)
        try
        
{
            string baseDir = AppContext.BaseDirectory;
            string iconPath = System.IO.Path.Combine(baseDir, "Resources", GlobalConstants.IconFilenameV2);
            if (!System.IO.File.Exists(iconPath)) iconPath = System.IO.Path.Combine(baseDir, "Resources", GlobalConstants.IconFilename);
            if (System.IO.File.Exists(iconPath)) return new Icon(iconPath);
        
}
        catch 
{
 
}
        return SystemIcons.Application;
    
}

    public void Dispose()
    {
        if (_disposed) return;
        _disposed = true;
        if (_notifyIcon is not null)
        {
            try { _notifyIcon.Visible = false; } catch { /* 무시 */ }
            try { _notifyIcon.Dispose(); } catch { /* 무시 */ }
            _notifyIcon = null;
        }
        if (_currentIcon is not null && !ReferenceEquals(_currentIcon, SystemIcons.Application))
        {
            try { _currentIcon.Dispose(); } catch { }
        }
        _currentIcon = null;
    }
}
