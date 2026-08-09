using System.Collections.ObjectModel;
using System.Linq;

namespace Digit.Services;

public class ProjectService : IProjectService
{
    public ObservableCollection<ProjectItem> Projects { get; } = new();
    public ObservableCollection<ProjectItem> ActiveProjects { get; } = new();

    private const string SaveFile = "projects.json";

    private readonly IGitService _gitService;

    public ProjectService(IGitService gitService)
    {
        _gitService = gitService;
        LoadProjects();
        if (!Projects.Any())
        {
             //Projects.Add(ProjectItem.CreateAddButton("General"));
             // User requested empty start, but we need a way to add.
             // We'll trust the DashboardView to have a generic "Add" button if list is empty
             // or the "Add" card will be manually added if the group doesn't exist.
             // For now, let's add the default Add button if truly empty so UI isn't blank.
             Projects.Add(ProjectItem.CreateAddButton(null)); 
        }
        
        Projects.CollectionChanged += (s, e) => SaveProjects();
    }

    private void LoadProjects()
    {
        if (!System.IO.File.Exists(SaveFile)) return;
        try
        {
            var json = System.IO.File.ReadAllText(SaveFile);
            var items = System.Text.Json.JsonSerializer.Deserialize<List<ProjectItem>>(json);
            if (items != null)
            {
                bool needSave = false;
                foreach (var item in items) 
                {
                    // Update current branch
                    if (!item.IsAddButton && !string.IsNullOrEmpty(item.Path))
                    {
                        item.CurrentBranch = _gitService.GetCurrentBranch(item.Path);
                    }

                    // Ensure Initials is computed if empty
                    if (string.IsNullOrEmpty(item.Initials) && !string.IsNullOrEmpty(item.Name))
                    {
                        item.Initials = item.Name.Substring(0, 1).ToUpper();
                    }
                    
                    // Fetch RemoteUrl if missing and not an Add button
                    if (!item.IsAddButton && string.IsNullOrEmpty(item.RemoteUrl) && !string.IsNullOrEmpty(item.Path))
                    {
                        item.RemoteUrl = _gitService.GetRemoteUrl(item.Path);
                        needSave = true; // We enhanced the data, so save back
                    }

                    Projects.Add(item);
                }

                // Restore Add Buttons for each group
                var groups = Projects.Select(p => p.Group).Distinct().ToList();
                foreach (var group in groups)
                {
                    if (!Projects.Any(p => p.Group == group && p.IsAddButton))
                    {
                        Projects.Add(ProjectItem.CreateAddButton(group));
                    }
                }

                if (needSave) SaveProjects();
            }
        }
        catch { /* Ignore corrupt file */ }
    }

    private void SaveProjects()
    {
        try
        {
            var json = System.Text.Json.JsonSerializer.Serialize(Projects.Where(p => !p.IsAddButton).ToList());
            System.IO.File.WriteAllText(SaveFile, json);
        }
        catch { }
    }

    /// <summary>Public wrapper for callers that mutate an existing ProjectItem's properties
    /// (which does not raise Projects.CollectionChanged, so the autosave above never fires).</summary>
    public void Save() => SaveProjects();

    public void AddProject(string name, string path, string group)
    {
        var remoteUrl = _gitService.GetRemoteUrl(path);

        // Find if we have an Add button for this group
        var addButton = Projects.FirstOrDefault(p => p.IsAddButton && p.Group == group);
        if (addButton != null)
        {
             // Add BEFORE the button in the same group
            var index = Projects.IndexOf(addButton);
            var project = new ProjectItem(name, path, group, null, false, remoteUrl);
            project.CurrentBranch = _gitService.GetCurrentBranch(path);
            Projects.Insert(index, project);
        }
        else
        {
             // Group doesn't exist or button missing, create both
             var project = new ProjectItem(name, path, group, null, false, remoteUrl);
             project.CurrentBranch = _gitService.GetCurrentBranch(path);
             Projects.Add(project);
             Projects.Add(ProjectItem.CreateAddButton(group));
        }
        SaveProjects();
    }

    public void RemoveProject(ProjectItem project)
    {
        Projects.Remove(project);
        if (ActiveProjects.Contains(project))
        {
            ActiveProjects.Remove(project);
        }
        SaveProjects();
    }

    public void AddGroup(string groupName)
    {
        if (!Projects.Any(p => p.Group == groupName))
        {
             Projects.Add(ProjectItem.CreateAddButton(groupName));
             SaveProjects();
        }
    }

    public void OpenProject(ProjectItem project)
    {
        if (!ActiveProjects.Contains(project))
        {
            ActiveProjects.Add(project);
        }
    }

    public void CloseProject(ProjectItem project)
    {
        if (ActiveProjects.Contains(project))
        {
            ActiveProjects.Remove(project);
        }
    }
    public void RemoveGroup(string groupName)
    {
        var itemsToRemove = Projects.Where(p => p.Group == groupName).ToList();
        foreach (var item in itemsToRemove)
        {
            RemoveProject(item);
        }
        SaveProjects();
    }
}
