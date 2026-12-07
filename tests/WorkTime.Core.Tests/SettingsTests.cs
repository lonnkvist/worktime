namespace WorkTime.Core.Tests;

public sealed class SettingsTests : IDisposable
{
    private readonly string _directory = Path.Combine(Path.GetTempPath(), "WorkTimeTests", Guid.NewGuid().ToString("N"));
    private readonly SettingsStore _store;

    public SettingsTests() => _store = new SettingsStore(_directory);

    public void Dispose()
    {
        if (Directory.Exists(_directory))
            Directory.Delete(_directory, recursive: true);
    }

    private string SettingsPath => Path.Combine(_directory, "settings.json");

    [Fact]
    public void Defaults_are_eight_hours_five_minutes_and_six_am()
        => Assert.Equal(new Settings(TimeSpan.FromHours(8), TimeSpan.FromMinutes(5), new TimeOnly(6, 0)), Settings.Default);

    [Fact]
    public void Missing_file_gives_defaults()
        => Assert.Equal(Settings.Default, _store.Load());

    [Fact]
    public void Save_then_Load_round_trips()
    {
        var settings = new Settings(TimeSpan.FromHours(7.5), TimeSpan.FromMinutes(10), new TimeOnly(5, 30));

        _store.Save(settings);

        Assert.Equal(settings, _store.Load());
    }

    [Fact]
    public void File_is_readable_json()
    {
        _store.Save(new Settings(TimeSpan.FromHours(7.5), TimeSpan.FromMinutes(10), new TimeOnly(5, 30)));

        var json = File.ReadAllText(SettingsPath);
        Assert.Contains("\"dailyLimitHours\": 7.5", json);
        Assert.Contains("\"idleMinutes\": 10", json);
        Assert.Contains("\"pauseEndsAt\": \"05:30\"", json);
    }

    [Fact]
    public void Corrupt_file_gives_defaults()
    {
        Directory.CreateDirectory(_directory);
        File.WriteAllText(SettingsPath, "{ not json");

        Assert.Equal(Settings.Default, _store.Load());
    }

    [Fact]
    public void Missing_value_keeps_its_default()
    {
        Directory.CreateDirectory(_directory);
        File.WriteAllText(SettingsPath, """{ "idleMinutes": 15 }""");

        Assert.Equal(Settings.Default with { IdleThreshold = TimeSpan.FromMinutes(15) }, _store.Load());
    }

    [Theory]
    [InlineData(0.1, 0, 0.5, 1)]
    [InlineData(30, 600, 24, 60)]
    public void Out_of_range_values_are_clamped(double hours, int minutes, double expectedHours, int expectedMinutes)
    {
        Directory.CreateDirectory(_directory);
        File.WriteAllText(SettingsPath, $$"""{ "dailyLimitHours": {{hours.ToString(System.Globalization.CultureInfo.InvariantCulture)}}, "idleMinutes": {{minutes}} }""");

        Assert.Equal(
            Settings.Default with { DailyLimit = TimeSpan.FromHours(expectedHours), IdleThreshold = TimeSpan.FromMinutes(expectedMinutes) },
            _store.Load());
    }

    [Theory]
    [InlineData("25:00")]
    [InlineData("6am")]
    public void Invalid_pause_end_time_keeps_the_default(string value)
    {
        Directory.CreateDirectory(_directory);
        File.WriteAllText(SettingsPath, $$"""{ "pauseEndsAt": "{{value}}" }""");

        Assert.Equal(Settings.Default, _store.Load());
    }

    [Theory]
    [InlineData(480, false)]
    [InlineData(481, true)]
    public void Over_the_daily_limit_only_above_it(int minutes, bool over)
        => Assert.Equal(over, Settings.Default.IsOverDailyLimit(TimeSpan.FromMinutes(minutes)));
}
