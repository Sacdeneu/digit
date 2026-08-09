using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Linq;
using System.Windows.Data;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Digit.Services;
using Digit.Services.GitLab;

namespace Digit.ViewModels.GitLab;

public partial class GlobalIssuesViewModel : ObservableObject
{
    private readonly INavigationService _navigationService;
    private readonly IProjectService _projectService;
    private readonly IGitLabConnectionStore _connectionStore;
    private readonly IGitLabService _gitLabService;

    public ObservableCollection<IssueListItemViewModel> Items { get; } = new();
    public ICollectionView ItemsView { get; }

    [ObservableProperty]
    private string _searchText = string.Empty;

    [ObservableProperty]
    private bool _isLoading;

    public GlobalIssuesViewModel(INavigationService navigationService, IProjectService projectService, IGitLabConnectionStore connectionStore, IGitLabService gitLabService)
    {
        _navigationService = navigationService;
        _projectService = projectService;
        _connectionStore = connectionStore;
        _gitLabService = gitLabService;

        ItemsView = CollectionViewSource.GetDefaultView(Items);
        ItemsView.Filter = FilterItem;

        _ = LoadAsync();
    }

    partial void OnSearchTextChanged(string value) => ItemsView.Refresh();

    private bool FilterItem(object obj)
    {
        if (obj is not IssueListItemViewModel item) return false;
        if (string.IsNullOrWhiteSpace(SearchText)) return true;

        var search = SearchText.Trim();
        if (item.Issue.Title.Contains(search, System.StringComparison.OrdinalIgnoreCase)) return true;
        if (item.Project.Name.Contains(search, System.StringComparison.OrdinalIgnoreCase)) return true;
        if (search.TrimStart('#') is { Length: > 0 } iidSearch && item.Issue.Iid.ToString().Contains(iidSearch)) return true;
        return false;
    }

    private async Task LoadAsync()
    {
        IsLoading = true;
        Items.Clear();
        try
        {
            var linkedProjects = _projectService.Projects.Where(p => p.IsGitLabLinked).ToList();
            var tasks = linkedProjects.Select(async project =>
            {
                var connection = _connectionStore.FindById(project.GitLabConnectionId);
                if (connection == null) return Enumerable.Empty<IssueListItemViewModel>();
                try
                {
                    var issues = await _gitLabService.GetIssuesAsync(connection, project.GitLabProjectPath!, state: "opened");
                    return issues.Select(issue => new IssueListItemViewModel(issue, project, connection, showProjectBadge: true));
                }
                catch
                {
                    return Enumerable.Empty<IssueListItemViewModel>();
                }
            });

            var results = await Task.WhenAll(tasks);
            foreach (var item in results.SelectMany(r => r))
            {
                Items.Add(item);
            }
        }
        finally
        {
            IsLoading = false;
        }
    }

    [RelayCommand]
    private void OpenItem(IssueListItemViewModel item)
    {
        if (item == null) return;
        _navigationService.NavigateTo<RepoDetailViewModel>(vm => vm.InitializeGitLabDeepLink(item.Project.Path, isMergeRequest: false, item.Issue.Iid));
    }

    [RelayCommand]
    private async Task RefreshAsync() => await LoadAsync();
}
