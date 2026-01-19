using System;
using System.Collections.ObjectModel;
using System.Diagnostics;
using System.IO;
using System.Linq;

namespace Digit.Services;

/// <summary>
/// Implementation of IEditorService.
/// Detects VS Code and Visual Studio.
/// </summary>
public class EditorService : IEditorService
{
    public ObservableCollection<EditorInfo> Editors { get; } = new();

    private readonly ISettingsService _settingsService;

    public EditorService(ISettingsService settingsService)
    {
        _settingsService = settingsService;
        RefreshEditors();
    }

    public void RefreshEditors()
    {
        Editors.Clear();

        // 1. VS Code
        var vscodePath = GetVsCodePath();
        if (!string.IsNullOrEmpty(vscodePath))
        {
            var isEnabled = _settingsService.IsEditorEnabled("vscode");
            Editors.Add(new EditorInfo("vscode", "Visual Studio Code", "MicrosoftVisualStudioCode", vscodePath, isEnabled));
        }

        // 2. Visual Studio (generic detection for now)
        var vsPath = GetVisualStudioPath();
        if (!string.IsNullOrEmpty(vsPath))
        {
             var isEnabled = _settingsService.IsEditorEnabled("visualstudio");
             Editors.Add(new EditorInfo("visualstudio", "Visual Studio", "MicrosoftVisualStudio", vsPath, isEnabled));
        }
    }

    public void OpenProject(string projectPath, string editorId)
    {
        var editor = Editors.FirstOrDefault(e => e.Id == editorId);
        if (editor == null || string.IsNullOrEmpty(editor.ExecutablePath)) return;

        try
        {
            Process.Start(new ProcessStartInfo
            {
                FileName = editor.ExecutablePath,
                Arguments = $"\"{projectPath}\"", // Most editors accept folder path as argument
                UseShellExecute = true,
                CreateNoWindow = true
            });
        }
        catch (Exception ex)
        {
            // Log or handle error
            Debug.WriteLine($"Failed to open editor: {ex.Message}");
        }
    }

    private string? GetVsCodePath()
    {
        // Check standard install locations
        var localAppData = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);
        var programFiles = Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles);
        var programFilesX86 = Environment.GetFolderPath(Environment.SpecialFolder.ProgramFilesX86);

        var paths = new[]
        {
            Path.Combine(localAppData, "Programs", "Microsoft VS Code", "Code.exe"),
            Path.Combine(programFiles, "Microsoft VS Code", "Code.exe"),
            Path.Combine(programFilesX86, "Microsoft VS Code", "Code.exe")
        };

        foreach (var path in paths)
        {
            if (File.Exists(path)) return path;
        }

        // Could check PATH env variable too, but this covers most standard installs
        return null;
    }

    private string? GetVisualStudioPath()
    {
        // Simple detection for VS 2022 Community as an example. 
        // A robust solution would use vswhere.exe
        
        var programFiles = Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles);
        var programFilesX86 = Environment.GetFolderPath(Environment.SpecialFolder.ProgramFilesX86);

        // Common paths for 2022
        var paths = new[]
        {
            Path.Combine(programFiles, "Microsoft Visual Studio", "2022", "Community", "Common7", "IDE", "devenv.exe"),
            Path.Combine(programFiles, "Microsoft Visual Studio", "2022", "Professional", "Common7", "IDE", "devenv.exe"),
            Path.Combine(programFiles, "Microsoft Visual Studio", "2022", "Enterprise", "Common7", "IDE", "devenv.exe"),
            // x86 for older versions
             Path.Combine(programFilesX86, "Microsoft Visual Studio", "2019", "Community", "Common7", "IDE", "devenv.exe"),
        };

        foreach (var path in paths)
        {
            if (File.Exists(path)) return path;
        }

        return null;
    }
}
