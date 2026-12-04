namespace WorkTime.App;

internal static class Formatting
{
    /// <summary>Hours and minutes, hours unbounded: 25:57.</summary>
    public static string HoursMinutes(TimeSpan time) => $"{(int)time.TotalHours}:{time.Minutes:00}";
}
