using System;
using System.Runtime.InteropServices;
using System.Threading;
using BackgroundAutoClicker.Enums;
using BackgroundAutoClicker.Native;

namespace BackgroundAutoClicker.Services
{
    /// <summary>
    /// Sends clicks with window messages (PostMessage) directly to the target window.
    /// Never moves the user's physical mouse cursor.
    ///
    /// Limitations: applications using raw input, DirectInput, or reading the physical
    /// mouse state will ignore these messages. This is documented in README.md.
    /// </summary>
    public class BackgroundClickService : IClickService
    {
        // Descend at most this many child-window levels when locating the real
        // input window under the click point (emulators nest render windows).
        private const int MaxChildDepth = 16;

        // When the target's message queue is full (ERROR_NOT_ENOUGH_QUOTA), wait
        // briefly and retry so a slow target does not abort the whole loop.
        private const int QueueFullRetryCount = 10;
        private const int QueueFullRetryDelayMilliseconds = 25;

        private readonly LoggingService _logger;
        private readonly object _stateLock = new object();

        // Tracks a button left "down" by a MouseDown action so it can be released on stop.
        private MouseButtonType? _heldButton;
        private IntPtr _heldWindow;
        private int _heldX;
        private int _heldY;

        public BackgroundClickService(LoggingService logger)
        {
            if (logger == null)
            {
                throw new ArgumentNullException("logger");
            }
            _logger = logger;
        }

        public void Click(IntPtr windowHandle, int clientX, int clientY, MouseButtonType button, ClickActionType action)
        {
            if (windowHandle == IntPtr.Zero || !NativeMethods.IsWindow(windowHandle))
            {
                throw new InvalidOperationException("Target window no longer exists.");
            }

            // Many applications (browsers, emulators such as LDPlayer) receive
            // mouse input in a nested child window, not the top-level window.
            // Posting to the top-level window would be ignored and can overflow
            // its message queue, so descend to the child under the click point.
            POINT clientPoint = new POINT(clientX, clientY);
            IntPtr postTarget = ResolveInputWindowAtPoint(windowHandle, ref clientPoint);

            IntPtr lParam = NativeConstants.MakeLParam(clientPoint.X, clientPoint.Y);
            uint downMessage = GetDownMessage(button);
            uint upMessage = GetUpMessage(button);
            IntPtr downWParam = (IntPtr)GetButtonFlag(button);

            // Move first so the target sees the cursor "arrive" at the point.
            Post(postTarget, NativeConstants.WM_MOUSEMOVE, IntPtr.Zero, lParam);

            switch (action)
            {
                case ClickActionType.SingleClick:
                    Post(postTarget, downMessage, downWParam, lParam);
                    Post(postTarget, upMessage, IntPtr.Zero, lParam);
                    break;

                case ClickActionType.DoubleClick:
                    Post(postTarget, downMessage, downWParam, lParam);
                    Post(postTarget, upMessage, IntPtr.Zero, lParam);
                    Post(postTarget, GetDoubleClickMessage(button), downWParam, lParam);
                    Post(postTarget, upMessage, IntPtr.Zero, lParam);
                    break;

                case ClickActionType.MouseDown:
                    Post(postTarget, downMessage, downWParam, lParam);
                    lock (_stateLock)
                    {
                        _heldButton = button;
                        _heldWindow = postTarget;
                        _heldX = clientPoint.X;
                        _heldY = clientPoint.Y;
                    }
                    break;

                case ClickActionType.MouseUp:
                    Post(postTarget, upMessage, IntPtr.Zero, lParam);
                    lock (_stateLock)
                    {
                        _heldButton = null;
                    }
                    break;

                default:
                    throw new InvalidOperationException("Unsupported click action: " + action);
            }
        }

        /// <summary>
        /// Walks down the child-window chain to find the window that actually
        /// receives input at the given point, converting the coordinates into
        /// that window's client space along the way.
        /// </summary>
        private static IntPtr ResolveInputWindowAtPoint(IntPtr topWindow, ref POINT clientPoint)
        {
            IntPtr current = topWindow;
            for (int depth = 0; depth < MaxChildDepth; depth++)
            {
                IntPtr child = NativeMethods.ChildWindowFromPointEx(
                    current,
                    clientPoint,
                    NativeConstants.CWP_SKIPINVISIBLE | NativeConstants.CWP_SKIPDISABLED);

                if (child == IntPtr.Zero || child == current)
                {
                    break;
                }

                NativeMethods.MapWindowPoints(current, child, ref clientPoint, 1);
                current = child;
            }
            return current;
        }

        public void ReleaseStuckButtons(IntPtr windowHandle)
        {
            MouseButtonType? held;
            IntPtr heldWindow;
            int x;
            int y;
            lock (_stateLock)
            {
                held = _heldButton;
                heldWindow = _heldWindow;
                x = _heldX;
                y = _heldY;
                _heldButton = null;
            }

            // Release on the exact (child) window that received the down message.
            IntPtr target = heldWindow != IntPtr.Zero ? heldWindow : windowHandle;
            if (held == null || target == IntPtr.Zero || !NativeMethods.IsWindow(target))
            {
                return;
            }

            try
            {
                Post(target, GetUpMessage(held.Value), IntPtr.Zero, NativeConstants.MakeLParam(x, y));
                _logger.Info("Released stuck " + held.Value + " button on target window.");
            }
            catch (InvalidOperationException ex)
            {
                _logger.Warning("Could not release stuck mouse button: " + ex.Message);
            }
        }

        private void Post(IntPtr windowHandle, uint message, IntPtr wParam, IntPtr lParam)
        {
            for (int attempt = 0; ; attempt++)
            {
                if (NativeMethods.PostMessage(windowHandle, message, wParam, lParam))
                {
                    return;
                }

                int error = Marshal.GetLastWin32Error();

                // Queue full: the target is not draining its message queue fast
                // enough. Give it a moment and try again before giving up.
                if (error == NativeConstants.ERROR_NOT_ENOUGH_QUOTA && attempt < QueueFullRetryCount)
                {
                    Thread.Sleep(QueueFullRetryDelayMilliseconds);
                    continue;
                }

                _logger.Error("PostMessage 0x" + message.ToString("X4") + " failed. Win32 error: " + error);
                if (error == NativeConstants.ERROR_NOT_ENOUGH_QUOTA)
                {
                    throw new InvalidOperationException(
                        "The target window's message queue is full - it cannot keep up with the click rate. " +
                        "Increase Delay Before/After on your click points, or the target may not process " +
                        "window messages at all (see README limitations).");
                }
                throw new InvalidOperationException(
                    "Could not send a window message to the target (Win32 error " + error + ").");
            }
        }

        private static uint GetDownMessage(MouseButtonType button)
        {
            switch (button)
            {
                case MouseButtonType.Left:
                    return NativeConstants.WM_LBUTTONDOWN;
                case MouseButtonType.Right:
                    return NativeConstants.WM_RBUTTONDOWN;
                case MouseButtonType.Middle:
                    return NativeConstants.WM_MBUTTONDOWN;
                default:
                    throw new InvalidOperationException("Unsupported mouse button: " + button);
            }
        }

        private static uint GetUpMessage(MouseButtonType button)
        {
            switch (button)
            {
                case MouseButtonType.Left:
                    return NativeConstants.WM_LBUTTONUP;
                case MouseButtonType.Right:
                    return NativeConstants.WM_RBUTTONUP;
                case MouseButtonType.Middle:
                    return NativeConstants.WM_MBUTTONUP;
                default:
                    throw new InvalidOperationException("Unsupported mouse button: " + button);
            }
        }

        private static uint GetDoubleClickMessage(MouseButtonType button)
        {
            switch (button)
            {
                case MouseButtonType.Left:
                    return NativeConstants.WM_LBUTTONDBLCLK;
                case MouseButtonType.Right:
                    return NativeConstants.WM_RBUTTONDBLCLK;
                case MouseButtonType.Middle:
                    return NativeConstants.WM_MBUTTONDBLCLK;
                default:
                    throw new InvalidOperationException("Unsupported mouse button: " + button);
            }
        }

        private static uint GetButtonFlag(MouseButtonType button)
        {
            switch (button)
            {
                case MouseButtonType.Left:
                    return NativeConstants.MK_LBUTTON;
                case MouseButtonType.Right:
                    return NativeConstants.MK_RBUTTON;
                case MouseButtonType.Middle:
                    return NativeConstants.MK_MBUTTON;
                default:
                    return 0;
            }
        }
    }
}
