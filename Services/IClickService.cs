using System;
using BackgroundAutoClicker.Enums;

namespace BackgroundAutoClicker.Services
{
    /// <summary>
    /// Delivers a single mouse action to a target window at a client coordinate.
    /// Implemented by <see cref="BackgroundClickService"/> and <see cref="ForegroundClickService"/>.
    /// </summary>
    public interface IClickService
    {
        /// <summary>
        /// Performs one mouse action at the given client coordinate of the target window.
        /// Throws <see cref="InvalidOperationException"/> with a readable message on failure.
        /// </summary>
        void Click(IntPtr windowHandle, int clientX, int clientY, MouseButtonType button, ClickActionType action);

        /// <summary>
        /// Releases any mouse button this service may have left in the "down" state
        /// (used by Stop / Emergency Stop after a MouseDown action).
        /// </summary>
        void ReleaseStuckButtons(IntPtr windowHandle);
    }
}
