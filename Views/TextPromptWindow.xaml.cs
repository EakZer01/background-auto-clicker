using System.Windows;

namespace BackgroundAutoClicker.Views
{
    /// <summary>
    /// Minimal modal dialog asking the user for one line of text
    /// (profile names for Save As / Rename / Duplicate).
    /// </summary>
    public partial class TextPromptWindow : Window
    {
        public TextPromptWindow(string title, string label, string initialValue)
        {
            InitializeComponent();
            Title = title ?? "Input";
            LabelText.Text = label ?? string.Empty;
            ValueBox.Text = initialValue ?? string.Empty;
            Loaded += delegate
            {
                ValueBox.SelectAll();
                ValueBox.Focus();
            };
        }

        public string Value
        {
            get { return ValueBox.Text == null ? string.Empty : ValueBox.Text.Trim(); }
        }

        private void OnOkClick(object sender, RoutedEventArgs e)
        {
            if (string.IsNullOrWhiteSpace(Value))
            {
                MessageBox.Show(this, "Please enter a value.", Title,
                    MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }
            DialogResult = true;
        }
    }
}
