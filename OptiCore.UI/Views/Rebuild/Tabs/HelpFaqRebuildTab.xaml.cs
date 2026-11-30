using OptiCore.UI.Themes;
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Shapes;

namespace OptiCore.UI.Views.Rebuild.Tabs
{
    public partial class HelpFaqRebuildTab : UserControl
    {
        private readonly List<(Button HeaderBtn, FrameworkElement Body)> _accordions = new();

        public HelpFaqRebuildTab()
        {
            InitializeComponent();
            Loaded += OnLoaded;
            RebuildThemeManager.ThemeChanged += _ => Dispatcher.BeginInvoke(() => RefreshSegmentTheme());
        }

        private void RefreshSegmentTheme()
        {
            bool guideActive = PnlGuideContainer.Visibility == Visibility.Visible;
            var activeBg = RebuildThemeManager.GetBrush("ThemeAccentBg", "#FF1E293B");
            var activeBd = RebuildThemeManager.GetBrush("ThemeAccentBorder", "#FF2563EB");
            var activeFg = RebuildThemeManager.GetBrush("ThemeAccentText", "#FF60A5FA");
            var idleBg   = RebuildThemeManager.GetBrush("ThemeBgSubtle", "#FF111114");
            var idleBd   = RebuildThemeManager.GetBrush("ThemeBorderDefault", "#FF2E2E33");
            var idleFg   = RebuildThemeManager.GetBrush("ThemeTextSecondary", "#FFA1A1AA");

            BdSegmentGuide.Background  = guideActive ? activeBg : idleBg;
            BdSegmentGuide.BorderBrush = guideActive ? activeBd : idleBd;
            TxtSegmentGuide.Foreground = guideActive ? activeFg : idleFg;

            BdSegmentFaq.Background    = guideActive ? idleBg : activeBg;
            BdSegmentFaq.BorderBrush   = guideActive ? idleBd : activeBd;
            TxtSegmentFaq.Foreground   = guideActive ? idleFg : activeFg;
        }

        private void OnLoaded(object sender, RoutedEventArgs e)
        {
            _accordions.Clear();

            // 도움말 (가이드) 3대 항목 바인딩
            RegisterAccordion(BtnHeaderH1, BodyH1);
            RegisterAccordion(BtnHeaderH2, BodyH2);
            RegisterAccordion(BtnHeaderH3, BodyH3);
            RegisterAccordion(BtnHeaderH4, BodyH4);
            RegisterAccordion(BtnHeaderH5, BodyH5);
            RegisterAccordion(BtnHeaderH6, BodyH6);
            RegisterAccordion(BtnHeaderH7, BodyH7);

            // FAQ (자주 묻는 질문) 4대 항목 바인딩
            RegisterAccordion(BtnHeaderQ1, BodyQ1);
            RegisterAccordion(BtnHeaderQ2, BodyQ2);
            RegisterAccordion(BtnHeaderQ3, BodyQ3);
            RegisterAccordion(BtnHeaderQ4, BodyQ4);
            RegisterAccordion(BtnHeaderQ5, BodyQ5);
            RegisterAccordion(BtnHeaderQ6, BodyQ6);
            RegisterAccordion(BtnHeaderQ7, BodyQ7);
            RegisterAccordion(BtnHeaderQ8, BodyQ8);
        }

        private void RegisterAccordion(Button headerBtn, FrameworkElement body)
        {
            headerBtn.Tag = body;
            _accordions.Add((headerBtn, body));
        }

        #region [상단 2대 세그먼트 전환]

        private void OnSegmentGuideClick(object sender, MouseButtonEventArgs e)
        {
            // 도움말 활성화 스타일
            BdSegmentGuide.Background = RebuildThemeManager.GetBrush("ThemeAccentBg", "#FF1E293B");
            BdSegmentGuide.BorderBrush = RebuildThemeManager.GetBrush("ThemeAccentBorder", "#FF2563EB");
            BdSegmentGuide.BorderThickness = new Thickness(1.5);
            TxtSegmentGuide.Foreground = RebuildThemeManager.GetBrush("ThemeAccentText", "#FF60A5FA");
            TxtSegmentGuide.FontWeight = FontWeights.Bold;

            // FAQ 비활성화 스타일
            BdSegmentFaq.Background = RebuildThemeManager.GetBrush("ThemeBgSubtle", "#FF111114");
            BdSegmentFaq.BorderBrush = RebuildThemeManager.GetBrush("ThemeBorderDefault", "#FF2E2E33");
            BdSegmentFaq.BorderThickness = new Thickness(1);
            TxtSegmentFaq.Foreground = RebuildThemeManager.GetBrush("ThemeTextSecondary", "#FFA1A1AA");
            TxtSegmentFaq.FontWeight = FontWeights.SemiBold;

            // 컨테이너 교체 및 아코디언 전체 초기화
            CollapseAllAccordions();
            PnlGuideContainer.Visibility = Visibility.Visible;
            PnlFaqContainer.Visibility = Visibility.Collapsed;
        }

        private void OnSegmentFaqClick(object sender, MouseButtonEventArgs e)
        {
            // FAQ 활성화 스타일
            BdSegmentFaq.Background = RebuildThemeManager.GetBrush("ThemeAccentBg", "#FF1E293B");
            BdSegmentFaq.BorderBrush = RebuildThemeManager.GetBrush("ThemeAccentBorder", "#FF2563EB");
            BdSegmentFaq.BorderThickness = new Thickness(1.5);
            TxtSegmentFaq.Foreground = RebuildThemeManager.GetBrush("ThemeAccentText", "#FF60A5FA");
            TxtSegmentFaq.FontWeight = FontWeights.Bold;

            // 도움말 비활성화 스타일
            BdSegmentGuide.Background = RebuildThemeManager.GetBrush("ThemeBgSubtle", "#FF111114");
            BdSegmentGuide.BorderBrush = RebuildThemeManager.GetBrush("ThemeBorderDefault", "#FF2E2E33");
            BdSegmentGuide.BorderThickness = new Thickness(1);
            TxtSegmentGuide.Foreground = RebuildThemeManager.GetBrush("ThemeTextSecondary", "#FFA1A1AA");
            TxtSegmentGuide.FontWeight = FontWeights.SemiBold;

            // 컨테이너 교체 및 아코디언 전체 초기화
            CollapseAllAccordions();
            PnlGuideContainer.Visibility = Visibility.Collapsed;
            PnlFaqContainer.Visibility = Visibility.Visible;
        }

        #endregion

        #region [상호 배타적 단일 전개(Single-Expand) 아코디언 로직]

        private void OnAccordionHeaderClick(object sender, RoutedEventArgs e)
        {
            if (sender is Button clickedButton && clickedButton.Tag is FrameworkElement targetBody)
            {
                bool isCurrentlyVisible = targetBody.Visibility == Visibility.Visible;

                // 1. 현재 모든 아코디언 본문을 닫고 꺾쇠를 Down으로 초기화 (상호 배타)
                CollapseAllAccordions();

                // 2. 클릭된 항목이 닫혀 있던 상태였다면 열기
                if (!isCurrentlyVisible)
                {
                    targetBody.Visibility = Visibility.Visible;
                    UpdateChevronIcon(clickedButton, isExpanded: true);
                }
            }
        }

        private void CollapseAllAccordions()
        {
            foreach (var (headerBtn, body) in _accordions)
            {
                body.Visibility = Visibility.Collapsed;
                UpdateChevronIcon(headerBtn, isExpanded: false);
            }
        }

        private void UpdateChevronIcon(Button btn, bool isExpanded)
        {
            if (btn.Content is Grid grid)
            {
                foreach (var child in grid.Children)
                {
                    if (child is Path path)
                    {
                        if (isExpanded)
                        {
                            path.Data = (Geometry)FindResource("IconActionChevronUp");
                            path.Fill = new SolidColorBrush(Color.FromRgb(0x38, 0xBD, 0xF8));
                        }
                        else
                        {
                            path.Data = (Geometry)FindResource("IconActionChevronDown");
                            path.Fill = new SolidColorBrush(Color.FromRgb(0x71, 0x71, 0x7A));
                        }
                    }
                }
            }

            btn.BorderBrush = isExpanded
                ? RebuildThemeManager.GetBrush("ThemeAccentBorder", "#FF2563EB")
                : RebuildThemeManager.GetBrush("ThemeBorderDefault", "#FF2E2E33");
        }

        #endregion

        private void OnOpenGitHubClick(object sender, RoutedEventArgs e)
        {
            try
            {
                Process.Start(new ProcessStartInfo("https://github.com/JeulGemI/OptiCore") { UseShellExecute = true });
            }
            catch (Exception ex)
            {
                Debug.WriteLine($"[OptiCore] Open GitHub error: {ex.Message}");
            }
        }
    }
}