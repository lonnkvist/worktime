# WorkTime: design

## Intent

Track my own working hours on this laptop and show a weekly summary.
Working time is time the laptop is unlocked, awake, and in use. For personal
use only, not timesheets.

## Goals

- Record active time automatically from logon, with no manual start/stop.
- Show a weekly summary (per day plus total) from a tray icon.
- Need no admin rights and no audit policy changes.

## Non-goals

- Timesheet export, projects, or categories.
- Syncing across machines.
- Alerts or limits.
- History from before installation.

## Anti-goals

- Counting time spent locked, asleep, or idle as working time.
- Losing recorded history through a crash or an upgrade.

## Constraints

- Windows 11, per-user, runs without elevation.
- C# on .NET 10 (`net10.0-windows`), WinForms.
- Times shown in the machine's local time zone (was Europe/Oslo until 2026-12-07).

## Approaches

1. **WinForms tray app, single process.** Built-in `NotifyIcon`, OS events
   for lock and sleep, idle detection by polling, append-only file. **Chosen**:
   no third-party UI dependency, no admin rights, one process.
2. WPF tray app. Nicer popup, but needs a third-party tray package (H.NotifyIcon).
3. Windows service plus tray app. Records from boot, but needs admin rights to
   install and keeps two processes in step, all to capture time before logon,
   which is not working time.

## Decided

- **Active** means unlocked, awake, and input within the idle timeout (5 minutes by default).
- **Settings (added 2026-12-07):** daily limit (default 8 h, 0.5–24) that turns the tray icon red, and idle
  timeout (default 5 min, 1–60), edited from the tray menu and stored in `%LOCALAPPDATA%\WorkTime\settings.json`.
- **Pause (added 2026-12-07):** "Pause tracking" in the tray menu counts time as away until unpaused. A pause
  ends by itself at the first pause end time (setting, default 06:00 local) after it began. It survives restarts via a `paused` file.
  The tray icon is green while paused.
- **Day boundary:** local midnight in the machine's time zone. Intervals that cross midnight are
  split between the two days.
- **Week:** Monday to Sunday.
- **Summary location:** tray icon with a popup.
- **Storage:** append-only text file, no SQLite.
- **Autostart:** `HKCU\Software\Microsoft\Windows\CurrentVersion\Run`.

## Design

### Events

| Source                                 | Event                  | Records                       |
|----------------------------------------|------------------------|-------------------------------|
| App start                              | start                  | active                        |
| `SystemEvents.SessionSwitch`           | SessionLock / Unlock   | away (lock) / active (unlock) |
| `SystemEvents.PowerModeChanged`        | Suspend / Resume       | away (sleep) / active (resume, only if unlocked) |
| `GetLastInputInfo`, polled every 30 s  | idle >= 5 min / input  | away (idle) / active (input)  |
| `SystemEvents.SessionEnding`, app exit | logoff / shutdown / exit | away (exit)                 |

Idle-away, lock and sleep are timestamped at the **last input time**, not at
detection time, so idle minutes before an idle-away or an automatic lock or
sleep are not counted (decided 2026-12-04). No change is ever stamped earlier
than the previous one. Only state *changes* are written,
so repeated events do nothing.

### Storage

`%LOCALAPPDATA%\WorkTime\events.log`, one line per state change:

```
2026-12-04T08:12:03.0000000+01:00 active unlock
2026-12-04T11:30:41.0000000+01:00 away idle
```

ISO 8601 with offset, so DST changes are unambiguous. Unparseable lines are
skipped, not fatal.

**Crash handling (my call):** every poll overwrites
`%LOCALAPPDATA%\WorkTime\heartbeat` with the current time. On start, if the
last logged state is active, the app first writes `away crash` stamped at the
heartbeat time. This caps what a crash or power loss can overcount at 30 s.

### Calculation

The core library has no UI or OS dependencies. It turns the event lines
into active intervals and clips them to local days and Monday-to-Sunday weeks.
It is unit tested, including midnight crossings, DST transitions, crash
recovery, and duplicate or out-of-order lines.

### Tray UI

- **Icon tooltip:** today's active time, e.g. `Today 6:42`.
- **Left click:** popup with the current week:

  ```
  < Week 49, 2026 >
  Mon   7:42
  Tue   8:05
  Wed   6:58
  Thu   3:12   (today, live)
  Fri   -
  Sat   -
  Sun   -
  Total 25:57
  ```

  **Arrows to browse earlier weeks (my call)**, since the history is there anyway.
- **Right-click menu:** Start with Windows (toggle, on by default at first run),
  Open data folder, Exit.
- **Single instance:** a named mutex, so a second launch just exits.

### Solution layout (my call)

- `src/WorkTime.Core`: event model, log parsing, interval and week calculation.
- `src/WorkTime.App`: WinForms tray app, OS event wiring, file writing.
- `tests/WorkTime.Core.Tests`: xUnit tests for the core library.

## Left to the builder

- Icon artwork (a simple built-in or generated clock icon is fine).
- Popup styling, as long as it matches the sketch above.
- Packaging. A `dotnet publish` single-file exe in a fixed folder is enough;
  autostart points at it.
