using System.Windows;
using BackgroundAutoClicker.Models;
using BackgroundAutoClicker.Services;
using BackgroundAutoClicker.ViewModels;

namespace BackgroundAutoClicker.Views
{
    /// <summary>
    /// WPF implementation of <see cref="IDialogService"/> using MessageBox and
    /// the dialog windows in this folder.
    /// </summary>
    public class DialogService : IDialogService
    {
        /// <summary>Owner window for dialogs; set once by App after the main window exists.</summary>
        public Window Owner { get; set; }

        public void ShowInfo(string message)
        {
            MessageBox.Show(GetOwner(), message, "Background Auto Clicker",
                MessageBoxButton.OK, MessageBoxImage.Information);
        }

        public void ShowError(string message)
        {
            MessageBox.Show(GetOwner(), message, "Background Auto Clicker",
                MessageBoxButton.OK, MessageBoxImage.Warning);
        }

        public bool Confirm(string message)
        {
            MessageBoxResult result = MessageBox.Show(GetOwner(), message, "Background Auto Clicker",
                MessageBoxButton.YesNo, MessageBoxImage.Question);
            return result == MessageBoxResult.Yes;
        }

        public string PromptText(string title, string label, string initialValue)
        {
            TextPromptWindow window = new TextPromptWindow(title, label, initialValue)
            {
                Owner = GetOwner()
            };
            bool? result = window.ShowDialog();
            return result == true ? window.Value : null;
        }

        public bool EditClickPoint(ClickPoint draft)
        {
            ClickPointEditorWindow window = new ClickPointEditorWindow(draft)
            {
                Owner = GetOwner()
            };
            return window.ShowDialog() == true;
        }

        public bool ShowSettings(SettingsViewModel viewModel, ApplicationSettings target)
        {
            SettingsWindow window = new SettingsWindow(viewModel, target)
            {
                Owner = GetOwner()
            };
            return window.ShowDialog() == true;
        }

        private Window GetOwner()
        {
            return Owner ?? Application.Current.MainWindow;
        }
    }
}
