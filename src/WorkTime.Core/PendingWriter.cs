namespace WorkTime.Core;

/// <summary>
/// Writes state changes in order. A change that fails with an IO or access error is kept and
/// retried on <see cref="Flush"/>, so the log catches up with the tracker instead of losing it.
/// </summary>
public sealed class PendingWriter(Action<StateChange> write)
{
    private readonly Queue<StateChange> _pending = new();

    public int PendingCount => _pending.Count;

    public void Record(StateChange? change)
    {
        if (change is null)
            return;

        _pending.Enqueue(change);
        Flush();
    }

    public void Flush()
    {
        while (_pending.TryPeek(out var next))
        {
            try
            {
                write(next);
            }
            catch (Exception e) when (e is IOException or UnauthorizedAccessException)
            {
                return;
            }
            _pending.Dequeue();
        }
    }
}
