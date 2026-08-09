using System.Text.Json.Serialization;

namespace Digit.Services.GitLab;

public class GitLabUser
{
    [JsonPropertyName("id")]
    public int Id { get; set; }

    [JsonPropertyName("username")]
    public string Username { get; set; } = string.Empty;

    [JsonPropertyName("name")]
    public string Name { get; set; } = string.Empty;

    [JsonPropertyName("avatar_url")]
    public string? AvatarUrl { get; set; }

    [JsonPropertyName("web_url")]
    public string? WebUrl { get; set; }
}

public class GitLabLabel
{
    [JsonPropertyName("id")]
    public int Id { get; set; }

    [JsonPropertyName("name")]
    public string Name { get; set; } = string.Empty;

    [JsonPropertyName("color")]
    public string Color { get; set; } = "#428BCA";

    [JsonPropertyName("text_color")]
    public string? TextColor { get; set; }
}

public class GitLabMilestone
{
    [JsonPropertyName("id")]
    public int Id { get; set; }

    [JsonPropertyName("title")]
    public string Title { get; set; } = string.Empty;

    [JsonPropertyName("due_date")]
    public string? DueDate { get; set; }
}

public class GitLabDiffRefs
{
    [JsonPropertyName("base_sha")]
    public string BaseSha { get; set; } = string.Empty;

    [JsonPropertyName("start_sha")]
    public string StartSha { get; set; } = string.Empty;

    [JsonPropertyName("head_sha")]
    public string HeadSha { get; set; } = string.Empty;
}

public class GitLabProjectInfo
{
    [JsonPropertyName("id")]
    public int Id { get; set; }

    [JsonPropertyName("name")]
    public string Name { get; set; } = string.Empty;

    [JsonPropertyName("path_with_namespace")]
    public string PathWithNamespace { get; set; } = string.Empty;

    [JsonPropertyName("web_url")]
    public string? WebUrl { get; set; }

    [JsonPropertyName("default_branch")]
    public string? DefaultBranch { get; set; }
}

public class GitLabBranch
{
    [JsonPropertyName("name")]
    public string Name { get; set; } = string.Empty;
}

public class GitLabMergeRequest
{
    [JsonPropertyName("id")]
    public int Id { get; set; }

    [JsonPropertyName("iid")]
    public int Iid { get; set; }

    [JsonPropertyName("title")]
    public string Title { get; set; } = string.Empty;

    [JsonPropertyName("description")]
    public string? Description { get; set; }

    // "opened" | "closed" | "merged" | "locked"
    [JsonPropertyName("state")]
    public string State { get; set; } = "opened";

    [JsonPropertyName("draft")]
    public bool Draft { get; set; }

    [JsonPropertyName("source_branch")]
    public string SourceBranch { get; set; } = string.Empty;

    [JsonPropertyName("target_branch")]
    public string TargetBranch { get; set; } = string.Empty;

    [JsonPropertyName("author")]
    public GitLabUser? Author { get; set; }

    [JsonPropertyName("assignees")]
    public List<GitLabUser> Assignees { get; set; } = new();

    [JsonPropertyName("reviewers")]
    public List<GitLabUser> Reviewers { get; set; } = new();

    [JsonPropertyName("labels")]
    public List<string> LabelNames { get; set; } = new();

    [JsonPropertyName("milestone")]
    public GitLabMilestone? Milestone { get; set; }

    [JsonPropertyName("created_at")]
    public DateTimeOffset CreatedAt { get; set; }

    [JsonPropertyName("updated_at")]
    public DateTimeOffset UpdatedAt { get; set; }

    [JsonPropertyName("merge_status")]
    public string? MergeStatus { get; set; }

    [JsonPropertyName("has_conflicts")]
    public bool HasConflicts { get; set; }

    [JsonPropertyName("web_url")]
    public string? WebUrl { get; set; }

    [JsonPropertyName("user_notes_count")]
    public int UserNotesCount { get; set; }

    [JsonPropertyName("diff_refs")]
    public GitLabDiffRefs? DiffRefs { get; set; }

    [JsonPropertyName("participants")]
    public List<GitLabUser> Participants { get; set; } = new();
}

public class GitLabApprovals
{
    [JsonPropertyName("approvals_required")]
    public int ApprovalsRequired { get; set; }

    [JsonPropertyName("approvals_left")]
    public int ApprovalsLeft { get; set; }

    [JsonPropertyName("approved_by")]
    public List<GitLabApprovedBy> ApprovedBy { get; set; } = new();

    [JsonPropertyName("suggested_approvers")]
    public List<GitLabUser> SuggestedApprovers { get; set; } = new();
}

public class GitLabApprovedBy
{
    [JsonPropertyName("user")]
    public GitLabUser User { get; set; } = new();
}

public class GitLabPipeline
{
    [JsonPropertyName("id")]
    public int Id { get; set; }

    // "created" | "pending" | "running" | "success" | "failed" | "canceled" | "skipped"
    [JsonPropertyName("status")]
    public string Status { get; set; } = string.Empty;

    [JsonPropertyName("ref")]
    public string Ref { get; set; } = string.Empty;

    [JsonPropertyName("sha")]
    public string Sha { get; set; } = string.Empty;

    [JsonPropertyName("created_at")]
    public DateTimeOffset CreatedAt { get; set; }

    [JsonPropertyName("updated_at")]
    public DateTimeOffset UpdatedAt { get; set; }

    [JsonPropertyName("duration")]
    public double? Duration { get; set; }

    [JsonPropertyName("web_url")]
    public string? WebUrl { get; set; }
}

public class GitLabDiffPosition
{
    [JsonPropertyName("position_type")]
    public string PositionType { get; set; } = "text";

    [JsonPropertyName("base_sha")]
    public string BaseSha { get; set; } = string.Empty;

    [JsonPropertyName("start_sha")]
    public string StartSha { get; set; } = string.Empty;

    [JsonPropertyName("head_sha")]
    public string HeadSha { get; set; } = string.Empty;

    [JsonPropertyName("old_path")]
    public string? OldPath { get; set; }

    [JsonPropertyName("new_path")]
    public string? NewPath { get; set; }

    [JsonPropertyName("old_line")]
    public int? OldLine { get; set; }

    [JsonPropertyName("new_line")]
    public int? NewLine { get; set; }
}

public class GitLabNote
{
    [JsonPropertyName("id")]
    public int Id { get; set; }

    [JsonPropertyName("body")]
    public string Body { get; set; } = string.Empty;

    [JsonPropertyName("author")]
    public GitLabUser? Author { get; set; }

    [JsonPropertyName("created_at")]
    public DateTimeOffset CreatedAt { get; set; }

    [JsonPropertyName("system")]
    public bool System { get; set; }

    [JsonPropertyName("position")]
    public GitLabDiffPosition? Position { get; set; }
}

public class GitLabDiscussion
{
    [JsonPropertyName("id")]
    public string Id { get; set; } = string.Empty;

    [JsonPropertyName("individual_note")]
    public bool IndividualNote { get; set; }

    [JsonPropertyName("notes")]
    public List<GitLabNote> Notes { get; set; } = new();
}

public class GitLabFileDiff
{
    [JsonPropertyName("old_path")]
    public string OldPath { get; set; } = string.Empty;

    [JsonPropertyName("new_path")]
    public string NewPath { get; set; } = string.Empty;

    [JsonPropertyName("new_file")]
    public bool NewFile { get; set; }

    [JsonPropertyName("deleted_file")]
    public bool DeletedFile { get; set; }

    [JsonPropertyName("renamed_file")]
    public bool RenamedFile { get; set; }

    [JsonPropertyName("diff")]
    public string Diff { get; set; } = string.Empty;
}

public class GitLabIssue
{
    [JsonPropertyName("id")]
    public int Id { get; set; }

    [JsonPropertyName("iid")]
    public int Iid { get; set; }

    [JsonPropertyName("title")]
    public string Title { get; set; } = string.Empty;

    [JsonPropertyName("description")]
    public string? Description { get; set; }

    // "opened" | "closed"
    [JsonPropertyName("state")]
    public string State { get; set; } = "opened";

    [JsonPropertyName("author")]
    public GitLabUser? Author { get; set; }

    [JsonPropertyName("assignees")]
    public List<GitLabUser> Assignees { get; set; } = new();

    [JsonPropertyName("labels")]
    public List<string> LabelNames { get; set; } = new();

    [JsonPropertyName("milestone")]
    public GitLabMilestone? Milestone { get; set; }

    [JsonPropertyName("created_at")]
    public DateTimeOffset CreatedAt { get; set; }

    [JsonPropertyName("updated_at")]
    public DateTimeOffset UpdatedAt { get; set; }

    [JsonPropertyName("user_notes_count")]
    public int UserNotesCount { get; set; }

    [JsonPropertyName("web_url")]
    public string? WebUrl { get; set; }
}
