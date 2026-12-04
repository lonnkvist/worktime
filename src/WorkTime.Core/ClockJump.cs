namespace WorkTime.Core;

public static class ClockJump
{
    /// <summary>Clock changes up to this size are treated as skew and absorbed; larger ones start a new timeline.</summary>
    public static readonly TimeSpan Threshold = TimeSpan.FromMinutes(2);
}
