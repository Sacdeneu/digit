using System.Collections.Generic;
using System.Windows;

namespace Digit.Views;

public partial class NewMergeRequestDialog : Window
{
    public string MrTitle => TitleInput.Text;
    public string SourceBranch => SourceBranchInput.Text;
    public string TargetBranch => TargetBranchInput.Text;
    public string Description => DescriptionInput.Text;

    public NewMergeRequestDialog(IEnumerable<string> branchSuggestions)
    {
        InitializeComponent();
        foreach (var branch in branchSuggestions)
        {
            SourceBranchInput.Items.Add(branch);
            TargetBranchInput.Items.Add(branch);
        }
        TitleInput.Focus();
    }

    private void OnCancel(object sender, RoutedEventArgs e)
    {
        DialogResult = false;
        Close();
    }

    private void OnCreate(object sender, RoutedEventArgs e)
    {
        if (string.IsNullOrWhiteSpace(MrTitle) || string.IsNullOrWhiteSpace(SourceBranch) || string.IsNullOrWhiteSpace(TargetBranch))
        {
            MessageBox.Show("Please fill in a title, source branch, and target branch.", "Error", MessageBoxButton.OK, MessageBoxImage.Warning);
            return;
        }
        DialogResult = true;
        Close();
    }
}
