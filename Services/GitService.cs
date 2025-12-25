using LibGit2Sharp;
using System.IO;
using System.Collections.Generic;
using System.Linq;
using System;

namespace Digit.Services;

public class GitService : IGitService
{
    public bool IsValidGitRepo(string path)
    {
        if (string.IsNullOrWhiteSpace(path)) return false;
        return Repository.IsValid(path);
    }

    public string GetCurrentBranch(string path)
    {
        if (!IsValidGitRepo(path)) return "Unknown";
        using var repo = new Repository(path);
        return repo.Head.FriendlyName;
    }

    public IEnumerable<string> GetBranches(string path)
    {
        if (!IsValidGitRepo(path)) return Enumerable.Empty<string>();
        using var repo = new Repository(path);
        return repo.Branches.Select(b => b.FriendlyName).ToList();
    }

    public IEnumerable<CommitItem> GetCommits(string path)
    {
        if (!IsValidGitRepo(path)) return Enumerable.Empty<CommitItem>();
        
        using var repo = new Repository(path);
        // Take top 50 commits
        return repo.Commits.Take(50).Select(c => new CommitItem(
            c.MessageShort,
            c.Author.Name,
            c.Author.When.ToString("g"),
            c.Sha.Substring(0, 7)
        )).ToList();
    }
    
    public IEnumerable<string> GetCommitFiles(string repoPath, string sha)
    {
        if (!IsValidGitRepo(repoPath)) return Enumerable.Empty<string>();
        using var repo = new Repository(repoPath);
        var commit = repo.Lookup<Commit>(sha);
        if (commit == null) return Enumerable.Empty<string>();

        var changes = new List<string>();
        // Compare against parent (or empty tree if initial)
        var parent = commit.Parents.FirstOrDefault();
        var changesDiff = repo.Diff.Compare<TreeChanges>(parent?.Tree, commit.Tree);
        
        foreach (var change in changesDiff)
        {
            changes.Add(change.Path);
        }
        return changes;
    }
    
    public bool CanPush(string repoPath)
    {
        if (!IsValidGitRepo(repoPath)) return false;
        using var repo = new Repository(repoPath);
        // Only if head tracks a remote branch and is ahead
        return repo.Head.TrackingDetails.AheadBy > 0;
    }
    
    public IEnumerable<FileStatusItem> GetFileStatus(string path)
    {
        if (!IsValidGitRepo(path)) return Enumerable.Empty<FileStatusItem>();

        using var repo = new Repository(path);
        var status = repo.RetrieveStatus();
        
        var items = new List<FileStatusItem>();

        foreach (var item in status)
        {
            // Simplified mapping
            Digit.Services.FileStatus fs = Digit.Services.FileStatus.Unknown;

            if (item.State.HasFlag(LibGit2Sharp.FileStatus.ModifiedInWorkdir) || item.State.HasFlag(LibGit2Sharp.FileStatus.ModifiedInIndex))
            {
                fs = Digit.Services.FileStatus.Modified;
            }
            else if (item.State.HasFlag(LibGit2Sharp.FileStatus.NewInWorkdir) || item.State.HasFlag(LibGit2Sharp.FileStatus.NewInIndex))
            {
                fs = Digit.Services.FileStatus.Added;
            }
            else if (item.State.HasFlag(LibGit2Sharp.FileStatus.DeletedFromWorkdir) || item.State.HasFlag(LibGit2Sharp.FileStatus.DeletedFromIndex))
            {
                fs = Digit.Services.FileStatus.Deleted;
            }
            
            // Staged = InIndex
            if (item.State.HasFlag(LibGit2Sharp.FileStatus.NewInIndex) || 
                item.State.HasFlag(LibGit2Sharp.FileStatus.ModifiedInIndex) ||
                item.State.HasFlag(LibGit2Sharp.FileStatus.DeletedFromIndex) ||
                item.State.HasFlag(LibGit2Sharp.FileStatus.RenamedInIndex))
            {
                 items.Add(new FileStatusItem(item.FilePath, fs, true));
            }
            
            // Unstaged = InWorkdir
            if (item.State.HasFlag(LibGit2Sharp.FileStatus.NewInWorkdir) || 
                item.State.HasFlag(LibGit2Sharp.FileStatus.ModifiedInWorkdir) ||
                item.State.HasFlag(LibGit2Sharp.FileStatus.DeletedFromWorkdir) ||
                item.State.HasFlag(LibGit2Sharp.FileStatus.RenamedInWorkdir))
            {
                 items.Add(new FileStatusItem(item.FilePath, fs, false));
            }
        }
        return items;
    }

    public string GetFileDiff(string repoPath, string filePath)
    {
        if (!IsValidGitRepo(repoPath)) return "";
        using var repo = new Repository(repoPath);
        
        // Simple diff for WorkDir vs Index (Unstaged) or Index vs Head (Staged)
        // This requires more complex logic to show exactly what's clicked.
        // For MVP, we'll try to get the patch for the file.
        
        // This is tricky without knowing if we want Staged vs Unstaged diff.
        // We'll default to patch against HEAD for now to show "what changed".
        var patch = repo.Diff.Compare<Patch>(new List<string> { filePath });
        return patch.Content;
    }

    public string GetFileDiff(string repoPath, string filePath, string sha)
    {
        if (!IsValidGitRepo(repoPath)) return "";
        using var repo = new Repository(repoPath);
        
        var commit = repo.Lookup<Commit>(sha);
        if (commit == null) return "";

        var parent = commit.Parents.FirstOrDefault();
        var patch = repo.Diff.Compare<Patch>(parent?.Tree, commit.Tree, new List<string> { filePath });
        
        if (!string.IsNullOrWhiteSpace(patch.Content))
        {
            return patch.Content;
        }

        // If patch is empty, it might be a binary file OR an added file that LibGit2Sharp didn't patch correctly?
        // Or user clicked a file that didn't change in *this* commit but we want to see it?
        
        var blob = commit.Tree[filePath]?.Target as Blob;
        if (blob == null)
        {
             return $"File not found in commit tree: {filePath}";
        }
        
        if (blob.IsBinary)
        {
             return "Binary file (cannot display content).";
        }
        
        var content = blob.GetContentText();
        if (string.IsNullOrEmpty(content))
        {
             return "File is empty.";
        }
        
        return content;
    }
    
    public void Stage(string repoPath, string filePath)
    {
        using var repo = new Repository(repoPath);
        Commands.Stage(repo, filePath);
    }

    public void Unstage(string repoPath, string filePath)
    {
        using var repo = new Repository(repoPath);
        Commands.Unstage(repo, filePath);
    }
    
    public void Commit(string repoPath, string message, string authorName, string authorEmail)
    {
        using var repo = new Repository(repoPath);
        var signature = new Signature(authorName, authorEmail, DateTimeOffset.Now);
        repo.Commit(message, signature, signature);
    }

    public void Pull(string repoPath)
    {
        using var repo = new Repository(repoPath);
        // Basic pull logic: Fetch + Merge (fast-forward)
        // We need a signature for merge.
        var signature = new Signature("Digit User", "user@digit.local", DateTimeOffset.Now);
        Commands.Pull(repo, signature, new PullOptions());
    }

    public void Push(string repoPath)
    {
        using var repo = new Repository(repoPath);
        // Push current branch to origin
        var remote = repo.Network.Remotes["origin"];
        if (remote != null)
        {
             // We are not handling credentials here yet. LibGit2Sharp might use CredentialManager if configured.
             repo.Network.Push(remote, repo.Head.CanonicalName, new PushOptions());
        }
    }
}
