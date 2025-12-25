using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Digit.Services;
using System.Collections.ObjectModel;
using System.Linq;

namespace Digit.ViewModels;

public partial class RepoDetailViewModel : ObservableObject
{
    private readonly IGitService _gitService;
    private readonly INavigationService _navigationService;
    private readonly ISettingsService _settingsService;
    
    [ObservableProperty]
    private string _repoPath = string.Empty;

    [ObservableProperty]
    private string _repoName = string.Empty;

    [ObservableProperty]
    private string _currentBranch = string.Empty;

    // Changes View
    public ObservableCollection<FileStatusItem> UnstagedChanges { get; } = new();
    public ObservableCollection<FileStatusItem> StagedChanges { get; } = new();

    [ObservableProperty]
    private FileStatusItem? _selectedFile;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(HasDiffContent))]
    private string _diffContent = string.Empty;

    public bool HasDiffContent => !string.IsNullOrEmpty(DiffContent);

    [ObservableProperty]
    private string _commitMessage = string.Empty;
    
    // History View
    public ObservableCollection<CommitItem> Commits { get; } = new();
    
    [ObservableProperty]
    private bool _isChangesViewActive = true;

    [ObservableProperty]
    private bool _isHistoryViewActive = false;

    [ObservableProperty]
    private CommitItem? _selectedCommit;

    public ObservableCollection<FileStatusItem> CommitFiles { get; } = new();

    public RepoDetailViewModel(IGitService gitService, INavigationService navigationService, ISettingsService settingsService)
    {
        _gitService = gitService;
        _navigationService = navigationService;
        _settingsService = settingsService;
    }

    public void Initialize(string repoPath)
    {
        _repoPath = repoPath;
        RepoName = System.IO.Path.GetFileName(repoPath);
        _settingsService.LastProjectPath = repoPath;
        Refresh();
    }
    
    [RelayCommand]
    private void Refresh()
    {
        if (string.IsNullOrEmpty(_repoPath)) return;

        CurrentBranch = _gitService.GetCurrentBranch(_repoPath);
        
        // Load Changes
        var status = _gitService.GetFileStatus(_repoPath);
        UnstagedChanges.Clear();
        StagedChanges.Clear();
        
        foreach (var item in status)
        {
            if (item.IsStaged) StagedChanges.Add(item);
            else UnstagedChanges.Add(item);
        }
        
        // Load History
        var commits = _gitService.GetCommits(_repoPath);
        Commits.Clear();
        foreach (var c in commits) Commits.Add(c);
        
        // Set first commit as selected by default if any
        if (Commits.Any() && SelectedCommit == null)
        {
            SelectedCommit = Commits.First();
        }
        
        NotifyCanCommitChanged();
        PushCommand.NotifyCanExecuteChanged();
    }
    
    partial void OnSelectedFileChanged(FileStatusItem? value)
    {
        if (value == null)
        {
            DiffContent = "";
            return;
        }

        if (IsHistoryViewActive && SelectedCommit != null && CommitFiles.Any(f => f.Path == value.Path))
        {
             DiffContent = _gitService.GetFileDiff(_repoPath, value.Path, SelectedCommit.Sha);
        }
        else
        {
             DiffContent = _gitService.GetFileDiff(_repoPath, value.Path);
        }
    }

    partial void OnSelectedCommitChanged(CommitItem? value)
    {
        if (value != null)
        {
            CommitFiles.Clear();
            var files = _gitService.GetCommitFiles(_repoPath, value.Sha);
            foreach (var f in files)
            {
                // Mapped to FileStatusItem for consistency in UI templates if needed, or just strings.
                // The UI for history just needs a list of files. 
                // Let's re-use FileStatusItem but with Modified status by default since it changed.
                CommitFiles.Add(new FileStatusItem(f, FileStatus.Modified, false));
            }
        }
    }

    [RelayCommand]
    private void Stage(FileStatusItem item)
    {
        if (item == null) return;
        try { _gitService.Stage(_repoPath, item.Path); } catch { }
        Refresh();
    }

    [RelayCommand]
    private void Unstage(FileStatusItem item)
    {
         if (item == null) return;
         try { _gitService.Unstage(_repoPath, item.Path); } catch { }
        Refresh();
    }
    
    // Check allow only if StagedChanges has items
    private bool CanCommitFunc()
    {
        return StagedChanges.Count > 0 && !string.IsNullOrWhiteSpace(CommitMessage);
    }
    
    // Check allow only if ahead
    private bool CanPushFunc()
    {
        try { return _gitService.CanPush(_repoPath); } catch { return false; }
    }
    
    private void NotifyCanCommitChanged()
    {
        CommitCommand.NotifyCanExecuteChanged();
    }
    
    partial void OnCommitMessageChanged(string value)
    {
        NotifyCanCommitChanged();
    }

    [RelayCommand(CanExecute = nameof(CanCommitFunc))]
    private void Commit()
    {
        // Double check
        if (StagedChanges.Count == 0) return;
        
        try 
        {
            _gitService.Commit(_repoPath, CommitMessage, "Digit User", "user@digit.local");
            CommitMessage = "";
            Refresh();
        }
        catch (Exception)
        {
            // TODO: Show error
        }
    }

    [RelayCommand]
    private void GoBack()
    {
        _navigationService.NavigateTo<DashboardViewModel>();
    }
    
    [RelayCommand]
    private void SwitchToChanges()
    {
        IsChangesViewActive = true;
        IsHistoryViewActive = false;
    }
    
    [RelayCommand]
    private void SwitchToHistory()
    {
        IsChangesViewActive = false;
        IsHistoryViewActive = true;
    }

    [RelayCommand(CanExecute = nameof(CanPushFunc))]
    private void Push()
    {
         try 
         {
             _gitService.Push(_repoPath);
             Refresh();
         } 
         catch { /* Ignore or Log */ }
    }

    [RelayCommand]
    private void Pull()
    {
        try
        {
            _gitService.Pull(_repoPath);
            Refresh();
        }
        catch { /* Ignore or Log */ }
    }
}
