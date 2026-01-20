using System;
using System.Globalization;
using System.Windows.Data;

namespace Digit.Converters;

/// <summary>
/// Converter that compares two objects for equality.
/// Returns true if both objects are equal, false otherwise.
/// </summary>
public class ObjectEqualityConverter : IMultiValueConverter, IValueConverter
{
    /// <summary>
    /// Converts two objects by comparing them for equality.
    /// </summary>
    /// <param name="values">Array containing two objects to compare.</param>
    /// <param name="targetType">Target type (not used).</param>
    /// <param name="parameter">Parameter (not used).</param>
    /// <param name="culture">Culture info (not used).</param>
    /// <returns>True if objects are equal, false otherwise.</returns>
    public object Convert(object[] values, Type targetType, object parameter, CultureInfo culture)
    {
        if (values == null || values.Length < 2)
            return false;

        return Equals(values[0], values[1]);
    }

    /// <summary>
    /// Not implemented - this converter is one-way only.
    /// </summary>
    public object[] ConvertBack(object value, Type[] targetTypes, object parameter, CultureInfo culture)
    {
        throw new NotImplementedException();
    }

    /// <summary>
    /// Compares the bound value with the converter parameter.
    /// </summary>
    public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
    {
        return Equals(value, parameter);
    }

    /// <summary>
    /// Not implemented.
    /// </summary>
    public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture)
    {
        throw new NotImplementedException();
    }
}
