using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using System.Collections.ObjectModel;
using MahApps.Metro.IconPacks;

namespace Digit.ViewModels;

/// <summary>
/// ViewModel representing an item in the sidebar navigation.
/// </summary>
public partial class SidebarItemViewModel : ObservableObject
{
    [ObservableProperty]
    private string _title = string.Empty;

    [ObservableProperty]
    private PackIconMaterialKind _icon;

    [ObservableProperty]
    private bool _isExpanded;

    [ObservableProperty]
    private bool _isSelected;

    [ObservableProperty]
    private IRelayCommand? _command;

    [ObservableProperty]
    private object? _commandParameter;

    [ObservableProperty]
    private SidebarItemViewModel? _parent;

    [ObservableProperty]
    private int? _count;

    /// <summary>
    /// Gets the collection of child items for this sidebar item.
    /// </summary>
    public ObservableCollection<SidebarItemViewModel> Children { get; } = new();

    /// <summary>
    /// Initializes a new instance of the <see cref="SidebarItemViewModel"/> class.
    /// </summary>
    /// <param name="title">The display title.</param>
    /// <param name="icon">The icon kind.</param>
    /// <param name="command">The command to execute on click.</param>
    /// <param name="commandParameter">The optional command parameter.</param>
    public SidebarItemViewModel(string title, PackIconMaterialKind icon, IRelayCommand? command = null, object? commandParameter = null)
    {
        Title = title;
        Icon = icon;
        Command = command;
        CommandParameter = commandParameter;
    }
}
