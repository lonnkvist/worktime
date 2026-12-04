namespace WorkTime.Core.Tests;

public class PendingWriterTests
{
    private static StateChange Change(int hour, ActivityState state)
        => new(new DateTimeOffset(2026, 12, 4, hour, 0, 0, TimeSpan.FromHours(1)), state, "test");

    [Fact]
    public void Failed_write_is_kept_and_retried_in_order()
    {
        var written = new List<StateChange>();
        var failing = true;
        var writer = new PendingWriter(change =>
        {
            if (failing)
                throw new IOException("locked");
            written.Add(change);
        });

        writer.Record(Change(9, ActivityState.Away));
        writer.Record(Change(10, ActivityState.Active));
        Assert.Empty(written);
        Assert.Equal(2, writer.PendingCount);

        failing = false;
        writer.Flush();

        Assert.Equal([Change(9, ActivityState.Away), Change(10, ActivityState.Active)], written);
        Assert.Equal(0, writer.PendingCount);
    }

    [Fact]
    public void Access_denied_is_treated_like_an_io_failure()
    {
        var writer = new PendingWriter(_ => throw new UnauthorizedAccessException());

        writer.Record(Change(9, ActivityState.Away));

        Assert.Equal(1, writer.PendingCount);
    }

    [Fact]
    public void Null_change_writes_nothing()
    {
        var calls = 0;
        new PendingWriter(_ => calls++).Record(null);

        Assert.Equal(0, calls);
    }
}
