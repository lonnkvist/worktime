namespace WorkTime.Core.Tests;

public class IdleTimeTests
{
    [Fact]
    public void Elapsed_is_difference()
        => Assert.Equal(TimeSpan.FromSeconds(6), IdleTime.Elapsed(nowTicks: 10_000, lastInputTicks: 4_000));

    [Fact]
    public void Elapsed_survives_tick_wrap()
        => Assert.Equal(TimeSpan.FromMilliseconds(2_000), IdleTime.Elapsed(nowTicks: 1_000, lastInputTicks: uint.MaxValue - 999));
}
