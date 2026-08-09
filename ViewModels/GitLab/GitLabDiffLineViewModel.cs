using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Digit.Services.GitLab;
using Digit.ViewModels;

namespace Digit.ViewModels.GitLab;

/// <summary>One rendered diff row plus its inline comment thread and reply composer.
/// Wraps the plain DiffLine record with mutable UI state a record can't hold.</summary>
public partial class GitLabDiffLineViewModel : ObservableObject
{
    private readonly IGitLabService _gitLabService;
    private readonly GitLabConnection _connection;
    private readonly string _projectPath;
    private readonly int _mrIid;
    private readonly GitLabDiffRefs? _diffRefs;

    public DiffType Type { get; }
    public string Content { get; }
    public int? OldLineNumber { get; }
    public int? NewLineNumber { get; }
    public string OldPath { get; }
    public string NewPath { get; }

    public bool IsCommentable => Type != DiffType.Header;

    public ObservableCollection<GitLabNote> ThreadNotes { get; } = new();

    [ObservableProperty]
    private bool _isComposerOpen;

    [ObservableProperty]
    private string _draftComment = string.Empty;

    [ObservableProperty]
    private bool _isSubmitting;

    public GitLabDiffLineViewModel(DiffLine line, string oldPath, string newPath, IGitLabService gitLabService, GitLabConnection connection, string projectPath, int mrIid, GitLabDiffRefs? diffRefs)
    {
        Type = line.Type;
        Content = line.Content;
        OldLineNumber = line.OldLineNumber;
        NewLineNumber = line.NewLineNumber;
        OldPath = oldPath;
        NewPath = newPath;
        _gitLabService = gitLabService;
        _connection = connection;
        _projectPath = projectPath;
        _mrIid = mrIid;
        _diffRefs = diffRefs;
    }

    [RelayCommand]
    private void ToggleComposer()
    {
        IsComposerOpen = !IsComposerOpen;
    }

    [RelayCommand]
    private async Task SubmitCommentAsync()
    {
        if (string.IsNullOrWhiteSpace(DraftComment) || _diffRefs == null) return;

        IsSubmitting = true;
        try
        {
            var position = new GitLabDiffPosition
            {
                PositionType = "text",
                BaseSha = _diffRefs.BaseSha,
                StartSha = _diffRefs.StartSha,
                HeadSha = _diffRefs.HeadSha,
                OldPath = OldPath,
                NewPath = NewPath,
                OldLine = Type == DiffType.Removed || Type == DiffType.Context ? OldLineNumber : null,
                NewLine = Type == DiffType.Added || Type == DiffType.Context ? NewLineNumber : null
            };

            await _gitLabService.PostMergeRequestInlineCommentAsync(_connection, _projectPath, _mrIid, DraftComment, position);

            ThreadNotes.Add(new GitLabNote
            {
                Body = DraftComment,
                CreatedAt = DateTimeOffset.UtcNow
            });
            DraftComment = string.Empty;
            IsComposerOpen = false;
        }
        catch (Exception ex)
        {
            System.Windows.MessageBox.Show($"Failed to post comment: {ex.Message}", "Inline Comment", System.Windows.MessageBoxButton.OK, System.Windows.MessageBoxImage.Warning);
        }
        finally
        {
            IsSubmitting = false;
        }
    }
}
