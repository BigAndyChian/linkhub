using System.Globalization;

namespace LinkHubUpdater;

internal sealed class UpdaterForm : Form
{
    private readonly Adb _adb = new();
    private readonly CancellationTokenSource _lifetime = new();
    private readonly Label _title = new() { AutoSize = true, Font = new Font("Segoe UI", 22, FontStyle.Bold) };
    private readonly Label _message = new() { AutoSize = true, MaximumSize = new Size(680, 0) };
    private readonly Label _status = new() { AutoSize = true, MaximumSize = new Size(680, 0) };
    private readonly Label _download = new() { AutoSize = true };
    private readonly Label _connected = new() { AutoSize = true };
    private readonly Label _versions = new() { AutoSize = true, MaximumSize = new Size(680, 0) };
    private readonly ProgressBar _bar = new() { Dock = DockStyle.Top, Height = 16 };
    private readonly Label _meter = new() { AutoSize = true };
    private readonly CheckBox _fixedPort = new() { AutoSize = true, Checked = true, Text = L("升级后切换到 TCP 调试端口 5555", "Switch to TCP debugging on port 5555 after updating") };
    private readonly Label _portNote = new()
    {
        AutoSize = true, ForeColor = SystemColors.GrayText, MaximumSize = new Size(680, 0),
        Text = L("启用 5555 会使用传统 TCP 调试。重启后是否保持开启由设备固件决定。", "Port 5555 uses legacy TCP debugging. Persistence after a reboot depends on the firmware.")
    };
    private readonly DataGridView _grid = new()
    {
        Dock = DockStyle.Fill, BackgroundColor = Color.White, RowHeadersVisible = false,
        AllowUserToAddRows = false, AllowUserToDeleteRows = false, AllowUserToResizeRows = false,
        AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill, SelectionMode = DataGridViewSelectionMode.FullRowSelect
    };
    private readonly Button _next = new() { AutoSize = true, MinimumSize = new Size(108, 34) };
    private readonly Button _secondary = new() { AutoSize = true, MinimumSize = new Size(108, 34) };
    private readonly Button _selectAll = new() { AutoSize = true, MinimumSize = new Size(85, 34), Text = L("全选可升级设备", "Select eligible") };
    private readonly Button _pair = new() { AutoSize = true, Text = L("无线配对", "Pair") };
    private readonly Button _export = new() { AutoSize = true, Text = L("导出日志", "Export log") };
    private readonly Button _guide = new() { AutoSize = true, MinimumSize = new Size(125, 34), Text = L("查看图文说明", "Setup guide") };
    private readonly System.Windows.Forms.Timer _detectionTimer = new() { Interval = 8_000 };
    private IReadOnlyList<Device> _detected = Array.Empty<Device>();
    private Task<IReadOnlyList<Device>>? _activeDiscovery;
    private string _initialConnection = L("○  正在检测无线调试连接…", "○  Checking wireless debugging…");
    private bool _detecting;
    private UpdateFile? _apk;
    private int _page;
    private bool _busy;
    private bool _closing;
    private bool _manualMode;
    private CancellationTokenSource? _downloadSource;
    private readonly Button _local = new() { AutoSize = true, Text = L("本地 APK", "Local APK") };
    private readonly Button _manual = new() { AutoSize = true, Text = L("手动连接", "Connect") };

    public UpdaterForm()
    {
        Text = $"LinkHub Updater {typeof(UpdaterForm).Assembly.GetName().Version?.ToString(3)}";
        Icon = Icon.ExtractAssociatedIcon(Application.ExecutablePath);
        Font = new Font("Microsoft YaHei UI", 10f);
        ClientSize = new Size(740, 530);
        MinimumSize = new Size(710, 520);
        StartPosition = FormStartPosition.CenterScreen;
        BackColor = Color.FromArgb(246, 248, 251);
        ForeColor = Color.FromArgb(25, 46, 75);

        _grid.Columns.Add(new DataGridViewCheckBoxColumn { HeaderText = L("选择", "Select"), FillWeight = 35, SortMode = DataGridViewColumnSortMode.NotSortable });
        foreach (var (name, weight) in new[] { ("LinkHub", 70), (L("IP 和端口", "IP and port"), 115), (L("版本比对", "Versions"), 116), (L("状态", "Status"), 185) })
            _grid.Columns.Add(new DataGridViewTextBoxColumn { HeaderText = name, FillWeight = weight, ReadOnly = true, SortMode = DataGridViewColumnSortMode.NotSortable });
        _grid.CurrentCellDirtyStateChanged += (_, _) =>
        {
            if (_grid.IsCurrentCellDirty) _grid.CommitEdit(DataGridViewDataErrorContexts.Commit);
        };
        _grid.CellValueChanged += (_, _) => RefreshChecks();
        _grid.CellToolTipTextNeeded += (_, e) =>
        {
            if (e.RowIndex >= 0 && e.ColumnIndex == 4)
                e.ToolTipText = _grid.Rows[e.RowIndex].Cells[4].Value?.ToString();
        };

        var layout = new TableLayoutPanel
        {
            Dock = DockStyle.Fill, Padding = new Padding(24, 16, 24, 12), ColumnCount = 1, RowCount = 7
        };
        for (int i = 0; i < 5; i++) layout.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        layout.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        layout.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        layout.Controls.Add(_title, 0, 0);
        layout.Controls.Add(_message, 0, 1);
        var checks = Stack(_download, _connected, _versions);
        var options = Stack(_fixedPort, _portNote);
        var progress = Stack(_bar, _meter, _status);
        layout.Controls.Add(checks, 0, 2);
        layout.Controls.Add(options, 0, 3);
        layout.Controls.Add(progress, 0, 4);
        layout.Controls.Add(_grid, 0, 5);
        var buttons = new FlowLayoutPanel { Dock = DockStyle.Fill, AutoSize = true, FlowDirection = FlowDirection.RightToLeft };
        // Keep the extra actions on a second line on narrower windows.
        layout.SizeChanged += (_, _) => buttons.MaximumSize = new Size(Math.Max(1, layout.ClientSize.Width - layout.Padding.Horizontal - buttons.Margin.Horizontal), 0);
        buttons.Controls.AddRange([_next, _secondary, _selectAll, _guide, _export, _pair, _manual, _local]);
        _local.Click += async (_, _) =>
        {
            using var dialog = new OpenFileDialog { Filter = "Android APK|*.apk" };
            if (dialog.ShowDialog(this) != DialogResult.OK) return;
            if (MessageBox.Show(this, L("请仅选择来源可信的 LinkHub APK。继续加载所选文件？", "Only load LinkHub APKs from a trusted source. Continue with this file?"),
                Text, MessageBoxButtons.OKCancel) != DialogResult.OK) return;
            await DownloadAsync(dialog.FileName);
        };
        _manual.Click += async (_, _) =>
        {
            using var dialog = new ConnectionDialog(false);
            if (dialog.ShowDialog(this) != DialogResult.OK || _closing) return;
            _manualMode = true;
            _manual.Enabled = _pair.Enabled = false;
            _detected = [];
            _initialConnection = L("正在连接指定设备…", "Connecting to the selected device…");
            RefreshChecks();
            try
            {
                var device = await _adb.IdentifyAsync(dialog.Endpoint, _lifetime.Token);
                _detected = [device];
                _initialConnection = $"✓  {device.Model} · {device.Endpoint}";
            }
            catch (Exception ex)
            {
                _manualMode = false;
                Diagnostics.Record(dialog.Endpoint, ex.Message);
                if (!_closing) MessageBox.Show(this, Short(ex.Message));
                _initialConnection = L("手动连接失败，正在恢复自动检测。", "Connection failed. Resuming automatic detection.");
            }
            finally
            {
                if (!_closing) { _manual.Enabled = _pair.Enabled = true; RefreshChecks(); }
            }
        };
        _pair.Click += async (_, _) =>
        {
            using var dialog = new ConnectionDialog();
            if (dialog.ShowDialog(this) != DialogResult.OK) return;
            _pair.Enabled = _manual.Enabled = false;
            _manualMode = false;
            _detected = [];
            RefreshChecks();
            try
            {
                await _adb.PairAsync(dialog.Endpoint, dialog.Code, _lifetime.Token);
                Diagnostics.Record(dialog.Endpoint, "Pairing OK");
                if (!_closing) MessageBox.Show(this, L("配对成功，请等待自动检测。", "Paired. Wait for automatic detection."));
            }
            catch (Exception)
            {
                Diagnostics.Record(dialog.Endpoint, "Pairing failed");
                if (!_closing) MessageBox.Show(this, L("配对失败，请检查配对端口和六位配对码。", "Pairing failed. Check the pairing port and six-digit code."));
            }
            finally { if (!_closing) { _pair.Enabled = _manual.Enabled = true; RefreshChecks(); } }
        };
        _export.Click += (_, _) =>
        {
            using var dialog = new SaveFileDialog { FileName = $"LinkHub-{DateTime.Now:yyyyMMdd-HHmmss}.log", Filter = "Log|*.log" };
            if (dialog.ShowDialog(this) != DialogResult.OK) return;
            try { File.WriteAllLines(dialog.FileName, Diagnostics.Snapshot()); }
            catch (Exception ex) { MessageBox.Show(this, ex.Message); }
        };
        Diagnostics.Record("Updater", Application.ProductVersion);
        layout.Controls.Add(buttons, 0, 6);
        Controls.Add(layout);

        _title.Text = "LinkHub Updater";
        _title.Margin = new Padding(3, 0, 3, 8);
        _message.Margin = new Padding(3, 0, 3, 8);
        _selectAll.Click += (_, _) =>
        {
            foreach (DataGridViewRow row in _grid.Rows)
                if (!row.Cells[0].ReadOnly) row.Cells[0].Value = true;
        };
        _next.Click += async (_, _) =>
        {
            if (_page == 0 && _apk is not null && _detected.Count > 0)
            {
                _detectionTimer.Stop();
                _page = 1;
                ShowDevices(_detected);
                RefreshPage();
            }
            else if (_page == 1 && Selected().Length > 0) await UpgradeAsync();
            else if (_page == 3) Close();
        };
        _secondary.Click += async (_, _) =>
        {
            if (_page == 0) await DownloadAsync();
            else if (_page == 1) await DiscoverAsync();
        };
        _guide.Click += (_, _) =>
        {
            using var guide = new SetupGuide();
            guide.ShowDialog(this);
        };
        _detectionTimer.Tick += async (_, _) => await DetectOnWelcomeAsync();
        Shown += async (_, _) =>
        {
            _detectionTimer.Start();
            await Task.WhenAll(DownloadAsync(), DetectOnWelcomeAsync());
        };
        FormClosed += (_, _) => _detectionTimer.Dispose();
        FormClosing += (_, e) =>
        {
            if (_busy && _page == 2)
            {
                e.Cancel = true;
                _status.Text = L("升级正在进行，请等候结果。", "Update in progress. Please wait.");
                return;
            }
            _closing = true;
            _detectionTimer.Stop();
            _lifetime.Cancel();
        };
        RefreshPage();
    }

    private static TableLayoutPanel Stack(params Control[] controls)
    {
        var panel = new TableLayoutPanel { Dock = DockStyle.Fill, AutoSize = true, ColumnCount = 1, RowCount = controls.Length };
        for (int i = 0; i < controls.Length; i++)
        {
            panel.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            panel.Controls.Add(controls[i], 0, i);
        }
        return panel;
    }

    private DataGridViewRow[] Selected() => _grid.Rows.Cast<DataGridViewRow>()
        .Where(row => row.Cells[0].Value is true && row.Tag is Device).ToArray();

    private void RefreshChecks()
    {
        if (_page >= 2) return;
        var selected = Selected();
        _download.Text = _apk is null ? L("○  准备升级文件", "○  Prepare update") : L($"✓  升级文件（版本 {_apk.Version}）", $"✓  Update ready (version {_apk.Version})");
        _connected.Text = _page == 0 ? _initialConnection
            : selected.Length == 0 ? L("○  连接设备调试端口", "○  Connect devices") : L($"✓  连接设备调试端口（{selected.Length} 台）", $"✓  Connected devices ({selected.Length})");
        _versions.Text = selected.Length switch
        {
            0 => L("○  版本对比通过", "○  Check versions"),
            1 => L($"✓  版本对比通过（{_apk?.Version} > {((Device)selected[0].Tag!).Version}）", $"✓  Version check passed ({_apk?.Version} > {((Device)selected[0].Tag!).Version})"),
            _ => L($"✓  版本对比通过（{selected.Length} 台，各设备版本见表格）", $"✓  Version check passed for {selected.Length} devices. See the table for details.")
        };
        _next.Enabled = !_busy && _pair.Enabled && _apk is not null && (_page == 0 ? _detected.Count > 0 : selected.Length > 0);
    }

    private void RefreshPage()
    {
        _grid.Visible = _page > 0;
        _grid.ReadOnly = _page >= 2;
        _grid.Columns[0].Visible = _page == 1;
        _fixedPort.Visible = _portNote.Visible = _page == 1;
        _connected.Visible = _page <= 1;
        _versions.Visible = _page == 1;
        _local.Visible = _manual.Visible = _guide.Visible = _pair.Visible = _page == 0;
        _download.Visible = _page <= 1;
        _selectAll.Visible = _page == 1;
        _selectAll.Enabled = !_busy;
        _secondary.Visible = _page <= 1;
        _secondary.Text = _page == 0 ? L("重新下载", "Download again") : L("重新扫描", "Rescan");
        _secondary.Enabled = !_busy;
        _next.Text = _page switch { 0 => L("继续", "Continue"), 1 => L("下一步 · 升级", "Update"), 2 => L("升级中", "Updating"), _ => L("关闭", "Close") };
        _next.Enabled = _page == 3;
        _message.Text = _page switch
        {
            0 => L("让电脑和 LinkHub 连接同一局域网。\n在 LinkHub 的「设置 → 关于平板电脑」中，连续点按「版本号」7 次。\n返回「设置 → 系统 → 开发者选项」，开启「无线调试」。", "Connect your PC and LinkHub to the same local network.\nOn LinkHub, go to Settings → About tablet and tap Build number seven times.\nOpen Settings → System → Developer options and turn on Wireless debugging."),
            1 => L("确认设备 IP 和端口，勾选要升级的设备。", "Check the IP addresses and ports. Select devices to update."),
            2 => L("请保持 LinkHub 和电脑的网络连接。", "Keep your PC and LinkHub connected to the network."),
            _ => L("查看各台 LinkHub 的升级结果。", "Review the result for each LinkHub.")
        };
        RefreshChecks();
    }

    private Task<IReadOnlyList<Device>> FindDevicesAsync()
    {
        if (_activeDiscovery is { IsCompleted: false }) return _activeDiscovery;
        return _activeDiscovery = _adb.DiscoverAsync(_lifetime.Token);
    }

    private async Task DetectOnWelcomeAsync()
    {
        if (_manualMode || _closing || _page != 0 || _detecting) return;
        _detecting = true;
        try
        {
            var devices = await FindDevicesAsync();
            if (_manualMode || _closing || _page != 0) return;
            _detected = devices;
            _initialConnection = devices.Count switch
            {
                0 => L("○  未找到设备，工具将自动重试。首次连接可点击「无线配对」。", "○  No devices found. Retrying automatically. For a new connection, click Pair."),
                1 => L($"✓  已连接 {devices[0].Model} · {devices[0].Endpoint}", $"✓  Connected to {devices[0].Model} · {devices[0].Endpoint}"),
                _ => L($"✓  已连接 {devices.Count} 台 LinkHub", $"✓  Connected devices ({devices.Count})")
            };
        }
        catch (Exception) when (_closing) { }
        catch (Exception ex)
        {
            Diagnostics.Record("ADB", ex.Message);
            if (_manualMode || _page != 0) return;
            _detected = Array.Empty<Device>();
            _initialConnection = L("○  无线调试检测失败，工具会自动重试", "○  Wireless detection failed. Retrying automatically.");
        }
        finally
        {
            _detecting = false;
            if (!_closing && _page == 0) RefreshChecks();
        }
    }

    private void Meter(int? value, string label)
    {
        _bar.Style = value is null ? ProgressBarStyle.Marquee : ProgressBarStyle.Continuous;
        if (value is int number) _bar.Value = number;
        _meter.Text = label;
    }

    private async Task DownloadAsync(string? localPath = null)
    {
        _downloadSource?.Cancel();
        using var operation = CancellationTokenSource.CreateLinkedTokenSource(_lifetime.Token);
        _downloadSource = operation;
        _local.Enabled = localPath == null;
        _busy = true;
        _apk = null;
        _status.Text = localPath != null ? L("正在检查本地 APK…", "Checking local APK…") : L("正在比对本地缓存和服务器上的升级文件…", "Comparing the cached APK with the server…");
        Meter(null, L("正在检查升级文件", "Checking update"));
        RefreshPage();
        try
        {
            var progress = new Progress<Transfer>(p =>
            {
                if (operation != _downloadSource || _closing || !_busy || _page != 0) return;
                string amount = $"{p.Bytes / 1048576d:N1} MB";
                Meter(p.Percent, p.Percent is int percent ? L($"下载 {percent}%   ·   {amount}", $"Downloading {percent}%   ·   {amount}") : L($"已下载 {amount}", $"Downloaded {amount}"));
                _status.Text = p.Percent is null ? L("服务器未提供文件总大小。", "The server did not report a file size.") : L("正在下载升级文件…", "Downloading update…");
            });
            var apk = localPath == null
                ? await UpdateFile.DownloadAsync(progress, operation.Token)
                : await UpdateFile.LoadLocalAsync(localPath, operation.Token);
            if (_closing || operation != _downloadSource) return;
            _apk = apk;
            Diagnostics.Record("APK", $"{apk.Version} SHA256={apk.Sha256}");
            Meter(100, localPath != null ? L("本地 APK 已加载", "Local APK loaded") : apk.Reused ? L("缓存已验证 100%", "Cache verified 100%") : L("下载 100%", "Downloaded 100%"));
            _status.Text = localPath != null ? $"SHA-256  {apk.Sha256}" : apk.Reused
                ? L("本地 APK 与云端一致，已使用缓存。无线调试开启后点击继续。", "The cached APK matches the server. Enable wireless debugging and click Continue.")
                : L("下载完成，升级文件已保存到 Cache。无线调试开启后点击继续。", "APK saved to Cache. Enable wireless debugging and click Continue.");
        }
        catch (Exception ex) when (!_closing)
        {
            if (operation != _downloadSource) return;
            Diagnostics.Record("APK", ex.Message);
            _status.Text = Short(ex switch
            {
                UnauthorizedAccessException when localPath != null => L("无法读取所选 APK，请检查文件权限。", "Cannot read this APK. Check file permissions."),
                UnauthorizedAccessException => L("无法写入软件目录下的 Cache。请把整套软件解压到可写目录后重试。", "Cannot write to Cache. Extract the entire ZIP to a writable folder and try again."),
                OperationCanceledException => L("检查或下载超时，请重试。", "Request timed out. Try again."),
                _ => ex.Message
            });
            Meter(0, L("升级文件尚未就绪", "Update file unavailable"));
        }
        catch (Exception) when (_closing) { }
        finally
        {
            if (_downloadSource == operation)
            {
                _downloadSource = null;
                _busy = false;
                if (!_closing) { _local.Enabled = true; RefreshPage(); }
            }
        }
    }

    private async Task DiscoverAsync()
    {
        if (_busy || _apk is null) return;
        _manualMode = false;
        _page = 1;
        _busy = true;
        _grid.Rows.Clear();
        _status.Text = L("正在发现无线 ADB 设备并读取已安装版本…", "Finding wireless ADB devices and reading installed versions…");
        Meter(null, L("正在扫描", "Scanning"));
        RefreshPage();
        try
        {
            var devices = await FindDevicesAsync();
            if (_closing) return;
            ShowDevices(devices);
        }
        catch (Exception ex) when (!_closing) { Diagnostics.Record("ADB", ex.Message); _status.Text = Short(ex.Message); }
        catch (Exception) when (_closing) { }
        finally
        {
            _busy = false;
            if (!_closing)
            {
                Meter(100, L("升级文件已就绪", "Update ready"));
                RefreshPage();
            }
        }
    }

    private void ShowDevices(IReadOnlyList<Device> devices)
    {
        if (_apk is not { } apk) return;
        _grid.Rows.Clear();
        foreach (var device in devices)
        {
            Diagnostics.Record(device.Endpoint, $"{device.Model} v{device.Version}");
            bool eligible = apk.Version > device.Version;
            string comparison = eligible ? ">" : apk.Version == device.Version ? "=" : "<";
            int index = _grid.Rows.Add(devices.Count == 1 && eligible, device.Model, device.Endpoint,
                $"{apk.Version} {comparison} {device.Version}",
                eligible ? L("可以升级", "Ready to update") : L("当前版本已达到或高于升级包", "Already up to date or newer"));
            var row = _grid.Rows[index];
            row.Tag = device;
            row.Cells[0].ReadOnly = !eligible;
        }
        _status.Text = devices.Count == 0
            ? L("未发现可直连的 LinkHub。请检查无线调试、设备授权和局域网隔离设置。", "No reachable LinkHub found. Check wireless debugging, device authorization and network isolation.")
            : L($"发现 {devices.Count} 台 LinkHub。", $"Devices found ({devices.Count})");
        Meter(100, L("升级文件已就绪", "Update ready"));
    }

    private async Task UpgradeAsync()
    {
        if (_busy || _apk is not { } apk) return;
        var rows = Selected();
        if (rows.Length == 0) return;
        bool fixedPort = _fixedPort.Checked;
        _page = 2;
        _busy = true;
        _grid.CurrentCell = null;
        foreach (DataGridViewRow row in _grid.Rows) row.Visible = rows.Contains(row);
        RefreshPage();
        var percentages = new int[rows.Length];
        int succeeded = 0;
        int warnings = 0;
        var limiter = new SemaphoreSlim(3);
        _status.Text = L($"正在升级 {rows.Length} 台设备…", $"Updating {rows.Length} device(s)…");
        Meter(0, L("升级 0%", "Updating 0%"));
        await Task.WhenAll(rows.Select(UpgradeOneAsync));
        limiter.Dispose();
        _busy = false;
        _page = 3;
        Meter(100, L("处理完成 100%", "Complete 100%"));
        _status.Text = L($"版本验证通过 {succeeded} 台（其中 {warnings} 台有提示），失败 {rows.Length - succeeded} 台。", $"Verified {succeeded}, including {warnings} with warnings. Failed {rows.Length - succeeded}.");
        RefreshPage();

        async Task UpgradeOneAsync(DataGridViewRow row, int index)
        {
            row.Cells[4].Value = L("等待升级", "Queued");
            await limiter.WaitAsync();
            try
            {
                var device = (Device)row.Tag!;
                string activity = L("正在连接", "Connecting");
                row.Cells[4].Value = activity;
                var stage = new Progress<string>(value =>
                {
                    activity = value;
                    Diagnostics.Record(device.Endpoint, value);
                    if (percentages[index] < 100) row.Cells[4].Value = $"{activity} · {percentages[index]}%";
                });
                var progress = new Progress<int>(value =>
                {
                    if (percentages[index] >= 100 || value == 100) return;
                    percentages[index] = Math.Max(value, percentages[index]);
                    if (_page == 2)
                    {
                        row.Cells[4].Value = $"{activity} · {percentages[index]}%";
                        int total = (int)percentages.Average();
                        Meter(total, L($"升级 {total}%", $"Updating {total}%"));
                    }
                });
                string? warning = await _adb.UpgradeAsync(device, apk, fixedPort, progress, stage, _lifetime.Token);
                ++succeeded;
                if (warning is not null) ++warnings;
                row.Cells[4].Value = warning ?? L("✓ 升级成功，已打开 App", "✓ Updated and launched");
                row.Cells[4].Style.ForeColor = warning is null ? Color.DarkGreen : Color.DarkGoldenrod;
            }
            catch (Exception ex)
            {
                row.Cells[4].Value = ex.Message.Contains("INSTALL_FAILED_INSUFFICIENT_STORAGE", StringComparison.Ordinal)
                    ? L("失败：设备可用安装空间不足。", "Failed – insufficient device storage.")
                    : L("失败：", "Failed – ") + Short(ex.Message);
                row.Cells[4].Style.ForeColor = Color.DarkRed;
            }
            finally
            {
                Diagnostics.Record(((Device)row.Tag!).Endpoint, row.Cells[4].Value?.ToString());
                percentages[index] = 100;
                int total = (int)percentages.Average();
                Meter(total, L($"升级 {total}%", $"Updating {total}%"));
                limiter.Release();
            }
        }
    }

    private static string Short(string text)
    {
        text = text.Trim();
        return text.Length > 320 ? text[..320] + "…" : text;
    }
}
