namespace BackgroundAutoClicker.Models
{
    /// <summary>
    /// Global application settings, stored at %AppData%\BackgroundAutoClicker\settings.json.
    /// Hotkeys are stored as WPF <see cref="System.Windows.Input.Key"/> names, e.g. "F6".
    /// </summary>
    public class ApplicationSettings
    {
        public ApplicationSettings()
        {
            StartHotkey = "F6";
            StopHotkey = "F7";
            CapturePositionHotkey = "F8";
            PauseResumeHotkey = "F9";
            // Not F12: Windows permanently reserves F12 for the system debugger
            // (UserDebuggerHotKey), so RegisterHotKey(F12) fails on most machines.
            EmergencyStopHotkey = "F11";
            LastProfileName = string.Empty;
        }

        public string StartHotkey { get; set; }

        public string StopHotkey { get; set; }

        public string CapturePositionHotkey { get; set; }

        public string PauseResumeHotkey { get; set; }

        public string EmergencyStopHotkey { get; set; }

        /// <summary>Profile that was selected when the application was last closed.</summary>
        public string LastProfileName { get; set; }

        /// <summary>Replaces null values after deserialization of a damaged settings file.</summary>
        public void Normalize()
        {
            ApplicationSettings defaults = new ApplicationSettings();
            if (string.IsNullOrEmpty(StartHotkey))
            {
                StartHotkey = defaults.StartHotkey;
            }
            if (string.IsNullOrEmpty(StopHotkey))
            {
                StopHotkey = defaults.StopHotkey;
            }
            if (string.IsNullOrEmpty(CapturePositionHotkey))
            {
                CapturePositionHotkey = defaults.CapturePositionHotkey;
            }
            if (string.IsNullOrEmpty(PauseResumeHotkey))
            {
                PauseResumeHotkey = defaults.PauseResumeHotkey;
            }
            if (string.IsNullOrEmpty(EmergencyStopHotkey))
            {
                EmergencyStopHotkey = defaults.EmergencyStopHotkey;
            }
            if (LastProfileName == null)
            {
                LastProfileName = string.Empty;
            }
        }
    }
}
