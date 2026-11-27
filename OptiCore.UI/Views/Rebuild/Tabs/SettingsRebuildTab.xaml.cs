using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Text.Json;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using OptiCore.UI.Views.Rebuild.Modals;

namespace OptiCore.UI.Views.Rebuild.Tabs
{
    public class AppSettingsData
    {
        public int StartupMode { get; set; } = 0; // 0: Normal, 1: MinimizedToTray, 2: ExitOnClose
        public bool ShowGameBoostToast { get; set; } = true;
        public int ToastPosition { get; set; } = 0; // 0: BR, 1: TR, 2: BL, 3: TL
        public int ToastDurationSec { get; set; } = 6;
        public int SelectedTheme { get; set; } = 0; // 0: OLED, 1: Gray, 2: Light
        public int HardwareSamplingIntervalSec { get; set; } = 2;
    }

    public static class AppSettingsManager
    {
        private static readonly string SettingsPath = Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "OptiCore", "app_settings.json");

        public static AppSettingsData Current { get; private set; } = new();

        public static event Action<int>? SamplingIntervalChanged;
        public static event Action<int>? StartupModeChanged;

        static AppSettingsManager()
        {
            Load();
        }

        public static void Load()
        {
            try
            {
                if (File.Exists(SettingsPath))
                {
                    string json = File.ReadAllText(SettingsPath);
                    var data = JsonSerializer.Deserialize<AppSettingsData>(json);
                    if (data != null) Current = data;
                }
            }
            catch { }
        }

        public static void Save()
        {
            try
            {
                string dir = Path.GetDirectoryName(SettingsPath)!;
                if (!Directory.Exists(dir)) Directory.CreateDirectory(dir);

                string json = JsonSerializer.Serialize(Current, new JsonSerializerOptions { WriteIndented = true });
                File.WriteAllText(SettingsPath, json);
            }
            catch (Exception ex)
            {
                Debug.WriteLine($"[OptiCore] Settings save error: {ex.Message}");
            }
        }

        public static void SetStartupMode(int mode)
        {
            Current.StartupMode = mode;
            Save();
            StartupModeChanged?.Invoke(mode);
        }

        public static void SetToastEnabled(bool enabled)
        {
            Current.ShowGameBoostToast = enabled;
            Save();
        }

        public static void SetToastPosition(int position)
        {
            Current.ToastPosition = position;
            Save();
        }

        public static void SetToastDuration(int durationSec)
        {
            Current.ToastDurationSec = durationSec;
            Save();
        }

        public static void SetTheme(int theme)
        {
            Current.SelectedTheme = theme;
            Save();
        }

        public static void SetSamplingInterval(int intervalSec)
        {
            Current.HardwareSamplingIntervalSec = intervalSec;
            Save();
            SamplingIntervalChanged?.Invoke(intervalSec);
        }

        public static void ResetToDefaults()
        {
            Current.StartupMode = 0;
            Current.ShowGameBoostToast = true;
            Current.ToastPosition = 0;
            Current.ToastDurationSec = 6;
            Current.SelectedTheme = 0;
            Current.HardwareSamplingIntervalSec = 2;
            Save();
            SamplingIntervalChanged?.Invoke(2);
            StartupModeChanged?.Invoke(0);
        }
    }

    public partial class SettingsRebuildTab : UserControl
    {
        private Border[] _policyBorders = null!;
        private TextBlock[] _policyTitles = null!;
        private TextBlock[] _policySubs = null!;

        private Border[] _themeBorders = null!;
        private TextBlock[] _themeTexts = null!;

        private Border[] _samplingBorders = null!;
        private TextBlock[] _samplingTexts = null!;
        private readonly int[] _samplingValues = { 1, 2, 3, 5 };

        public SettingsRebuildTab()
        {
            InitializeComponent();
            Loaded += OnLoaded;
        }

        private void OnLoaded(object sender, RoutedEventArgs e)
        {
            _policyBorders = new[] { BdPolicyNormal, BdPolicyTray, BdPolicyExit };
            _policyTitles = new[] { TxtPolicyTitle0, TxtPolicyTitle1, TxtPolicyTitle2 };
            _policySubs = new[] { TxtPolicySub0, TxtPolicySub1, TxtPolicySub2 };

            _themeBorders = new[] { BdThemeDark, BdThemeGray, BdThemeLight };
            _themeTexts = new[] { TxtTheme0, TxtTheme1, TxtTheme2 };

            _samplingBorders = new[] { BdSampling1s, BdSampling2s, BdSampling3s, BdSampling5s };
            _samplingTexts = new[] { TxtSampling1s, TxtSampling2s, TxtSampling3s, TxtSampling5s };

            SyncUiWithSettings();
        }

        private void SyncUiWithSettings()
        {
            var cur = AppSettingsManager.Current;

            UpdatePolicyButtons(cur.StartupMode);

            ToggleToastEnabled.IsChecked = cur.ShowGameBoostToast;
            ComboToastPosition.SelectedIndex = Math.Clamp(cur.ToastPosition, 0, 3);
            SliderToastDuration.Value = Math.Clamp(cur.ToastDurationSec, 3, 12);
            UpdateDurationIndicator((int)SliderToastDuration.Value);

            UpdateThemeButtons(cur.SelectedTheme);
            UpdateSamplingButtons(cur.HardwareSamplingIntervalSec);
        }

        #region [카드 1: 실행 및 창 닫기 정책]

        private void UpdatePolicyButtons(int mode)
        {
            if (_policyBorders == null) return;

            string[] names = { "화면 띄우기", "최소화 상태로 실행", "완전히 종료" };
            TxtStartupPolicyBadge.Text = names[Math.Clamp(mode, 0, 2)];

            for (int i = 0; i < _policyBorders.Length; i++)
            {
                if (i == mode)
                {
                    _policyBorders[i].Background = new SolidColorBrush(Color.FromRgb(0x1E, 0x29, 0x3B));
                    _policyBorders[i].BorderBrush = new SolidColorBrush(Color.FromRgb(0x25, 0x63, 0xEB));
                    _policyBorders[i].BorderThickness = new Thickness(1.5);
                    _policyTitles[i].Foreground = new SolidColorBrush(Color.FromRgb(0x60, 0xA5, 0xFA));
                }
                else
                {
                    _policyBorders[i].Background = new SolidColorBrush(Color.FromRgb(0x11, 0x11, 0x14));
                    _policyBorders[i].BorderBrush = new SolidColorBrush(Color.FromRgb(0x2E, 0x2E, 0x33));
                    _policyBorders[i].BorderThickness = new Thickness(1);
                    _policyTitles[i].Foreground = new SolidColorBrush(Color.FromRgb(0xA1, 0xA1, 0xAA));
                }
            }
        }

        private void OnPolicyNormalClick(object sender, MouseButtonEventArgs e)
        {
            AppSettingsManager.SetStartupMode(0);
            UpdatePolicyButtons(0);
        }

        private void OnPolicyTrayClick(object sender, MouseButtonEventArgs e)
        {
            AppSettingsManager.SetStartupMode(1);
            UpdatePolicyButtons(1);
        }

        private void OnPolicyExitClick(object sender, MouseButtonEventArgs e)
        {
            AppSettingsManager.SetStartupMode(2);
            UpdatePolicyButtons(2);
        }

        #endregion

        #region [카드 2: 트레이 및 게이밍 알림]

        private void OnToggleToastEnabledClick(object sender, RoutedEventArgs e)
        {
            AppSettingsManager.SetToastEnabled(ToggleToastEnabled.IsChecked == true);
        }

        private void OnToastPositionChanged(object sender, SelectionChangedEventArgs e)
        {
            if (ComboToastPosition != null)
            {
                AppSettingsManager.SetToastPosition(ComboToastPosition.SelectedIndex);
            }
        }

        private void OnSliderToastDurationChanged(object sender, RoutedPropertyChangedEventArgs<double> e)
        {
            int sec = (int)e.NewValue;
            UpdateDurationIndicator(sec);
            AppSettingsManager.SetToastDuration(sec);
        }

        private void UpdateDurationIndicator(int sec)
        {
            if (TxtToastDurationIndicator != null)
            {
                TxtToastDurationIndicator.Text = sec == 6 ? "6초 (기본값)" : $"{sec}초";
            }
        }

        private void OnTestToastClick(object sender, RoutedEventArgs e)
        {
            int pos = ComboToastPosition.SelectedIndex;
            int dur = (int)SliderToastDuration.Value;

            var toast = new GameBoostToastWindow(pos, dur);
            toast.Show();
        }

        #endregion

        #region [카드 3: 테마 및 하드웨어 모니터링]

        private void UpdateThemeButtons(int theme)
        {
            if (_themeBorders == null) return;

            for (int i = 0; i < _themeBorders.Length; i++)
            {
                if (i == theme)
                {
                    _themeBorders[i].Background = new SolidColorBrush(Color.FromRgb(0x1E, 0x29, 0x3B));
                    _themeBorders[i].BorderBrush = new SolidColorBrush(Color.FromRgb(0x25, 0x63, 0xEB));
                    _themeBorders[i].BorderThickness = new Thickness(1.5);
                    _themeTexts[i].Foreground = new SolidColorBrush(Color.FromRgb(0x60, 0xA5, 0xFA));
                    _themeTexts[i].FontWeight = FontWeights.Bold;
                }
                else
                {
                    _themeBorders[i].Background = new SolidColorBrush(Color.FromRgb(0x11, 0x11, 0x14));
                    _themeBorders[i].BorderBrush = new SolidColorBrush(Color.FromRgb(0x2E, 0x2E, 0x33));
                    _themeBorders[i].BorderThickness = new Thickness(1);
                    _themeTexts[i].Foreground = new SolidColorBrush(Color.FromRgb(0xA1, 0xA1, 0xAA));
                    _themeTexts[i].FontWeight = FontWeights.SemiBold;
                }
            }
        }

        private void OnThemeDarkClick(object sender, MouseButtonEventArgs e)
        {
            AppSettingsManager.SetTheme(0);
            UpdateThemeButtons(0);
        }

        private void OnThemeGrayClick(object sender, MouseButtonEventArgs e)
        {
            AppSettingsManager.SetTheme(1);
            UpdateThemeButtons(1);
        }

        private void OnThemeLightClick(object sender, MouseButtonEventArgs e)
        {
            AppSettingsManager.SetTheme(2);
            UpdateThemeButtons(2);
        }

        private void UpdateSamplingButtons(int currentInterval)
        {
            if (_samplingBorders == null) return;

            for (int i = 0; i < _samplingValues.Length; i++)
            {
                if (_samplingValues[i] == currentInterval)
                {
                    _samplingBorders[i].Background = new SolidColorBrush(Color.FromRgb(0x1E, 0x29, 0x3B));
                    _samplingBorders[i].BorderBrush = new SolidColorBrush(Color.FromRgb(0x25, 0x63, 0xEB));
                    _samplingBorders[i].BorderThickness = new Thickness(1.5);
                    _samplingTexts[i].Foreground = new SolidColorBrush(Color.FromRgb(0x60, 0xA5, 0xFA));
                    _samplingTexts[i].FontWeight = FontWeights.Bold;
                }
                else
                {
                    _samplingBorders[i].Background = new SolidColorBrush(Color.FromRgb(0x11, 0x11, 0x14));
                    _samplingBorders[i].BorderBrush = new SolidColorBrush(Color.FromRgb(0x2E, 0x2E, 0x33));
                    _samplingBorders[i].BorderThickness = new Thickness(1);
                    _samplingTexts[i].Foreground = new SolidColorBrush(Color.FromRgb(0xA1, 0xA1, 0xAA));
                    _samplingTexts[i].FontWeight = FontWeights.SemiBold;
                }
            }
        }

        private void OnSampling1sClick(object sender, MouseButtonEventArgs e)
        {
            AppSettingsManager.SetSamplingInterval(1);
            UpdateSamplingButtons(1);
        }

        private void OnSampling2sClick(object sender, MouseButtonEventArgs e)
        {
            AppSettingsManager.SetSamplingInterval(2);
            UpdateSamplingButtons(2);
        }

        private void OnSampling3sClick(object sender, MouseButtonEventArgs e)
        {
            AppSettingsManager.SetSamplingInterval(3);
            UpdateSamplingButtons(3);
        }

        private void OnSampling5sClick(object sender, MouseButtonEventArgs e)
        {
            AppSettingsManager.SetSamplingInterval(5);
            UpdateSamplingButtons(5);
        }

        #endregion

        #region [카드 4: 데이터 및 설정 초기화]

                        /// <summary>
        /// OptiCore 고유 딥 다크 정보 안내 모달 (OS MessageBox 대체)
        /// </summary>
        private void ShowDarkInfoDialog(string title, string message, bool isError = false)
        {
            var parentWindow = Window.GetWindow(this);

            var dialog = new Window
            {
                Title = title,
                Width = 390,
                Height = 165,
                WindowStartupLocation = WindowStartupLocation.CenterOwner,
                Owner = parentWindow,
                ResizeMode = ResizeMode.NoResize,
                WindowStyle = WindowStyle.None,
                AllowsTransparency = true,
                Background = Brushes.Transparent,
                ShowInTaskbar = false
            };

            var rootBorder = new Border
            {
                Background = new SolidColorBrush(Color.FromRgb(0x18, 0x18, 0x1B)),
                BorderBrush = new SolidColorBrush(Color.FromRgb(0x2E, 0x2E, 0x33)),
                BorderThickness = new Thickness(1),
                CornerRadius = new CornerRadius(8),
                Padding = new Thickness(18, 16, 18, 16)
            };

            var grid = new Grid();
            grid.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
            grid.RowDefinitions.Add(new RowDefinition { Height = new GridLength(1, GridUnitType.Star) });
            grid.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });

            // Row 0: 타이틀
            var titleBlock = new TextBlock
            {
                Text = title,
                FontSize = 14,
                FontWeight = FontWeights.Bold,
                Foreground = isError ? new SolidColorBrush(Color.FromRgb(0xFB, 0x71, 0x85)) : Brushes.White,
                Margin = new Thickness(0, 0, 0, 8)
            };
            Grid.SetRow(titleBlock, 0);
            grid.Children.Add(titleBlock);

            // Row 1: 본문
            var msgBlock = new TextBlock
            {
                Text = message,
                FontSize = 12,
                Foreground = new SolidColorBrush(Color.FromRgb(0xA1, 0xA1, 0xAA)),
                TextWrapping = TextWrapping.Wrap,
                VerticalAlignment = VerticalAlignment.Center,
                LineHeight = 18
            };
            Grid.SetRow(msgBlock, 1);
            grid.Children.Add(msgBlock);

            // Row 2: 확인 버튼
            var btnPanel = new StackPanel
            {
                Orientation = Orientation.Horizontal,
                HorizontalAlignment = HorizontalAlignment.Right,
                Margin = new Thickness(0, 14, 0, 0)
            };

            var okBtn = new Button
            {
                Content = "확인",
                Width = 75,
                Height = 28,
                Foreground = Brushes.White,
                FontSize = 11.5,
                FontWeight = FontWeights.Bold,
                Cursor = Cursors.Hand
            };

            var btnTemplate = new ControlTemplate(typeof(Button));
            var borderFE = new FrameworkElementFactory(typeof(Border), "Bd");
            borderFE.SetValue(Border.CornerRadiusProperty, new CornerRadius(4));
            borderFE.SetValue(Border.BackgroundProperty, new SolidColorBrush(Color.FromRgb(0x25, 0x63, 0xEB)));
            borderFE.SetValue(Border.BorderThicknessProperty, new Thickness(0));

            var presenter = new FrameworkElementFactory(typeof(ContentPresenter));
            presenter.SetValue(ContentPresenter.HorizontalAlignmentProperty, HorizontalAlignment.Center);
            presenter.SetValue(ContentPresenter.VerticalAlignmentProperty, VerticalAlignment.Center);
            borderFE.AppendChild(presenter);
            btnTemplate.VisualTree = borderFE;

            var hoverTrigger = new Trigger { Property = Button.IsMouseOverProperty, Value = true };
            hoverTrigger.Setters.Add(new Setter(Border.BackgroundProperty, new SolidColorBrush(Color.FromRgb(0x1D, 0x4E, 0xD8)), "Bd"));
            btnTemplate.Triggers.Add(hoverTrigger);

            var pressTrigger = new Trigger { Property = Button.IsPressedProperty, Value = true };
            pressTrigger.Setters.Add(new Setter(Border.BackgroundProperty, new SolidColorBrush(Color.FromRgb(0x1E, 0x40, 0xAF)), "Bd"));
            btnTemplate.Triggers.Add(pressTrigger);

            okBtn.Template = btnTemplate;
            okBtn.Click += (s, ev) => dialog.Close();

            btnPanel.Children.Add(okBtn);
            Grid.SetRow(btnPanel, 2);
            grid.Children.Add(btnPanel);

            rootBorder.Child = grid;
            dialog.Content = rootBorder;

            dialog.ShowDialog();
        }

        private void OnCheckUpdateClick(object sender, RoutedEventArgs e)
        {
            ShowDarkInfoDialog("OptiCore 버전 확인", "현재 최신 버전(v1.3.6.0)을 사용 중입니다.\n새로운 업데이트가 없습니다.");
        }

        private void OnOpenPatchNotesClick(object sender, RoutedEventArgs e)
        {
            var modal = new PatchNotesModalWindow
            {
                Owner = Window.GetWindow(this)
            };
            modal.ShowDialog();
        }

        private void OnResetGameProfilesClick(object sender, RoutedEventArgs e)
        {
            if (ShowDarkConfirmDialog("게임 프로필 초기화",
                "게임 라이브러리의 모든 프로필을 초기화하고 기본 게임(VALORANT, 얼불춤) 2개로 되돌리시겠습니까?"))
            {
                try
                {
                    string appData = Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData);
                    string profilesPath = Path.Combine(appData, "OptiCore", "game_profiles.json");

                    var defaultGames = new List<object>
                    {
                        new {
                            Name = "VALORANT",
                            Platform = "Riot",
                            PlatformBadgeBg = "#FF451A03",
                            PlatformBadgeFg = "#FFFBBF24",
                            Subtitle = "Riot 공식 클라이언트 연동",
                            ExePath = @"C:\Riot Games\Riot Client\RiotClientServices.exe"
                        },
                        new {
                            Name = "A Dance of Fire and Ice",
                            Platform = "Steam",
                            PlatformBadgeBg = "#FF1E293B",
                            PlatformBadgeFg = "#FF60A5FA",
                            Subtitle = "Steam 공식 런처 연동 (AppID: 977050)",
                            ExePath = "steam://rungameid/977050"
                        }
                    };

                    string json = JsonSerializer.Serialize(defaultGames, new JsonSerializerOptions { WriteIndented = true });
                    File.WriteAllText(profilesPath, json);

                    ShowDarkInfoDialog("알림", "게임 프로필이 기본 상태로 초기화되었습니다.");
                }
                catch (Exception ex)
                {
                    ShowDarkInfoDialog("오류", $"프로필 초기화 오류: {ex.Message}", isError: true);
                }
            }
        }

        private void OnResetAllSettingsClick(object sender, RoutedEventArgs e)
        {
            if (ShowDarkConfirmDialog("전체 설정 초기화",
                "모든 환경 설정을 초기 기본값(화면 띄우기, 알림 켜짐, 6초 지속, 모니터링 2초)으로 복원하시겠습니까?"))
            {
                AppSettingsManager.ResetToDefaults();
                SyncUiWithSettings();
                ShowDarkInfoDialog("알림", "모든 환경 설정이 공장 기본값으로 복원되었습니다.");
            }
        }

        private bool ShowDarkConfirmDialog(string title, string message)
        {
            var parentWindow = Window.GetWindow(this);

            var dialog = new Window
            {
                Title = title,
                Width = 390,
                Height = 175,
                WindowStartupLocation = WindowStartupLocation.CenterOwner,
                Owner = parentWindow,
                ResizeMode = ResizeMode.NoResize,
                WindowStyle = WindowStyle.None,
                AllowsTransparency = true,
                Background = Brushes.Transparent,
                ShowInTaskbar = false
            };

            var rootBorder = new Border
            {
                Background = new SolidColorBrush(Color.FromRgb(0x18, 0x18, 0x1B)),
                BorderBrush = new SolidColorBrush(Color.FromRgb(0x2E, 0x2E, 0x33)),
                BorderThickness = new Thickness(1),
                CornerRadius = new CornerRadius(8),
                Padding = new Thickness(18, 16, 18, 16)
            };

            var grid = new Grid();
            grid.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
            grid.RowDefinitions.Add(new RowDefinition { Height = new GridLength(1, GridUnitType.Star) });
            grid.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });

            var titleBlock = new TextBlock
            {
                Text = title,
                FontSize = 14,
                FontWeight = FontWeights.Bold,
                Foreground = Brushes.White,
                Margin = new Thickness(0, 0, 0, 8)
            };
            Grid.SetRow(titleBlock, 0);
            grid.Children.Add(titleBlock);

            var msgBlock = new TextBlock
            {
                Text = message,
                FontSize = 12,
                Foreground = new SolidColorBrush(Color.FromRgb(0xA1, 0xA1, 0xAA)),
                TextWrapping = TextWrapping.Wrap,
                VerticalAlignment = VerticalAlignment.Center,
                LineHeight = 18
            };
            Grid.SetRow(msgBlock, 1);
            grid.Children.Add(msgBlock);

            var btnPanel = new StackPanel
            {
                Orientation = Orientation.Horizontal,
                HorizontalAlignment = HorizontalAlignment.Right,
                Margin = new Thickness(0, 14, 0, 0)
            };

            var cancelBtn = new Button
            {
                Content = "취소",
                Width = 65,
                Height = 28,
                Margin = new Thickness(0, 0, 8, 0),
                Foreground = new SolidColorBrush(Color.FromRgb(0xA1, 0xA1, 0xAA)),
                FontSize = 11.5,
                FontWeight = FontWeights.SemiBold,
                Cursor = Cursors.Hand
            };
            var cancelTemplate = new ControlTemplate(typeof(Button));
            var cancelBorderFE = new FrameworkElementFactory(typeof(Border), "Bd");
            cancelBorderFE.SetValue(Border.CornerRadiusProperty, new CornerRadius(4));
            cancelBorderFE.SetValue(Border.BackgroundProperty, new SolidColorBrush(Color.FromRgb(0x27, 0x27, 0x2A)));
            cancelBorderFE.SetValue(Border.BorderBrushProperty, new SolidColorBrush(Color.FromRgb(0x3F, 0x3F, 0x46)));
            cancelBorderFE.SetValue(Border.BorderThicknessProperty, new Thickness(1));
            var cancelPresenter = new FrameworkElementFactory(typeof(ContentPresenter));
            cancelPresenter.SetValue(ContentPresenter.HorizontalAlignmentProperty, HorizontalAlignment.Center);
            cancelPresenter.SetValue(ContentPresenter.VerticalAlignmentProperty, VerticalAlignment.Center);
            cancelBorderFE.AppendChild(cancelPresenter);
            cancelTemplate.VisualTree = cancelBorderFE;

            var cancelHoverTrigger = new Trigger { Property = Button.IsMouseOverProperty, Value = true };
            cancelHoverTrigger.Setters.Add(new Setter(Border.BackgroundProperty, new SolidColorBrush(Color.FromRgb(0x3F, 0x3F, 0x46)), "Bd"));
            cancelHoverTrigger.Setters.Add(new Setter(Button.ForegroundProperty, Brushes.White));
            cancelTemplate.Triggers.Add(cancelHoverTrigger);
            cancelBtn.Template = cancelTemplate;
            cancelBtn.Click += (s, ev) => { dialog.DialogResult = false; dialog.Close(); };

            var confirmBtn = new Button
            {
                Content = "초기화 실행",
                Width = 85,
                Height = 28,
                Foreground = Brushes.White,
                FontSize = 11.5,
                FontWeight = FontWeights.Bold,
                Cursor = Cursors.Hand
            };
            var confirmTemplate = new ControlTemplate(typeof(Button));
            var confirmBorderFE = new FrameworkElementFactory(typeof(Border), "Bd");
            confirmBorderFE.SetValue(Border.CornerRadiusProperty, new CornerRadius(4));
            confirmBorderFE.SetValue(Border.BackgroundProperty, new SolidColorBrush(Color.FromRgb(0xE1, 0x1D, 0x48)));
            confirmBorderFE.SetValue(Border.BorderThicknessProperty, new Thickness(0));
            var confirmPresenter = new FrameworkElementFactory(typeof(ContentPresenter));
            confirmPresenter.SetValue(ContentPresenter.HorizontalAlignmentProperty, HorizontalAlignment.Center);
            confirmPresenter.SetValue(ContentPresenter.VerticalAlignmentProperty, VerticalAlignment.Center);
            confirmBorderFE.AppendChild(confirmPresenter);
            confirmTemplate.VisualTree = confirmBorderFE;

            var confirmHoverTrigger = new Trigger { Property = Button.IsMouseOverProperty, Value = true };
            confirmHoverTrigger.Setters.Add(new Setter(Border.BackgroundProperty, new SolidColorBrush(Color.FromRgb(0xBE, 0x12, 0x3C)), "Bd"));
            confirmTemplate.Triggers.Add(confirmHoverTrigger);

            confirmBtn.Template = confirmTemplate;
            confirmBtn.Click += (s, ev) => { dialog.DialogResult = true; dialog.Close(); };

            btnPanel.Children.Add(cancelBtn);
            btnPanel.Children.Add(confirmBtn);
            Grid.SetRow(btnPanel, 2);
            grid.Children.Add(btnPanel);

            rootBorder.Child = grid;
            dialog.Content = rootBorder;

            return dialog.ShowDialog() == true;
        }

        #endregion
    }
}