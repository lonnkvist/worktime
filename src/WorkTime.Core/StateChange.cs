namespace WorkTime.Core;

public sealed record StateChange(DateTimeOffset At, ActivityState State, string Reason);
