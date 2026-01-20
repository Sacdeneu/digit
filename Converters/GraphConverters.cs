using System;
using System.Globalization;
using System.Linq;
using System.Windows;
using System.Windows.Data;
using System.Windows.Media;
using Digit.Services;

namespace Digit.Converters;

/// <summary>
/// Returns Visibility.Visible if the commit is part of the highlighted branch's path 
/// (same lane) and doesn't already have an explicit badge for it.
/// </summary>
public class IsCommitOnHighlightedBranchConverter : IMultiValueConverter
{
    public object Convert(object[] values, Type targetType, object parameter, CultureInfo culture)
    {
        if (values.Length < 4 || 
            values[0] is not CommitItem commit || 
            values[1] is not GraphData graphData || 
            values[2] is not string highlightedBranchName ||
            string.IsNullOrEmpty(highlightedBranchName) ||
            values[3] is not CommitItem hoveredCommit)
        {
            return false;
        }

        // 1. Only show if this is the hovered commit row
        if (commit.Sha != hoveredCommit.Sha)
        {
            return false;
        }

        // 2. If this specific commit has ANY branch refs, we don't show a ghost badge
        if (commit.Refs.Any(r => r.Type == RefType.Branch || r.Type == RefType.RemoteBranch))
        {
            return false;
        }

        // 3. Find the tip of the highlighted branch
        var tipNode = graphData.Nodes.FirstOrDefault(n => n.Commit.Refs.Any(r => r.Name == highlightedBranchName));
        if (tipNode == null) return false;

        // 4. Find this commit's node
        var commitNode = graphData.Nodes.FirstOrDefault(n => n.Commit.Sha == commit.Sha);
        if (commitNode == null) return false;

        // 5. Show ghost if on the same lane
        return commitNode.Lane == tipNode.Lane;
    }

    public object[] ConvertBack(object value, Type[] targetTypes, object parameter, CultureInfo culture) => throw new NotImplementedException();
}

/// <summary>
/// Returns the color of the branch based on its lane index in the graph data.
/// </summary>
public class BranchToColorConverter : IMultiValueConverter
{
    private static readonly SolidColorBrush[] BranchBrushes = new[]
    {
        new SolidColorBrush(Color.FromRgb(0x1E, 0x90, 0xFF)), // DodgerBlue
        new SolidColorBrush(Color.FromRgb(0x3C, 0xB3, 0x71)), // MediumSeaGreen
        new SolidColorBrush(Color.FromRgb(0xFF, 0x8C, 0x00)), // DarkOrange
        new SolidColorBrush(Color.FromRgb(0xBA, 0x55, 0xD3)), // MediumOrchid
        new SolidColorBrush(Color.FromRgb(0xFF, 0x69, 0xB4)), // HotPink
        new SolidColorBrush(Color.FromRgb(0xFF, 0xD7, 0x00))  // Gold
    };

    public object Convert(object[] values, Type targetType, object parameter, CultureInfo culture)
    {
        if (values.Length < 2 || 
            values[0] is not string branchName || 
            values[1] is not GraphData graphData ||
            string.IsNullOrEmpty(branchName))
        {
            return Brushes.Gray;
        }

        var tipNode = graphData.Nodes.FirstOrDefault(n => n.Commit.Refs.Any(r => r.Name == branchName));
        if (tipNode != null)
        {
            return BranchBrushes[tipNode.ColorIndex % BranchBrushes.Length];
        }

        return Brushes.Gray;
    }

    public object[] ConvertBack(object value, Type[] targetTypes, object parameter, CultureInfo culture) => throw new NotImplementedException();
}

/// <summary>
/// Returns a brush with low opacity based on the branch's lane color.
/// </summary>
public class BranchToAlphaColorConverter : IMultiValueConverter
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

    public object Convert(object[] values, Type targetType, object parameter, CultureInfo culture)
    {
        if (values.Length < 2 || 
            values[0] is not string branchName || 
            values[1] is not GraphData graphData ||
            string.IsNullOrEmpty(branchName))
        {
            return Brushes.Transparent;
        }

        var tipNode = graphData.Nodes.FirstOrDefault(n => n.Commit.Refs.Any(r => r.Name == branchName));
        if (tipNode != null)
        {
            var color = BranchColors[tipNode.ColorIndex % BranchColors.Length];
            return new SolidColorBrush(Color.FromArgb(26, color.R, color.G, color.B)); // ~10% opacity
        }

        return Brushes.Transparent;
    }

    public object[] ConvertBack(object value, Type[] targetTypes, object parameter, CultureInfo culture) => throw new NotImplementedException();
}
