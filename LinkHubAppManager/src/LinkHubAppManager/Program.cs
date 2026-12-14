using System.Text.Json;

namespace LinkHubAppManager;

internal static class Program
{
    [STAThread]
    private static void Main(string[] args)
    {
        L10n.Initialize("system");
        if (args.Length > 0 && args[0] == "--diagnose")
        {
            Environment.ExitCode = DiagnoseAsync(args).GetAwaiter().GetResult();
            return;
        }
        var settings = UserSettings.Load(MetadataStore.FindDataDirectory());
        L10n.Select(settings.Language);
        ApplicationConfiguration.Initialize();
        Application.ThreadException += (_, e) => MessageBox.Show(L10n.T("程序发生错误：") + e.Exception.Message, "LinkHub App Manager", MessageBoxButtons.OK, MessageBoxIcon.Error);
        Application.Run(new MainForm(settings));
    }
    // Developer/support read-only command. Never installs or uninstalls packages.
    private static async Task<int> DiagnoseAsync(string[] args)
    {
        string output = args.Length > 1 ? Path.GetFullPath(args[1]) : Path.Combine(AppContext.BaseDirectory, "diagnostics.json");
        var adb = new AdbClient();
        var errors = new List<string>();
        try
        {
            using var cts = new CancellationTokenSource(TimeSpan.FromMinutes(8));
            var ct = cts.Token;
            string version = await adb.TextAsync(["version"], ct);
            var devices = await adb.DevicesAsync(ct);
            var online = devices.Where(d => d.State == "device").ToList();
            string? target = args.Length > 2 ? args[2] : online.Count == 1 ? online[0].Serial : null;
            if (target is null)
            {
                await File.WriteAllTextAsync(output, JsonSerializer.Serialize(new { Version = version, Devices = devices, Message = L10n.T("未选择唯一在线设备。可在输出路径后传入 serial。") }, new JsonSerializerOptions { WriteIndented = true }));
                return online.Count == 0 ? 0 : 2;
            }
            var apps = await adb.AppsAsync(target, ct);
            var locale = await adb.ShellAsync(target, "getprop persist.sys.locale", ct);
            var metadata = new MetadataStore(Path.Combine(Path.GetDirectoryName(output)!, "diagnostic-cache"));
            var reader = new ApkLabelReader(adb);
            using var gate = new SemaphoreSlim(2);
            await Task.WhenAll(apps.Select(async app =>
            {
                await gate.WaitAsync(ct);
                try
                {
                    metadata.Apply(app);
                    var file = app.Files.FirstOrDefault(f => f.Path.EndsWith("/base.apk")) ?? app.Files.FirstOrDefault();
                    if (file is null) return;
                    string? label = await reader.ReadAsync(target, file, locale, ct);
                    if (!string.IsNullOrWhiteSpace(label)) { app.Name = label; app.NameSource = "APK 标签"; }
                }
                catch (OperationCanceledException) { throw; }
                catch (Exception ex) { lock (errors) errors.Add(app.Package + ": " + ex.Message); }
                finally { gate.Release(); }
            }));
            await File.WriteAllTextAsync(output, JsonSerializer.Serialize(new { Version = version, Devices = devices, Selected = target, Count = apps.Count, ActualLabels = apps.Count(a => a.NameSourceKey == "APK 标签"), MissingSizes = apps.Count(a => a.Bytes is null), Errors = errors, Apps = apps }, new JsonSerializerOptions { WriteIndented = true }));
            return apps.Count(a => a.Bytes is null) == 0 ? 0 : 3;
        }
        catch (Exception ex)
        {
            await File.WriteAllTextAsync(output, JsonSerializer.Serialize(new { Error = ex.ToString(), Errors = errors }, new JsonSerializerOptions { WriteIndented = true }));
            return 1;
        }
    }
}
