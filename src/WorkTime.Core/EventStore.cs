using System.Globalization;
using System.Text;

namespace WorkTime.Core;

/// <summary>
/// The append-only event log and the heartbeat file. Files are opened per operation and shared
/// for reading and writing, so the summary can read while the tracker appends.
/// </summary>
public sealed class EventStore(string directory)
{
    private static readonly UTF8Encoding Utf8NoBom = new(encoderShouldEmitUTF8Identifier: false);

    public static string DefaultDirectory { get; } =
        Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "WorkTime");

    private string LogPath => Path.Combine(directory, "events.log");
    private string HeartbeatPath => Path.Combine(directory, "heartbeat");

    public void Append(StateChange change)
    {
        Directory.CreateDirectory(directory);

        using var stream = new FileStream(LogPath, FileMode.OpenOrCreate, FileAccess.ReadWrite, FileShare.ReadWrite);
        var prefix = EndsWithIncompleteLine(stream) ? "\n" : "";

        stream.Seek(0, SeekOrigin.End);
        stream.Write(Utf8NoBom.GetBytes($"{prefix}{LogLine.Format(change)}\n"));
        stream.Flush(flushToDisk: true);
    }

    public IReadOnlyList<StateChange> ReadAll()
    {
        if (!File.Exists(LogPath))
            return [];

        using var stream = new FileStream(LogPath, FileMode.Open, FileAccess.Read, FileShare.ReadWrite);
        using var reader = new StreamReader(stream, Utf8NoBom);

        var changes = new List<StateChange>();
        while (reader.ReadLine() is { } line)
        {
            if (LogLine.TryParse(line, out var change))
                changes.Add(change);
        }
        return changes;
    }

    public void WriteHeartbeat(DateTimeOffset at)
    {
        Directory.CreateDirectory(directory);
        File.WriteAllText(HeartbeatPath, at.ToString("o", CultureInfo.InvariantCulture), Utf8NoBom);
    }

    /// <summary>
    /// If the log ends active, the previous run did not exit cleanly: closes it with "away crash" at the
    /// last heartbeat, or at the last change when the heartbeat is missing, unreadable or older.
    /// </summary>
    public StateChange? RecoverAfterCrash()
    {
        if (ReadAll() is not [.., { State: ActivityState.Active } last])
            return null;

        var at = ReadHeartbeat() is { } heartbeat && heartbeat >= last.At ? heartbeat : last.At;
        var crash = new StateChange(at, ActivityState.Away, "crash");
        Append(crash);
        return crash;
    }

    private DateTimeOffset? ReadHeartbeat()
    {
        if (!File.Exists(HeartbeatPath))
            return null;

        return DateTimeOffset.TryParseExact(File.ReadAllText(HeartbeatPath).Trim(), "o",
            CultureInfo.InvariantCulture, DateTimeStyles.None, out var at) ? at : null;
    }

    private static bool EndsWithIncompleteLine(FileStream stream)
    {
        if (stream.Length == 0)
            return false;

        stream.Seek(-1, SeekOrigin.End);
        return stream.ReadByte() != '\n';
    }
}
