using OptiCore.UI.Themes;
using Microsoft.Win32;
using System;
using System.Collections.ObjectModel;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Text.Json;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using OptiCore.UI.Views.Rebuild.Modals;

namespace OptiCore.UI.Views.Rebuild.Tabs
{
    public class GameCardModel
    {
        public string Name { get; set; } = string.Empty;
        public string Platform { get; set; } = string.Empty;
        public string PlatformBadgeBg { get; set; } = "#FF1E293B";
        public string PlatformBadgeFg { get; set; } = "#FF60A5FA";
        public string Subtitle { get; set; } = string.Empty;
        public string ExePath { get; set; } = string.Empty;
        public string StatusText { get; set; } = "가속 대기 중";
    }

    public partial class GameBoosterRebuildTab : UserControl
    {
        private readonly ObservableCollection<GameCardModel> _games = new();
        private readonly string _profilesJsonPath;
        private GameCardModel? _lastDeletedProfile = null;

        public GameBoosterRebuildTab()
        {
            InitializeComponent();

            string appData = Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData);
            string optiDir = Path.Combine(appData, "OptiCore");
            if (!Directory.Exists(optiDir))
            {
                Directory.CreateDirectory(optiDir);
            }
            _profilesJsonPath = Path.Combine(optiDir, "game_profiles.json");

            GameItemsContainer.ItemsSource = _games;
            Loaded += OnLoaded;
        }

        private void OnLoaded(object sender, RoutedEventArgs e)
        {
            if (_games.Count == 0)
            {
                LoadProfiles();
            }
            UpdateRestoreButtonState();
        }

        private void LoadProfiles()
        {
            _games.Clear();

            if (File.Exists(_profilesJsonPath))
            {
                try
                {
                    string json = File.ReadAllText(_profilesJsonPath);
                    var saved = JsonSerializer.Deserialize<ObservableCollection<GameCardModel>>(json);
                    if (saved != null)
                    {
                        foreach (var g in saved)
                        {
                            _games.Add(g);
                        }
                    }
                }
                catch (Exception ex)
                {
                    Debug.WriteLine($"[OptiCore] Profile load error: {ex.Message}");
                }
            }

            UpdateCountBadge();
        }

        public void SaveProfiles()
        {
            try
            {
                string json = JsonSerializer.Serialize(_games, new JsonSerializerOptions { WriteIndented = true });
                File.WriteAllText(_profilesJsonPath, json);
            }
            catch (Exception ex)
            {
                Debug.WriteLine($"[OptiCore] Profile save error: {ex.Message}");
            }
        }

        private void UpdateCountBadge()
        {
            TxtGameCount.Text = $"{_games.Count}개 등록됨";
            if (EmptyGamesPanel != null)
                EmptyGamesPanel.Visibility = _games.Count == 0 ? Visibility.Visible : Visibility.Collapsed;
            if (GameListScrollViewer != null)
                GameListScrollViewer.Visibility = _games.Count > 0 ? Visibility.Visible : Visibility.Collapsed;
        }

        private void UpdateRestoreButtonState()
        {
            if (BtnRestoreDeletedProfile == null) return;

            if (_lastDeletedProfile != null)
            {
                BtnRestoreDeletedProfile.IsEnabled = true;
                BtnRestoreDeletedProfile.ToolTip = $"최근 삭제된 '{_lastDeletedProfile.Name}' 프로필을 다시 등록합니다.";
            }
            else
            {
                BtnRestoreDeletedProfile.IsEnabled = false;
                BtnRestoreDeletedProfile.ToolTip = null;
            }
        }

        /// <summary>
        /// [삭제] 버튼 핸들러: 독립 다크 컨펌 모달 호출 후 삭제 집행
        /// </summary>
        private void OnDeleteGameClick(object sender, RoutedEventArgs e)
        {
            if (sender is FrameworkElement fe && fe.Tag is GameCardModel card)
            {
                if (ShowDarkConfirmDialog(card.Name))
                {
                    _lastDeletedProfile = card;
                    _games.Remove(card);
                    SaveProfiles();
                    UpdateCountBadge();
                    UpdateRestoreButtonState();
                }
            }
        }

        /// <summary>
        /// [삭제한 프리셋 복원] 핸들러: _lastDeletedProfile 1회 즉시 복원
        /// </summary>
        private void OnRestoreDeletedProfileClick(object sender, RoutedEventArgs e)
        {
            if (_lastDeletedProfile != null)
            {
                _games.Add(_lastDeletedProfile);
                SaveProfiles();
                UpdateCountBadge();

                _lastDeletedProfile = null;
                UpdateRestoreButtonState();
            }
        }

        /// <summary>
        /// 윈도우 순정 MessageBox를 배제한 순수 딥 다크 컨펌 모달 다이얼로그 (CenterOwner)
        /// </summary>
        private bool ShowDarkConfirmDialog(string gameName)
        {
            var parentWindow = Window.GetWindow(this);

            var dialog = new Window
            {
                Title = "프로필 삭제 확인",
                Width = 380,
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
                BorderBrush = RebuildThemeManager.GetBrush("ThemeBorderDefault", "#FF2E2E33"),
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
                Text = "게임 프로필 삭제",
                FontSize = 14,
                FontWeight = FontWeights.Bold,
                Foreground = RebuildThemeManager.GetBrush("ThemeTextPrimary", "#FFFFFFFF"),
                Margin = new Thickness(0, 0, 0, 8)
            };
            Grid.SetRow(titleBlock, 0);
            grid.Children.Add(titleBlock);

            // Row 1: 본문 안내
            var msgBlock = new TextBlock
            {
                Text = $"정말 '{gameName}' 프로필을 라이브러리에서 삭제하시겠습니까?",
                FontSize = 12,
                Foreground = RebuildThemeManager.GetBrush("ThemeTextSecondary", "#FFA1A1AA"),
                TextWrapping = TextWrapping.Wrap,
                VerticalAlignment = VerticalAlignment.Center
            };
            Grid.SetRow(msgBlock, 1);
            grid.Children.Add(msgBlock);

            // Row 2: 버튼 바 [취소] [삭제 확인]
            var btnPanel = new StackPanel
            {
                Orientation = Orientation.Horizontal,
                HorizontalAlignment = HorizontalAlignment.Right,
                Margin = new Thickness(0, 14, 0, 0)
            };

            // [취소] 버튼 (호버 트리거 완비: #27272A -> #3F3F46, 흰색 텍스트)
            var cancelBtn = new Button
            {
                Content = "취소",
                Width = 65,
                Height = 28,
                Margin = new Thickness(0, 0, 8, 0),
                Foreground = RebuildThemeManager.GetBrush("ThemeTextSecondary", "#FFA1A1AA"),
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

            // [삭제 확인] 버튼 (호버 트리거 완비: #E11D48 -> #BE123C 다크 크림슨 강조)
            var confirmBtn = new Button
            {
                Content = "삭제 확인",
                Width = 75,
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

            var confirmPressTrigger = new Trigger { Property = Button.IsPressedProperty, Value = true };
            confirmPressTrigger.Setters.Add(new Setter(Border.BackgroundProperty, new SolidColorBrush(Color.FromRgb(0x9F, 0x12, 0x39)), "Bd"));
            confirmTemplate.Triggers.Add(confirmPressTrigger);

            confirmBtn.Template = confirmTemplate;
            confirmBtn.Click += (s, ev) => { dialog.DialogResult = true; dialog.Close(); };

            btnPanel.Children.Add(cancelBtn);
            btnPanel.Children.Add(confirmBtn);
            Grid.SetRow(btnPanel, 2);
            grid.Children.Add(btnPanel);

            rootBorder.Child = grid;
            dialog.Content = rootBorder;

            // 창 이동(DragMove) 금지: 중앙 영구 고정
            return dialog.ShowDialog() == true;
        }

        private void OnAddCustomProfileClick(object sender, RoutedEventArgs e)
        {
            var modal = new AddGameProfileModalWindow
            {
                Owner = Window.GetWindow(this)
            };

            if (modal.ShowDialog() == true && modal.CreatedProfile != null)
            {
                var profile = modal.CreatedProfile;

                string badgeBg = "#FF1E293B";
                string badgeFg = "#FF60A5FA";
                string subText = profile.Platform.Contains("Direct") ? $"Direct 실행 파일: {profile.ExePath}" : $"{profile.Platform} 연동: {profile.ExePath}";

                if (profile.Platform.Contains("Riot"))
                {
                    badgeBg = "#FF451A03";
                    badgeFg = "#FFFBBF24";
                }
                else if (profile.Platform.Contains("Battle.net"))
                {
                    badgeBg = "#FF064E3B";
                    badgeFg = "#FF34D399";
                }
                else if (profile.Platform.Contains("Epic"))
                {
                    badgeBg = "#FF2E1065";
                    badgeFg = "#FFA78BFA";
                }

                _games.Add(new GameCardModel
                {
                    Name = profile.Name,
                    Platform = profile.Platform.Replace(" (단독 실행)", ""),
                    PlatformBadgeBg = badgeBg,
                    PlatformBadgeFg = badgeFg,
                    Subtitle = subText,
                    ExePath = profile.ExePath
                });

                UpdateCountBadge();
                SaveProfiles();
            }
        }

        private async void OnAutoScanGamesClick(object sender, RoutedEventArgs e)
        {
            var found = await System.Threading.Tasks.Task.Run(ScanInstalledGames);

            int added = 0;
            foreach (var item in found)
            {
                bool exists = _games.Any(g =>
                    string.Equals(g.Name, item.Name, StringComparison.OrdinalIgnoreCase) ||
                    (!string.IsNullOrWhiteSpace(item.ExePath) &&
                     string.Equals(g.ExePath, item.ExePath, StringComparison.OrdinalIgnoreCase)));

                if (!exists)
                {
                    _games.Add(item);
                    added++;
                }
            }

            if (added > 0)
            {
                SaveProfiles();
                UpdateCountBadge();
                MainWindowV2.Instance?.ShowToast($"게임 자동 스캔 완료: {added}개의 게임을 라이브러리에 추가했습니다.", ToastType.Success);
            }
            else
            {
                UpdateCountBadge();
                MainWindowV2.Instance?.ShowToast("스캔 완료: 새로 추가할 게임이 발견되지 않았습니다.", ToastType.Info);
            }
        }

        private static System.Collections.Generic.List<GameCardModel> ScanInstalledGames()
        {
            var result = new System.Collections.Generic.List<GameCardModel>();

            // 1. Steam 라이브러리 스캔 (appmanifest_*.acf)
            try
            {
                var steamLibs = new System.Collections.Generic.HashSet<string>(StringComparer.OrdinalIgnoreCase);
                using var key = Registry.CurrentUser.OpenSubKey(@"Software\Valve\Steam");
                string? steamPath = key?.GetValue("SteamPath")?.ToString()?.Replace('/', '\\');
                if (!string.IsNullOrWhiteSpace(steamPath) && Directory.Exists(steamPath))
                {
                    steamLibs.Add(Path.Combine(steamPath, "steamapps"));
                    string vdf = Path.Combine(steamPath, "steamapps", "libraryfolders.vdf");
                    if (File.Exists(vdf))
                    {
                        foreach (string line in File.ReadAllLines(vdf))
                        {
                            var m = System.Text.RegularExpressions.Regex.Match(line, "\"path\"\\s+\"([^\"]+)\"");
                            if (m.Success)
                            {
                                string p = m.Groups[1].Value.Replace(@"\\", @"\");
                                string apps = Path.Combine(p, "steamapps");
                                if (Directory.Exists(apps)) steamLibs.Add(apps);
                            }
                        }
                    }
                }

                foreach (string appsDir in steamLibs)
                {
                    if (!Directory.Exists(appsDir)) continue;
                    foreach (string acf in Directory.EnumerateFiles(appsDir, "appmanifest_*.acf"))
                    {
                        try
                        {
                            string text = File.ReadAllText(acf);
                            var mAppId = System.Text.RegularExpressions.Regex.Match(text, "\"appid\"\\s+\"(\\d+)\"");
                            var mName  = System.Text.RegularExpressions.Regex.Match(text, "\"name\"\\s+\"([^\"]+)\"");
                            if (!mAppId.Success || !mName.Success) continue;

                            string name = mName.Groups[1].Value.Trim();
                            string appId = mAppId.Groups[1].Value.Trim();
                            if (name.Contains("Steamworks", StringComparison.OrdinalIgnoreCase) ||
                                name.Contains("Proton", StringComparison.OrdinalIgnoreCase) ||
                                name.Contains("Steam Linux Runtime", StringComparison.OrdinalIgnoreCase))
                                continue;

                            result.Add(new GameCardModel
                            {
                                Name = name,
                                ExePath = $"steam://rungameid/{appId}",
                                Platform = "Steam",
                                PlatformBadgeBg = "#FF1E293B",
                                PlatformBadgeFg = "#FF60A5FA",
                                Subtitle = "Steam 라이브러리 자동 감지",
                                StatusText = "가속 대기 중"
                            });
                        }
                        catch { }
                    }
                }
            }
            catch { }

            // 2. Epic Games 매니페스트 스캔
            try
            {
                string epicDir = @"C:\ProgramData\Epic\EpicGamesLauncher\Data\Manifests";
                if (Directory.Exists(epicDir))
                {
                    foreach (string file in Directory.EnumerateFiles(epicDir, "*.item"))
                    {
                        try
                        {
                            using var doc = JsonDocument.Parse(File.ReadAllText(file));
                            var root = doc.RootElement;
                            string? name = root.TryGetProperty("DisplayName", out var pName) ? pName.GetString() : null;
                            string? loc  = root.TryGetProperty("InstallLocation", out var pLoc) ? pLoc.GetString() : null;
                            string? exe  = root.TryGetProperty("LaunchExecutable", out var pExe) ? pExe.GetString() : null;
                            if (string.IsNullOrWhiteSpace(name) || string.IsNullOrWhiteSpace(loc)) continue;

                            string fullExe = !string.IsNullOrWhiteSpace(exe) ? Path.Combine(loc, exe) : loc;
                            result.Add(new GameCardModel
                            {
                                Name = name,
                                ExePath = fullExe,
                                Platform = "Epic Games",
                                PlatformBadgeBg = "#FF27272A",
                                PlatformBadgeFg = "#FFE4E4E7",
                                Subtitle = "Epic Games 자동 감지",
                                StatusText = "가속 대기 중"
                            });
                        }
                        catch { }
                    }
                }
            }
            catch { }

            // 3. Riot Games 기본 설치 스캔
            try
            {
                string[] riotGames = { @"C:\Riot Games\VALORANT\live\VALORANT.exe|VALORANT", @"C:\Riot Games\League of Legends\LeagueClient.exe|League of Legends" };
                foreach (string entry in riotGames)
                {
                    var parts = entry.Split('|');
                    if (File.Exists(parts[0]))
                    {
                        result.Add(new GameCardModel
                        {
                            Name = parts[1],
                            ExePath = parts[0],
                            Platform = "Riot Client",
                            PlatformBadgeBg = "#FF3F1D2E",
                            PlatformBadgeFg = "#FFFB7185",
                            Subtitle = "Riot Client 자동 감지",
                            StatusText = "가속 대기 중"
                        });
                    }
                }
            }
            catch { }

            return result;
        }

        private void OnRestoreNotificationsClick(object sender, RoutedEventArgs e)
        {
            var modal = new SuppressedNotificationModalWindow
            {
                Owner = Window.GetWindow(this)
            };
            modal.ShowDialog();
        }

        private void OnOpenGameFolderClick(object sender, RoutedEventArgs e)
        {
            if (sender is FrameworkElement fe && fe.Tag is GameCardModel card)
            {
                if (File.Exists(card.ExePath))
                {
                    Process.Start("explorer.exe", $"/select,\"{card.ExePath}\"");
                }
                else
                {
                    string dir = Path.GetDirectoryName(card.ExePath) ?? string.Empty;
                    if (Directory.Exists(dir))
                    {
                        Process.Start("explorer.exe", dir);
                    }
                    else
                    {
                        MainWindowV2.Instance?.ShowToast($"파일 경로를 찾을 수 없습니다: {card.ExePath}", ToastType.Warning);
                    }
                }
            }
        }

        private void OnLaunchGameClick(object sender, RoutedEventArgs e)
        {
            if (sender is FrameworkElement fe && fe.Tag is GameCardModel card)
            {
                try
                {
                    if (card.ExePath.StartsWith("steam://", StringComparison.OrdinalIgnoreCase))
                    {
                        Process.Start(new ProcessStartInfo(card.ExePath) { UseShellExecute = true });
                    }
                    else if (File.Exists(card.ExePath))
                    {
                        Process.Start(new ProcessStartInfo(card.ExePath) { UseShellExecute = true });
                    }
                    else
                    {
                        MainWindowV2.Instance?.ShowToast($"실행 파일을 찾을 수 없습니다: {card.ExePath}", ToastType.Error);
                    }
                }
                catch (Exception ex)
                {
                    MainWindowV2.Instance?.ShowToast($"게임 실행 중 오류 발생: {ex.Message}", ToastType.Error);
                }
            }
        }
    }
}