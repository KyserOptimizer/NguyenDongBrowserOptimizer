using System;
using System.Globalization;
using System.Windows.Data;
using System.Windows.Media;

namespace NguyenDongBrowserOptimizer.Converters;

public class StatusToColorConverter : IValueConverter
{
    private static readonly SolidColorBrush Green = new((Color)ColorConverter.ConvertFromString("#34D399"));
    private static readonly SolidColorBrush Cyan = new((Color)ColorConverter.ConvertFromString("#22D3EE"));
    private static readonly SolidColorBrush Amber = new((Color)ColorConverter.ConvertFromString("#FBBF24"));
    private static readonly SolidColorBrush Red = new((Color)ColorConverter.ConvertFromString("#F87171"));
    private static readonly SolidColorBrush Rose = new((Color)ColorConverter.ConvertFromString("#FB7185"));
    private static readonly SolidColorBrush Muted = new((Color)ColorConverter.ConvertFromString("#64748B"));

    public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
    {
        var text = value?.ToString() ?? string.Empty;
        var mode = parameter?.ToString() ?? string.Empty;

        return mode switch
        {
            "INSTALL" => text == "CÓ SẴN" ? Green : Muted,
            "STARTUP" => text == "SẠCH" ? Green : (text == "CÓ" ? Red : Muted),
            "BG"      => text == "TẮT" ? Amber : (text == "BẬT" ? Green : Muted),
            "MEM"     => text == "BẬT" ? Green : (text == "TẮT" ? Red : Muted),
            "AI"      => text == "TẮT" ? Green : Muted,
            "QUIC"    => text == "TẮT" ? Cyan : Muted,
            "CAP"     => text == "128M" ? Cyan : Muted,
            "HW"      => text == "BẬT" ? Cyan : (text == "TẮT" ? Amber : Muted),
            "PRIO"    => text == "THẤP" ? Cyan : (text == "TB" ? Amber : Muted),
            "EXT"     => text == "NGHI VẤN" ? Rose : (text == "NẶNG" ? Amber : Green),
            "STORAGE" => text == "RẤT NẶNG" ? Red : (text == "NẶNG" ? Amber : Green),
            _         => Muted
        };
    }

    public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture)
        => throw new NotImplementedException();
}