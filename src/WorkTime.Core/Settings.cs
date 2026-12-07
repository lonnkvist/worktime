namespace WorkTime.Core;

/// <summary>User settings: when the tray icon turns red, and how long without input counts as away.</summary>
public sealed record Settings(TimeSpan DailyLimit, TimeSpan IdleThreshold)
{
    public static readonly TimeSpan MinDailyLimit = TimeSpan.FromHours(0.5);
    public static readonly TimeSpan MaxDailyLimit = TimeSpan.FromHours(24);
    public static readonly TimeSpan MinIdleThreshold = TimeSpan.FromMinutes(1);
    public static readonly TimeSpan MaxIdleThreshold = TimeSpan.FromMinutes(60);

    public static Settings Default { get; } = new(TimeSpan.FromHours(8), TimeSpan.FromMinutes(5));

    public bool IsOverDailyLimit(TimeSpan today) => today > DailyLimit;

    public Settings Clamped() => new(
        Clamp(DailyLimit, MinDailyLimit, MaxDailyLimit),
        Clamp(IdleThreshold, MinIdleThreshold, MaxIdleThreshold));

    private static TimeSpan Clamp(TimeSpan value, TimeSpan min, TimeSpan max)
        => value < min ? min : value > max ? max : value;
}
