namespace WorkTime.Core;

public static class IdleTime
{
    /// <summary>Time between two 32-bit millisecond tick counts. Unsigned subtraction keeps it correct across the ~49.7-day wrap.</summary>
    public static TimeSpan Elapsed(uint nowTicks, uint lastInputTicks)
        => TimeSpan.FromMilliseconds(unchecked(nowTicks - lastInputTicks));
}
