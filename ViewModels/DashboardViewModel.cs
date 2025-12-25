using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Digit.Services;
using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Windows.Data;

namespace Digit.ViewModels;

public partial class DashboardViewModel : ObservableObject
{
    private readonly INavigationService _navigationService;
    private readonly IProjectService _projectService;

    [ObservableProperty]
    private string _title = "Projects";

    public ICollectionView ProjectsView { get; }

    [ObservableProperty]
    private string _searchText = string.Empty;

    public DashboardViewModel(INavigationService navigationService, IProjectService projectService)
    {
        _navigationService = navigationService;
        _projectService = projectService;

        ProjectsView = CollectionViewSource.GetDefaultView(_projectService.Projects);
        ProjectsView.GroupDescriptions.Add(new PropertyGroupDescription(nameof(ProjectItem.Group)));
    }

    [RelayCommand]
    private void OpenProject(ProjectItem project)
    {
        if (project == null) return;
        if (project.IsAddButton)
        {
            AddProject();
            return;
        }
        
        // Notify Project Service (updates Sidebar)
        _projectService.OpenProject(project);

        _navigationService.NavigateTo<RepoDetailViewModel>(vm => vm.Initialize(project.Path));
    }

    [RelayCommand]
    private void AddProject()
    {
        var dialog = new Microsoft.Win32.OpenFolderDialog
        {
            Title = "Select Git Repository",
            Multiselect = false
        };

        if (dialog.ShowDialog() == true)
        {
            string path = dialog.FolderName;
            var dirName = new System.IO.DirectoryInfo(path).Name;
            
            // For now default to "General", user can group later
            // Or we could try to prompt for group.
            _projectService.AddProject(dirName, path, "General");
        }
    }

    [RelayCommand]
    private void CreateGroup()
    {
        var dialog = new Digit.Views.NewGroupDialog();
        if (dialog.ShowDialog() == true)
        {
            if (!string.IsNullOrWhiteSpace(dialog.GroupName))
            {
                _projectService.AddGroup(dialog.GroupName);
            }
        }
    }
}


