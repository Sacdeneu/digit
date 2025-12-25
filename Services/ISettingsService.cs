using System.ComponentModel;

namespace Digit.Services;

public interface ISettingsService
{
    string Theme { get; set; }
    string Language { get; set; }
    bool OpenLastProject { get; set; }
    string? LastProjectPath { get; set; }

    void Save();
}
