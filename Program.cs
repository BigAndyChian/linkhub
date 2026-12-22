namespace LinkHubUpdater;

internal static class Program
{
    [STAThread]
    private static void Main()
    {
        UiText.Initialize();
        ApplicationConfiguration.Initialize();
        Application.SetUnhandledExceptionMode(UnhandledExceptionMode.CatchException);
        Application.ThreadException += (_, e) => ReportUnexpected(e.Exception);
        AppDomain.CurrentDomain.UnhandledException += (_, e) =>
            Diagnostics.Record("Fatal", (e.ExceptionObject as Exception)?.ToString() ?? e.ExceptionObject?.ToString());
        TaskScheduler.UnobservedTaskException += (_, e) =>
        {
            Diagnostics.Record("Task", e.Exception.ToString());
            e.SetObserved();
        };

        var location = System.Text.Encoding.UTF8.GetBytes(AppContext.BaseDirectory.ToUpperInvariant());
        string name = "LinkHubUpdater-" + Convert.ToHexString(System.Security.Cryptography.SHA256.HashData(location));
        using var instance = new Mutex(false, name);
        try
        {
            if (!instance.WaitOne(0))
            {
                UiDialog.Show(null, "LinkHub Updater", L("这个目录中的 LinkHub Updater 已在运行。", "LinkHub Updater is already running in this folder."), DialogTone.Warning);
                return;
            }
        }
        catch (AbandonedMutexException) { }
        try { Application.Run(new UpdaterForm()); }
        catch (Exception ex) { ReportUnexpected(ex); }
        finally { instance.ReleaseMutex(); }
    }

    private static void ReportUnexpected(Exception exception)
    {
        Diagnostics.Record("Error", exception.ToString());
        try
        {
            UiDialog.Show(null, "LinkHub Updater",
                L("发生意外错误，详细信息已写入 log/LinkHubUpdater.log。", "An unexpected error occurred. Details were written to log/LinkHubUpdater.log."),
                DialogTone.Danger);
        }
        catch { }
    }
}
