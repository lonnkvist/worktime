namespace WorkTime.Core.Tests;

public class HeartbeatTests
{
    private static DateTimeOffset At(int hour, int minute = 0) => new(2026, 12, 4, hour, minute, 0, TimeSpan.FromHours(1));

    [Fact]
    public void Active_heartbeat_is_the_last_input()
        => Assert.Equal(At(10), Heartbeat.ValueFor(ActivityState.Active, pendingWrites: 0, now: At(10, 4), lastInput: At(10)));

    [Fact]
    public void Away_writes_no_heartbeat()
        => Assert.Null(Heartbeat.ValueFor(ActivityState.Away, pendingWrites: 0, now: At(10, 4), lastInput: At(10)));

    [Fact]
    public void Pending_writes_stop_the_heartbeat()
        => Assert.Null(Heartbeat.ValueFor(ActivityState.Active, pendingWrites: 1, now: At(10, 4), lastInput: At(10)));

    [Fact]
    public void Heartbeat_is_never_in_the_future()
        => Assert.Equal(At(10), Heartbeat.ValueFor(ActivityState.Active, pendingWrites: 0, now: At(10), lastInput: At(10, 1)));
}
