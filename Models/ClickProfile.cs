using System;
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
            UseRelativeCoordinates = true;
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

        /// <summary>
        /// When true, click points are scaled to the target's current client size
        /// relative to the reference size recorded when they were captured, so the
        /// same points keep working after the window is resized.
        /// </summary>
        public bool UseRelativeCoordinates { get; set; }

        /// <summary>Client width the points were captured at (0 = not recorded, no scaling).</summary>
        public int ReferenceClientWidth { get; set; }

        /// <summary>Client height the points were captured at (0 = not recorded, no scaling).</summary>
        public int ReferenceClientHeight { get; set; }

        public List<ClickPoint> ClickPoints { get; set; }

        [Newtonsoft.Json.JsonIgnore]
        public bool HasReferenceSize
        {
            get { return ReferenceClientWidth > 0 && ReferenceClientHeight > 0; }
        }

        /// <summary>
        /// Converts a stored point (in reference-size space) to the target's
        /// current client size. Returns the point unchanged when scaling is off
        /// or no reference size was recorded.
        /// </summary>
        public void ScalePoint(int storedX, int storedY, int currentWidth, int currentHeight, out int scaledX, out int scaledY)
        {
            if (!UseRelativeCoordinates || !HasReferenceSize || currentWidth <= 0 || currentHeight <= 0)
            {
                scaledX = storedX;
                scaledY = storedY;
                return;
            }
            scaledX = (int)Math.Round((double)storedX * currentWidth / ReferenceClientWidth);
            scaledY = (int)Math.Round((double)storedY * currentHeight / ReferenceClientHeight);
        }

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
            if (ReferenceClientWidth < 0)
            {
                ReferenceClientWidth = 0;
            }
            if (ReferenceClientHeight < 0)
            {
                ReferenceClientHeight = 0;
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
                UseRelativeCoordinates = UseRelativeCoordinates,
                ReferenceClientWidth = ReferenceClientWidth,
                ReferenceClientHeight = ReferenceClientHeight,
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
