using System;
using System.Globalization;
using System.Windows;
using System.Windows.Data;

namespace Digit.Converters;

/// <summary>
/// Converts an integer count to Visibility.Visible when it is zero (Collapsed otherwise).
/// Pass ConverterParameter="Invert" to flip the logic (Visible when non-zero).
/// </summary>
public class ZeroToVisibleConverter : IValueConverter
{
    public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
    {
        var isZero = value is int i && i == 0;
        var invert = string.Equals(parameter as string, "Invert", StringComparison.OrdinalIgnoreCase);
        var show = invert ? !isZero : isZero;
        return show ? Visibility.Visible : Visibility.Collapsed;
    }

    public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture)
    {
        throw new NotImplementedException();
    }
}
