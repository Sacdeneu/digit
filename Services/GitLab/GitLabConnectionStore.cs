using System.Collections.ObjectModel;
using System.Linq;
using Digit.Helpers;

namespace Digit.Services.GitLab;

public class GitLabConnectionStore : IGitLabConnectionStore
{
    public ObservableCollection<GitLabConnection> Connections { get; } = new();

    private const string SaveFile = "gitlab-connections.json";

    public GitLabConnectionStore()
    {
        LoadConnections();
        Connections.CollectionChanged += (s, e) => SaveConnections();
    }

    private void LoadConnections()
    {
        if (!System.IO.File.Exists(SaveFile)) return;
        try
        {
            var json = System.IO.File.ReadAllText(SaveFile);
            var items = System.Text.Json.JsonSerializer.Deserialize<List<GitLabConnection>>(json);
            if (items != null)
            {
                foreach (var item in items) Connections.Add(item);
            }
        }
        catch { /* Ignore corrupt file */ }
    }

    private void SaveConnections()
    {
        try
        {
            var json = System.Text.Json.JsonSerializer.Serialize(Connections.ToList(), new System.Text.Json.JsonSerializerOptions { WriteIndented = true });
            System.IO.File.WriteAllText(SaveFile, json);
        }
        catch { }
    }

    public GitLabConnection AddConnection(string name, GitLabConnectionType type, string? instanceUrl, string plainTextToken)
    {
        var connection = new GitLabConnection
        {
            Name = name,
            Type = type,
            InstanceUrl = type == GitLabConnectionType.SelfHosted ? instanceUrl : null,
            EncryptedToken = DpapiProtector.Protect(plainTextToken)
        };
        Connections.Add(connection);
        return connection;
    }

    public void RemoveConnection(GitLabConnection connection)
    {
        Connections.Remove(connection);
    }

    public GitLabConnection? FindById(string? connectionId)
    {
        if (string.IsNullOrEmpty(connectionId)) return null;
        return Connections.FirstOrDefault(c => c.Id == connectionId);
    }
}
