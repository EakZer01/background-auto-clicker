using System;
using System.Windows;
using System.Windows.Threading;
using BackgroundAutoClicker.Services;
using BackgroundAutoClicker.ViewModels;
using BackgroundAutoClicker.Views;

namespace BackgroundAutoClicker
{
    /// <summary>
    /// Application entry point. Composes services and the main window by hand
    /// (no external DI container).
    /// </summary>
    public partial class App : Application
    {
        protected override void OnStartup(StartupEventArgs e)
        {
            base.OnStartup(e);

            LoggingService logger = LoggingService.Instance;
            logger.Info("Application starting.");

            // Last-resort handlers: log and show instead of silently crashing.
            DispatcherUnhandledException += OnDispatcherUnhandledException;
            AppDomain.CurrentDomain.UnhandledException += OnDomainUnhandledException;

            WindowService windowService = new WindowService(logger);
            ClickEngineService engine = new ClickEngineService(logger, windowService);
            BackgroundClickService backgroundClickService = new BackgroundClickService(logger);
            ForegroundClickService foregroundClickService = new ForegroundClickService(logger);
            ProfileService profileService = new ProfileService(logger);
            SettingsService settingsService = new SettingsService(logger);
            HotkeyService hotkeyService = new HotkeyService(logger);
            DialogService dialogService = new DialogService();

            MainViewModel viewModel = new MainViewModel(
                logger,
                windowService,
                engine,
                backgroundClickService,
                foregroundClickService,
                profileService,
                settingsService,
                hotkeyService,
                dialogService,
                Dispatcher);

            MainWindow window = new MainWindow(viewModel, hotkeyService);
            dialogService.Owner = window;
            MainWindow = window;
            window.Show();
        }

        private void OnDispatcherUnhandledException(object sender, DispatcherUnhandledExceptionEventArgs e)
        {
            LoggingService.Instance.Error("Unhandled UI exception.", e.Exception);
            MessageBox.Show(
                "An unexpected error occurred:\n" + e.Exception.Message +
                "\n\nDetails were written to the log file.",
                "Background Auto Clicker",
                MessageBoxButton.OK,
                MessageBoxImage.Error);
            e.Handled = true;
        }

        private void OnDomainUnhandledException(object sender, UnhandledExceptionEventArgs e)
        {
            Exception exception = e.ExceptionObject as Exception;
            LoggingService.Instance.Error(
                "Unhandled domain exception (terminating: " + e.IsTerminating + ").",
                exception);
        }

        protected override void OnExit(ExitEventArgs e)
        {
            LoggingService.Instance.Info("Application exited.");
            base.OnExit(e);
        }
    }
}
