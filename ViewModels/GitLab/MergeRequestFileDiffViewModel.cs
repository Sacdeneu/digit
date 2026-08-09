using System.Collections.ObjectModel;
using System.Linq;
using Digit.Helpers;
using Digit.Services.GitLab;
using Digit.ViewModels;

namespace Digit.ViewModels.GitLab;

public class MergeRequestFileDiffViewModel
{
    public string OldPath { get; }
    public string NewPath { get; }
    public bool NewFile { get; }
    public bool DeletedFile { get; }
    public bool RenamedFile { get; }

    public ObservableCollection<GitLabDiffLineViewModel> Lines { get; } = new();

    public MergeRequestFileDiffViewModel(GitLabFileDiff fileDiff, List<GitLabDiscussion> inlineDiscussions, IGitLabService gitLabService, GitLabConnection connection, string projectPath, int mrIid, GitLabDiffRefs? diffRefs)
    {
        OldPath = fileDiff.OldPath;
        NewPath = fileDiff.NewPath;
        NewFile = fileDiff.NewFile;
        DeletedFile = fileDiff.DeletedFile;
        RenamedFile = fileDiff.RenamedFile;

        var parsedLines = UnifiedDiffParser.Parse(fileDiff.Diff, skipLines: 0);
        foreach (var line in parsedLines)
        {
            var lineVm = new GitLabDiffLineViewModel(line, OldPath, NewPath, gitLabService, connection, projectPath, mrIid, diffRefs);

            if (lineVm.IsCommentable)
            {
                var matchingNotes = inlineDiscussions
                    .SelectMany(d => d.Notes)
                    .Where(n => n.Position != null && PositionMatchesLine(n.Position, line, OldPath, NewPath))
                    .OrderBy(n => n.CreatedAt);

                foreach (var note in matchingNotes)
                {
                    lineVm.ThreadNotes.Add(note);
                }
            }

            Lines.Add(lineVm);
        }
    }

    private static bool PositionMatchesLine(GitLabDiffPosition position, DiffLine line, string oldPath, string newPath)
    {
        return line.Type switch
        {
            DiffType.Added => position.NewPath == newPath && position.NewLine == line.NewLineNumber,
            DiffType.Removed => position.OldPath == oldPath && position.OldLine == line.OldLineNumber,
            DiffType.Context => position.NewPath == newPath && position.NewLine == line.NewLineNumber
                                 && position.OldPath == oldPath && position.OldLine == line.OldLineNumber,
            _ => false
        };
    }
}
