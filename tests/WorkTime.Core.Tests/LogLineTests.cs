namespace WorkTime.Core.Tests;

public class LogLineTests
{
    private static readonly TimeSpan Cet = TimeSpan.FromHours(1);

    [Fact]
    public void Format_writes_round_trip_timestamp_state_and_reason()
        => Assert.Equal(
            "2026-12-04T08:12:03.0000000+01:00 active unlock",
            LogLine.Format(new(new DateTimeOffset(2026, 12, 4, 8, 12, 3, Cet), ActivityState.Active, "unlock")));

    [Fact]
    public void TryParse_reads_what_Format_writes()
    {
        var original = new StateChange(new DateTimeOffset(2026, 12, 4, 11, 30, 41, Cet), ActivityState.Away, "idle");

        Assert.True(LogLine.TryParse(LogLine.Format(original), out var parsed));
        Assert.Equal(original, parsed);
    }

    [Theory]
    [InlineData("")]
    [InlineData("garbage")]
    [InlineData("2026-12-04T08:12:03.0000000+01:00 active")]
    [InlineData("2026-12-04T08:12:03.0000000+01:00 dancing unlock")]
    [InlineData("2026-12-04T08:12:0")]
    public void TryParse_rejects_malformed_lines(string line)
        => Assert.False(LogLine.TryParse(line, out _));
}
