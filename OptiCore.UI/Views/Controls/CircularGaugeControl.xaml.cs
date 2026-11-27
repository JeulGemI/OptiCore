using System;
using System.Windows;
using System.Windows.Controls;

namespace OptiCore.UI.Views.Controls
{
    public partial class CircularGaugeControl : UserControl
    {
        public CircularGaugeControl()
        {
            InitializeComponent();
            // TODO: Part 1-B-3 이후 각 서비스 컨테이너를 통한 의존성 주입 예정
        }
    
        // [Phase 0.9.3] MC3072 대응 Title 속성 복원
        public static readonly System.Windows.DependencyProperty TitleProperty =
            System.Windows.DependencyProperty.Register(
                nameof(Title),
                typeof(string),
                typeof(CircularGaugeControl),
                new System.Windows.PropertyMetadata(string.Empty));

        public string Title
        {
            get => (string)GetValue(TitleProperty);
            set => SetValue(TitleProperty, value);
        }
    }}