using System.Windows;
using Digit.ViewModels;

namespace Digit.Views;

/// <summary>
/// Interaction logic for MainWindow.xaml
/// </summary>
public partial class MainWindow : Window
{
    public MainWindow(MainViewModel viewModel)
    {
        InitializeComponent();
        DataContext = viewModel;
        this.MouseLeftButtonDown += (s, e) => this.DragMove();
    }
}
