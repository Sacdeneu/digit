using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using Digit.Services;
using System.Linq;

namespace Digit.Views.Components;

public partial class RepoGraph : UserControl
{
    public RepoGraph()
    {
        InitializeComponent();
        this.MouseLeftButtonUp += OnRepoGraphMouseLeftButtonUp;
        this.MouseMove += OnRepoGraphMouseMove;
    }

    private bool _isPseudoDragging;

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
        if (sender is FrameworkElement element && element.Tag is CommitItem commit)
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

    private void OnBadgeMouseEnter(object sender, MouseEventArgs e)
    {
        if (sender is FrameworkElement element && element.Tag is GitRef gitRef)
        {
            if (DataContext is ViewModels.RepoDetailViewModel viewModel)
            {
                viewModel.HighlightedBranchName = gitRef.Name;
            }
        }
    }

    private void OnCommitRowMouseEnter(object sender, MouseEventArgs e)
    {
        if (sender is FrameworkElement element && element.Tag is Digit.Services.CommitItem commit)
        {
            if (DataContext is ViewModels.RepoDetailViewModel viewModel)
            {
                viewModel.HoveredCommit = commit;
                
                // 1. Try explicit branch
                var firstBranch = commit.Refs.FirstOrDefault(r => r.Type == Digit.Services.RefType.Branch || r.Type == Digit.Services.RefType.RemoteBranch);
                if (firstBranch != null)
                {
                    viewModel.HighlightedBranchName = firstBranch.Name;
                }
                else if (viewModel.GraphData != null)
                {
                    // 2. Infer from lane
                    var node = viewModel.GraphData.Nodes.FirstOrDefault(n => n.Commit.Sha == commit.Sha);
                    if (node != null)
                    {
                        // Find the tip of this lane that has a branch ref
                        var laneNode = viewModel.GraphData.Nodes.FirstOrDefault(n => n.Lane == node.Lane && n.Commit.Refs.Any(r => r.Type == Digit.Services.RefType.Branch || r.Type == Digit.Services.RefType.RemoteBranch));
                        if (laneNode != null)
                        {
                            var br = laneNode.Commit.Refs.First(r => r.Type == Digit.Services.RefType.Branch || r.Type == Digit.Services.RefType.RemoteBranch);
                            viewModel.HighlightedBranchName = br.Name;
                        }
                    }
                }
            }
        }
    }

    private void OnCommitRowMouseLeave(object sender, MouseEventArgs e)
    {
        if (DataContext is ViewModels.RepoDetailViewModel viewModel)
        {
            viewModel.HoveredCommit = null;
            viewModel.HighlightedBranchName = null;
        }
    }

    private void OnBadgeMouseLeave(object sender, MouseEventArgs e)
    {
        if (DataContext is ViewModels.RepoDetailViewModel viewModel)
        {
            viewModel.HighlightedBranchName = null;
        }
    }

    private Point _dragStartPoint;

    private void OnBadgePreviewMouseLeftButtonDown(object sender, MouseButtonEventArgs e)
    {
        _dragStartPoint = e.GetPosition(this);

        // Check for double-click to checkout
        if (e.ClickCount == 2 && sender is FrameworkElement element && element.DataContext is Digit.Services.GitRef gitRef)
        {
            if (DataContext is ViewModels.RepoDetailViewModel viewModel)
            {
                viewModel.CheckoutRefCommand.Execute(gitRef.Name);
                e.Handled = true;
            }
        }
    }

    private void OnBadgePreviewMouseMove(object sender, MouseEventArgs e)
    {
        if (e.LeftButton == MouseButtonState.Pressed && !_isPseudoDragging)
        {
            Point mousePos = e.GetPosition(this);
            Vector diff = _dragStartPoint - mousePos;

            if (Math.Abs(diff.X) > SystemParameters.MinimumHorizontalDragDistance ||
                Math.Abs(diff.Y) > SystemParameters.MinimumVerticalDragDistance)
            {
                if (sender is FrameworkElement element && element.Tag is GitRef gitRef)
                {
                    _isPseudoDragging = true;
                    if (DataContext is ViewModels.RepoDetailViewModel viewModel)
                    {
                        viewModel.DraggingRef = gitRef;
                        
                        // Find the CommitItem (which is the DataContext of the item container)
                        // The badge is inside an ItemsControl for 'Refs', which is inside the grid for 'CommitItem'
                        var commitGrid = FindParent<Grid>(element, g => g.Tag is CommitItem);
                        viewModel.DraggingSourceCommit = commitGrid?.Tag as CommitItem;
                        
                        viewModel.DragPosition = e.GetPosition(DragGhostCanvas);
                        
                        // Cross-highlight the branch being dragged
                        viewModel.HighlightedBranchName = gitRef.Name;
                    }
                    Mouse.Capture(this); // Capture mouse to the whole control for smooth dragging
                }
            }
        }
    }

    private void OnRepoGraphMouseMove(object sender, MouseEventArgs e)
    {
        if (_isPseudoDragging && DataContext is ViewModels.RepoDetailViewModel viewModel)
        {
            viewModel.DragPosition = e.GetPosition(DragGhostCanvas);
        }
    }

    private void OnRepoGraphMouseLeftButtonUp(object sender, MouseButtonEventArgs e)
    {
        if (_isPseudoDragging)
        {
            _isPseudoDragging = false;
            ReleaseMouseCapture();

            if (DataContext is ViewModels.RepoDetailViewModel viewModel)
            {
                var sourceRef = viewModel.DraggingRef;
                var sourceCommit = viewModel.DraggingSourceCommit;
                
                CommitItem? targetCommitNode = null;

                // 1. Check GitGraphControl
                var graphControl = FindVisualChild<Controls.GitGraphControl>(this);
                if (graphControl != null)
                {
                    var posInGraph = e.GetPosition(graphControl);
                    var targetNode = graphControl.GetNodeAt(posInGraph);
                    if (targetNode != null) targetCommitNode = targetNode.Commit;
                }

                // 2. If no graph node, check if we dropped on a commit row
                if (targetCommitNode == null)
                {
                    var hit = InputHitTest(e.GetPosition(this)) as DependencyObject;
                    if (hit != null)
                    {
                        var commitGrid = FindParent<Grid>(hit, g => g.Tag is CommitItem);
                        targetCommitNode = commitGrid?.Tag as CommitItem;
                    }
                }
                
                if (targetCommitNode != null && sourceCommit != null && sourceRef != null)
                {
                    // Trigger drag-and-drop logic
                    viewModel.OnBranchDragDrop(new Controls.BranchDragDropEventArgs
                    {
                        SourceCommit = sourceCommit,
                        TargetCommit = targetCommitNode,
                        Position = e.GetPosition(this)
                    });
                }

                viewModel.DraggingRef = null;
                viewModel.DraggingSourceCommit = null;
                viewModel.HighlightedBranchName = null;
            }
        }
    }

    private T? FindParent<T>(DependencyObject child, Func<T, bool>? predicate = null) where T : DependencyObject
    {
        DependencyObject parentObject = System.Windows.Media.VisualTreeHelper.GetParent(child);
        if (parentObject == null) return null;

        if (parentObject is T parent && (predicate == null || predicate(parent)))
            return parent;
        
        return FindParent<T>(parentObject, predicate);
    }

    private T? FindVisualChild<T>(DependencyObject obj) where T : DependencyObject
    {
        for (int i = 0; i < System.Windows.Media.VisualTreeHelper.GetChildrenCount(obj); i++)
        {
            DependencyObject child = System.Windows.Media.VisualTreeHelper.GetChild(obj, i);
            if (child != null && child is T t) return t;
            T? childOfChild = FindVisualChild<T>(child);
            if (childOfChild != null) return childOfChild;
        }
        return null;
    }
}
