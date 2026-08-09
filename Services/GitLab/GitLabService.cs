using System.Net.Http;
using System.Net.Http.Headers;
using System.Text;
using System.Text.Json;
using Digit.Helpers;

namespace Digit.Services.GitLab;

public class GitLabService : IGitLabService
{
    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNameCaseInsensitive = true
    };

    private readonly HttpClient _httpClient;

    public GitLabService(HttpClient httpClient)
    {
        _httpClient = httpClient;
    }

    private static string EncodeProjectId(string projectPath) => Uri.EscapeDataString(projectPath);

    private HttpRequestMessage CreateRequest(HttpMethod method, GitLabConnection connection, string relativePath)
    {
        var uri = new Uri($"{connection.ApiBaseUrl}{relativePath}");
        var request = new HttpRequestMessage(method, uri);
        var token = DpapiProtector.Unprotect(connection.EncryptedToken);
        request.Headers.TryAddWithoutValidation("PRIVATE-TOKEN", token);
        request.Headers.Accept.Add(new MediaTypeWithQualityHeaderValue("application/json"));
        return request;
    }

    private async Task<T> SendAsync<T>(HttpRequestMessage request)
    {
        using var response = await _httpClient.SendAsync(request);
        var body = await response.Content.ReadAsStringAsync();
        if (!response.IsSuccessStatusCode)
        {
            throw new GitLabApiException((int)response.StatusCode, body);
        }
        return JsonSerializer.Deserialize<T>(body, JsonOptions) ?? throw new GitLabApiException((int)response.StatusCode, "Empty response body");
    }

    private async Task SendAsync(HttpRequestMessage request)
    {
        using var response = await _httpClient.SendAsync(request);
        if (!response.IsSuccessStatusCode)
        {
            var body = await response.Content.ReadAsStringAsync();
            throw new GitLabApiException((int)response.StatusCode, body);
        }
    }

    private static StringContent JsonBody(object payload)
    {
        var json = JsonSerializer.Serialize(payload);
        return new StringContent(json, Encoding.UTF8, "application/json");
    }

    public Task<GitLabUser> GetCurrentUserAsync(GitLabConnection connection)
    {
        var request = CreateRequest(HttpMethod.Get, connection, "/user");
        return SendAsync<GitLabUser>(request);
    }

    public Task<GitLabProjectInfo> GetProjectAsync(GitLabConnection connection, string projectPath)
    {
        var request = CreateRequest(HttpMethod.Get, connection, $"/projects/{EncodeProjectId(projectPath)}");
        return SendAsync<GitLabProjectInfo>(request);
    }

    public Task<List<GitLabLabel>> GetLabelsAsync(GitLabConnection connection, string projectPath)
    {
        var request = CreateRequest(HttpMethod.Get, connection, $"/projects/{EncodeProjectId(projectPath)}/labels?per_page=100");
        return SendAsync<List<GitLabLabel>>(request);
    }

    public Task<List<GitLabMilestone>> GetMilestonesAsync(GitLabConnection connection, string projectPath)
    {
        var request = CreateRequest(HttpMethod.Get, connection, $"/projects/{EncodeProjectId(projectPath)}/milestones?per_page=100");
        return SendAsync<List<GitLabMilestone>>(request);
    }

    public Task<List<GitLabBranch>> GetBranchesAsync(GitLabConnection connection, string projectPath)
    {
        var request = CreateRequest(HttpMethod.Get, connection, $"/projects/{EncodeProjectId(projectPath)}/repository/branches?per_page=100");
        return SendAsync<List<GitLabBranch>>(request);
    }

    public Task<List<GitLabMergeRequest>> GetMergeRequestsAsync(GitLabConnection connection, string projectPath, string? state = null, string? search = null)
    {
        var query = BuildListQuery(state, search);
        var request = CreateRequest(HttpMethod.Get, connection, $"/projects/{EncodeProjectId(projectPath)}/merge_requests{query}");
        return SendAsync<List<GitLabMergeRequest>>(request);
    }

    public Task<GitLabMergeRequest> GetMergeRequestAsync(GitLabConnection connection, string projectPath, int iid)
    {
        var request = CreateRequest(HttpMethod.Get, connection, $"/projects/{EncodeProjectId(projectPath)}/merge_requests/{iid}");
        return SendAsync<GitLabMergeRequest>(request);
    }

    public Task<GitLabMergeRequest> CreateMergeRequestAsync(GitLabConnection connection, string projectPath, string title, string sourceBranch, string targetBranch, string? description)
    {
        var request = CreateRequest(HttpMethod.Post, connection, $"/projects/{EncodeProjectId(projectPath)}/merge_requests");
        request.Content = JsonBody(new
        {
            title,
            source_branch = sourceBranch,
            target_branch = targetBranch,
            description
        });
        return SendAsync<GitLabMergeRequest>(request);
    }

    public Task SetMergeRequestStateAsync(GitLabConnection connection, string projectPath, int iid, string stateEvent)
    {
        var request = CreateRequest(HttpMethod.Put, connection, $"/projects/{EncodeProjectId(projectPath)}/merge_requests/{iid}");
        request.Content = JsonBody(new { state_event = stateEvent });
        return SendAsync(request);
    }

    public Task MergeMergeRequestAsync(GitLabConnection connection, string projectPath, int iid)
    {
        var request = CreateRequest(HttpMethod.Put, connection, $"/projects/{EncodeProjectId(projectPath)}/merge_requests/{iid}/merge");
        return SendAsync(request);
    }

    public Task ApproveMergeRequestAsync(GitLabConnection connection, string projectPath, int iid)
    {
        var request = CreateRequest(HttpMethod.Post, connection, $"/projects/{EncodeProjectId(projectPath)}/merge_requests/{iid}/approve");
        return SendAsync(request);
    }

    public Task UnapproveMergeRequestAsync(GitLabConnection connection, string projectPath, int iid)
    {
        var request = CreateRequest(HttpMethod.Post, connection, $"/projects/{EncodeProjectId(projectPath)}/merge_requests/{iid}/unapprove");
        return SendAsync(request);
    }

    public Task<GitLabApprovals> GetMergeRequestApprovalsAsync(GitLabConnection connection, string projectPath, int iid)
    {
        var request = CreateRequest(HttpMethod.Get, connection, $"/projects/{EncodeProjectId(projectPath)}/merge_requests/{iid}/approvals");
        return SendAsync<GitLabApprovals>(request);
    }

    public Task<List<GitLabPipeline>> GetMergeRequestPipelinesAsync(GitLabConnection connection, string projectPath, int iid)
    {
        var request = CreateRequest(HttpMethod.Get, connection, $"/projects/{EncodeProjectId(projectPath)}/merge_requests/{iid}/pipelines");
        return SendAsync<List<GitLabPipeline>>(request);
    }

    public Task<List<GitLabFileDiff>> GetMergeRequestDiffsAsync(GitLabConnection connection, string projectPath, int iid)
    {
        var request = CreateRequest(HttpMethod.Get, connection, $"/projects/{EncodeProjectId(projectPath)}/merge_requests/{iid}/diffs?per_page=100");
        return SendAsync<List<GitLabFileDiff>>(request);
    }

    public Task<List<GitLabDiscussion>> GetMergeRequestDiscussionsAsync(GitLabConnection connection, string projectPath, int iid)
    {
        var request = CreateRequest(HttpMethod.Get, connection, $"/projects/{EncodeProjectId(projectPath)}/merge_requests/{iid}/discussions?per_page=100");
        return SendAsync<List<GitLabDiscussion>>(request);
    }

    public Task PostMergeRequestNoteAsync(GitLabConnection connection, string projectPath, int iid, string body)
    {
        var request = CreateRequest(HttpMethod.Post, connection, $"/projects/{EncodeProjectId(projectPath)}/merge_requests/{iid}/notes");
        request.Content = JsonBody(new { body });
        return SendAsync(request);
    }

    public Task PostMergeRequestInlineCommentAsync(GitLabConnection connection, string projectPath, int iid, string body, GitLabDiffPosition position)
    {
        var request = CreateRequest(HttpMethod.Post, connection, $"/projects/{EncodeProjectId(projectPath)}/merge_requests/{iid}/discussions");
        request.Content = JsonBody(new { body, position });
        return SendAsync(request);
    }

    public Task ReplyToMergeRequestDiscussionAsync(GitLabConnection connection, string projectPath, int iid, string discussionId, string body)
    {
        var request = CreateRequest(HttpMethod.Post, connection, $"/projects/{EncodeProjectId(projectPath)}/merge_requests/{iid}/discussions/{discussionId}/notes");
        request.Content = JsonBody(new { body });
        return SendAsync(request);
    }

    public Task<List<GitLabIssue>> GetIssuesAsync(GitLabConnection connection, string projectPath, string? state = null, string? search = null)
    {
        var query = BuildListQuery(state, search);
        var request = CreateRequest(HttpMethod.Get, connection, $"/projects/{EncodeProjectId(projectPath)}/issues{query}");
        return SendAsync<List<GitLabIssue>>(request);
    }

    public Task<GitLabIssue> GetIssueAsync(GitLabConnection connection, string projectPath, int iid)
    {
        var request = CreateRequest(HttpMethod.Get, connection, $"/projects/{EncodeProjectId(projectPath)}/issues/{iid}");
        return SendAsync<GitLabIssue>(request);
    }

    public Task<GitLabIssue> CreateIssueAsync(GitLabConnection connection, string projectPath, string title, string? description)
    {
        var request = CreateRequest(HttpMethod.Post, connection, $"/projects/{EncodeProjectId(projectPath)}/issues");
        request.Content = JsonBody(new { title, description });
        return SendAsync<GitLabIssue>(request);
    }

    public Task SetIssueStateAsync(GitLabConnection connection, string projectPath, int iid, string stateEvent)
    {
        var request = CreateRequest(HttpMethod.Put, connection, $"/projects/{EncodeProjectId(projectPath)}/issues/{iid}");
        request.Content = JsonBody(new { state_event = stateEvent });
        return SendAsync(request);
    }

    public Task<List<GitLabDiscussion>> GetIssueDiscussionsAsync(GitLabConnection connection, string projectPath, int iid)
    {
        var request = CreateRequest(HttpMethod.Get, connection, $"/projects/{EncodeProjectId(projectPath)}/issues/{iid}/discussions?per_page=100");
        return SendAsync<List<GitLabDiscussion>>(request);
    }

    public Task PostIssueNoteAsync(GitLabConnection connection, string projectPath, int iid, string body)
    {
        var request = CreateRequest(HttpMethod.Post, connection, $"/projects/{EncodeProjectId(projectPath)}/issues/{iid}/notes");
        request.Content = JsonBody(new { body });
        return SendAsync(request);
    }

    private static string BuildListQuery(string? state, string? search)
    {
        var parts = new List<string> { "per_page=100" };
        if (!string.IsNullOrWhiteSpace(state) && state != "all") parts.Add($"state={Uri.EscapeDataString(state)}");
        if (!string.IsNullOrWhiteSpace(search)) parts.Add($"search={Uri.EscapeDataString(search)}");
        return "?" + string.Join('&', parts);
    }
}
