using System.Globalization;

namespace WorkTime.Core;

public static class WeekCalculator
{
    public static WeekSummary For(DateOnly anyDayInWeek, IReadOnlyList<Interval> intervals, TimeZoneInfo zone)
    {
        var monday = anyDayInWeek.AddDays(-DaysSinceMonday(anyDayInWeek.DayOfWeek));
        var mondayAsDateTime = monday.ToDateTime(TimeOnly.MinValue);

        var days = Enumerable.Range(0, 7)
            .Select(offset => monday.AddDays(offset))
            .Select(day => new DaySummary(day, ForDay(day, intervals, zone)))
            .ToList();

        return new WeekSummary(monday, ISOWeek.GetWeekOfYear(mondayAsDateTime), ISOWeek.GetYear(mondayAsDateTime), days);
    }

    /// <summary>
    /// Active time within <paramref name="day"/>, from local midnight to the next local midnight in <paramref name="zone"/>,
    /// in whole minutes, so the days shown add up to the week's total.
    /// </summary>
    public static TimeSpan ForDay(DateOnly day, IReadOnlyList<Interval> intervals, TimeZoneInfo zone)
    {
        var dayStart = LocalMidnight(day, zone);
        var dayEnd = LocalMidnight(day.AddDays(1), zone);

        var active = intervals.Aggregate(TimeSpan.Zero, (sum, interval) => sum + Overlap(interval, dayStart, dayEnd));
        return TimeSpan.FromMinutes(Math.Floor(active.TotalMinutes));
    }

    private static TimeSpan Overlap(Interval interval, DateTimeOffset start, DateTimeOffset end)
    {
        var overlapStart = interval.Start > start ? interval.Start : start;
        var overlapEnd = interval.End < end ? interval.End : end;
        return overlapEnd > overlapStart ? overlapEnd - overlapStart : TimeSpan.Zero;
    }

    private static DateTimeOffset LocalMidnight(DateOnly day, TimeZoneInfo zone)
    {
        var midnight = day.ToDateTime(TimeOnly.MinValue);
        return new DateTimeOffset(midnight, zone.GetUtcOffset(midnight));
    }

    private static int DaysSinceMonday(DayOfWeek dayOfWeek) => ((int)dayOfWeek + 6) % 7;
}
