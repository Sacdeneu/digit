using System.Windows;
using Digit.Services;

namespace Digit.Controls;

public class BranchDragDropEventArgs : EventArgs
{
    public CommitItem SourceCommit { get; set; } = null!;
    public CommitItem TargetCommit { get; set; } = null!;
    public Point Position { get; set; }
}
