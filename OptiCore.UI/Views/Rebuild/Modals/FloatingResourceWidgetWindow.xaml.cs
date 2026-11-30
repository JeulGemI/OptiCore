using System;
using System.Collections.Generic;
using System.IO;
using System.Runtime.InteropServices;
using System.Text.Json;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Interop;
using System.Windows.Media;
using OptiCore.UI.Views.Rebuild;

namespace OptiCore.UI.Views.Rebuild.Modals
{
    public sealed class FloatingWidgetSettings
    {
        public double Left { get; set; } = double.NaN;
        public double Top { get; set; } = double.NaN;
        public double Opacity { get; set; } = 0.92;
        public bool IsLocked { get; set; } = false;
        public bool IsClickThrough { get; set; } = false;
    }

    public static class FloatingWidgetManager
    {
        private static readonly JsonSerializerOptions JsonOpts = new() { WriteIndented = true };
        private static FloatingResourceWidgetWindow? _activeWidget;

        public static event Action<bool>? WidgetStateChanged;
        public static event Action? RequestStartMonitoring;
        public static event Action? RequestCheckStopMonitoring;

        public static bool IsOpen => _activeWidget != null && _activeWidget.IsVisible;
        public static bool IsClickThroughActive => _activeWidget?.IsClickThroughEnabled == true;

        private static string GetSettingsPath()
        {
            string dir = Path.Combine(
                Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),
                "OptiCore");
            Directory.CreateDirectory(dir);
            return Path.Combine(dir, "floating_widget.json");
        }

        public static FloatingWidgetSettings LoadSettings()
        {
            try
            {
                string path = GetSettingsPath();
                if (File.Exists(path))
                {
                    var loaded = JsonSerializer.Deserialize<FloatingWidgetSettings>(File.ReadAllText(path));
                    if (loaded != null)
                    {
                        loaded.Opacity = Math.Clamp(loaded.Opacity, 0.2, 1.0);
                        return loaded;
                    }
                }
            }
            catch { }
            return new FloatingWidgetSettings();
        }

        public static void SaveSettings(FloatingWidgetSettings settings)
        {
            try
            {
                File.WriteAllText(GetSettingsPath(), JsonSerializer.Serialize(settings, JsonOpts));
            }
            catch { }
        }

        public static void Toggle()
        {
            if (IsOpen) CloseWidget(showToast: true);
            else OpenWidget(showToast: true);
        }

        public static void OpenWidget(bool showToast = true)
        {
            if (_activeWidget == null)
            {
                _activeWidget = new FloatingResourceWidgetWindow();
                _activeWidget.Closed += (_, _) =>
                {
                    _activeWidget = null;
                    WidgetStateChanged?.Invoke(false);
                    RequestCheckStopMonitoring?.Invoke();
                };
            }

            if (!_activeWidget.IsVisible)
            {
                _activeWidget.Show();
            }

            RequestStartMonitoring?.Invoke();
            WidgetStateChanged?.Invoke(true);

            if (showToast)
            {
                MainWindowV2.Instance?.ShowToast("독립 자원 그래프 플로팅 위젯이 활성화되었습니다. (우클릭으로 설정)", ToastType.Success);
            }
        }

        public static void CloseWidget(bool showToast = false)
        {
            if (_activeWidget != null)
            {
                var w = _activeWidget;
                _activeWidget = null;
                try { w.Close(); } catch { }
                WidgetStateChanged?.Invoke(false);
                RequestCheckStopMonitoring?.Invoke();

                if (showToast)
                {
                    MainWindowV2.Instance?.ShowToast("플로팅 위젯을 닫았습니다.", ToastType.Info);
                }
            }
        }

        public static void DisableClickThrough()
        {
            if (_activeWidget != null && _activeWidget.IsClickThroughEnabled)
            {
                _activeWidget.SetClickThrough(false, showToast: true);
            }
        }

        public static void PushMetrics(
            double cpu,
            double ram,
            double gpu,
            IReadOnlyList<double> cpuHistory,
            IReadOnlyList<double> ramHistory,
            IReadOnlyList<double> gpuHistory)
        {
            _activeWidget?.UpdateTelemetry(cpu, ram, gpu, cpuHistory, ramHistory, gpuHistory);
        }
    }

    public partial class FloatingResourceWidgetWindow : Window
    {
        private const int GwlExStyle = -20;
        private const int WsExTransparent = 0x00000020;
        private const int WsExLayered = 0x00080000;
        private const int WsExToolWindow = 0x00000080;
        private const double SnapThresholdPx = 20.0;

        [DllImport("user32.dll", SetLastError = true)]
        private static extern int GetWindowLong(IntPtr hWnd, int nIndex);

        [DllImport("user32.dll", SetLastError = true)]
        private static extern int SetWindowLong(IntPtr hWnd, int nIndex, int dwNewLong);

        private readonly FloatingWidgetSettings _settings;
        private bool _isDragging = false;
        private Point _dragStartOffset;
        private IntPtr _hwnd = IntPtr.Zero;

        public bool IsClickThroughEnabled => _settings.IsClickThrough;

        public FloatingResourceWidgetWindow()
        {
            InitializeComponent();
            _settings = FloatingWidgetManager.LoadSettings();

            Opacity = Math.Clamp(_settings.Opacity, 0.2, 1.0);
            ApplyLockVisual();

            SourceInitialized += OnSourceInitialized;
            Loaded += OnWidgetLoaded;
            MiniGraphCanvas.SizeChanged += (_, _) => { };
        }

        private void OnSourceInitialized(object? sender, EventArgs e)
        {
            _hwnd = new WindowInteropHelper(this).Handle;
            ApplyExtendedWindowStyles();
        }

        private void OnWidgetLoaded(object sender, RoutedEventArgs e)
        {
            if (double.IsNaN(_settings.Left) || double.IsNaN(_settings.Top))
            {
                ResetPositionToTopRight(save: true, showToast: false);
            }
            else
            {
                Left = _settings.Left;
                Top = _settings.Top;
                EnsureWithinAnyWorkArea();
            }
        }

        private void ApplyExtendedWindowStyles()
        {
            if (_hwnd == IntPtr.Zero) return;
            int exStyle = GetWindowLong(_hwnd, GwlExStyle);
            exStyle |= WsExToolWindow | WsExLayered;
            if (_settings.IsClickThrough)
                exStyle |= WsExTransparent;
            else
                exStyle &= ~WsExTransparent;
            SetWindowLong(_hwnd, GwlExStyle, exStyle);
        }

        private void ApplyLockVisual()
        {
            LockDot.Visibility = _settings.IsLocked ? Visibility.Visible : Visibility.Collapsed;
            WidgetRootBorder.Cursor = _settings.IsLocked ? Cursors.Arrow : Cursors.SizeAll;
        }

        public void SetClickThrough(bool enabled, bool showToast = true)
        {
            _settings.IsClickThrough = enabled;
            ApplyExtendedWindowStyles();
            FloatingWidgetManager.SaveSettings(_settings);

            if (showToast)
            {
                MainWindowV2.Instance?.ShowToast(
                    enabled
                        ? "클릭 투과 모드가 켜졌습니다. 해제는 대시보드 또는 트레이 메뉴에서 할 수 있습니다."
                        : "클릭 투과 모드가 해제되어 위젯 조작이 가능합니다.",
                    ToastType.Info);
            }
        }

        public void UpdateTelemetry(
            double cpu,
            double ram,
            double gpu,
            IReadOnlyList<double> cpuHistory,
            IReadOnlyList<double> ramHistory,
            IReadOnlyList<double> gpuHistory)
        {
            if (!Dispatcher.CheckAccess())
            {
                Dispatcher.BeginInvoke(() => UpdateTelemetry(cpu, ram, gpu, cpuHistory, ramHistory, gpuHistory));
                return;
            }

            TxtMiniCpu.Text = $"{Math.Round(cpu):F0}%";
            TxtMiniRam.Text = $"{Math.Round(ram):F0}%";
            TxtMiniGpu.Text = $"{Math.Round(gpu):F0}%";

            double w = MiniGraphCanvas.ActualWidth;
            double h = MiniGraphCanvas.ActualHeight;
            if (w <= 4 || h <= 4) return;

            MiniCpuLine.Points = BuildPolylinePoints(cpuHistory, w, h);
            MiniRamLine.Points = BuildPolylinePoints(ramHistory, w, h);
            MiniGpuLine.Points = BuildPolylinePoints(gpuHistory, w, h);
        }

        private static PointCollection BuildPolylinePoints(IReadOnlyList<double> history, double width, double height)
        {
            var pts = new PointCollection();
            if (history == null || history.Count == 0) return pts;

            const int maxSamples = 60;
            int start = Math.Max(0, history.Count - maxSamples);
            int count = history.Count - start;
            double stepX = width / Math.Max(1, maxSamples - 1);
            double offsetX = width - ((count - 1) * stepX);

            for (int i = 0; i < count; i++)
            {
                double val = Math.Clamp(history[start + i], 0.0, 100.0);
                double x = offsetX + (i * stepX);
                double y = height - (val / 100.0 * (height - 4.0)) - 2.0;
                pts.Add(new Point(x, y));
            }
            return pts;
        }

        // =========================================================================
        // 마우스 드래그 + 4대 모서리 / 경계선 20px 실시간 자석 스냅
        // =========================================================================
        private void OnRootMouseLeftButtonDown(object sender, MouseButtonEventArgs e)
        {
            Focus();
            Keyboard.Focus(this);

            if (_settings.IsLocked) return;

            _isDragging = true;
            _dragStartOffset = e.GetPosition(this);
            WidgetRootBorder.CaptureMouse();
            e.Handled = true;
        }

        private void OnRootMouseMove(object sender, MouseEventArgs e)
        {
            if (!_isDragging || e.LeftButton != MouseButtonState.Pressed) return;

            Point screenPos = PointToScreen(e.GetPosition(this));
            var dpi = GetDpiScale();
            double cursorDipX = screenPos.X / dpi.X;
            double cursorDipY = screenPos.Y / dpi.Y;

            double rawLeft = cursorDipX - _dragStartOffset.X;
            double rawTop = cursorDipY - _dragStartOffset.Y;

            Rect workArea = GetCurrentWorkAreaDip(screenPos);
            (double snappedLeft, double snappedTop) = ApplyMagneticSnap(rawLeft, rawTop, workArea);

            Left = snappedLeft;
            Top = snappedTop;
        }

        private void OnRootMouseLeftButtonUp(object sender, MouseButtonEventArgs e)
        {
            if (!_isDragging) return;
            _isDragging = false;
            WidgetRootBorder.ReleaseMouseCapture();
            SaveCurrentPosition();
            e.Handled = true;
        }

        private (double Left, double Top) ApplyMagneticSnap(double left, double top, Rect workArea)
        {
            double rightEdge = workArea.Right - ActualWidth;
            double bottomEdge = workArea.Bottom - ActualHeight;

            if (Math.Abs(left - workArea.Left) <= SnapThresholdPx)
                left = workArea.Left;
            else if (Math.Abs(left - rightEdge) <= SnapThresholdPx)
                left = rightEdge;

            if (Math.Abs(top - workArea.Top) <= SnapThresholdPx)
                top = workArea.Top;
            else if (Math.Abs(top - bottomEdge) <= SnapThresholdPx)
                top = bottomEdge;

            return (left, top);
        }

        // =========================================================================
        // 키보드 방향키 1px 미세 조정
        // =========================================================================
        private void OnWidgetPreviewKeyDown(object sender, KeyEventArgs e)
        {
            if (_settings.IsLocked) return;

            double step = (Keyboard.Modifiers & ModifierKeys.Shift) != 0 ? 5.0 : 1.0;
            bool moved = true;
            switch (e.Key)
            {
                case Key.Left:  Left -= step; break;
                case Key.Right: Left += step; break;
                case Key.Up:    Top -= step;  break;
                case Key.Down:  Top += step;  break;
                default: moved = false; break;
            }

            if (moved)
            {
                e.Handled = true;
                SaveCurrentPosition();
            }
        }

        // =========================================================================
        // 우클릭 초소형 딥 다크 컨텍스트 메뉴 (투명도 슬라이더, 위치 잠금, 클릭 투과, 닫기)
        // =========================================================================
        private void OnRootMouseRightButtonUp(object sender, MouseButtonEventArgs e)
        {
            e.Handled = true;
            var cm = new ContextMenu
            {
                Style = (Style)FindResource("WidgetDarkContextMenuStyle")
            };

            // 1) 투명도 조절 슬라이더 (20% ~ 100%)
            var opacityPanel = new StackPanel { Width = 166, Margin = new Thickness(4, 2, 4, 4) };
            var opacityHeader = new DockPanel { Margin = new Thickness(0, 0, 0, 4) };
            var lblOpacity = new TextBlock
            {
                Text = "투명도 조절",
                FontSize = 11,
                FontWeight = FontWeights.SemiBold,
                Foreground = new SolidColorBrush(Color.FromRgb(0xE4, 0xE4, 0xE7))
            };
            var txtOpacityVal = new TextBlock
            {
                Text = $"{Math.Round(Opacity * 100):F0}%",
                FontSize = 11,
                FontWeight = FontWeights.Bold,
                Foreground = new SolidColorBrush(Color.FromRgb(0x38, 0xBD, 0xF8)),
                HorizontalAlignment = HorizontalAlignment.Right
            };
            opacityHeader.Children.Add(lblOpacity);
            opacityHeader.Children.Add(txtOpacityVal);

            var slider = new Slider
            {
                Minimum = 20,
                Maximum = 100,
                Value = Math.Round(Opacity * 100),
                TickFrequency = 5,
                IsSnapToTickEnabled = true
            };
            slider.ValueChanged += (_, args) =>
            {
                double op = Math.Clamp(args.NewValue / 100.0, 0.2, 1.0);
                Opacity = op;
                _settings.Opacity = op;
                txtOpacityVal.Text = $"{Math.Round(args.NewValue):F0}%";
                FloatingWidgetManager.SaveSettings(_settings);
            };

            opacityPanel.Children.Add(opacityHeader);
            opacityPanel.Children.Add(slider);

            var miOpacity = new MenuItem
            {
                Header = opacityPanel,
                StaysOpenOnClick = true,
                Focusable = false,
                Background = Brushes.Transparent,
                Padding = new Thickness(4, 2, 4, 2)
            };

            // 2) 위치 잠금 토글
            var miLock = new MenuItem
            {
                Header = "위치 잠금",
                IsCheckable = true,
                IsChecked = _settings.IsLocked,
                Style = (Style)FindResource("DarkMiniMenuItemStyle")
            };
            miLock.Click += (_, _) =>
            {
                _settings.IsLocked = miLock.IsChecked;
                ApplyLockVisual();
                FloatingWidgetManager.SaveSettings(_settings);
                MainWindowV2.Instance?.ShowToast(
                    _settings.IsLocked ? "플로팅 위젯 위치가 고정되었습니다." : "플로팅 위젯 위치 잠금이 해제되었습니다.",
                    ToastType.Info);
            };

            // 3) 클릭 투과 모드
            var miClickThrough = new MenuItem
            {
                Header = "클릭 투과 모드",
                IsCheckable = true,
                IsChecked = _settings.IsClickThrough,
                Style = (Style)FindResource("DarkMiniMenuItemStyle")
            };
            miClickThrough.Click += (_, _) => SetClickThrough(miClickThrough.IsChecked, showToast: true);

            // 4) 위치 초기화
            var miResetPos = new MenuItem
            {
                Header = "우상단으로 위치 초기화",
                Style = (Style)FindResource("DarkMiniMenuItemStyle")
            };
            miResetPos.Click += (_, _) => ResetPositionToTopRight(save: true, showToast: true);

            // 5) 위젯 닫기
            var miClose = new MenuItem
            {
                Header = "위젯 닫기",
                Style = (Style)FindResource("DarkMiniMenuItemStyle"),
                Foreground = new SolidColorBrush(Color.FromRgb(0xFB, 0x71, 0x85))
            };
            miClose.Click += (_, _) => FloatingWidgetManager.CloseWidget(showToast: true);

            cm.Items.Add(miOpacity);
            cm.Items.Add(new Separator { Background = new SolidColorBrush(Color.FromRgb(0x2E, 0x2E, 0x33)), Margin = new Thickness(4, 3, 4, 3) });
            cm.Items.Add(miLock);
            cm.Items.Add(miClickThrough);
            cm.Items.Add(miResetPos);
            cm.Items.Add(new Separator { Background = new SolidColorBrush(Color.FromRgb(0x2E, 0x2E, 0x33)), Margin = new Thickness(4, 3, 4, 3) });
            cm.Items.Add(miClose);

            cm.IsOpen = true;
        }

        private void ResetPositionToTopRight(bool save, bool showToast)
        {
            Rect wa = SystemParameters.WorkArea;
            Left = wa.Right - ActualWidth - 16;
            Top = wa.Top + 16;
            if (save) SaveCurrentPosition();
            if (showToast)
            {
                MainWindowV2.Instance?.ShowToast("플로팅 위젯 위치를 모니터 우상단으로 초기화했습니다.", ToastType.Info);
            }
        }

        private void EnsureWithinAnyWorkArea()
        {
            var dpi = GetDpiScale();
            var pt = new System.Drawing.Point((int)((Left + Width / 2) * dpi.X), (int)((Top + Height / 2) * dpi.Y));
            var screen = System.Windows.Forms.Screen.FromPoint(pt);
            var wa = new Rect(
                screen.WorkingArea.Left / dpi.X,
                screen.WorkingArea.Top / dpi.Y,
                screen.WorkingArea.Width / dpi.X,
                screen.WorkingArea.Height / dpi.Y);

            if (Left + ActualWidth < wa.Left + 20 || Left > wa.Right - 20 ||
                Top + ActualHeight < wa.Top + 20 || Top > wa.Bottom - 20)
            {
                ResetPositionToTopRight(save: true, showToast: false);
            }
        }

        private Rect GetCurrentWorkAreaDip(Point physicalScreenPoint)
        {
            var dpi = GetDpiScale();
            var screen = System.Windows.Forms.Screen.FromPoint(
                new System.Drawing.Point((int)physicalScreenPoint.X, (int)physicalScreenPoint.Y));
            return new Rect(
                screen.WorkingArea.Left / dpi.X,
                screen.WorkingArea.Top / dpi.Y,
                screen.WorkingArea.Width / dpi.X,
                screen.WorkingArea.Height / dpi.Y);
        }

        private Vector GetDpiScale()
        {
            var src = PresentationSource.FromVisual(this);
            if (src?.CompositionTarget != null)
            {
                var m = src.CompositionTarget.TransformToDevice;
                return new Vector(m.M11, m.M22);
            }
            return new Vector(1.0, 1.0);
        }

        private void SaveCurrentPosition()
        {
            _settings.Left = Math.Round(Left);
            _settings.Top = Math.Round(Top);
            FloatingWidgetManager.SaveSettings(_settings);
        }
    }
}