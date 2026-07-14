using System;
using System.Windows;
using BackgroundAutoClicker.Models;
using BackgroundAutoClicker.ViewModels;

namespace BackgroundAutoClicker.Views
{
    /// <summary>
    /// Modal editor for a single click point. Edits a draft model; the caller
    /// applies the values only when the dialog returns true.
    /// </summary>
    public partial class ClickPointEditorWindow : Window
    {
        private readonly ClickPoint _draft;

        public ClickPointEditorWindow(ClickPoint draft)
        {
            if (draft == null)
            {
                throw new ArgumentNullException("draft");
            }
            _draft = draft;

            InitializeComponent();
            DataContext = new ClickPointViewModel(_draft);
        }

        private void OnOkClick(object sender, RoutedEventArgs e)
        {
            string error = _draft.ValidationError;
            if (string.IsNullOrWhiteSpace(_draft.Name))
            {
                error = "Name must not be empty.";
            }
            if (error != null)
            {
                MessageBox.Show(this, error, "Click Point", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }
            DialogResult = true;
        }
    }
}
