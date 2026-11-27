using System;
using System.Collections.Generic;
using System.Net.NetworkInformation;
using System.Runtime.InteropServices;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Threading;

namespace OptiCore.UI.Views.Tabs
{
    public partial class GamingToolkitTab : UserControl
    {
        #region Win32 P/Invoke & Structures
        [StructLayout(LayoutKind.Sequential)]
        public struct RECT
        {
            public int Left;
            public int Top;
            public int Right;
            public int Bottom;
        }

        [DllImport("user32.dll")]
        private static extern bool ClipCursor(ref RECT lpRect);

        [DllImport("user32.dll")]
        private static extern bool ClipCursor(IntPtr lpRect);

        [DllImport("user32.dll")]
        private static extern IntPtr GetForegroundWindow();

        [DllImport("user32.dll")]
        private static extern bool GetWindowRect(IntPtr hWnd, out RECT lpRect);
        #endregion

        #region Fields & DB
        private bool _isCursorLocked = false;
        private IntPtr _lockedWindowHandle = IntPtr.Zero;
        private DispatcherTimer? _cursorLockTimer;
        private double _lastTargetSens = 0.0;

        private static readonly Dictionary<string, double> GameYawDb = new()
        {
            { "발로란트", 0.07 },
            { "오버워치 2", 0.0066 },
            { "CS2 / Apex", 0.022 },
            { "CS2 / 에이펙스 레전드", 0.022 },
            { "배틀그라운드", 0.00222 },
            { "레인보우 식스 시즈", 0.00572 }
        };
        #endregion

        public GamingToolkitTab()
        {
            InitializeComponent();
            Unloaded += OnTabUnloaded;
        }

        private void OnTabUnloaded(object sender, RoutedEventArgs e)
        {
            ReleaseCursorLock();
        }

        #region 1. 마우스 커서 락 엔진
        private void OnCursorLockToggleClick(object sender, RoutedEventArgs e)
        {
            if (_isCursorLocked)
            {
                ReleaseCursorLock();
            }
            else
            {
                ActivateCursorLock();
            }
        }

        private void ActivateCursorLock()
        {
            bool isPrimary = CursorLockPrimaryRadio?.IsChecked == true;
            RECT lockRect = new RECT();

            if (isPrimary)
            {
                int w = (int)SystemParameters.PrimaryScreenWidth;
                int h = (int)SystemParameters.PrimaryScreenHeight;
                lockRect = new RECT { Left = 0, Top = 0, Right = w, Bottom = h };
                _lockedWindowHandle = IntPtr.Zero;
            }
            else
            {
                _lockedWindowHandle = GetForegroundWindow();
                if (_lockedWindowHandle == IntPtr.Zero || !GetWindowRect(_lockedWindowHandle, out lockRect))
                {
                    int w = (int)SystemParameters.PrimaryScreenWidth;
                    int h = (int)SystemParameters.PrimaryScreenHeight;
                    lockRect = new RECT { Left = 0, Top = 0, Right = w, Bottom = h };
                }
            }

            if (ClipCursor(ref lockRect))
            {
                _isCursorLocked = true;
                if (CursorLockToggleButton != null)
                {
                    CursorLockToggleButton.Content = "커서 락 해제";
                }
                if (CursorLockStatusText != null)
                {
                    CursorLockStatusText.Text = isPrimary ? "상태: 주 모니터 고정 중" : "상태: 활성 창 고정 중";
                    CursorLockStatusText.Foreground = TryFindResource("AccentBrush") as Brush ?? Brushes.DodgerBlue;
                }
                StartCursorLockWatchdog();
            }
            else
            {
                if (CursorLockStatusText != null)
                {
                    CursorLockStatusText.Text = "상태: 고정 실패";
                }
            }
        }

        private void ReleaseCursorLock()
        {
            ClipCursor(IntPtr.Zero);
            _isCursorLocked = false;
            _lockedWindowHandle = IntPtr.Zero;

            if (_cursorLockTimer != null)
            {
                _cursorLockTimer.Stop();
                _cursorLockTimer.Tick -= OnCursorLockTimerTick;
                _cursorLockTimer = null;
            }

            if (CursorLockToggleButton != null)
            {
                CursorLockToggleButton.Content = "커서 락 활성화";
            }
            if (CursorLockStatusText != null)
            {
                CursorLockStatusText.Text = "상태: 해제됨";
                CursorLockStatusText.Foreground = TryFindResource("TextSecondaryBrush") as Brush ?? Brushes.Gray;
            }
        }

        private void StartCursorLockWatchdog()
        {
            if (_cursorLockTimer == null)
            {
                _cursorLockTimer = new DispatcherTimer
                {
                    Interval = TimeSpan.FromMilliseconds(300)
                };
                _cursorLockTimer.Tick += OnCursorLockTimerTick;
            }
            _cursorLockTimer.Start();
        }

        private void OnCursorLockTimerTick(object? sender, EventArgs e)
        {
            if (!_isCursorLocked) return;

            if (CursorLockActiveWindowRadio?.IsChecked == true && _lockedWindowHandle != IntPtr.Zero)
            {
                IntPtr currentForeground = GetForegroundWindow();
                if (currentForeground != _lockedWindowHandle)
                {
                    ReleaseCursorLock();
                }
            }
        }
        #endregion

        #region 2. 6대 FPS 인게임 eDPI & 감도 변환기
        private void OnCalculateSensClick(object sender, RoutedEventArgs e)
        {
            if (!int.TryParse(MouseDpiInputText?.Text?.Trim(), out int dpi) || dpi <= 0)
            {
                if (TargetSensResultText != null) TargetSensResultText.Text = "오류: DPI를 올바른 정수로 입력하세요.";
                return;
            }

            if (!double.TryParse(SourceSensInputText?.Text?.Trim(), out double sourceSens) || sourceSens <= 0)
            {
                if (TargetSensResultText != null) TargetSensResultText.Text = "오류: 기준 감도를 올바른 숫자로 입력하세요.";
                return;
            }

            string sourceGame = (SourceGameComboBox?.SelectedItem as ComboBoxItem)?.Content?.ToString() ?? "발로란트";
            string targetGame = (TargetGameComboBox?.SelectedItem as ComboBoxItem)?.Content?.ToString() ?? "오버워치 2";

            if (!GameYawDb.TryGetValue(sourceGame, out double sourceYaw) ||
                !GameYawDb.TryGetValue(targetGame, out double targetYaw))
            {
                if (TargetSensResultText != null) TargetSensResultText.Text = "오류: 게임 정보를 찾을 수 없습니다.";
                return;
            }

            double targetSens = (sourceSens * sourceYaw) / targetYaw;
            double cm360 = (360.0 / (dpi * sourceSens * sourceYaw)) * 2.54;

            _lastTargetSens = targetSens;

            if (TargetSensResultText != null)
            {
                TargetSensResultText.Text = $"환산 감도: {targetSens:F4}";
            }

            if (Cm360ResultText != null)
            {
                Cm360ResultText.Text = $"360° 회전 거리: {cm360:F2} cm";
            }

            if (CopyTargetSensButton != null)
            {
                CopyTargetSensButton.Content = "결과 복사";
            }
        }

        private void OnCopyTargetSensClick(object sender, RoutedEventArgs e)
        {
            if (_lastTargetSens <= 0.0)
            {
                string rawText = TargetSensResultText?.Text?.Replace("환산 감도: ", "")?.Trim() ?? "";
                if (double.TryParse(rawText, out double parsed))
                {
                    _lastTargetSens = parsed;
                }
            }

            if (_lastTargetSens > 0.0)
            {
                Clipboard.SetText($"{_lastTargetSens:F4}");
                if (CopyTargetSensButton != null)
                {
                    CopyTargetSensButton.Content = "복사 완료!";
                }
            }
            else
            {
                if (CopyTargetSensButton != null)
                {
                    CopyTargetSensButton.Content = "계산 필요";
                }
            }
        }
        #endregion

        #region 3. 게임 서버 레이턴시(ICMP Ping) 진단
        private async void OnRunPingTestClick(object sender, RoutedEventArgs e)
        {
            if (RunPingTestButton != null) RunPingTestButton.IsEnabled = false;
            if (PingResultSummaryText != null)
            {
                PingResultSummaryText.Text = "국내 게이트웨이 및 게임 서버 지연 시간 측정 중...";
                PingResultSummaryText.Foreground = TryFindResource("AccentBrush") as Brush ?? Brushes.DodgerBlue;
            }

            try
            {
                using var ping = new Ping();
                string targetHost = "168.126.63.1";
                PingReply reply = await ping.SendPingAsync(targetHost, 1500);

                if (reply.Status == IPStatus.Success)
                {
                    long rtt = reply.RoundtripTime;
                    string grade = rtt <= 15 ? "매우 쾌적 (국내 최고 수준)" :
                                   rtt <= 30 ? "쾌적 (경쟁전 최적)" :
                                   rtt <= 60 ? "양호 (일반 플레이)" : "지연 감지 (네트워크 확인 권장)";

                    if (PingResultSummaryText != null)
                    {
                        PingResultSummaryText.Text = $"정상 ({rtt}ms) · {grade} [대상: {targetHost}]";
                        PingResultSummaryText.Foreground = TryFindResource("TextPrimaryBrush") as Brush ?? Brushes.White;
                    }
                }
                else
                {
                    targetHost = "1.1.1.1";
                    reply = await ping.SendPingAsync(targetHost, 1500);
                    if (reply.Status == IPStatus.Success)
                    {
                        long rtt = reply.RoundtripTime;
                        if (PingResultSummaryText != null)
                        {
                            PingResultSummaryText.Text = $"정상 ({rtt}ms) · Cloudflare 게이트웨이 응답";
                            PingResultSummaryText.Foreground = TryFindResource("TextPrimaryBrush") as Brush ?? Brushes.White;
                        }
                    }
                    else
                    {
                        if (PingResultSummaryText != null)
                        {
                            PingResultSummaryText.Text = $"측정 실패 (패킷 응답 없음: {reply.Status})";
                            PingResultSummaryText.Foreground = TryFindResource("TextSecondaryBrush") as Brush ?? Brushes.Gray;
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                if (PingResultSummaryText != null)
                {
                    PingResultSummaryText.Text = $"측정 오류 ({ex.Message})";
                    PingResultSummaryText.Foreground = TryFindResource("TextSecondaryBrush") as Brush ?? Brushes.Gray;
                }
            }
            finally
            {
                if (RunPingTestButton != null) RunPingTestButton.IsEnabled = true;
            }
        }
        #endregion
    }
}
