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
        Application.Run(new TrayContext());
    }
}
