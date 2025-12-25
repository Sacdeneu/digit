using System.Windows;

namespace Digit.Views
{
    public partial class NewGroupDialog : Window
    {
        public string GroupName { get; private set; }

        public NewGroupDialog()
        {
            InitializeComponent();
            GroupNameBox.Focus();
        }

        private void CreateButton_Click(object sender, RoutedEventArgs e)
        {
            GroupName = GroupNameBox.Text;
            DialogResult = true;
        }

        private void CloseButton_Click(object sender, RoutedEventArgs e)
        {
            DialogResult = false;
        }
    }
}
