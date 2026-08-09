using System.Collections.ObjectModel;
using System.Linq;
using System.Windows;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Digit.Helpers;
using Digit.Services.GitLab;

namespace Digit.ViewModels.GitLab;

/// <summary>Backing view model for the MR detail panel. Constructed directly by RepoDetailViewModel
/// (not DI-registered) since it's scoped to a single selected MR and needs no navigation.</summary>
public partial class MergeRequestDetailViewModel : ObservableObject
{
    private readonly IGitLabService _gitLabService;
    private readonly GitLabConnection _connection;
    private readonly string _projectPath;

    [ObservableProperty]
    private GitLabMergeRequest _mergeRequest;

    [ObservableProperty]
    private MergeRequestDetailTab _selectedTab = MergeRequestDetailTab.Overview;

    public bool IsOverviewTabActive => SelectedTab == MergeRequestDetailTab.Overview;
    public bool IsApprovalsTabActive => SelectedTab == MergeRequestDetailTab.Approvals;
    public bool IsPipelinesTabActive => SelectedTab == MergeRequestDetailTab.Pipelines;
    public bool IsChangesTabActive => SelectedTab == MergeRequestDetailTab.Changes;

    partial void OnSelectedTabChanged(MergeRequestDetailTab value)
    {
        OnPropertyChanged(nameof(IsOverviewTabActive));
        OnPropertyChanged(nameof(IsApprovalsTabActive));
        OnPropertyChanged(nameof(IsPipelinesTabActive));
        OnPropertyChanged(nameof(IsChangesTabActive));
    }

    [RelayCommand]
    private void SelectTab(MergeRequestDetailTab tab) => SelectedTab = tab;

    [ObservableProperty]
    private bool _isLoading;

    [ObservableProperty]
    private GitLabApprovals? _approvals;

    public ObservableCollection<GitLabPipeline> Pipelines { get; } = new();
    public ObservableCollection<GitLabDiscussion> ActivityDiscussions { get; } = new();
    public ObservableCollection<MergeRequestFileDiffViewModel> Files { get; } = new();

    [ObservableProperty]
    private string _newCommentText = string.Empty;

    public bool IsMerged => MergeRequest.State == "merged";
    public bool IsClosed => MergeRequest.State == "closed";
    public bool IsOpen => MergeRequest.State == "opened";

    public event Action? Changed;
    public event Action? CloseRequested;

    [RelayCommand]
    private void Dismiss() => CloseRequested?.Invoke();

    public MergeRequestDetailViewModel(IGitLabService gitLabService, GitLabConnection connection, string projectPath, GitLabMergeRequest mergeRequest)
    {
        _gitLabService = gitLabService;
        _connection = connection;
        _projectPath = projectPath;
        _mergeRequest = mergeRequest;
    }

    public async Task LoadAsync()
    {
        IsLoading = true;
        try
        {
            var discussionsTask = _gitLabService.GetMergeRequestDiscussionsAsync(_connection, _projectPath, MergeRequest.Iid);
            var approvalsTask = _gitLabService.GetMergeRequestApprovalsAsync(_connection, _projectPath, MergeRequest.Iid);
            var pipelinesTask = _gitLabService.GetMergeRequestPipelinesAsync(_connection, _projectPath, MergeRequest.Iid);
            var diffsTask = _gitLabService.GetMergeRequestDiffsAsync(_connection, _projectPath, MergeRequest.Iid);

            await Task.WhenAll(discussionsTask, approvalsTask, pipelinesTask, diffsTask);

            var discussions = discussionsTask.Result;
            var inlineDiscussions = discussions.Where(d => d.Notes.Any(n => n.Position != null)).ToList();
            var generalDiscussions = discussions.Where(d => d.Notes.Any() && d.Notes.All(n => n.Position == null)).ToList();

            ActivityDiscussions.Clear();
            foreach (var d in generalDiscussions) ActivityDiscussions.Add(d);

            Approvals = approvalsTask.Result;

            Pipelines.Clear();
            foreach (var p in pipelinesTask.Result.OrderByDescending(p => p.CreatedAt)) Pipelines.Add(p);

            Files.Clear();
            foreach (var fileDiff in diffsTask.Result)
            {
                Files.Add(new MergeRequestFileDiffViewModel(fileDiff, inlineDiscussions, _gitLabService, _connection, _projectPath, MergeRequest.Iid, MergeRequest.DiffRefs));
            }
        }
        catch (Exception ex)
        {
            MessageBox.Show($"Failed to load merge request details: {ex.Message}", "Merge Request", MessageBoxButton.OK, MessageBoxImage.Warning);
        }
        finally
        {
            IsLoading = false;
        }
    }

    private async Task ReloadMergeRequestAsync()
    {
        try
        {
            MergeRequest = await _gitLabService.GetMergeRequestAsync(_connection, _projectPath, MergeRequest.Iid);
            OnPropertyChanged(nameof(IsMerged));
            OnPropertyChanged(nameof(IsClosed));
            OnPropertyChanged(nameof(IsOpen));
            Changed?.Invoke();
        }
        catch { }
    }

    [RelayCommand]
    private async Task ApproveAsync()
    {
        try
        {
            await _gitLabService.ApproveMergeRequestAsync(_connection, _projectPath, MergeRequest.Iid);
            Approvals = await _gitLabService.GetMergeRequestApprovalsAsync(_connection, _projectPath, MergeRequest.Iid);
        }
        catch (Exception ex)
        {
            MessageBox.Show($"Failed to approve: {ex.Message}", "Approve", MessageBoxButton.OK, MessageBoxImage.Warning);
        }
    }

    [RelayCommand]
    private async Task MergeAsync()
    {
        try
        {
            await _gitLabService.MergeMergeRequestAsync(_connection, _projectPath, MergeRequest.Iid);
            await ReloadMergeRequestAsync();
        }
        catch (Exception ex)
        {
            MessageBox.Show($"Failed to merge: {ex.Message}", "Merge", MessageBoxButton.OK, MessageBoxImage.Warning);
        }
    }

    [RelayCommand]
    private async Task CloseAsync()
    {
        try
        {
            await _gitLabService.SetMergeRequestStateAsync(_connection, _projectPath, MergeRequest.Iid, "close");
            await ReloadMergeRequestAsync();
        }
        catch (Exception ex)
        {
            MessageBox.Show($"Failed to close: {ex.Message}", "Close Merge Request", MessageBoxButton.OK, MessageBoxImage.Warning);
        }
    }

    [RelayCommand]
    private async Task ReopenAsync()
    {
        try
        {
            await _gitLabService.SetMergeRequestStateAsync(_connection, _projectPath, MergeRequest.Iid, "reopen");
            await ReloadMergeRequestAsync();
        }
        catch (Exception ex)
        {
            MessageBox.Show($"Failed to reopen: {ex.Message}", "Reopen Merge Request", MessageBoxButton.OK, MessageBoxImage.Warning);
        }
    }

    [RelayCommand]
    private async Task PostCommentAsync()
    {
        if (string.IsNullOrWhiteSpace(NewCommentText)) return;
        try
        {
            await _gitLabService.PostMergeRequestNoteAsync(_connection, _projectPath, MergeRequest.Iid, NewCommentText);
            NewCommentText = string.Empty;
            var discussions = await _gitLabService.GetMergeRequestDiscussionsAsync(_connection, _projectPath, MergeRequest.Iid);
            var generalDiscussions = discussions.Where(d => d.Notes.Any() && d.Notes.All(n => n.Position == null)).ToList();
            ActivityDiscussions.Clear();
            foreach (var d in generalDiscussions) ActivityDiscussions.Add(d);
        }
        catch (Exception ex)
        {
            MessageBox.Show($"Failed to post comment: {ex.Message}", "Comment", MessageBoxButton.OK, MessageBoxImage.Warning);
        }
    }

    [RelayCommand]
    private void OpenPipelineInBrowser(GitLabPipeline pipeline)
    {
        BrowserHelper.OpenUrl(pipeline?.WebUrl);
    }
}
