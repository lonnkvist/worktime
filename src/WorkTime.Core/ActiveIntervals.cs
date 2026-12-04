namespace WorkTime.Core;

public static class ActiveIntervals
{
    /// <summary>
    /// Turns state changes, in the order they were written, into the intervals spent active.
    /// A timestamp earlier than the one before it (clock set back) counts as happening at that
    /// earlier line's time, so a clock jump can undercount but never overcount. Repeated states
    /// are ignored, and an interval still open at the end closes at <paramref name="now"/>.
    /// </summary>
    public static IReadOnlyList<Interval> From(IEnumerable<StateChange> changes, DateTimeOffset now)
    {
        var intervals = new List<Interval>();
        DateTimeOffset? openSince = null;
        var latest = DateTimeOffset.MinValue;

        foreach (var change in changes)
        {
            latest = change.At > latest ? change.At : latest;

            switch (change.State, openSince)
            {
                case (ActivityState.Active, null):
                    openSince = latest;
                    break;
                case (ActivityState.Away, { } start):
                    AddIfPositive(start, latest);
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
