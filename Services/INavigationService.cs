using CommunityToolkit.Mvvm.ComponentModel;

namespace Digit.Services;

/// <summary>
/// Interface for navigation service.
/// </summary>
public interface INavigationService
{
    /// <summary>
    /// Navigates to the specified view model type.
    /// </summary>
    void NavigateTo<TViewModel>() where TViewModel : ObservableObject;
    
    /// <summary>
    /// Navigates to the specified view model type with initialization.
    /// </summary>
    void NavigateTo<TViewModel>(Action<TViewModel> init) where TViewModel : ObservableObject;
    
    /// <summary>
    /// Gets the current view model.
    /// </summary>
    ObservableObject? CurrentViewModel { get; }

    /// <summary>
    /// Event raised when the current view model changes.
    /// </summary>
    event Action? CurrentViewModelChanged;
}
