namespace WorkTime.Core;

public static class DailyLimit
{
    public static readonly TimeSpan Hours = TimeSpan.FromHours(8);

    public static bool IsExceeded(TimeSpan today) => today > Hours;
}
