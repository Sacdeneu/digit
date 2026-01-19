using System.Windows;

namespace Digit.Views
{
    public partial class NewBranchDialog : Window
    {
        public string BranchName => BranchNameInput.Text;

        public NewBranchDialog()
        {
            InitializeComponent();
            BranchNameInput.Focus();
        }

        private void OnCancel(object sender, RoutedEventArgs e)
        {
            DialogResult = false;
            Close();
        }

        private void OnCreate(object sender, RoutedEventArgs e)
        {
            if (string.IsNullOrWhiteSpace(BranchNameInput.Text))
            {
                MessageBox.Show("Please enter a branch name.", "Error", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }
            DialogResult = true;
            Close();
        }
    }
}
