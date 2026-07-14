using System;
using System.IO;
using System.Text;
using BackgroundAutoClicker.Models;
using Newtonsoft.Json;

namespace BackgroundAutoClicker.Services
{
    /// <summary>
    /// Loads and saves <see cref="ApplicationSettings"/> at
    /// %AppData%\BackgroundAutoClicker\settings.json. A damaged or missing file
    /// falls back to defaults instead of crashing.
    /// </summary>
    public class SettingsService
    {
        private readonly LoggingService _logger;
        private readonly string _settingsPath;

        public SettingsService(LoggingService logger)
        {
            if (logger == null)
            {
                throw new ArgumentNullException("logger");
            }
            _logger = logger;

            string appData = Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData);
            _settingsPath = Path.Combine(appData, "BackgroundAutoClicker", "settings.json");
        }

        public ApplicationSettings Load()
        {
            try
            {
                if (!File.Exists(_settingsPath))
                {
                    return new ApplicationSettings();
                }

                string json = File.ReadAllText(_settingsPath, Encoding.UTF8);
                ApplicationSettings settings = JsonConvert.DeserializeObject<ApplicationSettings>(json);
                if (settings == null)
                {
                    _logger.Warning("Settings file is empty; using defaults.");
                    return new ApplicationSettings();
                }
                settings.Normalize();
                return settings;
            }
            catch (JsonException ex)
            {
                _logger.Error("Settings file is damaged; using defaults.", ex);
                return new ApplicationSettings();
            }
            catch (Exception ex)
            {
                _logger.Error("Could not read settings; using defaults.", ex);
                return new ApplicationSettings();
            }
        }

        public void Save(ApplicationSettings settings)
        {
            if (settings == null)
            {
                throw new ArgumentNullException("settings");
            }

            try
            {
                string directory = Path.GetDirectoryName(_settingsPath);
                if (directory != null && !Directory.Exists(directory))
                {
                    Directory.CreateDirectory(directory);
                }
                string json = JsonConvert.SerializeObject(settings, Formatting.Indented);
                File.WriteAllText(_settingsPath, json, Encoding.UTF8);
                _logger.Info("Settings saved.");
            }
            catch (Exception ex)
            {
                // Saving settings on shutdown must never block the app from closing.
                _logger.Error("Could not save settings.", ex);
            }
        }
    }
}
