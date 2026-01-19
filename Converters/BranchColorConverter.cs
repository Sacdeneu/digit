using System;
using System.Globalization;
using System.Windows.Data;
using System.Windows.Media;
using Digit.Services;

namespace Digit.Converters;

public class BranchColorConverter : IValueConverter
{
    private static readonly Color[] BranchColors = new[]
    {
        Color.FromRgb(0x1E, 0x90, 0xFF), // DodgerBlue
        Color.FromRgb(0x3C, 0xB3, 0x71), // MediumSeaGreen
        Color.FromRgb(0xFF, 0x8C, 0x00), // DarkOrange
        Color.FromRgb(0xBA, 0x55, 0xD3), // MediumOrchid
        Color.FromRgb(0xFF, 0x69, 0xB4), // HotPink
        Color.FromRgb(0xFF, 0xD7, 0x00)  // Gold
    };

    public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
    {
        if (value is int colorIndex)
        {
            return BranchColors[colorIndex % BranchColors.Length];
        }
        return Colors.Gray;
    }

    public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture)
    {
        throw new NotImplementedException();
    }
}
