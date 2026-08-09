using System.ComponentModel;

namespace Digit.Services;

public interface ISettingsService
{
    string Theme { get; set; }
    string Language { get; set; }
    bool OpenLastProject { get; set; }
    string? LastProjectPath { get; set; }
    bool ShowMergeRequestsNav { get; set; }
    bool ShowIssuesNav { get; set; }

    bool IsEditorEnabled(string editorId);
    void SetEditorEnabled(string editorId, bool enabled);

    /// <summary>Raised after any setting is persisted, so singleton view models (e.g. MainViewModel)
    /// can pick up changes made from a transient view model (e.g. SettingsViewModel).</summary>
    event Action? SettingsChanged;

    void Save();
}
