using System;
using System.Globalization;
using System.Windows.Data;
using System.Windows.Media;

namespace Digit.Converters;

/// <summary>
/// Converts a hex color string (as returned by the GitLab API for labels, e.g. "#428BCA")
/// into a SolidColorBrush. WPF's built-in BrushConverter only applies to literal XAML
/// attribute values, not data-bound strings, so this is needed for label chip coloring.
/// </summary>
public class HexColorToBrushConverter : IValueConverter
{
    public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
    {
        if (value is string hex && !string.IsNullOrWhiteSpace(hex))
        {
            try
            {
                return new SolidColorBrush((Color)ColorConverter.ConvertFromString(hex));
            }
            catch { }
        }
        return new SolidColorBrush(Color.FromRgb(0x42, 0x8B, 0xCA));
    }

    public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture)
    {
        throw new NotImplementedException();
    }
}
