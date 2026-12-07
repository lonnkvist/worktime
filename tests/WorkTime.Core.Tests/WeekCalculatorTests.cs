namespace WorkTime.Core.Tests;

public class WeekCalculatorTests
{
    private static readonly TimeSpan Cet = TimeSpan.FromHours(1);
    private static readonly TimeSpan Cest = TimeSpan.FromHours(2);

    // A fixed zone with DST, so the tests don't depend on the machine's time zone.
    private static readonly TimeZoneInfo Oslo = TimeZoneInfo.FindSystemTimeZoneById("Europe/Oslo");

    [Fact]
    public void Interval_crossing_midnight_is_split()
    {
        Interval[] intervals = [new(new(2026, 12, 3, 22, 0, 0, Cet), new(2026, 12, 4, 2, 0, 0, Cet))];

        Assert.Equal(TimeSpan.FromHours(2), WeekCalculator.ForDay(new(2026, 12, 3), intervals, Oslo));
        Assert.Equal(TimeSpan.FromHours(2), WeekCalculator.ForDay(new(2026, 12, 4), intervals, Oslo));
    }

    [Fact]
    public void Week_runs_monday_to_sunday()
    {
        var week = WeekCalculator.For(new DateOnly(2026, 12, 6), [], Oslo);

        Assert.Equal(new DateOnly(2026, 11, 30), week.Monday);
        Assert.Equal(7, week.Days.Count);
        Assert.Equal(new DateOnly(2026, 12, 6), week.Days[^1].Date);
        Assert.Equal(49, week.IsoWeek);
        Assert.Equal(2026, week.IsoYear);
    }

    [Fact]
    public void Interval_in_utc_is_assigned_to_oslo_day()
    {
        Interval[] intervals = [new(new(2026, 12, 3, 23, 30, 0, TimeSpan.Zero), new(2026, 12, 4, 0, 30, 0, TimeSpan.Zero))];

        Assert.Equal(TimeSpan.Zero, WeekCalculator.ForDay(new(2026, 12, 3), intervals, Oslo));
        Assert.Equal(TimeSpan.FromHours(1), WeekCalculator.ForDay(new(2026, 12, 4), intervals, Oslo));
    }

    [Fact]
    public void Spring_forward_day_counts_real_elapsed_time()
    {
        Interval[] intervals = [new(new(2026, 3, 29, 0, 0, 0, Cet), new(2026, 3, 30, 0, 0, 0, Cest))];

        Assert.Equal(TimeSpan.FromHours(23), WeekCalculator.ForDay(new(2026, 3, 29), intervals, Oslo));
    }

    [Fact]
    public void Fall_back_day_counts_real_elapsed_time()
    {
        Interval[] intervals = [new(new(2026, 10, 25, 0, 0, 0, Cest), new(2026, 10, 26, 0, 0, 0, Cet))];

        Assert.Equal(TimeSpan.FromHours(25), WeekCalculator.ForDay(new(2026, 10, 25), intervals, Oslo));
    }

    [Fact]
    public void Total_sums_days()
    {
        Interval[] intervals =
        [
            new(new(2026, 11, 30, 8, 0, 0, Cet), new(2026, 11, 30, 16, 0, 0, Cet)),
            new(new(2026, 12, 2, 9, 0, 0, Cet), new(2026, 12, 2, 10, 30, 0, Cet)),
        ];

        Assert.Equal(TimeSpan.FromHours(9.5), WeekCalculator.For(new DateOnly(2026, 12, 4), intervals, Oslo).Total);
    }

    [Fact]
    public void Days_are_whole_minutes_so_they_add_up_to_the_total()
    {
        Interval[] intervals =
        [
            new(new(2026, 11, 30, 8, 0, 0, Cet), new(2026, 11, 30, 9, 0, 40, Cet)),
            new(new(2026, 12, 1, 8, 0, 0, Cet), new(2026, 12, 1, 9, 0, 40, Cet)),
        ];

        var week = WeekCalculator.For(new DateOnly(2026, 12, 4), intervals, Oslo);

        Assert.Equal(TimeSpan.FromHours(1), week.Days[0].Active);
        Assert.Equal(TimeSpan.FromHours(2), week.Total);
    }
}
