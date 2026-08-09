using System;
using System.Globalization;
using System.Windows.Data;

namespace Digit.Converters;

/// <summary>Inverts a boolean value (bool -&gt; bool), e.g. for IsEnabled bindings where
/// InverseBoolToVisConverter (bool -&gt; Visibility) does not apply.</summary>
public class InverseBoolConverter : IValueConverter
{
    public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
    {
        return value is bool b ? !b : true;
    }

    public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture)
    {
        return value is bool b ? !b : true;
    }
}
