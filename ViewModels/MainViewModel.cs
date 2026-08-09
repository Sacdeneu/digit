using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Digit.Services;
using System.Collections.ObjectModel;

namespace Digit.ViewModels;

/// <summary>
/// Main view model hosting the application shell.
/// </summary>
public partial class MainViewModel : ObservableObject
{
    private readonly INavigationService _navigationService;
    private readonly IProjectService _projectService;

    [ObservableProperty]
    private object _currentView;

    public ObservableCollection<ProjectItem> ActiveProjects => _projectService.ActiveProjects;

    private readonly ISettingsService _settingsService;

    [ObservableProperty]
    private bool _showMergeRequestsNav;

    [ObservableProperty]
    private bool _showIssuesNav;

    public MainViewModel(INavigationService navigationService, IProjectService projectService, ISettingsService settingsService)
    {
        _navigationService = navigationService;
        _projectService = projectService;
        _settingsService = settingsService;

        _showMergeRequestsNav = _settingsService.ShowMergeRequestsNav;
        _showIssuesNav = _settingsService.ShowIssuesNav;
        _settingsService.SettingsChanged += () =>
        {
            ShowMergeRequestsNav = _settingsService.ShowMergeRequestsNav;
            ShowIssuesNav = _settingsService.ShowIssuesNav;
        };

        _navigationService.CurrentViewModelChanged += OnCurrentViewChanged;

        // Initial View
        if (_settingsService.OpenLastProject && !string.IsNullOrEmpty(_settingsService.LastProjectPath))
        {
             var proj = _projectService.Projects.FirstOrDefault(p => p.Path == _settingsService.LastProjectPath);
             if (proj != null)
             {
                 if (!_projectService.ActiveProjects.Contains(proj))
                 {
                     _projectService.ActiveProjects.Add(proj);
                 }
                 _navigationService.NavigateTo<RepoDetailViewModel>(vm => vm.Initialize(proj.Path));
             }
             else
             {
                 _navigationService.NavigateTo<DashboardViewModel>();
             }
        }
        else
        {
            _navigationService.NavigateTo<DashboardViewModel>();
        }
    }

    private void OnCurrentViewChanged()
    {
        CurrentView = _navigationService.CurrentViewModel;
    }
    
    [RelayCommand]
    private void OpenProject(ProjectItem project)
    {
        // Navigate to existing active project
         _navigationService.NavigateTo<RepoDetailViewModel>(vm => vm.Initialize(project.Path));
    }
    
    [RelayCommand]
    private void NavigateHome()
    {
         _navigationService.NavigateTo<DashboardViewModel>();
    }

    [RelayCommand]
    private void CloseProject(ProjectItem project)
    {
        if (project == null) return;

        if (ActiveProjects.Contains(project))
        {
            _projectService.CloseProject(project); // Use service to close
            
            // If we closed the currently viewed project, go back home
            if (_navigationService.CurrentViewModel is RepoDetailViewModel repoVm && repoVm.RepoPath == project.Path) 
            {
                _navigationService.NavigateTo<DashboardViewModel>();
            }
        }
    }

    [RelayCommand]
    private void OpenSettings()
    {
        _navigationService.NavigateTo<SettingsViewModel>();
    }

    [RelayCommand]
    private void NavigateToGlobalMergeRequests()
    {
        _navigationService.NavigateTo<GitLab.GlobalMergeRequestsViewModel>();
    }

    [RelayCommand]
    private void NavigateToGlobalIssues()
    {
        _navigationService.NavigateTo<GitLab.GlobalIssuesViewModel>();
    }
}
