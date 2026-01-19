using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;

namespace Digit.Views.Components;

public partial class RepoGraph : UserControl
{
    public RepoGraph()
    {
        InitializeComponent();
    }

    private void OnBranchDragDrop(object? sender, Controls.BranchDragDropEventArgs e)
    {
        if (DataContext is ViewModels.RepoDetailViewModel viewModel)
        {
            viewModel.OnBranchDragDrop(e);
        }
    }

    private void OnBranchDoubleClick(object? sender, Controls.BranchDoubleClickEventArgs e)
    {
        if (DataContext is ViewModels.RepoDetailViewModel viewModel)
        {
            viewModel.OnBranchDoubleClick(e);
        }
    }

    private void OnCommitItemClick(object sender, MouseButtonEventArgs e)
    {
        if (sender is FrameworkElement element && element.Tag is Services.CommitItem commit)
        {
            if (DataContext is ViewModels.RepoDetailViewModel viewModel)
            {
                if (viewModel.SelectedCommit?.Sha == commit.Sha)
                {
                    // Clicked the same commit that is already selected -> toggle panel
                    viewModel.IsCommitDetailOpen = !viewModel.IsCommitDetailOpen;
                }
                else
                {
                    // Select new commit (ViewModel handles opening panel)
                    viewModel.SelectedCommit = commit;
                }
            }
        }
    }
}
