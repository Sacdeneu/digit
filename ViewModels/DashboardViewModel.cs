using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Digit.Services;
using Digit.Services.GitLab;
using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Linq;
using System.Windows;
using System.Windows.Data;

namespace Digit.ViewModels;

public partial class DashboardViewModel : ObservableObject
{
    private readonly INavigationService _navigationService;
    private readonly IProjectService _projectService;
    private readonly IEditorService _editorService;
    private readonly IGitLabConnectionStore _connectionStore;
    private readonly IGitLabService _gitLabService;

    [ObservableProperty]
    private string _title = "Projects";

    public ICollectionView ProjectsView { get; }

    public ObservableCollection<EditorInfo> Editors => _editorService.Editors;

    [ObservableProperty]
    private string _searchText = string.Empty;

    public DashboardViewModel(INavigationService navigationService, IProjectService projectService, IEditorService editorService, IGitLabConnectionStore connectionStore, IGitLabService gitLabService)
    {
        _navigationService = navigationService;
        _projectService = projectService;
        _editorService = editorService;
        _connectionStore = connectionStore;
        _gitLabService = gitLabService;

        ProjectsView = CollectionViewSource.GetDefaultView(_projectService.Projects);
        ProjectsView.GroupDescriptions.Add(new PropertyGroupDescription(nameof(ProjectItem.Group)));

        _ = RefreshGitLabStatsAsync();
    }

    private async Task RefreshGitLabStatsAsync()
    {
        var linkedProjects = _projectService.Projects.Where(p => p.IsGitLabLinked).ToList();
        var tasks = linkedProjects.Select(async project =>
        {
            var connection = _connectionStore.FindById(project.GitLabConnectionId);
            if (connection == null) return;
            try
            {
                var mrs = await _gitLabService.GetMergeRequestsAsync(connection, project.GitLabProjectPath!, state: "opened");
                project.GitLabOpenMergeRequestCount = mrs.Count;
            }
            catch { /* Connection may be offline/misconfigured - leave count as-is */ }

            try
            {
                var issues = await _gitLabService.GetIssuesAsync(connection, project.GitLabProjectPath!, state: "opened");
                project.GitLabOpenIssueCount = issues.Count;
            }
            catch { }
        });
        await Task.WhenAll(tasks);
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

    [ObservableProperty]
    private bool _isLoading = false;

    [RelayCommand]
    private async Task OpenProject(ProjectItem project) // Changed to async Task for RelayCommand
    {
        if (project == null) return;
        if (project.IsAddButton)
        {
            AddProject(project);
            return;
        }
        
        IsLoading = true;
        await Task.Delay(50); // Ensure UI renders the loader logic

        try
        {
            // Notify Project Service (updates Sidebar)
            _projectService.OpenProject(project);

            // Navigate (Synchronous initialize will invoke here)
            // We use Task.Run to offload if Initialize was purely data, but since it updates UI
            // we keep it on UI thread but at least we showed the loader.
            // If Initialize takes too long, we might want to make it async later.
            _navigationService.NavigateTo<RepoDetailViewModel>(vm => vm.Initialize(project.Path));
        }
        finally
        {
            IsLoading = false;
        }
    }

    [RelayCommand]
    private void AddProject(ProjectItem context)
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
            
            // Use group from context (button clicked) or default to null (ungrouped)
            string? targetGroup = context?.Group;
            _projectService.AddProject(dirName, path, targetGroup);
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
    private void RemoveGroup(object groupName)
    {
        // GroupName might be CollectionViewGroup or string
        string name = groupName is CollectionViewGroup cvg ? cvg.Name.ToString() : groupName?.ToString();

        if (string.IsNullOrEmpty(name)) return;

        var result = MessageBox.Show($"Are you sure you want to remove the group '{name}' and all its projects?", "Remove Group", MessageBoxButton.YesNo, MessageBoxImage.Warning);
        if (result == MessageBoxResult.Yes)
        {
            _projectService.RemoveGroup(name);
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


