using System;
using System.Globalization;
using System.Windows;
using System.Windows.Data;
using System.Windows.Media;

namespace Digit.Converters;

/// <summary>
/// Converts a boolean value to the system accent brush if true, otherwise to a default text brush.
/// </summary>
public class BoolToAccentConverter : IValueConverter
{
    public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
    {
        if (value is bool isSelected && isSelected)
        {
            return Application.Current.Resources["SystemAccentBrush"] as Brush ?? Brushes.DodgerBlue;
        }
        return Application.Current.Resources["SecondaryBrush"] as Brush ?? Brushes.Gray;
    }

    public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture)
    {
        throw new NotImplementedException();
    }
}
