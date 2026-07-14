namespace BackgroundAutoClicker.Enums
{
    /// <summary>
    /// How click commands are delivered to the target window.
    /// </summary>
    public enum ClickMode
    {
        /// <summary>
        /// Sends window messages (WM_LBUTTONDOWN, ...) directly to the target window.
        /// Does not move the real mouse cursor. May not work with applications that
        /// use raw input, DirectInput or read the physical mouse state.
        /// </summary>
        Background = 0,

        /// <summary>
        /// Brings the target window to the foreground and uses SendInput.
        /// Moves the real mouse cursor and changes window focus.
        /// </summary>
        Foreground = 1
    }
}
