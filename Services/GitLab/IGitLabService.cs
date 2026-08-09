namespace Digit.Services.GitLab;

public interface IGitLabService
{
    Task<GitLabUser> GetCurrentUserAsync(GitLabConnection connection);
    Task<GitLabProjectInfo> GetProjectAsync(GitLabConnection connection, string projectPath);
    Task<List<GitLabLabel>> GetLabelsAsync(GitLabConnection connection, string projectPath);
    Task<List<GitLabMilestone>> GetMilestonesAsync(GitLabConnection connection, string projectPath);
    Task<List<GitLabBranch>> GetBranchesAsync(GitLabConnection connection, string projectPath);

    Task<List<GitLabMergeRequest>> GetMergeRequestsAsync(GitLabConnection connection, string projectPath, string? state = null, string? search = null);
    Task<GitLabMergeRequest> GetMergeRequestAsync(GitLabConnection connection, string projectPath, int iid);
    Task<GitLabMergeRequest> CreateMergeRequestAsync(GitLabConnection connection, string projectPath, string title, string sourceBranch, string targetBranch, string? description);
    Task SetMergeRequestStateAsync(GitLabConnection connection, string projectPath, int iid, string stateEvent);
    Task MergeMergeRequestAsync(GitLabConnection connection, string projectPath, int iid);
    Task ApproveMergeRequestAsync(GitLabConnection connection, string projectPath, int iid);
    Task UnapproveMergeRequestAsync(GitLabConnection connection, string projectPath, int iid);
    Task<GitLabApprovals> GetMergeRequestApprovalsAsync(GitLabConnection connection, string projectPath, int iid);
    Task<List<GitLabPipeline>> GetMergeRequestPipelinesAsync(GitLabConnection connection, string projectPath, int iid);
    Task<List<GitLabFileDiff>> GetMergeRequestDiffsAsync(GitLabConnection connection, string projectPath, int iid);
    Task<List<GitLabDiscussion>> GetMergeRequestDiscussionsAsync(GitLabConnection connection, string projectPath, int iid);
    Task PostMergeRequestNoteAsync(GitLabConnection connection, string projectPath, int iid, string body);
    Task PostMergeRequestInlineCommentAsync(GitLabConnection connection, string projectPath, int iid, string body, GitLabDiffPosition position);
    Task ReplyToMergeRequestDiscussionAsync(GitLabConnection connection, string projectPath, int iid, string discussionId, string body);

    Task<List<GitLabIssue>> GetIssuesAsync(GitLabConnection connection, string projectPath, string? state = null, string? search = null);
    Task<GitLabIssue> GetIssueAsync(GitLabConnection connection, string projectPath, int iid);
    Task<GitLabIssue> CreateIssueAsync(GitLabConnection connection, string projectPath, string title, string? description);
    Task SetIssueStateAsync(GitLabConnection connection, string projectPath, int iid, string stateEvent);
    Task<List<GitLabDiscussion>> GetIssueDiscussionsAsync(GitLabConnection connection, string projectPath, int iid);
    Task PostIssueNoteAsync(GitLabConnection connection, string projectPath, int iid, string body);
}
