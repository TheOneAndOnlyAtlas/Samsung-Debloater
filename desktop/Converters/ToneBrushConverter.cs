using System.Globalization;
using Avalonia.Data.Converters;
using Avalonia.Media;

namespace UniversalSamsungDebloater.Converters;

public sealed class RiskBrushConverter : IValueConverter
{
    public object Convert(object? value, Type targetType, object? parameter, CultureInfo culture) =>
        value?.ToString() switch
        {
            "Low" => Brush.Parse("#22674F"),
            "Medium" => Brush.Parse("#3E4FA5"),
            "High" => Brush.Parse("#7F4C13"),
            "Critical" => Brush.Parse("#A8324B"),
            _ => Brush.Parse("#4A5870")
        };

    public object ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture) =>
        throw new NotSupportedException();
}

public sealed class RiskSurfaceConverter : IValueConverter
{
    public object Convert(object? value, Type targetType, object? parameter, CultureInfo culture) =>
        value?.ToString() switch
        {
            "Low" => Brush.Parse("#E6F5EC"),
            "Medium" => Brush.Parse("#EEF0FF"),
            "High" => Brush.Parse("#FEF1DA"),
            "Critical" => Brush.Parse("#FCE9EE"),
            _ => Brush.Parse("#EAEFF6")
        };

    public object ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture) =>
        throw new NotSupportedException();
}

public sealed class StatusBrushConverter : IValueConverter
{
    public object Convert(object? value, Type targetType, object? parameter, CultureInfo culture) =>
        value?.ToString() switch
        {
            "Success" => Brush.Parse("#22674F"),
            "Warning" => Brush.Parse("#865318"),
            "Error" => Brush.Parse("#A8324B"),
            _ => Brush.Parse("#52627B")
        };

    public object ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture) =>
        throw new NotSupportedException();
}
