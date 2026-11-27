using System;
using System.Windows;
using System.Windows.Controls;

namespace OptiCore.UI.Views.Controls
{
    public partial class SparklineChart : UserControl
    {
        public SparklineChart()
        {
            InitializeComponent();
            // TODO: Part 1-B-3 이후 각 서비스 컨테이너를 통한 의존성 주입 예정
        }
    
        // [Phase 0.9.4] MC3072 대응 MaxValue 속성 복원
        public static readonly System.Windows.DependencyProperty MaxValueProperty =
            System.Windows.DependencyProperty.Register(
                nameof(MaxValue),
                typeof(double),
                typeof(SparklineChart),
                new System.Windows.PropertyMetadata(100.0));

        public double MaxValue
        {
            get => (double)GetValue(MaxValueProperty);
            set => SetValue(MaxValueProperty, value);
        }

        public static readonly System.Windows.DependencyProperty MaxSamplesProperty =
            System.Windows.DependencyProperty.Register(nameof(MaxSamples), typeof(int), typeof(SparklineChart), new System.Windows.PropertyMetadata(60));

        public int MaxSamples
        {
            get => (int)GetValue(MaxSamplesProperty);
            set => SetValue(MaxSamplesProperty, value);
        }

        public static readonly System.Windows.DependencyProperty LineBrushProperty =
            System.Windows.DependencyProperty.Register(nameof(LineBrush), typeof(System.Windows.Media.Brush), typeof(SparklineChart), new System.Windows.PropertyMetadata(null));

        public System.Windows.Media.Brush LineBrush
        {
            get => (System.Windows.Media.Brush)GetValue(LineBrushProperty);
            set => SetValue(LineBrushProperty, value);
        }

        public static readonly System.Windows.DependencyProperty FillBrushProperty =
            System.Windows.DependencyProperty.Register(nameof(FillBrush), typeof(System.Windows.Media.Brush), typeof(SparklineChart), new System.Windows.PropertyMetadata(null));

        public System.Windows.Media.Brush FillBrush
        {
            get => (System.Windows.Media.Brush)GetValue(FillBrushProperty);
            set => SetValue(FillBrushProperty, value);
        }
    }}
