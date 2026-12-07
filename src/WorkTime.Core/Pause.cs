using System.Globalization;

namespace WorkTime.Core;

public static class Pause
{
    /// <summary>True once <paramref name="now"/> has reached the first <paramref name="endsAt"/> (local time) after the pause began.</summary>
    public static bool HasExpired(DateTimeOffset pausedAt, DateTimeOffset now, TimeZoneInfo zone, TimeOnly endsAt)
    {
        var localPause = TimeZoneInfo.ConvertTime(pausedAt, zone);
        var endDay = DateOnly.FromDateTime(localPause.DateTime);
        if (TimeOnly.FromDateTime(localPause.DateTime) >= endsAt)
            endDay = endDay.AddDays(1);

        var localEnd = endDay.ToDateTime(endsAt);
        return now >= new DateTimeOffset(localEnd, zone.GetUtcOffset(localEnd));
    }
}

/// <summary>Keeps a pause across restarts: the "paused" file holds when it began, and exists only while paused.</summary>
public sealed class PauseStore(string directory)
{
    private string PausePath => Path.Combine(directory, "paused");

    public DateTimeOffset? Load()
    {
        try
        {
            return File.Exists(PausePath)
                && DateTimeOffset.TryParseExact(File.ReadAllText(PausePath).Trim(), "o", CultureInfo.InvariantCulture, DateTimeStyles.None, out var at)
                ? at
                : null;
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException)
        {
            return null;
        }
    }

    public void Save(DateTimeOffset pausedAt)
    {
        Directory.CreateDirectory(directory);
        File.WriteAllText(PausePath, pausedAt.ToString("o", CultureInfo.InvariantCulture));
    }

    public void Clear() => File.Delete(PausePath);
}
