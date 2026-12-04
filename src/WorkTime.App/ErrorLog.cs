using WorkTime.Core;

namespace WorkTime.App;

/// <summary>
/// Records unexpected errors to errors.log next to the event log, instead of showing a dialog every 30 s.
/// Capped at about 1 MB: when full it is renamed to errors.old.log, replacing the previous one.
/// </summary>
internal static class ErrorLog
{
    private const long MaxBytes = 1024 * 1024;

    private static readonly string LogPath = Path.Combine(EventStore.DefaultDirectory, "errors.log");
    private static readonly string OldLogPath = Path.Combine(EventStore.DefaultDirectory, "errors.old.log");

    public static void Write(Exception exception)
    {
        try
        {
            Directory.CreateDirectory(EventStore.DefaultDirectory);

            if (File.Exists(LogPath) && new FileInfo(LogPath).Length >= MaxBytes)
                File.Move(LogPath, OldLogPath, overwrite: true);

            File.AppendAllText(LogPath, $"{DateTimeOffset.Now:o} {exception}{Environment.NewLine}");
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException)
        {
            // Nowhere left to report it; tracking carries on.
        }
    }
}
