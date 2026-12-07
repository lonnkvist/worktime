using System.Diagnostics;
using Microsoft.Win32;
using WorkTime.Core;
using Timer = System.Windows.Forms.Timer;

namespace WorkTime.App;

/// <summary>Feeds OS signals into the tracker, writes what it emits, and owns the tray icon and popup.</summary>
internal sealed class TrayContext : ApplicationContext
{
    private static readonly TimeSpan PollInterval = TimeSpan.FromSeconds(30);

    private readonly EventStore _store = new(EventStore.DefaultDirectory);
    private readonly SettingsStore _settingsStore = new(EventStore.DefaultDirectory);
    private readonly ActivityTracker _tracker;
    private Settings _settings;
    private readonly PendingWriter _writer;
    private readonly NotifyIcon _icon;
    private readonly ToolStripMenuItem _autostartItem;
    private readonly WeekPopup _popup;
    private readonly Timer _timer = new() { Interval = (int)PollInterval.TotalMilliseconds };

    // Wall-clock time paired with a monotonic timestamp, to tell what the old clock would read after a time change.
    private DateTimeOffset _referenceWall;
    private long _referenceTimestamp;

    private bool _overLimit;

    public TrayContext()
    {
        _settings = _settingsStore.Load();
        _tracker = new ActivityTracker(_settings.IdleThreshold);
        _writer = new PendingWriter(_store.Append);

        _store.RecoverAfterCrash();
        SetUpAutostart();

        _popup = new WeekPopup(Summarize);

        _autostartItem = new ToolStripMenuItem("Start with Windows", null, (_, _) => ToggleAutostart());
        var menu = new ContextMenuStrip();
        menu.Items.Add(_autostartItem);
        menu.Items.Add("Settings…", null, (_, _) => OpenSettings());
        menu.Items.Add("Open data folder", null, (_, _) => OpenDataFolder());
        menu.Items.Add(new ToolStripSeparator());
        menu.Items.Add("Exit", null, (_, _) => ExitThread());
        menu.Opening += (_, _) => _autostartItem.Checked = Autostart.IsEnabled;

        _icon = new NotifyIcon { Icon = ClockIcon.Create(_overLimit), ContextMenuStrip = menu, Visible = true };
        _icon.MouseClick += OnIconClick;

        var now = DateTimeOffset.Now;
        ResetClockReference(now);
        Record(_tracker.Start(now));

        // Subscribed after the popup and menu exist, so the WinForms synchronization context is installed
        // and these handlers run on the UI thread.
        SystemEvents.SessionSwitch += OnSessionSwitch;
        SystemEvents.PowerModeChanged += OnPowerModeChanged;
        SystemEvents.SessionEnded += OnSessionEnded;
        SystemEvents.TimeChanged += OnTimeChanged;
        SystemEvents.DisplaySettingsChanged += OnDisplaySettingsChanged;

        _timer.Tick += (_, _) => Poll();
        _timer.Start();
        Poll();
    }

    private void Poll()
    {
        var now = DateTimeOffset.Now;
        var lastInput = NativeIdle.LastInput(now);
        _writer.Flush();
        Record(_tracker.IdleCheck(now, lastInput));
        ResetClockReference(now);

        // The log or heartbeat can be briefly locked (backup, antivirus, opened in an editor): skip this poll's
        // heartbeat or tooltip and try again on the next one; failed state changes wait in the PendingWriter.
        try
        {
            if (Heartbeat.ValueFor(_tracker.State, _writer.PendingCount, now, lastInput) is { } beat)
                _store.WriteHeartbeat(beat);

            var todayActive = WeekCalculator.ForDay(LocalDay.Of(now), Intervals(now), TimeZoneInfo.Local);
            _icon.Text = $"Today {Formatting.HoursMinutes(todayActive)}";
            ShowOverLimit(_settings.IsOverDailyLimit(todayActive));

            if (_popup.Visible)
                _popup.Render(now);
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException)
        {
            ErrorLog.Write(e);
        }
    }

    private WeekSummary Summarize(DateOnly anyDayInWeek, DateTimeOffset now)
        => WeekCalculator.For(anyDayInWeek, Intervals(now), TimeZoneInfo.Local);

    private IReadOnlyList<Interval> Intervals(DateTimeOffset now) => ActiveIntervals.From(_store.ReadAll(), now);

    private void Record(StateChange? change) => _writer.Record(change);

    private void OnSessionSwitch(object? sender, SessionSwitchEventArgs e)
    {
        var now = DateTimeOffset.Now;
        switch (e.Reason)
        {
            case SessionSwitchReason.SessionLock:
                Record(_tracker.Lock(now, NativeIdle.LastInput(now)));
                break;
            case SessionSwitchReason.SessionUnlock:
                Record(_tracker.Unlock(now));
                break;
        }
    }

    private void OnPowerModeChanged(object? sender, PowerModeChangedEventArgs e)
    {
        var now = DateTimeOffset.Now;
        switch (e.Mode)
        {
            case PowerModes.Suspend:
                Record(_tracker.Suspend(now, NativeIdle.LastInput(now)));
                break;
            case PowerModes.Resume:
                ResetClockReference(now);
                Record(_tracker.Resume(now));
                break;
        }
    }

    // SessionEnded, not SessionEnding: a shutdown another app vetoes must not end tracking.
    private void OnSessionEnded(object? sender, SessionEndedEventArgs e) => Record(_tracker.Exit(DateTimeOffset.Now));

    // Also raised when the time zone changes: drop the cached local zone so days follow the new one.
    private void OnTimeChanged(object? sender, EventArgs e)
    {
        TimeZoneInfo.ClearCachedData();
        var now = DateTimeOffset.Now;
        var expectedNow = _referenceWall + Stopwatch.GetElapsedTime(_referenceTimestamp);
        foreach (var change in _tracker.ClockChanged(expectedNow, now))
            Record(change);
        ResetClockReference(now);
    }

    private void ResetClockReference(DateTimeOffset now)
    {
        _referenceWall = now;
        _referenceTimestamp = Stopwatch.GetTimestamp();
    }

    // The icon is drawn at the current small-icon size; redraw it when the display changes.
    private void OnDisplaySettingsChanged(object? sender, EventArgs e) => ReplaceIcon();

    // Red once today goes over the daily limit; redrawn only when that changes, not every poll.
    private void ShowOverLimit(bool overLimit)
    {
        if (overLimit == _overLimit)
            return;

        _overLimit = overLimit;
        ReplaceIcon();
    }

    private void ReplaceIcon()
    {
        var old = _icon.Icon;
        _icon.Icon = ClockIcon.Create(_overLimit);
        old?.Dispose();
    }

    private void OnIconClick(object? sender, MouseEventArgs e)
    {
        if (e.Button == MouseButtons.Left)
            _popup.Toggle(DateTimeOffset.Now);
    }

    /// <summary>
    /// Turns autostart on the first time WorkTime ever runs (an "initialised" marker, so deleting the log to
    /// reset the data doesn't override a choice to turn it off), and repoints it if its target exe is gone.
    /// </summary>
    private static void SetUpAutostart()
    {
        if (Environment.ProcessPath is not { } exePath)
            return;

        var marker = Path.Combine(EventStore.DefaultDirectory, "initialised");
        if (!File.Exists(marker))
        {
            Autostart.Enable(exePath);
            Directory.CreateDirectory(EventStore.DefaultDirectory);
            File.WriteAllText(marker, "");
        }
        else if (Autostart.TargetPath is { } target && !File.Exists(target))
        {
            Autostart.Enable(exePath);
        }
    }

    private void OpenSettings()
    {
        using var form = new SettingsForm(_settings);
        if (form.ShowDialog() != DialogResult.OK)
            return;

        try
        {
            _settingsStore.Save(form.Result);
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException)
        {
            ErrorLog.Write(e);
            var message = string.Join(Environment.NewLine + Environment.NewLine,
                "The settings could not be saved, so they apply only until WorkTime restarts.", e.Message);
            MessageBox.Show(message, "WorkTime", MessageBoxButtons.OK, MessageBoxIcon.Warning);
        }

        _settings = form.Result;
        _tracker.IdleThreshold = _settings.IdleThreshold;
        Poll();
    }

    private void ToggleAutostart()
    {
        if (Autostart.IsEnabled)
            Autostart.Disable();
        else if (Environment.ProcessPath is { } exePath)
            Autostart.Enable(exePath);
    }

    private static void OpenDataFolder()
    {
        Directory.CreateDirectory(EventStore.DefaultDirectory);
        Process.Start(new ProcessStartInfo(EventStore.DefaultDirectory) { UseShellExecute = true });
    }

    protected override void ExitThreadCore()
    {
        Record(_tracker.Exit(DateTimeOffset.Now));

        SystemEvents.SessionSwitch -= OnSessionSwitch;
        SystemEvents.PowerModeChanged -= OnPowerModeChanged;
        SystemEvents.SessionEnded -= OnSessionEnded;
        SystemEvents.TimeChanged -= OnTimeChanged;
        SystemEvents.DisplaySettingsChanged -= OnDisplaySettingsChanged;

        _timer.Dispose();
        _icon.Visible = false;
        _icon.Icon?.Dispose();
        _icon.Dispose();
        _popup.Dispose();

        base.ExitThreadCore();
    }
}
