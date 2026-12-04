namespace WorkTime.Core.Tests;

public class ActiveIntervalsTests
{
    private static DateTimeOffset At(int hour, int minute = 0) => new(2026, 12, 4, hour, minute, 0, TimeSpan.FromHours(1));

    private static StateChange Active(DateTimeOffset at) => new(at, ActivityState.Active, "unlock");
    private static StateChange Away(DateTimeOffset at) => new(at, ActivityState.Away, "lock");

    private static readonly DateTimeOffset LateNow = At(23);

    [Fact]
    public void Active_then_away_gives_one_interval()
        => Assert.Equal(
            [new Interval(At(8), At(12))],
            ActiveIntervals.From([Active(At(8)), Away(At(12))], LateNow));

    [Fact]
    public void Repeated_states_are_ignored()
        => Assert.Equal(
            [new Interval(At(8), At(10))],
            ActiveIntervals.From([Active(At(8)), Active(At(9)), Away(At(10)), Away(At(11))], LateNow));

    [Fact]
    public void Open_interval_closes_at_now()
        => Assert.Equal(
            [new Interval(At(8), At(9, 30))],
            ActiveIntervals.From([Active(At(8))], At(9, 30)));

    [Fact]
    public void Earlier_stamped_line_counts_as_happening_when_written()
        => Assert.Empty(ActiveIntervals.From([Away(At(12)), Active(At(8))], At(8, 30)));

    [Fact]
    public void Clock_set_back_while_active_does_not_leave_interval_open()
    {
        var nextMorning = At(10).AddHours(21);

        Assert.Empty(ActiveIntervals.From([Active(At(10)), Away(At(9, 45))], nextMorning));
    }

    [Fact]
    public void Clock_set_back_never_yields_negative_duration_or_overcounts()
    {
        var intervals = ActiveIntervals.From([Active(At(10)), Away(At(9)), Active(At(9, 30))], At(11));

        Assert.All(intervals, interval => Assert.True(interval.Duration >= TimeSpan.Zero));
        Assert.Equal(TimeSpan.FromHours(1), intervals.Aggregate(TimeSpan.Zero, (sum, i) => sum + i.Duration));
    }

    [Fact]
    public void Leading_away_is_ignored()
        => Assert.Equal(
            [new Interval(At(8), At(9))],
            ActiveIntervals.From([Away(At(7)), Active(At(8)), Away(At(9))], LateNow));
}
