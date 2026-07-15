using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;
using System.Threading.Tasks;
using System.Windows.Threading;
using BackgroundAutoClicker.Commands;
using BackgroundAutoClicker.Enums;
using BackgroundAutoClicker.Models;
using BackgroundAutoClicker.Services;

namespace BackgroundAutoClicker.ViewModels
{
    /// <summary>
    /// Main view model: target window selection, profile management, click point
    /// editing, engine control and status display.
    /// </summary>
    public class MainViewModel : ViewModelBase
    {
        private const int ShutdownWaitMilliseconds = 3000;

        private readonly LoggingService _logger;
        private readonly WindowService _windowService;
        private readonly ClickEngineService _engine;
        private readonly BackgroundClickService _backgroundClickService;
        private readonly ForegroundClickService _foregroundClickService;
        private readonly ProfileService _profileService;
        private readonly SettingsService _settingsService;
        private readonly HotkeyService _hotkeyService;
        private readonly IDialogService _dialogService;
        private readonly Dispatcher _dispatcher;

        private ApplicationSettings _settings;
        private ClickProfile _currentProfile;

        private TargetWindow _selectedWindow;
        private ClickPointViewModel _selectedPoint;
        private string _selectedProfileName;

        private ClickerStatus _status = ClickerStatus.Idle;
        private string _statusMessage = "Idle.";
        private string _currentPointName;
        private long _totalClicks;
        private long _totalCycles;
        private DateTime? _startedAt;
        private string _lastError;
        private bool _isCapturing;
        private int _nextPointId = 1;
        private bool _isShuttingDown;

        public MainViewModel(
            LoggingService logger,
            WindowService windowService,
            ClickEngineService engine,
            BackgroundClickService backgroundClickService,
            ForegroundClickService foregroundClickService,
            ProfileService profileService,
            SettingsService settingsService,
            HotkeyService hotkeyService,
            IDialogService dialogService,
            Dispatcher dispatcher)
        {
            _logger = logger ?? throw new ArgumentNullException("logger");
            _windowService = windowService ?? throw new ArgumentNullException("windowService");
            _engine = engine ?? throw new ArgumentNullException("engine");
            _backgroundClickService = backgroundClickService ?? throw new ArgumentNullException("backgroundClickService");
            _foregroundClickService = foregroundClickService ?? throw new ArgumentNullException("foregroundClickService");
            _profileService = profileService ?? throw new ArgumentNullException("profileService");
            _settingsService = settingsService ?? throw new ArgumentNullException("settingsService");
            _hotkeyService = hotkeyService ?? throw new ArgumentNullException("hotkeyService");
            _dialogService = dialogService ?? throw new ArgumentNullException("dialogService");
            _dispatcher = dispatcher ?? throw new ArgumentNullException("dispatcher");

            Windows = new ObservableCollection<TargetWindow>();
            ClickPoints = new ObservableCollection<ClickPointViewModel>();
            ProfileNames = new ObservableCollection<string>();
            ClickModes = new List<ClickMode> { ClickMode.Background, ClickMode.Foreground };

            _settings = _settingsService.Load();
            _currentProfile = new ClickProfile();

            CreateCommands();

            _engine.StatusChanged += OnEngineStatusChanged;
            _engine.ProgressChanged += OnEngineProgressChanged;
            _hotkeyService.HotkeyPressed += OnHotkeyPressed;

            RefreshWindows();
            RefreshProfileNames();
            TryLoadLastProfile();
        }

        // ================= Collections =================

        public ObservableCollection<TargetWindow> Windows { get; private set; }

        public ObservableCollection<ClickPointViewModel> ClickPoints { get; private set; }

        public ObservableCollection<string> ProfileNames { get; private set; }

        public List<ClickMode> ClickModes { get; private set; }

        public ApplicationSettings Settings
        {
            get { return _settings; }
        }

        // ================= Target window =================

        public TargetWindow SelectedWindow
        {
            get { return _selectedWindow; }
            set
            {
                if (SetProperty(ref _selectedWindow, value))
                {
                    if (value != null)
                    {
                        _currentProfile.WindowTitle = value.WindowTitle;
                        _currentProfile.ProcessName = value.ProcessName;
                        _logger.Info("Target window selected: " + value.DisplayName +
                            " (PID " + value.ProcessId + ", " + value.HandleHex + ")");
                    }
                    RaisePropertyChanged("IsTargetConnected");
                    RaisePropertyChanged("TargetProcessName");
                    RaisePropertyChanged("TargetProcessId");
                    RaisePropertyChanged("TargetHandleHex");
                    UpdateCommandStates();
                }
            }
        }

        public bool IsTargetConnected
        {
            get { return _selectedWindow != null && _windowService.IsWindowAlive(_selectedWindow.Handle); }
        }

        public string TargetProcessName
        {
            get { return _selectedWindow == null ? "-" : _selectedWindow.ProcessName; }
        }

        public string TargetProcessId
        {
            get { return _selectedWindow == null ? "-" : _selectedWindow.ProcessId.ToString(); }
        }

        public string TargetHandleHex
        {
            get { return _selectedWindow == null ? "-" : _selectedWindow.HandleHex; }
        }

        // ================= Profile properties =================

        public string SelectedProfileName
        {
            get { return _selectedProfileName; }
            set { SetProperty(ref _selectedProfileName, value); }
        }

        public string CurrentProfileName
        {
            get { return _currentProfile.ProfileName; }
        }

        public ClickMode SelectedClickMode
        {
            get { return _currentProfile.ClickMode; }
            set
            {
                if (_currentProfile.ClickMode != value)
                {
                    _currentProfile.ClickMode = value;
                    RaisePropertyChanged();
                    RaisePropertyChanged("IsForegroundMode");
                }
            }
        }

        public bool IsForegroundMode
        {
            get { return _currentProfile.ClickMode == ClickMode.Foreground; }
        }

        public bool LoopEnabled
        {
            get { return _currentProfile.LoopEnabled; }
            set
            {
                if (_currentProfile.LoopEnabled != value)
                {
                    _currentProfile.LoopEnabled = value;
                    RaisePropertyChanged();
                }
            }
        }

        public bool RestoreMousePosition
        {
            get { return _currentProfile.RestoreMousePosition; }
            set
            {
                if (_currentProfile.RestoreMousePosition != value)
                {
                    _currentProfile.RestoreMousePosition = value;
                    RaisePropertyChanged();
                }
            }
        }

        public bool UseRandomDelay
        {
            get { return _currentProfile.UseRandomDelay; }
            set
            {
                if (_currentProfile.UseRandomDelay != value)
                {
                    _currentProfile.UseRandomDelay = value;
                    RaisePropertyChanged();
                }
            }
        }

        public int MinimumDelayMilliseconds
        {
            get { return _currentProfile.MinimumDelayMilliseconds; }
            set
            {
                if (_currentProfile.MinimumDelayMilliseconds != value)
                {
                    _currentProfile.MinimumDelayMilliseconds = value;
                    RaisePropertyChanged();
                }
            }
        }

        public int MaximumDelayMilliseconds
        {
            get { return _currentProfile.MaximumDelayMilliseconds; }
            set
            {
                if (_currentProfile.MaximumDelayMilliseconds != value)
                {
                    _currentProfile.MaximumDelayMilliseconds = value;
                    RaisePropertyChanged();
                }
            }
        }

        public bool UseRelativeCoordinates
        {
            get { return _currentProfile.UseRelativeCoordinates; }
            set
            {
                if (_currentProfile.UseRelativeCoordinates != value)
                {
                    _currentProfile.UseRelativeCoordinates = value;
                    RaisePropertyChanged();
                    RaisePropertyChanged("ReferenceSizeText");
                }
            }
        }

        public string ReferenceSizeText
        {
            get
            {
                if (!_currentProfile.UseRelativeCoordinates || !_currentProfile.HasReferenceSize)
                {
                    return string.Empty;
                }
                return "Ref: " + _currentProfile.ReferenceClientWidth + "x" + _currentProfile.ReferenceClientHeight;
            }
        }

        // ================= Click points =================

        public ClickPointViewModel SelectedPoint
        {
            get { return _selectedPoint; }
            set
            {
                if (SetProperty(ref _selectedPoint, value))
                {
                    UpdateCommandStates();
                }
            }
        }

        // ================= Status =================

        public ClickerStatus Status
        {
            get { return _status; }
            private set
            {
                if (SetProperty(ref _status, value))
                {
                    RaisePropertyChanged("IsRunning");
                    RaisePropertyChanged("IsPaused");
                    UpdateCommandStates();
                }
            }
        }

        public string StatusMessage
        {
            get { return _statusMessage; }
            private set { SetProperty(ref _statusMessage, value); }
        }

        public bool IsRunning
        {
            get { return _engine.IsRunning; }
        }

        public bool IsPaused
        {
            get { return _status == ClickerStatus.Paused; }
        }

        public string CurrentPointName
        {
            get { return _currentPointName; }
            private set { SetProperty(ref _currentPointName, value); }
        }

        public long TotalClicks
        {
            get { return _totalClicks; }
            private set { SetProperty(ref _totalClicks, value); }
        }

        public long TotalCycles
        {
            get { return _totalCycles; }
            private set { SetProperty(ref _totalCycles, value); }
        }

        public string StartedAtText
        {
            get { return _startedAt == null ? "-" : _startedAt.Value.ToString("HH:mm:ss"); }
        }

        public string LastError
        {
            get { return _lastError; }
            private set { SetProperty(ref _lastError, value); }
        }

        public bool IsCapturing
        {
            get { return _isCapturing; }
            private set
            {
                if (SetProperty(ref _isCapturing, value))
                {
                    RaisePropertyChanged("CaptureStatusText");
                    UpdateCommandStates();
                }
            }
        }

        public string CaptureStatusText
        {
            get
            {
                return _isCapturing
                    ? "Capture mode: move the mouse over the target and press " + _settings.CapturePositionHotkey + "."
                    : string.Empty;
            }
        }

        /// <summary>Application version from the assembly (single source: csproj &lt;Version&gt;).</summary>
        public string AppVersion
        {
            get
            {
                Version version = System.Reflection.Assembly.GetExecutingAssembly().GetName().Version;
                return version == null ? "?" : version.ToString(3);
            }
        }

        public string WindowTitle
        {
            get { return "Background Auto Clicker  v" + AppVersion; }
        }

        public string HotkeyHelpText
        {
            get
            {
                return _settings.StartHotkey + "=Start  " +
                       _settings.StopHotkey + "=Stop  " +
                       _settings.CapturePositionHotkey + "=Capture  " +
                       _settings.PauseResumeHotkey + "=Pause/Resume  " +
                       _settings.EmergencyStopHotkey + "=Emergency Stop";
            }
        }

        // ================= Commands =================

        public RelayCommand RefreshWindowsCommand { get; private set; }
        public RelayCommand NewProfileCommand { get; private set; }
        public RelayCommand SaveProfileCommand { get; private set; }
        public RelayCommand SaveProfileAsCommand { get; private set; }
        public RelayCommand LoadProfileCommand { get; private set; }
        public RelayCommand RenameProfileCommand { get; private set; }
        public RelayCommand DuplicateProfileCommand { get; private set; }
        public RelayCommand DeleteProfileCommand { get; private set; }
        public RelayCommand AddPointCommand { get; private set; }
        public RelayCommand CapturePointCommand { get; private set; }
        public RelayCommand CancelCaptureCommand { get; private set; }
        public RelayCommand EditPointCommand { get; private set; }
        public RelayCommand RemovePointCommand { get; private set; }
        public RelayCommand MoveUpCommand { get; private set; }
        public RelayCommand MoveDownCommand { get; private set; }
        public RelayCommand DuplicatePointCommand { get; private set; }
        public RelayCommand ClearAllPointsCommand { get; private set; }
        public RelayCommand StartCommand { get; private set; }
        public RelayCommand StopCommand { get; private set; }
        public RelayCommand PauseCommand { get; private set; }
        public RelayCommand ResumeCommand { get; private set; }
        public RelayCommand EmergencyStopCommand { get; private set; }
        public RelayCommand OpenSettingsCommand { get; private set; }

        private void CreateCommands()
        {
            RefreshWindowsCommand = new RelayCommand(_ => RefreshWindows(), _ => !IsRunning);
            NewProfileCommand = new RelayCommand(_ => NewProfile(), _ => !IsRunning);
            SaveProfileCommand = new RelayCommand(_ => SaveProfile());
            SaveProfileAsCommand = new RelayCommand(_ => SaveProfileAs());
            LoadProfileCommand = new RelayCommand(_ => LoadSelectedProfile(), _ => !IsRunning && !string.IsNullOrEmpty(SelectedProfileName));
            RenameProfileCommand = new RelayCommand(_ => RenameSelectedProfile(), _ => !IsRunning && !string.IsNullOrEmpty(SelectedProfileName));
            DuplicateProfileCommand = new RelayCommand(_ => DuplicateSelectedProfile(), _ => !string.IsNullOrEmpty(SelectedProfileName));
            DeleteProfileCommand = new RelayCommand(_ => DeleteSelectedProfile(), _ => !IsRunning && !string.IsNullOrEmpty(SelectedProfileName));

            AddPointCommand = new RelayCommand(_ => AddPoint(), _ => !IsRunning);
            CapturePointCommand = new RelayCommand(_ => BeginCapture(), _ => !IsRunning && !IsCapturing && IsTargetConnected);
            CancelCaptureCommand = new RelayCommand(_ => CancelCapture(), _ => IsCapturing);
            EditPointCommand = new RelayCommand(_ => EditSelectedPoint(), _ => !IsRunning && SelectedPoint != null);
            RemovePointCommand = new RelayCommand(_ => RemoveSelectedPoint(), _ => !IsRunning && SelectedPoint != null);
            MoveUpCommand = new RelayCommand(_ => MoveSelectedPoint(-1), _ => !IsRunning && CanMoveSelectedPoint(-1));
            MoveDownCommand = new RelayCommand(_ => MoveSelectedPoint(1), _ => !IsRunning && CanMoveSelectedPoint(1));
            DuplicatePointCommand = new RelayCommand(_ => DuplicateSelectedPoint(), _ => !IsRunning && SelectedPoint != null);
            ClearAllPointsCommand = new RelayCommand(_ => ClearAllPoints(), _ => !IsRunning && ClickPoints.Count > 0);

            StartCommand = new RelayCommand(_ => StartClicking(), _ => !IsRunning);
            StopCommand = new RelayCommand(_ => StopClicking(), _ => IsRunning);
            PauseCommand = new RelayCommand(_ => _engine.Pause(), _ => IsRunning && !IsPaused);
            ResumeCommand = new RelayCommand(_ => _engine.Resume(), _ => IsRunning && IsPaused);
            EmergencyStopCommand = new RelayCommand(_ => EmergencyStop());
            OpenSettingsCommand = new RelayCommand(_ => OpenSettings(), _ => !IsRunning);
        }

        private void UpdateCommandStates()
        {
            RefreshWindowsCommand.RaiseCanExecuteChanged();
            NewProfileCommand.RaiseCanExecuteChanged();
            SaveProfileCommand.RaiseCanExecuteChanged();
            SaveProfileAsCommand.RaiseCanExecuteChanged();
            LoadProfileCommand.RaiseCanExecuteChanged();
            RenameProfileCommand.RaiseCanExecuteChanged();
            DuplicateProfileCommand.RaiseCanExecuteChanged();
            DeleteProfileCommand.RaiseCanExecuteChanged();
            AddPointCommand.RaiseCanExecuteChanged();
            CapturePointCommand.RaiseCanExecuteChanged();
            CancelCaptureCommand.RaiseCanExecuteChanged();
            EditPointCommand.RaiseCanExecuteChanged();
            RemovePointCommand.RaiseCanExecuteChanged();
            MoveUpCommand.RaiseCanExecuteChanged();
            MoveDownCommand.RaiseCanExecuteChanged();
            DuplicatePointCommand.RaiseCanExecuteChanged();
            ClearAllPointsCommand.RaiseCanExecuteChanged();
            StartCommand.RaiseCanExecuteChanged();
            StopCommand.RaiseCanExecuteChanged();
            PauseCommand.RaiseCanExecuteChanged();
            ResumeCommand.RaiseCanExecuteChanged();
            EmergencyStopCommand.RaiseCanExecuteChanged();
            OpenSettingsCommand.RaiseCanExecuteChanged();
        }

        // ================= Window handling =================

        public void RefreshWindows()
        {
            IntPtr previousHandle = _selectedWindow == null ? IntPtr.Zero : _selectedWindow.Handle;

            Windows.Clear();
            List<TargetWindow> windows = _windowService.GetOpenWindows();
            foreach (TargetWindow window in windows)
            {
                Windows.Add(window);
            }

            if (previousHandle != IntPtr.Zero)
            {
                SelectedWindow = Windows.FirstOrDefault(w => w.Handle == previousHandle);
            }
            RaisePropertyChanged("IsTargetConnected");
        }

        // ================= Profile handling =================

        private void RefreshProfileNames()
        {
            string previous = SelectedProfileName;
            ProfileNames.Clear();
            foreach (string name in _profileService.GetProfileNames())
            {
                ProfileNames.Add(name);
            }
            if (previous != null && ProfileNames.Contains(previous))
            {
                SelectedProfileName = previous;
            }
        }

        private void TryLoadLastProfile()
        {
            if (!string.IsNullOrEmpty(_settings.LastProfileName) &&
                _profileService.ProfileExists(_settings.LastProfileName))
            {
                SelectedProfileName = _settings.LastProfileName;
                LoadSelectedProfile();
            }
        }

        private void NewProfile()
        {
            if (ClickPoints.Count > 0 && !_dialogService.Confirm(
                "Create a new profile? Unsaved changes to the current profile will be lost."))
            {
                return;
            }
            ApplyProfile(new ClickProfile());
            SelectedProfileName = null;
            StatusMessage = "New profile created.";
        }

        private void SaveProfile()
        {
            string name = _currentProfile.ProfileName;
            if (string.IsNullOrWhiteSpace(name) || name == "New Profile")
            {
                SaveProfileAs();
                return;
            }
            SaveProfileCore(name);
        }

        private void SaveProfileAs()
        {
            string name = _dialogService.PromptText("Save Profile As", "Profile name:", _currentProfile.ProfileName);
            if (name == null)
            {
                return;
            }
            if (_profileService.ProfileExists(name) &&
                !_dialogService.Confirm("Profile '" + name + "' already exists. Overwrite it?"))
            {
                return;
            }
            SaveProfileCore(name);
        }

        private void SaveProfileCore(string name)
        {
            try
            {
                _currentProfile.ProfileName = name;
                if (_selectedWindow != null)
                {
                    _currentProfile.WindowTitle = _selectedWindow.WindowTitle;
                    _currentProfile.ProcessName = _selectedWindow.ProcessName;
                }
                _profileService.Save(_currentProfile);
                RefreshProfileNames();
                SelectedProfileName = name;
                RaisePropertyChanged("CurrentProfileName");
                StatusMessage = "Profile '" + name + "' saved.";
            }
            catch (ProfileStorageException ex)
            {
                ReportError(ex.Message);
            }
        }

        private void LoadSelectedProfile()
        {
            if (string.IsNullOrEmpty(SelectedProfileName))
            {
                return;
            }
            try
            {
                ClickProfile profile = _profileService.Load(SelectedProfileName);
                ApplyProfile(profile);

                // Try to re-find the saved target window.
                TargetWindow found = _windowService.FindWindow(profile.ProcessName, profile.WindowTitle);
                RefreshWindows();
                if (found != null)
                {
                    SelectedWindow = Windows.FirstOrDefault(w => w.Handle == found.Handle);
                    StatusMessage = "Profile '" + profile.ProfileName + "' loaded.";
                }
                else
                {
                    SelectedWindow = null;
                    StatusMessage = "Profile loaded, but the saved target window was not found. Select a window manually.";
                }

                if (profile.ClickPoints.Count == 0)
                {
                    StatusMessage = "Profile '" + profile.ProfileName + "' loaded (it has no click points yet).";
                }
            }
            catch (ProfileStorageException ex)
            {
                ReportError(ex.Message);
            }
        }

        private void RenameSelectedProfile()
        {
            string oldName = SelectedProfileName;
            string newName = _dialogService.PromptText("Rename Profile", "New name for '" + oldName + "':", oldName);
            if (newName == null || newName == oldName)
            {
                return;
            }
            try
            {
                _profileService.Rename(oldName, newName);
                if (_currentProfile.ProfileName == oldName)
                {
                    _currentProfile.ProfileName = newName;
                    RaisePropertyChanged("CurrentProfileName");
                }
                RefreshProfileNames();
                SelectedProfileName = newName;
                StatusMessage = "Profile renamed to '" + newName + "'.";
            }
            catch (ProfileStorageException ex)
            {
                ReportError(ex.Message);
            }
        }

        private void DuplicateSelectedProfile()
        {
            string sourceName = SelectedProfileName;
            string copyName = _dialogService.PromptText("Duplicate Profile", "Name for the copy:", sourceName + " - Copy");
            if (copyName == null)
            {
                return;
            }
            try
            {
                if (_profileService.ProfileExists(copyName))
                {
                    ReportError("A profile named '" + copyName + "' already exists.");
                    return;
                }
                ClickProfile copy = _profileService.Load(sourceName).Clone();
                copy.ProfileName = copyName;
                _profileService.Save(copy);
                RefreshProfileNames();
                SelectedProfileName = copyName;
                StatusMessage = "Profile duplicated as '" + copyName + "'.";
            }
            catch (ProfileStorageException ex)
            {
                ReportError(ex.Message);
            }
        }

        private void DeleteSelectedProfile()
        {
            string name = SelectedProfileName;
            if (!_dialogService.Confirm("Delete profile '" + name + "'? This cannot be undone."))
            {
                return;
            }
            try
            {
                _profileService.Delete(name);
                RefreshProfileNames();
                SelectedProfileName = null;
                StatusMessage = "Profile '" + name + "' deleted.";
            }
            catch (ProfileStorageException ex)
            {
                ReportError(ex.Message);
            }
        }

        private void ApplyProfile(ClickProfile profile)
        {
            profile.Normalize();
            _currentProfile = profile;

            ClickPoints.Clear();
            foreach (ClickPoint point in profile.ClickPoints)
            {
                ClickPoints.Add(new ClickPointViewModel(point));
            }
            _nextPointId = profile.ClickPoints.Count == 0
                ? 1
                : profile.ClickPoints.Max(p => p.Id) + 1;

            RaisePropertyChanged("CurrentProfileName");
            RaisePropertyChanged("SelectedClickMode");
            RaisePropertyChanged("IsForegroundMode");
            RaisePropertyChanged("LoopEnabled");
            RaisePropertyChanged("RestoreMousePosition");
            RaisePropertyChanged("UseRandomDelay");
            RaisePropertyChanged("MinimumDelayMilliseconds");
            RaisePropertyChanged("MaximumDelayMilliseconds");
            RaisePropertyChanged("UseRelativeCoordinates");
            RaisePropertyChanged("ReferenceSizeText");
            UpdateCommandStates();
        }

        // ================= Click point handling =================

        private void AddPoint()
        {
            ClickPoint draft = new ClickPoint
            {
                Id = _nextPointId,
                Order = ClickPoints.Count + 1,
                Name = "Point " + _nextPointId
            };
            if (!_dialogService.EditClickPoint(draft))
            {
                return;
            }
            _nextPointId++;
            _currentProfile.ClickPoints.Add(draft);
            ClickPoints.Add(new ClickPointViewModel(draft));
            RenumberOrders();
            UpdateCommandStates();
        }

        private void BeginCapture()
        {
            if (!IsTargetConnected)
            {
                ReportError("Select a target window before capturing positions.");
                return;
            }
            IsCapturing = true;
            StatusMessage = "Waiting for capture: hover the target window and press " +
                _settings.CapturePositionHotkey + ". Press Cancel to leave capture mode.";
        }

        private void CancelCapture()
        {
            if (IsCapturing)
            {
                IsCapturing = false;
                StatusMessage = "Capture mode cancelled.";
            }
        }

        /// <summary>Called from the capture hotkey. Reads the cursor and adds a point.</summary>
        private void CapturePositionNow()
        {
            if (!IsCapturing)
            {
                return;
            }
            if (_selectedWindow == null || !_windowService.IsWindowAlive(_selectedWindow.Handle))
            {
                IsCapturing = false;
                ReportError("Target window is no longer available; capture mode cancelled.");
                return;
            }

            int clientX;
            int clientY;
            if (!_windowService.TryGetCursorClientPosition(_selectedWindow.Handle, out clientX, out clientY))
            {
                StatusMessage = "The cursor is outside the target window's client area. Move it over the target and try again.";
                return;
            }

            // Relative mode: record the reference client size on the first capture,
            // and store every captured point in reference-size space so points stay
            // consistent even if the window is resized between captures.
            int currentWidth;
            int currentHeight;
            if (_currentProfile.UseRelativeCoordinates &&
                _windowService.TryGetClientSize(_selectedWindow.Handle, out currentWidth, out currentHeight) &&
                currentWidth > 0 && currentHeight > 0)
            {
                if (!_currentProfile.HasReferenceSize)
                {
                    _currentProfile.ReferenceClientWidth = currentWidth;
                    _currentProfile.ReferenceClientHeight = currentHeight;
                    RaisePropertyChanged("ReferenceSizeText");
                    _logger.Info("Reference client size recorded: " + currentWidth + "x" + currentHeight);
                }
                clientX = (int)Math.Round((double)clientX * _currentProfile.ReferenceClientWidth / currentWidth);
                clientY = (int)Math.Round((double)clientY * _currentProfile.ReferenceClientHeight / currentHeight);
            }

            ClickPoint point = new ClickPoint
            {
                Id = _nextPointId,
                Order = ClickPoints.Count + 1,
                Name = "Point " + _nextPointId,
                X = clientX,
                Y = clientY
            };
            _nextPointId++;
            _currentProfile.ClickPoints.Add(point);
            ClickPoints.Add(new ClickPointViewModel(point));
            RenumberOrders();
            StatusMessage = "Captured (" + clientX + ", " + clientY + "). Press " +
                _settings.CapturePositionHotkey + " again for more points or Cancel to finish.";
            _logger.Info("Position captured: (" + clientX + ", " + clientY + ")");
            UpdateCommandStates();
        }

        private void EditSelectedPoint()
        {
            ClickPointViewModel selected = SelectedPoint;
            if (selected == null)
            {
                return;
            }
            ClickPoint draft = selected.Model.Clone();
            if (_dialogService.EditClickPoint(draft))
            {
                selected.Name = draft.Name;
                selected.X = draft.X;
                selected.Y = draft.Y;
                selected.DelayBeforeMilliseconds = draft.DelayBeforeMilliseconds;
                selected.DelayAfterMilliseconds = draft.DelayAfterMilliseconds;
                selected.RepeatCount = draft.RepeatCount;
                selected.Button = draft.Button;
                selected.Action = draft.Action;
                selected.IsEnabled = draft.IsEnabled;
            }
        }

        private void RemoveSelectedPoint()
        {
            ClickPointViewModel selected = SelectedPoint;
            if (selected == null)
            {
                return;
            }
            _currentProfile.ClickPoints.Remove(selected.Model);
            ClickPoints.Remove(selected);
            RenumberOrders();
            UpdateCommandStates();
        }

        private bool CanMoveSelectedPoint(int direction)
        {
            if (SelectedPoint == null)
            {
                return false;
            }
            int index = ClickPoints.IndexOf(SelectedPoint);
            int newIndex = index + direction;
            return newIndex >= 0 && newIndex < ClickPoints.Count;
        }

        private void MoveSelectedPoint(int direction)
        {
            ClickPointViewModel selected = SelectedPoint;
            if (selected == null)
            {
                return;
            }
            int index = ClickPoints.IndexOf(selected);
            int newIndex = index + direction;
            if (newIndex < 0 || newIndex >= ClickPoints.Count)
            {
                return;
            }
            ClickPoints.Move(index, newIndex);
            RenumberOrders();
            SelectedPoint = selected;
        }

        private void DuplicateSelectedPoint()
        {
            ClickPointViewModel selected = SelectedPoint;
            if (selected == null)
            {
                return;
            }
            ClickPoint copy = selected.Model.Clone();
            copy.Id = _nextPointId;
            copy.Name = selected.Name + " - Copy";
            copy.Order = ClickPoints.Count + 1;
            _nextPointId++;
            _currentProfile.ClickPoints.Add(copy);
            ClickPoints.Add(new ClickPointViewModel(copy));
            RenumberOrders();
            UpdateCommandStates();
        }

        private void ClearAllPoints()
        {
            if (!_dialogService.Confirm("Remove all click points?"))
            {
                return;
            }
            _currentProfile.ClickPoints.Clear();
            ClickPoints.Clear();
            SelectedPoint = null;

            // A fresh point set gets a fresh reference size on the next capture.
            _currentProfile.ReferenceClientWidth = 0;
            _currentProfile.ReferenceClientHeight = 0;
            RaisePropertyChanged("ReferenceSizeText");
            UpdateCommandStates();
        }

        /// <summary>Keeps Order values unique, 1-based, matching the visual list order.</summary>
        private void RenumberOrders()
        {
            for (int i = 0; i < ClickPoints.Count; i++)
            {
                ClickPoints[i].Order = i + 1;
            }
            _currentProfile.ClickPoints.Sort((a, b) => a.Order.CompareTo(b.Order));
        }

        // ================= Engine control =================

        private void StartClicking()
        {
            LastError = null;
            CancelCapture();

            string validationError = ValidateBeforeStart();
            if (validationError != null)
            {
                ReportError(validationError);
                return;
            }

            IClickService clickService;
            if (_currentProfile.ClickMode == ClickMode.Foreground)
            {
                _foregroundClickService.RestoreMousePosition = _currentProfile.RestoreMousePosition;
                clickService = _foregroundClickService;
            }
            else
            {
                clickService = _backgroundClickService;
            }

            try
            {
                if (!_engine.Start(_currentProfile, _selectedWindow.Handle, clickService))
                {
                    StatusMessage = "Already running.";
                }
            }
            catch (InvalidOperationException ex)
            {
                ReportError(ex.Message);
            }
        }

        private string ValidateBeforeStart()
        {
            if (_selectedWindow == null)
            {
                return "Select a target window first.";
            }
            if (!_windowService.IsWindowAlive(_selectedWindow.Handle))
            {
                Status = ClickerStatus.TargetNotFound;
                return "The selected window no longer exists. Refresh the window list.";
            }

            List<ClickPointViewModel> enabled = ClickPoints.Where(p => p.IsEnabled).ToList();
            if (enabled.Count == 0)
            {
                return "There is no enabled click point. Add or enable at least one point.";
            }

            int width;
            int height;
            _windowService.TryGetClientSize(_selectedWindow.Handle, out width, out height);

            // Relative mode with manually entered points only: lock the current
            // client size as the reference on first start, so later resizes scale
            // relative to the size the user typed the coordinates for.
            if (_currentProfile.UseRelativeCoordinates && !_currentProfile.HasReferenceSize &&
                width > 0 && height > 0)
            {
                _currentProfile.ReferenceClientWidth = width;
                _currentProfile.ReferenceClientHeight = height;
                RaisePropertyChanged("ReferenceSizeText");
                _logger.Info("Reference client size recorded at start: " + width + "x" + height);
            }

            foreach (ClickPointViewModel point in enabled)
            {
                string modelError = point.Model.ValidationError;
                if (modelError != null)
                {
                    return "Point '" + point.Name + "': " + modelError;
                }

                int scaledX;
                int scaledY;
                _currentProfile.ScalePoint(point.X, point.Y, width, height, out scaledX, out scaledY);
                if (!_windowService.IsPointInsideClientArea(_selectedWindow.Handle, scaledX, scaledY))
                {
                    return "Point '" + point.Name + "' (" + scaledX + ", " + scaledY +
                        ") is outside the target's client area (" + width + " x " + height + ").";
                }
            }

            if (_currentProfile.UseRandomDelay)
            {
                if (_currentProfile.MinimumDelayMilliseconds < 0)
                {
                    return "Random delay minimum must not be negative.";
                }
                if (_currentProfile.MaximumDelayMilliseconds < _currentProfile.MinimumDelayMilliseconds)
                {
                    return "Random delay maximum must not be less than the minimum.";
                }
            }
            return null;
        }

        private void StopClicking()
        {
            _engine.Stop();
        }

        private void EmergencyStop()
        {
            _logger.Warning("EMERGENCY STOP triggered.");
            _engine.Stop();
            CancelCapture();

            // The engine releases stuck buttons when its loop exits, but in an
            // emergency we also release immediately from here.
            IntPtr handle = _selectedWindow == null ? IntPtr.Zero : _selectedWindow.Handle;
            _backgroundClickService.ReleaseStuckButtons(handle);
            _foregroundClickService.ReleaseStuckButtons(handle);

            Status = ClickerStatus.Idle;
            StatusMessage = "EMERGENCY STOP.";
            CurrentPointName = null;
        }

        // ================= Hotkeys =================

        /// <summary>Registers all configured hotkeys. Returns readable error messages, if any.</summary>
        public List<string> RegisterConfiguredHotkeys()
        {
            List<string> errors = new List<string>();
            AddIfNotNull(errors, _hotkeyService.RegisterHotkey(HotkeyAction.Start, _settings.StartHotkey));
            AddIfNotNull(errors, _hotkeyService.RegisterHotkey(HotkeyAction.Stop, _settings.StopHotkey));
            AddIfNotNull(errors, _hotkeyService.RegisterHotkey(HotkeyAction.CapturePosition, _settings.CapturePositionHotkey));
            AddIfNotNull(errors, _hotkeyService.RegisterHotkey(HotkeyAction.PauseResume, _settings.PauseResumeHotkey));
            AddIfNotNull(errors, _hotkeyService.RegisterHotkey(HotkeyAction.EmergencyStop, _settings.EmergencyStopHotkey));
            RaisePropertyChanged("HotkeyHelpText");
            RaisePropertyChanged("CaptureStatusText");
            return errors;
        }

        private static void AddIfNotNull(List<string> list, string item)
        {
            if (item != null)
            {
                list.Add(item);
            }
        }

        private void OnHotkeyPressed(object sender, HotkeyPressedEventArgs e)
        {
            switch (e.Action)
            {
                case HotkeyAction.Start:
                    if (!IsRunning)
                    {
                        StartClicking();
                    }
                    break;
                case HotkeyAction.Stop:
                    StopClicking();
                    break;
                case HotkeyAction.CapturePosition:
                    if (IsCapturing)
                    {
                        CapturePositionNow();
                    }
                    else if (!IsRunning && IsTargetConnected)
                    {
                        BeginCapture();
                    }
                    break;
                case HotkeyAction.PauseResume:
                    if (IsRunning)
                    {
                        if (IsPaused)
                        {
                            _engine.Resume();
                        }
                        else
                        {
                            _engine.Pause();
                        }
                    }
                    break;
                case HotkeyAction.EmergencyStop:
                    EmergencyStop();
                    break;
            }
        }

        private void OpenSettings()
        {
            SettingsViewModel settingsViewModel = new SettingsViewModel(_settings);
            if (_dialogService.ShowSettings(settingsViewModel, _settings))
            {
                _settingsService.Save(_settings);
                List<string> errors = RegisterConfiguredHotkeys();
                if (errors.Count > 0)
                {
                    ReportError(string.Join(Environment.NewLine, errors));
                }
                else
                {
                    StatusMessage = "Settings saved and hotkeys re-registered.";
                }
            }
        }

        // ================= Engine events (background thread) =================

        private void OnEngineStatusChanged(object sender, ClickEngineStatusEventArgs e)
        {
            RunOnUiThread(delegate
            {
                Status = e.Status;
                StatusMessage = e.Message;
                if (e.Status == ClickerStatus.Error || e.Status == ClickerStatus.TargetNotFound)
                {
                    LastError = e.Message;
                }
                if (e.Status == ClickerStatus.Idle || e.Status == ClickerStatus.Error ||
                    e.Status == ClickerStatus.TargetNotFound)
                {
                    CurrentPointName = null;
                }
                RaisePropertyChanged("IsRunning");
            });
        }

        private void OnEngineProgressChanged(object sender, ClickEngineProgressEventArgs e)
        {
            RunOnUiThread(delegate
            {
                CurrentPointName = e.CurrentPointName;
                TotalClicks = e.TotalClicks;
                TotalCycles = e.TotalCycles;
                _startedAt = e.StartedAt;
                RaisePropertyChanged("StartedAtText");
            });
        }

        private void RunOnUiThread(Action action)
        {
            if (_dispatcher.CheckAccess())
            {
                action();
            }
            else
            {
                _dispatcher.BeginInvoke(action);
            }
        }

        private void ReportError(string message)
        {
            LastError = message;
            StatusMessage = message;
            _logger.Error(message);
            _dialogService.ShowError(message);
        }

        // ================= Shutdown =================

        /// <summary>
        /// Stops the loop, unregisters hotkeys and saves settings. Called once when
        /// the main window is closing.
        /// </summary>
        public async Task ShutdownAsync()
        {
            if (_isShuttingDown)
            {
                return;
            }
            _isShuttingDown = true;

            _logger.Info("Application closing.");
            try
            {
                Task stopTask = _engine.StopAndWaitAsync();
                await Task.WhenAny(stopTask, Task.Delay(ShutdownWaitMilliseconds));
            }
            catch (Exception ex)
            {
                _logger.Warning("Error while stopping the click loop on shutdown: " + ex.Message);
            }

            _hotkeyService.Dispose();

            _settings.LastProfileName = SelectedProfileName ?? string.Empty;
            _settingsService.Save(_settings);
        }
    }
}
