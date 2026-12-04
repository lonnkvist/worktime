namespace WorkTime.Core;

public static class ActiveIntervals
{
    /// <summary>
    /// Turns state changes into the intervals spent active. Changes are ordered by time,
    /// repeated states are ignored, and an interval still open at the end closes at <paramref name="now"/>.
    /// </summary>
    public static IReadOnlyList<Interval> From(IEnumerable<StateChange> changes, DateTimeOffset now)
    {
        var intervals = new List<Interval>();
        DateTimeOffset? openSince = null;

        foreach (var change in changes.OrderBy(c => c.At))
        {
            switch (change.State, openSince)
            {
                case (ActivityState.Active, null):
                    openSince = change.At;
                    break;
                case (ActivityState.Away, { } start):
                    AddIfPositive(start, change.At);
                    openSince = null;
                    break;
            }
        }

        if (openSince is { } stillOpen)
            AddIfPositive(stillOpen, now);

        return intervals;

        void AddIfPositive(DateTimeOffset start, DateTimeOffset end)
        {
            if (end > start)
                intervals.Add(new Interval(start, end));
        }
    }
}
