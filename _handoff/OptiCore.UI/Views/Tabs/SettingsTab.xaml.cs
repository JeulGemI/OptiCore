using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using OptiCore.Models.Constants;
using OptiCore.Models.Enums;
using OptiCore.Services.Themes;

using OptiCore.UI.Views.Dialogs;
namespace OptiCore.UI.Views.Tabs;

/// <summary>
/// ⚙️ 설정 탭.
/// </summary>
/// <remarks>
/// [긴급 픽스] 이전 파일의 <c>NormalizeThemeLabel</c> 헬퍼 삽입 과정에서
/// 클래스 닫는 중괄호가 손상되어 CS1022가 발생했다.
/// 이 파일은 전체를 클린 상태로 재작성한 버전이다.
/// </remarks>
public partial class SettingsTab : UserControl
{
    private MainWindow? _mainWindow;
    private bool _suppressEvents;

    public SettingsTab()
    {
        InitializeComponent();
        Loaded += OnLoaded;
        Unloaded += OnUnloaded;
    }

    /// <summary>테마 ComboBox 표시용 래퍼.</summary>
    public sealed class ThemeComboItem
    {
        public string Key { get; init; } = string.Empty;
        public string Label { get; init; } = string.Empty;
        public Brush PreviewBrush { get; init; } = Brushes.Transparent;
        public Brush PreviewBorderBrush { get; init; } = Brushes.Gray;
    }

    private void OnLoaded(object sender, RoutedEventArgs e)
    {
        if (Window.GetWindow(this) is not MainWindow mw) return;
        _mainWindow = mw;

        _suppressEvents = true;
        try
        {
            // 테마 ComboBox — ThemeComboItem 래퍼로 채움
            ThemeCombo.Items.Clear();
            int themeIdx = 0;
            int i = 0;
            foreach (var theme in mw.ThemeService.Themes)
            {
                var item = new ThemeComboItem
                {
                    Key = theme.Key,
                    Label = StripSymbols(theme.Label),
                    PreviewBrush = ParseHexBrush(theme.Colors, "accent"),
                    PreviewBorderBrush = ParseHexBrush(theme.Colors, "border_strong"),
                };
                ThemeCombo.Items.Add(item);
                if (theme.Key == mw.ThemeService.CurrentKey) themeIdx = i;
                i++;
            }
            ThemeCombo.SelectedIndex = themeIdx;

            // 닫기 동작
            CloseActionCombo.Items.Clear();
            int closeIdx = 0;
            for (int j = 0; j < CloseActionHelpers.All.Count; j++)
            {
                var action = CloseActionHelpers.All[j];
                CloseActionCombo.Items.Add(CloseActionHelpers.Label(action));
                if (action == mw.Settings.CloseButtonAction) closeIdx = j;
            }
            CloseActionCombo.SelectedIndex = closeIdx;
            RefreshCloseActionStatus();

            // 자동 플러시
            AutoFlushToggle.IsChecked = mw.Settings.DeepClean.StandbyAutoFlushEnabled;
            AutoFlushThresholdBox.Text = mw.Settings.DeepClean.StandbyAutoFlushRamThresholdPct.ToString();

            // 글로벌 단축키
            var hk = mw.Settings.GlobalHotkey;
            HotkeyEnabledToggle.IsChecked = hk.Enabled;
            HotkeyCtrlCheck.IsChecked = hk.Modifiers.Contains("ctrl");
            HotkeyAltCheck.IsChecked = hk.Modifiers.Contains("alt");
            HotkeyShiftCheck.IsChecked = hk.Modifiers.Contains("shift");
            HotkeyWinCheck.IsChecked = hk.Modifiers.Contains("win");
            HotkeyKeyBox.Text = string.IsNullOrEmpty(hk.Key) ? "O" : hk.Key.Substring(0, 1).ToUpperInvariant();
            HotkeyActionCombo.SelectedIndex = hk.Action == "deep_clean" ? 1 : 0;

            // 프로그램 정보
            AppVersionText.Text = GlobalConstants.AppName + " v" + GlobalConstants.AppVersion;

            // 사운드 초기 상태 반영 (이벤트 오발동 방지)
            _suppressSoundEvents = true;
            try
            {
                SoundMuteToggle.IsChecked = !mw.Settings.SoundMuted;
                SoundVolumeSlider.Value = Math.Clamp(mw.Settings.SoundMasterVolume * 100.0, 0, 100);
                SoundVolumeLabel.Text = ((int)SoundVolumeSlider.Value) + "%";
            }
            finally
            {
                _suppressSoundEvents = false;
            }
            AutoCheckUpdateCheck.IsChecked = mw.Settings.AutoCheckUpdate;

            // v3.0.0: 알림 팝업 초기 상태
            _suppressToastEvents = true;
            try
            {
                ToastEnabledToggle.IsChecked = mw.Settings.EnableNotificationToast;
                ToastDurationSlider.Value = Math.Clamp(mw.Settings.ToastDurationSeconds, 2, 10);
                ToastDurationLabel.Text = ((int)ToastDurationSlider.Value) + "초";
                ToastPositionCombo.SelectedIndex = mw.Settings.PopupPosition switch
                {
                    OptiCore.Models.Settings.ToastCorner.BottomRight => 0,
                    OptiCore.Models.Settings.ToastCorner.TopRight => 1,
                    OptiCore.Models.Settings.ToastCorner.TopLeft => 2,
                    OptiCore.Models.Settings.ToastCorner.BottomLeft => 3,
                    _ => 0,
                };
            }
            finally { _suppressToastEvents = false; }
            // v3.0.0: 백드롭 + 시스템 테마 동기화 초기 상태
            _suppressBackdropEvents = true;
            try
            {
                int backdropIdx = 0;
                switch ((mw.Settings.WindowBackdrop ?? "None").Trim())
                {
                    case "Mica":    backdropIdx = 1; break;
                    case "Acrylic": backdropIdx = 2; break;
                    default:        backdropIdx = 0; break;
                }
                BackdropCombo.SelectedIndex = backdropIdx;
                SystemThemeSyncToggle.IsChecked = mw.Settings.SystemThemeSync;
            }
            finally { _suppressBackdropEvents = false; }

            _ = RefreshStartWithWindowsAsync(mw);
        }
        catch (Exception ex)
        {
            LogException("OnLoaded", ex);
        }
        finally
        {
            _suppressEvents = false;
        }

            // v3.1.0: 커스텀 테마 프로필 목록 초기화
            try { RefreshCustomThemeList(); } catch { }
    }

    private void OnUnloaded(object sender, RoutedEventArgs e)
    {
        _mainWindow = null;
    }

    // =================================================================
    // 헬퍼
    // =================================================================
    private static void LogException(string context, Exception ex)
    {
        try
        {
            OptiCore.Services.Logging.LogService.Instance.Write(
                "[설정탭] " + context + " 예외: " + ex.GetType().Name + " — " + ex.Message);
        }
        catch { /* 무시 */ }
    }

    /// <summary>
    /// 라벨에서 이모지/기호를 완전히 제거한다.
    /// UnicodeCategory 기반 필터로 서로게이트/기호를 안전하게 걸러낸다.
    /// </summary>
    private static string StripSymbols(string raw)
    {
        if (string.IsNullOrEmpty(raw)) return string.Empty;

        var sb = new System.Text.StringBuilder(raw.Length);
        foreach (var ch in raw)
        {
            if (char.IsSurrogate(ch)) continue;

            var cat = System.Globalization.CharUnicodeInfo.GetUnicodeCategory(ch);
            if (cat == System.Globalization.UnicodeCategory.OtherSymbol ||
                cat == System.Globalization.UnicodeCategory.MathSymbol ||
                cat == System.Globalization.UnicodeCategory.ModifierSymbol ||
                cat == System.Globalization.UnicodeCategory.CurrencySymbol ||
                cat == System.Globalization.UnicodeCategory.OtherNotAssigned)
            {
                continue;
            }
            sb.Append(ch);
        }
        return sb.ToString().Trim();
    }

    /// <summary>Colors 딕셔너리의 HEX 문자열을 SolidColorBrush로 변환한다.</summary>
    private static Brush ParseHexBrush(IReadOnlyDictionary<string, string> colors, string key)
    {
        try
        {
            if (colors.TryGetValue(key, out var hex) && !string.IsNullOrWhiteSpace(hex))
            {
                var converter = new BrushConverter();
                var brush = (Brush?)converter.ConvertFromString(hex);
                if (brush is not null)
                {
                    brush.Freeze();
                    return brush;
                }
            }
        }
        catch { /* 무시 */ }
        return Brushes.Transparent;
    }

    // =================================================================
    // 테마
    // =================================================================
    private void OnThemeChanged(object sender, SelectionChangedEventArgs e)
    {
        if (_suppressEvents || _mainWindow is null) return;
        if (ThemeCombo.SelectedItem is not ThemeComboItem item) return;

        try { _mainWindow.ApplyTheme(item.Key); }
        catch (Exception ex) { LogException("OnThemeChanged", ex); }
    }

    // =================================================================
    // 닫기 동작
    // =================================================================
    private void OnCloseActionChanged(object sender, SelectionChangedEventArgs e)
    {
        if (_suppressEvents || _mainWindow is null) return;
        int idx = CloseActionCombo.SelectedIndex;
        if (idx < 0 || idx >= CloseActionHelpers.All.Count) return;

        var action = CloseActionHelpers.All[idx];
        _mainWindow.Settings.CloseButtonAction = action;
        _mainWindow.SaveSettings();
        RefreshCloseActionStatus();
    }

    private void RefreshCloseActionStatus()
    {
        if (_mainWindow is null) return;
        var action = _mainWindow.Settings.CloseButtonAction;
        if (action == CloseAction.MinimizeTray && !_mainWindow.IsTrayAvailable)
        {
            CloseActionStatus.Text = "⚠️ 이 시스템에서는 트레이를 사용할 수 없어, X를 눌러도 작업 표시줄 최소화로 대체 동작합니다.";
        }
        else if (action == CloseAction.Exit)
        {
            CloseActionStatus.Text = "ℹ️ X를 누르면 프로그램이 종료됩니다. 게임 엔진이 동작 중이면 적용된 설정을 원복한 뒤 종료합니다.";
        }
        else
        {
            CloseActionStatus.Text = "ℹ️ 트레이 아이콘 우클릭 → [완전 종료]로는 언제든 완전히 끌 수 있습니다.";
        }
    }

    // =================================================================
    // 자동 플러시
    // =================================================================
    private void OnAutoFlushSettingChanged(object sender, RoutedEventArgs e)
    {
        if (_suppressEvents || _mainWindow is null) return;
        bool enabled = AutoFlushToggle.IsChecked == true;
        _mainWindow.SetAutoFlushEnabled(enabled);
    }

    private void OnSaveAutoFlushClick(object sender, RoutedEventArgs e)
    {
        if (_mainWindow is null) return;
        if (!int.TryParse(AutoFlushThresholdBox.Text, out int threshold)) threshold = 85;
        if (threshold < 50) threshold = 50;
        if (threshold > 99) threshold = 99;
        AutoFlushThresholdBox.Text = threshold.ToString();

        _mainWindow.SetAutoFlushThreshold(threshold);
        OptiCoreDialog.ShowInfo(Window.GetWindow(this), "저장 완료", "자동 플러시 임계치를 " + threshold + "%로 저장했습니다.");
    }

    // =================================================================
    // 글로벌 단축키
    // =================================================================
    private void OnSaveHotkeyClick(object sender, RoutedEventArgs e)
    {
        if (_mainWindow is null) return;

        var modifiers = new List<string>();
        if (HotkeyCtrlCheck.IsChecked == true) modifiers.Add("ctrl");
        if (HotkeyAltCheck.IsChecked == true) modifiers.Add("alt");
        if (HotkeyShiftCheck.IsChecked == true) modifiers.Add("shift");
        if (HotkeyWinCheck.IsChecked == true) modifiers.Add("win");

        string key = string.IsNullOrWhiteSpace(HotkeyKeyBox.Text) ? "O" : HotkeyKeyBox.Text.Trim().ToUpperInvariant();
        if (key.Length > 1) key = key.Substring(0, 1);
        string action = HotkeyActionCombo.SelectedIndex == 1 ? "deep_clean" : "toggle_osd";

        _mainWindow.Settings.GlobalHotkey.Enabled = HotkeyEnabledToggle.IsChecked == true;
        _mainWindow.Settings.GlobalHotkey.Modifiers = modifiers;
        _mainWindow.Settings.GlobalHotkey.Key = key;
        _mainWindow.Settings.GlobalHotkey.Action = action;
        _mainWindow.SaveSettings();
        _mainWindow.ReapplyGlobalHotkey();

        OptiCoreDialog.ShowInfo(Window.GetWindow(this), "저장 완료", "단축키 설정이 저장되고 재등록되었습니다.");
    }

    // =================================================================
    // 프로그램 정보
    // =================================================================
    private void OnShowChangelogClick(object sender, RoutedEventArgs e)
    {
        string text = OptiCore.Services.Logging.LogService.Instance.ReadChangelog();
        ShowTextDialog("업데이트 내역", text);
    }

    private void OnShowLogClick(object sender, RoutedEventArgs e)
    {
        string text = OptiCore.Services.Logging.LogService.Instance.ReadTail();
        ShowTextDialog("최적화 로그", text);
    }

    private void OnAutoUpdateChanged(object sender, RoutedEventArgs e)
    {
        if (_suppressEvents || _mainWindow is null) return;
        _mainWindow.Settings.AutoCheckUpdate = AutoCheckUpdateCheck.IsChecked == true;
        _mainWindow.SaveSettings();
    }

    private async void OnCheckUpdateClick(object sender, RoutedEventArgs e)
    {
        if (_mainWindow is null) return;
        UpdateStatusText.Text = "업데이트 상태: 확인 중...";
        await _mainWindow.CheckForUpdatesAsync(manual: true, UpdateStatusText);
    }

    private void ShowTextDialog(string title, string text)
    {
        try
        {
            var dlg = new Window
            {
                Title = title,
                Width = 720,
                Height = 560,
                Owner = Window.GetWindow(this),
                WindowStartupLocation = WindowStartupLocation.CenterOwner,
                Background = (Brush)FindResource("BgBrush"),
                Foreground = (Brush)FindResource("TextBrush"),
            };
            var grid = new Grid();
            grid.RowDefinitions.Add(new RowDefinition { Height = new GridLength(1, GridUnitType.Star) });
            grid.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });

            var textBox = new TextBox
            {
                IsReadOnly = true,
                AcceptsReturn = true,
                TextWrapping = TextWrapping.Wrap,
                VerticalScrollBarVisibility = ScrollBarVisibility.Auto,
                Text = text,
                Margin = new Thickness(12),
            };
            Grid.SetRow(textBox, 0);
            grid.Children.Add(textBox);

            var closeBtn = new Button
            {
                Content = "닫기",
                Padding = new Thickness(16, 8, 16, 8),
                HorizontalAlignment = HorizontalAlignment.Right,
                Margin = new Thickness(12),
            };
            closeBtn.Click += (_, _) => dlg.Close();
            Grid.SetRow(closeBtn, 1);
            grid.Children.Add(closeBtn);

            dlg.Content = grid;
            dlg.ShowDialog();
        }
        catch (Exception ex)
        {
            LogException("ShowTextDialog", ex);
        }
    }

    // =================================================================
    // 사운드 컨트롤 이벤트 (v3.0.0)
    // =================================================================
    private bool _suppressSoundEvents = false;

    private void OnSoundToggleChanged(object sender, RoutedEventArgs e)
    {
        if (_suppressSoundEvents || _mainWindow is null) return;
        try
        {
            // SoundMuteToggle.IsChecked == true → 효과음 사용 → IsMuted = false
            bool useSound = SoundMuteToggle.IsChecked == true;
            _mainWindow.Settings.SoundMuted = !useSound;
            _mainWindow.SoundService.IsMuted = !useSound;
            _mainWindow.SaveSettings();
        }
        catch { /* 무시 */ }
    }

    private void OnSoundVolumeChanged(object sender, RoutedPropertyChangedEventArgs<double> e)
    {
        try
        {
            if (SoundVolumeLabel is not null)
            {
                SoundVolumeLabel.Text = ((int)SoundVolumeSlider.Value) + "%";
            }

            if (_suppressSoundEvents || _mainWindow is null) return;

            int volInt = Math.Clamp((int)Math.Round(SoundVolumeSlider.Value), 0, 100);
            _mainWindow.Settings.SoundMasterVolume = volInt / 100.0;
            _mainWindow.SoundService.Volume = volInt;   // ★ PCM 스케일링 반영
            _mainWindow.SaveSettings();
        }
        catch { /* 무시 */ }
    }

    private void OnSoundTestClick(object sender, RoutedEventArgs e)
    {
        try
        {
            if (_mainWindow is null) return;
            // 현재 음소거 상태라면 일시적으로 해제하고 테스트 재생
            bool wasMuted = _mainWindow.SoundService.IsMuted;
            if (wasMuted) _mainWindow.SoundService.IsMuted = false;

            _mainWindow.SoundService.Play(OptiCore.Services.Audio.SoundService.SoundEvent.Engage);

            // 원래 음소거 상태로 복원 (약간 지연 후)
            if (wasMuted)
            {
                _ = global::System.Threading.Tasks.Task.Run(async () =>
                {
                    await global::System.Threading.Tasks.Task.Delay(500);
                    try
                    {
                        await Dispatcher.InvokeAsync(() =>
                        {
                            if (_mainWindow is not null)
                                _mainWindow.SoundService.IsMuted = true;
                        });
                    }
                    catch { /* 무시 */ }
                });
            }
        }
        catch { /* 무시 */ }
    }

    // =================================================================
    // [v3.0.0] 백드롭 + 시스템 테마 동기화
    // =================================================================
    private bool _suppressBackdropEvents = false;

    private void OnBackdropChanged(object sender, SelectionChangedEventArgs e)
    {
        if (_suppressBackdropEvents || _mainWindow is null) return;
        try
        {
            string kind = BackdropCombo.SelectedIndex switch
            {
                1 => "Mica",
                2 => "Acrylic",
                _ => "None",
            };
            _mainWindow.ApplyBackdropSetting(kind);
        }
        catch { /* 무시 */ }
    }

    private void OnSystemThemeSyncChanged(object sender, RoutedEventArgs e)
    {
        if (_suppressBackdropEvents || _mainWindow is null) return;
        try
        {
            bool enabled = SystemThemeSyncToggle.IsChecked == true;
            _mainWindow.SetSystemThemeSync(enabled);
        }
        catch { /* 무시 */ }
    }

    // =================================================================
    // [v3.0.0] 알림 팝업 설정 이벤트
    // =================================================================
    private bool _suppressToastEvents = false;

    private void OnToastEnabledChanged(object sender, RoutedEventArgs e)
    {
        if (_suppressToastEvents || _mainWindow is null) return;
        try
        {
            bool enabled = ToastEnabledToggle.IsChecked == true;
            _mainWindow.Settings.EnableNotificationToast = enabled;
            _mainWindow.SaveSettings();
        }
        catch { }
    }

    private void OnToastPositionChanged(object sender, SelectionChangedEventArgs e)
    {
        if (_suppressToastEvents || _mainWindow is null) return;
        try
        {
            var corner = ToastPositionCombo.SelectedIndex switch
            {
                1 => OptiCore.Models.Settings.ToastCorner.TopRight,
                2 => OptiCore.Models.Settings.ToastCorner.TopLeft,
                3 => OptiCore.Models.Settings.ToastCorner.BottomLeft,
                _ => OptiCore.Models.Settings.ToastCorner.BottomRight,
            };
            _mainWindow.Settings.PopupPosition = corner;
            _mainWindow.SaveSettings();
        }
        catch { }
    }

    private void OnToastTestClick(object sender, RoutedEventArgs e)
    {
        try
        {
            _mainWindow?.ShowToastNotification(
                "알림 테스트",
                "선택한 모서리에 알림이 표시됩니다. 클릭하면 닫힙니다.",
                "IconInfo");
        }
        catch { }
    }

    private void OnToastDurationChanged(object sender, RoutedPropertyChangedEventArgs<double> e)
    {
        try
        {
            if (ToastDurationLabel is not null)
            {
                ToastDurationLabel.Text = ((int)ToastDurationSlider.Value) + "초";
            }
            if (_suppressToastEvents || _mainWindow is null) return;
            _mainWindow.Settings.ToastDurationSeconds = (int)ToastDurationSlider.Value;
            _mainWindow.SaveSettings();
        }
        catch { }
    }

    private async void OnStartWithWindowsChanged(object sender, RoutedEventArgs e)
    {
        try
        {
            if (_suppressEvents || _mainWindow is null) return;
            bool isOn = StartWithWindowsToggle.IsChecked == true;
            var (ok, _) = isOn
                ? await _mainWindow.StartupService.EnableAutoStartAsync()
                : await _mainWindow.StartupService.DisableAutoStartAsync();
            if (ok)
            {
                _mainWindow.Settings.StartWithWindows = isOn;
                _mainWindow.SaveSettings();
            }
        }
        catch { }
    }


    private async global::System.Threading.Tasks.Task RefreshStartWithWindowsAsync(MainWindow mw)
    {
        try { bool en = await mw.StartupService.IsAutoStartEnabledAsync(); _suppressEvents = true; try { StartWithWindowsToggle.IsChecked = en; } finally { _suppressEvents = false; } } catch { }
    }

    // =================================================================
    // [v3.1.0] 커스텀 테마 프로필
    // =================================================================
    private void RefreshCustomThemeList(int selectIndex = -1)
    {
        try
        {
            if (_mainWindow is null || CustomThemeCombo is null) return;
            CustomThemeCombo.Items.Clear();
            foreach (var p in _mainWindow.Settings.CustomThemes)
            {
                CustomThemeCombo.Items.Add(p.Name + " (" + p.BaseColorHex + ")");
            }
            if (CustomThemeCombo.Items.Count > 0)
            {
                int idx = (selectIndex >= 0 && selectIndex < CustomThemeCombo.Items.Count) ? selectIndex : 0;
                CustomThemeCombo.SelectedIndex = idx;
            }
        }
        catch { }
    }

    private void OnCreateCustomThemeClick(object sender, RoutedEventArgs e)
    {
        try
        {
            var dlg = new OptiCore.UI.Views.Dialogs.ColorPaletteDialog();
            dlg.Owner = Window.GetWindow(this);
            if (dlg.ShowDialog() != true || dlg.Result is null) return;
            if (_mainWindow is null) return;
            _mainWindow.Settings.CustomThemes.Add(dlg.Result);
            _mainWindow.SaveSettings();
            RefreshCustomThemeList(_mainWindow.Settings.CustomThemes.Count - 1);
            _mainWindow.AddHistoryEntry("[테마] 커스텀 프로필 저장: " + dlg.Result.Name);
        }
        catch { }
    }

    private void OnApplyCustomThemeClick(object sender, RoutedEventArgs e)
    {
        try
        {
            int idx = CustomThemeCombo.SelectedIndex;
            if (idx < 0 || _mainWindow is null) return;
            if (idx >= _mainWindow.Settings.CustomThemes.Count) return;
            var p = _mainWindow.Settings.CustomThemes[idx];

            _suppressEvents = true;
            try { if (ThemeCombo is not null) ThemeCombo.SelectedIndex = -1; }
            finally { _suppressEvents = false; }
            OptiCore.UI.Themes.ThemeApplicator.ApplyCustom(p);
            try { _mainWindow.ApplyBackdropSetting(_mainWindow.Settings.WindowBackdrop); } catch { }
            _mainWindow.Settings.Theme = "custom:" + p.Name;
            _mainWindow.SaveSettings();
            _mainWindow.AddHistoryEntry("[테마] 커스텀 프로필 적용: " + p.Name);
        }
        catch { }
    }

    private void OnDeleteCustomThemeClick(object sender, RoutedEventArgs e)
    {
        try
        {
            int idx = CustomThemeCombo.SelectedIndex;
            if (idx < 0 || _mainWindow is null) return;
            if (idx >= _mainWindow.Settings.CustomThemes.Count) return;
            var p = _mainWindow.Settings.CustomThemes[idx];
            _mainWindow.Settings.CustomThemes.RemoveAt(idx);
            _mainWindow.SaveSettings();
            RefreshCustomThemeList();
            _mainWindow.AddHistoryEntry("[테마] 커스텀 프로필 삭제: " + p.Name);
        }
        catch { }
    }

    private void OnCopyCustomThemeCodeClick(object sender, RoutedEventArgs e)
    {
        try
        {
            int idx = CustomThemeCombo.SelectedIndex;
            if (idx < 0 || _mainWindow is null) return;
            if (idx >= _mainWindow.Settings.CustomThemes.Count) return;
            string code = _mainWindow.Settings.CustomThemes[idx].ToShareCode();
            if (string.IsNullOrEmpty(code)) return;
            System.Windows.Clipboard.SetText(code);
            _mainWindow.AddHistoryEntry("[테마] 공유 코드 복사");
        }
        catch { }
    }

    private void OnPasteThemeCodeClick(object sender, RoutedEventArgs e)
    {
        try
        {
            if (_mainWindow is null) return;
            if (!System.Windows.Clipboard.ContainsText()) return;
            string code = System.Windows.Clipboard.GetText();
            var p = OptiCore.Models.Settings.CustomThemeProfile.FromShareCode(code);
            if (p is null) return;
            _mainWindow.Settings.CustomThemes.Add(p);
            _mainWindow.SaveSettings();
            RefreshCustomThemeList();
            _mainWindow.AddHistoryEntry("[테마] 공유 코드 가져오기: " + p.Name);
        }
        catch { }
    }

    private void OnEditCustomThemeClick(object sender, RoutedEventArgs e)
    {
        try
        {
            int idx = CustomThemeCombo.SelectedIndex;
            if (idx < 0 || _mainWindow is null) return;
            if (idx >= _mainWindow.Settings.CustomThemes.Count) return;
            var original = _mainWindow.Settings.CustomThemes[idx];

            var dlg = new OptiCore.UI.Views.Dialogs.ColorPaletteDialog(original.BaseColorHex);
            dlg.Owner = Window.GetWindow(this);
            if (dlg.ShowDialog() != true || dlg.Result is null) return;

            var updated = dlg.Result;
            updated.Name = original.Name;
            _mainWindow.Settings.CustomThemes[idx] = updated;
            _mainWindow.SaveSettings();
            RefreshCustomThemeList();
            _mainWindow.AddHistoryEntry("[테마] 커스텀 프로필 수정: " + updated.Name);
        }
        catch { }
    }
}
