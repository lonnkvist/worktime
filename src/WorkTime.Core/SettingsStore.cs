using System.Globalization;
using System.Text.Json;

namespace WorkTime.Core;

/// <summary>
/// settings.json in the data folder, e.g. <c>{ "dailyLimitHours": 8, "idleMinutes": 5, "pauseEndsAt": "06:00" }</c>.
/// A missing or unreadable file gives the defaults; a missing value keeps its default; values are clamped to range.
/// </summary>
public sealed class SettingsStore(string directory)
{
    private const string TimeFormat = "HH:mm";

    private static readonly JsonSerializerOptions Json = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        WriteIndented = true,
    };

    private string SettingsPath => Path.Combine(directory, "settings.json");

    public Settings Load()
    {
        if (!File.Exists(SettingsPath))
            return Settings.Default;

        try
        {
            var file = JsonSerializer.Deserialize<SettingsFile>(File.ReadAllText(SettingsPath), Json);
            return new Settings(
                file?.DailyLimitHours is { } hours ? TimeSpan.FromHours(hours) : Settings.Default.DailyLimit,
                file?.IdleMinutes is { } minutes ? TimeSpan.FromMinutes(minutes) : Settings.Default.IdleThreshold,
                TimeOnly.TryParseExact(file?.PauseEndsAt, TimeFormat, CultureInfo.InvariantCulture, DateTimeStyles.None, out var endsAt)
                    ? endsAt
                    : Settings.Default.PauseEndsAt)
                .Clamped();
        }
        catch (Exception e) when (e is JsonException or IOException or UnauthorizedAccessException)
        {
            return Settings.Default;
        }
    }

    public void Save(Settings settings)
    {
        Directory.CreateDirectory(directory);

        var file = new SettingsFile(settings.DailyLimit.TotalHours, (int)settings.IdleThreshold.TotalMinutes,
            settings.PauseEndsAt.ToString(TimeFormat, CultureInfo.InvariantCulture));
        var temporary = SettingsPath + ".tmp";
        File.WriteAllText(temporary, JsonSerializer.Serialize(file, Json));
        File.Move(temporary, SettingsPath, overwrite: true);
    }

    private sealed record SettingsFile(double? DailyLimitHours, int? IdleMinutes, string? PauseEndsAt);
}
