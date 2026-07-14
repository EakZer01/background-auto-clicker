using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Text;
using BackgroundAutoClicker.Models;
using BackgroundAutoClicker.Native;

namespace BackgroundAutoClicker.Services
{
    /// <summary>
    /// Enumerates candidate target windows and provides coordinate / validity helpers.
    /// </summary>
    public class WindowService
    {
        private readonly LoggingService _logger;

        public WindowService(LoggingService logger)
        {
            if (logger == null)
            {
                throw new ArgumentNullException("logger");
            }
            _logger = logger;
        }

        /// <summary>
        /// Lists visible top-level windows with a non-empty title, excluding windows
        /// owned by this process.
        /// </summary>
        public List<TargetWindow> GetOpenWindows()
        {
            List<TargetWindow> windows = new List<TargetWindow>();
            int ownProcessId = Process.GetCurrentProcess().Id;

            NativeMethods.EnumWindowsProc callback = delegate (IntPtr hWnd, IntPtr lParam)
            {
                try
                {
                    if (!NativeMethods.IsWindowVisible(hWnd))
                    {
                        return true;
                    }

                    int titleLength = NativeMethods.GetWindowTextLength(hWnd);
                    if (titleLength == 0)
                    {
                        return true;
                    }

                    StringBuilder titleBuilder = new StringBuilder(titleLength + 1);
                    NativeMethods.GetWindowText(hWnd, titleBuilder, titleBuilder.Capacity);
                    string title = titleBuilder.ToString();
                    if (string.IsNullOrWhiteSpace(title))
                    {
                        return true;
                    }

                    uint processId;
                    NativeMethods.GetWindowThreadProcessId(hWnd, out processId);
                    if (processId == 0 || (int)processId == ownProcessId)
                    {
                        return true;
                    }

                    string processName = GetProcessNameSafe((int)processId);
                    windows.Add(new TargetWindow(hWnd, title, processName, (int)processId));
                }
                catch (Exception ex)
                {
                    // One bad window must not abort the whole enumeration.
                    _logger.Warning("Failed to inspect window: " + ex.Message);
                }
                return true;
            };

            if (!NativeMethods.EnumWindows(callback, IntPtr.Zero))
            {
                _logger.Error("EnumWindows failed. Win32 error: " +
                    System.Runtime.InteropServices.Marshal.GetLastWin32Error());
            }

            windows.Sort((a, b) => string.Compare(a.WindowTitle, b.WindowTitle, StringComparison.OrdinalIgnoreCase));
            return windows;
        }

        /// <summary>
        /// Tries to re-find a window from a saved profile, matching process name first
        /// and then window title (exact, then prefix).
        /// </summary>
        public TargetWindow FindWindow(string processName, string windowTitle)
        {
            List<TargetWindow> windows = GetOpenWindows();
            TargetWindow byTitleAndProcess = null;
            TargetWindow byProcess = null;
            TargetWindow byTitle = null;

            foreach (TargetWindow window in windows)
            {
                bool processMatches = !string.IsNullOrEmpty(processName) &&
                    string.Equals(window.ProcessName, processName, StringComparison.OrdinalIgnoreCase);
                bool titleMatches = !string.IsNullOrEmpty(windowTitle) &&
                    string.Equals(window.WindowTitle, windowTitle, StringComparison.OrdinalIgnoreCase);

                if (processMatches && titleMatches)
                {
                    byTitleAndProcess = window;
                    break;
                }
                if (processMatches && byProcess == null)
                {
                    byProcess = window;
                }
                if (titleMatches && byTitle == null)
                {
                    byTitle = window;
                }
            }

            if (byTitleAndProcess != null)
            {
                return byTitleAndProcess;
            }
            if (byProcess != null)
            {
                return byProcess;
            }
            return byTitle;
        }

        /// <summary>True when the handle still refers to an existing window.</summary>
        public bool IsWindowAlive(IntPtr handle)
        {
            return handle != IntPtr.Zero && NativeMethods.IsWindow(handle);
        }

        /// <summary>
        /// Checks that a client coordinate lies inside the window's client area.
        /// Returns false when the window is gone.
        /// </summary>
        public bool IsPointInsideClientArea(IntPtr handle, int x, int y)
        {
            if (!IsWindowAlive(handle))
            {
                return false;
            }
            RECT clientRect;
            if (!NativeMethods.GetClientRect(handle, out clientRect))
            {
                _logger.Warning("GetClientRect failed. Win32 error: " +
                    System.Runtime.InteropServices.Marshal.GetLastWin32Error());
                return false;
            }
            return x >= 0 && y >= 0 && x < clientRect.Width && y < clientRect.Height;
        }

        /// <summary>Gets the client area size, or false when the window is gone.</summary>
        public bool TryGetClientSize(IntPtr handle, out int width, out int height)
        {
            width = 0;
            height = 0;
            if (!IsWindowAlive(handle))
            {
                return false;
            }
            RECT clientRect;
            if (!NativeMethods.GetClientRect(handle, out clientRect))
            {
                return false;
            }
            width = clientRect.Width;
            height = clientRect.Height;
            return true;
        }

        /// <summary>
        /// Converts the current physical cursor position to client coordinates of the
        /// given window. Returns false when the cursor is outside the client area.
        /// </summary>
        public bool TryGetCursorClientPosition(IntPtr handle, out int clientX, out int clientY)
        {
            clientX = 0;
            clientY = 0;

            if (!IsWindowAlive(handle))
            {
                return false;
            }

            POINT cursor;
            if (!NativeMethods.GetCursorPos(out cursor))
            {
                _logger.Warning("GetCursorPos failed. Win32 error: " +
                    System.Runtime.InteropServices.Marshal.GetLastWin32Error());
                return false;
            }

            POINT client = cursor;
            if (!NativeMethods.ScreenToClient(handle, ref client))
            {
                return false;
            }

            clientX = client.X;
            clientY = client.Y;
            return IsPointInsideClientArea(handle, client.X, client.Y);
        }

        private static string GetProcessNameSafe(int processId)
        {
            try
            {
                using (Process process = Process.GetProcessById(processId))
                {
                    return process.ProcessName;
                }
            }
            catch (ArgumentException)
            {
                return "unknown"; // Process exited between enumeration and lookup.
            }
            catch (InvalidOperationException)
            {
                return "unknown";
            }
        }
    }
}
