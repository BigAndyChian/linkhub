using System.Diagnostics;
using System.Globalization;
using System.Net;
using System.Net.NetworkInformation;
using System.Net.Sockets;
using System.Text.RegularExpressions;

namespace LinkHubUpdater;

internal sealed record Device(string Endpoint, string Model, long Version, string Serial = "");

internal delegate Task<string> AdbCommand(string[] args, CancellationToken cancellation, int seconds = 12,
    Func<Stream, CancellationToken, Task>? writeInput = null);

internal sealed class Adb
{
    private readonly AdbCommand RunAsync;
    internal Adb(AdbCommand? command = null) => RunAsync = command ?? ExecuteAsync;
    private static readonly string Executable = Path.Combine(AppContext.BaseDirectory, "tools", "platform-tools", "adb.exe");

    private static async Task<string> ExecuteAsync(string[] args, CancellationToken cancellation, int seconds = 12,
        Func<Stream, CancellationToken, Task>? writeInput = null)
    {
        using var timeout = CancellationTokenSource.CreateLinkedTokenSource(cancellation);
        timeout.CancelAfter(TimeSpan.FromSeconds(seconds));
        var ct = timeout.Token;
        var info = new ProcessStartInfo(Executable)
        {
            UseShellExecute = false,
            CreateNoWindow = true,
            RedirectStandardOutput = true,
            RedirectStandardError = true,
            RedirectStandardInput = writeInput is not null,
            StandardInputEncoding = writeInput is null ? null : new System.Text.UTF8Encoding(false)
        };
        foreach (string arg in args) info.ArgumentList.Add(arg);
        using var child = Process.Start(info) ?? throw new IOException(L("ADB 无法启动。", "Could not start ADB."));
        using var registration = ct.Register(() =>
        {
            try { if (!child.HasExited) child.Kill(); } catch (InvalidOperationException) { } catch (System.ComponentModel.Win32Exception) { }
        });

        var stdout = child.StandardOutput.ReadToEndAsync();
        var stderr = child.StandardError.ReadToEndAsync();
        IOException? inputError = null;
        if (writeInput is not null)
        {
            try { await writeInput(child.StandardInput.BaseStream, ct).ConfigureAwait(false); }
            catch (IOException ex) { inputError = ex; }
            finally { child.StandardInput.Close(); }
        }
        try { await child.WaitForExitAsync(ct).ConfigureAwait(false); }
        catch (OperationCanceledException) when (!cancellation.IsCancellationRequested)
        {
            throw new IOException(L("ADB 操作超时，请检查设备连接。", "ADB timed out. Check the device connection."));
        }
        string output = (await stdout.ConfigureAwait(false) + "\n" + await stderr.ConfigureAwait(false)).Trim();
        if (child.ExitCode != 0 || inputError is not null)
            throw new IOException(output.Length == 0 ? L("ADB 操作失败。", "ADB command failed.") : output, inputError);
        return output;
    }

    private Task<string> Shell(string endpoint, CancellationToken ct, params string[] args) =>
        RunAsync(["-s", endpoint, "shell", .. args], ct);

    public async Task<IReadOnlyList<Device>> DiscoverAsync(CancellationToken ct)
    {
        var endpoints = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        string listed = await RunAsync(["devices"], ct);
        foreach (var line in listed.Split('\n'))
        {
            var fields = line.Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries);
            if (fields.Length >= 2 && fields[1] == "device" && IPEndPoint.TryParse(fields[0], out var ep)
                && (ep.AddressFamily == AddressFamily.InterNetwork || fields[0].StartsWith('[')))
                endpoints.Add(ep.ToString());
        }
        string mdns = "";
        try { mdns = await RunAsync(["mdns", "services"], ct); } catch (IOException ex) { Diagnostics.Record("mDNS", ex.Message); }
        foreach (var line in mdns.Split('\n'))
        {
            var fields = line.Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries);
            if (fields.Length >= 3 && fields[1].TrimEnd('.') is "_adb-tls-connect._tcp" or "_adb._tcp"
                && IPEndPoint.TryParse(fields[^1], out var ep))
                endpoints.Add(ep.ToString());
        }
        var legacy = new System.Collections.Concurrent.ConcurrentBag<string>();
        await Parallel.ForEachAsync(LocalV4Range(), new ParallelOptions { MaxDegreeOfParallelism = 48, CancellationToken = ct },
            async (ip, token) =>
            {
                using var limit = CancellationTokenSource.CreateLinkedTokenSource(token);
                limit.CancelAfter(300);
                using var tcp = new TcpClient(AddressFamily.InterNetwork);
                try
                {
                    await tcp.ConnectAsync(ip, 5555, limit.Token);
                    legacy.Add($"{ip}:5555");
                }
                catch (SocketException) { }
                catch (OperationCanceledException) when (!token.IsCancellationRequested) { }
            });
        endpoints.UnionWith(legacy);
        var found = new System.Collections.Concurrent.ConcurrentBag<Device>();
        await Parallel.ForEachAsync(endpoints, new ParallelOptions { MaxDegreeOfParallelism = 6, CancellationToken = ct },
            async (endpoint, token) =>
            {
                try { found.Add(await IdentifyAsync(endpoint, token)); }
                catch (IOException ex) { Diagnostics.Record(endpoint, ex.Message); }
            });
        return found.GroupBy(d => IPEndPoint.Parse(d.Endpoint).Address)
            .Select(g => g.OrderBy(d => IPEndPoint.Parse(d.Endpoint).Port == 5555).First())
            .OrderBy(d => d.Endpoint, StringComparer.Ordinal).ToArray();
    }

    private static IEnumerable<IPAddress> LocalV4Range()
    {
        var hosts = new HashSet<IPAddress>();
        foreach (var nic in NetworkInterface.GetAllNetworkInterfaces())
        {
            if (nic.OperationalStatus != OperationalStatus.Up ||
                nic.NetworkInterfaceType is not (NetworkInterfaceType.Ethernet or NetworkInterfaceType.Wireless80211))
                continue;
            foreach (var info in nic.GetIPProperties().UnicastAddresses)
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

    public async Task PairAsync(string endpoint, string code, CancellationToken ct)
    {
        if (!Regex.IsMatch(code, @"\A[0-9]{6}\z")) throw new ArgumentException(L("请输入六位配对码。", "Enter the six-digit pairing code."));
        string result = await RunAsync(["pair", endpoint], ct, 30, async (stream, token) =>
            await stream.WriteAsync(System.Text.Encoding.ASCII.GetBytes(code + "\n"), token));
        if (!result.Contains("Successfully paired", StringComparison.OrdinalIgnoreCase))
            throw new IOException(L("配对失败，请重新检查配对端口和配对码。", "Pairing failed. Check the pairing port and code."));
    }

    internal async Task<Device> IdentifyAsync(string endpoint, CancellationToken ct)
    {
        var connection = await RunAsync(["connect", endpoint], ct, 8);
        if (connection.Contains("failed", StringComparison.OrdinalIgnoreCase) ||
            connection.Contains("cannot connect", StringComparison.OrdinalIgnoreCase))
            throw new IOException(connection);
        long version = await VersionAsync(endpoint, ct);
        string model = await Shell(endpoint, ct, "getprop", "ro.product.model");
        string serial = (await Shell(endpoint, ct, "getprop", "ro.serialno")).Trim();
        return new(endpoint, model.Split('\n')[0].Trim(), version, serial);
    }

    private async Task<long> VersionAsync(string endpoint, CancellationToken ct)
    {
        string packages = await Shell(endpoint, ct, "pm", "list", "packages", "--user", "0", "--show-versioncode", UpdateFile.Package);
        var match = Regex.Match(packages, @"(?m)^package:com\.linknlink\.app\.device\.isg[ \t]+versionCode:(\d+)[ \t\r]*$");
        if (!match.Success || !long.TryParse(match.Groups[1].Value, out long version))
            throw new IOException(L("无法读取这台设备上 LinkHub App 的版本。", "Cannot read the installed LinkHub App version."));
        return version;
    }

    public async Task<string?> UpgradeAsync(Device device, UpdateFile apk, bool fixedPort,
        IProgress<int> percent, IProgress<string> stage, CancellationToken ct)
    {
        string endpoint = device.Endpoint;
        await using var apkFile = await apk.OpenVerifiedAsync(ct);
        var live = await IdentifyAsync(endpoint, ct);
        if (string.IsNullOrWhiteSpace(live.Serial) || live.Serial == "unknown")
            Diagnostics.Record(endpoint, L("无法确认序列号，仅核对型号和应用版本。", "Serial unavailable. Checking model and app version only."));
        if (live.Model != device.Model || live.Serial != device.Serial || string.IsNullOrWhiteSpace(live.Model))
            throw new IOException(L("设备身份已变化，请重新扫描。", "Device identity changed. Rescan before updating."));
        if (live.Version >= apk.Version)
            throw new IOException(L("设备上的版本已等于或高于升级版本，请重新检查。", "The installed version is equal to or newer than the APK. Rescan before updating."));
        string size = apkFile.Length.ToString(CultureInfo.InvariantCulture);
        string create = await Shell(endpoint, ct, "pm", "install-create", "-r", "--user", "0", "-S", size);
        var match = Regex.Match(create, @"Success:[^\r\n]*\[(\d+)\]");
        if (!match.Success) throw new IOException(create);
        string session = match.Groups[1].Value;
        bool committed = false;
        try
        {
            stage.Report(L("正在发送升级文件", "Sending APK"));
            string write = await RunAsync(["-s", endpoint, "shell", "-T", "pm", "install-write", "-S", size, session, "base.apk", "-"],
                ct, 900, async (stdin, token) =>
                {
                    long sent = 0;
                    var buffer = new byte[131072];
                    long last = 0;
                    int read;
                    while ((read = await apkFile.ReadAsync(buffer.AsMemory(), token)) > 0)
                    {
                        await stdin.WriteAsync(buffer.AsMemory(0, read), token);
                        sent += read;
                        long tick = Environment.TickCount64;
                        if (tick - last >= 150)
                        {
                            last = tick;
                            percent.Report((int)(sent * 95.0 / apkFile.Length));
                        }
                    }
                });
            RequireSuccess(write);
            percent.Report(95);
            stage.Report(L("Android 正在安装", "Installing on Android"));
            RequireSuccess(await RunAsync(["-s", endpoint, "shell", "pm", "install-commit", session], ct, 180));
            committed = true;
        }
        finally
        {
            if (!committed)
                try { await Shell(endpoint, CancellationToken.None, "pm", "install-abandon", session); } catch (IOException) { }
        }

        percent.Report(98);
        stage.Report(L("正在验证版本并启动", "Verifying version and launching"));
        long current = await VersionAsync(endpoint, ct);
        if (current != apk.Version) throw new IOException(L($"安装后版本为 {current}，预期 {apk.Version}。", $"Installed version {current}, expected {apk.Version}."));
        string activity;
        try
        {
            activity = await Shell(endpoint, ct, "cmd", "package", "resolve-activity", "--brief", "--user", "0",
                "-a", "android.intent.action.MAIN", "-c", "android.intent.category.LAUNCHER", UpdateFile.Package);
        }
        catch (IOException) { activity = ""; }
        string? component = activity.Split('\n').Select(s => s.Trim())
            .LastOrDefault(s => Regex.IsMatch(s, @"^com\.linknlink\.app\.device\.isg/[.A-Za-z0-9_$]+$"));
        string? warning = null;
        if (component is null)
            warning = L("已验证新版本，但找不到 App 启动入口。", "Verified, but the app launcher was not found.");
        else
        {
            try
            {
                string launch = await Shell(endpoint, ct, "am", "start", "-W", "--user", "0", "-n", "'" + component + "'");
                if (!Regex.IsMatch(launch, @"(?m)^Status: ok\s*$"))
                    warning = L("已验证新版本，但设备未确认 App 已启动。", "Verified, but the device did not confirm launch.");
            }
            catch (IOException) { warning = L("已验证新版本，但启动 App 失败。", "Verified, but the app failed to launch."); }
        }

        if (fixedPort && IPEndPoint.Parse(endpoint).Port != 5555)
        {
            stage.Report(L("正在配置并验证端口 5555", "Configuring and verifying port 5555"));
            try
            {
                var currentEndpoint = IPEndPoint.Parse(endpoint);
                string fixedEndpoint = new IPEndPoint(currentEndpoint.Address, 5555).ToString();
                await RunAsync(["-s", endpoint, "tcpip", "5555"], ct);
                bool connected = false;
                for (int attempt = 0; attempt < 3 && !connected; attempt++)
                {
                    await Task.Delay(500, ct);
                    try
                    {
                        var check = await IdentifyAsync(fixedEndpoint, ct);
                        connected = check.Version == apk.Version && check.Serial == live.Serial && check.Model == live.Model;
                    }
                    catch (IOException) { }
                }
                if (!connected) throw new IOException(L("无法验证端口 5555。", "Cannot verify port 5555."));
            }
            catch (IOException)
            {
                warning = string.Join(" ", new[] { warning, L("已升级，端口 5555 配置未验证。", "Updated, but port 5555 could not be verified.") }.Where(s => s is not null));
            }
        }
        percent.Report(100);
        return warning;
    }

    private static void RequireSuccess(string output)
    {
        if (!Regex.IsMatch(output, @"(?m)^Success(?:\s|$)")) throw new IOException(output);
    }
}
