using System;
using System.Globalization;
using System.Windows;
using System.Windows.Data;
using System.Windows.Media;

namespace OptiCore.UI.Converters;

/// <summary>
/// [v3.3.0] string 아이콘 키(예: "IconDashboard") → Geometry 변환.
/// VectorIcons.xaml 리소스에서 키를 찾아 반환한다.
/// [v3.3.0 fix] PathGeometry → Geometry (WPF XAML 파서가 StreamGeometry로 최적화함).
/// </summary>
public sealed class VectorIconConverter : IValueConverter
{
    public object? Convert(object? value, Type targetType, object? parameter, CultureInfo culture)
    {
        if (value is not string key || string.IsNullOrWhiteSpace(key))
            return null;

        try
        {
            return Application.Current?.Resources[key] as Geometry;
        }
        catch
        {
            return null;
        }
    }

    public object? ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture)
        => throw new NotImplementedException();
}
