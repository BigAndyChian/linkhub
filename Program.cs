namespace LinkHubUpdater;

internal static class Program
{
    [STAThread]
    private static void Main()
    {
        UiText.Initialize();
        ApplicationConfiguration.Initialize();
        var location = System.Text.Encoding.UTF8.GetBytes(AppContext.BaseDirectory.ToUpperInvariant());
        string name = "LinkHubUpdater-" + Convert.ToHexString(System.Security.Cryptography.SHA256.HashData(location));
        using var instance = new Mutex(false, name);
        try
        {
            if (!instance.WaitOne(0))
            {
                MessageBox.Show(L("这个目录中的 LinkHub Updater 已在运行。", "LinkHub Updater is already running in this folder."), "LinkHub Updater");
                return;
            }
        }
        catch (AbandonedMutexException) { }
        try { Application.Run(new UpdaterForm()); }
        finally { instance.ReleaseMutex(); }
    }
}
