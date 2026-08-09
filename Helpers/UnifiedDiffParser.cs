using Digit.ViewModels;

namespace Digit.Helpers;

/// <summary>
/// Parses raw unified-diff text into a flat line list. Shared between local `git diff` output
/// (which is prefixed by 4 header lines: diff/index/---/+++) and GitLab API per-file diffs
/// (which start directly at the first @@ hunk, no header lines to skip).
/// </summary>
public static class UnifiedDiffParser
{
    public static List<DiffLine> Parse(string diff, int skipLines = 0)
    {
        var result = new List<DiffLine>();
        if (string.IsNullOrEmpty(diff)) return result;

        var allLines = diff.Split('\n');
        var lines = skipLines > 0 ? allLines.Skip(skipLines).ToArray() : allLines;

        int oldLine = 0;
        int newLine = 0;

        foreach (var line in lines)
        {
            if (line.StartsWith("@@"))
            {
                result.Add(new DiffLine(DiffType.Header, line, null, null));

                try
                {
                    var parts = line.Split(' ');
                    if (parts.Length >= 3)
                    {
                        var oldPart = parts[1].Substring(1).Split(',')[0];
                        var newPart = parts[2].Substring(1).Split(',')[0];
                        oldLine = int.Parse(oldPart);
                        newLine = int.Parse(newPart);
                    }
                }
                catch { }
            }
            else if (line.StartsWith("+") && !line.StartsWith("+++"))
            {
                result.Add(new DiffLine(DiffType.Added, line, null, newLine++));
            }
            else if (line.StartsWith("-") && !line.StartsWith("---"))
            {
                result.Add(new DiffLine(DiffType.Removed, line, oldLine++, null));
            }
            else
            {
                result.Add(new DiffLine(DiffType.Context, line, oldLine++, newLine++));
            }
        }

        return result;
    }
}
