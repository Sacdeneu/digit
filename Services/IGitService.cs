using LibGit2Sharp;

namespace Digit.Services;

public interface IGitService
{
    bool IsValidGitRepo(string path);
    string GetCurrentBranch(string path);
    string? GetRemoteUrl(string path); // New method
    IEnumerable<CommitItem> GetCommits(string path);
    
    // New methods for Detail View
    IEnumerable<FileStatusItem> GetFileStatus(string path);
    string GetFileDiff(string repoPath, string filePath);
    void Stage(string repoPath, string filePath);
    void Unstage(string repoPath, string filePath);
    void Commit(string repoPath, string message, string authorName, string authorEmail);
    IEnumerable<string> GetBranches(string path);
    IEnumerable<FileStatusItem> GetCommitFiles(string repoPath, string sha);
    string GetFileDiff(string repoPath, string filePath, string sha);
    bool CanPush(string repoPath);
    void Pull(string repoPath);
    void Push(string repoPath);
    void Checkout(string repoPath, string branchName);
    void CreateBranch(string repoPath, string branchName, string? targetSha = null);
    void CreateTag(string repoPath, string tagName, string? targetSha = null);
    void DeleteBranch(string repoPath, string branchName);
    void DeleteTag(string repoPath, string tagName);
}

public record FileStatusItem(string Path, FileStatus Status, bool IsStaged);

public enum FileStatus
{
    Modified,
    Added,
    Deleted,
    Renamed,
    Unknown
}

public enum RefType { Branch, RemoteBranch, Tag, Head }
public record GitRef(string Name, RefType Type);

public record CommitItem(string Description, string Author, string AuthorInitials, string Date, string Sha, List<string> ParentShas, List<GitRef> Refs, int ColorIndex, string AuthorEmail = "")
{
    public string ShaShort => Sha;
    public string GravatarUrl => !string.IsNullOrEmpty(AuthorEmail) ? Digit.Helpers.GravatarHelper.GetAvatarUrl(AuthorEmail) : string.Empty;
}
