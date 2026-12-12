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
var bytes = "fixture"u8.ToArray();
var path = Path.GetTempFileName();
try
{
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
        if (cmd.Contains("list packages"))
        {
            int code = mode == "equal" ? 11 : mode == "higher" ? 12 :
                mode != "stale" && calls.Any(x => x.Contains("install-commit")) ? 11 : 10;
            return $"package:{UpdateFile.Package}{(mode == "other" ? ".other" : "")} versionCode:{code}";
        }
        if (cmd.Contains("ro.product.model")) return mode == "changed" ? "Other" : "LinkHub";
        if (cmd.Contains("ro.serialno")) return "S";
        if (cmd.Contains("install-create")) return "Success: created install session [42]";
        if (cmd.Contains("install-write"))
        {
            if (mode == "write") throw new IOException("write interrupted");
            await input!(sink, ct);
            return "Success";
        }
        if (cmd.Contains("install-commit")) return mode == "commit" ? "Failure" : "Success";
        if (cmd.Contains("resolve-activity")) return mode == "missing" ? "" : UpdateFile.Package + "/.Main";
        if (cmd.Contains("am start")) return "Status: ok";
        return "";
    });
    Task<string?> Install() => adb.UpgradeAsync(device, file, true, new Progress<int>(), new Progress<string>(), default);
    Check(await Install() == null && calls.Any(x=>x.Contains("tcpip 5555")), "installation, launch, verification and port");
    Check(bytes.SequenceEqual(sink.ToArray()), "byte-exact transfer");
    foreach (string scenario in new[] {"equal","higher","changed","other","stale","write","commit"})
    {
        mode = scenario;
        calls.Clear();
        await Reject<IOException>(Install, scenario);
        if (mode is "commit" or "write")
            Check(calls.Last().Contains("install-abandon 42"), "abandon " + mode);
        else if (mode != "stale")
            Check(!calls.Any(x=>x.Contains("install-create")), "blocked before installation " + mode);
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
