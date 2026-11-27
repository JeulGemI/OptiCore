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
        }

        private void OnLoaded(object sender, RoutedEventArgs e)
        {
            _accordions.Clear();

            // 도움말 (가이드) 3대 항목 바인딩
            RegisterAccordion(BtnHeaderH1, BodyH1);
            RegisterAccordion(BtnHeaderH2, BodyH2);
            RegisterAccordion(BtnHeaderH3, BodyH3);

            // FAQ (자주 묻는 질문) 4대 항목 바인딩
            RegisterAccordion(BtnHeaderQ1, BodyQ1);
            RegisterAccordion(BtnHeaderQ2, BodyQ2);
            RegisterAccordion(BtnHeaderQ3, BodyQ3);
            RegisterAccordion(BtnHeaderQ4, BodyQ4);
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
            BdSegmentGuide.Background = new SolidColorBrush(Color.FromRgb(0x1E, 0x29, 0x3B));
            BdSegmentGuide.BorderBrush = new SolidColorBrush(Color.FromRgb(0x25, 0x63, 0xEB));
            BdSegmentGuide.BorderThickness = new Thickness(1.5);
            TxtSegmentGuide.Foreground = new SolidColorBrush(Color.FromRgb(0x60, 0xA5, 0xFA));
            TxtSegmentGuide.FontWeight = FontWeights.Bold;

            // FAQ 비활성화 스타일
            BdSegmentFaq.Background = new SolidColorBrush(Color.FromRgb(0x11, 0x11, 0x14));
            BdSegmentFaq.BorderBrush = new SolidColorBrush(Color.FromRgb(0x2E, 0x2E, 0x33));
            BdSegmentFaq.BorderThickness = new Thickness(1);
            TxtSegmentFaq.Foreground = new SolidColorBrush(Color.FromRgb(0xA1, 0xA1, 0xAA));
            TxtSegmentFaq.FontWeight = FontWeights.SemiBold;

            // 컨테이너 교체 및 아코디언 전체 초기화
            CollapseAllAccordions();
            PnlGuideContainer.Visibility = Visibility.Visible;
            PnlFaqContainer.Visibility = Visibility.Collapsed;
        }

        private void OnSegmentFaqClick(object sender, MouseButtonEventArgs e)
        {
            // FAQ 활성화 스타일
            BdSegmentFaq.Background = new SolidColorBrush(Color.FromRgb(0x1E, 0x29, 0x3B));
            BdSegmentFaq.BorderBrush = new SolidColorBrush(Color.FromRgb(0x25, 0x63, 0xEB));
            BdSegmentFaq.BorderThickness = new Thickness(1.5);
            TxtSegmentFaq.Foreground = new SolidColorBrush(Color.FromRgb(0x60, 0xA5, 0xFA));
            TxtSegmentFaq.FontWeight = FontWeights.Bold;

            // 도움말 비활성화 스타일
            BdSegmentGuide.Background = new SolidColorBrush(Color.FromRgb(0x11, 0x11, 0x14));
            BdSegmentGuide.BorderBrush = new SolidColorBrush(Color.FromRgb(0x2E, 0x2E, 0x33));
            BdSegmentGuide.BorderThickness = new Thickness(1);
            TxtSegmentGuide.Foreground = new SolidColorBrush(Color.FromRgb(0xA1, 0xA1, 0xAA));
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
                ? new SolidColorBrush(Color.FromRgb(0x25, 0x63, 0xEB))
                : new SolidColorBrush(Color.FromRgb(0x2E, 0x2E, 0x33));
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