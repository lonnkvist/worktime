namespace WorkTime.Core;

public static class ActiveIntervals
{
    /// <summary>
    /// Turns state changes, in the order they were written, into the intervals spent active.
    /// A small backward step in time (skew) counts as happening at the previous line's time.
    /// A larger one means the clock was changed: any open interval closes where the old timeline
    /// ended and counting continues on the new one, so a wrong clock cannot freeze later lines.
    /// Repeated states are ignored, and an interval still open at the end closes at <paramref name="now"/>.
    /// </summary>
    public static IReadOnlyList<Interval> From(IEnumerable<StateChange> changes, DateTimeOffset now)
    {
        var intervals = new List<Interval>();
        DateTimeOffset? openSince = null;
        var latest = DateTimeOffset.MinValue;

        foreach (var change in changes)
        {
            if (latest - change.At > ClockJump.Threshold)
            {
                if (openSince is { } start)
                    AddIfPositive(start, latest);
                openSince = null;
                latest = change.At;
            }
            else
            {
                latest = change.At > latest ? change.At : latest;
            }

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
