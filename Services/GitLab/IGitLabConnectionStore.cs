using System.Collections.ObjectModel;

namespace Digit.Services.GitLab;

public interface IGitLabConnectionStore
{
    ObservableCollection<GitLabConnection> Connections { get; }

    GitLabConnection AddConnection(string name, GitLabConnectionType type, string? instanceUrl, string plainTextToken);
    void RemoveConnection(GitLabConnection connection);
    GitLabConnection? FindById(string? connectionId);
}
