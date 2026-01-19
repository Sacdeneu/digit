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
    
    private ObservableCollection<ProjectItem> _activeProjects = new();
    public ObservableCollection<ProjectItem> ActiveProjects => _activeProjects;
    
    private readonly ISettingsService _settingsService;

    public MainViewModel(INavigationService navigationService, IProjectService projectService, ISettingsService settingsService)
    {
        _navigationService = navigationService;
        _projectService = projectService;
        _settingsService = settingsService;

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

        if (_activeProjects.Contains(project))
        {
            _activeProjects.Remove(project);
            
            // If we closed the currently viewed project (or if it was the only one), go to dashboard
            // Simply consistency check: if we are viewing a RepoDetailViewModel and its path matches the closed project
            if (_navigationService.CurrentViewModel is RepoDetailViewModel repoVm && repoVm.RepoPath == project.Path) 
            {
                 // Ideally RepoDetailViewModel exposes Path publicly. Let's assume we check against Settings or just safer to go Dashboard if list empty or closed active.
                 // For now, if we close a project, let's just go to Dashboard to be safe, or stay if it wasn't the active one.
                 // Actually the user probably wants to close it and stay where they are unless they closed the current one.
                 // Simplified: If closed, go Dashboard.
                 _navigationService.NavigateTo<DashboardViewModel>();
            }
        }
    }

    [RelayCommand]
    private void OpenSettings()
    {
        _navigationService.NavigateTo<SettingsViewModel>();
    }
}
