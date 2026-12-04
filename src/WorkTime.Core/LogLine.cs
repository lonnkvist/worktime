using System.Diagnostics.CodeAnalysis;
using System.Globalization;

namespace WorkTime.Core;

/// <summary>One line of the event log: "&lt;ISO 8601 timestamp&gt; &lt;active|away&gt; &lt;reason&gt;".</summary>
public static class LogLine
{
    private const string TimestampFormat = "o";

    public static string Format(StateChange change)
        => $"{change.At.ToString(TimestampFormat, CultureInfo.InvariantCulture)} {FormatState(change.State)} {change.Reason}";

    public static bool TryParse(string line, [NotNullWhen(true)] out StateChange? change)
    {
        change = null;

        var parts = line.Split(' ');
        if (parts is not [var timestamp, var state, var reason] || reason.Length == 0)
            return false;

        if (!DateTimeOffset.TryParseExact(timestamp, TimestampFormat, CultureInfo.InvariantCulture, DateTimeStyles.None, out var at))
            return false;

        if (!TryParseState(state, out var activityState))
            return false;

        change = new StateChange(at, activityState, reason);
        return true;
    }

    private static string FormatState(ActivityState state) => state switch
    {
        ActivityState.Active => "active",
        ActivityState.Away => "away",
        _ => throw new ArgumentOutOfRangeException(nameof(state), state, null),
    };

    private static bool TryParseState(string text, out ActivityState state)
    {
        (var known, state) = text switch
        {
            "active" => (true, ActivityState.Active),
            "away" => (true, ActivityState.Away),
            _ => (false, default),
        };
        return known;
    }
}
