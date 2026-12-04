namespace WorkTime.Core.Tests;

public sealed class EventStoreTests : IDisposable
{
    private readonly string _directory = Path.Combine(Path.GetTempPath(), "WorkTimeTests", Guid.NewGuid().ToString("N"));
    private readonly EventStore _store;

    public EventStoreTests() => _store = new EventStore(_directory);

    public void Dispose()
    {
        if (Directory.Exists(_directory))
            Directory.Delete(_directory, recursive: true);
    }

    private string LogPath => Path.Combine(_directory, "events.log");

    private static DateTimeOffset At(int hour, int minute = 0) => new(2026, 12, 4, hour, minute, 0, TimeSpan.FromHours(1));

    [Fact]
    public void Append_then_ReadAll_round_trips()
    {
        StateChange[] changes = [new(At(8), ActivityState.Active, "start"), new(At(9), ActivityState.Away, "lock")];

        foreach (var change in changes)
            _store.Append(change);

        Assert.Equal(changes, _store.ReadAll());
    }

    [Fact]
    public void ReadAll_is_empty_when_there_is_no_log()
        => Assert.Empty(_store.ReadAll());

    [Fact]
    public void ReadAll_skips_truncated_last_line()
    {
        _store.Append(new(At(8), ActivityState.Active, "start"));
        _store.Append(new(At(9), ActivityState.Away, "lock"));
        File.AppendAllText(LogPath, "2026-12-04T09:0");

        Assert.Equal(2, _store.ReadAll().Count);
    }

    [Fact]
    public void Append_after_truncated_line_starts_on_a_new_line()
    {
        _store.Append(new(At(8), ActivityState.Active, "start"));
        File.AppendAllText(LogPath, "2026-12-04T09:0");

        _store.Append(new(At(10), ActivityState.Away, "crash"));

        Assert.Equal(new StateChange(At(10), ActivityState.Away, "crash"), _store.ReadAll()[^1]);
    }

    [Fact]
    public void ReadAll_works_while_file_is_held_open_for_append()
    {
        _store.Append(new(At(8), ActivityState.Active, "start"));
        using var writer = new FileStream(LogPath, FileMode.Append, FileAccess.Write, FileShare.ReadWrite);

        Assert.Single(_store.ReadAll());
    }

    [Fact]
    public void Recover_closes_open_active_at_heartbeat()
    {
        _store.Append(new(At(8), ActivityState.Active, "start"));
        _store.WriteHeartbeat(At(9, 42));

        var expected = new StateChange(At(9, 42), ActivityState.Away, "crash");
        Assert.Equal(expected, _store.RecoverAfterCrash());
        Assert.Equal(expected, _store.ReadAll()[^1]);
    }

    [Fact]
    public void Recover_without_heartbeat_closes_at_last_change_time()
    {
        _store.Append(new(At(8), ActivityState.Active, "start"));

        Assert.Equal(new StateChange(At(8), ActivityState.Away, "crash"), _store.RecoverAfterCrash());
    }

    [Fact]
    public void Recover_ignores_heartbeat_older_than_last_change()
    {
        _store.WriteHeartbeat(At(7));
        _store.Append(new(At(8), ActivityState.Active, "start"));

        Assert.Equal(new StateChange(At(8), ActivityState.Away, "crash"), _store.RecoverAfterCrash());
    }

    [Fact]
    public void Recover_does_nothing_when_last_state_is_away()
    {
        _store.Append(new(At(8), ActivityState.Active, "start"));
        _store.Append(new(At(17), ActivityState.Away, "exit"));
        _store.WriteHeartbeat(At(17));

        Assert.Null(_store.RecoverAfterCrash());
        Assert.Equal(2, _store.ReadAll().Count);
    }
}
