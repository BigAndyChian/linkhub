using System.Buffers.Binary;
using System.Net;
using System.Net.Sockets;
using System.Security.Cryptography;
using System.Security.Cryptography.X509Certificates;
using System.Text;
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
static bool FindButton(Control root, string text) =>
    root.Controls.Cast<Control>().Any(child => (child is Button button && button.Text == text) || FindButton(child, text));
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
            Check(FindButton(main, zh ? "本地APK安装" : "Install local APK"),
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
Check(UiFont.Latin(10f).Name == "Figtree", "Figtree latin font loaded");
Check(UiFont.ForText("中文", 10f).Name != "Figtree", "CJK font resolved");
Check(UiFont.NeedsFallback("升级 22001") && !UiFont.NeedsFallback("Upgrade 22001"), "mixed script detection");
using var testRsa = RSA.Create(2048);
var certificateRequest = new CertificateRequest("CN=LinkHub Test", testRsa, HashAlgorithmName.SHA256, RSASignaturePadding.Pkcs1);
using var testCertificate = certificateRequest.CreateSelfSigned(DateTimeOffset.UtcNow.AddDays(-1), DateTimeOffset.UtcNow.AddDays(30));
string testFingerprint = Convert.ToHexString(SHA256.HashData(testCertificate.Export(X509ContentType.Cert)));
var originalTrusted = ApkSignature.TrustedCertificateSha256;
ApkSignature.TrustedCertificateSha256 = [testFingerprint];
byte[] bytes;
var path = Path.GetTempFileName();
try
{
    string CreateFixture(string package, int paddingBytes = 0)
    {
        string apk = Path.Combine(Path.GetTempPath(), Path.GetRandomFileName());
        using var zip = System.IO.Compression.ZipFile.Open(apk, System.IO.Compression.ZipArchiveMode.Create);
        {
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
        }
        if (paddingBytes > 0)
        {
            using var pad = zip.CreateEntry("pad.bin", System.IO.Compression.CompressionLevel.NoCompression).Open();
            byte[] block = new byte[1024 * 1024];
            for (int written = 0; written < paddingBytes; written += block.Length)
                pad.Write(block, 0, Math.Min(block.Length, paddingBytes - written));
        }
        return apk;
    }
    void SignFixture(string fixture) => SignApkV2(fixture, testRsa, testCertificate);
    var valid = CreateFixture(UpdateFile.Package);
    SignFixture(valid);
    var wrong = CreateFixture("invalid.package");
    var unsigned = CreateFixture(UpdateFile.Package);
    var tampered = CreateFixture(UpdateFile.Package);
    SignFixture(tampered);
    var untrusted = CreateFixture(UpdateFile.Package);
    SignFixture(untrusted);
    try
    {
        var parsed = await UpdateFile.LoadLocalAsync(valid, default);
        Check(parsed.Version == 1234 && parsed.Sha256.Length == 64, "offline binary manifest and SHA256");
        await Reject<InvalidDataException>(()=> UpdateFile.LoadLocalAsync(wrong,default), "wrong package");
        await Reject<InvalidDataException>(()=> UpdateFile.LoadLocalAsync(path,default), "broken ZIP");
        await Reject<InvalidDataException>(()=> UpdateFile.LoadLocalAsync(unsigned,default), "unsigned APK");
        var tamperedBytes = File.ReadAllBytes(tampered);
        tamperedBytes[tamperedBytes.Length / 2] ^= 0x01;
        File.WriteAllBytes(tampered, tamperedBytes);
        await Reject<InvalidDataException>(()=> UpdateFile.LoadLocalAsync(tampered,default), "tampered APK");
        ApkSignature.TrustedCertificateSha256 = [new string('0', 64)];
        await Reject<InvalidDataException>(()=> UpdateFile.LoadLocalAsync(untrusted,default), "untrusted certificate");
        ApkSignature.TrustedCertificateSha256 = [testFingerprint];
        Check(await ApkSignature.VerifyAsync(valid, [testFingerprint], default) == testFingerprint, "pinned fingerprint");
    }
    finally
    {
        ApkSignature.TrustedCertificateSha256 = [testFingerprint];
        File.Delete(valid); File.Delete(wrong); File.Delete(unsigned); File.Delete(tampered); File.Delete(untrusted);
    }
    var adbApk = CreateFixture(UpdateFile.Package);
    SignFixture(adbApk);
    bytes = File.ReadAllBytes(adbApk);
    File.Delete(adbApk);
    File.WriteAllBytes(path, bytes);
    var file = new UpdateFile(path, 11, false, Convert.ToHexString(SHA256.HashData(bytes)));
    var device = new Device("192.0.2.1:1111", "LinkHub", 10, "S");
    string mode = "ok";
    var calls = new List<string>();
    var sink = new MemoryStream();
    int installWriteSeconds = 0, shaSeconds = 0, commitSeconds = 0;
    var adb = new Adb(async (args, ct, seconds, input) =>
    {
        var cmd = string.Join(' ', args);
        calls.Add(cmd);
        if (cmd.Contains("install-write")) installWriteSeconds = Math.Max(installWriteSeconds, seconds);
        if (cmd.Contains("sha256sum")) shaSeconds = Math.Max(shaSeconds, seconds);
        if (cmd.Contains("install-commit")) commitSeconds = Math.Max(commitSeconds, seconds);
        if (cmd.EndsWith("pm list packages --user 0 com.termux"))
        {
            if (mode == "queryError") throw new IOException("query error");
            if (mode == "uninstall") return "package:com.termux";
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
        if (cmd.Contains("pm uninstall"))
        {
            if (mode == "timeoutRemoved") throw new IOException("ADB timed out. Check the device connection.");
            return mode == "uninstall" ? "Failure" : "Success";
        }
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
    foreach (string scenario in new[] {"equal","higher","changed","serial","other","stale","write","commit","digest"})
    {
        mode = scenario;
        calls.Clear();
        await Reject<IOException>(Install, scenario);
        if (mode is "commit" or "write")
            Check(calls.Last().Contains("install-abandon 42"), "abandon " + mode);
        else if (mode == "digest")
        {
            Check(calls.Any(x => x.Contains("install-abandon 42")), "abandon digest");
            Check(!calls.Any(x => x.Contains("install-write")), "device digest blocks install-write");
        }
        else if (mode != "stale")
            Check(!calls.Any(x=>x.Contains("install-create")), "blocked before installation " + mode);
    }
    Check(installWriteSeconds >= 600 && shaSeconds >= 300 && commitSeconds >= 300,
        "long device operations use extended timeouts");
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
    foreach (var scenario in new[] { "ok", "keep", "plugin", "queryError", "commit", "stale", "uninstall", "remains", "timeoutRemoved" })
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
        Check((removal >= 0) == (mode is "ok" or "uninstall" or "remains" or "timeoutRemoved"), "Termux guard " + mode);
        if (mode == "timeoutRemoved")
            Check(calls.Any(x => x.EndsWith("pm list packages --user 0 com.termux")), "Termux readback after timeout");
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

    // Discovery parsing with a mock ADB server (LAN scan disabled).
    string discoveryMode = "basic";
    var discoveryCalls = new List<string>();
    var discoveryAdb = new Adb(async (args, ct, seconds, input) =>
    {
        string cmd = string.Join(' ', args);
        discoveryCalls.Add(cmd);
        if (args.Length == 1 && args[0] == "devices")
            return "List of devices attached\n192.0.2.5:5555\tdevice\n192.0.2.5:37002\tdevice\nemulator-5554\tdevice\nnot-an-endpoint\tdevice\n[2001:db8::1]:5555\tdevice\n192.0.2.9:1234\toffline\n";
        if (args.Length == 2 && args[0] == "mdns" && args[1] == "services")
        {
            if (discoveryMode == "mdnsFail") throw new IOException("mdns unavailable");
            return "List of discovered mdns services\nadb-abc\t_adb-tls-connect._tcp\t192.0.2.6:37001\ndevice\t_adb._tcp\t192.0.2.7:5555\n";
        }
        if (args.Length == 2 && args[0] == "connect")
        {
            string ep = args[1];
            if (ep == "192.0.2.5:5555" || ep == "192.0.2.5:37002") return "connected to " + ep;
            if (discoveryMode == "ipv6" && ep == "[2001:db8::1]:5555") return "connected to " + ep;
            return "failed to connect to " + ep;
        }
        if (args.Length >= 3 && args[0] == "-s")
        {
            string ep = args[1];
            string shell = string.Join(' ', args.Skip(3));
            if (shell.StartsWith("pm list packages --user 0 --show-versioncode"))
                return $"package:{UpdateFile.Package} versionCode:{(ep is "192.0.2.5:37002" or "[2001:db8::1]:5555" ? 22002 : 21001)}";
            if (shell == "getprop ro.product.model") return ep == "[2001:db8::1]:5555" ? "M6" : "M5";
            if (shell == "getprop ro.serialno") return ep == "[2001:db8::1]:5555" ? "S6" : "S5";
            if (shell == "pm list packages --user 0 com.termux") return ep == "192.0.2.5:37002" ? "package:com.termux" : "";
        }
        return "";
    });
    var discovered = await discoveryAdb.DiscoverAsync(default, scanLan: false);
    Check(discovered.Count == 1 && discovered[0].Endpoint == "192.0.2.5:37002" && discovered[0].Model == "M5" &&
          discovered[0].Version == 22002 && discovered[0].Serial == "S5" && discovered[0].HasTermux,
          "discovery prefers non-5555 endpoint and detects Termux");
    Check(discoveryCalls.Any(x => x == "connect 192.0.2.5:5555"), "discovery queries both endpoints for deduplication");
    discoveryMode = "ipv6";
    discovered = await discoveryAdb.DiscoverAsync(default, scanLan: false);
    Check(discovered.Any(d => d.Endpoint == "[2001:db8::1]:5555" && d.Model == "M6" && d.Version == 22002 && !d.HasTermux),
          "discovery accepts bracketed IPv6 endpoint");
    discoveryMode = "mdnsFail";
    discovered = await discoveryAdb.DiscoverAsync(default, scanLan: false);
    Check(discovered.Count == 1 && discovered[0].Endpoint == "192.0.2.5:37002", "mdns failure falls back to adb devices");
    Check(Diagnostics.Snapshot().Any(x => x.Contains("[mDNS] mdns unavailable")), "mdns failure logged");

    // Download, cache reuse, rejection and multi-chunk resume against a local HTTP server.
    var originalSource = UpdateFile.Source;
    string cacheDir = Path.Combine(AppContext.BaseDirectory, "Cache");
    void ClearCache()
    {
        if (!Directory.Exists(cacheDir)) return;
        foreach (string entry in Directory.GetFiles(cacheDir)) File.Delete(entry);
    }
    try
    {
        ClearCache();
        var smallApk = CreateFixture(UpdateFile.Package);
        SignFixture(smallApk);
        byte[] smallBytes = File.ReadAllBytes(smallApk);
        File.Delete(smallApk);
        string smallSha = Convert.ToHexString(SHA256.HashData(smallBytes));
        const string etag = "\"v1\"";
        var rangeLog = new List<string>();
        await using (var server = new TestHttpServer(request =>
        {
            string? ifNoneMatch = request.Header("If-None-Match");
            string? range = request.Header("Range");
            rangeLog.Add($"{range}|{ifNoneMatch}");
            if (ifNoneMatch == etag)
                return new TestResponse(304, new Dictionary<string, string> { ["ETag"] = etag }, Array.Empty<byte>());
            if (range is not null && range.StartsWith("bytes="))
            {
                var (start, end) = ParseRange(range, smallBytes.Length);
                byte[] body = smallBytes.AsSpan((int)start, (int)(end - start + 1)).ToArray();
                return new TestResponse(206, new Dictionary<string, string>
                {
                    ["ETag"] = etag,
                    ["Content-Range"] = $"bytes {start}-{end}/{smallBytes.Length}"
                }, body);
            }
            return new TestResponse(200, new Dictionary<string, string> { ["ETag"] = etag }, smallBytes);
        }))
        {
            UpdateFile.Source = server.Url;
            var first = await UpdateFile.DownloadAsync(new Progress<Transfer>(), default);
            Check(first.Version == 1234 && first.Sha256 == smallSha && !first.Reused, "range download verifies signed APK");
            Check(File.ReadAllBytes(Path.Combine(cacheDir, "latest.apk")).AsSpan().SequenceEqual(smallBytes), "download cache bytes match");
            var second = await UpdateFile.DownloadAsync(new Progress<Transfer>(), default);
            Check(second.Reused && second.Sha256 == smallSha, "cached APK reused after 304");
            Check(rangeLog[^1] == $"bytes=0-0|{etag}", "cache revalidation sends If-None-Match and range probe");
        }

        ClearCache();
        await using (var server = new TestHttpServer(_ => new TestResponse(200, new Dictionary<string, string>(), smallBytes)))
        {
            UpdateFile.Source = server.Url;
            var full = await UpdateFile.DownloadAsync(new Progress<Transfer>(), default);
            Check(full.Version == 1234 && full.Sha256 == smallSha && !full.Reused && File.Exists(Path.Combine(cacheDir, "latest.apk")),
                "plain 200 download saves verified APK");
        }

        ClearCache();
        await using (var server = new TestHttpServer(_ => new TestResponse(404, new Dictionary<string, string>(), Array.Empty<byte>())))
        {
            UpdateFile.Source = server.Url;
            await Reject<IOException>(() => UpdateFile.DownloadAsync(new Progress<Transfer>(), default), "download 404");
        }

        ClearCache();
        var unsignedApkPath = CreateFixture(UpdateFile.Package);
        byte[] unsignedBytes = File.ReadAllBytes(unsignedApkPath);
        File.Delete(unsignedApkPath);
        await using (var server = new TestHttpServer(_ => new TestResponse(200, new Dictionary<string, string>(), unsignedBytes)))
        {
            UpdateFile.Source = server.Url;
            await Reject<InvalidDataException>(() => UpdateFile.DownloadAsync(new Progress<Transfer>(), default), "downloaded unsigned APK rejected");
            Check(!File.Exists(Path.Combine(cacheDir, "latest.apk")), "rejected APK not saved to cache");
        }

        ClearCache();
        var largeApk = CreateFixture(UpdateFile.Package, 8 * 1024 * 1024);
        SignFixture(largeApk);
        byte[] largeBytes = File.ReadAllBytes(largeApk);
        File.Delete(largeApk);
        string largeSha = Convert.ToHexString(SHA256.HashData(largeBytes));
        const string bigEtag = "\"big\"";
        bool secondRun = false;
        long? secondRunSegmentStart = null;
        long? resumedChunkStart = null;
        await using (var server = new TestHttpServer(request =>
        {
            string? range = request.Header("Range");
            if (range is not null && range.StartsWith("bytes="))
            {
                var (start, end) = ParseRange(range, largeBytes.Length);
                bool probe = start == 0 && end == 0;
                if (!probe)
                {
                    if (secondRun)
                    {
                        secondRunSegmentStart ??= start;
                        if (start >= 8L * 1024 * 1024) resumedChunkStart = start;
                    }
                    else if (start >= 8L * 1024 * 1024)
                    {
                        Thread.Sleep(3000);
                        return new TestResponse(404, new Dictionary<string, string>(), Array.Empty<byte>());
                    }
                }
                byte[] body = largeBytes.AsSpan((int)start, (int)(end - start + 1)).ToArray();
                return new TestResponse(206, new Dictionary<string, string>
                {
                    ["ETag"] = bigEtag,
                    ["Content-Range"] = $"bytes {start}-{end}/{largeBytes.Length}"
                }, body);
            }
            return new TestResponse(200, new Dictionary<string, string> { ["ETag"] = bigEtag }, largeBytes);
        }))
        {
            UpdateFile.Source = server.Url;
            await Reject<HttpRequestException>(() => UpdateFile.DownloadAsync(new Progress<Transfer>(), default), "first multi-chunk download fails");
            Check(File.Exists(Path.Combine(cacheDir, "latest.apk.part")) && File.Exists(Path.Combine(cacheDir, "latest.apk.part.state.json")),
                "partial download state retained");
            secondRun = true;
            var resumed = await UpdateFile.DownloadAsync(new Progress<Transfer>(), default);
            Check(resumed.Version == 1234 && resumed.Sha256 == largeSha, "resumed multi-chunk download verifies signed APK");
            Check(secondRunSegmentStart == 8L * 1024 * 1024 && resumedChunkStart == 8L * 1024 * 1024,
                "resume skips completed chunk");
        }
    }
    finally
    {
        UpdateFile.Source = originalSource;
        try { ClearCache(); } catch (IOException) { } catch (UnauthorizedAccessException) { }
    }

    for (int i=0;i<1600;i++) Diagnostics.Record("test","a\nb");
    Check(Diagnostics.Snapshot() is {Length:1500} logs && !logs[0].Contains('\n'), "bounded single-line diagnostics");
}
finally { ApkSignature.TrustedCertificateSha256 = originalTrusted; File.Delete(path); }

static byte[] ChunkedDigestV2(byte[] entries, byte[] centralDirectory, byte[] eocd)
{
    const int chunkSize = 1024 * 1024;
    var chunkDigests = new List<byte[]>();
    foreach (byte[] section in new[] { entries, centralDirectory, eocd })
    {
        for (int offset = 0; offset < section.Length; offset += chunkSize)
        {
            int length = Math.Min(chunkSize, section.Length - offset);
            using var hash = IncrementalHash.CreateHash(HashAlgorithmName.SHA256);
            byte[] prefix = new byte[5];
            prefix[0] = 0xa5;
            BinaryPrimitives.WriteUInt32LittleEndian(prefix.AsSpan(1), (uint)length);
            hash.AppendData(prefix);
            hash.AppendData(section, offset, length);
            chunkDigests.Add(hash.GetHashAndReset());
        }
    }
    using var total = IncrementalHash.CreateHash(HashAlgorithmName.SHA256);
    byte[] header = new byte[5];
    header[0] = 0x5a;
    BinaryPrimitives.WriteUInt32LittleEndian(header.AsSpan(1), (uint)chunkDigests.Count);
    total.AppendData(header);
    foreach (byte[] digest in chunkDigests) total.AppendData(digest);
    return total.GetHashAndReset();
}

static void SignApkV2(string path, RSA rsa, X509Certificate2 certificate)
{
    byte[] apk = File.ReadAllBytes(path);
    int eocd = apk.Length - 22;
    if (BinaryPrimitives.ReadUInt32LittleEndian(apk.AsSpan(eocd, 4)) != 0x06054b50) throw new Exception("fixture EOCD");
    int cdSize = checked((int)BinaryPrimitives.ReadUInt32LittleEndian(apk.AsSpan(eocd + 12, 4)));
    int cdOffset = checked((int)BinaryPrimitives.ReadUInt32LittleEndian(apk.AsSpan(eocd + 16, 4)));
    byte[] entries = apk.AsSpan(0, cdOffset).ToArray();
    byte[] centralDirectory = apk.AsSpan(cdOffset, cdSize).ToArray();
    byte[] digestEocd = apk.AsSpan(eocd).ToArray();
    BinaryPrimitives.WriteUInt32LittleEndian(digestEocd.AsSpan(16, 4), (uint)cdOffset);
    byte[] digest = ChunkedDigestV2(entries, centralDirectory, digestEocd);

    byte[] certDer = certificate.Export(X509ContentType.Cert);
    using var signedStream = new MemoryStream();
    using (var writer = new BinaryWriter(signedStream, System.Text.Encoding.UTF8, leaveOpen: true))
    {
        writer.Write(4 + 4 + 4 + digest.Length);
        writer.Write(4 + 4 + digest.Length);
        writer.Write(0x0103u);
        writer.Write((uint)digest.Length);
        writer.Write(digest);
        writer.Write(4 + certDer.Length);
        writer.Write((uint)certDer.Length);
        writer.Write(certDer);
    }
    byte[] signedData = signedStream.ToArray();
    byte[] signature = rsa.SignData(signedData, HashAlgorithmName.SHA256, RSASignaturePadding.Pkcs1);
    byte[] publicKey = rsa.ExportSubjectPublicKeyInfo();
    using var signerStream = new MemoryStream();
    using (var writer = new BinaryWriter(signerStream, System.Text.Encoding.UTF8, leaveOpen: true))
    {
        writer.Write((uint)signedData.Length);
        writer.Write(signedData);
        writer.Write(4 + 4 + 4 + signature.Length);
        writer.Write(4 + 4 + signature.Length);
        writer.Write(0x0103u);
        writer.Write((uint)signature.Length);
        writer.Write(signature);
        writer.Write((uint)publicKey.Length);
        writer.Write(publicKey);
    }
    byte[] signer = signerStream.ToArray();
    using var valueStream = new MemoryStream();
    using (var writer = new BinaryWriter(valueStream, System.Text.Encoding.UTF8, leaveOpen: true))
    {
        writer.Write(4 + signer.Length);
        writer.Write((uint)signer.Length);
        writer.Write(signer);
    }
    byte[] value = valueStream.ToArray();
    using var pairsStream = new MemoryStream();
    using (var writer = new BinaryWriter(pairsStream, System.Text.Encoding.UTF8, leaveOpen: true))
    {
        writer.Write((ulong)(4 + value.Length));
        writer.Write(0x7109871au);
        writer.Write(value);
    }
    byte[] pairs = pairsStream.ToArray();
    using var blockStream = new MemoryStream();
    using (var writer = new BinaryWriter(blockStream, System.Text.Encoding.UTF8, leaveOpen: true))
    {
        ulong size = (ulong)pairs.Length + 8 + 16;
        writer.Write(size);
        writer.Write(pairs);
        writer.Write(size);
        writer.Write(System.Text.Encoding.ASCII.GetBytes("APK Sig Block 42"));
    }
    byte[] block = blockStream.ToArray();
    using var output = new MemoryStream();
    output.Write(entries);
    output.Write(block);
    output.Write(centralDirectory);
    byte[] finalEocd = apk.AsSpan(eocd).ToArray();
    BinaryPrimitives.WriteUInt32LittleEndian(finalEocd.AsSpan(16, 4), (uint)(cdOffset + block.Length));
    output.Write(finalEocd);
    File.WriteAllBytes(path, output.ToArray());
}

static (long Start, long End) ParseRange(string header, long total)
{
    string[] parts = header["bytes=".Length..].Split('-');
    long start = long.Parse(parts[0]);
    long end = parts[1].Length == 0 ? total - 1 : long.Parse(parts[1]);
    return (start, end);
}

sealed record TestRequest(string Method, string Path, Dictionary<string, string> Headers)
{
    public string? Header(string name) => Headers.TryGetValue(name, out string? value) ? value : null;
}

sealed record TestResponse(int Status, Dictionary<string, string> Headers, byte[] Body);

sealed class TestHttpServer : IAsyncDisposable
{
    private readonly TcpListener _listener;
    private readonly Func<TestRequest, TestResponse> _handler;
    private readonly CancellationTokenSource _cts = new();
    private readonly Task _loop;

    public Uri Url { get; }

    public TestHttpServer(Func<TestRequest, TestResponse> handler)
    {
        _handler = handler;
        _listener = new TcpListener(IPAddress.Loopback, 0);
        _listener.Start();
        Url = new Uri($"http://127.0.0.1:{((IPEndPoint)_listener.LocalEndpoint).Port}/latest.apk");
        _loop = Task.Run(AcceptAsync);
    }

    private async Task AcceptAsync()
    {
        while (!_cts.IsCancellationRequested)
        {
            TcpClient client;
            try { client = await _listener.AcceptTcpClientAsync(_cts.Token); }
            catch (OperationCanceledException) { break; }
            catch (SocketException) { break; }
            _ = Task.Run(() => HandleAsync(client));
        }
    }

    private async Task HandleAsync(TcpClient client)
    {
        using (client)
        {
            try
            {
                var stream = client.GetStream();
                var header = new StringBuilder();
                var buffer = new byte[1];
                while (!header.ToString().EndsWith("\r\n\r\n"))
                {
                    int read = await stream.ReadAsync(buffer, _cts.Token);
                    if (read <= 0) return;
                    header.Append((char)buffer[0]);
                    if (header.Length > 65536) return;
                }
                string[] lines = header.ToString().Split("\r\n", StringSplitOptions.RemoveEmptyEntries);
                string[] requestLine = lines[0].Split(' ');
                var headers = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
                foreach (string line in lines.Skip(1))
                {
                    int colon = line.IndexOf(':');
                    if (colon > 0) headers[line[..colon].Trim()] = line[(colon + 1)..].Trim();
                }
                TestResponse response = _handler(new TestRequest(requestLine[0], requestLine.Length > 1 ? requestLine[1] : "/", headers));
                string reason = response.Status switch
                {
                    200 => "OK",
                    206 => "Partial Content",
                    304 => "Not Modified",
                    404 => "Not Found",
                    _ => "Status"
                };
                var builder = new StringBuilder();
                builder.Append($"HTTP/1.1 {response.Status} {reason}\r\n");
                if (response.Status != 304) builder.Append($"Content-Length: {response.Body.Length}\r\n");
                foreach (var (key, value) in response.Headers) builder.Append($"{key}: {value}\r\n");
                builder.Append("Connection: close\r\n\r\n");
                byte[] head = Encoding.ASCII.GetBytes(builder.ToString());
                await stream.WriteAsync(head, _cts.Token);
                if (response.Status != 304 && response.Body.Length > 0)
                    await stream.WriteAsync(response.Body, _cts.Token);
                await stream.FlushAsync(_cts.Token);
            }
            catch { }
        }
    }

    public async ValueTask DisposeAsync()
    {
        _cts.Cancel();
        _listener.Stop();
        try { await _loop; } catch { }
        _cts.Dispose();
    }
}
