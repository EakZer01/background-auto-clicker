using System;
using System.Collections.Generic;
using System.Runtime.InteropServices;
using System.Windows.Input;
using System.Windows.Interop;
using BackgroundAutoClicker.Native;

namespace BackgroundAutoClicker.Services
{
    /// <summary>
    /// Logical actions that can be bound to global hotkeys.
    /// </summary>
    public enum HotkeyAction
    {
        Start = 1,
        Stop = 2,
        CapturePosition = 3,
        PauseResume = 4,
        EmergencyStop = 5
    }

    public class HotkeyPressedEventArgs : EventArgs
    {
        public HotkeyPressedEventArgs(HotkeyAction action)
        {
            Action = action;
        }

        public HotkeyAction Action { get; private set; }
    }

    /// <summary>
    /// Registers global hotkeys with RegisterHotKey against the main window's
    /// HwndSource and raises <see cref="HotkeyPressed"/> when one fires.
    /// Must be initialized and disposed on the UI thread.
    /// </summary>
    public class HotkeyService : IDisposable
    {
        private readonly LoggingService _logger;
        private readonly Dictionary<int, HotkeyAction> _registeredIds = new Dictionary<int, HotkeyAction>();

        private HwndSource _hwndSource;
        private bool _disposed;

        /// <summary>Raised on the UI thread when a registered hotkey is pressed.</summary>
        public event EventHandler<HotkeyPressedEventArgs> HotkeyPressed;

        public HotkeyService(LoggingService logger)
        {
            if (logger == null)
            {
                throw new ArgumentNullException("logger");
            }
            _logger = logger;
        }

        /// <summary>Attaches the WndProc hook. Call once after the main window has a handle.</summary>
        public void Initialize(HwndSource hwndSource)
        {
            if (hwndSource == null)
            {
                throw new ArgumentNullException("hwndSource");
            }
            if (_hwndSource != null)
            {
                return;
            }
            _hwndSource = hwndSource;
            _hwndSource.AddHook(WndProc);
        }

        /// <summary>
        /// Registers one hotkey from a WPF key name such as "F6". Returns null on
        /// success or a readable error message on failure (never throws for
        /// registration conflicts).
        /// </summary>
        public string RegisterHotkey(HotkeyAction action, string keyName)
        {
            if (_hwndSource == null)
            {
                return "Hotkey system is not initialized yet.";
            }

            Key key;
            if (!TryParseKey(keyName, out key))
            {
                return "'" + keyName + "' is not a recognized key name.";
            }

            uint virtualKey = (uint)KeyInterop.VirtualKeyFromKey(key);
            int id = (int)action;

            // Re-registering the same action replaces the previous binding.
            UnregisterHotkey(action);

            if (!NativeMethods.RegisterHotKey(_hwndSource.Handle, id, NativeConstants.MOD_NOREPEAT, virtualKey))
            {
                int error = Marshal.GetLastWin32Error();
                string reason = error == NativeConstants.ERROR_HOTKEY_ALREADY_REGISTERED
                    ? "it is already in use by another application"
                    : "Win32 error " + error;
                string message = "Could not register hotkey " + keyName + " for " + action + " (" + reason + ").";
                _logger.Warning(message);
                return message;
            }

            _registeredIds[id] = action;
            _logger.Info("Hotkey registered: " + keyName + " -> " + action);
            return null;
        }

        public void UnregisterHotkey(HotkeyAction action)
        {
            int id = (int)action;
            if (_hwndSource != null && _registeredIds.ContainsKey(id))
            {
                if (!NativeMethods.UnregisterHotKey(_hwndSource.Handle, id))
                {
                    _logger.Warning("UnregisterHotKey failed for " + action +
                        ". Win32 error: " + Marshal.GetLastWin32Error());
                }
                _registeredIds.Remove(id);
            }
        }

        public void UnregisterAll()
        {
            if (_hwndSource == null)
            {
                return;
            }
            List<int> ids = new List<int>(_registeredIds.Keys);
            foreach (int id in ids)
            {
                if (!NativeMethods.UnregisterHotKey(_hwndSource.Handle, id))
                {
                    _logger.Warning("UnregisterHotKey failed for id " + id +
                        ". Win32 error: " + Marshal.GetLastWin32Error());
                }
            }
            _registeredIds.Clear();
            _logger.Info("All hotkeys unregistered.");
        }

        public static bool TryParseKey(string keyName, out Key key)
        {
            key = Key.None;
            if (string.IsNullOrWhiteSpace(keyName))
            {
                return false;
            }
            return Enum.TryParse(keyName.Trim(), true, out key) && key != Key.None;
        }

        private IntPtr WndProc(IntPtr hwnd, int msg, IntPtr wParam, IntPtr lParam, ref bool handled)
        {
            if (msg == (int)NativeConstants.WM_HOTKEY)
            {
                int id = wParam.ToInt32();
                HotkeyAction action;
                if (_registeredIds.TryGetValue(id, out action))
                {
                    EventHandler<HotkeyPressedEventArgs> handler = HotkeyPressed;
                    if (handler != null)
                    {
                        handler(this, new HotkeyPressedEventArgs(action));
                    }
                    handled = true;
                }
            }
            return IntPtr.Zero;
        }

        public void Dispose()
        {
            if (_disposed)
            {
                return;
            }
            _disposed = true;

            UnregisterAll();
            if (_hwndSource != null)
            {
                _hwndSource.RemoveHook(WndProc);
                _hwndSource = null;
            }
        }
    }
}
