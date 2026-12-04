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
    private readonly ActivityTracker _tracker = new(ActivityTracker.DefaultIdleThreshold);
    private readonly PendingWriter _writer;
    private readonly NotifyIcon _icon;
    private readonly ToolStripMenuItem _autostartItem;
    private readonly WeekPopup _popup;
    private readonly Timer _timer = new() { Interval = (int)PollInterval.TotalMilliseconds };

    public TrayContext()
    {
        _writer = new PendingWriter(_store.Append);

        var firstRun = !File.Exists(_store.LogPath);
        _store.RecoverAfterCrash();
        if (firstRun && Environment.ProcessPath is { } exePath)
            Autostart.Enable(exePath);

        _popup = new WeekPopup(Summarize);

        _autostartItem = new ToolStripMenuItem("Start with Windows", null, (_, _) => ToggleAutostart());
        var menu = new ContextMenuStrip();
        menu.Items.Add(_autostartItem);
        menu.Items.Add("Open data folder", null, (_, _) => OpenDataFolder());
        menu.Items.Add(new ToolStripSeparator());
        menu.Items.Add("Exit", null, (_, _) => ExitThread());
        menu.Opening += (_, _) => _autostartItem.Checked = Autostart.IsEnabled;

        _icon = new NotifyIcon { Icon = SystemIcons.Information, ContextMenuStrip = menu, Visible = true };
        _icon.MouseClick += OnIconClick;

        Record(_tracker.Start(DateTimeOffset.Now));

        SystemEvents.SessionSwitch += OnSessionSwitch;
        SystemEvents.PowerModeChanged += OnPowerModeChanged;
        SystemEvents.SessionEnded += OnSessionEnded;

        _timer.Tick += (_, _) => Poll();
        _timer.Start();
        Poll();
    }

    private void Poll()
    {
        var now = DateTimeOffset.Now;
        _writer.Flush();
        Record(_tracker.IdleCheck(now, NativeIdle.LastInput(now)));

        // The log or heartbeat can be briefly locked (backup, antivirus, opened in an editor): skip this poll's
        // heartbeat or tooltip and try again on the next one; failed state changes wait in the PendingWriter.
        try
        {
            _store.WriteHeartbeat(now);

            var today = DateOnly.FromDateTime(TimeZoneInfo.ConvertTime(now, Oslo.Zone).DateTime);
            _icon.Text = $"Today {Formatting.HoursMinutes(WeekCalculator.ForDay(today, Intervals(now), Oslo.Zone))}";

            if (_popup.Visible)
                _popup.Render(now);
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException)
        {
            ErrorLog.Write(e);
        }
    }

    private WeekSummary Summarize(DateOnly anyDayInWeek, DateTimeOffset now)
        => WeekCalculator.For(anyDayInWeek, Intervals(now), Oslo.Zone);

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
                Record(_tracker.Resume(now));
                break;
        }
    }

    // SessionEnded, not SessionEnding: a shutdown another app vetoes must not end tracking.
    private void OnSessionEnded(object? sender, SessionEndedEventArgs e) => Record(_tracker.Exit(DateTimeOffset.Now));

    private void OnIconClick(object? sender, MouseEventArgs e)
    {
        if (e.Button == MouseButtons.Left)
            _popup.Toggle(DateTimeOffset.Now);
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
        Process.Start("explorer.exe", EventStore.DefaultDirectory);
    }

    protected override void ExitThreadCore()
    {
        Record(_tracker.Exit(DateTimeOffset.Now));

        SystemEvents.SessionSwitch -= OnSessionSwitch;
        SystemEvents.PowerModeChanged -= OnPowerModeChanged;
        SystemEvents.SessionEnded -= OnSessionEnded;

        _timer.Dispose();
        _icon.Visible = false;
        _icon.Dispose();
        _popup.Dispose();

        base.ExitThreadCore();
    }
}
