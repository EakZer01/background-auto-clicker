using System;
using System.Windows;
using BackgroundAutoClicker.Models;
using BackgroundAutoClicker.ViewModels;

namespace BackgroundAutoClicker.Views
{
    /// <summary>
    /// Hotkey settings dialog. Values are applied to the settings object only
    /// when validation succeeds.
    /// </summary>
    public partial class SettingsWindow : Window
    {
        private readonly SettingsViewModel _viewModel;
        private readonly ApplicationSettings _target;

        public SettingsWindow(SettingsViewModel viewModel, ApplicationSettings target)
        {
            if (viewModel == null)
            {
                throw new ArgumentNullException("viewModel");
            }
            if (target == null)
            {
                throw new ArgumentNullException("target");
            }
            _viewModel = viewModel;
            _target = target;

            InitializeComponent();
            DataContext = _viewModel;
        }

        private void OnOkClick(object sender, RoutedEventArgs e)
        {
            if (_viewModel.TryApply(_target))
            {
                DialogResult = true;
            }
        }
    }
}
