using System;
using BeyondWPF.Common;
using Digit.Views;
using Digit.Services;
using Digit.Services.GitLab;
using Digit.ViewModels;
using System.Windows;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using BeyondWPF.Core.Abstractions;
using BeyondWPF.Common.Services;

namespace Digit;

/// <summary>
/// Main entry point for the application.
/// </summary>
public class Program
{
    public static IHost? AppHost { get; private set; }

    [STAThread]
    public static void Main(string[] args)
    {
        try
        {
            AppHost = Host.CreateDefaultBuilder(args)
                .ConfigureServices((hostContext, services) =>
                {
                    // Register Services
                    services.AddSingleton<INavigationService, NavigationService>();
                    services.AddSingleton<IGitService, GitService>();
                    services.AddSingleton<IProjectService, ProjectService>();
                    services.AddSingleton<ISettingsService, SettingsService>();
                    services.AddSingleton<IThemeService, ThemeService>();
                    services.AddSingleton<IGraphService, GraphService>();
                    services.AddSingleton<IEditorService, EditorService>();
                    services.AddSingleton<IGitLabConnectionStore, GitLabConnectionStore>();
                    services.AddHttpClient<IGitLabService, GitLabService>();

                    // Register ViewModels
                    services.AddSingleton<MainViewModel>();
                    services.AddSingleton<DashboardViewModel>();
                    services.AddTransient<RepoDetailViewModel>();
                    services.AddTransient<SettingsViewModel>();
                    services.AddTransient<ViewModels.GitLab.GlobalMergeRequestsViewModel>();
                    services.AddTransient<ViewModels.GitLab.GlobalIssuesViewModel>();

                    // Register Views
                    services.AddSingleton<MainWindow>(s => new MainWindow(s.GetRequiredService<MainViewModel>()));
                })
                .Build();

            // Start the host
            AppHost.Start();

            var wpfApplication = new App();
            
            // Ensure MainWindow is resolved from DI if needed, or just created.
            var mainWindow = AppHost.Services.GetRequiredService<MainWindow>();

            // Init Theme
            var themeService = AppHost.Services.GetRequiredService<IThemeService>();
            themeService.ApplyTheme(BeyondWPF.Core.Enums.SystemTheme.Dark);
            themeService.ApplySystemAccent(true);

            // Init Navigation if needed (handled in MainViewModel usually)
            
            wpfApplication.MainWindow = mainWindow;
            mainWindow.Show();
            wpfApplication.Run();
            
            // Stop the host on exit
            AppHost.StopAsync().Wait();
        }
        catch (Exception ex)
        {
            MessageBox.Show($"Startup Error: {ex.Message}\n\n{ex.StackTrace}", "Digit Error", MessageBoxButton.OK, MessageBoxImage.Error);
        }
    }
}
