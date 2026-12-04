namespace WorkTime.Core.Tests;

public class DailyLimitTests
{
    [Theory]
    [InlineData(0, false)]
    [InlineData(480, false)]
    [InlineData(481, true)]
    public void Exceeded_only_above_eight_hours(int minutes, bool exceeded)
        => Assert.Equal(exceeded, DailyLimit.IsExceeded(TimeSpan.FromMinutes(minutes)));
}
