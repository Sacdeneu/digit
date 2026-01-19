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
}
