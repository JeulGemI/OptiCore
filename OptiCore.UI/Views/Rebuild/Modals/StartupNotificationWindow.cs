using OptiCore.UI.Themes;
using System;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Media.Effects;
using System.Windows.Threading;

namespace OptiCore.UI.Views.Rebuild.Modals
{
    public class StartupNotificationWindow : Window
    {
        private readonly int _positionIndex;
        private readonly int _totalSeconds;
        private int _remainingSeconds;
        private readonly DispatcherTimer _countdownTimer;
        private readonly ScaleTransform _scaleTransform = new(1.0, 1.0);
        private readonly TranslateTransform _translateTransform = new(0.0, 0.0);
        private readonly TextBlock _txtCountdown;
        private readonly Border _progressFill;
        private readonly Border _progressTrack;
        private bool _isClosing = false;

        public StartupNotificationWindow(int positionIndex, int durationSec)
        {
            _positionIndex = positionIndex;
            _totalSeconds = Math.Clamp(durationSec, 45, 90);
            _remainingSeconds = _totalSeconds;

            Width = 368;
            SizeToContent = SizeToContent.Height;
            WindowStyle = WindowStyle.None;
            AllowsTransparency = true;
            Background = Brushes.Transparent;
            Topmost = true;
            ShowInTaskbar = false;
            ShowActivated = false;
            ResizeMode = ResizeMode.NoResize;
            Cursor = Cursors.Hand;
            Opacity = 0;

            var transformGroup = new TransformGroup();
            transformGroup.Children.Add(_scaleTransform);
            transformGroup.Children.Add(_translateTransform);

            var rootBorder = new Border
            {
                Background = RebuildThemeManager.GetBrush("ThemeBgCard", "#FF18181B"),
                BorderBrush = RebuildThemeManager.GetBrush("ThemeAccentBorder", "#FF2563EB"),
                BorderThickness = new Thickness(1.5),
                CornerRadius = new CornerRadius(10),
                Padding = new Thickness(16, 14, 16, 13),
                Margin = new Thickness(8),
                RenderTransformOrigin = new Point(0.5, 0.5),
                RenderTransform = transformGroup,
                Effect = new DropShadowEffect
                {
                    Color = Colors.Black,
                    BlurRadius = 16,
                    ShadowDepth = 2,
                    Opacity = 0.32
                }
            };

            var stack = new StackPanel();

            // 상단 뱃지 + 남은 시간
            var topGrid = new Grid { Margin = new Thickness(0, 0, 0, 8) };
            topGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
            topGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });

            var badge = new Border
            {
                Background = RebuildThemeManager.GetBrush("ThemeAccentBg", "#FF1E293B"),
                BorderBrush = RebuildThemeManager.GetBrush("ThemeAccentBorder", "#FF2563EB"),
                BorderThickness = new Thickness(1),
                CornerRadius = new CornerRadius(4),
                Padding = new Thickness(7, 2, 7, 2),
                Child = new TextBlock
                {
                    Text = "Windows 시작 기동",
                    FontSize = 10.5,
                    FontWeight = FontWeights.Bold,
                    Foreground = RebuildThemeManager.GetBrush("ThemeAccentText", "#FF60A5FA")
                }
            };
            Grid.SetColumn(badge, 0);
            topGrid.Children.Add(badge);

            _txtCountdown = new TextBlock
            {
                Text = FormatRemaining(_remainingSeconds),
                FontSize = 10.5,
                FontWeight = FontWeights.SemiBold,
                Foreground = RebuildThemeManager.GetBrush("ThemeTextMuted", "#FF71717A"),
                HorizontalAlignment = HorizontalAlignment.Right,
                VerticalAlignment = VerticalAlignment.Center
            };
            Grid.SetColumn(_txtCountdown, 1);
            topGrid.Children.Add(_txtCountdown);

            stack.Children.Add(topGrid);

            // 본문 타이틀 & 설명
            stack.Children.Add(new TextBlock
            {
                Text = "OptiCore 최적화 엔진이 준비되었습니다",
                FontSize = 13.5,
                FontWeight = FontWeights.Bold,
                Foreground = RebuildThemeManager.GetBrush("ThemeTextPrimary", "#FFFFFFFF"),
                Margin = new Thickness(0, 0, 0, 4)
            });

            stack.Children.Add(new TextBlock
            {
                Text = "백그라운드 게임 감지 및 전역 단축키가 활성화되었습니다. 알림을 클릭하면 즉시 닫힙니다.",
                FontSize = 11.5,
                Foreground = RebuildThemeManager.GetBrush("ThemeTextSecondary", "#FFA1A1AA"),
                TextWrapping = TextWrapping.Wrap,
                LineHeight = 17,
                Margin = new Thickness(0, 0, 0, 10)
            });

            // 하단 남은 시간 진행 바
            _progressTrack = new Border
            {
                Height = 3,
                CornerRadius = new CornerRadius(1.5),
                Background = RebuildThemeManager.GetBrush("ThemeBorderSubtle", "#FF232328"),
                ClipToBounds = true
            };

            _progressFill = new Border
            {
                Height = 3,
                CornerRadius = new CornerRadius(1.5),
                HorizontalAlignment = HorizontalAlignment.Left,
                Background = RebuildThemeManager.GetBrush("ThemeAccentBorder", "#FF2563EB")
            };
            _progressTrack.Child = _progressFill;
            stack.Children.Add(_progressTrack);

            rootBorder.Child = stack;
            Content = rootBorder;

            PreviewMouseLeftButtonDown += OnToastPreviewMouseDown;
            PreviewMouseLeftButtonUp += OnToastPreviewMouseUp;
            Loaded += OnToastLoaded;

            _countdownTimer = new DispatcherTimer { Interval = TimeSpan.FromSeconds(1) };
            _countdownTimer.Tick += (_, _) =>
            {
                _remainingSeconds--;
                if (_remainingSeconds <= 0)
                {
                    _countdownTimer.Stop();
                    FadeOutAndClose();
                }
                else
                {
                    _txtCountdown.Text = FormatRemaining(_remainingSeconds);
                }
            };
        }

        private static string FormatRemaining(int sec)
        {
            if (sec >= 60)
            {
                int rem = sec - 60;
                return rem == 0 ? "1분 후 자동 닫힘" : $"1분 {rem}초 후 자동 닫힘";
            }
            return $"{sec}초 후 자동 닫힘";
        }

        private void OnToastLoaded(object sender, RoutedEventArgs e)
        {
            UpdateLayout();
            PositionWindow(_positionIndex);

            // 페이드 인 애니메이션
            BeginAnimation(OpacityProperty, new DoubleAnimation(0.0, 1.0, TimeSpan.FromMilliseconds(180)));

            // 하단 진행 바 카운트다운 애니메이션
            double trackWidth = _progressTrack.ActualWidth > 0 ? _progressTrack.ActualWidth : 320;
            _progressFill.Width = trackWidth;
            _progressFill.BeginAnimation(WidthProperty, new DoubleAnimation(trackWidth, 0.0, TimeSpan.FromSeconds(_totalSeconds)));

            _countdownTimer.Start();
        }

        private void PositionWindow(int positionIndex)
        {
            var workArea = SystemParameters.WorkArea;
            const double margin = 16.0;
            double w = ActualWidth > 0 ? ActualWidth : Width;
            double h = ActualHeight > 0 ? ActualHeight : 120;

            switch (positionIndex)
            {
                case 1: // 우측 상단 ↗
                    Left = workArea.Right - w - margin;
                    Top = workArea.Top + margin;
                    break;
                case 2: // 좌측 하단 ↙
                    Left = workArea.Left + margin;
                    Top = workArea.Bottom - h - margin;
                    break;
                case 3: // 좌측 상단 ↖
                    Left = workArea.Left + margin;
                    Top = workArea.Top + margin;
                    break;
                case 0: // 우측 하단 (기본값) ↘
                default:
                    Left = workArea.Right - w - margin;
                    Top = workArea.Bottom - h - margin;
                    break;
            }
        }

        private void OnToastPreviewMouseDown(object sender, MouseButtonEventArgs e)
        {
            if (_isClosing) return;
            CaptureMouse();
            var anim = new DoubleAnimation(0.96, TimeSpan.FromMilliseconds(60));
            _scaleTransform.BeginAnimation(ScaleTransform.ScaleXProperty, anim);
            _scaleTransform.BeginAnimation(ScaleTransform.ScaleYProperty, anim);
        }

        private void OnToastPreviewMouseUp(object sender, MouseButtonEventArgs e)
        {
            if (_isClosing) return;
            if (IsMouseCaptured) ReleaseMouseCapture();
            _countdownTimer.Stop();
            FadeOutAndClose();
        }

        protected override void OnLostMouseCapture(MouseEventArgs e)
        {
            base.OnLostMouseCapture(e);
            if (!_isClosing)
            {
                var restoreAnim = new DoubleAnimation(1.0, TimeSpan.FromMilliseconds(60));
                _scaleTransform.BeginAnimation(ScaleTransform.ScaleXProperty, restoreAnim);
                _scaleTransform.BeginAnimation(ScaleTransform.ScaleYProperty, restoreAnim);
            }
        }

        private void FadeOutAndClose()
        {
            if (_isClosing) return;
            _isClosing = true;

            var fadeAnim = new DoubleAnimation(0.0, TimeSpan.FromMilliseconds(120));
            var slideAnim = new DoubleAnimation(-8.0, TimeSpan.FromMilliseconds(120));
            fadeAnim.Completed += (_, _) => Close();

            BeginAnimation(OpacityProperty, fadeAnim);
            _translateTransform.BeginAnimation(TranslateTransform.YProperty, slideAnim);
        }
    }
}