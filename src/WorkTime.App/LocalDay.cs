namespace WorkTime.App;

internal static class LocalDay
{
    /// <summary>The calendar day <paramref name="now"/> falls on in the machine's time zone.</summary>
    public static DateOnly Of(DateTimeOffset now) => DateOnly.FromDateTime(TimeZoneInfo.ConvertTime(now, TimeZoneInfo.Local).DateTime);
}
