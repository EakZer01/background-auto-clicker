using BackgroundAutoClicker.Models;
using BackgroundAutoClicker.ViewModels;

namespace BackgroundAutoClicker.Services
{
    /// <summary>
    /// Abstraction over message boxes and dialog windows so MainViewModel does
    /// not reference Views directly.
    /// </summary>
    public interface IDialogService
    {
        void ShowInfo(string message);

        void ShowError(string message);

        bool Confirm(string message);

        /// <summary>Asks the user for a text value. Returns null when cancelled.</summary>
        string PromptText(string title, string label, string initialValue);

        /// <summary>Opens the click point editor for the given draft. Returns true when confirmed.</summary>
        bool EditClickPoint(ClickPoint draft);

        /// <summary>Opens the settings window. Returns true when the user applied changes to <paramref name="target"/>.</summary>
        bool ShowSettings(SettingsViewModel viewModel, ApplicationSettings target);
    }
}
