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
    private DateTimeOffset? _asleepSince;
    private bool _idle;
    private DateTimeOffset _lastChangeAt = DateTimeOffset.MinValue;

    public ActivityState State { get; private set; } = ActivityState.Away;

    /// <summary>Can be changed while running; applies from the next idle check.</summary>
    public TimeSpan IdleThreshold { get; set; } = idleThreshold;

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

    /// <summary>Unlocking also proves the machine is awake, in case the resume event was missed.</summary>
    public StateChange? Unlock(DateTimeOffset at)
    {
        _locked = false;
        _asleepSince = null;
        _idle = false;
        return Transition(at, "unlock");
    }

    /// <summary>Stamped at the last input, so idle minutes before an automatic sleep are not counted.</summary>
    public StateChange? Suspend(DateTimeOffset at, DateTimeOffset lastInput)
    {
        _asleepSince = at;
        return Transition(Earliest(at, lastInput), "sleep");
    }

    public StateChange? Resume(DateTimeOffset at)
    {
        _asleepSince = null;
        return Transition(at, "resume");
    }

    /// <summary>
    /// Idle changes are stamped at <paramref name="lastInput"/>: when idling began, or the input that ended it.
    /// Input after a suspend means the machine is awake again, even if the resume event was missed.
    /// </summary>
    public StateChange? IdleCheck(DateTimeOffset now, DateTimeOffset lastInput)
    {
        var resumed = _asleepSince is { } suspendedAt && lastInput > suspendedAt;
        if (resumed)
            _asleepSince = null;

        if (!_running || _locked || _asleepSince is not null)
            return null;

        _idle = now - lastInput >= IdleThreshold;
        return Transition(lastInput, resumed ? "resume" : _idle ? "idle" : "input");
    }

    /// <summary>
    /// The system clock was changed. <paramref name="expectedNow"/> is the time on the old clock. If active,
    /// the interval is closed on the old clock and reopened on the new one, so the jump itself is not counted.
    /// Later changes are no longer held back by timestamps from the old clock.
    /// </summary>
    public IReadOnlyList<StateChange> ClockChanged(DateTimeOffset expectedNow, DateTimeOffset now)
    {
        if (_exited || (now - expectedNow).Duration() <= ClockJump.Threshold)
            return [];

        _lastChangeAt = DateTimeOffset.MinValue;
        if (State != ActivityState.Active)
            return [];

        var closeOnOldClock = new StateChange(expectedNow, ActivityState.Away, "clock");
        _lastChangeAt = now;
        return [closeOnOldClock, new StateChange(now, ActivityState.Active, "clock")];
    }

    public bool IsPaused { get; private set; }

    /// <summary>Not working, even if unlocked and in use. Holds until <see cref="Unpause"/>.</summary>
    public StateChange? Pause(DateTimeOffset at)
    {
        if (_exited)
            return null;

        IsPaused = true;
        return Transition(at, "pause");
    }

    public StateChange? Unpause(DateTimeOffset at)
    {
        if (_exited)
            return null;

        IsPaused = false;
        return Transition(at, "unpause");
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

        var derived = _running && !IsPaused && !_locked && _asleepSince is null && !_idle ? ActivityState.Active : ActivityState.Away;
        if (derived == State)
            return null;

        State = derived;
        _lastChangeAt = at > _lastChangeAt ? at : _lastChangeAt;
        return new StateChange(_lastChangeAt, derived, reason);
    }
}
