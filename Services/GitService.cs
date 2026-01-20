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

    public string? GetRemoteUrl(string path)
    {
        if (!IsValidGitRepo(path)) return null;
        using var repo = new Repository(path);
        var remote = repo.Network.Remotes["origin"] ?? repo.Network.Remotes.FirstOrDefault();
        return remote?.Url;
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

        // Pre-fetch Refs
        var refMap = new Dictionary<string, List<GitRef>>();

        // Collect all branch tips to query from
        var branchTips = new HashSet<string>();

        // Local Branches
        foreach(var b in repo.Branches.Where(b => !b.IsRemote))
        {
            if (b.Tip == null) continue;
            if (!refMap.ContainsKey(b.Tip.Sha)) refMap[b.Tip.Sha] = new List<GitRef>();
            refMap[b.Tip.Sha].Add(new GitRef(b.FriendlyName, RefType.Branch));
            branchTips.Add(b.Tip.Sha);
        }

        // Remote Branches
        foreach(var b in repo.Branches.Where(b => b.IsRemote))
        {
             if (b.Tip == null) continue;
             if (!refMap.ContainsKey(b.Tip.Sha)) refMap[b.Tip.Sha] = new List<GitRef>();
             refMap[b.Tip.Sha].Add(new GitRef(b.FriendlyName, RefType.RemoteBranch));
             branchTips.Add(b.Tip.Sha);
        }

        // Tags
        foreach(var t in repo.Tags)
        {
             if (t.Target == null) continue;
             var targetSha = t.Target.Sha;
             if (t.Target is TagAnnotation ann) targetSha = ann.Target.Sha;

             if (!refMap.ContainsKey(targetSha)) refMap[targetSha] = new List<GitRef>();
             refMap[targetSha].Add(new GitRef(t.FriendlyName, RefType.Tag));
        }

        // Query commits from all branch tips using CommitFilter
        var filter = new CommitFilter
        {
            IncludeReachableFrom = branchTips,
            SortBy = CommitSortStrategies.Topological | CommitSortStrategies.Time
        };

        var authorColorMap = new Dictionary<string, int>();
        int nextColorIndex = 0;
        
        return repo.Commits.QueryBy(filter).Take(200).Select(c => 
        {
            var authorName = c.Author.Name;
            var initials = GetAuthorInitials(authorName);
            
            // Assign color based on author
            if (!authorColorMap.ContainsKey(authorName))
            {
                authorColorMap[authorName] = nextColorIndex++ % 6;
            }
            
            return new CommitItem(
                c.MessageShort,
                authorName,
                initials,
                c.Author.When.ToString("g"),
                c.Sha.Substring(0, 7),
                c.Parents.Select(p => p.Sha.Substring(0, 7)).ToList(),
                refMap.ContainsKey(c.Sha) ? refMap[c.Sha] : new List<GitRef>(),
                authorColorMap[authorName],
                c.Author.Email
            );
        }).ToList();
    }
    
    private static string GetAuthorInitials(string authorName)
    {
        if (string.IsNullOrWhiteSpace(authorName)) return "?";
        var parts = authorName.Split(' ', StringSplitOptions.RemoveEmptyEntries);
        if (parts.Length >= 2)
        {
            return (parts[0][0].ToString() + parts[1][0].ToString()).ToUpper();
        }
        return authorName.Length >= 2 ? authorName.Substring(0, 2).ToUpper() : authorName.ToUpper();
    }
    
    public IEnumerable<FileStatusItem> GetCommitFiles(string repoPath, string sha)
    {
        if (!IsValidGitRepo(repoPath)) return Enumerable.Empty<FileStatusItem>();
        using var repo = new Repository(repoPath);
        var commit = repo.Lookup<Commit>(sha);
        if (commit == null) return Enumerable.Empty<FileStatusItem>();

        var items = new List<FileStatusItem>();
        // Compare against parent (or empty tree if initial)
        var parent = commit.Parents.FirstOrDefault();
        var changesDiff = repo.Diff.Compare<TreeChanges>(parent?.Tree, commit.Tree);
        
        foreach (var change in changesDiff)
        {
            Digit.Services.FileStatus status = Digit.Services.FileStatus.Modified;
            if (change.Status == ChangeKind.Added) status = Digit.Services.FileStatus.Added;
            else if (change.Status == ChangeKind.Deleted) status = Digit.Services.FileStatus.Deleted;
            else if (change.Status == ChangeKind.Renamed) status = Digit.Services.FileStatus.Renamed;

            items.Add(new FileStatusItem(change.Path, status, false));
        }
        return items;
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
            else if (item.State.HasFlag(LibGit2Sharp.FileStatus.RenamedInWorkdir) || item.State.HasFlag(LibGit2Sharp.FileStatus.RenamedInIndex))
            {
                fs = Digit.Services.FileStatus.Renamed;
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

    public void Checkout(string repoPath, string branchName)
    {
        using var repo = new Repository(repoPath);
        // Handle remote branch checkout (create local tracking)
        // Simplified: just try standard checkout. LibGit2Sharp handles string lookup.
        // If it's a remote branch "origin/main", we might want to create a local "main".
        // For MVP: Just pass the name.
        
        Branch branch = repo.Branches[branchName];
        if (branch != null)
        {
            // If remote and no local, create local?
             if (branch.IsRemote)
             {
                 // Check if local exists
                 var localName = branch.FriendlyName.Replace(branch.RemoteName + "/", "");
                 var local = repo.Branches[localName];
                 if (local == null)
                 {
                     local = repo.CreateBranch(localName, branch.Tip);
                     repo.Branches.Update(local, b => b.TrackedBranch = branch.CanonicalName);
                 }
                 branch = local;
             }
             Commands.Checkout(repo, branch);
        }
    }

    public void CreateBranch(string repoPath, string branchName, string? targetSha = null)
    {
        using var repo = new Repository(repoPath);
        if (string.IsNullOrEmpty(targetSha))
        {
            repo.CreateBranch(branchName);
        }
        else
        {
            var commit = repo.Lookup<Commit>(targetSha);
            if (commit != null) repo.CreateBranch(branchName, commit);
        }
    }

    public void CreateTag(string repoPath, string tagName, string? targetSha = null)
    {
        using var repo = new Repository(repoPath);
        if (string.IsNullOrEmpty(targetSha))
        {
            repo.ApplyTag(tagName);
        }
        else
        {
            var commit = repo.Lookup<Commit>(targetSha);
            if (commit != null) repo.ApplyTag(tagName, commit.Sha);
        }
    }

    public void DeleteBranch(string repoPath, string branchName)
    {
        using var repo = new Repository(repoPath);
        var branch = repo.Branches[branchName];
        if (branch != null)
        {
            repo.Branches.Remove(branch);
        }
    }

    public void DeleteTag(string repoPath, string tagName)
    {
        using var repo = new Repository(repoPath);
        repo.Tags.Remove(tagName);
    }
}
