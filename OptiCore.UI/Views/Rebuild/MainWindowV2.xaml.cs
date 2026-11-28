using OptiCore.Services.Hotkey;
using OptiCore.UI.Views.Rebuild.Tabs;
using System.Windows.Interop;
using System.Diagnostics;
using System.ComponentModel;
using System.IO;
using System.Runtime.InteropServices;
using System;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;

namespace OptiCore.UI.Views.Rebuild
{
    public enum ToastType { Info, Success, Warning, Error }

    public partial class MainWindowV2 : Window
    {
        public static MainWindowV2? Instance { get; private set; }

        private Border[] _navBorders = null!;
        private TextBlock[] _navTexts = null!;
        private UserControl[] _views = null!;

        private static readonly SolidColorBrush ActiveTabBgBrush = new(Color.FromRgb(0x1E, 0x29, 0x3B)); // #1E293B
        private static readonly SolidColorBrush ActiveTabBorderBrush = new(Color.FromRgb(0x25, 0x63, 0xEB)); // #2563EB
        private static readonly SolidColorBrush ActiveTabTextBrush = new(Color.FromRgb(0x60, 0xA5, 0xFA)); // #60A5FA

        public MainWindowV2()
        {
            InitializeComponent();
            Instance = this;

            _navBorders = new Border[]
            {
                NavDashboard,
                NavGameBooster,
                NavToolkit,
                NavProcess,
                NavSystemTune,
                NavSettings,
                NavHelp
            };

            _navTexts = new TextBlock[]
            {
                TxtDashboard,
                TxtGameBooster,
                TxtToolkit,
                TxtProcess,
                TxtSystemTune,
                TxtSettings,
                TxtHelp
            };

            _views = new UserControl[]
            {
                ViewDashboard,
                ViewGameBooster,
                ViewToolkit,
                ViewProcess,
                ViewSystemTune,
                ViewSettings,
                ViewHelp
            };

            // 기동 시 대시보드(0번) 즉각 활성화 강조
            SwitchTab(0);
        }

        private void OnNavBorderClick(object sender, MouseButtonEventArgs e)
        {
            if (sender is FrameworkElement fe && fe.Tag is string tagStr && int.TryParse(tagStr, out int idx))
            {
                SwitchTab(idx);
            }
        }

        public void SwitchTab(int index)
        {
            if (_navBorders == null || _views == null) return;
            if (index < 0 || index >= _navBorders.Length) return;

            for (int i = 0; i < _navBorders.Length; i++)
            {
                if (i == index)
                {
                    // 활성 탭: 네이비 배경(#1E293B), 블루 테두리(#2563EB), 블루 볼드 텍스트(#60A5FA)
                    _navBorders[i].Background = ActiveTabBgBrush;
                    _navBorders[i].BorderBrush = ActiveTabBorderBrush;
                    _navBorders[i].BorderThickness = new Thickness(1);
                    _navTexts[i].Foreground = ActiveTabTextBrush;
                    _navTexts[i].FontWeight = FontWeights.Bold;

                    if (i < _views.Length && _views[i] != null)
                    {
                        _views[i].Visibility = Visibility.Visible;
                    }
                }
                else
                {
                    // 비활성 탭: ClearValue로 Style IsMouseOver(#1E1E24) 호버 효과 완벽 보존
                    _navBorders[i].ClearValue(Border.BackgroundProperty);
                    _navBorders[i].ClearValue(Border.BorderBrushProperty);
                    _navBorders[i].ClearValue(Border.BorderThicknessProperty);
                    _navTexts[i].ClearValue(TextBlock.ForegroundProperty);
                    _navTexts[i].ClearValue(TextBlock.FontWeightProperty);

                    if (i < _views.Length && _views[i] != null)
                    {
                        _views[i].Visibility = Visibility.Collapsed;
                    }
                }
            }
        }
        [DllImport("user32.dll")]
        private static extern bool IsWindowEnabled(IntPtr hWnd);

        [DllImport("psapi.dll")]
        private static extern int EmptyWorkingSet(IntPtr hwProc);

        [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
        private struct NOTIFYICONDATA
        {
            public int cbSize;
            public IntPtr hWnd;
            public int uID;
            public int uFlags;
            public int uCallbackMessage;
            public IntPtr hIcon;
            [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 128)]
            public string szTip;
            public int dwState;
            public int dwStateMask;
            [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 256)]
            public string szInfo;
            public int uVersion;
            [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 128)]
            public string szInfoTitle;
            public int dwInfoFlags;
            public Guid guidItem;
            public IntPtr hBalloonIcon;
        }

        [DllImport("shell32.dll", CharSet = CharSet.Unicode)]
        private static extern bool Shell_NotifyIcon(uint dwMessage, ref NOTIFYICONDATA lpData);

        private NOTIFYICONDATA _trayData;
        private bool _isTrayCreated = false;
        private bool _isExplicitExit = false;
        private IntPtr _windowHandle = IntPtr.Zero;
        private readonly GlobalHotkeyService _hotkeyService = new();
        private int _hotkeyTrimRunning = 0;

        protected override void OnSourceInitialized(EventArgs e)
        {
            base.OnSourceInitialized(e);
            if (PresentationSource.FromVisual(this) is HwndSource source)
            {
                source.AddHook(WndProc);
                _windowHandle = source.Handle;
                Loaded += (_, _) => ApplyGlobalHotkeys(showFeedback: false);
                InitTrayIcon(source.Handle);
                AppSettingsManager.GlobalHotkeysChanged += OnGlobalHotkeysSettingChanged;
                ApplyGlobalHotkeys(showFeedback: false);
            }
        }

        private IntPtr WndProc(IntPtr hwnd, int msg, IntPtr wParam, IntPtr lParam, ref bool handled)
        {
            const int WM_TRAYICON = 0x8001;
            if (msg == GlobalHotkeyService.WmHotkey)
            {
                var action = _hotkeyService.ParseMessage(msg, wParam);
                if (action == GlobalHotkeyAction.ToggleMainWindow)
                {
                    ToggleWindowFromHotkey();
                    handled = true;
                    return IntPtr.Zero;
                }
                if (action == GlobalHotkeyAction.TrimMemoryNow)
                {
                    Dispatcher.BeginInvoke(() => _ = ExecuteHotkeyMemoryTrimAsync());
                    handled = true;
                    return IntPtr.Zero;
                }
            }
            if (msg == WM_TRAYICON)
            {
                int mouseMsg = (short)lParam;
                if (mouseMsg == 0x0205) // WM_RBUTTONUP
                {
                    ShowTrayContextMenu();
                    handled = true;
                    return IntPtr.Zero;
                }
                if (mouseMsg == 0x0202 || mouseMsg == 0x0203) // WM_LBUTTONUP or DBLCLK
                {
                    RestoreFromTray();
                    handled = true;
                    return IntPtr.Zero;
                }
            }

            const int WM_SETCURSOR = 0x0020;
            if (msg == WM_SETCURSOR)
            {
                if (!IsWindowEnabled(hwnd))
                {
                    int mouseMsg = (short)((uint)lParam >> 16);
                    if (mouseMsg != 0x0200) // WM_MOUSEMOVE 제외 모든 클릭(L/R/M-Down) 차단
                    {
                        handled = true;
                        return (IntPtr)1;
                    }
                }
            }

            return IntPtr.Zero;
        }

        private void InitTrayIcon(IntPtr hwnd)
        {
            try
            {
                IntPtr hIcon = IntPtr.Zero;
                string? exe = Environment.ProcessPath;
                if (!string.IsNullOrEmpty(exe) && System.IO.File.Exists(exe))
                {
                    using var ico = System.Drawing.Icon.ExtractAssociatedIcon(exe!);
                    if (ico != null) hIcon = ico.Handle;
                }

                _trayData = new NOTIFYICONDATA
                {
                    cbSize = Marshal.SizeOf(typeof(NOTIFYICONDATA)),
                    hWnd = hwnd,
                    uID = 1001,
                    uFlags = 0x00000001 | 0x00000002 | 0x00000004,
                    uCallbackMessage = 0x8001,
                    hIcon = hIcon,
                    szTip = "OptiCore v1.3.6.0"
                };

                _isTrayCreated = Shell_NotifyIcon(0, ref _trayData);
            }
            catch { }
        }

        private void RemoveTrayIcon()
        {
            if (_isTrayCreated)
            {
                try
                {
                    Shell_NotifyIcon(2, ref _trayData);
                    _isTrayCreated = false;
                }
                catch { }
            }
        }

        public void RestoreFromTray()
        {
            Show();
            if (WindowState == WindowState.Minimized)
            {
                WindowState = WindowState.Normal;
            }
            Activate();
        }

        private void ShowTrayContextMenu()
        {
            var cm = new ContextMenu
            {
                Background = new SolidColorBrush(Color.FromRgb(0x18, 0x18, 0x1B)),
                BorderBrush = new SolidColorBrush(Color.FromRgb(0x2E, 0x2E, 0x33)),
                BorderThickness = new Thickness(1)
            };

            var miOpen = new MenuItem { Header = "창 열기", Foreground = Brushes.White, FontSize = 12 };
            miOpen.Click += (s, e) => RestoreFromTray();

            var miTrim = new MenuItem { Header = "원클릭 메모리 최적화", Foreground = new SolidColorBrush(Color.FromRgb(0x60, 0xA5, 0xFA)), FontSize = 12, FontWeight = FontWeights.Bold };
            miTrim.Click += (s, e) =>
            {
                System.Threading.Tasks.Task.Run(() =>
                {
                    foreach (var p in Process.GetProcesses())
                    {
                        try
                        {
                            if (p.Id > 4) EmptyWorkingSet(p.Handle);
                        }
                        catch { }
                    }
                });
            };

            var sep = new Separator { Background = new SolidColorBrush(Color.FromRgb(0x2E, 0x2E, 0x33)) };

            var miExit = new MenuItem { Header = "완전 종료", Foreground = new SolidColorBrush(Color.FromRgb(0xFB, 0x71, 0x85)), FontSize = 12 };
            miExit.Click += (s, e) =>
            {
                _isExplicitExit = true;
                RemoveTrayIcon();
                Application.Current.Shutdown();
            };

            cm.Items.Add(miOpen);
            cm.Items.Add(miTrim);
            cm.Items.Add(sep);
            cm.Items.Add(miExit);

            cm.IsOpen = true;
        }

        [DllImport("psapi.dll")]
        private static extern int HotkeyEmptyWorkingSet(IntPtr hwProc);

        [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Auto)]
        private class HOTKEY_MEMORYSTATUSEX
        {
            public uint dwLength;
            public uint dwMemoryLoad;
            public ulong ullTotalPhys;
            public ulong ullAvailPhys;
            public ulong ullTotalPageFile;
            public ulong ullAvailPageFile;
            public ulong ullTotalVirtual;
            public ulong ullAvailVirtual;
            public ulong ullAvailExtendedVirtual;
            public HOTKEY_MEMORYSTATUSEX() { dwLength = (uint)Marshal.SizeOf(typeof(HOTKEY_MEMORYSTATUSEX)); }
        }

        [return: MarshalAs(UnmanagedType.Bool)]
        [DllImport("kernel32.dll", CharSet = CharSet.Auto, SetLastError = true)]
        private static extern bool GlobalMemoryStatusEx([In, Out] HOTKEY_MEMORYSTATUSEX lpBuffer);

        private void OnGlobalHotkeysSettingChanged()
        {
            Dispatcher.BeginInvoke(() => ApplyGlobalHotkeys(showFeedback: false));
        }

        public void SetHotkeyRecordingPaused(bool paused)
        {
            if (_windowHandle == IntPtr.Zero) return;
            if (paused)
            {
                _hotkeyService.UnregisterAll();
            }
            else
            {
                ApplyGlobalHotkeys(showFeedback: false);
            }
        }

        private void ApplyGlobalHotkeys(bool showFeedback)
        {
            if (_windowHandle == IntPtr.Zero) return;

            var cur = AppSettingsManager.Current;
            var config = new GlobalHotkeyConfig
            {
                MasterEnabled = cur.EnableGlobalHotkeys,
                ToggleWindowEnabled = cur.HotkeyToggleWindowEnabled,
                ToggleWindowModifiers = cur.HotkeyToggleWindowModifiers,
                ToggleWindowVk = cur.HotkeyToggleWindowVk,
                ToggleWindowDisplay = cur.HotkeyToggleWindowDisplay,
                TrimMemoryEnabled = cur.HotkeyTrimMemoryEnabled,
                TrimMemoryModifiers = cur.HotkeyTrimMemoryModifiers,
                TrimMemoryVk = cur.HotkeyTrimMemoryVk,
                TrimMemoryDisplay = cur.HotkeyTrimMemoryDisplay
            };

            if (config.MasterEnabled)
            {
                var res = _hotkeyService.RegisterAll(_windowHandle, config);
                if (res.HasConflict && !string.IsNullOrEmpty(res.ConflictMessage))
                {
                    ShowToast(res.ConflictMessage, ToastType.Warning);
                }
                else if (showFeedback)
                {
                    ShowToast("인게임 전역 단축키가 활성화되었습니다.", ToastType.Success);
                }
            }
            else
            {
                _hotkeyService.UnregisterAll();
                if (showFeedback)
                {
                    ShowToast("인게임 전역 단축키가 비활성화되어 OS 키 점유를 반환했습니다.", ToastType.Info);
                }
            }
        }

        private void ToggleWindowFromHotkey()
        {
            if (!IsVisible || WindowState == WindowState.Minimized || !IsActive)
            {
                RestoreFromTray();
                Topmost = true;
                Topmost = false;
                Activate();
                Focus();
            }
            else
            {
                Hide();
            }
        }

        private async System.Threading.Tasks.Task ExecuteHotkeyMemoryTrimAsync()
        {
            if (System.Threading.Interlocked.Exchange(ref _hotkeyTrimRunning, 1) == 1) return;

            try
            {
                var before = new HOTKEY_MEMORYSTATUSEX();
                ulong availBefore = GlobalMemoryStatusEx(before) ? before.ullAvailPhys : 0;

                int trimmedCount = await System.Threading.Tasks.Task.Run(() =>
                {
                    int count = 0;
                    int selfPid = System.Diagnostics.Process.GetCurrentProcess().Id;
                    foreach (var proc in System.Diagnostics.Process.GetProcesses())
                    {
                        try
                        {
                            if (proc.Id == selfPid || proc.Id <= 4) continue;
                            if (HotkeyEmptyWorkingSet(proc.Handle) != 0) count++;
                        }
                        catch { }
                        finally { proc.Dispose(); }
                    }
                    return count;
                });

                var after = new HOTKEY_MEMORYSTATUSEX();
                ulong availAfter = GlobalMemoryStatusEx(after) ? after.ullAvailPhys : availBefore;
                double freedMb = availAfter > availBefore
                    ? (availAfter - availBefore) / (1024.0 * 1024.0)
                    : 0.0;

                string msg = freedMb >= 1.0
                    ? $"[단축키] 스마트 메모리 회수 완료 ({trimmedCount}개 프로세스 · 약 {freedMb:F0} MB 확보)"
                    : $"[단축키] 스마트 메모리 회수 완료 ({trimmedCount}개 프로세스 워킹셋 정리)";
                ShowToast(msg, ToastType.Success);
            }
            catch (Exception ex)
            {
                ShowToast($"단축키 메모리 회수 실패: {ex.Message}", ToastType.Error);
            }
            finally
            {
                System.Threading.Interlocked.Exchange(ref _hotkeyTrimRunning, 0);
            }
        }

        protected override void OnClosed(EventArgs e)
        {
            _hotkeyService.Dispose();
            AppSettingsManager.GlobalHotkeysChanged -= OnGlobalHotkeysSettingChanged;
            base.OnClosed(e);
        }

        protected override void OnClosing(CancelEventArgs e)
        {
            int mode = AppSettingsManager.Current.StartupMode;

            // StartupMode == 2: '완전히 종료' 정책
            if (mode != 2 && !_isExplicitExit)
            {
                e.Cancel = true;
                Hide();
                return;
            }

            RemoveTrayIcon();
            base.OnClosing(e);
        }
    
        private void OnNavClick(object sender, MouseButtonEventArgs e)
        {
            if (sender is FrameworkElement fe)
            {
                if (fe == NavDashboard) SwitchTab(0);
                else if (fe == NavGameBooster) SwitchTab(1);
                else if (fe == NavToolkit) SwitchTab(2);
                else if (fe == NavProcess) SwitchTab(3);
                else if (fe == NavSystemTune) SwitchTab(4);
                else if (fe == NavSettings) SwitchTab(5);
                else if (fe == NavHelp) SwitchTab(6);
                e.Handled = true;
            }
        }
    

        public void ShowToast(string message, ToastType type = ToastType.Info)
        {
            Dispatcher.BeginInvoke(() =>
            {
                var accentColor = type switch
                {
                    ToastType.Success => System.Windows.Media.Color.FromRgb(0x10, 0xB9, 0x81),
                    ToastType.Warning => System.Windows.Media.Color.FromRgb(0xF5, 0x9E, 0x0B),
                    ToastType.Error   => System.Windows.Media.Color.FromRgb(0xF4, 0x3F, 0x5E),
                    _                 => System.Windows.Media.Color.FromRgb(0x38, 0xBD, 0xF8)
                };

                var toast = new Window
                {
                    Width = 360,
                    SizeToContent = SizeToContent.Height,
                    WindowStyle = WindowStyle.None,
                    AllowsTransparency = true,
                    Background = System.Windows.Media.Brushes.Transparent,
                    Topmost = true,
                    ShowInTaskbar = false,
                    ShowActivated = false,
                    ResizeMode = ResizeMode.NoResize,
                    Opacity = 0
                };

                var border = new System.Windows.Controls.Border
                {
                    Background = new System.Windows.Media.SolidColorBrush(System.Windows.Media.Color.FromRgb(0x18, 0x18, 0x1B)),
                    BorderBrush = new System.Windows.Media.SolidColorBrush(accentColor),
                    BorderThickness = new Thickness(1),
                    CornerRadius = new CornerRadius(8),
                    Padding = new Thickness(14, 12, 14, 12),
                    Margin = new Thickness(4)
                };

                var grid = new System.Windows.Controls.Grid();
                grid.ColumnDefinitions.Add(new System.Windows.Controls.ColumnDefinition { Width = GridLength.Auto });
                grid.ColumnDefinitions.Add(new System.Windows.Controls.ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });

                var dot = new System.Windows.Shapes.Ellipse
                {
                    Width = 8,
                    Height = 8,
                    Fill = new System.Windows.Media.SolidColorBrush(accentColor),
                    VerticalAlignment = VerticalAlignment.Center,
                    Margin = new Thickness(0, 0, 10, 0)
                };
                System.Windows.Controls.Grid.SetColumn(dot, 0);
                grid.Children.Add(dot);

                var text = new System.Windows.Controls.TextBlock
                {
                    Text = message,
                    FontSize = 12,
                    FontWeight = FontWeights.SemiBold,
                    Foreground = System.Windows.Media.Brushes.White,
                    TextWrapping = TextWrapping.Wrap,
                    VerticalAlignment = VerticalAlignment.Center
                };
                System.Windows.Controls.Grid.SetColumn(text, 1);
                grid.Children.Add(text);

                border.Child = grid;
                toast.Content = border;

                bool isToastClosed = false;

                void UpdateToastPosition()
                {
                    if (isToastClosed) return;
                    if (IsVisible && WindowState != WindowState.Minimized)
                    {
                        try
                        {
                            var host = Content as FrameworkElement ?? this;
                            var source = PresentationSource.FromVisual(host);
                            double dpiX = source?.CompositionTarget?.TransformToDevice.M11 ?? 1.0;
                            double dpiY = source?.CompositionTarget?.TransformToDevice.M22 ?? 1.0;
                            var topRightPx = host.PointToScreen(new Point(host.ActualWidth, 0));

                            toast.Left = (topRightPx.X / dpiX) - toast.Width - 20;
                            toast.Top = (topRightPx.Y / dpiY) + 16;
                        }
                        catch { }
                    }
                }

                if (IsVisible && WindowState != WindowState.Minimized)
                {
                    toast.Owner = this;
                    toast.Topmost = false;
                    UpdateToastPosition();
                }
                else
                {
                    var workArea = SystemParameters.WorkArea;
                    toast.Left = workArea.Right - toast.Width - 18;
                    toast.Top = workArea.Top + 18;
                }

                System.EventHandler onOwnerLocationChanged = (_, _) => UpdateToastPosition();
                System.Windows.SizeChangedEventHandler onOwnerSizeChanged = (_, _) => UpdateToastPosition();
                System.EventHandler onOwnerStateChanged = (_, _) =>
                {
                    if (isToastClosed) return;
                    if (WindowState == WindowState.Minimized)
                    {
                        toast.Hide();
                    }
                    else
                    {
                        UpdateToastPosition();
                        if (!toast.IsVisible) toast.Show();
                    }
                };

                LocationChanged += onOwnerLocationChanged;
                SizeChanged += onOwnerSizeChanged;
                StateChanged += onOwnerStateChanged;

                var timer = new System.Windows.Threading.DispatcherTimer
                {
                    Interval = System.TimeSpan.FromSeconds(3)
                };

                toast.Closed += (_, _) =>
                {
                    isToastClosed = true;
                    timer.Stop();
                    LocationChanged -= onOwnerLocationChanged;
                    SizeChanged -= onOwnerSizeChanged;
                    StateChanged -= onOwnerStateChanged;
                };

                toast.MouseLeftButtonDown += (_, _) =>
                {
                    timer.Stop();
                    if (!isToastClosed) toast.Close();
                };

                timer.Tick += (_, _) =>
                {
                    timer.Stop();
                    var fadeOut = new System.Windows.Media.Animation.DoubleAnimation(1, 0, System.TimeSpan.FromMilliseconds(220));
                    fadeOut.Completed += (_, _) =>
                    {
                        if (!isToastClosed) toast.Close();
                    };
                    toast.BeginAnimation(OpacityProperty, fadeOut);
                };

                toast.Show();
                toast.BeginAnimation(OpacityProperty, new System.Windows.Media.Animation.DoubleAnimation(0, 1, System.TimeSpan.FromMilliseconds(180)));
                timer.Start();
            });
        }
    }
}