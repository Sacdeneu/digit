using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using System.Collections.ObjectModel;
using Digit.Services;

namespace Digit.ViewModels;

public partial class SettingsViewModel : ObservableObject
{
    private readonly ISettingsService _settingsService;

    [ObservableProperty]
    private string _selectedTheme;
    
    [ObservableProperty]
    private string _selectedLanguage;
    
    [ObservableProperty]
    private bool _openLastProject;

    public ObservableCollection<string> Themes { get; } = new() { "Dark", "Light" };
    public ObservableCollection<string> Languages { get; } = new() { "English", "French" };

    public SettingsViewModel(ISettingsService settingsService)
    {
        _settingsService = settingsService;
        
        _selectedTheme = _settingsService.Theme;
        _selectedLanguage = _settingsService.Language;
        _openLastProject = _settingsService.OpenLastProject;
    }

    partial void OnSelectedThemeChanged(string value)
    {
        _settingsService.Theme = value;
        // Ideally trigger app theme reload here
    }

    partial void OnSelectedLanguageChanged(string value)
    {
         _settingsService.Language = value;
    }

    partial void OnOpenLastProjectChanged(bool value)
    {
         _settingsService.OpenLastProject = value;
    }
}
