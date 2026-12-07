namespace WorkTime.Core.Tests;

public sealed class PauseTests : IDisposable
{
    private static readonly TimeZoneInfo Oslo = TimeZoneInfo.FindSystemTimeZoneById("Europe/Oslo");
    private readonly string _directory = Path.Combine(Path.GetTempPath(), "WorkTimeTests", Guid.NewGuid().ToString("N"));

    public void Dispose()
    {
        if (Directory.Exists(_directory))
            Directory.Delete(_directory, recursive: true);
    }

    private static DateTimeOffset At(int day, int hour, int minute = 0) => new(2026, 12, day, hour, minute, 0, TimeSpan.FromHours(1));

    [Theory]
    [InlineData(7, 22, 8, 5, 59, false)]
    [InlineData(7, 22, 8, 6, 0, true)]
    [InlineData(7, 5, 7, 6, 0, true)]
    [InlineData(7, 7, 7, 23, 0, false)]
    [InlineData(7, 7, 8, 6, 0, true)]
    public void Pause_ends_at_the_first_six_am_after_it_started(int pausedDay, int pausedHour, int nowDay, int nowHour, int nowMinute, bool ended)
        => Assert.Equal(ended, Pause.HasExpired(At(pausedDay, pausedHour), At(nowDay, nowHour, nowMinute), Oslo, new TimeOnly(6, 0)));

    [Theory]
    [InlineData(8, 7, 29, false)]
    [InlineData(8, 7, 30, true)]
    public void Pause_end_time_is_configurable(int nowDay, int nowHour, int nowMinute, bool ended)
        => Assert.Equal(ended, Pause.HasExpired(At(7, 22), At(nowDay, nowHour, nowMinute), Oslo, new TimeOnly(7, 30)));

    [Fact]
    public void Store_round_trips_the_pause_start()
    {
        var store = new PauseStore(_directory);

        store.Save(At(7, 22));

        Assert.Equal(At(7, 22), store.Load());
    }

    [Fact]
    public void Store_is_empty_when_not_paused()
        => Assert.Null(new PauseStore(_directory).Load());

    [Fact]
    public void Clear_removes_the_pause()
    {
        var store = new PauseStore(_directory);
        store.Save(At(7, 22));

        store.Clear();

        Assert.Null(store.Load());
    }

    [Fact]
    public void Unreadable_pause_file_counts_as_not_paused()
    {
        Directory.CreateDirectory(_directory);
        File.WriteAllText(Path.Combine(_directory, "paused"), "garbage");

        Assert.Null(new PauseStore(_directory).Load());
    }
}
