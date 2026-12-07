namespace WorkTime.Core;

/// <summary>
/// User settings: when the tray icon turns red, how long without input counts as away,
/// and the local time of day a forgotten pause ends.
/// </summary>
public sealed record Settings(TimeSpan DailyLimit, TimeSpan IdleThreshold, TimeOnly PauseEndsAt)
{
    public static readonly TimeSpan MinDailyLimit = TimeSpan.FromHours(0.5);
    public static readonly TimeSpan MaxDailyLimit = TimeSpan.FromHours(24);
    public static readonly TimeSpan MinIdleThreshold = TimeSpan.FromMinutes(1);
    public static readonly TimeSpan MaxIdleThreshold = TimeSpan.FromMinutes(60);

    public static Settings Default { get; } = new(TimeSpan.FromHours(8), TimeSpan.FromMinutes(5), new TimeOnly(6, 0));

    public bool IsOverDailyLimit(TimeSpan today) => today > DailyLimit;

    public Settings Clamped() => this with
    {
        DailyLimit = Clamp(DailyLimit, MinDailyLimit, MaxDailyLimit),
        IdleThreshold = Clamp(IdleThreshold, MinIdleThreshold, MaxIdleThreshold),
    };

    private static TimeSpan Clamp(TimeSpan value, TimeSpan min, TimeSpan max)
        => value < min ? min : value > max ? max : value;
}
