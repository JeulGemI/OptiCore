using OptiCore.UI.Themes;
using System;
using System.Diagnostics;
using System.Globalization;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Controls;

namespace OptiCore.UI.Views.Rebuild.Tabs
{
    public partial class GamingToolkitRebuildTab : UserControl
    {
        [StructLayout(LayoutKind.Sequential)]
        public struct RECT
        {
            public int Left;
            public int Top;
            public int Right;
            public int Bottom;
        }

        [DllImport("user32.dll")]
        [return: MarshalAs(UnmanagedType.Bool)]
        public static extern bool ClipCursor(ref RECT lpRect);

        [DllImport("user32.dll")]
        [return: MarshalAs(UnmanagedType.Bool)]
        public static extern bool ClipCursor(IntPtr lpRect);

        [DllImport("user32.dll")]
        public static extern IntPtr GetForegroundWindow();

        [DllImport("user32.dll")]
        [return: MarshalAs(UnmanagedType.Bool)]
        public static extern bool GetWindowRect(IntPtr hWnd, out RECT lpRect);

        private bool _isCursorLocked = false;
        private ResizeMode _originalResizeMode = ResizeMode.CanResize;

        public GamingToolkitRebuildTab()
        {
            InitializeComponent();
            Loaded += OnLoaded;
            Unloaded += OnUnloaded;
        }

        private void OnLoaded(object sender, RoutedEventArgs e)
        {
            var win = Window.GetWindow(this);
            if (win != null)
            {
                _originalResizeMode = win.ResizeMode;
                win.Deactivated += OnWindowDeactivated;
            }
            Recalculate();
        }

        private void OnUnloaded(object sender, RoutedEventArgs e)
        {
            UnlockCursor();
            var win = Window.GetWindow(this);
            if (win != null)
            {
                win.Deactivated -= OnWindowDeactivated;
            }
        }

        private void OnWindowDeactivated(object? sender, EventArgs e)
        {
            if (_isCursorLocked)
            {
                UnlockCursor();
            }
        }

        private void OnToggleCursorLockClick(object sender, RoutedEventArgs e)
        {
            if (_isCursorLocked)
            {
                UnlockCursor();
            }
            else
            {
                LockCursor();
            }
        }

        private void LockCursor()
        {
            try
            {
                RECT lockRect;

                if (RadioActiveWindow.IsChecked == true)
                {
                    IntPtr fgHwnd = GetForegroundWindow();
                    if (fgHwnd != IntPtr.Zero && GetWindowRect(fgHwnd, out RECT winRect))
                    {
                        lockRect = winRect;
                    }
                    else
                    {
                        lockRect = new RECT
                        {
                            Left = 0,
                            Top = 0,
                            Right = (int)SystemParameters.PrimaryScreenWidth,
                            Bottom = (int)SystemParameters.PrimaryScreenHeight
                        };
                    }
                }
                else
                {
                    lockRect = new RECT
                    {
                        Left = 0,
                        Top = 0,
                        Right = (int)SystemParameters.PrimaryScreenWidth,
                        Bottom = (int)SystemParameters.PrimaryScreenHeight
                    };
                }

                if (ClipCursor(ref lockRect))
                {
                    _isCursorLocked = true;
                    ToggleCursorLockButton.Content = "커서 락 해제";
                    CursorLockStatusBadge.Text = "마우스 가둠 작동 중";
                    CursorLockDescText.Text = "상태: 마우스 영역 제한 중 (창 크기 조절 잠금, Alt+Tab 안전 자동 해제)";

                    var win = Window.GetWindow(this);
                    if (win != null)
                    {
                        _originalResizeMode = win.ResizeMode;
                        win.ResizeMode = ResizeMode.NoResize;
                    }
                }
            }
            catch (Exception ex)
            {
                Debug.WriteLine($"[OptiCore] ClipCursor Failed: {ex.Message}");
            }
        }

        private void UnlockCursor()
        {
            try
            {
                ClipCursor(IntPtr.Zero);
                _isCursorLocked = false;
                ToggleCursorLockButton.Content = "커서 락 활성화";
                CursorLockStatusBadge.Text = "잠금 대기 중";
                CursorLockDescText.Text = "상태: 마우스 잠금 해제됨 (Alt+Tab 안전 자동 해제)";

                var win = Window.GetWindow(this);
                if (win != null)
                {
                    win.ResizeMode = _originalResizeMode;
                }
            }
            catch (Exception ex)
            {
                Debug.WriteLine($"[OptiCore] UnlockCursor Failed: {ex.Message}");
            }
        }

        private void OnCalculateSensitivityClick(object sender, RoutedEventArgs e)
        {
            Recalculate();
        }

        private void Recalculate()
        {
            try
            {
                if (!double.TryParse(TxtMouseDpi.Text.Trim(), NumberStyles.Any, CultureInfo.InvariantCulture, out double dpi) || dpi <= 0)
                {
                    dpi = 800;
                    TxtMouseDpi.Text = "800";
                }

                if (!double.TryParse(TxtSourceSens.Text.Trim(), NumberStyles.Any, CultureInfo.InvariantCulture, out double sourceSens) || sourceSens <= 0)
                {
                    sourceSens = 0.35;
                    TxtSourceSens.Text = "0.35";
                }

                string sourceTag = GetSelectedTag(ComboSourceGame);
                string targetTag = GetSelectedTag(ComboTargetGame);

                double sourceYaw = GetYawByTag(sourceTag);
                double targetYaw = GetYawByTag(targetTag);

                double targetSens = (sourceSens * sourceYaw) / targetYaw;
                double cm360 = (360.0 / (dpi * sourceSens * sourceYaw)) * 2.54;

                TxtResultSens.Text = targetSens.ToString("F3", CultureInfo.InvariantCulture);
                TxtResultCm.Text = $"{cm360:F2} cm";
                TxtResultFormulaDesc.Text = $"{GetGameNameByTag(sourceTag)} -> {GetGameNameByTag(targetTag)} 변환 완료 (동일 360° 물리 회전 거리)";
            }
            catch (Exception ex)
            {
                Debug.WriteLine($"[OptiCore] Calc Sens Failed: {ex.Message}");
            }
        }

        private static string GetSelectedTag(ComboBox combo)
        {
            if (combo.SelectedItem is ComboBoxItem item && item.Tag != null)
            {
                return item.Tag.ToString() ?? "cs2";
            }
            return combo.SelectedIndex switch
            {
                0 => "valorant",
                1 => "overwatch",
                2 => "cs2",
                3 => "pubg",
                4 => "r6",
                _ => "cs2"
            };
        }

        private static double GetYawByTag(string tag)
        {
            return tag.ToLowerInvariant() switch
            {
                "valorant" => 0.07,
                "overwatch" => 0.0066,
                "cs2" => 0.022,
                "pubg" => 0.002222,
                "r6" => 0.00572,
                _ => 0.022
            };
        }

        private static string GetGameNameByTag(string tag)
        {
            return tag.ToLowerInvariant() switch
            {
                "valorant" => "발로란트",
                "overwatch" => "오버워치 2",
                "cs2" => "CS2 / Apex 레전드",
                "pubg" => "배틀그라운드",
                "r6" => "레인보우 식스 시즈",
                _ => "FPS"
            };
        }

        private void OnCopyResultClick(object sender, RoutedEventArgs e)
        {
            try
            {
                Clipboard.SetText(TxtResultSens.Text);
                TxtResultFormulaDesc.Text = $"클립보드에 감도 값({TxtResultSens.Text})이 복사되었습니다.";
            }
            catch { }
        }
    }
}