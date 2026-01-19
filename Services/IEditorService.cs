using System.Collections.ObjectModel;

namespace Digit.Services;

/// <summary>
/// Represents an external editor (e.g., VS Code, Visual Studio).
/// </summary>
/// <param name="Id">Unique identifier (e.g., "vscode").</param>
/// <param name="Name">Display name.</param>
/// <param name="IconKind">Material Icon kind for display.</param>
/// <param name="ExecutablePath">Path to the executable.</param>
/// <param name="IsEnabled">Whether the editor is enabled in settings.</param>
public class EditorInfo
{
    public string Id { get; set; }
    public string Name { get; set; }
    public string IconKind { get; set; }
    public string ExecutablePath { get; set; }
    public bool IsEnabled { get; set; }

    public EditorInfo(string id, string name, string iconKind, string executablePath, bool isEnabled = true)
    {
        Id = id;
        Name = name;
        IconKind = iconKind;
        ExecutablePath = executablePath;
        IsEnabled = isEnabled;
    }
}

/// <summary>
/// Service to detect and manage external editors.
/// </summary>
public interface IEditorService
{
    /// <summary>
    /// Gets the list of available editors.
    /// </summary>
    ObservableCollection<EditorInfo> Editors { get; }

    /// <summary>
    /// Opens the specified project path in the selected editor.
    /// </summary>
    /// <param name="projectPath">The root path of the project.</param>
    /// <param name="editorId">The ID of the editor to use.</param>
    void OpenProject(string projectPath, string editorId);

    /// <summary>
    /// Refreshes the list of detected editors.
    /// </summary>
    void RefreshEditors();
}
