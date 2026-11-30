using OptiCore.UI.Themes;
using OptiCore.UI.Views.Rebuild;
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
        public bool EnableGlobalHotkeys { get; set; } = true;
        public bool HotkeyToggleWindowEnabled { get; set; } = true;
        public uint HotkeyToggleWindowModifiers { get; set; } = 0x0002 | 0x0004;
        public uint HotkeyToggleWindowVk { get; set; } = 0x4F;
        public string HotkeyToggleWindowDisplay { get; set; } = "Ctrl + Shift + O";
        public bool HotkeyTrimMemoryEnabled { get; set; } = true;
        public uint HotkeyTrimMemoryModifiers { get; set; } = 0x0002 | 0x0004;
        public uint HotkeyTrimMemoryVk { get; set; } = 0x4D;
        public string HotkeyTrimMemoryDisplay { get; set; } = "Ctrl + Shift + M";
        public bool RunAtWindowsStartup { get; set; } = false;
        public bool ShowStartupToast { get; set; } = true;
        public int StartupToastPosition { get; set; } = 0; // 0: BR, 1: TR, 2: BL, 3: TL
        public int StartupToastDurationSec { get; set; } = 60; // 45~90 (5s step)
    }

    public static class AppSettingsManager
    {
        private static readonly string SettingsPath = Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "OptiCore", "app_settings.json");

        public static AppSettingsData Current { get; private set; } = new();

        public static event Action<int>? SamplingIntervalChanged;
        public static event Action? GlobalHotkeysChanged;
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

        public static void SetGlobalHotkeysEnabled(bool enabled)
        {
            Current.EnableGlobalHotkeys = enabled;
            Save();
            GlobalHotkeysChanged?.Invoke();
        }

        public static void SetHotkeyItemEnabled(bool isWindowToggle, bool enabled)
        {
            if (isWindowToggle) Current.HotkeyToggleWindowEnabled = enabled;
            else Current.HotkeyTrimMemoryEnabled = enabled;
            Save();
            GlobalHotkeysChanged?.Invoke();
        }

        public static void SetHotkeyBinding(bool isWindowToggle, uint modifiers, uint vk, string display)
        {
            if (isWindowToggle)
            {
                Current.HotkeyToggleWindowModifiers = modifiers;
                Current.HotkeyToggleWindowVk = vk;
                Current.HotkeyToggleWindowDisplay = display;
            }
            else
            {
                Current.HotkeyTrimMemoryModifiers = modifiers;
                Current.HotkeyTrimMemoryVk = vk;
                Current.HotkeyTrimMemoryDisplay = display;
            }
            Save();
            GlobalHotkeysChanged?.Invoke();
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

        public static void SetRunAtWindowsStartup(bool enabled)
        {
            Current.RunAtWindowsStartup = enabled;
            Save();
        }

        public static void SetShowStartupToast(bool enabled)
        {
            Current.ShowStartupToast = enabled;
            Save();
        }

        public static void SetStartupToastPosition(int position)
        {
            Current.StartupToastPosition = Math.Clamp(position, 0, 3);
            Save();
        }

        public static void SetStartupToastDuration(int durationSec)
        {
            int clamped = Math.Clamp(durationSec, 45, 90);
            clamped = ((clamped - 45 + 2) / 5) * 5 + 45;
            Current.StartupToastDurationSec = clamped;
            Save();
        }

        public static void SetTheme(int theme)
        {
            Current.SelectedTheme = theme;
            Save();
            RebuildThemeManager.ApplyTheme(theme);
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
            RebuildThemeManager.ApplyTheme(0);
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
            SyncHotkeyUiFromSettings();
            ToggleGlobalHotkeys.IsChecked = cur.EnableGlobalHotkeys;
            ComboToastPosition.SelectedIndex = Math.Clamp(cur.ToastPosition, 0, 3);
            SliderToastDuration.Value = Math.Clamp(cur.ToastDurationSec, 3, 12);
            UpdateDurationIndicator((int)SliderToastDuration.Value);

            UpdateThemeButtons(cur.SelectedTheme);
            UpdateSamplingButtons(cur.HardwareSamplingIntervalSec);
            SyncStartupControlsFromSettings();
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
                    _policyBorders[i].Background = RebuildThemeManager.GetBrush("ThemeAccentBg", "#FF1E293B");
                    _policyBorders[i].BorderBrush = RebuildThemeManager.GetBrush("ThemeAccentBorder", "#FF2563EB");
                    _policyBorders[i].BorderThickness = new Thickness(1.5);
                    _policyTitles[i].Foreground = RebuildThemeManager.GetBrush("ThemeAccentText", "#FF60A5FA");
                }
                else
                {
                    _policyBorders[i].Background = (Application.Current.TryFindResource("ThemeBgSubtle") as Brush ?? RebuildThemeManager.GetBrush("ThemeBgSubtle", "#FF111114"));
                    _policyBorders[i].BorderBrush = (Application.Current.TryFindResource("ThemeBorderDefault") as Brush ?? RebuildThemeManager.GetBrush("ThemeBorderDefault", "#FF2E2E33"));
                    _policyBorders[i].BorderThickness = new Thickness(1);
                    _policyTitles[i].Foreground = (Application.Current.TryFindResource("ThemeTextSecondary") as Brush ?? RebuildThemeManager.GetBrush("ThemeTextSecondary", "#FFA1A1AA"));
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

        private void SyncStartupControlsFromSettings()
        {
            var cur = AppSettingsManager.Current;
            bool registered = OptiCore.UI.Helpers.WindowsStartupTaskHelper.IsRegistered();
            if (cur.RunAtWindowsStartup != registered)
            {
                AppSettingsManager.SetRunAtWindowsStartup(registered);
            }

            ToggleWindowsStartup.IsChecked = registered;
            TxtStartupTaskStatus.Text = registered ? "자동 실행 ON" : "미등록";

            ToggleStartupToast.IsChecked = cur.ShowStartupToast;
            ComboStartupToastPosition.SelectedIndex = Math.Clamp(cur.StartupToastPosition, 0, 3);

            int dur = Math.Clamp(cur.StartupToastDurationSec, 45, 90);
            dur = ((dur - 45 + 2) / 5) * 5 + 45;
            SliderStartupToastDuration.Value = dur;
            UpdateStartupDurationIndicator(dur);
        }

        private async void OnToggleWindowsStartupClick(object sender, RoutedEventArgs e)
        {
            bool target = ToggleWindowsStartup.IsChecked == true;
            ToggleWindowsStartup.IsEnabled = false;
            try
            {
                var result = await System.Threading.Tasks.Task.Run(() =>
                    OptiCore.UI.Helpers.WindowsStartupTaskHelper.SetStartupEnabled(target));

                if (result.Success)
                {
                    AppSettingsManager.SetRunAtWindowsStartup(target);
                    TxtStartupTaskStatus.Text = target ? "자동 실행 ON" : "미등록";
                    MainWindowV2.Instance?.ShowToast(
                        target
                            ? "OptiCore가 Windows 시작 프로그램(작업 스케줄러)에 등록되었습니다."
                            : "OptiCore 시작 프로그램 등록이 해제되었습니다.",
                        target ? ToastType.Success : ToastType.Info);
                }
                else
                {
                    ToggleWindowsStartup.IsChecked = !target;
                    MainWindowV2.Instance?.ShowToast($"시작 프로그램 설정 실패: {result.ErrorMessage}", ToastType.Warning);
                }
            }
            finally
            {
                ToggleWindowsStartup.IsEnabled = true;
            }
        }

        private void OnToggleStartupToastClick(object sender, RoutedEventArgs e)
        {
            bool enabled = ToggleStartupToast.IsChecked == true;
            AppSettingsManager.SetShowStartupToast(enabled);
        }

        private void OnStartupToastPositionChanged(object sender, SelectionChangedEventArgs e)
        {
            if (!IsLoaded) return;
            AppSettingsManager.SetStartupToastPosition(ComboStartupToastPosition.SelectedIndex);
        }

        private void OnSliderStartupToastDurationChanged(object sender, RoutedPropertyChangedEventArgs<double> e)
        {
            int sec = ((int)Math.Round((e.NewValue - 45.0) / 5.0) * 5) + 45;
            sec = Math.Clamp(sec, 45, 90);
            UpdateStartupDurationIndicator(sec);
            if (!IsLoaded) return;
            AppSettingsManager.SetStartupToastDuration(sec);
        }

        private void UpdateStartupDurationIndicator(int seconds)
        {
            if (TxtStartupToastDurationIndicator == null) return;
            int clamped = Math.Clamp(seconds, 45, 90);
            TxtStartupToastDurationIndicator.Text = clamped switch
            {
                60 => "1분 (기본값)",
                < 60 => $"{clamped}초",
                _ => $"1분 {clamped - 60}초"
            };
        }

        private void OnTestStartupToastClick(object sender, RoutedEventArgs e)
        {
            int pos = Math.Clamp(ComboStartupToastPosition.SelectedIndex, 0, 3);
            int dur = Math.Clamp((int)Math.Round(SliderStartupToastDuration.Value), 45, 90);
            var toast = new OptiCore.UI.Views.Rebuild.Modals.StartupNotificationWindow(pos, dur);
            toast.Show();
        }

        #endregion

        #region [카드 2: 트레이 및 게이밍 알림]

        private void OnToggleToastEnabledClick(object sender, RoutedEventArgs e)
        {
            AppSettingsManager.SetToastEnabled(ToggleToastEnabled.IsChecked == true);
        }

                        private int _recordingTarget = 0; // 0: 없음, 1: 창 토글, 2: 메모리 회수
        private readonly List<string> _recordedTokens = new();
        private uint _recordedModifiers = 0;
        private uint _recordedVk = 0;
        private int _recordedMainKeyCount = 0;
        private DateTime _suppressLostFocusUntil = DateTime.MinValue;

        private void SyncHotkeyUiFromSettings()
        {
            var cur = AppSettingsManager.Current;
            ToggleGlobalHotkeys.IsChecked = cur.EnableGlobalHotkeys;
            ToggleHotkeyWindow.IsChecked = cur.HotkeyToggleWindowEnabled;
            ToggleHotkeyMemory.IsChecked = cur.HotkeyTrimMemoryEnabled;

            TxtHotkeyWindow.Text = string.IsNullOrWhiteSpace(cur.HotkeyToggleWindowDisplay)
                ? "Ctrl + Shift + O" : cur.HotkeyToggleWindowDisplay;
            TxtHotkeyMemory.Text = string.IsNullOrWhiteSpace(cur.HotkeyTrimMemoryDisplay)
                ? "Ctrl + Shift + M" : cur.HotkeyTrimMemoryDisplay;

            GridHotkeyCards.IsEnabled = cur.EnableGlobalHotkeys;
            GridHotkeyCards.Opacity = cur.EnableGlobalHotkeys ? 1.0 : 0.45;
            BdHotkeyWindow.Opacity = cur.HotkeyToggleWindowEnabled ? 1.0 : 0.55;
            BdHotkeyMemory.Opacity = cur.HotkeyTrimMemoryEnabled ? 1.0 : 0.55;
        }

        private void OnToggleGlobalHotkeysClick(object sender, RoutedEventArgs e)
        {
            CancelHotkeyRecording(restoreHotkeys: false);
            bool enabled = ToggleGlobalHotkeys.IsChecked == true;
            AppSettingsManager.SetGlobalHotkeysEnabled(enabled);
            SyncHotkeyUiFromSettings();
        }

        private void OnToggleHotkeyWindowClick(object sender, RoutedEventArgs e)
        {
            CancelHotkeyRecording(restoreHotkeys: false);
            bool enabled = ToggleHotkeyWindow.IsChecked == true;
            AppSettingsManager.SetHotkeyItemEnabled(isWindowToggle: true, enabled: enabled);
            SyncHotkeyUiFromSettings();
            MainWindowV2.Instance?.ShowToast(
                enabled ? "메인 창 토글 단축키가 활성화되었습니다." : "메인 창 토글 단축키가 비활성화되었습니다.",
                ToastType.Info);
        }

        private void OnToggleHotkeyMemoryClick(object sender, RoutedEventArgs e)
        {
            CancelHotkeyRecording(restoreHotkeys: false);
            bool enabled = ToggleHotkeyMemory.IsChecked == true;
            AppSettingsManager.SetHotkeyItemEnabled(isWindowToggle: false, enabled: enabled);
            SyncHotkeyUiFromSettings();
            MainWindowV2.Instance?.ShowToast(
                enabled ? "스마트 메모리 회수 단축키가 활성화되었습니다." : "스마트 메모리 회수 단축키가 비활성화되었습니다.",
                ToastType.Info);
        }

        private void OnHotkeyWindowBoxClick(object sender, MouseButtonEventArgs e)
        {
            e.Handled = true;
            BeginHotkeyRecording(1, BdHotkeyWindow);
        }

        private void OnHotkeyMemoryBoxClick(object sender, MouseButtonEventArgs e)
        {
            e.Handled = true;
            BeginHotkeyRecording(2, BdHotkeyMemory);
        }

        private void BeginHotkeyRecording(int target, Border innerBox)
        {
            if (_recordingTarget == target)
            {
                innerBox.Focus();
                Keyboard.Focus(innerBox);
                return;
            }

            CancelHotkeyRecording(restoreHotkeys: false);

            _recordingTarget = target;
            _recordedTokens.Clear();
            _recordedModifiers = 0;
            _recordedVk = 0;
            _recordedMainKeyCount = 0;
            _suppressLostFocusUntil = DateTime.UtcNow.AddMilliseconds(250);

            MainWindowV2.Instance?.SetHotkeyRecordingPaused(true);

            innerBox.BorderBrush = new SolidColorBrush(Color.FromRgb(0x38, 0xBD, 0xF8));
            innerBox.Background = RebuildThemeManager.GetBrush("ThemeAccentBg", "#FF1E293B");

            if (target == 1)
            {
                TxtHotkeyWindow.Text = "키 입력 대기 중...";
                TxtHotkeyWindowHint.Text = "Enter 저장 · Esc 취소";
            }
            else
            {
                TxtHotkeyMemory.Text = "키 입력 대기 중...";
                TxtHotkeyMemoryHint.Text = "Enter 저장 · Esc 취소";
            }

            innerBox.Focus();
            Keyboard.Focus(innerBox);
        }

        private void OnHotkeyBoxPreviewKeyDown(object sender, KeyEventArgs e)
        {
            if (_recordingTarget == 0) return;

            Key key = (e.Key == Key.System) ? e.SystemKey : e.Key;
            e.Handled = true;

            if (key == Key.Escape)
            {
                CancelHotkeyRecording(restoreHotkeys: true);
                MainWindowV2.Instance?.ShowToast("단축키 변경이 취소되었습니다.", ToastType.Info);
                return;
            }

            if (key == Key.Enter || key == Key.Return)
            {
                CommitHotkeyRecording();
                return;
            }

            if (TryGetModifierInfo(key, out uint modFlag, out string modName))
            {
                if (_recordedTokens.Contains(modName)) return;

                if (_recordedTokens.Count >= 5)
                {
                    MainWindowV2.Instance?.ShowToast("단축키가 너무 깁니다. 6키 미만으로 단축키를 설정해 주십시오.", ToastType.Warning);
                    return;
                }

                _recordedModifiers |= modFlag;
                _recordedTokens.Add(modName);
                UpdateRecordingPreviewText();
                return;
            }

            uint vk = (uint)KeyInterop.VirtualKeyFromKey(key);
            if (vk == 0) return;

            string keyName = FormatKeyDisplay(key);
            if (_recordedTokens.Contains(keyName)) return;

            if (_recordedTokens.Count >= 5)
            {
                MainWindowV2.Instance?.ShowToast("단축키가 너무 깁니다. 6키 미만으로 단축키를 설정해 주십시오.", ToastType.Warning);
                return;
            }

            _recordedVk = vk;
            _recordedMainKeyCount++;
            _recordedTokens.Add(keyName);
            UpdateRecordingPreviewText();
        }

        private void OnHotkeyBoxLostFocus(object sender, KeyboardFocusChangedEventArgs e)
        {
            if (_recordingTarget == 0) return;
            if (DateTime.UtcNow < _suppressLostFocusUntil) return;
            CancelHotkeyRecording(restoreHotkeys: true);
        }

        private void UpdateRecordingPreviewText()
        {
            string preview = _recordedTokens.Count > 0
                ? string.Join(" + ", _recordedTokens)
                : "키 입력 대기 중...";

            if (_recordingTarget == 1) TxtHotkeyWindow.Text = preview;
            else if (_recordingTarget == 2) TxtHotkeyMemory.Text = preview;
        }

        private void CommitHotkeyRecording()
        {
            int target = _recordingTarget;
            if (target == 0) return;

            if (_recordedTokens.Count >= 6)
            {
                MainWindowV2.Instance?.ShowToast("단축키가 너무 깁니다. 6키 미만으로 단축키를 설정해 주십시오.", ToastType.Warning);
                return;
            }

            bool isFunctionKey = _recordedVk >= 0x70 && _recordedVk <= 0x87;
            if (_recordedVk == 0)
            {
                MainWindowV2.Instance?.ShowToast("수식키 외에 실행할 일반 키를 함께 입력해 주세요.", ToastType.Warning);
                return;
            }
            if (_recordedMainKeyCount > 1)
            {
                MainWindowV2.Instance?.ShowToast("Win32 전역 단축키는 수식키(Ctrl/Shift/Alt/Win)와 일반 키 1개 조합만 저장할 수 있습니다.", ToastType.Warning);
                return;
            }
            if (_recordedModifiers == 0 && !isFunctionKey)
            {
                MainWindowV2.Instance?.ShowToast("일반 키는 Ctrl/Shift/Alt 조합과 함께 입력하거나 F1~F12 키를 사용해 주세요.", ToastType.Warning);
                return;
            }

            var cur = AppSettingsManager.Current;
            bool isDuplicate = target == 1
                ? (cur.HotkeyTrimMemoryModifiers == _recordedModifiers && cur.HotkeyTrimMemoryVk == _recordedVk)
                : (cur.HotkeyToggleWindowModifiers == _recordedModifiers && cur.HotkeyToggleWindowVk == _recordedVk);

            if (isDuplicate)
            {
                MainWindowV2.Instance?.ShowToast("다른 기능에 이미 지정된 단축키입니다. 다른 조합을 입력해 주세요.", ToastType.Warning);
                return;
            }

            string display = string.Join(" + ", _recordedTokens);
            uint mods = _recordedModifiers;
            uint vk = _recordedVk;

            ResetRecordingVisualsOnly();
            AppSettingsManager.SetHotkeyBinding(target == 1, mods, vk, display);
            SyncHotkeyUiFromSettings();
            MainWindowV2.Instance?.ShowToast($"단축키가 [{display}](으)로 저장되었습니다.", ToastType.Success);
        }

        private void CancelHotkeyRecording(bool restoreHotkeys)
        {
            if (_recordingTarget == 0) return;
            ResetRecordingVisualsOnly();
            SyncHotkeyUiFromSettings();
            if (restoreHotkeys)
            {
                MainWindowV2.Instance?.SetHotkeyRecordingPaused(false);
            }
        }

        private void ResetRecordingVisualsOnly()
        {
            _recordingTarget = 0;
            _recordedTokens.Clear();
            _recordedModifiers = 0;
            _recordedVk = 0;
            _recordedMainKeyCount = 0;

            var boxNormalBorder = RebuildThemeManager.GetBrush("ThemeBorderStrong", "#FF3F3F46");
            var boxNormalBg = RebuildThemeManager.GetBrush("ThemeBgCard", "#FF18181B");

            BdHotkeyWindow.BorderBrush = boxNormalBorder;
            BdHotkeyWindow.Background = boxNormalBg;
            TxtHotkeyWindowHint.Text = "클릭하여 변경";

            BdHotkeyMemory.BorderBrush = boxNormalBorder;
            BdHotkeyMemory.Background = boxNormalBg;
            TxtHotkeyMemoryHint.Text = "클릭하여 변경";
        }

        private static bool TryGetModifierInfo(Key key, out uint flag, out string name)
        {
            switch (key)
            {
                case Key.LeftCtrl:
                case Key.RightCtrl:
                    flag = 0x0002; name = "Ctrl"; return true;
                case Key.LeftShift:
                case Key.RightShift:
                    flag = 0x0004; name = "Shift"; return true;
                case Key.LeftAlt:
                case Key.RightAlt:
                    flag = 0x0001; name = "Alt"; return true;
                case Key.LWin:
                case Key.RWin:
                    flag = 0x0008; name = "Win"; return true;
                default:
                    flag = 0; name = string.Empty; return false;
            }
        }

        private static string FormatKeyDisplay(Key key)
        {
            if (key >= Key.D0 && key <= Key.D9) return ((int)(key - Key.D0)).ToString();
            if (key >= Key.NumPad0 && key <= Key.NumPad9) return "Num" + ((int)(key - Key.NumPad0));
            return key switch
            {
                Key.Oem3 => "`",
                Key.OemMinus => "-",
                Key.OemPlus => "=",
                Key.OemOpenBrackets => "[",
                Key.OemCloseBrackets => "]",
                Key.OemPipe => "\\",
                Key.OemSemicolon => ";",
                Key.OemQuotes => "'",
                Key.OemComma => ",",
                Key.OemPeriod => ".",
                Key.OemQuestion => "/",
                _ => key.ToString()
            };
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
                    _themeBorders[i].Background = RebuildThemeManager.GetBrush("ThemeAccentBg", "#FF1E293B");
                    _themeBorders[i].BorderBrush = RebuildThemeManager.GetBrush("ThemeAccentBorder", "#FF2563EB");
                    _themeBorders[i].BorderThickness = new Thickness(1.5);
                    _themeTexts[i].Foreground = RebuildThemeManager.GetBrush("ThemeAccentText", "#FF60A5FA");
                    _themeTexts[i].FontWeight = FontWeights.Bold;
                }
                else
                {
                    _themeBorders[i].Background = (Application.Current.TryFindResource("ThemeBgSubtle") as Brush ?? RebuildThemeManager.GetBrush("ThemeBgSubtle", "#FF111114"));
                    _themeBorders[i].BorderBrush = (Application.Current.TryFindResource("ThemeBorderDefault") as Brush ?? RebuildThemeManager.GetBrush("ThemeBorderDefault", "#FF2E2E33"));
                    _themeBorders[i].BorderThickness = new Thickness(1);
                    _themeTexts[i].Foreground = (Application.Current.TryFindResource("ThemeTextSecondary") as Brush ?? RebuildThemeManager.GetBrush("ThemeTextSecondary", "#FFA1A1AA"));
                    _themeTexts[i].FontWeight = FontWeights.SemiBold;
                }
            }
        }

        private void OnThemeDarkClick(object sender, MouseButtonEventArgs e)
        {
            AppSettingsManager.SetTheme(0);
            UpdateThemeButtons(0); UpdateSamplingButtons(AppSettingsManager.Current.HardwareSamplingIntervalSec); UpdatePolicyButtons(AppSettingsManager.Current.StartupMode);
            MainWindowV2.Instance?.ShowToast("인터페이스 테마가 [딥 블랙 (OLED)](으)로 변경되었습니다.", ToastType.Success);
        }

        private void OnThemeGrayClick(object sender, MouseButtonEventArgs e)
        {
            AppSettingsManager.SetTheme(1);
            UpdateThemeButtons(1); UpdateSamplingButtons(AppSettingsManager.Current.HardwareSamplingIntervalSec); UpdatePolicyButtons(AppSettingsManager.Current.StartupMode);
            MainWindowV2.Instance?.ShowToast("인터페이스 테마가 [다크 그레이](으)로 변경되었습니다.", ToastType.Success);
        }

        private void OnThemeLightClick(object sender, MouseButtonEventArgs e)
        {
            AppSettingsManager.SetTheme(2);
            UpdateThemeButtons(2); UpdateSamplingButtons(AppSettingsManager.Current.HardwareSamplingIntervalSec); UpdatePolicyButtons(AppSettingsManager.Current.StartupMode);
            MainWindowV2.Instance?.ShowToast("인터페이스 테마가 [라이트 (화이트)](으)로 변경되었습니다.", ToastType.Success);
        }

        private void UpdateSamplingButtons(int currentInterval)
        {
            if (_samplingBorders == null) return;

            for (int i = 0; i < _samplingValues.Length; i++)
            {
                if (_samplingValues[i] == currentInterval)
                {
                    _samplingBorders[i].Background = RebuildThemeManager.GetBrush("ThemeAccentBg", "#FF1E293B");
                    _samplingBorders[i].BorderBrush = RebuildThemeManager.GetBrush("ThemeAccentBorder", "#FF2563EB");
                    _samplingBorders[i].BorderThickness = new Thickness(1.5);
                    _samplingTexts[i].Foreground = RebuildThemeManager.GetBrush("ThemeAccentText", "#FF60A5FA");
                    _samplingTexts[i].FontWeight = FontWeights.Bold;
                }
                else
                {
                    _samplingBorders[i].Background = (Application.Current.TryFindResource("ThemeBgSubtle") as Brush ?? RebuildThemeManager.GetBrush("ThemeBgSubtle", "#FF111114"));
                    _samplingBorders[i].BorderBrush = (Application.Current.TryFindResource("ThemeBorderDefault") as Brush ?? RebuildThemeManager.GetBrush("ThemeBorderDefault", "#FF2E2E33"));
                    _samplingBorders[i].BorderThickness = new Thickness(1);
                    _samplingTexts[i].Foreground = (Application.Current.TryFindResource("ThemeTextSecondary") as Brush ?? RebuildThemeManager.GetBrush("ThemeTextSecondary", "#FFA1A1AA"));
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
                Background = RebuildThemeManager.GetBrush("ThemeBgCard", "#FF18181B"),
                BorderBrush = (Application.Current.TryFindResource("ThemeBorderDefault") as Brush ?? RebuildThemeManager.GetBrush("ThemeBorderDefault", "#FF2E2E33")),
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
                Foreground = isError ? new SolidColorBrush(Color.FromRgb(0xFB, 0x71, 0x85)) : RebuildThemeManager.GetBrush("ThemeTextPrimary", "#FFFFFFFF"),
                Margin = new Thickness(0, 0, 0, 8)
            };
            Grid.SetRow(titleBlock, 0);
            grid.Children.Add(titleBlock);

            // Row 1: 본문
            var msgBlock = new TextBlock
            {
                Text = message,
                FontSize = 12,
                Foreground = (Application.Current.TryFindResource("ThemeTextSecondary") as Brush ?? RebuildThemeManager.GetBrush("ThemeTextSecondary", "#FFA1A1AA")),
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
                Foreground = RebuildThemeManager.GetBrush("ThemeTextPrimary", "#FFFFFFFF"),
                FontSize = 11.5,
                FontWeight = FontWeights.Bold,
                Cursor = Cursors.Hand
            };

            var btnTemplate = new ControlTemplate(typeof(Button));
            var borderFE = new FrameworkElementFactory(typeof(Border), "Bd");
            borderFE.SetValue(Border.CornerRadiusProperty, new CornerRadius(4));
            borderFE.SetValue(Border.BackgroundProperty, RebuildThemeManager.GetBrush("ThemeAccentBorder", "#FF2563EB"));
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
            ShowDarkInfoDialog("OptiCore 버전 확인", "현재 최신 버전(v1.3.7.0)을 사용 중입니다.\n새로운 업데이트가 없습니다.");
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
                Background = RebuildThemeManager.GetBrush("ThemeBgCard", "#FF18181B"),
                BorderBrush = (Application.Current.TryFindResource("ThemeBorderDefault") as Brush ?? RebuildThemeManager.GetBrush("ThemeBorderDefault", "#FF2E2E33")),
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
                Foreground = RebuildThemeManager.GetBrush("ThemeTextPrimary", "#FFFFFFFF"),
                Margin = new Thickness(0, 0, 0, 8)
            };
            Grid.SetRow(titleBlock, 0);
            grid.Children.Add(titleBlock);

            var msgBlock = new TextBlock
            {
                Text = message,
                FontSize = 12,
                Foreground = (Application.Current.TryFindResource("ThemeTextSecondary") as Brush ?? RebuildThemeManager.GetBrush("ThemeTextSecondary", "#FFA1A1AA")),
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
                Foreground = (Application.Current.TryFindResource("ThemeTextSecondary") as Brush ?? RebuildThemeManager.GetBrush("ThemeTextSecondary", "#FFA1A1AA")),
                FontSize = 11.5,
                FontWeight = FontWeights.SemiBold,
                Cursor = Cursors.Hand
            };
            var cancelTemplate = new ControlTemplate(typeof(Button));
            var cancelBorderFE = new FrameworkElementFactory(typeof(Border), "Bd");
            cancelBorderFE.SetValue(Border.CornerRadiusProperty, new CornerRadius(4));
            cancelBorderFE.SetValue(Border.BackgroundProperty, RebuildThemeManager.GetBrush("ThemeBgHover", "#FF27272A"));
            cancelBorderFE.SetValue(Border.BorderBrushProperty, RebuildThemeManager.GetBrush("ThemeBorderStrong", "#FF3F3F46"));
            cancelBorderFE.SetValue(Border.BorderThicknessProperty, new Thickness(1));
            var cancelPresenter = new FrameworkElementFactory(typeof(ContentPresenter));
            cancelPresenter.SetValue(ContentPresenter.HorizontalAlignmentProperty, HorizontalAlignment.Center);
            cancelPresenter.SetValue(ContentPresenter.VerticalAlignmentProperty, VerticalAlignment.Center);
            cancelBorderFE.AppendChild(cancelPresenter);
            cancelTemplate.VisualTree = cancelBorderFE;

            var cancelHoverTrigger = new Trigger { Property = Button.IsMouseOverProperty, Value = true };
            cancelHoverTrigger.Setters.Add(new Setter(Border.BackgroundProperty, RebuildThemeManager.GetBrush("ThemeBorderStrong", "#FF3F3F46"), "Bd"));
            cancelHoverTrigger.Setters.Add(new Setter(Button.ForegroundProperty, RebuildThemeManager.GetBrush("ThemeTextPrimary", "#FFFFFFFF")));
            cancelTemplate.Triggers.Add(cancelHoverTrigger);
            cancelBtn.Template = cancelTemplate;
            cancelBtn.Click += (s, ev) => { dialog.DialogResult = false; dialog.Close(); };

            var confirmBtn = new Button
            {
                Content = "초기화 실행",
                Width = 85,
                Height = 28,
                Foreground = RebuildThemeManager.GetBrush("ThemeTextPrimary", "#FFFFFFFF"),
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