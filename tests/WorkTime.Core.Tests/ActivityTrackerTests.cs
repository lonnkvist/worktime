namespace WorkTime.Core.Tests;

public class ActivityTrackerTests
{
    private static DateTimeOffset At(int hour, int minute = 0, int second = 0)
        => new(2026, 12, 4, hour, minute, second, TimeSpan.FromHours(1));

    private static ActivityTracker StartedTracker()
    {
        var tracker = new ActivityTracker(ActivityTracker.DefaultIdleThreshold);
        tracker.Start(At(8));
        return tracker;
    }

    [Fact]
    public void Start_goes_active()
        => Assert.Equal(
            new StateChange(At(8), ActivityState.Active, "start"),
            new ActivityTracker(ActivityTracker.DefaultIdleThreshold).Start(At(8)));

    [Fact]
    public void Lock_then_unlock()
    {
        var tracker = StartedTracker();

        Assert.Equal(new StateChange(At(9), ActivityState.Away, "lock"), tracker.Lock(At(9), lastInput: At(9)));
        Assert.Equal(new StateChange(At(10), ActivityState.Active, "unlock"), tracker.Unlock(At(10)));
    }

    [Fact]
    public void Lock_is_stamped_at_last_input()
        => Assert.Equal(
            new StateChange(At(9, 3), ActivityState.Away, "lock"),
            StartedTracker().Lock(At(9, 5), lastInput: At(9, 3)));

    [Fact]
    public void Suspend_is_stamped_at_last_input()
        => Assert.Equal(
            new StateChange(At(11, 58), ActivityState.Away, "sleep"),
            StartedTracker().Suspend(At(12), lastInput: At(11, 58)));

    [Fact]
    public void Lock_is_never_stamped_before_the_previous_change()
    {
        var tracker = StartedTracker();
        tracker.Suspend(At(12), lastInput: At(11, 58));
        tracker.Resume(At(13));

        Assert.Equal(
            new StateChange(At(13), ActivityState.Away, "lock"),
            tracker.Lock(At(13, 2), lastInput: At(11, 58)));
    }

    [Fact]
    public void Second_lock_returns_null()
    {
        var tracker = StartedTracker();
        tracker.Lock(At(9), lastInput: At(9));

        Assert.Null(tracker.Lock(At(9, 1), lastInput: At(9, 1)));
    }

    [Fact]
    public void Idle_away_is_stamped_at_last_input()
        => Assert.Equal(
            new StateChange(At(8, 4), ActivityState.Away, "idle"),
            StartedTracker().IdleCheck(At(8, 10), lastInput: At(8, 4)));

    [Fact]
    public void Changed_idle_threshold_applies_to_the_next_check()
    {
        var tracker = StartedTracker();
        tracker.IdleThreshold = TimeSpan.FromMinutes(15);

        Assert.Null(tracker.IdleCheck(At(8, 10), lastInput: At(8, 4)));
    }

    [Fact]
    public void Under_threshold_stays_active()
        => Assert.Null(StartedTracker().IdleCheck(At(8, 10), lastInput: At(8, 6)));

    [Fact]
    public void Input_after_idle_goes_active_at_input_time()
    {
        var tracker = StartedTracker();
        tracker.IdleCheck(At(8, 10), lastInput: At(8, 4));

        Assert.Equal(
            new StateChange(At(8, 19, 30), ActivityState.Active, "input"),
            tracker.IdleCheck(At(8, 20), lastInput: At(8, 19, 30)));
    }

    [Fact]
    public void Resume_without_lock_goes_active()
    {
        var tracker = StartedTracker();

        Assert.Equal(new StateChange(At(12), ActivityState.Away, "sleep"), tracker.Suspend(At(12), lastInput: At(12)));
        Assert.Equal(new StateChange(At(13), ActivityState.Active, "resume"), tracker.Resume(At(13)));
    }

    [Fact]
    public void Idle_after_resume_is_never_stamped_before_the_resume()
    {
        var tracker = StartedTracker();
        tracker.Suspend(At(12), lastInput: At(12));
        tracker.Resume(At(13));

        Assert.Equal(
            new StateChange(At(13), ActivityState.Away, "idle"),
            tracker.IdleCheck(At(13, 5), lastInput: At(11, 59)));
    }

    [Fact]
    public void Input_after_suspend_counts_as_resume_when_the_resume_event_is_missed()
    {
        var tracker = StartedTracker();
        tracker.Suspend(At(12), lastInput: At(12));

        Assert.Equal(
            new StateChange(At(13), ActivityState.Active, "resume"),
            tracker.IdleCheck(At(13, 0, 30), lastInput: At(13)));
    }

    [Fact]
    public void Unlock_after_a_missed_resume_goes_active()
    {
        var tracker = StartedTracker();
        tracker.Lock(At(12), lastInput: At(12));
        tracker.Suspend(At(12, 1), lastInput: At(12));

        Assert.Equal(new StateChange(At(13), ActivityState.Active, "unlock"), tracker.Unlock(At(13)));
    }

    [Fact]
    public void Input_before_suspend_does_not_count_as_resume()
    {
        var tracker = StartedTracker();
        tracker.Suspend(At(12), lastInput: At(11, 59));

        Assert.Null(tracker.IdleCheck(At(12, 0, 30), lastInput: At(11, 59)));
        Assert.Equal(ActivityState.Away, tracker.State);
    }

    [Fact]
    public void Resume_while_locked_stays_away()
    {
        var tracker = StartedTracker();
        tracker.Lock(At(12), lastInput: At(12));

        Assert.Null(tracker.Suspend(At(12, 1), lastInput: At(12, 1)));
        Assert.Null(tracker.Resume(At(13)));
        Assert.Equal(new StateChange(At(13, 1), ActivityState.Active, "unlock"), tracker.Unlock(At(13, 1)));
    }

    [Fact]
    public void Idle_check_while_locked_does_nothing()
    {
        var tracker = StartedTracker();
        tracker.Lock(At(9), lastInput: At(9));

        Assert.Null(tracker.IdleCheck(At(9, 30), lastInput: At(9)));
        Assert.Equal(ActivityState.Away, tracker.State);
    }

    [Fact]
    public void Clock_jump_while_active_breaks_the_interval_at_the_expected_time()
    {
        var tracker = StartedTracker();
        var jumpedTo = At(10).AddDays(1);

        Assert.Equal(
            [new StateChange(At(10), ActivityState.Away, "clock"), new StateChange(jumpedTo, ActivityState.Active, "clock")],
            tracker.ClockChanged(expectedNow: At(10), now: jumpedTo));
        Assert.Equal(ActivityState.Active, tracker.State);
    }

    [Fact]
    public void Small_clock_correction_is_ignored()
        => Assert.Empty(StartedTracker().ClockChanged(expectedNow: At(10), now: At(10, 1)));

    [Fact]
    public void After_clock_set_back_changes_use_the_new_time()
    {
        var tracker = StartedTracker();
        tracker.Lock(At(10).AddDays(1), lastInput: At(10).AddDays(1));
        tracker.ClockChanged(expectedNow: At(10).AddDays(1), now: At(10));

        Assert.Equal(new StateChange(At(10, 5), ActivityState.Active, "unlock"), tracker.Unlock(At(10, 5)));
    }

    [Fact]
    public void Pause_goes_away_and_unpause_goes_active()
    {
        var tracker = StartedTracker();

        Assert.Equal(new StateChange(At(18), ActivityState.Away, "pause"), tracker.Pause(At(18)));
        Assert.True(tracker.IsPaused);
        Assert.Equal(new StateChange(At(19), ActivityState.Active, "unpause"), tracker.Unpause(At(19)));
        Assert.False(tracker.IsPaused);
    }

    [Fact]
    public void Unlock_and_input_while_paused_stay_away()
    {
        var tracker = StartedTracker();
        tracker.Pause(At(18));
        tracker.Lock(At(18, 5), lastInput: At(18, 5));

        Assert.Null(tracker.Unlock(At(18, 30)));
        Assert.Null(tracker.IdleCheck(At(18, 31), lastInput: At(18, 31)));
        Assert.Equal(ActivityState.Away, tracker.State);
    }

    [Fact]
    public void Pause_while_locked_records_nothing_but_still_holds_after_unlock()
    {
        var tracker = StartedTracker();
        tracker.Lock(At(18), lastInput: At(18));

        Assert.Null(tracker.Pause(At(18, 1)));
        Assert.Null(tracker.Unlock(At(18, 2)));
        Assert.Equal(new StateChange(At(18, 3), ActivityState.Active, "unpause"), tracker.Unpause(At(18, 3)));
    }

    [Fact]
    public void Unpause_while_idle_stays_away()
    {
        var tracker = StartedTracker();
        tracker.Pause(At(22));
        tracker.IdleCheck(At(23), lastInput: At(22, 10));

        Assert.Null(tracker.Unpause(At(23)));
        Assert.Equal(ActivityState.Away, tracker.State);
    }

    [Fact]
    public void Exit_goes_away_and_ends_tracking()
    {
        var tracker = StartedTracker();

        Assert.Equal(new StateChange(At(17), ActivityState.Away, "exit"), tracker.Exit(At(17)));
        Assert.Null(tracker.Start(At(17, 1)));
        Assert.Null(tracker.Lock(At(17, 2), lastInput: At(17, 2)));
        Assert.Null(tracker.Unlock(At(17, 3)));
        Assert.Null(tracker.Suspend(At(17, 4), lastInput: At(17, 4)));
        Assert.Null(tracker.Resume(At(17, 5)));
        Assert.Null(tracker.IdleCheck(At(17, 30), lastInput: At(17, 29)));
        Assert.Null(tracker.Exit(At(17, 31)));
    }
}
