using System.Windows;
using System.Windows.Controls;

namespace Digit.Views.Components;

public partial class RepoSidebar : UserControl
{
    public RepoSidebar()
    {
        InitializeComponent();
    }

    private void OnTreeViewSelectedItemChanged(object sender, RoutedPropertyChangedEventArgs<object> e)
    {
        if (DataContext is ViewModels.RepoDetailViewModel viewModel)
        {
            viewModel.SelectedSidebarItem = e.NewValue as ViewModels.SidebarItemViewModel;
        }
    }

    private void OnTreeViewItemPreviewMouseLeftButtonDown(object sender, System.Windows.Input.MouseButtonEventArgs e)
    {
        if (e.ClickCount == 2 && sender is TreeViewItem item && item.DataContext is ViewModels.SidebarItemViewModel sidebarItem)
        {
            // Only checkout if it's a branch item (has a branch name in Tag/Title or CommandParameter)
            // SidebarItemViewModel uses CommandParameter for branch name in checkout command
            if (sidebarItem.CommandParameter is string branchName)
            {
                if (DataContext is ViewModels.RepoDetailViewModel viewModel)
                {
                    viewModel.CheckoutRefCommand.Execute(branchName);
                    e.Handled = true;
                }
            }
        }
    }
}
