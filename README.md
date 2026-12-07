# WorkTime

A small Windows tray app that tracks how long you actually use your computer each day and shows a weekly summary.

Time counts as working time while the computer is **unlocked, awake, and in use** (keyboard or mouse input within the last 5 minutes, by default). Locked, asleep, and idle time is not counted.

## Features

- Starts with Windows and records automatically; there is nothing to start or stop.
- Tray tooltip shows today's total.
- Click the tray icon for a Monday–Sunday summary, with arrows to browse earlier weeks.
- The tray icon turns red once today goes over 8 hours (configurable).
- **Pause tracking** from the tray menu while using the computer for non-work things. The icon turns green. A pause still on at 06:00 (configurable) ends by itself, in case you forgot to unpause the evening before.
- Needs no admin rights: no service, no audit policy changes.

## How time is counted

| Event | Effect |
|---|---|
| Unlock, wake from sleep, input after idling | Active |
| Lock, sleep | Away, from your last input |
| No input for the idle timeout (5 minutes by default) | Away, from your last input |
| Pause tracking | Away until you unpause, or until the pause end time (06:00 by default) |
| Log off, shut down, exit | Away |

- Days run midnight to midnight in the computer's time zone, and follow it if it changes. Weeks run Monday to Sunday (ISO weeks).
- Idle minutes before a lock, sleep or idle timeout are not counted.
- After a crash or power loss, the open stretch is closed at your last input.
- Clock changes are detected: a clock jump is not counted as working time.
- Meetings or videos with no keyboard or mouse input for longer than the idle timeout count as away.

## Settings

Right-click the tray icon and choose **Settings…**:

| Setting | Default | Range |
|---|---|---|
| Turn the icon red after (hours a day) | 8 | 0.5–24 |
| Count as away after no input for (minutes) | 5 | 1–60 |
| End a forgotten pause at | 06:00 | any time of day |

Changes apply immediately and are saved to `settings.json` in the data folder.

## Install

Requires Windows 10 or 11 and the [.NET 10 Desktop Runtime](https://dotnet.microsoft.com/download/dotnet/10.0) or later.

```powershell
dotnet publish src/WorkTime.App -c Release -r win-x64 --self-contained false -p:PublishSingleFile=true -o "$env:LOCALAPPDATA\Programs\WorkTime"
& "$env:LOCALAPPDATA\Programs\WorkTime\WorkTime.exe"
```

The first run turns on **Start with Windows** (toggle it from the tray icon's right-click menu). On Windows 11 a new tray icon may start in the overflow area (the **^** next to the clock); to keep it visible, turn it on under Settings > Personalization > Taskbar > Other system tray icons.

To upgrade, exit WorkTime from the tray menu and run the publish command again.

## Data

Everything is stored in `%LOCALAPPDATA%\WorkTime` (right-click menu > **Open data folder**):

| File | Contents |
|---|---|
| `events.log` | One line per state change: `<ISO 8601 timestamp> <active\|away> <reason>`. Append-only; history is computed from it. |
| `settings.json` | Daily limit, idle timeout and pause end time, e.g. `{ "dailyLimitHours": 8, "idleMinutes": 5, "pauseEndsAt": "06:00" }`. |
| `heartbeat` | Last input time while active, used for crash recovery. |
| `errors.log` | Unexpected errors, capped at about 1 MB (`errors.old.log` holds the previous one). |
| `paused` | When the current pause began; exists only while paused, so a pause survives a restart. |
| `initialised` | Marks that the first run has set up autostart. |

Nothing leaves the machine.

## Uninstall

1. Right-click the tray icon, turn off **Start with Windows**, then **Exit**.
2. Delete `%LOCALAPPDATA%\Programs\WorkTime`.
3. Delete `%LOCALAPPDATA%\WorkTime` if you don't want to keep the history.

## Development

```powershell
dotnet build
dotnet test
```

- `src/WorkTime.Core`: log format, activity state machine, event store, interval and week calculation. No UI or OS dependencies; covered by tests.
- `src/WorkTime.App`: WinForms tray app and Windows event wiring.
- `tests/WorkTime.Core.Tests`: xUnit tests.
- `tools/MakeIcon.cs`: regenerates `src/WorkTime.App/clock.ico` from the same drawing as the tray icon. Run `dotnet run tools/MakeIcon.cs` from the repo root after changing `ClockIcon.Draw`.

The design and implementation plan are in `docs/superpowers/`.

## Licence

[MIT](LICENSE)
