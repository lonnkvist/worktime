namespace WorkTime.Core;

/// <summary>Active time per day for one Monday-to-Sunday week. <see cref="Days"/> has 7 entries, Monday first.</summary>
public sealed record WeekSummary(DateOnly Monday, int IsoWeek, int IsoYear, IReadOnlyList<DaySummary> Days)
{
    public TimeSpan Total { get; } = Days.Aggregate(TimeSpan.Zero, (sum, day) => sum + day.Active);
}
