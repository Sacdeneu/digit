namespace Digit.ViewModels;

public enum DiffType
{
    Context,
    Added,
    Removed,
    Header
}

public record DiffLine(DiffType Type, string Content, int? OldLineNumber, int? NewLineNumber);
