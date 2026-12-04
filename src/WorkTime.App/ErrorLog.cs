using WorkTime.Core;

namespace WorkTime.App;

/// <summary>Records unexpected errors to errors.log next to the event log, instead of showing a dialog every 30 s.</summary>
internal static class ErrorLog
{
    private static readonly string Path = System.IO.Path.Combine(EventStore.DefaultDirectory, "errors.log");

    public static void Write(Exception exception)
    {
        try
        {
            Directory.CreateDirectory(EventStore.DefaultDirectory);
            File.AppendAllText(Path, $"{DateTimeOffset.Now:o} {exception}{Environment.NewLine}");
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException)
        {
            // Nowhere left to report it; tracking carries on.
        }
    }
}
