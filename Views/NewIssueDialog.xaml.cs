using System.Windows;

namespace Digit.Views;

public partial class NewIssueDialog : Window
{
    public string IssueTitle => TitleInput.Text;
    public string Description => DescriptionInput.Text;

    public NewIssueDialog()
    {
        InitializeComponent();
        TitleInput.Focus();
    }

    private void OnCancel(object sender, RoutedEventArgs e)
    {
        DialogResult = false;
        Close();
    }

    private void OnCreate(object sender, RoutedEventArgs e)
    {
        if (string.IsNullOrWhiteSpace(IssueTitle))
        {
            MessageBox.Show("Please enter a title.", "Error", MessageBoxButton.OK, MessageBoxImage.Warning);
            return;
        }
        DialogResult = true;
        Close();
    }
}
