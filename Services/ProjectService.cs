using System.Collections.ObjectModel;
using System.Linq;

namespace Digit.Services;

public class ProjectService : IProjectService
{
    public ObservableCollection<ProjectItem> Projects { get; } = new();
    public ObservableCollection<ProjectItem> ActiveProjects { get; } = new();

    private const string SaveFile = "projects.json";

    public ProjectService()
    {
        LoadProjects();
        if (!Projects.Any())
        {
             //Projects.Add(ProjectItem.CreateAddButton("General"));
             // User requested empty start, but we need a way to add.
             // We'll trust the DashboardView to have a generic "Add" button if list is empty
             // or the "Add" card will be manually added if the group doesn't exist.
             // For now, let's add the default Add button if truly empty so UI isn't blank.
             Projects.Add(ProjectItem.CreateAddButton("General")); 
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
                foreach (var item in items) 
                {
                    // Ensure Initials is computed if empty
                    if (string.IsNullOrEmpty(item.Initials) && !string.IsNullOrEmpty(item.Name))
                    {
                        item.Initials = item.Name.Substring(0, 1).ToUpper();
                    }
                    Projects.Add(item);
                }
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

    public void AddProject(string name, string path, string group)
    {
        // Find if we have an Add button for this group
        var addButton = Projects.FirstOrDefault(p => p.IsAddButton && p.Group == group);
        if (addButton != null)
        {
             // Add BEFORE the button in the same group
            var index = Projects.IndexOf(addButton);
            Projects.Insert(index, new ProjectItem(name, path, group));
        }
        else
        {
             // Group doesn't exist or button missing, create both
             Projects.Add(new ProjectItem(name, path, group));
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
}
