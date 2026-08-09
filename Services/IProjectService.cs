using System.Collections.ObjectModel;
using System.Text.Json.Serialization;
using CommunityToolkit.Mvvm.ComponentModel;

namespace Digit.Services;

public interface IProjectService
{
    ObservableCollection<ProjectItem> Projects { get; }
    ObservableCollection<ProjectItem> ActiveProjects { get; }

    void AddProject(string name, string path, string group);
    void RemoveProject(ProjectItem project);
    void AddGroup(string groupName);
    void RemoveGroup(string groupName);
    void OpenProject(ProjectItem project);
    void CloseProject(ProjectItem project);

    /// <summary>Persists the current Projects collection. Required after mutating properties
    /// on an already-added ProjectItem (e.g. linking it to GitLab), since collection-changed
    /// based autosave only fires on add/remove.</summary>
    void Save();
}

public partial class ProjectItem : ObservableObject
{
    public string Name { get; set; }
    public string Path { get; set; }
    public string Group { get; set; }
    public string? RemoteUrl { get; set; }
    public string? CurrentBranch { get; set; }

    public string? GitLabConnectionId { get; set; }
    public string? GitLabProjectPath { get; set; }

    [JsonIgnore]
    public bool IsGitLabLinked => !string.IsNullOrEmpty(GitLabConnectionId) && !string.IsNullOrEmpty(GitLabProjectPath);

    [JsonIgnore]
    [ObservableProperty]
    private int _gitLabOpenMergeRequestCount;

    [JsonIgnore]
    [ObservableProperty]
    private int _gitLabOpenIssueCount;

    public string LogoKind 
    {
        get
        {
            if (string.IsNullOrEmpty(RemoteUrl)) return "SourceBranch"; // Specific default
            if (RemoteUrl.Contains("gitlab", StringComparison.OrdinalIgnoreCase)) return "Gitlab";
            if (RemoteUrl.Contains("github", StringComparison.OrdinalIgnoreCase)) return "Github";
            if (RemoteUrl.Contains("bitbucket", StringComparison.OrdinalIgnoreCase)) return "Bitbucket";
            if (RemoteUrl.Contains("azure", StringComparison.OrdinalIgnoreCase)) return "MicrosoftAzureDevops";
            return "Git";
        }
    }
    
    private string _initials = string.Empty;
    public string Initials 
    { 
        get 
        {
            if (string.IsNullOrEmpty(_initials) && !string.IsNullOrEmpty(Name) && !IsAddButton)
                return Name.Substring(0, 1).ToUpper();
            else if (IsAddButton)
                return "+";
            return _initials;
        }
        set => _initials = value;
    }
    
    public string[] Tags { get; set; } = Array.Empty<string>();
    public bool IsAddButton { get; set; }
    
    public ProjectItem() { }

    public ProjectItem(string name, string path, string? group = null, string[]? tags = null, bool isAddButton = false, string? remoteUrl = null)
    {
        Name = name;
        Path = path;
        Group = group;
        IsAddButton = isAddButton;
        RemoteUrl = remoteUrl;
        // Initials computed in getter
        Tags = tags ?? Array.Empty<string>();
    }
     public static ProjectItem CreateAddButton(string group)
    {
        return new ProjectItem("Add Repository", "", group, null, true);
    }
}
