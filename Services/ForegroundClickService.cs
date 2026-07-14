using System;
using System.Runtime.InteropServices;
using System.Threading;
using BackgroundAutoClicker.Enums;
using BackgroundAutoClicker.Native;

namespace BackgroundAutoClicker.Services
{
    /// <summary>
    /// Brings the target window to the foreground and clicks with SendInput.
    /// This moves the real mouse cursor and changes the active window; it can
    /// optionally restore the cursor position afterwards.
    /// </summary>
    public class ForegroundClickService : IClickService
    {
        // Small pause after focusing / moving so the target can process the change.
        private const int FocusSettleMilliseconds = 60;
        private const int MoveSettleMilliseconds = 15;
        private const int DoubleClickGapMilliseconds = 40;

        private readonly LoggingService _logger;
        private readonly object _stateLock = new object();

        private MouseButtonType? _heldButton;

        /// <summary>When true, the cursor is returned to its original position after each action.</summary>
        public bool RestoreMousePosition { get; set; }

        public ForegroundClickService(LoggingService logger)
        {
            if (logger == null)
            {
                throw new ArgumentNullException("logger");
            }
            _logger = logger;
            RestoreMousePosition = true;
        }

        public void Click(IntPtr windowHandle, int clientX, int clientY, MouseButtonType button, ClickActionType action)
        {
            if (windowHandle == IntPtr.Zero || !NativeMethods.IsWindow(windowHandle))
            {
                throw new InvalidOperationException("Target window no longer exists.");
            }

            POINT originalCursor;
            bool hasOriginalCursor = NativeMethods.GetCursorPos(out originalCursor);

            BringToForeground(windowHandle);

            POINT screenPoint = new POINT(clientX, clientY);
            if (!NativeMethods.ClientToScreen(windowHandle, ref screenPoint))
            {
                throw new InvalidOperationException("Could not convert the click point to screen coordinates.");
            }

            MoveCursorAbsolute(screenPoint.X, screenPoint.Y);
            Thread.Sleep(MoveSettleMilliseconds);

            switch (action)
            {
                case ClickActionType.SingleClick:
                    SendButton(button, true);
                    SendButton(button, false);
                    break;

                case ClickActionType.DoubleClick:
                    SendButton(button, true);
                    SendButton(button, false);
                    Thread.Sleep(DoubleClickGapMilliseconds);
                    SendButton(button, true);
                    SendButton(button, false);
                    break;

                case ClickActionType.MouseDown:
                    SendButton(button, true);
                    lock (_stateLock)
                    {
                        _heldButton = button;
                    }
                    break;

                case ClickActionType.MouseUp:
                    SendButton(button, false);
                    lock (_stateLock)
                    {
                        _heldButton = null;
                    }
                    break;

                default:
                    throw new InvalidOperationException("Unsupported click action: " + action);
            }

            // Do not restore the cursor while a button is held; dragging away would
            // change what the target window sees.
            bool buttonHeld;
            lock (_stateLock)
            {
                buttonHeld = _heldButton != null;
            }
            if (RestoreMousePosition && hasOriginalCursor && !buttonHeld)
            {
                if (!NativeMethods.SetCursorPos(originalCursor.X, originalCursor.Y))
                {
                    _logger.Warning("SetCursorPos failed. Win32 error: " + Marshal.GetLastWin32Error());
                }
            }
        }

        public void ReleaseStuckButtons(IntPtr windowHandle)
        {
            MouseButtonType? held;
            lock (_stateLock)
            {
                held = _heldButton;
                _heldButton = null;
            }
            if (held == null)
            {
                return;
            }

            try
            {
                SendButton(held.Value, false);
                _logger.Info("Released stuck " + held.Value + " button via SendInput.");
            }
            catch (InvalidOperationException ex)
            {
                _logger.Warning("Could not release stuck mouse button: " + ex.Message);
            }
        }

        private void BringToForeground(IntPtr windowHandle)
        {
            if (NativeMethods.IsIconic(windowHandle))
            {
                NativeMethods.ShowWindow(windowHandle, NativeConstants.SW_RESTORE);
            }

            if (NativeMethods.GetForegroundWindow() == windowHandle)
            {
                return;
            }

            // SetForegroundWindow can be refused by Windows (foreground lock). Retry once.
            if (!NativeMethods.SetForegroundWindow(windowHandle))
            {
                Thread.Sleep(FocusSettleMilliseconds);
                if (!NativeMethods.SetForegroundWindow(windowHandle))
                {
                    throw new InvalidOperationException(
                        "Could not bring the target window to the foreground. " +
                        "Windows may be blocking focus changes.");
                }
            }
            Thread.Sleep(FocusSettleMilliseconds);
        }

        private void MoveCursorAbsolute(int screenX, int screenY)
        {
            // Normalize to the 0..65535 virtual-desktop space required by
            // MOUSEEVENTF_ABSOLUTE | MOUSEEVENTF_VIRTUALDESK.
            int virtualLeft = NativeMethods.GetSystemMetrics(NativeConstants.SM_XVIRTUALSCREEN);
            int virtualTop = NativeMethods.GetSystemMetrics(NativeConstants.SM_YVIRTUALSCREEN);
            int virtualWidth = NativeMethods.GetSystemMetrics(NativeConstants.SM_CXVIRTUALSCREEN);
            int virtualHeight = NativeMethods.GetSystemMetrics(NativeConstants.SM_CYVIRTUALSCREEN);

            if (virtualWidth <= 0 || virtualHeight <= 0)
            {
                throw new InvalidOperationException("Could not read the virtual screen size.");
            }

            long normalizedX = ((long)(screenX - virtualLeft) * NativeConstants.ABSOLUTE_COORD_MAX) / (virtualWidth - 1);
            long normalizedY = ((long)(screenY - virtualTop) * NativeConstants.ABSOLUTE_COORD_MAX) / (virtualHeight - 1);

            INPUT[] inputs = new INPUT[1];
            inputs[0].type = NativeConstants.INPUT_MOUSE;
            inputs[0].U.mi.dx = (int)normalizedX;
            inputs[0].U.mi.dy = (int)normalizedY;
            inputs[0].U.mi.dwFlags = NativeConstants.MOUSEEVENTF_MOVE |
                                     NativeConstants.MOUSEEVENTF_ABSOLUTE |
                                     NativeConstants.MOUSEEVENTF_VIRTUALDESK;
            Send(inputs);
        }

        private void SendButton(MouseButtonType button, bool down)
        {
            INPUT[] inputs = new INPUT[1];
            inputs[0].type = NativeConstants.INPUT_MOUSE;
            inputs[0].U.mi.dwFlags = GetButtonFlag(button, down);
            Send(inputs);
        }

        private void Send(INPUT[] inputs)
        {
            uint sent = NativeMethods.SendInput((uint)inputs.Length, inputs, INPUT.Size);
            if (sent != (uint)inputs.Length)
            {
                int error = Marshal.GetLastWin32Error();
                _logger.Error("SendInput failed. Win32 error: " + error);
                throw new InvalidOperationException("SendInput failed (Win32 error " + error + ").");
            }
        }

        private static uint GetButtonFlag(MouseButtonType button, bool down)
        {
            switch (button)
            {
                case MouseButtonType.Left:
                    return down ? NativeConstants.MOUSEEVENTF_LEFTDOWN : NativeConstants.MOUSEEVENTF_LEFTUP;
                case MouseButtonType.Right:
                    return down ? NativeConstants.MOUSEEVENTF_RIGHTDOWN : NativeConstants.MOUSEEVENTF_RIGHTUP;
                case MouseButtonType.Middle:
                    return down ? NativeConstants.MOUSEEVENTF_MIDDLEDOWN : NativeConstants.MOUSEEVENTF_MIDDLEUP;
                default:
                    throw new InvalidOperationException("Unsupported mouse button: " + button);
            }
        }
    }
}
