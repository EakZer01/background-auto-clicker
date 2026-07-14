using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Windows;
using System.Windows.Interop;
using BackgroundAutoClicker.Services;
using BackgroundAutoClicker.ViewModels;

namespace BackgroundAutoClicker.Views
{
    /// <summary>
    /// Code-behind is limited to window lifecycle concerns: hooking the hotkey
    /// service to the window handle and orchestrating a safe async shutdown.
    /// </summary>
    public partial class MainWindow : Window
    {
        private readonly MainViewModel _viewModel;
        private readonly HotkeyService _hotkeyService;
        private bool _shutdownCompleted;
        private bool _shutdownStarted;

        public MainWindow(MainViewModel viewModel, HotkeyService hotkeyService)
        {
            if (viewModel == null)
            {
                throw new ArgumentNullException("viewModel");
            }
            if (hotkeyService == null)
            {
                throw new ArgumentNullException("hotkeyService");
            }

            _viewModel = viewModel;
            _hotkeyService = hotkeyService;

            InitializeComponent();
            DataContext = _viewModel;
        }

        protected override void OnSourceInitialized(EventArgs e)
        {
            base.OnSourceInitialized(e);

            // The window handle exists now; global hotkeys can be registered.
            HwndSource source = (HwndSource)PresentationSource.FromVisual(this);
            if (source != null)
            {
                _hotkeyService.Initialize(source);
                List<string> errors = _viewModel.RegisterConfiguredHotkeys();
                if (errors.Count > 0)
                {
                    MessageBox.Show(this,
                        "Some hotkeys could not be registered:\n\n" + string.Join("\n", errors) +
                        "\n\nYou can change them in Settings.",
                        "Background Auto Clicker",
                        MessageBoxButton.OK,
                        MessageBoxImage.Warning);
                }
            }
        }

        protected override void OnClosing(CancelEventArgs e)
        {
            base.OnClosing(e);

            if (_shutdownCompleted)
            {
                return;
            }

            // Cancel this close, run the async shutdown (stop loop, unregister
            // hotkeys, save settings), then close for real.
            e.Cancel = true;
            if (!_shutdownStarted)
            {
                _shutdownStarted = true;
                ShutdownAndCloseAsync();
            }
        }

        // async void is acceptable: this is invoked from the Closing event flow.
        private async void ShutdownAndCloseAsync()
        {
            try
            {
                await _viewModel.ShutdownAsync();
            }
            finally
            {
                _shutdownCompleted = true;
                // ShutdownAsync may complete synchronously, which would put this
                // Close() inside the still-running Closing event and make WPF
                // throw. Queue it on the dispatcher so the first Closing pass has
                // fully unwound before we close for real.
                _ = Dispatcher.BeginInvoke(new Action(Close));
            }
        }
    }
}
