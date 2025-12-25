using System.Collections.ObjectModel;

namespace Digit.Services;

public interface IProjectService
{
    ObservableCollection<ProjectItem> Projects { get; }
    ObservableCollection<ProjectItem> ActiveProjects { get; }
    
    void AddProject(string name, string path, string group);
    void RemoveProject(ProjectItem project);
    void AddGroup(string groupName);
    void OpenProject(ProjectItem project);
    void CloseProject(ProjectItem project);
}

public class ProjectItem
{
    public string Name { get; set; }
    public string Path { get; set; }
    public string Group { get; set; }
    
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

    public ProjectItem(string name, string path, string group = "General", string[]? tags = null, bool isAddButton = false)
    {
        Name = name;
        Path = path;
        Group = group;
        IsAddButton = isAddButton;
        // Initials computed in getter
        Tags = tags ?? Array.Empty<string>();
    }
     public static ProjectItem CreateAddButton(string group)
    {
        return new ProjectItem("Add Repository", "", group, null, true);
    }
}
