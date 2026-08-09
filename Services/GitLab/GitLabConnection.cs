using System.Text.Json.Serialization;
using CommunityToolkit.Mvvm.ComponentModel;

namespace Digit.Services.GitLab;

public enum GitLabConnectionType
{
    Cloud,
    SelfHosted
}

public partial class GitLabConnection : ObservableObject
{
    public string Id { get; set; } = Guid.NewGuid().ToString("N");

    public string Name { get; set; } = string.Empty;

    public GitLabConnectionType Type { get; set; } = GitLabConnectionType.Cloud;

    /// <summary>Self-hosted instance root URL (e.g. https://gitlab.example.com), null for Cloud.</summary>
    public string? InstanceUrl { get; set; }

    /// <summary>DPAPI-protected, base64-encoded Personal Access Token. Never hold the plaintext token here.</summary>
    public string EncryptedToken { get; set; } = string.Empty;

    [JsonIgnore]
    [ObservableProperty]
    private bool _isOnline;

    [JsonIgnore]
    public string ApiBaseUrl => Type == GitLabConnectionType.Cloud
        ? "https://gitlab.com/api/v4"
        : $"{InstanceUrl?.TrimEnd('/')}/api/v4";
}
