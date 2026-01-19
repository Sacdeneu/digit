using System.Windows;

namespace Digit.Views
{
    public partial class NewTagDialog : Window
    {
        public string TagName => TagNameInput.Text;

        public NewTagDialog()
        {
            InitializeComponent();
            TagNameInput.Focus();
        }

        private void OnCancel(object sender, RoutedEventArgs e)
        {
            DialogResult = false;
            Close();
        }

        private void OnCreate(object sender, RoutedEventArgs e)
        {
            if (string.IsNullOrWhiteSpace(TagNameInput.Text))
            {
                MessageBox.Show("Please enter a tag name.", "Error", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }
            DialogResult = true;
            Close();
        }
    }
}
