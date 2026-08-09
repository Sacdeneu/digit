using Digit.Services;
using Digit.Services.GitLab;

namespace Digit.ViewModels.GitLab;

/// <summary>Thin display wrapper pairing a GitLab MR with the project/connection it belongs to.
/// Reused by both the per-project GitLab tab list (ShowProjectBadge=false) and the global
/// aggregate "Merge Requests" nav view (ShowProjectBadge=true).</summary>
public class MergeRequestListItemViewModel
{
    public GitLabMergeRequest MergeRequest { get; }
    public ProjectItem Project { get; }
    public GitLabConnection Connection { get; }
    public bool ShowProjectBadge { get; }

    public MergeRequestListItemViewModel(GitLabMergeRequest mergeRequest, ProjectItem project, GitLabConnection connection, bool showProjectBadge)
    {
        MergeRequest = mergeRequest;
        Project = project;
        Connection = connection;
        ShowProjectBadge = showProjectBadge;
    }
}
