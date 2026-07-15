using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using BackgroundAutoClicker.Enums;
using BackgroundAutoClicker.Models;

namespace BackgroundAutoClicker.Services
{
    /// <summary>
    /// Progress snapshot raised while the click loop is running.
    /// </summary>
    public class ClickEngineProgressEventArgs : EventArgs
    {
        public ClickEngineProgressEventArgs(string currentPointName, long totalClicks, long totalCycles, DateTime? startedAt)
        {
            CurrentPointName = currentPointName;
            TotalClicks = totalClicks;
            TotalCycles = totalCycles;
            StartedAt = startedAt;
        }

        public string CurrentPointName { get; private set; }
        public long TotalClicks { get; private set; }
        public long TotalCycles { get; private set; }
        public DateTime? StartedAt { get; private set; }
    }

    public class ClickEngineStatusEventArgs : EventArgs
    {
        public ClickEngineStatusEventArgs(ClickerStatus status, string message)
        {
            Status = status;
            Message = message;
        }

        public ClickerStatus Status { get; private set; }
        public string Message { get; private set; }
    }

    /// <summary>
    /// Runs the click loop on a background task. Fully cancellable via
    /// CancellationToken (including during delays), supports pause/resume without
    /// restarting the loop, and guarantees only one loop runs at a time.
    /// </summary>
    public class ClickEngineService
    {
        private const int PausePollMilliseconds = 100;
        private const int TargetCheckDuringPauseMilliseconds = 500;

        // Floor applied after every click so zero-delay profiles cannot flood the
        // target's message queue (PostMessage quota) or spin the CPU (~100 cps max).
        private const int MinimumClickGapMilliseconds = 10;

        private readonly LoggingService _logger;
        private readonly WindowService _windowService;
        private readonly Random _random = new Random();
        private readonly object _syncRoot = new object();

        private CancellationTokenSource _cancellationSource;
        private Task _runningTask;
        private volatile bool _isPaused;
        private ClickerStatus _status = ClickerStatus.Idle;

        private long _totalClicks;
        private long _totalCycles;
        private DateTime? _startedAt;

        /// <summary>Raised on a background thread. Subscribers must marshal to the UI thread.</summary>
        public event EventHandler<ClickEngineStatusEventArgs> StatusChanged;

        /// <summary>Raised on a background thread. Subscribers must marshal to the UI thread.</summary>
        public event EventHandler<ClickEngineProgressEventArgs> ProgressChanged;

        public ClickEngineService(LoggingService logger, WindowService windowService)
        {
            if (logger == null)
            {
                throw new ArgumentNullException("logger");
            }
            if (windowService == null)
            {
                throw new ArgumentNullException("windowService");
            }
            _logger = logger;
            _windowService = windowService;
        }

        public ClickerStatus Status
        {
            get
            {
                lock (_syncRoot)
                {
                    return _status;
                }
            }
        }

        public bool IsRunning
        {
            get
            {
                lock (_syncRoot)
                {
                    return _runningTask != null && !_runningTask.IsCompleted;
                }
            }
        }

        public bool IsPaused
        {
            get { return _isPaused; }
        }

        /// <summary>
        /// Starts the click loop. Returns false (without side effects) when a loop
        /// is already running, so pressing Start twice can never create two loops.
        /// </summary>
        public bool Start(ClickProfile profile, IntPtr targetHandle, IClickService clickService)
        {
            if (profile == null)
            {
                throw new ArgumentNullException("profile");
            }
            if (clickService == null)
            {
                throw new ArgumentNullException("clickService");
            }

            // Snapshot the profile so edits made in the UI while running do not
            // affect the loop mid-flight.
            ClickProfile snapshot = profile.Clone();
            List<ClickPoint> enabledPoints = snapshot.ClickPoints
                .Where(p => p.IsEnabled && p.IsValid)
                .OrderBy(p => p.Order)
                .ToList();

            if (enabledPoints.Count == 0)
            {
                throw new InvalidOperationException("No enabled click points to run.");
            }

            CancellationTokenSource source;
            lock (_syncRoot)
            {
                if (_runningTask != null && !_runningTask.IsCompleted)
                {
                    return false;
                }

                source = new CancellationTokenSource();
                _cancellationSource = source;
                _isPaused = false;
                _totalClicks = 0;
                _totalCycles = 0;
                _startedAt = DateTime.Now;

                _runningTask = Task.Run(() => RunLoopAsync(snapshot, enabledPoints, targetHandle, clickService, source.Token));
            }

            _logger.Info("Click loop started (" + enabledPoints.Count + " points, mode: " + snapshot.ClickMode + ").");
            return true;
        }

        /// <summary>Requests a stop. Safe to call from any thread and when idle.</summary>
        public void Stop()
        {
            CancellationTokenSource source;
            lock (_syncRoot)
            {
                source = _cancellationSource;
            }
            if (source != null)
            {
                SetStatus(ClickerStatus.Stopping, "Stopping...");
                try
                {
                    source.Cancel();
                }
                catch (ObjectDisposedException)
                {
                    // The loop finished and disposed the source concurrently; nothing to do.
                }
            }
            _isPaused = false;
        }

        /// <summary>Waits for the running loop to finish. Used during shutdown.</summary>
        public Task StopAndWaitAsync()
        {
            Task running;
            lock (_syncRoot)
            {
                running = _runningTask;
            }
            Stop();
            return running ?? Task.CompletedTask;
        }

        public void Pause()
        {
            if (IsRunning && !_isPaused)
            {
                _isPaused = true;
                SetStatus(ClickerStatus.Paused, "Paused.");
                _logger.Info("Click loop paused.");
            }
        }

        public void Resume()
        {
            if (IsRunning && _isPaused)
            {
                _isPaused = false;
                SetStatus(ClickerStatus.Running, "Resumed.");
                _logger.Info("Click loop resumed.");
            }
        }

        private async Task RunLoopAsync(
            ClickProfile profile,
            List<ClickPoint> points,
            IntPtr targetHandle,
            IClickService clickService,
            CancellationToken token)
        {
            ClickerStatus finalStatus = ClickerStatus.Idle;
            string finalMessage = "Idle.";

            SetStatus(ClickerStatus.Running, "Running.");

            try
            {
                bool keepLooping = true;
                while (keepLooping && !token.IsCancellationRequested)
                {
                    foreach (ClickPoint point in points)
                    {
                        token.ThrowIfCancellationRequested();
                        await WaitWhilePausedAsync(targetHandle, token).ConfigureAwait(false);

                        EnsureTargetAlive(targetHandle);
                        RaiseProgress(point.Name);

                        await DelayAsync(GetDelay(profile, point.DelayBeforeMilliseconds), token).ConfigureAwait(false);

                        for (int repeat = 0; repeat < point.RepeatCount; repeat++)
                        {
                            token.ThrowIfCancellationRequested();
                            await WaitWhilePausedAsync(targetHandle, token).ConfigureAwait(false);

                            EnsureTargetAlive(targetHandle);

                            // Scale from the reference client size (recorded at capture
                            // time) to the target's current client size, so points keep
                            // working after the window is resized.
                            int clickX;
                            int clickY;
                            GetScaledPoint(profile, point, targetHandle, out clickX, out clickY);

                            if (!_windowService.IsPointInsideClientArea(targetHandle, clickX, clickY))
                            {
                                throw new InvalidOperationException(
                                    "Point '" + point.Name + "' (" + clickX + ", " + clickY +
                                    ") is outside the target window's client area.");
                            }

                            clickService.Click(targetHandle, clickX, clickY, point.Button, point.Action);
                            Interlocked.Increment(ref _totalClicks);
                            RaiseProgress(point.Name);

                            // Small gap between repeats so repeated clicks are distinguishable.
                            if (repeat < point.RepeatCount - 1)
                            {
                                await DelayAsync(Math.Max(GetDelay(profile, 0), MinimumClickGapMilliseconds), token).ConfigureAwait(false);
                            }
                        }

                        await DelayAsync(Math.Max(GetDelay(profile, point.DelayAfterMilliseconds), MinimumClickGapMilliseconds), token).ConfigureAwait(false);
                    }

                    Interlocked.Increment(ref _totalCycles);
                    RaiseProgress(null);
                    keepLooping = profile.LoopEnabled;
                }

                finalMessage = profile.LoopEnabled ? "Stopped." : "Finished all points.";
            }
            catch (OperationCanceledException)
            {
                finalMessage = "Stopped.";
                _logger.Info("Click loop cancelled.");
            }
            catch (TargetWindowLostException ex)
            {
                finalStatus = ClickerStatus.TargetNotFound;
                finalMessage = ex.Message;
                _logger.Warning("Target window lost: " + ex.Message);
            }
            catch (InvalidOperationException ex)
            {
                finalStatus = ClickerStatus.Error;
                finalMessage = ex.Message;
                _logger.Error("Click loop error.", ex);
            }
            catch (Exception ex)
            {
                finalStatus = ClickerStatus.Error;
                finalMessage = "Unexpected error: " + ex.Message;
                _logger.Error("Unexpected click loop error.", ex);
            }
            finally
            {
                try
                {
                    clickService.ReleaseStuckButtons(targetHandle);
                }
                catch (Exception ex)
                {
                    _logger.Warning("Failed to release stuck buttons: " + ex.Message);
                }

                lock (_syncRoot)
                {
                    if (_cancellationSource != null)
                    {
                        _cancellationSource.Dispose();
                        _cancellationSource = null;
                    }
                    _runningTask = null;
                    _isPaused = false;
                }

                SetStatus(finalStatus, finalMessage);
                _logger.Info("Click loop ended: " + finalMessage);
            }
        }

        private async Task WaitWhilePausedAsync(IntPtr targetHandle, CancellationToken token)
        {
            int elapsed = 0;
            while (_isPaused)
            {
                token.ThrowIfCancellationRequested();
                await Task.Delay(PausePollMilliseconds, token).ConfigureAwait(false);

                // Even while paused, notice when the target window disappears.
                elapsed += PausePollMilliseconds;
                if (elapsed >= TargetCheckDuringPauseMilliseconds)
                {
                    elapsed = 0;
                    EnsureTargetAlive(targetHandle);
                }
            }
        }

        private void GetScaledPoint(ClickProfile profile, ClickPoint point, IntPtr targetHandle, out int x, out int y)
        {
            int currentWidth;
            int currentHeight;
            if (_windowService.TryGetClientSize(targetHandle, out currentWidth, out currentHeight))
            {
                profile.ScalePoint(point.X, point.Y, currentWidth, currentHeight, out x, out y);
            }
            else
            {
                x = point.X;
                y = point.Y;
            }
        }

        private void EnsureTargetAlive(IntPtr targetHandle)
        {
            if (!_windowService.IsWindowAlive(targetHandle))
            {
                throw new TargetWindowLostException("Target window was closed or is no longer available.");
            }
        }

        private int GetDelay(ClickProfile profile, int configuredDelay)
        {
            if (!profile.UseRandomDelay)
            {
                return configuredDelay < 0 ? 0 : configuredDelay;
            }

            int min = profile.MinimumDelayMilliseconds;
            int max = profile.MaximumDelayMilliseconds;
            if (min < 0)
            {
                min = 0;
            }
            if (max < min)
            {
                max = min;
            }

            lock (_random)
            {
                // Random delay is added on top of the configured delay.
                return configuredDelay + _random.Next(min, max + 1);
            }
        }

        private static Task DelayAsync(int milliseconds, CancellationToken token)
        {
            if (milliseconds <= 0)
            {
                token.ThrowIfCancellationRequested();
                return Task.CompletedTask;
            }
            return Task.Delay(milliseconds, token);
        }

        private void SetStatus(ClickerStatus status, string message)
        {
            lock (_syncRoot)
            {
                _status = status;
            }
            EventHandler<ClickEngineStatusEventArgs> handler = StatusChanged;
            if (handler != null)
            {
                handler(this, new ClickEngineStatusEventArgs(status, message));
            }
        }

        private void RaiseProgress(string currentPointName)
        {
            EventHandler<ClickEngineProgressEventArgs> handler = ProgressChanged;
            if (handler != null)
            {
                handler(this, new ClickEngineProgressEventArgs(
                    currentPointName,
                    Interlocked.Read(ref _totalClicks),
                    Interlocked.Read(ref _totalCycles),
                    _startedAt));
            }
        }
    }

    /// <summary>Thrown inside the loop when the target window disappears.</summary>
    public class TargetWindowLostException : Exception
    {
        public TargetWindowLostException(string message)
            : base(message)
        {
        }
    }
}
