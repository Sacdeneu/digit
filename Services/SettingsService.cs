using System;
using System.IO;
using System.Text.Json;

namespace Digit.Services;

public class SettingsService : ISettingsService
{
    private const string SettingsFile = "settings.json";
    private SettingsData _data;

    public string Theme
    {
        get => _data.Theme;
        set { _data.Theme = value; Save(); }
    }

    public string Language
    {
        get => _data.Language;
        set { _data.Language = value; Save(); }
    }

    public bool OpenLastProject
    {
        get => _data.OpenLastProject;
        set { _data.OpenLastProject = value; Save(); }
    }

    public string? LastProjectPath
    {
        get => _data.LastProjectPath;
        set { _data.LastProjectPath = value; Save(); }
    }

    public bool ShowMergeRequestsNav
    {
        get => _data.ShowMergeRequestsNav;
        set { _data.ShowMergeRequestsNav = value; Save(); }
    }

    public bool ShowIssuesNav
    {
        get => _data.ShowIssuesNav;
        set { _data.ShowIssuesNav = value; Save(); }
    }

    public event Action? SettingsChanged;

    public bool IsEditorEnabled(string editorId)
    {
        return !_data.DisabledEditors.Contains(editorId);
    }

    public void SetEditorEnabled(string editorId, bool enabled)
    {
        if (enabled)
        {
            if (_data.DisabledEditors.Contains(editorId))
            {
                _data.DisabledEditors.Remove(editorId);
                Save();
            }
        }
        else
        {
            if (!_data.DisabledEditors.Contains(editorId))
            {
                _data.DisabledEditors.Add(editorId);
                Save();
            }
        }
    }

    public SettingsService()
    {
        _data = Load();
    }

    public void Save()
    {
        try
        {
            var json = JsonSerializer.Serialize(_data, new JsonSerializerOptions { WriteIndented = true });
            File.WriteAllText(SettingsFile, json);
        }
        catch { /* Ignore save errors for now */ }
        SettingsChanged?.Invoke();
    }

    private SettingsData Load()
    {
        try
        {
            if (File.Exists(SettingsFile))
            {
                var json = File.ReadAllText(SettingsFile);
                return JsonSerializer.Deserialize<SettingsData>(json) ?? new SettingsData();
            }
        }
        catch { }
        return new SettingsData();
    }

    private class SettingsData
    {
        public string Theme { get; set; } = "Dark";
        public string Language { get; set; } = "English";
        public bool OpenLastProject { get; set; } = false;
        public string? LastProjectPath { get; set; }
        public bool ShowMergeRequestsNav { get; set; } = true;
        public bool ShowIssuesNav { get; set; } = true;
        public System.Collections.Generic.List<string> DisabledEditors { get; set; } = new();
    }
}
