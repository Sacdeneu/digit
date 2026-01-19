using Digit.Services;

namespace Digit.Controls;

public class BranchDoubleClickEventArgs : EventArgs
{
    public CommitItem Commit { get; set; } = null!;
}
