using System;
using System.Globalization;
using System.Windows.Data;
using System.Windows.Media;

namespace NguyenDongBrowserOptimizer.Converters;

public class StatusToBrushConverter : IValueConverter
{
    public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
    {
        var text = value?.ToString()?.ToUpperInvariant() ?? "DEF";
        return text switch
        {
            "ON" or "128M" => new SolidColorBrush(Color.FromRgb(52, 211, 153)),   // Green
            "OFF"          => new SolidColorBrush(Color.FromRgb(251, 191, 36)),   // Yellow
            _              => new SolidColorBrush(Color.FromRgb(148, 163, 184))   // Muted Gray
        };
    }

    public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture)
        => throw new NotSupportedException();
}
