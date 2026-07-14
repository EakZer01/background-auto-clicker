using System.Collections.Generic;
using BackgroundAutoClicker.Enums;

namespace BackgroundAutoClicker.Models
{
    /// <summary>
    /// A saved configuration: target window identity, click mode, options and click points.
    /// Serialized to JSON in %AppData%\BackgroundAutoClicker\Profiles.
    /// </summary>
    public class ClickProfile
    {
        public ClickProfile()
        {
            ProfileName = "New Profile";
            WindowTitle = string.Empty;
            ProcessName = string.Empty;
            ClickMode = ClickMode.Background;
            LoopEnabled = true;
            RestoreMousePosition = true;
            UseRandomDelay = false;
            MinimumDelayMilliseconds = 50;
            MaximumDelayMilliseconds = 150;
            ClickPoints = new List<ClickPoint>();
        }

        public string ProfileName { get; set; }

        /// <summary>Window title of the target, used to re-find the window when loading.</summary>
        public string WindowTitle { get; set; }

        /// <summary>Process name of the target, used to re-find the window when loading.</summary>
        public string ProcessName { get; set; }

        public ClickMode ClickMode { get; set; }

        public bool LoopEnabled { get; set; }

        /// <summary>Foreground mode only: restore the cursor to its original position after clicking.</summary>
        public bool RestoreMousePosition { get; set; }

        public bool UseRandomDelay { get; set; }

        public int MinimumDelayMilliseconds { get; set; }

        public int MaximumDelayMilliseconds { get; set; }

        public List<ClickPoint> ClickPoints { get; set; }

        /// <summary>
        /// Fixes null collections and invalid ranges after deserialization so a damaged
        /// profile never crashes the application.
        /// </summary>
        public void Normalize()
        {
            if (ProfileName == null)
            {
                ProfileName = "Unnamed Profile";
            }
            if (WindowTitle == null)
            {
                WindowTitle = string.Empty;
            }
            if (ProcessName == null)
            {
                ProcessName = string.Empty;
            }
            if (ClickPoints == null)
            {
                ClickPoints = new List<ClickPoint>();
            }
            ClickPoints.RemoveAll(p => p == null);

            if (MinimumDelayMilliseconds < 0)
            {
                MinimumDelayMilliseconds = 0;
            }
            if (MaximumDelayMilliseconds < MinimumDelayMilliseconds)
            {
                MaximumDelayMilliseconds = MinimumDelayMilliseconds;
            }

            // Re-normalize ordering: unique, 1-based, stable.
            ClickPoints.Sort((a, b) => a.Order.CompareTo(b.Order));
            for (int i = 0; i < ClickPoints.Count; i++)
            {
                ClickPoints[i].Order = i + 1;
                if (ClickPoints[i].RepeatCount <= 0)
                {
                    ClickPoints[i].RepeatCount = 1;
                }
                if (ClickPoints[i].Name == null)
                {
                    ClickPoints[i].Name = "Point " + (i + 1);
                }
            }
        }

        public ClickProfile Clone()
        {
            ClickProfile copy = new ClickProfile
            {
                ProfileName = ProfileName,
                WindowTitle = WindowTitle,
                ProcessName = ProcessName,
                ClickMode = ClickMode,
                LoopEnabled = LoopEnabled,
                RestoreMousePosition = RestoreMousePosition,
                UseRandomDelay = UseRandomDelay,
                MinimumDelayMilliseconds = MinimumDelayMilliseconds,
                MaximumDelayMilliseconds = MaximumDelayMilliseconds,
                ClickPoints = new List<ClickPoint>()
            };
            foreach (ClickPoint point in ClickPoints)
            {
                copy.ClickPoints.Add(point.Clone());
            }
            return copy;
        }
    }
}
