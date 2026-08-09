using System;
using System.Globalization;
using System.Windows.Data;
using System.Windows.Media;

namespace Digit.Converters;

/// <summary>
/// Maps a GitLab MR/issue state string ("opened"/"merged"/"closed") to a status color,
/// reusing the app's existing local-branch green / diff-removed red palette for consistency.
/// </summary>
public class GitLabStateToBrushConverter : IValueConverter
{
    private static readonly SolidColorBrush Opened = new((Color)ColorConverter.ConvertFromString("#107C10"));
    private static readonly SolidColorBrush Merged = new((Color)ColorConverter.ConvertFromString("#8944AB"));
    private static readonly SolidColorBrush Closed = new((Color)ColorConverter.ConvertFromString("#E06C75"));

    public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
    {
        return (value as string) switch
        {
            "merged" => Merged,
            "closed" => Closed,
            _ => Opened
        };
    }

    public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture)
    {
        throw new NotImplementedException();
    }
}
