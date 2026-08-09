using Digit.Services;
using Digit.Services.GitLab;

namespace Digit.ViewModels.GitLab;

/// <summary>Thin display wrapper pairing a GitLab issue with the project/connection it belongs to.
/// Reused by both the per-project GitLab tab list (ShowProjectBadge=false) and the global
/// aggregate "Issues" nav view (ShowProjectBadge=true).</summary>
public class IssueListItemViewModel
{
    public GitLabIssue Issue { get; }
    public ProjectItem Project { get; }
    public GitLabConnection Connection { get; }
    public bool ShowProjectBadge { get; }

    public IssueListItemViewModel(GitLabIssue issue, ProjectItem project, GitLabConnection connection, bool showProjectBadge)
    {
        Issue = issue;
        Project = project;
        Connection = connection;
        ShowProjectBadge = showProjectBadge;
    }
}
