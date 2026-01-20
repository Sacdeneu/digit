using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Digit.Services;
using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Windows;
using System.Windows.Data;

namespace Digit.ViewModels;

public partial class DashboardViewModel : ObservableObject
{
    private readonly INavigationService _navigationService;
    private readonly IProjectService _projectService;
    private readonly IEditorService _editorService;

    [ObservableProperty]
    private string _title = "Projects";

    public ICollectionView ProjectsView { get; }
    
    public ObservableCollection<EditorInfo> Editors => _editorService.Editors;

    [ObservableProperty]
    private string _searchText = string.Empty;

    public DashboardViewModel(INavigationService navigationService, IProjectService projectService, IEditorService editorService)
    {
        _navigationService = navigationService;
        _projectService = projectService;
        _editorService = editorService;

        ProjectsView = CollectionViewSource.GetDefaultView(_projectService.Projects);
        ProjectsView.GroupDescriptions.Add(new PropertyGroupDescription(nameof(ProjectItem.Group)));
    }

    [RelayCommand]
    private void OpenInEditor(ProjectItem project)
    {
        // This might be tricky if we want specific editor buttons. 
        // If the command parameter is the EditorInfo, we need the project too.
        // We can use a custom object or Tuple, OR separate command.
    }
    
    [RelayCommand]
    private void OpenProjectInEditor(object[] values)
    {
         // WPF MultiBinding converter usually needed for CommandParameter
         if (values != null && values.Length == 2 && values[0] is ProjectItem project && values[1] is EditorInfo editor)
         {
             _editorService.OpenProject(project.Path, editor.Id);
         }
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

    [RelayCommand]
    private void RemoveProject(ProjectItem project)
    {
        if (project == null || project.IsAddButton) return;
        
        var result = MessageBox.Show($"Are you sure you want to remove '{project.Name}' from your list?", "Remove Project", MessageBoxButton.YesNo, MessageBoxImage.Question);
        if (result == MessageBoxResult.Yes)
        {
            _projectService.RemoveProject(project);
        }
    }
}


