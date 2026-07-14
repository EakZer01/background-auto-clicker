using System;
using System.Collections.Generic;
using BackgroundAutoClicker.Models;
using BackgroundAutoClicker.Services;

namespace BackgroundAutoClicker.ViewModels
{
    /// <summary>
    /// Edits hotkey bindings in the Settings window. Changes are applied to a
    /// copy and only committed via <see cref="TryApply"/>.
    /// </summary>
    public class SettingsViewModel : ViewModelBase
    {
        private string _startHotkey;
        private string _stopHotkey;
        private string _captureHotkey;
        private string _pauseResumeHotkey;
        private string _emergencyStopHotkey;
        private string _errorMessage;

        public SettingsViewModel(ApplicationSettings current)
        {
            if (current == null)
            {
                throw new ArgumentNullException("current");
            }
            _startHotkey = current.StartHotkey;
            _stopHotkey = current.StopHotkey;
            _captureHotkey = current.CapturePositionHotkey;
            _pauseResumeHotkey = current.PauseResumeHotkey;
            _emergencyStopHotkey = current.EmergencyStopHotkey;
        }

        public string StartHotkey
        {
            get { return _startHotkey; }
            set { SetProperty(ref _startHotkey, value); }
        }

        public string StopHotkey
        {
            get { return _stopHotkey; }
            set { SetProperty(ref _stopHotkey, value); }
        }

        public string CaptureHotkey
        {
            get { return _captureHotkey; }
            set { SetProperty(ref _captureHotkey, value); }
        }

        public string PauseResumeHotkey
        {
            get { return _pauseResumeHotkey; }
            set { SetProperty(ref _pauseResumeHotkey, value); }
        }

        public string EmergencyStopHotkey
        {
            get { return _emergencyStopHotkey; }
            set { SetProperty(ref _emergencyStopHotkey, value); }
        }

        public string ErrorMessage
        {
            get { return _errorMessage; }
            set { SetProperty(ref _errorMessage, value); }
        }

        /// <summary>
        /// Validates all key names and writes them into <paramref name="target"/>.
        /// Returns false and sets <see cref="ErrorMessage"/> when invalid.
        /// </summary>
        public bool TryApply(ApplicationSettings target)
        {
            if (target == null)
            {
                throw new ArgumentNullException("target");
            }

            KeyValuePair<string, string>[] entries = new KeyValuePair<string, string>[]
            {
                new KeyValuePair<string, string>("Start", _startHotkey),
                new KeyValuePair<string, string>("Stop", _stopHotkey),
                new KeyValuePair<string, string>("Capture Position", _captureHotkey),
                new KeyValuePair<string, string>("Pause/Resume", _pauseResumeHotkey),
                new KeyValuePair<string, string>("Emergency Stop", _emergencyStopHotkey)
            };

            HashSet<string> seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            foreach (KeyValuePair<string, string> entry in entries)
            {
                System.Windows.Input.Key parsed;
                if (!HotkeyService.TryParseKey(entry.Value, out parsed))
                {
                    ErrorMessage = "'" + entry.Value + "' is not a valid key name for " + entry.Key +
                        ". Use names such as F6, F7 or A.";
                    return false;
                }
                if (!seen.Add(parsed.ToString()))
                {
                    ErrorMessage = "The same key is assigned to more than one action (" + entry.Key + ").";
                    return false;
                }
            }

            target.StartHotkey = _startHotkey.Trim();
            target.StopHotkey = _stopHotkey.Trim();
            target.CapturePositionHotkey = _captureHotkey.Trim();
            target.PauseResumeHotkey = _pauseResumeHotkey.Trim();
            target.EmergencyStopHotkey = _emergencyStopHotkey.Trim();
            ErrorMessage = null;
            return true;
        }
    }
}
