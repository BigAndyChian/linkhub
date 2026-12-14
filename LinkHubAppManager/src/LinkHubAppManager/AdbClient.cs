using System.Diagnostics;
using System.Globalization;
using System.Net;
using System.Net.NetworkInformation;
using System.Net.Sockets;
using System.Text.RegularExpressions;

namespace LinkHubAppManager;

public sealed class AdbClient
{
    public string Exe { get; } = Path.Combine(AppContext.BaseDirectory, "tools", "platform-tools", "adb.exe");
    public Action<string>? Log { get; set; }

    public async Task<ProcessResult> RunAsync(IEnumerable<string> args, CancellationToken ct, int seconds = 45, int maxBytes = 64 * 1024 * 1024)
    {
        if (!File.Exists(Exe)) throw new FileNotFoundException(L10n.T("缺少随软件分发的 ADB，请重新解压完整便携包。"), Exe);
        using var timeout = CancellationTokenSource.CreateLinkedTokenSource(ct);
        timeout.CancelAfter(TimeSpan.FromSeconds(seconds));
        var psi = new ProcessStartInfo(Exe) { UseShellExecute = false, CreateNoWindow = true, RedirectStandardOutput = true, RedirectStandardError = true, WorkingDirectory = Path.GetDirectoryName(Exe)! };
        foreach (var arg in args) psi.ArgumentList.Add(arg);
        using var process = new Process { StartInfo = psi };
        process.Start();
        var errorTask = process.StandardError.ReadToEndAsync(timeout.Token);
        using var buffer = new MemoryStream();
        try
        {
            var chunk = new byte[65536];
            int read;
            while ((read = await process.StandardOutput.BaseStream.ReadAsync(chunk, timeout.Token)) > 0)
            {
                if (buffer.Length + read > maxBytes) throw new IOException(L10n.T("ADB 返回内容超过本次读取上限。"));
                await buffer.WriteAsync(chunk.AsMemory(0, read), timeout.Token);
            }
            await process.WaitForExitAsync(timeout.Token);
            return new(process.ExitCode, buffer.ToArray(), await errorTask);
        }
        catch (OperationCanceledException) when (!ct.IsCancellationRequested)
        {
            TryKill(process);
            throw new TimeoutException(L10n.F("ADB 操作超过 {0} 秒。请检查设备连接后重试。", seconds));
        }
        catch { TryKill(process); throw; }
        finally { try { await errorTask; } catch { } }
    }

    private static void TryKill(Process p) { try { if (!p.HasExited) p.Kill(true); } catch { } }
    public async Task<string> TextAsync(string[] args, CancellationToken ct, int seconds = 45)
    {
        var result = await RunAsync(args, ct, seconds);
        result.EnsureSuccess();
        return result.Text;
    }
    public Task<string> ShellAsync(string serial, string command, CancellationToken ct, int seconds = 45) => TextAsync(["-s", serial, "shell", command], ct, seconds);
    public static string Quote(string value) => "'" + value.Replace("'", "'\\''") + "'";
    public static void ValidatePackage(string package)
    {
        if (!Regex.IsMatch(package, @"^[A-Za-z0-9_]+(?:\.[A-Za-z0-9_]+)*$", RegexOptions.CultureInvariant)) throw new ArgumentException(L10n.T("包名格式无效。"));
    }

    public static string Endpoint(string host, int port)
    {
        host = host.Trim().Trim('[', ']');
        if (host.Length == 0 || Uri.CheckHostName(host) == UriHostNameType.Unknown || port is < 1 or > 65535) throw new ArgumentException(L10n.T("请输入有效的 IP 地址或主机名，以及 1–65535 的端口。"));
        return host.Contains(':') ? $"[{host}]:{port}" : $"{host}:{port}";
    }

    public async Task<List<AndroidDevice>> DevicesAsync(CancellationToken ct)
    {
        var text = await TextAsync(["devices", "-l"], ct);
        return text.Split('\n').Select(s => s.Trim()).Where(s => s.Length > 0 && !s.StartsWith("List of devices") && !s.StartsWith('*'))
            .Select(s => s.Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries))
            .Where(p => p.Length >= 2)
            .Select(p => new AndroidDevice(p[0], p[1], p.FirstOrDefault(x => x.StartsWith("model:"))?[6..].Replace('_', ' ') ?? "Android"))
            .ToList();
    }

    public async Task DiscoverNetworkDevicesAsync(CancellationToken ct)
    {
        var connected = (await DevicesAsync(ct)).Select(d => d.Serial).ToHashSet(StringComparer.OrdinalIgnoreCase);
        var candidates = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        var mdnsCandidates = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

        try
        {
            string services = await TextAsync(["mdns", "services"], ct, 8);
            foreach (string line in services.Split('\n'))
            {
                string[] fields = line.Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries);
                if (fields.Length < 3 || fields[1].TrimEnd('.') is not ("_adb-tls-connect._tcp" or "_adb._tcp")) continue;
                if (TryNormalizeEndpoint(fields[^1], out string endpoint))
                {
                    candidates.Add(endpoint);
                    mdnsCandidates.Add(endpoint);
                }
            }
            if (mdnsCandidates.Count > 0) Log?.Invoke(L10n.F("mDNS 找到 {0} 个无线调试端口。", mdnsCandidates.Count));
        }
        catch (OperationCanceledException) when (ct.IsCancellationRequested) { throw; }
        catch (Exception ex) { Log?.Invoke(L10n.T("mDNS 无法读取无线调试服务：") + ex.Message); }

        var legacyCandidates = new System.Collections.Concurrent.ConcurrentBag<string>();
        try
        {
            await Parallel.ForEachAsync(LocalV4Hosts(), new ParallelOptions { MaxDegreeOfParallelism = 48, CancellationToken = ct },
                async (address, token) =>
                {
                    using var timeout = CancellationTokenSource.CreateLinkedTokenSource(token);
                    timeout.CancelAfter(TimeSpan.FromMilliseconds(300));
                    using var client = new TcpClient(AddressFamily.InterNetwork);
                    try
                    {
                        await client.ConnectAsync(address, 5555, timeout.Token);
                        legacyCandidates.Add($"{address}:5555");
                    }
                    catch (SocketException) { }
                    catch (OperationCanceledException) when (!token.IsCancellationRequested) { }
                });
        }
        catch (OperationCanceledException) when (ct.IsCancellationRequested) { throw; }
        catch (Exception ex) { Log?.Invoke(L10n.T("扫描本地网络的 5555 端口失败：") + ex.Message); }

        candidates.UnionWith(legacyCandidates);
        var pending = candidates.Where(endpoint => !connected.Contains(endpoint)).ToArray();
        Log?.Invoke(L10n.F("本地网络发现 {0} 个 5555 端口候选；正在尝试连接 {1} 个新端点。", legacyCandidates.Count, pending.Length));
        int connectedCount = 0;
        int failedCount = 0;
        await Parallel.ForEachAsync(pending, new ParallelOptions { MaxDegreeOfParallelism = 8, CancellationToken = ct },
            async (endpoint, token) =>
            {
                try
                {
                    string response = await TextAsync(["connect", endpoint], token, 8);
                    if (IsConnectedResponse(response))
                    {
                        Interlocked.Increment(ref connectedCount);
                        Log?.Invoke(L10n.F("已自动连接网络设备：{0}", endpoint));
                    }
                    else
                    {
                        Interlocked.Increment(ref failedCount);
                        if (mdnsCandidates.Contains(endpoint)) Log?.Invoke(L10n.F("mDNS 端点连接未成功：{0}：{1}", endpoint, response.Trim()));
                    }
                }
                catch (OperationCanceledException) when (!ct.IsCancellationRequested) { Interlocked.Increment(ref failedCount); }
                catch (Exception ex)
                {
                    Interlocked.Increment(ref failedCount);
                    if (mdnsCandidates.Contains(endpoint)) Log?.Invoke(L10n.F("mDNS 端点连接失败：{0}：{1}", endpoint, ex.Message));
                }
            });
        if (connectedCount > 0) Log?.Invoke(L10n.F("自动连接完成：成功 {0} 个，未连接 {1} 个。", connectedCount, failedCount));
    }

    private static bool IsConnectedResponse(string response) =>
        response.Contains("connected to", StringComparison.OrdinalIgnoreCase) &&
        !response.Contains("failed", StringComparison.OrdinalIgnoreCase) &&
        !response.Contains("cannot connect", StringComparison.OrdinalIgnoreCase);

    private static bool TryNormalizeEndpoint(string value, out string endpoint)
    {
        endpoint = "";
        if (IPEndPoint.TryParse(value, out var parsed))
        {
            endpoint = Endpoint(parsed.Address.ToString(), parsed.Port);
            return true;
        }

        int separator = value.LastIndexOf(':');
        if (separator <= 0 || !int.TryParse(value[(separator + 1)..], out int port) || port is < 1 or > 65535) return false;
        string host = value[..separator].Trim().Trim('[', ']');
        if (IPAddress.TryParse(host, out var address)) host = address.ToString();
        else if (Uri.CheckHostName(host) == UriHostNameType.Unknown) return false;
        endpoint = Endpoint(host, port);
        return true;
    }

    private static IEnumerable<IPAddress> LocalV4Hosts()
    {
        var hosts = new HashSet<IPAddress>();
        foreach (var adapter in NetworkInterface.GetAllNetworkInterfaces())
        {
            if (adapter.OperationalStatus != OperationalStatus.Up ||
                adapter.NetworkInterfaceType is not (NetworkInterfaceType.Ethernet or NetworkInterfaceType.Wireless80211)) continue;
            foreach (var info in adapter.GetIPProperties().UnicastAddresses)
            {
                if (info.Address.AddressFamily != AddressFamily.InterNetwork || info.PrefixLength > 30) continue;
                var bytes = info.Address.GetAddressBytes();
                if (bytes[0] == 169 && bytes[1] == 254) continue;
                uint own = System.Buffers.Binary.BinaryPrimitives.ReadUInt32BigEndian(bytes);
                int prefix = Math.Max(info.PrefixLength, 24);
                uint mask = uint.MaxValue << (32 - prefix);
                uint network = own & mask;
                uint broadcast = network | ~mask;
                for (uint host = network + 1; host < broadcast; ++host)
                {
                    if (host == own) continue;
                    hosts.Add(new IPAddress(new byte[] { (byte)(host >> 24), (byte)(host >> 16), (byte)(host >> 8), (byte)host }));
                }
            }
        }
        return hosts;
    }

    public async Task<List<AndroidApp>> AppsAsync(string serial, CancellationToken ct)
    {
        var allText = await ShellAsync(serial, "pm list packages --user 0", ct);
        var systemText = await ShellAsync(serial, "pm list packages -s --user 0", ct);
        static HashSet<string> Parse(string value) => value.Split('\n').Select(x => x.Trim()).Where(x => x.StartsWith("package:")).Select(x => x[8..]).ToHashSet(StringComparer.Ordinal);
        var all = Parse(allText);
        if (all.Count == 0) throw new IOException(L10n.T("没有读取到用户 0 的已安装应用。请检查设备授权状态。"));
        var system = Parse(systemText);
        var apps = all.ToDictionary(p => p, p => new AndroidApp { Package = p, Name = p, IsSystem = system.Contains(p) }, StringComparer.Ordinal);
        // Values returned by Package Manager are always passed as quoted shell variables.
        var script = "pm list packages --user 0 | while IFS= read -r row; do p=${row#package:}; " +
            "pm path --user 0 \"$p\" | while IFS= read -r line; do f=${line#package:}; " +
            "n=$(stat -c '%s|%Y' \"$f\" 2>/dev/null); if [ -z \"$n\" ]; then n='-1|0'; fi; " +
            "printf '%s|%s|%s\\n' \"$p\" \"$n\" \"$f\"; done; done";
        var paths = await ShellAsync(serial, script, ct, 240);
        foreach (var line in paths.Split('\n'))
        {
            var p = line.TrimEnd('\r').Split('|', 4);
            if (p.Length != 4 || !apps.TryGetValue(p[0], out var app) || !p[3].StartsWith('/')) continue;
            if (!long.TryParse(p[1], NumberStyles.Integer, CultureInfo.InvariantCulture, out var bytes)) bytes = -1;
            long.TryParse(p[2], NumberStyles.Integer, CultureInfo.InvariantCulture, out var modified);
            app.Files.Add(new(p[3], bytes, modified));
        }
        return apps.Values.OrderByDescending(x => x.Bytes ?? -1).ThenBy(x => x.Package).ToList();
    }

    public async Task<byte[]> ReadRangeAsync(string serial, string path, long offset, int length, CancellationToken ct)
    {
        if (offset < 0 || length is < 1 or > 64 * 1024 * 1024) throw new ArgumentOutOfRangeException(nameof(length));
        const int block = 65536;
        var skip = offset / block;
        var prefix = (int)(offset % block);
        var count = ((long)prefix + length + block - 1) / block;
        var command = $"dd if={Quote(path)} bs={block} skip={skip} count={count} 2>/dev/null";
        var result = await RunAsync(["-s", serial, "exec-out", command], ct, 45, length + block * 2);
        result.EnsureSuccess();
        if (result.Bytes.Length < prefix + length) throw new IOException(L10n.T("APK 数据读取不完整，文件可能更新或设备已断开。"));
        return result.Bytes.AsSpan(prefix, length).ToArray();
    }

    public async Task<byte[]> CaptureScreenPngAsync(string serial, CancellationToken ct)
    {
        Log?.Invoke(L10n.F("正在截取设备屏幕：{0}", serial));
        var result = await RunAsync(["-s", serial, "exec-out", "screencap", "-p"], ct, 60);
        result.EnsureSuccess();
        if (!ScreenshotService.IsPng(result.Bytes)) throw new IOException(L10n.T("ADB 未返回有效的 PNG 截图。"));
        return result.Bytes;
    }

    public async Task<string> ConnectAsync(string endpoint, CancellationToken ct)
    {
        var text = await TextAsync(["connect", endpoint], ct);
        if (!text.Contains("connected to", StringComparison.OrdinalIgnoreCase)) throw new IOException(text);
        return text;
    }

    public async Task<string> InstallAsync(string serial, string apk, CancellationToken ct)
    {
        if (!File.Exists(apk) || !Path.GetExtension(apk).Equals(".apk", StringComparison.OrdinalIgnoreCase)) throw new ArgumentException(L10n.T("请选择存在的单个 .apk 文件。"));
        Log?.Invoke(L10n.F("安装 APK：{0}", Path.GetFileName(apk)));
        var result = await RunAsync(["-s", serial, "install", "-r", apk], ct, 900);
        result.EnsureSuccess();
        if (!Regex.IsMatch(result.Text, @"(?m)^Success\s*$")) throw new IOException(result.Text + "\n" + result.Error);
        return result.Text;
    }

    public async Task<string> UninstallAsync(string serial, AndroidApp app, CancellationToken ct)
    {
        ValidatePackage(app.Package);
        Log?.Invoke(L10n.F("卸载：{0}（{1}）", app.Package, app.IsSystem ? L10n.T("当前用户 0") : L10n.T("普通卸载")));
        var text = app.IsSystem
            ? await ShellAsync(serial, "pm uninstall --user 0 " + Quote(app.Package), ct, 120)
            : await TextAsync(["-s", serial, "uninstall", app.Package], ct, 120);
        if (!Regex.IsMatch(text, @"(?m)^Success\s*$")) throw new IOException(text);
        return text;
    }
}
