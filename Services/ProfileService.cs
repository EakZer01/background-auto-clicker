using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using BackgroundAutoClicker.Models;
using Newtonsoft.Json;

namespace BackgroundAutoClicker.Services
{
    /// <summary>
    /// Thrown when a profile cannot be read or written. The message is safe to
    /// show to the user directly.
    /// </summary>
    public class ProfileStorageException : Exception
    {
        public ProfileStorageException(string message)
            : base(message)
        {
        }

        public ProfileStorageException(string message, Exception inner)
            : base(message, inner)
        {
        }
    }

    /// <summary>
    /// Saves and loads <see cref="ClickProfile"/> objects as JSON files in
    /// %AppData%\BackgroundAutoClicker\Profiles. Damaged files never crash the
    /// application; they surface as <see cref="ProfileStorageException"/>.
    /// </summary>
    public class ProfileService
    {
        private readonly LoggingService _logger;
        private readonly string _profileDirectory;
        private readonly JsonSerializerSettings _jsonSettings;

        public ProfileService(LoggingService logger)
        {
            if (logger == null)
            {
                throw new ArgumentNullException("logger");
            }
            _logger = logger;

            string appData = Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData);
            _profileDirectory = Path.Combine(appData, "BackgroundAutoClicker", "Profiles");

            _jsonSettings = new JsonSerializerSettings
            {
                Formatting = Formatting.Indented,
                NullValueHandling = NullValueHandling.Include,
                MissingMemberHandling = MissingMemberHandling.Ignore
            };
        }

        public string ProfileDirectory
        {
            get { return _profileDirectory; }
        }

        /// <summary>Lists the names of all saved profiles (file name without extension).</summary>
        public List<string> GetProfileNames()
        {
            List<string> names = new List<string>();
            try
            {
                if (!Directory.Exists(_profileDirectory))
                {
                    return names;
                }
                string[] files = Directory.GetFiles(_profileDirectory, "*.json");
                foreach (string file in files)
                {
                    names.Add(Path.GetFileNameWithoutExtension(file));
                }
                names.Sort(StringComparer.OrdinalIgnoreCase);
            }
            catch (Exception ex)
            {
                _logger.Error("Could not list profiles.", ex);
            }
            return names;
        }

        public bool ProfileExists(string profileName)
        {
            if (string.IsNullOrWhiteSpace(profileName))
            {
                return false;
            }
            return File.Exists(GetProfilePath(profileName));
        }

        public ClickProfile Load(string profileName)
        {
            string path = GetProfilePath(profileName);
            if (!File.Exists(path))
            {
                throw new ProfileStorageException("Profile '" + profileName + "' was not found. It may have been deleted.");
            }

            string json;
            try
            {
                json = File.ReadAllText(path, Encoding.UTF8);
            }
            catch (Exception ex)
            {
                _logger.Error("Could not read profile file: " + path, ex);
                throw new ProfileStorageException("Could not read profile '" + profileName + "': " + ex.Message, ex);
            }

            ClickProfile profile;
            try
            {
                profile = JsonConvert.DeserializeObject<ClickProfile>(json, _jsonSettings);
            }
            catch (JsonException ex)
            {
                _logger.Error("Profile JSON is damaged: " + path, ex);
                throw new ProfileStorageException(
                    "Profile '" + profileName + "' contains invalid JSON and could not be loaded.", ex);
            }

            if (profile == null)
            {
                throw new ProfileStorageException("Profile '" + profileName + "' is empty or damaged.");
            }

            profile.Normalize();
            profile.ProfileName = profileName;
            _logger.Info("Profile loaded: " + profileName);
            return profile;
        }

        public void Save(ClickProfile profile)
        {
            if (profile == null)
            {
                throw new ArgumentNullException("profile");
            }
            ValidateProfileName(profile.ProfileName);

            profile.Normalize();
            string path = GetProfilePath(profile.ProfileName);
            try
            {
                if (!Directory.Exists(_profileDirectory))
                {
                    Directory.CreateDirectory(_profileDirectory);
                }
                string json = JsonConvert.SerializeObject(profile, _jsonSettings);
                File.WriteAllText(path, json, Encoding.UTF8);
                _logger.Info("Profile saved: " + profile.ProfileName);
            }
            catch (Exception ex)
            {
                _logger.Error("Could not save profile: " + path, ex);
                throw new ProfileStorageException("Could not save profile '" + profile.ProfileName + "': " + ex.Message, ex);
            }
        }

        public void Delete(string profileName)
        {
            string path = GetProfilePath(profileName);
            try
            {
                if (File.Exists(path))
                {
                    File.Delete(path);
                    _logger.Info("Profile deleted: " + profileName);
                }
            }
            catch (Exception ex)
            {
                _logger.Error("Could not delete profile: " + path, ex);
                throw new ProfileStorageException("Could not delete profile '" + profileName + "': " + ex.Message, ex);
            }
        }

        public void Rename(string oldName, string newName)
        {
            ValidateProfileName(newName);
            string oldPath = GetProfilePath(oldName);
            string newPath = GetProfilePath(newName);

            if (!File.Exists(oldPath))
            {
                throw new ProfileStorageException("Profile '" + oldName + "' was not found.");
            }
            if (File.Exists(newPath))
            {
                throw new ProfileStorageException("A profile named '" + newName + "' already exists.");
            }

            try
            {
                ClickProfile profile = Load(oldName);
                profile.ProfileName = newName;
                Save(profile);
                File.Delete(oldPath);
                _logger.Info("Profile renamed: " + oldName + " -> " + newName);
            }
            catch (ProfileStorageException)
            {
                throw;
            }
            catch (Exception ex)
            {
                throw new ProfileStorageException("Could not rename profile: " + ex.Message, ex);
            }
        }

        /// <summary>Throws when the name is empty or not usable as a file name.</summary>
        public void ValidateProfileName(string profileName)
        {
            if (string.IsNullOrWhiteSpace(profileName))
            {
                throw new ProfileStorageException("Profile name must not be empty.");
            }
            char[] invalid = Path.GetInvalidFileNameChars();
            if (profileName.IndexOfAny(invalid) >= 0)
            {
                throw new ProfileStorageException("Profile name contains characters that are not allowed in file names.");
            }
        }

        private string GetProfilePath(string profileName)
        {
            ValidateProfileName(profileName);
            return Path.Combine(_profileDirectory, profileName + ".json");
        }
    }
}
