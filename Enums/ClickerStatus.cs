namespace BackgroundAutoClicker.Enums
{
    /// <summary>
    /// Overall state of the click engine.
    /// </summary>
    public enum ClickerStatus
    {
        Idle = 0,
        Running = 1,
        Paused = 2,
        Stopping = 3,
        TargetNotFound = 4,
        Error = 5
    }
}
