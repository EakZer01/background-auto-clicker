using System;

namespace BackgroundAutoClicker.Models
{
    /// <summary>
    /// A top-level window that can be targeted by the clicker.
    /// </summary>
    public class TargetWindow
    {
        public TargetWindow(IntPtr handle, string windowTitle, string processName, int processId)
        {
            Handle = handle;
            WindowTitle = windowTitle ?? string.Empty;
            ProcessName = processName ?? string.Empty;
            ProcessId = processId;
        }

        public IntPtr Handle { get; private set; }

        public string WindowTitle { get; private set; }

        public string ProcessName { get; private set; }

        public int ProcessId { get; private set; }

        /// <summary>Display string used by the window ComboBox.</summary>
        public string DisplayName
        {
            get { return string.Format("{0}  [{1}]", WindowTitle, ProcessName); }
        }

        public string HandleHex
        {
            get { return "0x" + Handle.ToInt64().ToString("X8"); }
        }

        public override string ToString()
        {
            return DisplayName;
        }
    }
}
