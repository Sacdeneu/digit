using System;
using System.Globalization;
using System.Windows;
using System.Windows.Data;

namespace Digit.Converters;

/// <summary>
/// Converts a boolean value to Visibility.Collapsed if true, and Visibility.Visible if false.
/// </summary>
public class InverseBoolToVisConverter : IValueConverter
{
    public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
    {
        if (value is bool b && b)
        {
            return Visibility.Collapsed;
        }
        return Visibility.Visible;
    }

    public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture)
    {
        throw new NotImplementedException();
    }
}
