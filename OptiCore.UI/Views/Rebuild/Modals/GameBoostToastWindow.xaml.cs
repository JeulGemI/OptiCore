using OptiCore.UI.Themes;
using System;
using System.Windows;
using System.Windows.Input;
using System.Windows.Media.Animation;
using System.Windows.Threading;

namespace OptiCore.UI.Views.Rebuild.Modals
{
    public partial class GameBoostToastWindow : Window
    {
        private readonly int _durationSec;
        private readonly DispatcherTimer _autoCloseTimer;
        private bool _isClosing = false;

        public GameBoostToastWindow(int positionIndex, int durationSec)
        {
            InitializeComponent();

            _durationSec = Math.Clamp(durationSec, 3, 12);
            PositionWindow(positionIndex);

            _autoCloseTimer = new DispatcherTimer
            {
                Interval = TimeSpan.FromSeconds(_durationSec)
            };
            _autoCloseTimer.Tick += (s, e) =>
            {
                _autoCloseTimer.Stop();
                FadeOutAndClose();
            };

            Loaded += OnToastLoaded;
        }

        private void OnToastLoaded(object sender, RoutedEventArgs e)
        {
            double trackWidth = BoostProgressTrack.ActualWidth > 0 ? BoostProgressTrack.ActualWidth : 290.0;
            BoostProgressFill.Width = trackWidth;

            var shrinkAnim = new DoubleAnimation(trackWidth, 0.0, TimeSpan.FromSeconds(_durationSec));
            BoostProgressFill.BeginAnimation(WidthProperty, shrinkAnim);

            _autoCloseTimer.Start();
        }

        private void PositionWindow(int positionIndex)
        {
            var workArea = SystemParameters.WorkArea;
            const double margin = 20.0;

            switch (positionIndex)
            {
                case 1: // 우측 상단 ↗
                    Left = workArea.Right - Width - margin;
                    Top = workArea.Top + margin;
                    break;
                case 2: // 좌측 하단 ↙
                    Left = workArea.Left + margin;
                    Top = workArea.Bottom - Height - margin;
                    break;
                case 3: // 좌측 상단 ↖
                    Left = workArea.Left + margin;
                    Top = workArea.Top + margin;
                    break;
                case 0: // 우측 하단 (기본값) ↘
                default:
                    Left = workArea.Right - Width - margin;
                    Top = workArea.Bottom - Height - margin;
                    break;
            }
        }

        private void OnToastPreviewMouseDown(object sender, MouseButtonEventArgs e)
        {
            if (_isClosing) return;

            CaptureMouse();

            var anim = new DoubleAnimation(0.96, TimeSpan.FromMilliseconds(60));
            ToastScale.BeginAnimation(System.Windows.Media.ScaleTransform.ScaleXProperty, anim);
            ToastScale.BeginAnimation(System.Windows.Media.ScaleTransform.ScaleYProperty, anim);
        }

        private void OnToastPreviewMouseUp(object sender, MouseButtonEventArgs e)
        {
            if (_isClosing) return;

            if (IsMouseCaptured)
            {
                ReleaseMouseCapture();
            }

            _autoCloseTimer.Stop();
            FadeOutAndClose();
        }

        protected override void OnLostMouseCapture(MouseEventArgs e)
        {
            base.OnLostMouseCapture(e);
            if (!_isClosing)
            {
                var restoreAnim = new DoubleAnimation(1.0, TimeSpan.FromMilliseconds(60));
                ToastScale.BeginAnimation(System.Windows.Media.ScaleTransform.ScaleXProperty, restoreAnim);
                ToastScale.BeginAnimation(System.Windows.Media.ScaleTransform.ScaleYProperty, restoreAnim);
            }
        }

        private void FadeOutAndClose()
        {
            if (_isClosing) return;
            _isClosing = true;

            var fadeAnim = new DoubleAnimation(0.0, TimeSpan.FromMilliseconds(120));
            var slideAnim = new DoubleAnimation(-8.0, TimeSpan.FromMilliseconds(120));

            fadeAnim.Completed += (s, e) => Close();

            BeginAnimation(OpacityProperty, fadeAnim);
            ToastTranslate.BeginAnimation(System.Windows.Media.TranslateTransform.YProperty, slideAnim);
        }
    }
}