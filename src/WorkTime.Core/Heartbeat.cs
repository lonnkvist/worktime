namespace WorkTime.Core;

public static class Heartbeat
{
    /// <summary>
    /// What to write to the heartbeat file, or null to leave it alone. Only while active with nothing waiting
    /// to be written, and at the last input, so crash recovery never credits idle or unrecorded away time.
    /// </summary>
    public static DateTimeOffset? ValueFor(ActivityState state, int pendingWrites, DateTimeOffset now, DateTimeOffset lastInput)
        => state == ActivityState.Active && pendingWrites == 0
            ? lastInput < now ? lastInput : now
            : null;
}
