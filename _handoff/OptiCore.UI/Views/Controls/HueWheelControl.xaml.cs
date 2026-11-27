using System;
using System.Windows;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using OptiCore.Services.Themes;

namespace OptiCore.UI.Views.Controls;

/// <summary>
/// [v3.1.0] 원형 색상환 컨트롤.
/// 각도 = Hue (0~360), 중심 거리 = Saturation (0~100).
/// WriteableBitmap으로 한 번만 렌더링, 마우스 클릭/드래그로 값 변경.
/// </summary>
public sealed class HueWheelControl : FrameworkElement
{
    private const int WheelSize = 180;
    private WriteableBitmap? _wheelBitmap;

    private double _hue = 262.0;
    private double _sat = 83.0;

    /// <summary>값 변경 시 발화.</summary>
    public event EventHandler? HueSatChanged;

    public double Hue
    {
        get => _hue;
        set { _hue = ((value % 360) + 360) % 360; InvalidateVisual(); }
    }

    public double Saturation
    {
        get => _sat;
        set { _sat = Math.Clamp(value, 0, 100); InvalidateVisual(); }
    }

    public HueWheelControl()
    {
        Width = WheelSize;
        Height = WheelSize;
        Cursor = Cursors.Cross;
        SnapsToDevicePixels = true;
    }

    protected override void OnRender(DrawingContext dc)
    {
        base.OnRender(dc);
        try
        {
            if (_wheelBitmap is null) _wheelBitmap = BuildWheel();

            double w = ActualWidth > 0 ? ActualWidth : WheelSize;
            double h = ActualHeight > 0 ? ActualHeight : WheelSize;
            dc.DrawImage(_wheelBitmap, new Rect(0, 0, w, h));

            // 커서 위치 계산
            double cx = w / 2.0;
            double cy = h / 2.0;
            double radius = Math.Min(w, h) / 2.0 - 2;
            double rad = _hue * Math.PI / 180.0;
            double dist = (_sat / 100.0) * radius;
            double px = cx + dist * Math.Cos(rad);
            double py = cy + dist * Math.Sin(rad);

            var outer = new Pen(Brushes.White, 2);
            var inner = new Pen(Brushes.Black, 1);
            dc.DrawEllipse(null, outer, new Point(px, py), 7, 7);
            dc.DrawEllipse(null, inner, new Point(px, py), 7, 7);
        }
        catch { }
    }

    private static WriteableBitmap BuildWheel()
    {
        var bmp = new WriteableBitmap(WheelSize, WheelSize, 96, 96, PixelFormats.Bgra32, null);
        int stride = WheelSize * 4;
        byte[] pixels = new byte[WheelSize * WheelSize * 4];
        double cx = WheelSize / 2.0;
        double cy = WheelSize / 2.0;
        double radius = Math.Min(cx, cy) - 2;

        for (int y = 0; y < WheelSize; y++)
        {
            for (int x = 0; x < WheelSize; x++)
            {
                double dx = x - cx;
                double dy = y - cy;
                double dist = Math.Sqrt(dx * dx + dy * dy);
                int idx = (y * WheelSize + x) * 4;

                if (dist > radius)
                {
                    pixels[idx + 0] = 0;
                    pixels[idx + 1] = 0;
                    pixels[idx + 2] = 0;
                    pixels[idx + 3] = 0;
                    continue;
                }

                double angle = Math.Atan2(dy, dx) * 180.0 / Math.PI;
                if (angle < 0) angle += 360;
                double sat = (dist / radius) * 100.0;

                var rgb = ColorHarmonyEngine.HsvToRgb(new ColorHarmonyEngine.Hsv(angle, sat, 100.0));

                // 반지름 가장자리 부드러운 알파
                byte alpha = 255;
                if (dist > radius - 1.0) alpha = (byte)Math.Max(0, (int)((radius - dist) * 255));

                pixels[idx + 0] = rgb.B;
                pixels[idx + 1] = rgb.G;
                pixels[idx + 2] = rgb.R;
                pixels[idx + 3] = alpha;
            }
        }
        bmp.WritePixels(new Int32Rect(0, 0, WheelSize, WheelSize), pixels, stride, 0);
        bmp.Freeze();
        return bmp;
    }

    protected override void OnMouseLeftButtonDown(MouseButtonEventArgs e)
    {
        base.OnMouseLeftButtonDown(e);
        CaptureMouse();
        UpdateFromMouse(e);
    }

    protected override void OnMouseMove(MouseEventArgs e)
    {
        base.OnMouseMove(e);
        if (IsMouseCaptured) UpdateFromMouse(e);
    }

    protected override void OnMouseLeftButtonUp(MouseButtonEventArgs e)
    {
        base.OnMouseLeftButtonUp(e);
        ReleaseMouseCapture();
    }

    private void UpdateFromMouse(MouseEventArgs e)
    {
        try
        {
            var pt = e.GetPosition(this);
            double w = ActualWidth > 0 ? ActualWidth : WheelSize;
            double h = ActualHeight > 0 ? ActualHeight : WheelSize;
            double cx = w / 2.0;
            double cy = h / 2.0;
            double radius = Math.Min(cx, cy) - 2;
            if (radius <= 0) return;

            double dx = pt.X - cx;
            double dy = pt.Y - cy;
            double dist = Math.Sqrt(dx * dx + dy * dy);
            double angle = Math.Atan2(dy, dx) * 180.0 / Math.PI;
            if (angle < 0) angle += 360;

            _hue = angle;
            _sat = Math.Clamp((dist / radius) * 100.0, 0, 100);
            InvalidateVisual();
            HueSatChanged?.Invoke(this, EventArgs.Empty);
        }
        catch { }
    }
}
