using System.Windows.Controls;
using Digit.ViewModels;

namespace Digit.Views;

public partial class SettingsView : UserControl
{
    public SettingsView()
    {
        InitializeComponent();
    }

    private void OnTokenPasswordChanged(object sender, System.Windows.RoutedEventArgs e)
    {
        if (DataContext is SettingsViewModel vm && sender is PasswordBox passwordBox)
        {
            vm.NewConnectionToken = passwordBox.Password;
        }
    }
}
