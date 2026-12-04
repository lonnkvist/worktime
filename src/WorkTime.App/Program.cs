namespace WorkTime.App;

internal static class Program
{
    [STAThread]
    private static void Main()
    {
        using var singleInstance = new Mutex(initiallyOwned: true, @"Local\WorkTime.SingleInstance", out var isFirstInstance);
        if (!isFirstInstance)
            return;

        Application.SetUnhandledExceptionMode(UnhandledExceptionMode.CatchException);
        Application.ThreadException += (_, e) => ErrorLog.Write(e.Exception);
        ApplicationConfiguration.Initialize();

        TrayContext tray;
        try
        {
            tray = new TrayContext();
        }
        catch (Exception e)
        {
            // Startup is the one place a failure means nothing gets tracked at all: say so instead of exiting silently.
            ErrorLog.Write(e);
            MessageBox.Show($"WorkTime could not start, so no time is being tracked.\n\n{e.Message}",
                "WorkTime", MessageBoxButtons.OK, MessageBoxIcon.Error);
            return;
        }

        Application.Run(tray);
    }
}
