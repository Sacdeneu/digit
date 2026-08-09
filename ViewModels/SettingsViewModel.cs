using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using System.Collections.ObjectModel;
using System.Windows;
using Digit.Services;
using Digit.Services.GitLab;

namespace Digit.ViewModels;

public partial class SettingsViewModel : ObservableObject
{
    private readonly IEditorService _editorService;
    private readonly ISettingsService _settingsService;
    private readonly IGitLabConnectionStore _connectionStore;
    private readonly IGitLabService _gitLabService;

    [ObservableProperty]
    private string _selectedTheme;

    [ObservableProperty]
    private string _selectedLanguage;

    [ObservableProperty]
    private bool _openLastProject;

    [ObservableProperty]
    private bool _showMergeRequestsNav;

    [ObservableProperty]
    private bool _showIssuesNav;

    public ObservableCollection<string> Themes { get; } = new() { "Dark", "Light" };
    public ObservableCollection<string> Languages { get; } = new() { "English", "French" };
    public ObservableCollection<EditorInfo> Editors => _editorService.Editors;
    public ObservableCollection<GitLabConnection> Connections => _connectionStore.Connections;

    [ObservableProperty]
    private string _newConnectionName = string.Empty;

    [ObservableProperty]
    private bool _newConnectionIsSelfHosted;

    [ObservableProperty]
    private string _newConnectionUrl = string.Empty;

    [ObservableProperty]
    private string _newConnectionToken = string.Empty;

    [ObservableProperty]
    private bool _isConnecting;

    public SettingsViewModel(ISettingsService settingsService, IEditorService editorService, IGitLabConnectionStore connectionStore, IGitLabService gitLabService)
    {
        _settingsService = settingsService;
        _editorService = editorService;
        _connectionStore = connectionStore;
        _gitLabService = gitLabService;

        _selectedTheme = _settingsService.Theme;
        _selectedLanguage = _settingsService.Language;
        _openLastProject = _settingsService.OpenLastProject;
        _showMergeRequestsNav = _settingsService.ShowMergeRequestsNav;
        _showIssuesNav = _settingsService.ShowIssuesNav;

        _ = RefreshConnectionStatusAsync();
    }

    [RelayCommand]
    private void ToggleEditor(EditorInfo editor)
    {
        if (editor == null) return;
        _settingsService.SetEditorEnabled(editor.Id, editor.IsEnabled);
        // No need to refresh list as we bound directly to the object which is already updated by the ToggleSwitch binding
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

    partial void OnShowMergeRequestsNavChanged(bool value)
    {
        _settingsService.ShowMergeRequestsNav = value;
    }

    partial void OnShowIssuesNavChanged(bool value)
    {
        _settingsService.ShowIssuesNav = value;
    }

    private async Task RefreshConnectionStatusAsync()
    {
        foreach (var connection in Connections)
        {
            await TestConnectionAsync(connection);
        }
    }

    [RelayCommand]
    private async Task TestConnectionAsync(GitLabConnection connection)
    {
        if (connection == null) return;
        try
        {
            await _gitLabService.GetCurrentUserAsync(connection);
            connection.IsOnline = true;
        }
        catch
        {
            connection.IsOnline = false;
        }
    }

    [RelayCommand]
    private async Task AddConnectionAsync()
    {
        if (string.IsNullOrWhiteSpace(NewConnectionName) || string.IsNullOrWhiteSpace(NewConnectionToken))
        {
            MessageBox.Show("Please fill in a connection name and a Personal Access Token.", "GitLab Connection", MessageBoxButton.OK, MessageBoxImage.Warning);
            return;
        }
        if (NewConnectionIsSelfHosted && string.IsNullOrWhiteSpace(NewConnectionUrl))
        {
            MessageBox.Show("Please enter the self-hosted instance URL.", "GitLab Connection", MessageBoxButton.OK, MessageBoxImage.Warning);
            return;
        }

        IsConnecting = true;
        try
        {
            var type = NewConnectionIsSelfHosted ? GitLabConnectionType.SelfHosted : GitLabConnectionType.Cloud;
            var connection = _connectionStore.AddConnection(NewConnectionName, type, NewConnectionUrl, NewConnectionToken);

            try
            {
                await _gitLabService.GetCurrentUserAsync(connection);
                connection.IsOnline = true;
            }
            catch (Exception ex)
            {
                connection.IsOnline = false;
                MessageBox.Show($"Connection saved, but could not authenticate: {ex.Message}", "GitLab Connection", MessageBoxButton.OK, MessageBoxImage.Warning);
            }

            NewConnectionName = string.Empty;
            NewConnectionUrl = string.Empty;
            NewConnectionToken = string.Empty;
            NewConnectionIsSelfHosted = false;
        }
        finally
        {
            IsConnecting = false;
        }
    }

    [RelayCommand]
    private void RemoveConnection(GitLabConnection connection)
    {
        if (connection == null) return;
        var result = MessageBox.Show($"Remove the GitLab connection '{connection.Name}'? Projects linked to it will stop showing MR/issue data.", "Remove Connection", MessageBoxButton.YesNo, MessageBoxImage.Warning);
        if (result == MessageBoxResult.Yes)
        {
            _connectionStore.RemoveConnection(connection);
        }
    }
}
