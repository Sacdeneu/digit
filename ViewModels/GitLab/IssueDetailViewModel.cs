using System.Collections.ObjectModel;
using System.Linq;
using System.Windows;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Digit.Services.GitLab;

namespace Digit.ViewModels.GitLab;

/// <summary>Backing view model for the Issue detail panel. Constructed directly by
/// RepoDetailViewModel, mirroring MergeRequestDetailViewModel's construction pattern.
/// Simpler than the MR panel: no tabs, no sidebar, no diff.</summary>
public partial class IssueDetailViewModel : ObservableObject
{
    private readonly IGitLabService _gitLabService;
    private readonly GitLabConnection _connection;
    private readonly string _projectPath;

    [ObservableProperty]
    private GitLabIssue _issue;

    [ObservableProperty]
    private bool _isLoading;

    public ObservableCollection<GitLabDiscussion> Discussions { get; } = new();

    [ObservableProperty]
    private string _newCommentText = string.Empty;

    public bool IsOpen => Issue.State == "opened";
    public bool IsClosed => Issue.State == "closed";

    public event Action? CloseRequested;

    public IssueDetailViewModel(IGitLabService gitLabService, GitLabConnection connection, string projectPath, GitLabIssue issue)
    {
        _gitLabService = gitLabService;
        _connection = connection;
        _projectPath = projectPath;
        _issue = issue;
    }

    public async Task LoadAsync()
    {
        IsLoading = true;
        try
        {
            var discussions = await _gitLabService.GetIssueDiscussionsAsync(_connection, _projectPath, Issue.Iid);
            Discussions.Clear();
            foreach (var d in discussions.Where(d => d.Notes.Any())) Discussions.Add(d);
        }
        catch (Exception ex)
        {
            MessageBox.Show($"Failed to load issue details: {ex.Message}", "Issue", MessageBoxButton.OK, MessageBoxImage.Warning);
        }
        finally
        {
            IsLoading = false;
        }
    }

    private async Task ReloadIssueAsync()
    {
        try
        {
            Issue = await _gitLabService.GetIssueAsync(_connection, _projectPath, Issue.Iid);
            OnPropertyChanged(nameof(IsOpen));
            OnPropertyChanged(nameof(IsClosed));
        }
        catch { }
    }

    [RelayCommand]
    private async Task CloseIssueAsync()
    {
        try
        {
            await _gitLabService.SetIssueStateAsync(_connection, _projectPath, Issue.Iid, "close");
            await ReloadIssueAsync();
        }
        catch (Exception ex)
        {
            MessageBox.Show($"Failed to close issue: {ex.Message}", "Close Issue", MessageBoxButton.OK, MessageBoxImage.Warning);
        }
    }

    [RelayCommand]
    private async Task ReopenIssueAsync()
    {
        try
        {
            await _gitLabService.SetIssueStateAsync(_connection, _projectPath, Issue.Iid, "reopen");
            await ReloadIssueAsync();
        }
        catch (Exception ex)
        {
            MessageBox.Show($"Failed to reopen issue: {ex.Message}", "Reopen Issue", MessageBoxButton.OK, MessageBoxImage.Warning);
        }
    }

    [RelayCommand]
    private async Task PostCommentAsync()
    {
        if (string.IsNullOrWhiteSpace(NewCommentText)) return;
        try
        {
            await _gitLabService.PostIssueNoteAsync(_connection, _projectPath, Issue.Iid, NewCommentText);
            NewCommentText = string.Empty;
            var discussions = await _gitLabService.GetIssueDiscussionsAsync(_connection, _projectPath, Issue.Iid);
            Discussions.Clear();
            foreach (var d in discussions.Where(d => d.Notes.Any())) Discussions.Add(d);
        }
        catch (Exception ex)
        {
            MessageBox.Show($"Failed to post comment: {ex.Message}", "Comment", MessageBoxButton.OK, MessageBoxImage.Warning);
        }
    }

    [RelayCommand]
    private void Dismiss() => CloseRequested?.Invoke();
}
