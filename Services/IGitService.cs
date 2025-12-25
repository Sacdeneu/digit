using LibGit2Sharp;

namespace Digit.Services;

public interface IGitService
{
    bool IsValidGitRepo(string path);
    string GetCurrentBranch(string path);
    IEnumerable<CommitItem> GetCommits(string path);
    
    // New methods for Detail View
    IEnumerable<FileStatusItem> GetFileStatus(string path);
    string GetFileDiff(string repoPath, string filePath);
    void Stage(string repoPath, string filePath);
    void Unstage(string repoPath, string filePath);
    void Commit(string repoPath, string message, string authorName, string authorEmail);
    IEnumerable<string> GetBranches(string path);
    IEnumerable<string> GetCommitFiles(string repoPath, string sha);
    string GetFileDiff(string repoPath, string filePath, string sha);
    bool CanPush(string repoPath);
    void Pull(string repoPath);
    void Push(string repoPath);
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

public record CommitItem(string Description, string Author, string Date, string Sha);
