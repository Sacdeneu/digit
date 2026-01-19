using System.ComponentModel;

namespace Digit.Services;

public interface ISettingsService
{
    string Theme { get; set; }
    string Language { get; set; }
    bool OpenLastProject { get; set; }
    string? LastProjectPath { get; set; }

    bool IsEditorEnabled(string editorId);
    void SetEditorEnabled(string editorId, bool enabled);

    void Save();
}
