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
    private readonly CheckBox _fixedPort = new() { AutoSize = true, Checked = true, Text = "升级后切换到 TCP 调试端口 5555" };
    private readonly Label _portNote = new()
    {
        AutoSize = true, ForeColor = SystemColors.GrayText, MaximumSize = new Size(680, 0),
        Text = "启用 5555 会使用传统 TCP 调试。重启后是否保持开启由设备固件决定。"
    };
    private readonly DataGridView _grid = new()
    {
        Dock = DockStyle.Fill, BackgroundColor = Color.White, RowHeadersVisible = false,
        AllowUserToAddRows = false, AllowUserToDeleteRows = false, AllowUserToResizeRows = false,
        AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill, SelectionMode = DataGridViewSelectionMode.FullRowSelect
    };
    private readonly Button _next = new() { AutoSize = true, MinimumSize = new Size(108, 34) };
    private readonly Button _secondary = new() { AutoSize = true, MinimumSize = new Size(108, 34) };
    private readonly Button _selectAll = new() { AutoSize = true, MinimumSize = new Size(85, 34), Text = "全选可升级设备" };
    private readonly Button _pair = new() { AutoSize = true, Text = "无线配对" };
    private readonly Button _export = new() { AutoSize = true, Text = "导出日志" };
    private readonly Button _guide = new() { AutoSize = true, MinimumSize = new Size(125, 34), Text = "查看图文说明" };
    private readonly System.Windows.Forms.Timer _detectionTimer = new() { Interval = 8_000 };
    private IReadOnlyList<Device> _detected = Array.Empty<Device>();
    private Task<IReadOnlyList<Device>>? _activeDiscovery;
    private string _initialConnection = "○  正在检测无线调试连接…";
    private bool _detecting;
    private UpdateFile? _apk;
    private int _page;
    private bool _busy;
    private bool _closing;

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

        _grid.Columns.Add(new DataGridViewCheckBoxColumn { HeaderText = "选择", FillWeight = 35, SortMode = DataGridViewColumnSortMode.NotSortable });
        foreach (var (name, weight) in new[] { ("LinkHub", 70), ("IP 和端口", 115), ("版本比对", 116), ("状态", 185) })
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
        buttons.Controls.AddRange([_next, _secondary, _selectAll, _guide, _export, _pair]);
        _pair.Click += async (_, _) =>
        {
            using var dialog = new ConnectionDialog();
            if (dialog.ShowDialog(this) != DialogResult.OK) return;
            _pair.Enabled = false;
            try
            {
                await _adb.PairAsync(dialog.Endpoint, dialog.Code, _lifetime.Token);
                Diagnostics.Record(dialog.Endpoint, "Pairing OK");
                if (!_closing) MessageBox.Show(this, "配对成功，请等待自动检测。");
            }
            catch (Exception)
            {
                Diagnostics.Record(dialog.Endpoint, "Pairing failed");
                if (!_closing) MessageBox.Show(this, "配对失败，请检查配对端口和六位配对码。");
            }
            finally { if (!_closing) _pair.Enabled = true; }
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
                _status.Text = "升级正在进行，请等候结果。";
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
        _download.Text = _apk is null ? "○  下载升级文件" : $"✓  下载升级文件（版本 {_apk.Version}）";
        _connected.Text = _page == 0 ? _initialConnection
            : selected.Length == 0 ? "○  连接设备调试端口" : $"✓  连接设备调试端口（{selected.Length} 台）";
        _versions.Text = selected.Length switch
        {
            0 => "○  版本对比通过",
            1 => $"✓  版本对比通过（{_apk?.Version} > {((Device)selected[0].Tag!).Version}）",
            _ => $"✓  版本对比通过（{selected.Length} 台，各设备版本见表格）"
        };
        _next.Enabled = !_busy && _apk is not null && (_page == 0 ? _detected.Count > 0 : selected.Length > 0);
    }

    private void RefreshPage()
    {
        _grid.Visible = _page > 0;
        _grid.ReadOnly = _page >= 2;
        _grid.Columns[0].Visible = _page == 1;
        _fixedPort.Visible = _portNote.Visible = _page == 1;
        _connected.Visible = _page <= 1;
        _versions.Visible = _page == 1;
        _guide.Visible = _pair.Visible = _page == 0;
        _download.Visible = _page <= 1;
        _selectAll.Visible = _page == 1;
        _selectAll.Enabled = !_busy;
        _secondary.Visible = _page <= 1;
        _secondary.Text = _page == 0 ? "重新下载" : "重新扫描";
        _secondary.Enabled = !_busy;
        _next.Text = _page switch { 0 => "继续", 1 => "下一步 · 升级", 2 => "升级中", _ => "关闭" };
        _next.Enabled = _page == 3;
        _message.Text = _page switch
        {
            0 => "让电脑和 LinkHub 连接同一局域网。\n在 LinkHub 的「设置 → 关于平板电脑」中，连续点按「版本号」7 次。\n返回「设置 → 系统 → 开发者选项」，开启「无线调试」。",
            1 => "确认设备 IP 和端口，勾选要升级的设备。",
            2 => "请保持 LinkHub 和电脑的网络连接。",
            _ => "查看各台 LinkHub 的升级结果。"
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
        if (_closing || _page != 0 || _detecting) return;
        _detecting = true;
        try
        {
            var devices = await FindDevicesAsync();
            if (_closing || _page != 0) return;
            _detected = devices;
            _initialConnection = devices.Count switch
            {
                0 => "○  未找到设备，工具将自动重试。首次连接可点击「无线配对」。",
                1 => $"✓  已连接 {devices[0].Model} · {devices[0].Endpoint}",
                _ => $"✓  已连接 {devices.Count} 台 LinkHub"
            };
        }
        catch (Exception) when (_closing) { }
        catch (Exception ex)
        {
            Diagnostics.Record("ADB", ex.Message);
            if (_page != 0) return;
            _detected = Array.Empty<Device>();
            _initialConnection = "○  无线调试检测失败，工具会自动重试";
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

    private async Task DownloadAsync()
    {
        if (_busy) return;
        _busy = true;
        _apk = null;
        _status.Text = "正在比对本地缓存和服务器上的升级文件…";
        Meter(null, "正在检查升级文件");
        RefreshPage();
        try
        {
            var progress = new Progress<Transfer>(p =>
            {
                if (_closing || !_busy || _page != 0) return;
                string amount = $"{p.Bytes / 1048576d:N1} MB";
                Meter(p.Percent, p.Percent is int percent ? $"下载 {percent}%   ·   {amount}" : $"已下载 {amount}");
                _status.Text = p.Percent is null ? "服务器未提供文件总大小。" : "正在下载升级文件…";
            });
            var apk = await UpdateFile.DownloadAsync(progress, _lifetime.Token);
            if (_closing) return;
            _apk = apk;
            Diagnostics.Record("APK", $"{apk.Version} SHA256={apk.Sha256}");
            Meter(100, apk.Reused ? "缓存已验证 100%" : "下载 100%");
            _status.Text = apk.Reused
                ? "本地 APK 与云端一致，已使用缓存。无线调试开启后点击继续。"
                : "下载完成，升级文件已保存到 Cache。无线调试开启后点击继续。";
        }
        catch (Exception ex) when (!_closing)
        {
            Diagnostics.Record("APK", ex.Message);
            _status.Text = Short(ex switch
            {
                UnauthorizedAccessException => "无法写入软件目录下的 Cache。请把整套软件解压到可写目录后重试。",
                OperationCanceledException => "检查或下载超时，请重试。",
                _ => ex.Message
            });
            Meter(0, "升级文件尚未就绪");
        }
        catch (Exception) when (_closing) { }
        finally
        {
            _busy = false;
            if (!_closing) RefreshPage();
        }
    }

    private async Task DiscoverAsync()
    {
        if (_busy || _apk is null) return;
        _page = 1;
        _busy = true;
        _grid.Rows.Clear();
        _status.Text = "正在发现无线 ADB 设备并读取已安装版本…";
        Meter(null, "正在扫描");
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
                Meter(100, "升级文件已下载");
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
                eligible ? "可以升级" : "当前版本已达到或高于升级包");
            var row = _grid.Rows[index];
            row.Tag = device;
            row.Cells[0].ReadOnly = !eligible;
        }
        _status.Text = devices.Count == 0
            ? "未发现可直连的 LinkHub。请检查无线调试、设备授权和局域网隔离设置。"
            : $"发现 {devices.Count} 台 LinkHub。";
        Meter(100, "升级文件已就绪");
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
        _status.Text = $"正在升级 {rows.Length} 台设备…";
        Meter(0, "升级 0%");
        await Task.WhenAll(rows.Select(UpgradeOneAsync));
        limiter.Dispose();
        _busy = false;
        _page = 3;
        Meter(100, "处理完成 100%");
        _status.Text = $"版本验证通过 {succeeded} 台（其中 {warnings} 台有提示），失败 {rows.Length - succeeded} 台。";
        RefreshPage();

        async Task UpgradeOneAsync(DataGridViewRow row, int index)
        {
            row.Cells[4].Value = "等待升级";
            await limiter.WaitAsync();
            try
            {
                var device = (Device)row.Tag!;
                string activity = "正在连接";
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
                        Meter(total, $"升级 {total}%");
                    }
                });
                string? warning = await _adb.UpgradeAsync(device, apk, fixedPort, progress, stage, _lifetime.Token);
                ++succeeded;
                if (warning is not null) ++warnings;
                row.Cells[4].Value = warning ?? "✓ 升级成功，已打开 App";
                row.Cells[4].Style.ForeColor = warning is null ? Color.DarkGreen : Color.DarkGoldenrod;
            }
            catch (Exception ex)
            {
                row.Cells[4].Value = ex.Message.Contains("INSTALL_FAILED_INSUFFICIENT_STORAGE", StringComparison.Ordinal)
                    ? "失败：设备可用安装空间不足。"
                    : "失败：" + Short(ex.Message);
                row.Cells[4].Style.ForeColor = Color.DarkRed;
            }
            finally
            {
                Diagnostics.Record(((Device)row.Tag!).Endpoint, row.Cells[4].Value?.ToString());
                percentages[index] = 100;
                int total = (int)percentages.Average();
                Meter(total, $"升级 {total}%");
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
