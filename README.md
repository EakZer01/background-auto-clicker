# Background Auto Clicker

A multi-point auto clicker for Windows that sends click commands directly to a **target window** — without moving your real mouse cursor.

Built with **C# 7.3 / WPF / .NET Framework 4.8 / MVVM / Newtonsoft.Json / Windows API (P/Invoke)**.

> This tool is intended for personal automation and for applications that permit automation.
> It contains **no** anti-cheat evasion, process hiding, DLL injection, or bypass mechanisms of any kind.

---

## Features

- Pick a target window from the list of running applications (shows window title, process name, PID, window handle)
- Add multiple click points, each with its own settings:
  mouse button (Left / Right / Middle), action (Single / Double / MouseDown / MouseUp),
  before/after delays, repeat count, per-point enable/disable, and ordering
- Coordinates are stored as **client coordinates** of the target window (not screen coordinates),
  so clicks stay accurate even after the window is moved
- **Scale to Window Size** (relative coordinates): points remember the client size they were
  captured at and are rescaled proportionally at click time, so clicks stay on the same spot
  even after the target window is resized
- **Background mode** — sends window messages (`PostMessage`) without moving the real cursor;
  the target window does not need to be in the foreground
- **Foreground mode** — uses `SendInput`, with an option to restore the original cursor position
- Random delay (configurable min–max range) on top of fixed delays
- Start / Pause / Resume / Stop / **Emergency Stop** via global hotkeys
- Save and load multiple profiles as JSON (New / Save / Save As / Load / Rename / Duplicate / Delete)
- Validates that every point lies inside the target's client area before clicking
- Daily log files; the UI never freezes while the clicker runs (Task + async/await + CancellationToken)
- DPI aware (Per-Monitor V2) via `app.manifest`

## Building

### Option 1: .NET SDK (recommended — works with VS Code)

```powershell
git clone https://github.com/EakZer01/background-auto-clicker.git
cd background-auto-clicker
dotnet build            # Debug
dotnet build -c Release # Release
```

- The project is an SDK-style csproj targeting `net48` with `LangVersion 7.3`
- `Microsoft.NETFramework.ReferenceAssemblies` is referenced, so it builds even without the
  .NET Framework 4.8 targeting pack installed
- Newtonsoft.Json is restored automatically from NuGet

### Option 2: Visual Studio / MSBuild

Open `BackgroundAutoClicker.csproj` in Visual Studio 2019/2022 and build normally, or run:

```powershell
msbuild BackgroundAutoClicker.csproj /t:Build /p:Configuration=Release
```

Output: `bin\Debug\net48\BackgroundAutoClicker.exe` (or `bin\Release\net48`).

## Running

```powershell
dotnet build
& ".\bin\Debug\net48\BackgroundAutoClicker.exe"
```

Or double-click the `.exe` directly. Requires .NET Framework 4.8 (preinstalled on Windows 10/11).

> Note: the app runs **asInvoker**. If the target window runs elevated (as Administrator),
> clicks and hotkeys cannot reach it unless you run the Auto Clicker elevated as well.

## Usage

### Select a target window

1. Open the target application (Notepad is the easiest for a first test)
2. Click **Refresh** and pick the window from the TARGET WINDOW combo box
3. Confirm the badge shows **CONNECTED** and the process / PID / handle look correct

### Method 1: Add a point manually

1. Click **Add Point** and enter X, Y — these are client coordinates inside the target window,
   where (0, 0) is the top-left corner of the client area
2. Set button / action / repeat / delays and click OK
3. You can also edit values directly in the grid, or select a row and click **Edit**

### Method 2: Capture a point with the hotkey (F8)

1. Select the target window first
2. Click **Capture Point** — the app enters capture mode (a yellow status hint appears)
3. Move your mouse over the desired spot **inside the target window**
4. Press **F8** — the app reads the cursor with `GetCursorPos`, converts it to client
   coordinates with `ScreenToClient`, and adds the point to the list
5. Press F8 again to capture more points; click **Cancel Capture** when done
   (if the cursor is outside the client area, the app warns and adds nothing)

### Start clicking

- Choose the **Mode** (Background / Foreground) and tick **Loop** to repeat forever
- Tick **Random Delay** and set Min/Max (ms) to add a random delay on top of fixed delays
- **Scale to Window Size** (on by default): the first capture (or first Start, for manually
  entered points) records the target's client size as the reference (shown as `Ref: WxH`).
  From then on, points are rescaled proportionally whenever the window size changes —
  resize the game window freely and clicks stay on the same UI element.
  Note: this assumes the target scales its content with the window (games and emulators do;
  regular apps that reflow their layout instead do not). **Clear All** resets the reference size.
- Press **Start** (or F6). Per-point sequence:
  `wait Delay Before → click per Button/Action × Repeat → wait Delay After → next point`
- **Pause/Resume** = F9, **Stop** = F7, **Emergency Stop** = F11

## Click modes

### Background mode (default)

Sends `WM_MOUSEMOVE`, `WM_LBUTTONDOWN/UP`, `WM_RBUTTONDOWN/UP`, `WM_MBUTTONDOWN/UP`,
`WM_LBUTTONDBLCLK` directly to the target window with `PostMessage` — **your real mouse
never moves**, and the target does not need focus.

The app automatically resolves the **child window under the click point**
(`ChildWindowFromPointEx` + `MapWindowPoints`). Many applications — browsers, Android
emulators such as LDPlayer or BlueStacks — receive mouse input in a nested child window,
not the top-level window; posting to the top-level window would be ignored and can
overflow its message queue.

To protect the target's message queue (Win32 error 1816), the engine enforces a
**minimum 10 ms gap after every click** (~100 clicks/second cap) and automatically
retries when the queue is temporarily full.

**Important limitations — background mode may NOT work with applications or games that:**

- use **Raw Input** (`WM_INPUT`) to read the mouse directly
- use **DirectInput / XInput**
- poll the physical mouse state via `GetAsyncKeyState` / `GetCursorPos` instead of messages
- pause their game loop or stop rendering when minimized / unfocused
- do not process window messages from the normal message queue
- have automation or anti-cheat protection

**There is no guarantee background mode works with every application or game.**
Regular UI applications (most Win32 / WinForms / WPF apps) usually work; most 3D games do not.

### Foreground mode

- Brings the target window to the foreground (`SetForegroundWindow`, restoring it if minimized)
- Converts client → screen coordinates with `ClientToScreen` and clicks with `SendInput`
- Optional **Restore Mouse Position** returns the cursor to where it was after each click
  (skipped while a MouseDown is held, so it doesn't turn into a drag)

> Warning: this mode **moves your real mouse** and **changes the active window**.
> Avoid using the machine for other work while it runs — press **F11 (Emergency Stop)**
> at any time to halt immediately.

## Hotkeys

| Key | Action |
|-----|--------|
| F6 | Start |
| F7 | Stop |
| F8 | Capture position (works in capture mode; if not capturing yet, enters capture mode automatically when a target is selected) |
| F9 | Pause / Resume |
| F11 | **Emergency Stop** — cancels the loop instantly, leaves capture mode, releases any held mouse button, returns to Idle |

Change them via **Settings...** (use WPF key names such as `F6`, `A`, `NumPad5`).
If a key is taken by another program (`RegisterHotKey` fails), the app tells you why.
All hotkeys are unregistered automatically on exit.

> Why F11 and not F12? Windows permanently reserves F12 for the system debugger
> (`UserDebuggerHotKey`), so registering F12 as a global hotkey fails on virtually every machine.

## Profiles and file locations

| Data | Location |
|------|----------|
| Profiles | `%AppData%\BackgroundAutoClicker\Profiles\<name>.json` |
| Settings | `%AppData%\BackgroundAutoClicker\settings.json` |
| Logs | `%AppData%\BackgroundAutoClicker\Logs\YYYY-MM-DD.log` |

- A profile stores the window title + process name; on load, the app tries to re-find the
  original window automatically (process + title first, then process only, then title only)
- Corrupt JSON / missing files / incomplete data / null deserialization never crash the app —
  you get a readable error message and missing values fall back to defaults (`Normalize()`)

## Testing background mode

1. Open **Notepad** and type a few lines of text
2. Select Notepad as the target window
3. Click **Capture Point**, hover the middle of the text area, press **F8**
4. Edit the captured point and set `Action = DoubleClick`
5. Select Mode = **Background**, untick Loop, press **Start**
6. Expected: the word under that point gets selected (highlighted) **while your real mouse never moves**
7. Advanced: cover Notepad with another window (don't minimize it) — clicks still land
8. Right-click test: set `Button = Right` — Notepad's context menu should pop up

Good test targets: Notepad, WordPad, classic Calculator, ordinary Win32/WinForms buttons.

## Known issues

1. **Background mode does not work with many games/apps** — see the limitations above (inherent to the technique, not a bug)
2. **Minimized target windows**: the "point inside client area" check fails because the client rect is 0×0 — restore the window first (foreground mode restores automatically)
3. **Elevated targets**: UIPI blocks PostMessage/SendInput into Administrator processes — run the Auto Clicker elevated too
4. **`SetForegroundWindow` can be refused by Windows** (foreground lock) — the app retries once, then stops with a readable error
5. **UWP apps / some browsers**: client coordinates of the main window may not map to the actual UI because content is rendered in child windows / a compositor — background mode may have no effect
6. **DPI changes at runtime** (moving between monitors / changing scale): recapture your points, as old coordinates may shift
7. **Double click in background mode** posts `WM_xBUTTONDBLCLK` directly — controls without the `CS_DBLCLKS` class style see it as two single clicks
8. **Hotkeys are global**: while the app is open, the configured keys are reserved system-wide — change them in Settings if they conflict
9. **Win32 error 1816 (message queue full)**: the target isn't draining messages as fast as they are posted. Current builds mitigate this with child-window targeting, the 10 ms minimum gap, and automatic retries — if you still hit it, increase Delay Before/After (≥ 50–100 ms total per point is recommended for Android emulators)

## Debugging

1. **Check the log**: `%AppData%\BackgroundAutoClicker\Logs\<date>.log` — every significant error, Win32 error code, and lifecycle event (start/stop/profile load/hotkeys) is recorded there
2. **Build + run from VS Code**:
   ```powershell
   dotnet build
   & ".\bin\Debug\net48\BackgroundAutoClicker.exe"
   ```
3. **Debug with Visual Studio**: open the csproj and press F5
4. **Debug with VS Code**: install the C# extension and add a `.vscode/launch.json` of type `clr` pointing at the exe (`"type": "clr", "request": "launch", "program": "${workspaceFolder}/bin/Debug/net48/BackgroundAutoClicker.exe"`)
5. **Clicks not landing?** Check that (a) the badge says CONNECTED, (b) the point is inside the client area — recapture it, (c) foreground mode works — if it does but background doesn't, the target ignores window messages, (d) the log for Win32 error codes
6. **Hotkey not working?** Check the startup warning / log for a failed `RegisterHotKey`, then pick another key in Settings
7. **Profile won't load?** The app names the broken profile in its error message — inspect that JSON file

## Sample profile JSON

See [Examples/SampleProfile.json](Examples/SampleProfile.json) — drop it into
`%AppData%\BackgroundAutoClicker\Profiles\` and it appears in the profile combo box.

```json
{
  "ProfileName": "Notepad Demo",
  "WindowTitle": "Untitled - Notepad",
  "ProcessName": "notepad",
  "ClickMode": 0,
  "LoopEnabled": true,
  "RestoreMousePosition": true,
  "UseRandomDelay": true,
  "MinimumDelayMilliseconds": 50,
  "MaximumDelayMilliseconds": 200,
  "ClickPoints": [
    {
      "Id": 1,
      "Order": 1,
      "Name": "Menu area",
      "X": 40,
      "Y": 10,
      "DelayBeforeMilliseconds": 500,
      "DelayAfterMilliseconds": 250,
      "RepeatCount": 1,
      "Button": 0,
      "Action": 0,
      "IsEnabled": true
    }
  ]
}
```

Enum values: `ClickMode` 0=Background, 1=Foreground • `Button` 0=Left, 1=Right, 2=Middle •
`Action` 0=SingleClick, 1=DoubleClick, 2=MouseDown, 3=MouseUp

## Test checklist

- [ ] App starts without errors (check the log)
- [ ] Refresh lists all windows, excluding the Auto Clicker itself
- [ ] Selecting Notepad shows CONNECTED with process / PID / handle
- [ ] F8 captures positions (client coordinates look sane)
- [ ] Capturing with the cursor outside the target warns and adds nothing
- [ ] Multiple points can be added and edited in the grid (invalid values get red validation borders)
- [ ] Move Up / Move Down reorders points; Order always runs 1..n
- [ ] Background clicks work on Notepad (real mouse never moves)
- [ ] Foreground clicks work; cursor is restored when Restore Mouse Position is on
- [ ] Pressing Start while running cannot spawn a second loop (button disabled)
- [ ] Pause (F9) then Resume works without restarting the loop
- [ ] Stop during a long delay stops immediately
- [ ] Emergency Stop (F11) halts instantly, leaves capture mode, releases held MouseDown
- [ ] Closing the target mid-run shows TARGET NOT FOUND without crashing
- [ ] Save Profile creates the file under `%AppData%\BackgroundAutoClicker\Profiles`
- [ ] Load Profile restores everything and re-finds the window automatically
- [ ] A corrupted profile JSON produces a readable error, not a crash
- [ ] Hotkeys are released on exit (usable by other apps again)
- [ ] UI stays responsive while the loop runs
- [ ] Builds as Any CPU (`dotnet build`)
- [ ] (If possible) test on both x64 and an x86 build

## Project structure

```text
BackgroundAutoClicker
├── App.xaml / App.xaml.cs          Entry point + service composition + global exception handler
├── BackgroundAutoClicker.csproj    SDK-style, net48, C# 7.3, UseWPF
├── app.manifest                    DPI awareness (PerMonitorV2), asInvoker
├── Enums/                          MouseButtonType, ClickActionType, ClickMode, ClickerStatus
├── Models/                         ClickPoint, ClickProfile, TargetWindow, ApplicationSettings
├── Native/                         NativeMethods (all P/Invoke), NativeConstants, NativeStructures
├── Commands/                       RelayCommand, AsyncRelayCommand
├── ViewModels/                     ViewModelBase, MainViewModel, ClickPointViewModel, SettingsViewModel
├── Views/                          MainWindow, ClickPointEditorWindow, SettingsWindow,
│                                   TextPromptWindow, DialogService
├── Services/                       WindowService, ClickEngineService, BackgroundClickService,
│                                   ForegroundClickService, ProfileService, SettingsService,
│                                   HotkeyService, LoggingService, IClickService, IDialogService
├── Converters/                     BooleanToVisibility, StatusToText, InverseBoolean, ConnectedText
├── Resources/                      Colors.xaml, Controls.xaml, DataGridStyles.xaml (dark theme)
└── Examples/SampleProfile.json     Sample profile
```

### Technical notes

- **Thread safety**: the click loop runs on `Task.Run`; engine events are always marshalled back
  to the UI thread via `Dispatcher.BeginInvoke`. Start/Stop/Pause are guarded by locks inside the
  engine, and the profile is cloned into a snapshot at Start, so editing the grid while running
  never affects the loop in flight
- **Shutdown sequence**: cancel the loop → wait for it to finish (up to 3 s) → unregister
  hotkeys → save settings → close
- **x86/x64**: built as Any CPU; P/Invoke structures use `IntPtr` and an explicit-layout
  `INPUT` union, correct on both architectures

## License

[MIT](LICENSE)
