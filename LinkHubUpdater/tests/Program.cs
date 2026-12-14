using System.Security.Cryptography;
using LinkHubUpdater;

int checks = 0;
void Check(bool ok, string name)
{
    if (!ok) throw new Exception(name);
    Console.WriteLine($"PASS {++checks} {name}");
}
async Task Reject<T>(Func<Task> action, string name) where T : Exception
{
    try { await action(); }
    catch (T) { Check(true, name); return; }
    throw new Exception("Did not reject " + name);
}
Exception? failure = null;
var thread = new Thread(() =>
{
    try
    {
        foreach (var locale in new[] { "zh-CN", "en-US" })
        {
            System.Globalization.CultureInfo.CurrentUICulture = new(locale);
            var zh = locale == "zh-CN";
            // Only the isolated preview may show a form with startup detached.
            using var main = new UpdaterForm();
            using var guide = new SetupGuide();
            using var connection = new ConnectionDialog();
            Check(guide.Text == (zh ? "开启无线调试" : "Wireless debugging"), locale + " embedded guide");
            Check(connection.Text == (zh ? "手动连接" : "Manual connection"), locale + " manual connection dialog");
            var layout = main.Controls.OfType<TableLayoutPanel>().Single();
            var buttons = layout.Controls.OfType<FlowLayoutPanel>().Single();
            Check(buttons.Controls.OfType<Button>().Any(b => b.Text == (zh ? "本地APK安装" : "Install local APK")),
                locale + " local APK button");
        }
        UpdaterForm.CheckLayout();
    }
    catch (Exception ex) { failure = ex; }
});
thread.SetApartmentState(ApartmentState.STA);
thread.Start();
thread.Join();
if (failure != null) throw failure;
var bytes = "fixture"u8.ToArray();
var path = Path.GetTempFileName();
try
{
    string CreateFixture(string package)
    {
        string apk = Path.Combine(Path.GetTempPath(), Path.GetRandomFileName());
        using var zip = System.IO.Compression.ZipFile.Open(apk, System.IO.Compression.ZipArchiveMode.Create);
        using var writer = new BinaryWriter(zip.CreateEntry("AndroidManifest.xml").Open());
        string[] strings = ["manifest", "package", package, "http://schemas.android.com/apk/res/android", "versionCode"];
        using var data = new MemoryStream();
        var offsets = new List<int>();
        foreach (var s in strings)
        {
            offsets.Add((int)data.Length);
            data.WriteByte((byte)s.Length);
            data.WriteByte((byte)s.Length);
            data.Write(System.Text.Encoding.UTF8.GetBytes(s));
            data.WriteByte(0);
        }
        while (data.Length%4 != 0) data.WriteByte(0);
        int start = 28 + strings.Length * 4;
        int pool = start + (int)data.Length;
        void Words(params int[] values) { foreach (var v in values) writer.Write(v); }
        Words(0x80003, 8 + pool + 76, 0x1c0001, pool, strings.Length, 0, 256, start, 0);
        Words(offsets.ToArray());
        writer.Write(data.ToArray());
        Words(0x100102, 76, 1, -1, -1, 0, 0x140014, 2, 0);
        Words(-1, 1, 2, 0x03000008, 2, 3, 4, -1, 0x10000008, 1234);
        return apk;
    }
    var valid = CreateFixture(UpdateFile.Package);
    var wrong = CreateFixture("invalid.package");
    try
    {
        var parsed = await UpdateFile.LoadLocalAsync(valid, default);
        Check(parsed.Version == 1234 && parsed.Sha256.Length == 64, "offline binary manifest and SHA256");
        await Reject<InvalidDataException>(()=> UpdateFile.LoadLocalAsync(wrong,default), "wrong package");
        await Reject<InvalidDataException>(()=> UpdateFile.LoadLocalAsync(path,default), "broken ZIP");
    }
    finally { File.Delete(valid); File.Delete(wrong); }
    File.WriteAllBytes(path, bytes);
    var file = new UpdateFile(path, 11, false, Convert.ToHexString(SHA256.HashData(bytes)));
    var device = new Device("192.0.2.1:1111", "LinkHub", 10, "S");
    string mode = "ok";
    var calls = new List<string>();
    var sink = new MemoryStream();
    var adb = new Adb(async (args, ct, seconds, input) =>
    {
        var cmd = string.Join(' ', args);
        calls.Add(cmd);
        if (cmd.EndsWith("pm list packages --user 0 com.termux"))
        {
            if (mode == "queryError") throw new IOException("query error");
            if (mode == "plugin" || (mode != "remains" && calls.Any(x => x.EndsWith("uninstall --user 0 com.termux"))))
                return "package:com.termux.api";
            return "package:com.termux";
        }
        if (cmd.Contains("pm list users")) return mode switch
        {
            "multi" => "Users:\n UserInfo{0:Owner:13} running\n UserInfo{10:Guest:4}",
            "badusers" => "",
            _ => "Users:\n UserInfo{0:Owner:13} running"
        };
        if (cmd.Contains("list packages -3")) return mode == "system" ? "" : "package:" + UpdateFile.Package;
        if (cmd.Contains("sha256sum")) return (mode == "digest" ? "bad" : file.Sha256.ToLowerInvariant()) + "  " + args[^1];
        if (cmd.Contains("pm uninstall")) return mode == "uninstall" ? "Failure" : "Success";
        if (cmd.Contains("list packages"))
        {
            int code = mode == "equal" ? 11 : mode == "higher" ? 12 :
                mode != "stale" && calls.Any(x => x.Contains("install-commit")) ? 11 : 10;
            return $"package:{UpdateFile.Package}{(mode == "other" ? ".other" : "")} versionCode:{code}";
        }
        if (cmd.Contains("ro.product.model")) return mode == "changed" ? "Other" : "LinkHub";
        if (cmd.Contains("ro.serialno")) return mode == "serial" ? "S2" : "S";
        if (cmd.Contains("install-create")) return "Success: created install session [42]";
        if (cmd.Contains(" push "))
        {
            sink.SetLength(0);
            sink.Position = 0;
            await using var source = File.OpenRead(args[3]);
            await source.CopyToAsync(sink, ct);
            return "1 file pushed";
        }
        if (cmd.Contains("install-write"))
        {
            if (mode == "write") throw new IOException("write interrupted");
            return $"Success: streamed {sink.Length} bytes";
        }
        if (cmd.Contains("install-commit")) return mode == "commit" ? "Failure" : "Success";
        if (cmd.Contains("resolve-activity")) return mode == "missing" ? "" : UpdateFile.Package + "/.Main";
        if (cmd.Contains("am start")) return "Status: ok";
        return "";
    });
    Task<string?> Install() => adb.UpgradeAsync(device, file, true, new Progress<int>(), new Progress<string>(), default);
    Check(await Install() == null && calls.Any(x=>x.Contains("tcpip 5555")), "installation, launch, verification and port");
    Check(bytes.SequenceEqual(sink.ToArray()), "byte-exact transfer");
    foreach (string scenario in new[] {"equal","higher","changed","serial","other","stale","write","commit"})
    {
        mode = scenario;
        calls.Clear();
        await Reject<IOException>(Install, scenario);
        if (mode is "commit" or "write")
            Check(calls.Last().Contains("install-abandon 42"), "abandon " + mode);
        else if (mode != "stale")
            Check(!calls.Any(x=>x.Contains("install-create")), "blocked before installation " + mode);
    }
    Check(!calls.Any(x => x.Contains("pm uninstall")), "default mode does not remove apps");
    Task<string?> Clean() => adb.UpgradeAsync(device, file, false, new Progress<int>(), new Progress<string>(), default,
        target =>
        {
            Check(target == device && calls.Any(x => x.Contains("install-write")), "confirm after staging");
            if (mode == "swap") mode = "serial";
            return mode != "cancel";
        });
    foreach (string scenario in new[] { "system", "multi", "badusers", "digest", "write", "swap", "cancel", "uninstall", "commit", "ok" })
    {
        mode = scenario;
        calls.Clear();
        if (scenario == "cancel") await Reject<OperationCanceledException>(Clean, scenario);
        else if (scenario == "ok") Check(await Clean() == null, "clean install succeeds");
        else await Reject<IOException>(Clean, "clean " + scenario);
        int remove = calls.FindIndex(x => x.Contains("pm uninstall --user 0 " + UpdateFile.Package));
        int commit = calls.FindIndex(x => x.Contains("install-commit"));
        Check((remove >= 0) == (scenario is "uninstall" or "commit" or "ok"), "uninstall guard " + scenario);
        Check((commit >= 0) == (scenario is "commit" or "ok") && (commit < 0 || commit > remove), "commit guard " + scenario);
        if (scenario != "ok" && calls.Any(x => x.Contains("install-create")))
            Check(calls.Any(x => x.Contains("install-abandon")), "discard session " + scenario);
    }
    const string uninstallTermux = "pm uninstall --user 0 com.termux";
    foreach (var scenario in new[] { "ok", "keep", "plugin", "queryError", "commit", "stale", "uninstall", "remains" })
    {
        mode = scenario;
        calls.Clear();
        var detected = await adb.IdentifyAsync(device.Endpoint, default);
        Check(detected.HasTermux == (mode is not ("plugin" or "queryError")), "exact Termux lookup " + mode);
        Task<string?> Update() => adb.UpgradeAsync(detected, file, false, new Progress<int>(), new Progress<string>(),
            default, removeTermux: mode != "keep");
        if (mode is "commit" or "stale") await Reject<IOException>(Update, "Termux update " + mode);
        else Check(((await Update()) != null) == (mode is "uninstall" or "remains"), "Termux warning " + mode);
        var removal = calls.FindIndex(x => x.EndsWith(uninstallTermux));
        Check((removal >= 0) == (mode is "ok" or "uninstall" or "remains"), "Termux guard " + mode);
        if (removal >= 0)
        {
            int commitIndex = calls.FindIndex(x => x.Contains("install-commit"));
            Check(commitIndex >= 0 && calls.FindIndex(commitIndex, x => x.Contains("--show-versioncode")) is var v &&
                v > commitIndex && v < removal, "verify before Termux removal");
        }
    }
    var pairing = new Adb(async (args, ct, seconds, input) =>
    {
        using var output = new MemoryStream();
        await input!(output, ct);
        Check(args.Length == 2 && args[0] == "pair" &&
              System.Text.Encoding.ASCII.GetString(output.ToArray()) == "012345\n", "pair code via stdin only");
        return "Successfully paired";
    });
    await pairing.PairAsync(device.Endpoint, "012345", default);
    await Reject<ArgumentException>(() => pairing.PairAsync(device.Endpoint, "12", default), "invalid pair code");
    mode = "missing";
    calls.Clear();
    Check(await Install() != null, "missing launcher warns");
    File.WriteAllText(path, "modified");
    calls.Clear();
    await Reject<InvalidDataException>(Install, "changed APK");
    Check(calls.Count == 0, "no ADB after hash failure");
    await Reject<IOException>(()=> Transfer.CopyAsync(new MemoryStream(bytes), Stream.Null, 10,
        new Progress<Transfer>(), default), "truncated download");
    for (int i=0;i<1600;i++) Diagnostics.Record("test","a\nb");
    Check(Diagnostics.Snapshot() is {Length:1500} logs && !logs[0].Contains('\n'), "bounded single-line diagnostics");
}
finally { File.Delete(path); }
