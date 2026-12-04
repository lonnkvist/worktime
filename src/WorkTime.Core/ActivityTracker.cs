namespace WorkTime.Core;

/// <summary>
/// Derives active or away from lock, sleep and idle signals. Each signal returns the
/// <see cref="StateChange"/> to record, or null when the derived state did not change.
/// A change is never stamped earlier than the previous one, so a backdated idle cannot precede a resume or unlock.
/// </summary>
public sealed class ActivityTracker(TimeSpan idleThreshold)
{
    public static readonly TimeSpan DefaultIdleThreshold = TimeSpan.FromMinutes(5);

    private bool _running;
    private bool _exited;
    private bool _locked;
    private bool _asleep;
    private bool _idle;
    private DateTimeOffset _lastChangeAt = DateTimeOffset.MinValue;

    public ActivityState State { get; private set; } = ActivityState.Away;

    public StateChange? Start(DateTimeOffset at)
    {
        if (_exited)
            return null;

        _running = true;
        return Transition(at, "start");
    }

    /// <summary>Stamped at the last input, so idle minutes before an automatic lock are not counted.</summary>
    public StateChange? Lock(DateTimeOffset at, DateTimeOffset lastInput)
    {
        _locked = true;
        return Transition(Earliest(at, lastInput), "lock");
    }

    public StateChange? Unlock(DateTimeOffset at)
    {
        _locked = false;
        _idle = false;
        return Transition(at, "unlock");
    }

    /// <summary>Stamped at the last input, so idle minutes before an automatic sleep are not counted.</summary>
    public StateChange? Suspend(DateTimeOffset at, DateTimeOffset lastInput)
    {
        _asleep = true;
        return Transition(Earliest(at, lastInput), "sleep");
    }

    public StateChange? Resume(DateTimeOffset at)
    {
        _asleep = false;
        return Transition(at, "resume");
    }

    /// <summary>Idle changes are stamped at <paramref name="lastInput"/>: when idling began, or the input that ended it.</summary>
    public StateChange? IdleCheck(DateTimeOffset now, DateTimeOffset lastInput)
    {
        if (!_running || _locked || _asleep)
            return null;

        _idle = now - lastInput >= idleThreshold;
        return Transition(lastInput, _idle ? "idle" : "input");
    }

    public StateChange? Exit(DateTimeOffset at)
    {
        if (_exited)
            return null;

        _running = false;
        var change = Transition(at, "exit");
        _exited = true;
        return change;
    }

    private static DateTimeOffset Earliest(DateTimeOffset a, DateTimeOffset b) => a < b ? a : b;

    private StateChange? Transition(DateTimeOffset at, string reason)
    {
        if (_exited)
            return null;

        var derived = _running && !_locked && !_asleep && !_idle ? ActivityState.Active : ActivityState.Away;
        if (derived == State)
            return null;

        State = derived;
        _lastChangeAt = at > _lastChangeAt ? at : _lastChangeAt;
        return new StateChange(_lastChangeAt, derived, reason);
    }
}
