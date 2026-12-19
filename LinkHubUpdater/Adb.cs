using System.Diagnostics;
using System.Globalization;
using System.Net;
using System.Net.NetworkInformation;
using System.Net.Sockets;
using System.Text.RegularExpressions;

namespace LinkHubUpdater;

internal sealed record Device(string Endpoint, string Model, long Version, string Serial = "", bool HasTermux = false);

internal delegate Task<string> AdbCommand(string[] args, CancellationToken cancellation, int seconds = 12,
    Func<Stream, CancellationToken, Task>? writeInput = null);
internal delegate Task<string> AdbPushCommand(string[] args, CancellationToken cancellation, int seconds,
    IProgress<int> progress);

internal sealed class Adb
{
    private sealed class InlineProgress(Action<int> report) : IProgress<int>
    {
        public void Report(int value) => report(value);
    }

    private readonly AdbCommand RunAsync;
    private readonly AdbPushCommand PushAsync;

    internal Adb(AdbCommand? command = null, AdbPushCommand? push = null)
    {
        RunAsync = command ?? ExecuteAsync;
        if (push is not null) PushAsync = push;
        else if (command is null) PushAsync = ExecutePushAsync;
        else PushAsync = ExecutePushThroughCommandAsync;
    }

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
        try
        {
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
        }
        catch
        {
            try { if (!child.HasExited) child.Kill(); } catch (InvalidOperationException) { } catch (System.ComponentModel.Win32Exception) { }
            throw;
        }
        string output = (await stdout.ConfigureAwait(false) + "\n" + await stderr.ConfigureAwait(false)).Trim();
        if (child.ExitCode != 0 || inputError is not null)
            throw new IOException(output.Length == 0 ? L("ADB 操作失败。", "ADB command failed.") : output, inputError);
        return output;
    }

    private Task<string> ExecutePushThroughCommandAsync(string[] args, CancellationToken cancellation, int seconds,
        IProgress<int> progress) => RunAsync(args, cancellation, seconds);

    private static async Task<string> ExecutePushAsync(string[] args, CancellationToken cancellation, int seconds,
        IProgress<int> progress)
    {
        using var timeout = CancellationTokenSource.CreateLinkedTokenSource(cancellation);
        timeout.CancelAfter(TimeSpan.FromSeconds(seconds));
        var ct = timeout.Token;
        var info = new ProcessStartInfo(Executable)
        {
            UseShellExecute = false,
            CreateNoWindow = true,
            RedirectStandardOutput = true,
            RedirectStandardError = true
        };
        foreach (string arg in args) info.ArgumentList.Add(arg);
        using var child = Process.Start(info) ?? throw new IOException(L("ADB 无法启动。", "Could not start ADB."));
        using var registration = ct.Register(() =>
        {
            try { if (!child.HasExited) child.Kill(); } catch (InvalidOperationException) { } catch (System.ComponentModel.Win32Exception) { }
        });

        var stdout = ReadPushOutputAsync(child.StandardOutput, progress);
        var stderr = ReadPushOutputAsync(child.StandardError, progress);
        try { await child.WaitForExitAsync(ct).ConfigureAwait(false); }
        catch (OperationCanceledException)
        {
            try { await child.WaitForExitAsync(CancellationToken.None).ConfigureAwait(false); } catch (InvalidOperationException) { }
            if (cancellation.IsCancellationRequested)
            {
                try { await Task.WhenAll(stdout, stderr).ConfigureAwait(false); } catch (IOException) { }
                throw;
            }
            try { await Task.WhenAll(stdout, stderr).ConfigureAwait(false); } catch (IOException) { }
            throw new IOException(L("ADB 文件传输超时，请检查设备连接。", "ADB file transfer timed out. Check the device connection."));
        }

        string output = (await stdout.ConfigureAwait(false) + "\n" + await stderr.ConfigureAwait(false)).Trim();
        if (child.ExitCode != 0)
            throw new IOException(output.Length == 0 ? L("ADB 文件传输失败。", "ADB file transfer failed.") : output);
        progress.Report(100);
        return output;
    }

    private static async Task<string> ReadPushOutputAsync(StreamReader reader, IProgress<int> progress)
    {
        var output = new System.Text.StringBuilder();
        string? line;
        while ((line = await reader.ReadLineAsync().ConfigureAwait(false)) is not null)
        {
            output.AppendLine(line);
            var match = Regex.Match(line, @"\[\s*(\d{1,3})%\]");
            if (!match.Success) match = Regex.Match(line, @"(?<!\d)(\d{1,3})%(?=\s|$)");
            if (match.Success && int.TryParse(match.Groups[1].Value, out int percent))
                progress.Report(Math.Clamp(percent, 0, 100));
        }
        return output.ToString();
    }

    private Task<string> Shell(string endpoint, CancellationToken ct, params string[] args) =>
        RunAsync(["-s", endpoint, "shell", .. args], ct);

    public async Task<IReadOnlyList<Device>> DiscoverAsync(CancellationToken ct, bool scanLan = true)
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
        if (scanLan)
        {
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
        }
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

    private async Task<bool> HasTermuxAsync(string endpoint, CancellationToken ct, int seconds = 12)
    {
        var output = await RunAsync(["-s", endpoint, "shell", "pm", "list", "packages", "--user", "0", "com.termux"], ct, seconds);
        return output.Split('\n', StringSplitOptions.TrimEntries).Contains("package:com.termux");
    }

    private async Task<bool?> ProbeTermuxInstalledAsync(string endpoint, CancellationToken ct)
    {
        for (int attempt = 0; attempt < 2; ++attempt)
        {
            try
            {
                if (attempt > 0) await RunAsync(["connect", endpoint], ct, 8);
                return await HasTermuxAsync(endpoint, ct, 30);
            }
            catch (IOException) when (attempt == 0) { }
            catch (IOException) { return null; }
        }
        return null;
    }

    internal async Task<Device> IdentifyAsync(string endpoint, CancellationToken ct, bool checkTermux = true)
    {
        var connection = await RunAsync(["connect", endpoint], ct, 8);
        if (connection.Contains("failed", StringComparison.OrdinalIgnoreCase) ||
            connection.Contains("cannot connect", StringComparison.OrdinalIgnoreCase))
            throw new IOException(connection);
        long version = await VersionAsync(endpoint, ct);
        string model = await Shell(endpoint, ct, "getprop", "ro.product.model");
        string serial = FirstLine(await Shell(endpoint, ct, "getprop", "ro.serialno"));
        if (string.IsNullOrWhiteSpace(serial) || serial.Equals("unknown", StringComparison.OrdinalIgnoreCase))
        {
            try
            {
                string bootSerial = FirstLine(await Shell(endpoint, ct, "getprop", "ro.boot.serialno"));
                if (!string.IsNullOrWhiteSpace(bootSerial) && !bootSerial.Equals("unknown", StringComparison.OrdinalIgnoreCase))
                    serial = bootSerial;
            }
            catch (IOException ex) { Diagnostics.Record(endpoint, "Serial fallback: " + ex.Message); }
        }
        bool hasTermux = false;
        if (checkTermux)
        {
            try { hasTermux = await HasTermuxAsync(endpoint, ct); }
            catch (IOException ex) { Diagnostics.Record(endpoint, "Termux detection: " + ex.Message); }
        }
        return new(endpoint, model.Split('\n')[0].Trim(), version, serial, hasTermux);
    }

    private static string FirstLine(string output) => output.Split('\n')[0].Trim();

    public Task ValidateCleanInstallAsync(Device device, CancellationToken ct) => CheckCleanInstallAsync(device, ct);

    private async Task<long> VersionAsync(string endpoint, CancellationToken ct)
    {
        string packages = await Shell(endpoint, ct, "pm", "list", "packages", "--user", "0", "--show-versioncode", UpdateFile.Package);
        var match = Regex.Match(packages, @"(?m)^package:com\.linknlink\.app\.device\.isg[ \t]+versionCode:(\d+)[ \t\r]*$");
        if (!match.Success || !long.TryParse(match.Groups[1].Value, out long version))
            throw new IOException(L("无法读取这台设备上 LinkHub App 的版本。", "Cannot read the installed LinkHub App version."));
        return version;
    }

    private async Task CheckCleanInstallAsync(Device device, CancellationToken ct)
    {
        if (string.IsNullOrWhiteSpace(device.Serial) || device.Serial.Equals("unknown", StringComparison.OrdinalIgnoreCase))
            throw new IOException(L("全新安装需要可验证的设备序列号。", "Clean install requires a verified device serial number."));
        var users = await Shell(device.Endpoint, ct, "pm", "list", "users");
        var lines = users.Split('\n', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
        if (lines.Length != 2 || lines[0] != "Users:" ||
            !Regex.IsMatch(lines[1], @"^UserInfo\{0:[^}]*\}(?: running)?$"))
            throw new IOException(L("全新安装仅支持单用户设备。", "Clean install requires a device with a single Android user."));
        var packages = await Shell(device.Endpoint, ct, "pm", "list", "packages", "-3", "--user", "0", UpdateFile.Package);
        if (!packages.Split('\n', StringSplitOptions.TrimEntries).Contains("package:" + UpdateFile.Package))
            throw new IOException(L("全新安装仅支持非系统应用；当前 LinkHub 可能是系统预装应用。", "Clean install requires a non-system app. The installed LinkHub may be preinstalled as a system app."));
    }

    public async Task<string?> UpgradeAsync(Device device, UpdateFile apk, bool fixedPort,
        IProgress<int> percent, IProgress<string> stage, CancellationToken ct, Func<Device, bool>? confirmClean = null, bool removeTermux = false)
    {
        string endpoint = device.Endpoint;
        long apkLength;
        await using (var verified = await apk.OpenVerifiedAsync(ct))
            apkLength = verified.Length;
        var live = await IdentifyAsync(endpoint, ct, false);
        if (string.IsNullOrWhiteSpace(live.Serial) || live.Serial == "unknown")
            Diagnostics.Record(endpoint, L("无法确认序列号，仅核对型号和应用版本。", "Serial unavailable. Checking model and app version only."));
        if (live.Model != device.Model || live.Serial != device.Serial || string.IsNullOrWhiteSpace(live.Model))
            throw new IOException(L("设备身份已变化，请重新扫描。", "Device identity changed. Rescan before updating."));
        if (live.Version >= apk.Version)
            throw new IOException(L("设备上的版本已等于或高于升级版本，请重新检查。", "The installed version is equal to or newer than the APK. Rescan before updating."));
        if (confirmClean != null) await CheckCleanInstallAsync(live, ct);
        string size = apkLength.ToString(CultureInfo.InvariantCulture);
        string create = await RunAsync(["-s", endpoint, "shell", "pm", "install-create", "-r", "--user", "0", "-S", size], ct, 30);
        var match = Regex.Match(create, @"Success:[^\r\n]*\[(\d+)\]");
        if (!match.Success) throw new IOException(create);
        string session = match.Groups[1].Value;
        bool committed = false;
        bool removed = false;
        string remotePath = $"/data/local/tmp/LinkHubUpdater-{Guid.NewGuid():N}.apk";
        try
        {
            stage.Report(L("正在通过 ADB 文件同步传送升级文件", "Sending APK with ADB file sync"));
            percent.Report(5);
            var pushProgress = new InlineProgress(value => percent.Report(5 + Math.Clamp(value, 0, 100) * 65 / 100));
            await PushAsync(["-s", endpoint, "push", apk.Path, remotePath], ct, 900, pushProgress);
            percent.Report(70);
            string digest = await RunAsync(["-s", endpoint, "shell", "sha256sum", remotePath], ct, 300);
            if (!digest.Trim().Equals($"{apk.Sha256}  {remotePath}", StringComparison.OrdinalIgnoreCase))
                throw new IOException(confirmClean != null
                    ? L("设备端 APK 校验失败，未卸载。", "APK verification failed on device. Nothing removed.")
                    : L("设备端 APK 校验失败，未安装。", "APK verification failed on device. Nothing installed."));
            stage.Report(L("正在写入 Android 安装会话", "Writing APK to the Android install session"));
            percent.Report(72);
            string write = await RunAsync(["-s", endpoint, "shell", "pm", "install-write", "-S", size, session, "base.apk", remotePath], ct, 600);
            RequireSuccess(write);
            await RunAsync(["-s", endpoint, "shell", "rm", "-f", remotePath], ct, 60);
            percent.Report(88);
            if (confirmClean != null)
            {
                if (!confirmClean(live)) throw new OperationCanceledException();
                await CheckCleanInstallAsync(live, ct);
                if (await IdentifyAsync(endpoint, ct, false) != live)
                    throw new IOException(L("设备身份已变化，请重新扫描。", "Device identity changed. Rescan before updating."));
                stage.Report(L("正在卸载旧版", "Uninstalling previous version"));
                RequireSuccess(await RunAsync(["-s", endpoint, "shell", "pm", "uninstall", "--user", "0", UpdateFile.Package], ct, 120));
                removed = true;
            }
            stage.Report(L("Android 正在安装", "Installing on Android"));
            percent.Report(90);
            RequireSuccess(await RunAsync(["-s", endpoint, "shell", "pm", "install-commit", session], ct, 300));
            committed = true;
            percent.Report(95);
        }
        catch (Exception ex) when (removed && !committed)
        {
            throw new IOException(L("旧版已卸载，请检查设备并重新安装 APK。", "Old app removed. Check the device and reinstall the APK.") + " " + ex.Message, ex);
        }
        catch (IOException ex) when (ex.Message.Contains("Unexpected EOF", StringComparison.OrdinalIgnoreCase) ||
                                     ex.Message.Contains("failed to write", StringComparison.OrdinalIgnoreCase))
        {
            throw new IOException(L("ADB 文件传输提前中断：设备端没有收到完整 APK，安装尚未完成。请检查设备网络和调试连接后重试。原始错误：", "ADB transfer ended early. The device did not receive the complete APK, so installation did not finish. Check the device network and debugging connection, then retry. Original error: ") + ex.Message, ex);
        }
        finally
        {
            try { await Shell(endpoint, CancellationToken.None, "rm", "-f", remotePath); } catch (IOException) { }
            if (!committed)
                try { await Shell(endpoint, CancellationToken.None, "pm", "install-abandon", session); } catch (IOException) { }
        }

        percent.Report(98);
        stage.Report(L("正在验证版本并启动", "Verifying version and launching"));
        long current = await VersionAsync(endpoint, ct);
        if (current != apk.Version) throw new IOException(LF("安装后版本为 {0}，预期 {1}。", "Installed version {0}, expected {1}.", current, apk.Version));
        string? warning = null;
        void AddWarning(string message) => warning = warning is null ? message : warning + " " + message;

        // Remove Termux before launching the app so app startup cannot disturb the ADB transport.
        if (removeTermux && device.HasTermux)
        {
            bool attempted = false;
            string? failure = null;
            try
            {
                if (await HasTermuxAsync(endpoint, ct))
                {
                    var verified = await IdentifyAsync(endpoint, ct, false);
                    if (verified != (live with { Version = apk.Version }))
                        throw new IOException("Device identity changed before Termux removal.");
                    attempted = true;
                    string output = await RunAsync(["-s", endpoint, "shell", "pm", "uninstall", "--user", "0", "com.termux"], ct, 120);
                    if (!Regex.IsMatch(output, @"(?m)^Success(?::|\s|$)"))
                        failure = "pm uninstall returned: " + output.Trim();
                }
            }
            catch (Exception ex) when (ex is IOException or System.ComponentModel.Win32Exception)
            {
                failure = ex.Message;
            }
            if (failure is not null && !attempted)
            {
                Diagnostics.Record(endpoint, "Termux removal skipped: " + failure);
                AddWarning(L("LinkHub 已升级，未能确认 Termux 已删除。", "LinkHub updated. Termux removal could not be verified."));
            }
            else if (attempted)
            {
                bool? stillInstalled = await ProbeTermuxInstalledAsync(endpoint, ct);
                if (stillInstalled == false)
                {
                    Diagnostics.Record(endpoint, failure is null
                        ? "Removed com.termux for user 0."
                        : "Removed com.termux for user 0 (confirmed by package list readback; " + failure + ")");
                }
                else
                {
                    string detail = stillInstalled is null ? "package list readback failed" : "com.termux is still listed for user 0";
                    Diagnostics.Record(endpoint, "Termux removal failed: " + (failure ?? detail) + " | " + detail);
                    AddWarning(L("LinkHub 已升级，未能确认 Termux 已删除。", "LinkHub updated. Termux removal could not be verified."));
                }
            }
        }

        string activity;
        try
        {
            activity = await Shell(endpoint, ct, "cmd", "package", "resolve-activity", "--brief", "--user", "0",
                "-a", "android.intent.action.MAIN", "-c", "android.intent.category.LAUNCHER", UpdateFile.Package);
        }
        catch (IOException) { activity = ""; }
        string? component = activity.Split('\n').Select(s => s.Trim())
            .LastOrDefault(s => Regex.IsMatch(s, @"^com\.linknlink\.app\.device\.isg/[.A-Za-z0-9_$]+$"));
        if (component is null)
            AddWarning(L("已验证新版本，但找不到 App 启动入口。", "Verified, but the app launcher was not found."));
        else
        {
            try
            {
                string launch = await RunAsync(["-s", endpoint, "shell", "am", "start", "-W", "--user", "0", "-n", "'" + component + "'"], ct, 30);
                if (!Regex.IsMatch(launch, @"(?m)^Status: ok\s*$"))
                    AddWarning(L("已验证新版本，但设备未确认 App 已启动。", "Verified, but the device did not confirm launch."));
            }
            catch (IOException) { AddWarning(L("已验证新版本，但启动 App 失败。", "Verified, but the app failed to launch.")); }
        }

        if (fixedPort && IPEndPoint.Parse(endpoint).Port != 5555)
        {
            stage.Report(L("正在配置并验证端口 5555", "Configuring and verifying port 5555"));
            try
            {
                var currentEndpoint = IPEndPoint.Parse(endpoint);
                string fixedEndpoint = new IPEndPoint(currentEndpoint.Address, 5555).ToString();
                await RunAsync(["-s", endpoint, "tcpip", "5555"], ct, 30);
                bool connected = false;
                for (int attempt = 0; attempt < 3 && !connected; attempt++)
                {
                    await Task.Delay(500, ct);
                    try
                    {
                        var check = await IdentifyAsync(fixedEndpoint, ct, false);
                        connected = check.Version == apk.Version && check.Serial == live.Serial && check.Model == live.Model;
                    }
                    catch (IOException) { }
                }
                if (!connected) throw new IOException(L("无法验证端口 5555。", "Cannot verify port 5555."));
            }
            catch (IOException)
            {
                AddWarning(L("已升级，端口 5555 配置未验证。", "Updated, but port 5555 could not be verified."));
            }
        }
        percent.Report(100);
        return warning;
    }

    private static void RequireSuccess(string output)
    {
        if (!Regex.IsMatch(output, @"(?m)^Success(?::|\s|$)")) throw new IOException(output);
    }
}
