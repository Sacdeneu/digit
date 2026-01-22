using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Digit.Services;
using Digit.Controls;
using System.Collections.ObjectModel;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using MahApps.Metro.IconPacks;

namespace Digit.ViewModels;

public partial class RepoDetailViewModel : ObservableObject
{
    private readonly IGitService _gitService;
    private readonly INavigationService _navigationService;
    private readonly ISettingsService _settingsService;
    private readonly IGraphService _graphService; // Added IGraphService
    
    [ObservableProperty]
    private string _repoPath = string.Empty;

    [ObservableProperty]
    private string _repoName = string.Empty;

    [ObservableProperty]
    private string _currentBranch = string.Empty;

    [ObservableProperty]
    private double _graphWidth = 50; 

    public ObservableCollection<string> Branches { get; } = new();

    public ObservableCollection<SidebarItemViewModel> SidebarItems { get; } = new();

    [ObservableProperty]
    private SidebarItemViewModel? _selectedSidebarItem;

    partial void OnSelectedSidebarItemChanged(SidebarItemViewModel? value)
    {
        if (value == null) return;

        // Handle navigation based on sidebar selection
        if (value.Title == "WIP" || value.Title == "Local Changes")
        {
            SelectedCommit = Commits.FirstOrDefault(c => c.Sha == "WIP");
        }
        else if (value.Parent != null && (value.Parent.Title == "LOCAL" || value.Parent.Title == "REMOTE" || value.Parent.Parent?.Title == "REMOTE"))
        {
            // Find the commit that this branch points to
            var branchName = value.CommandParameter as string ?? value.Title;
            var targetCommit = Commits.FirstOrDefault(c => c.Refs.Any(r => r.Name == branchName));
            if (targetCommit != null)
            {
                SelectedCommit = targetCommit;
            }
        }
        else if (value.Parent != null && value.Parent.Title == "TAGS")
        {
            // Find commit for tag
            var tagName = value.Title;
            var targetCommit = Commits.FirstOrDefault(c => c.Refs.Any(r => r.Name == tagName && r.Type == RefType.Tag));
            if (targetCommit != null)
            {
                SelectedCommit = targetCommit;
            }
        }
    }


    partial void OnCurrentBranchChanged(string value)
    {
        // When user selects a new branch in UI
        // We need to distinguish between "Refresh set it" and "User set it"
        // Or simply: if value != actual current branch in git, then checkout.
        if (!string.IsNullOrEmpty(value) && !string.IsNullOrEmpty(_repoPath))
        {
             var actual = _gitService.GetCurrentBranch(_repoPath);
             if (actual != value)
             {
                 try 
                 {
                    _gitService.Checkout(_repoPath, value);
                    _ = RefreshAsync(); // Fire and forget
                 } 
                 catch {}
             }
        }
    }

    // Changes View
    public ObservableCollection<FileStatusItem> UnstagedChanges { get; } = new();
    public ObservableCollection<FileStatusItem> StagedChanges { get; } = new();

    [ObservableProperty]
    private FileStatusItem? _selectedFile;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(HasDiffContent))]
    private string _diffContent = string.Empty;

    public bool HasDiffContent => DiffLines.Any();

    public ObservableCollection<DiffLine> DiffLines { get; } = new();

    private void ParseDiff(string diff)
    {
        DiffLines.Clear();
        if (string.IsNullOrEmpty(diff)) return;

        var allLines = diff.Split('\n');
        // Filter out the first 4 lines if they are standard git diff headers
        var lines = allLines.Skip(4).ToArray();
        
        int oldLine = 0;
        int newLine = 0;

        foreach (var line in lines)
        {
            if (line.StartsWith("@@"))
            {
                // Parse header if needed, for MVP just show as header
                // @@ -old,count +new,count @@
                DiffLines.Add(new DiffLine(DiffType.Header, line, null, null));
                
                // Reset/Set line numbers from header? 
                // Simple parsing for MVP:
                // Try extract numbers
                try 
                {
                    var parts = line.Split(' ');
                    if (parts.Length >= 3)
                    {
                        var oldPart = parts[1].Substring(1).Split(',')[0];
                        var newPart = parts[2].Substring(1).Split(',')[0];
                        oldLine = int.Parse(oldPart);
                        newLine = int.Parse(newPart);
                    }
                } catch { }
            }
            else if (line.StartsWith("+") && !line.StartsWith("+++"))
            {
                DiffLines.Add(new DiffLine(DiffType.Added, line, null, newLine++));
            }
            else if (line.StartsWith("-") && !line.StartsWith("---"))
            {
                DiffLines.Add(new DiffLine(DiffType.Removed, line, oldLine++, null));
            }
            else
            {
                // Context
                DiffLines.Add(new DiffLine(DiffType.Context, line, oldLine++, newLine++));
            }
        }
    }

    [ObservableProperty]
    private string _commitMessage = string.Empty;
    
    // History View
    // Replaced public ObservableCollection<CommitItem> Commits { get; } = new();
    [ObservableProperty]
    private ObservableCollection<CommitItem> _commits = new();
    
    [ObservableProperty]
    private GraphData _graphData;

    // Replaced [ObservableProperty] private CommitItem? _selectedCommit;
    [ObservableProperty]
    private CommitItem? _selectedCommit;

    [ObservableProperty]
    private CommitItem? _hoveredCommit;


    [ObservableProperty]
    private bool _isWipSelected = false;

    [ObservableProperty]
    private bool _isDiffActive = false;

    [ObservableProperty]
    private bool _isHistoryActive = true;

    [ObservableProperty]
    private bool _isCommitDetailOpen = false; 

    [ObservableProperty]
    private string? _highlightedBranchName;

    [ObservableProperty]
    private GitRef? _draggingRef;

    [ObservableProperty]
    private Point _dragPosition;

    [ObservableProperty]
    private CommitItem? _draggingSourceCommit;


    public ObservableCollection<FileStatusItem> CommitFiles { get; } = new();

    [RelayCommand]
    private async Task CreateTag()
    {
        var targetSha = SelectedCommit?.Sha != "WIP" ? SelectedCommit?.Sha : null;
        var dialog = new Views.NewTagDialog(); 
        dialog.Owner = Application.Current.MainWindow;
        if (dialog.ShowDialog() == true)
        {
            try 
            {
               _gitService.CreateTag(_repoPath, dialog.TagName, targetSha);
               await RefreshAsync();
            } 
            catch (Exception ex) { MessageBox.Show("Error: " + ex.Message); }
        }
    }
    
    [RelayCommand]
    private async Task StageAll()
    {
        try 
        {
            await Task.Run(() => 
            {
                foreach (var item in UnstagedChanges.ToList())
                {
                    _gitService.Stage(_repoPath, item.Path);
                }
            });
            await RefreshAsync();
        }
        catch (Exception ex) { MessageBox.Show(ex.Message); }
    }

    [RelayCommand]
    private async Task UnstageAll()
    {
        try 
        {
            await Task.Run(() => 
            {
                foreach (var item in StagedChanges.ToList())
                {
                    _gitService.Unstage(_repoPath, item.Path);
                }
            });
            await RefreshAsync();
        }
        catch (Exception ex) { MessageBox.Show(ex.Message); }
    }

    [RelayCommand]
    private void ResetSelectedFile()
    {
        SelectedFile = null;
    }

    [RelayCommand]
    private void SelectedFileChanged(FileStatusItem? file)
    {
        SelectedFile = file;
    }

    [RelayCommand]
    private async Task CheckoutRef(string refName)
    {
        if (string.IsNullOrEmpty(refName)) return;
        try 
        {
            await Task.Run(() => _gitService.Checkout(_repoPath, refName));
            await RefreshAsync();
        }
        catch (Exception ex) { MessageBox.Show("Error: " + ex.Message); }
    }

    // CommandParameter is CommitItem
    [RelayCommand]
    private async Task CheckoutCommit(CommitItem commit)
    {
        if (commit == null) return;
        try 
        {
             // Checkout SHA in detached head state or branch?
             // Usually checkout SHA.
             // _gitService.Checkout actually takes "BranchName" which calls LibGit2Sharp.Commands.Checkout(..., branchOrSha)
             // So SHA should work!
             await Task.Run(() => _gitService.Checkout(_repoPath, commit.Sha));
             await RefreshAsync();
        }
        catch (Exception ex) { MessageBox.Show("Error: " + ex.Message); }
    }

    [RelayCommand]
    private async Task CreateBranchAt(CommitItem commit)
    {
         if (commit == null) return;
         var dialog = new Views.NewBranchDialog();
         dialog.Owner = Application.Current.MainWindow;
         if (dialog.ShowDialog() == true)
         {
             try 
             {
                 _gitService.CreateBranch(_repoPath, dialog.BranchName, commit.Sha);
                 await RefreshAsync();
                 CurrentBranch = dialog.BranchName;
                 await Task.Run(() => _gitService.Checkout(_repoPath, dialog.BranchName));
                 await RefreshAsync();
             }
             catch(Exception ex)
             {
                 MessageBox.Show($"Failed to create branch: {ex.Message}");
             }
         }
    }

    [RelayCommand]
    private async Task CreateBranch()
    {
         var dialog = new Views.NewBranchDialog();
         dialog.Owner = Application.Current.MainWindow;
         if (dialog.ShowDialog() == true)
         {
             try 
             {
                 _gitService.CreateBranch(_repoPath, dialog.BranchName);
                 await RefreshAsync();
                 CurrentBranch = dialog.BranchName;
                 await Task.Run(() => _gitService.Checkout(_repoPath, dialog.BranchName));
                 await RefreshAsync();
             }
             catch(Exception ex)
             {
                 MessageBox.Show($"Failed to create branch: {ex.Message}");
             }
         }
    }

    public RepoDetailViewModel(IGitService gitService, INavigationService navigationService, ISettingsService settingsService, IGraphService graphService)
    {
        _gitService = gitService;
        _navigationService = navigationService;
        _settingsService = settingsService;
        _graphService = graphService; // Initialized IGraphService
    }

    [ObservableProperty]
    private bool _isLoading = false;

    public async void Initialize(string repoPath)
    {
        _repoPath = repoPath;
        RepoName = System.IO.Path.GetFileName(repoPath);
        _settingsService.LastProjectPath = repoPath;
        InitializeSidebar();
        await RefreshAsync();
    }

    private void InitializeSidebar()
    {
        SidebarItems.Clear();

        var localItem = new SidebarItemViewModel("LOCAL", PackIconMaterialKind.Monitor) { IsExpanded = true };
        SidebarItems.Add(localItem);

        var remotesItem = new SidebarItemViewModel("REMOTE", PackIconMaterialKind.CloudOutline) { IsExpanded = true };
        SidebarItems.Add(remotesItem);

        var tagsItem = new SidebarItemViewModel("TAGS", PackIconMaterialKind.TagOutline) { IsExpanded = true };
        SidebarItems.Add(tagsItem);
    }
    
    [RelayCommand]
    private async Task RefreshAsync()
    {
        if (string.IsNullOrEmpty(_repoPath)) return;

        IsLoading = true;
        try
        {
            await Task.Run(() => 
            {
                var currentBranch = _gitService.GetCurrentBranch(_repoPath);
                
                // Load Changes
                var status = _gitService.GetFileStatus(_repoPath);
                var unstaged = new List<FileStatusItem>();
                var staged = new List<FileStatusItem>();
                foreach (var item in status)
                {
                    if (item.IsStaged) staged.Add(item);
                    else unstaged.Add(item);
                }
                
                // Load History
                var commits = _gitService.GetCommits(_repoPath).ToList();
                
                // Add WIP Node if changes exist
                if (unstaged.Any() || staged.Any())
                {
                     var wipEntry = new CommitItem(
                         "// WIP", 
                         "You", 
                         "YO",
                         DateTime.Now.ToString("g"), 
                         "WIP", 
                         new List<string> { commits.FirstOrDefault()?.Sha ?? "" }, 
                         new List<GitRef>(),
                         0
                     );
                     commits.Insert(0, wipEntry);
                }

                var graphData = _graphService.CalculateGraph(commits);
                var calculatedWidth = (graphData.MaxLanes * 14) + 24;
                var finalWidth = Math.Min(calculatedWidth, 200);
                var allRefs = commits.SelectMany(c => c.Refs).ToList();

                // UI Updates
                Application.Current.Dispatcher.Invoke(() => 
                {
                    CurrentBranch = currentBranch;
                    
                    UnstagedChanges.Clear();
                    foreach(var i in unstaged) UnstagedChanges.Add(i);

                    StagedChanges.Clear();
                    foreach(var i in staged) StagedChanges.Add(i);

                    Commits.Clear();
                    foreach (var c in commits) Commits.Add(c);
                    
                    GraphData = graphData;
                    GraphWidth = finalWidth;

                    // Sidebar Logic (Simplified extraction for async/invoke mix)
                    UpdateSidebar(allRefs, unstaged.Any() || staged.Any());

                    // Set first commit
                    if (Commits.Any() && SelectedCommit == null)
                    {
                        SelectedCommit = Commits.First();
                    }
                    
                    NotifyCanCommitChanged();
                    PushCommand.NotifyCanExecuteChanged();
                });
            });
        }
        catch (Exception ex) 
        {
            // Log error
        }
        finally
        {
            IsLoading = false;
        }
    }

    // Extracted helper for sidebar updates to run on UI thread
    private void UpdateSidebar(List<GitRef> allRefs, bool hasChanges)
    {
        var localItem = SidebarItems.FirstOrDefault(i => i.Title == "LOCAL");
        if (localItem != null)
        {
            localItem.Children.Clear();
            var locals = allRefs.Where(r => r.Type == RefType.Branch).ToList();
            
            Branches.Clear();
            foreach (var b in locals) Branches.Add(b.Name);

            // Add WIP entry to current branch if changes exist
            if (hasChanges && !string.IsNullOrEmpty(CurrentBranch))
            {
                var currentBranchItem = locals.FirstOrDefault(r => r.Name == CurrentBranch);
                if (currentBranchItem != null)
                {
                    var branchItem = new SidebarItemViewModel(CurrentBranch, PackIconMaterialKind.SourceBranch, CheckoutRefCommand, CurrentBranch) { Parent = localItem };
                    var wipItem = new SidebarItemViewModel("Local Changes", PackIconMaterialKind.FileDocumentEditOutline) { Parent = branchItem };
                    branchItem.Children.Add(wipItem);
                    localItem.Children.Add(branchItem);
                }
            }

            localItem.Count = locals.Count;
            foreach (var r in locals)
            {
                if (hasChanges && r.Name == CurrentBranch) continue;
                var item = new SidebarItemViewModel(r.Name, PackIconMaterialKind.SourceBranch, CheckoutRefCommand, r.Name) { Parent = localItem };
                localItem.Children.Add(item);
            }
        }

        var tagsItem = SidebarItems.FirstOrDefault(i => i.Title == "TAGS");
        if (tagsItem != null)
        {
            tagsItem.Children.Clear();
            var tags = allRefs.Where(r => r.Type == RefType.Tag).ToList();
            tagsItem.Count = tags.Count;
            foreach (var r in tags)
            {
                var item = new SidebarItemViewModel(r.Name, PackIconMaterialKind.TagOutline) { Parent = tagsItem };
                tagsItem.Children.Add(item);
            }
        }

        var remotesItem = SidebarItems.FirstOrDefault(i => i.Title == "REMOTE");
        if (remotesItem != null)
        {
            remotesItem.Children.Clear();
            var remotes = allRefs.Where(r => r.Type == RefType.RemoteBranch).ToList();
            remotesItem.Count = remotes.Count;

            foreach (var group in remotes.GroupBy(r => r.Name.Split('/')[0]))
            {
                var remoteNode = new SidebarItemViewModel(group.Key, PackIconMaterialKind.CloudOutline) { Parent = remotesItem, IsExpanded = true };
                foreach (var r in group)
                {
                    remoteNode.Children.Add(new SidebarItemViewModel(string.Join('/', r.Name.Split('/').Skip(1)), PackIconMaterialKind.SourceBranch, CheckoutRefCommand, r.Name) { Parent = remoteNode });
                }
                remotesItem.Children.Add(remoteNode);
            }
        }
    }

    partial void OnSelectedFileChanged(FileStatusItem? value)
    {
        if (value == null)
        {
            DiffContent = "";
            IsDiffActive = false;
            return;
        }

        IsDiffActive = true; // Show diff in center when file is selected

        if (IsHistoryActive && SelectedCommit != null && CommitFiles.Any(f => f.Path == value.Path))
        {
             DiffContent = _gitService.GetFileDiff(_repoPath, value.Path, SelectedCommit.Sha);
        }
        else
        {
             DiffContent = _gitService.GetFileDiff(_repoPath, value.Path);
        }
        ParseDiff(DiffContent);
    }

    private CommitItem? _previousSelectedCommit;

    partial void OnSelectedCommitChanged(CommitItem? value)
    {
        IsDiffActive = false; // Reset diff when switching commits
        IsWipSelected = value?.Sha == "WIP";
        IsHistoryActive = !IsWipSelected;

        if (value != null && value.Sha != "WIP")
        {
            // Open panel and load files
            IsCommitDetailOpen = true;
            CommitFiles.Clear();
            var files = _gitService.GetCommitFiles(_repoPath, value.Sha);
            foreach (var f in files)
            {
                CommitFiles.Add(f);
            }
            _previousSelectedCommit = value;
        }
        else
        {
            IsCommitDetailOpen = false;
            _previousSelectedCommit = null;
        }
    }

    [RelayCommand]
    private void CloseCommitDetail()
    {
        IsCommitDetailOpen = false;
    }

    [RelayCommand]
    private async Task Stage(FileStatusItem item)
    {
        if (item == null) return;
        try { _gitService.Stage(_repoPath, item.Path); } catch { }
        await RefreshAsync();
    }

    [RelayCommand]
    private async Task Unstage(FileStatusItem item)
    {
         if (item == null) return;
         try { _gitService.Unstage(_repoPath, item.Path); } catch { }
         await RefreshAsync();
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
    private async Task Commit()
    {
        // Double check
        if (StagedChanges.Count == 0) return;
        
        try 
        {
            var msg = CommitMessage;
            await Task.Run(() => _gitService.Commit(_repoPath, msg, "Digit User", "user@digit.local"));
            CommitMessage = "";
            await RefreshAsync();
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
    private async Task DeleteRef(GitRef gitRef)
    {
        if (gitRef == null) return;
        var result = MessageBox.Show($"Are you sure you want to delete {gitRef.Type} '{gitRef.Name}'?", "Confirm Delete", MessageBoxButton.YesNo, MessageBoxImage.Warning);
        if (result == MessageBoxResult.Yes)
        {
            try 
            {
                if (gitRef.Type == RefType.Tag) _gitService.DeleteTag(RepoPath, gitRef.Name);
                else _gitService.DeleteBranch(RepoPath, gitRef.Name);
                await RefreshAsync();
            }
            catch (Exception ex) { MessageBox.Show("Error: " + ex.Message); }
        }
    }


    [RelayCommand(CanExecute = nameof(CanPushFunc))]
    private async Task Push()
    {
         try 
         {
             await Task.Run(() => _gitService.Push(RepoPath));
             await RefreshAsync();
         } 
         catch { /* Ignore or Log */ }
    }

    [RelayCommand]
    private async Task Pull()
    {
        try
        {
            await Task.Run(() => _gitService.Pull(RepoPath));
            await RefreshAsync();
        }
        catch { /* Ignore or Log */ }
    }

    [RelayCommand]
    private void Undo()
    {
        // TODO: Implement undo functionality
    }

    [RelayCommand]
    private void Redo()
    {
        // TODO: Implement redo functionality
    }

    [RelayCommand]
    private void Stash()
    {
        // TODO: Implement stash functionality
    }

    [RelayCommand]
    private void Pop()
    {
        // TODO: Implement pop stash functionality
    }

    public void OnBranchDoubleClick(Controls.BranchDoubleClickEventArgs e)
    {
        // Checkout branch on double-click
        if (e.Commit.Sha != "WIP")
        {
            var branchRef = e.Commit.Refs.FirstOrDefault(r => r.Type == RefType.Branch);
            if (branchRef != null)
            {
                CheckoutRef(branchRef.Name);
            }
        }
    }

    public void OnBranchDragDrop(Controls.BranchDragDropEventArgs e)
    {
        // Show context menu for merge/rebase options
        // Filter to branches (local or remote)
        var sourceBranches = e.SourceCommit.Refs.Where(r => r.Type == RefType.Branch || r.Type == RefType.RemoteBranch).ToList();
        var targetBranches = e.TargetCommit.Refs.Where(r => r.Type == RefType.Branch || r.Type == RefType.RemoteBranch).ToList();
        
        if (sourceBranches.Any() && targetBranches.Any())
        {
            var menu = new ContextMenu { Placement = PlacementMode.MousePoint, PlacementTarget = Application.Current.MainWindow };
            
            foreach (var source in sourceBranches)
            {
                foreach (var target in targetBranches)
                {
                    // If same branch, skip
                    if (source.Name == target.Name) continue;

                    var mergeItem = new MenuItem 
                    { 
                        Header = $"Merge {source.Name} into {target.Name}",
                        Icon = new PackIconMaterial { Kind = PackIconMaterialKind.SourceMerge, Width = 14, Height = 14 }
                    };
                    mergeItem.Click += (s, args) => MergeBranch(source.Name, target.Name);
                    menu.Items.Add(mergeItem);
                    
                    var rebaseItem = new MenuItem 
                    { 
                        Header = $"Rebase {source.Name} onto {target.Name}",
                        Icon = new PackIconMaterial { Kind = PackIconMaterialKind.SourcePull, Width = 14, Height = 14 }
                    };
                    rebaseItem.Click += (s, args) => RebaseBranch(source.Name, target.Name);
                    menu.Items.Add(rebaseItem);

                    if (sourceBranches.Count > 1 || targetBranches.Count > 1)
                    {
                        menu.Items.Add(new Separator());
                    }
                }
            }
            
            // Remove last separator if any
            if (menu.Items.Count > 0 && menu.Items[^1] is Separator)
            {
                menu.Items.RemoveAt(menu.Items.Count - 1);
            }

            if (menu.Items.Count > 0)
            {
                menu.IsOpen = true;
            }
        }
    }

    private void MergeBranch(string sourceBranch, string targetBranch)
    {
        // TODO: Implement merge functionality
        MessageBox.Show($"Merge {sourceBranch} into {targetBranch} - Not yet implemented");
    }

    private void RebaseBranch(string sourceBranch, string targetBranch)
    {
        // TODO: Implement rebase functionality
        MessageBox.Show($"Rebase {sourceBranch} onto {targetBranch} - Not yet implemented");
    }
}
