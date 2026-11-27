using System;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using OptiCore.Models.Enums;
using OptiCore.Models.Settings;
using OptiCore.Services.Themes;

namespace OptiCore.UI.Views.Dialogs;

/// <summary>
/// [v3.1.0] 전문가급 색채 조화 선택기.
/// HSL 기반 색상환, 슬라이더, 5개 색공간 동시 표시, 팔레트 칩, 공유 코드.
/// </summary>
public partial class ColorPaletteDialog : Window
{
    private double _hue = 262.0;
    private double _sat = 83.0;
    private double _light = 58.0;
    private bool _suppress;

    public CustomThemeProfile? Result { get; private set; }
    public string SelectedHex { get; private set; } = "#7C3AED";

    public ColorPaletteDialog() : this("#7C3AED") { }

    public ColorPaletteDialog(string initialHex)
    {
        InitializeComponent();
        Loaded += OnLoaded;
        try
        {
            var rgb = ColorHarmonyEngine.HexToRgb(initialHex);
            var hsl = ColorHarmonyEngine.RgbToHsl(rgb);
            _hue = hsl.H;
            _sat = hsl.S;
            _light = hsl.L;
        }
        catch { }
    }

    private void OnLoaded(object sender, RoutedEventArgs e)
    {
        try
        {
            HueWheel.HueSatChanged += OnWheelChanged;
            
            

            Dispatcher.InvokeAsync(() =>
            {
                try
                {
                    
                    
                    if (HarmonyCombo.SelectedIndex < 0) HarmonyCombo.SelectedIndex = 0;
                    Redraw();
                }
                catch { }
            }, System.Windows.Threading.DispatcherPriority.Loaded);
        }
        catch { }
    }

    // =================================================================
    // Hue strip 마우스
    // =================================================================
    // 슬라이더 / 텍스트박스 / 콤보
    // =================================================================
    private void OnWheelChanged(object? sender, EventArgs e)
    {
        if (_suppress) return;
        try
        {
            _hue = HueWheel.Hue;
            _sat = HueWheel.Saturation;
            Redraw();
        }
        catch { }
    }

    private void OnSatChanged(object sender, RoutedPropertyChangedEventArgs<double> e)
    {
        if (_suppress) return;
        _sat = SatSlider.Value;
        Redraw();
    }

    private void OnLightChanged(object sender, RoutedPropertyChangedEventArgs<double> e)
    {
        if (_suppress) return;
        _light = LightSlider.Value;
        Redraw();
    }

    private void OnHexChanged(object sender, RoutedEventArgs e)
    {
        if (_suppress) return;
        try
        {
            string hex = (HexBox.Text ?? string.Empty).Trim();
            if (!hex.StartsWith("#")) hex = "#" + hex;
            if (hex.Length != 7) return;
            var rgb = ColorHarmonyEngine.HexToRgb(hex);
            var hsl = ColorHarmonyEngine.RgbToHsl(rgb);
            _hue = hsl.H;
            _sat = hsl.S;
            _light = hsl.L;
            Redraw();
        }
        catch { }
    }

    private void OnHarmonyChanged(object sender, SelectionChangedEventArgs e)
    {
        if (_suppress) return;
        Redraw();
    }

    private HarmonyRule GetSelectedRule()
    {
        return HarmonyCombo.SelectedIndex switch
        {
            0 => HarmonyRule.Complementary,
            1 => HarmonyRule.SplitComplementary,
            2 => HarmonyRule.Monochromatic,
            3 => HarmonyRule.Analogous,
            4 => HarmonyRule.Triadic,
            5 => HarmonyRule.Square,
            _ => HarmonyRule.Complementary,
        };
    }

    // =================================================================
    // Redraw
    // =================================================================
    private void Redraw()
    {
        try
        {
            _hue = ((_hue % 360.0) + 360.0) % 360.0;
            _sat = Math.Clamp(_sat, 0, 100);
            _light = Math.Clamp(_light, 0, 100);

            var hsl = new ColorHarmonyEngine.Hsl(_hue, _sat, _light);
            var rgb = ColorHarmonyEngine.HslToRgb(hsl);
            string hex = ColorHarmonyEngine.RgbToHex(rgb);
            SelectedHex = hex;

            var color = Color.FromRgb(rgb.R, rgb.G, rgb.B);

            if (GradientCheck.IsChecked == true)
            {
                string second = ColorHarmonyEngine.GetAccentSecondary(hex, GetSelectedRule());
                var rgb2 = ColorHarmonyEngine.HexToRgb(second);
                double _gi = (GradientSlider?.Value ?? 50) / 100.0;
                var _mix = new { R = (byte)Math.Round(rgb.R + (rgb2.R - rgb.R) * _gi), G = (byte)Math.Round(rgb.G + (rgb2.G - rgb.G) * _gi), B = (byte)Math.Round(rgb.B + (rgb2.B - rgb.B) * _gi) };
                var grad = new LinearGradientBrush(
                    color,
                    Color.FromRgb(_mix.R, _mix.G, _mix.B),
                    new Point(0, 0), new Point(1, 1));
                PreviewBorder.Background = grad;
            }
            else
            {
                PreviewBorder.Background = new SolidColorBrush(color);
            }

            PreviewText.Text = hex;
            try
            {
                string textColor = ColorHarmonyEngine.GetReadableTextColor(hex);
                var conv = new BrushConverter();
                var brush = conv.ConvertFromString(textColor) as Brush;
                if (brush is not null) PreviewText.Foreground = brush;
            }
            catch { }

            // v3.1.0: HueWheel 값 동기화
            if (HueWheel is not null)
            {
                HueWheel.Hue = _hue;
                HueWheel.Saturation = _sat;
            }

            _suppress = true;
            try
            {
                SatSlider.Value = _sat;
                LightSlider.Value = _light;
                SatValue.Text = ((int)Math.Round(_sat)).ToString();
                LightValue.Text = ((int)Math.Round(_light)).ToString();

                HexBox.Text = hex;
                RgbBox.Text = rgb.R + ", " + rgb.G + ", " + rgb.B;

                var hsl2 = ColorHarmonyEngine.RgbToHsl(rgb);
                HslBox.Text = ((int)Math.Round(hsl2.H)) + ", " + ((int)Math.Round(hsl2.S)) + ", " + ((int)Math.Round(hsl2.L));

                var hsv = ColorHarmonyEngine.RgbToHsv(rgb);
                HsbBox.Text = ((int)Math.Round(hsv.H)) + ", " + ((int)Math.Round(hsv.S)) + ", " + ((int)Math.Round(hsv.V));

                var cmyk = ColorHarmonyEngine.RgbToCmyk(rgb);
                CmykBox.Text = ((int)Math.Round(cmyk.C)) + ", " + ((int)Math.Round(cmyk.M)) + ", " + ((int)Math.Round(cmyk.Y)) + ", " + ((int)Math.Round(cmyk.K));
            }
            finally { _suppress = false; }

            RebuildPalette();
        }
        catch { }
    }

    // =================================================================
    // 팔레트
    // =================================================================
    private void RebuildPalette()
    {
        try
        {
            PalettePanel.Children.Clear();
            AddChip(SelectedHex, true);

            string[] harmony = ColorHarmonyEngine.GetHarmony(SelectedHex, GetSelectedRule());
            foreach (var h in harmony)
            {
                AddChip(h, false);
            }
        }
        catch { }
    }

    private void AddChip(string hex, bool isBase)
    {
        try
        {
            var rgb = ColorHarmonyEngine.HexToRgb(hex);
            var color = Color.FromRgb(rgb.R, rgb.G, rgb.B);

            Brush borderBrush = TryFindResource("BorderBrush") as Brush ?? Brushes.Gray;
            if (isBase)
            {
                var accent = TryFindResource("AccentBrush") as Brush;
                if (accent is not null) borderBrush = accent;
            }

            var border = new Border
            {
                Width = 44,
                Height = 44,
                CornerRadius = new CornerRadius(8),
                BorderThickness = new Thickness(isBase ? 2 : 1),
                BorderBrush = borderBrush,
                Background = new SolidColorBrush(color),
                Margin = new Thickness(0, 0, 8, 0),
                Cursor = Cursors.Hand,
                ToolTip = hex,
            };

            string captured = hex;
            border.MouseLeftButtonDown += (s, e) =>
            {
                try
                {
                    var newRgb = ColorHarmonyEngine.HexToRgb(captured);
                    var newHsl = ColorHarmonyEngine.RgbToHsl(newRgb);
                    _hue = newHsl.H;
                    _sat = newHsl.S;
                    _light = newHsl.L;
                    Redraw();
                }
                catch { }
            };

            PalettePanel.Children.Add(border);
        }
        catch { }
    }

    // =================================================================
    // 버튼
    // =================================================================
    private void OnSaveProfileClick(object sender, RoutedEventArgs e)
    {
        try
        {
            var profile = new CustomThemeProfile
            {
                Name = string.IsNullOrWhiteSpace(NameBox.Text) ? ("사용자 테마 " + DateTime.Now.ToString("HHmmss")) : NameBox.Text.Trim(),
                BaseColorHex = SelectedHex,
                HarmonyRule = GetSelectedRule(),
                IsGradient = GradientCheck.IsChecked == true,
                GradientIntensity = (GradientSlider?.Value ?? 50) / 100.0,
                SecondaryColorHex = ColorHarmonyEngine.GetAccentSecondary(SelectedHex, GetSelectedRule()),
            };
            Result = profile;
            DialogResult = true;
            Close();
        }
        catch (Exception ex)
        {
            try { OptiCoreDialog.ShowError(this, "저장 실패", ex.Message); } catch { }
        }
    }

    private void OnCopyShareClick(object sender, RoutedEventArgs e)
    {
        try
        {
            var profile = new CustomThemeProfile
            {
                Name = "공유 테마",
                BaseColorHex = SelectedHex,
                HarmonyRule = GetSelectedRule(),
                IsGradient = GradientCheck.IsChecked == true,
                GradientIntensity = (GradientSlider?.Value ?? 50) / 100.0,
                SecondaryColorHex = ColorHarmonyEngine.GetAccentSecondary(SelectedHex, GetSelectedRule()),
            };
            string code = profile.ToShareCode();
            if (string.IsNullOrEmpty(code))
            {
                StatusText.Text = "코드 생성 실패";
                return;
            }
            try
            {
                Clipboard.SetText(code);
                StatusText.Text = "공유 코드가 클립보드에 복사되었습니다.";
            }
            catch
            {
                StatusText.Text = "클립보드 접근 실패";
            }
        }
        catch { }
    }

    private void OnPasteShareClick(object sender, RoutedEventArgs e)
    {
        try
        {
            if (!Clipboard.ContainsText())
            {
                StatusText.Text = "클립보드에 텍스트가 없습니다.";
                return;
            }
            string code = Clipboard.GetText();
            var profile = CustomThemeProfile.FromShareCode(code);
            if (profile is null)
            {
                StatusText.Text = "유효하지 않은 공유 코드입니다.";
                return;
            }

            var rgb = ColorHarmonyEngine.HexToRgb(profile.BaseColorHex);
            var hsl = ColorHarmonyEngine.RgbToHsl(rgb);
            _hue = hsl.H;
            _sat = hsl.S;
            _light = hsl.L;

            _suppress = true;
            try
            {
                HarmonyCombo.SelectedIndex = profile.HarmonyRule switch
                {
                    HarmonyRule.Complementary => 0,
                    HarmonyRule.SplitComplementary => 1,
                    HarmonyRule.Monochromatic => 2,
                    HarmonyRule.Analogous => 3,
                    HarmonyRule.Triadic => 4,
                    HarmonyRule.Square => 5,
                    _ => 0,
                };
                GradientCheck.IsChecked = profile.IsGradient;
            }
            finally { _suppress = false; }

            Redraw();
            StatusText.Text = "공유 코드를 불러왔습니다: " + profile.Name;
        }
        catch { }
    }

    private void OnCancelClick(object sender, RoutedEventArgs e)
    {
        Result = null;
        DialogResult = false;
        Close();
    }

    private void OnGradientIntensityChanged(object sender, RoutedPropertyChangedEventArgs<double> e)
    {
        try
        {
            if (GradientLabel is not null)
                GradientLabel.Text = ((int)GradientSlider.Value) + "%";
            if (_suppress) return;
            Redraw();
        }
        catch { }
    }
}
