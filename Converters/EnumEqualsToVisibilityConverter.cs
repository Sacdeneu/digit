using System;
using System.Globalization;
using System.Windows;
using System.Windows.Data;

namespace Digit.Converters;

/// <summary>Returns Visibility.Visible when the bound value equals ConverterParameter, Collapsed otherwise.
/// Unlike ObjectEqualityConverter (which returns bool and is meant for DataTrigger.Value comparisons),
/// this is safe to bind directly to a Visibility property.</summary>
public class EnumEqualsToVisibilityConverter : IValueConverter
{
    public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
    {
        return Equals(value, parameter) ? Visibility.Visible : Visibility.Collapsed;
    }

    public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture)
    {
        throw new NotImplementedException();
    }
}
