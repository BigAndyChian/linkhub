using System.ComponentModel;
using System.Diagnostics;

namespace LinkHubAppManager;

public sealed class MainForm : Form
{
    private readonly UserSettings _settings;
    private readonly ComboBox _language = new() { DropDownStyle = ComboBoxStyle.DropDownList, Width = 178 };
    private LocalizedControls _localized = null!;
    private bool _changingLanguage;
    private sealed record LanguageChoice(string Code, string Label) { public override string ToString() => Label; }
    private readonly AdbClient _adb = new();
    private readonly MetadataStore _metadata = new(MetadataStore.FindDataDirectory());
    private readonly ComboBox _devices = new() { DropDownStyle = ComboBoxStyle.DropDownList, Width = 475 };
    private readonly TextBox _host = new() { PlaceholderText = L10n.T("设备 IP 或主机名"), Width = 225 };
    private readonly NumericUpDown _port = new() { Minimum = 1, Maximum = 65535, Value = 5555, Width = 80 };
    private readonly TextBox _search = new() { PlaceholderText = L10n.T("搜索应用名、用途或包名"), Width = 260 };
    private readonly ComboBox _filter = new() { DropDownStyle = ComboBoxStyle.DropDownList, Width = 125 };
    private readonly CheckBox _labels = new() { Text = L10n.T("读取真实应用名"), Checked = true, AutoSize = true, Margin = new(12, 8, 4, 0) };
    private readonly Button _find = Btn(L10n.T("刷新设备")), _read = Btn(L10n.T("读取应用")), _connect = Btn(L10n.T("连接")), _disconnect = Btn(L10n.T("断开网络")), _install = Btn(L10n.T("安装 APK…")), _uninstall = Btn(L10n.T("卸载所选")), _edit = Btn(L10n.T("编辑说明…")), _cancel = Btn(L10n.T("取消操作"));
    private readonly Button _screenshot = Btn(L10n.T("截屏并保存 PNG")), _screenshotFolder = Btn(L10n.T("截图目录…"));
    private readonly ToolTip _toolTip = new();
    private readonly DataGridView _grid = new() { Dock = DockStyle.Fill, ReadOnly = true, AutoGenerateColumns = false, AllowUserToAddRows = false, AllowUserToDeleteRows = false, AllowUserToOrderColumns = true, SelectionMode = DataGridViewSelectionMode.FullRowSelect, MultiSelect = false, RowHeadersVisible = false, BackgroundColor = Color.White, BorderStyle = BorderStyle.None, AutoSizeRowsMode = DataGridViewAutoSizeRowsMode.None, RowTemplate = { Height = 32 } };
    private readonly TextBox _details = new() { Dock = DockStyle.Fill, ReadOnly = true, Multiline = true, BorderStyle = BorderStyle.None, BackColor = Color.FromArgb(244, 247, 250) };
    private readonly TextBox _log = new() { Dock = DockStyle.Fill, ReadOnly = true, Multiline = true, ScrollBars = ScrollBars.Vertical, BackColor = Color.White, BorderStyle = BorderStyle.FixedSingle };
    private readonly ToolStripStatusLabel _status = new(L10n.T("就绪")) { Spring = true, TextAlign = ContentAlignment.MiddleLeft };
    private readonly ToolStripProgressBar _progress = new() { Style = ProgressBarStyle.Marquee, Visible = false };
    private readonly List<Control> _actions = [];
    private List<AndroidApp> _apps = [];
    private string? _loadedSerial;
    private string _fingerprint = "", _locale = "en";
    private string _sort = nameof(AndroidApp.Bytes);
    private bool _descending = true;
    private CancellationTokenSource? _operation;
    private AndroidApp? Selected => _grid.CurrentRow?.DataBoundItem as AndroidApp;

    public MainForm(UserSettings settings)
    {
        _settings = settings;
        Text = L10n.ProductName;
        Icon = AppBranding.CreateIcon();
        Font = new Font("Microsoft YaHei UI", 9F);
        Size = new(1320, 880); MinimumSize = new(1080, 690); StartPosition = FormStartPosition.CenterScreen;
        BackColor = Color.FromArgb(244, 247, 250);
        var root = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 1, RowCount = 7, Padding = new(16) };
        root.RowStyles.Add(new(SizeType.Absolute, 68)); root.RowStyles.Add(new(SizeType.Absolute, 90)); root.RowStyles.Add(new(SizeType.Absolute, 78));
        root.RowStyles.Add(new(SizeType.Percent, 100)); root.RowStyles.Add(new(SizeType.Absolute, 58)); root.RowStyles.Add(new(SizeType.Absolute, 108)); root.RowStyles.Add(new(SizeType.Absolute, 28));
        Controls.Add(root);
        var heading = new Panel { Dock = DockStyle.Fill };
        heading.Controls.Add(new Label { Text = "LinkHub App Manager", Font = new Font(Font.FontFamily, 21, FontStyle.Bold), AutoSize = true, Location = new(0, 0), ForeColor = Color.FromArgb(25, 50, 85) });
        heading.Controls.Add(new Label { Text = L10n.T("通过 USB 或网络管理 Android 应用  ·  容量为 APK 文件合计，不含数据与缓存"), AutoSize = true, Location = new(2, 43), ForeColor = Color.DimGray });
        var languagePanel = new FlowLayoutPanel { Dock = DockStyle.Right, Width = 295, WrapContents = false, Padding = new(0, 8, 0, 0) };
        languagePanel.Controls.Add(new Label { Text = "语言 / Language", AutoSize = true, Margin = new(0, 6, 8, 0) });
        _language.Items.AddRange([new LanguageChoice("system", "跟随系统 / System"), new LanguageChoice("zh-CN", "简体中文"), new LanguageChoice("en", "English")]);
        _language.SelectedIndex = _settings.Language switch { "zh-CN" => 1, "en" => 2, _ => 0 };
        languagePanel.Controls.Add(_language); heading.Controls.Add(languagePanel); languagePanel.BringToFront();
        root.Controls.Add(heading, 0, 0);
        var connections = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 1, RowCount = 2 };
        connections.RowStyles.Add(new(SizeType.Percent, 50)); connections.RowStyles.Add(new(SizeType.Percent, 50));
        var deviceRow = Flow(); deviceRow.Controls.Add(Caption(L10n.T("当前设备"))); deviceRow.Controls.Add(_devices); deviceRow.Controls.Add(_find); deviceRow.Controls.Add(_read); deviceRow.Controls.Add(_disconnect);
        var networkRow = Flow(); networkRow.Controls.Add(Caption(L10n.T("网络 ADB"))); networkRow.Controls.Add(_host); networkRow.Controls.Add(Caption(L10n.T("端口"), 42)); networkRow.Controls.Add(_port); networkRow.Controls.Add(_connect);
        networkRow.Controls.Add(new Label { Text = L10n.T("刷新会自动查找 mDNS 无线调试端口和本地网络 5555；也可手动填写 IP 与端口"), AutoSize = true, Margin = new(14, 8, 0, 0), ForeColor = Color.DimGray });
        connections.Controls.Add(deviceRow, 0, 0); connections.Controls.Add(networkRow, 0, 1); root.Controls.Add(connections, 0, 1);
        var toolbar = Flow(); toolbar.WrapContents = true; toolbar.AutoScroll = true; _filter.Items.AddRange([L10n.T("全部应用"), L10n.T("系统应用"), L10n.T("用户应用")]); _filter.SelectedIndex = 0;
        toolbar.Controls.Add(_search); toolbar.Controls.Add(_filter); toolbar.Controls.Add(_install); toolbar.Controls.Add(_uninstall); toolbar.Controls.Add(_edit); toolbar.Controls.Add(_screenshot); toolbar.Controls.Add(_screenshotFolder); toolbar.Controls.Add(_labels); toolbar.Controls.Add(_cancel);
        root.Controls.Add(toolbar, 0, 2);
        AddColumn(nameof(AndroidApp.Name), L10n.T("应用名称"), 180);
        AddColumn(nameof(AndroidApp.Purpose), L10n.T("应用用途"), 270, true);
        AddColumn(nameof(AndroidApp.Package), L10n.T("包名"), 280);
        AddColumn(nameof(AndroidApp.SizeMB), L10n.T("大小（MB）"), 115);
        _grid.Columns[nameof(AndroidApp.SizeMB)]!.DefaultCellStyle.Format = "N2";
        _grid.Columns[nameof(AndroidApp.SizeMB)]!.DefaultCellStyle.NullValue = L10n.T("未知");
        _grid.Columns[nameof(AndroidApp.SizeMB)]!.DefaultCellStyle.Alignment = DataGridViewContentAlignment.MiddleRight;
        AddColumn(nameof(AndroidApp.Type), L10n.T("类型"), 90);
        AddColumn(nameof(AndroidApp.Removable), L10n.T("是否可删除 / 方式"), 175);
        _grid.EnableHeadersVisualStyles = false;
        _grid.ColumnHeadersDefaultCellStyle.BackColor = Color.FromArgb(230, 237, 246);
        _grid.ColumnHeadersHeight = 38;
        _grid.ColumnHeadersDefaultCellStyle.WrapMode = DataGridViewTriState.False;
        _grid.AlternatingRowsDefaultCellStyle.BackColor = Color.FromArgb(249, 251, 254);
        _grid.DefaultCellStyle.SelectionBackColor = Color.FromArgb(213, 230, 250);
        _grid.DefaultCellStyle.SelectionForeColor = Color.FromArgb(20, 40, 65);
        root.Controls.Add(_grid, 0, 3);
        root.Controls.Add(_details, 0, 4); root.Controls.Add(_log, 0, 5);
        var status = new StatusStrip { Dock = DockStyle.Fill, SizingGrip = false, BackColor = BackColor };
        status.Items.Add(_status); status.Items.Add(_progress); root.Controls.Add(status, 0, 6);
        _actions.AddRange([_devices, _find, _read, _connect, _disconnect, _host, _port, _install, _uninstall, _edit, _screenshot, _screenshotFolder, _labels, _language]);
        UpdateScreenshotFolderToolTip();
        _cancel.Enabled = false;
        _adb.Log = Log;
        _find.Click += async (_, _) => await RunAsync(L10n.T("正在查找设备…"), FindDevicesAsync);
        _read.Click += async (_, _) => await RunAsync(L10n.T("正在读取应用…"), ct => ReadAppsAsync(CurrentDevice(), ct));
        _connect.Click += async (_, _) => await RunAsync(L10n.T("正在连接网络设备…"), async ct =>
        {
            var endpoint = AdbClient.Endpoint(_host.Text, (int)_port.Value);
            Log(await _adb.ConnectAsync(endpoint, ct));
            await FindDevicesAsync(ct, endpoint);
        });
        _disconnect.Click += async (_, _) => await RunAsync(L10n.T("正在断开网络连接…"), async ct =>
        {
            var device = _devices.SelectedItem as AndroidDevice ?? throw new InvalidOperationException(L10n.T("请先选择网络设备。"));
            if (!device.Serial.Contains(':')) throw new InvalidOperationException(L10n.T("USB 连接请拔出 USB 线；此按钮只断开网络 ADB。"));
            Log(await _adb.TextAsync(["disconnect", device.Serial], ct));
            await FindDevicesAsync(ct);
        });
        _install.Click += async (_, _) => await InstallAsync();
        _uninstall.Click += async (_, _) => await UninstallAsync();
        _edit.Click += (_, _) => EditNote();
        _screenshot.Click += async (_, _) => await CaptureScreenshotAsync();
        _screenshotFolder.Click += (_, _) => ChooseScreenshotFolder();
        _cancel.Click += (_, _) => _operation?.Cancel();
        _search.TextChanged += (_, _) => { if (!_changingLanguage) BindApps(); }; _filter.SelectedIndexChanged += (_, _) => { if (!_changingLanguage) BindApps(); };
        _grid.SelectionChanged += (_, _) => ShowDetails();
        _grid.CellDoubleClick += (_, e) => { if (e.RowIndex >= 0 && _operation is null) EditNote(); };
        _grid.ColumnHeaderMouseClick += (_, e) =>
        {
            string property = _grid.Columns[e.ColumnIndex].DataPropertyName;
            if (property == nameof(AndroidApp.SizeMB)) property = nameof(AndroidApp.Bytes);
            _descending = _sort == property ? !_descending : property == nameof(AndroidApp.Bytes);
            _sort = property; BindApps();
        };
        _devices.SelectedIndexChanged += (_, _) =>
        {
            if (!_changingLanguage && (_devices.SelectedItem as AndroidDevice)?.Serial != _loadedSerial) { _apps = []; _loadedSerial = null; BindApps(); }
        };
        FormClosing += (_, e) =>
        {
            if (_operation is null) return;
            if (ConfirmDialog.Ask(this, L10n.T("操作未完成"), L10n.T("当前操作还在运行。停止并关闭？已提交到设备的安装或卸载不能自动撤销。")) != DialogResult.Yes) { e.Cancel = true; return; }
            _operation.Cancel();
        };
        Shown += async (_, _) => await RunAsync(L10n.T("正在查找设备…"), async ct =>
        {
            if (_metadata.Warning.Length > 0) Log(_metadata.Warning);
            Log(L10n.T("说明和缓存目录：") + _metadata.DirectoryPath);
            Log(L10n.T("截图保存目录：") + _settings.EffectiveScreenshotDirectory);
            await FindDevicesAsync(ct);
            if (_devices.Items.Count == 1 && (_devices.SelectedItem as AndroidDevice)?.State == "device") await ReadAppsAsync(CurrentDevice(), ct);
        });
        _localized = new LocalizedControls(this);
        UpdateLanguage();
        _language.SelectedIndexChanged += (_, _) =>
        {
            if (_changingLanguage || _language.SelectedItem is not LanguageChoice choice) return;
            try
            {
                _settings.Language = choice.Code; _settings.Save(_metadata.DirectoryPath);
                L10n.Select(choice.Code); UpdateLanguage();
            }
            catch (Exception ex) { MessageBox.Show(this, L10n.T("语言设置保存失败：") + ex.Message, L10n.ProductName); }
        };
    }
    private void UpdateLanguage()
    {
        _changingLanguage = true;
        try
        {
            _localized.Apply();
            _grid.Columns[nameof(AndroidApp.SizeMB)]!.DefaultCellStyle.NullValue = L10n.T("未知");
            var selected = _devices.SelectedItem;
            var devices = _devices.Items.Cast<object>().ToArray();
            _devices.Items.Clear(); _devices.Items.AddRange(devices); _devices.SelectedItem = selected;
            foreach (var app in _apps) _metadata.Apply(app, MetadataStore.CacheKey(_fingerprint, app, _locale));
        }
        finally { _changingLanguage = false; }
        BindApps();
    }
    private static Button Btn(string text) => new() { Text = text, AutoSize = true, Height = 30, Margin = new(5, 2, 3, 2), Padding = new(8, 2, 8, 2) };
    private static FlowLayoutPanel Flow() => new() { Dock = DockStyle.Fill, FlowDirection = FlowDirection.LeftToRight, WrapContents = false, Margin = Padding.Empty, Padding = new(0, 3, 0, 0) };
    private static Label Caption(string text, int width = 75) => new() { Text = text, Width = width, Margin = new(0, 7, 5, 0) };
    private void AddColumn(string property, string text, int width, bool fill = false) => _grid.Columns.Add(new DataGridViewTextBoxColumn { DataPropertyName = property, Name = property, HeaderText = text, Width = width, MinimumWidth = fill ? 200 : 70, AutoSizeMode = fill ? DataGridViewAutoSizeColumnMode.Fill : DataGridViewAutoSizeColumnMode.None, SortMode = DataGridViewColumnSortMode.Programmatic });
    private string CurrentDevice()
    {
        var device = _devices.SelectedItem as AndroidDevice ?? throw new InvalidOperationException(L10n.T("请连接设备，然后点击“刷新设备”。"));
        if (device.State != "device") throw new InvalidOperationException(device.State == "unauthorized" ? L10n.T("请在 Android 设备上同意 USB 调试授权，再刷新设备。") : L10n.T("设备不在线，请检查连接后重试。"));
        return device.Serial;
    }
    private async Task RunAsync(string status, Func<CancellationToken, Task> action)
    {
        if (_operation is not null) return;
        using var cts = new CancellationTokenSource(); _operation = cts;
        foreach (var control in _actions) control.Enabled = false;
        _cancel.Enabled = true; _progress.Visible = true; _status.Text = status;
        try { await action(cts.Token); _status.Text = L10n.T("操作完成"); }
        catch (OperationCanceledException) { Log(L10n.T("已取消。若安装/卸载已经提交，请刷新列表核实设备状态。")); _status.Text = L10n.T("已取消"); }
        catch (Exception ex) { Log(L10n.T("失败：") + ex.Message); _status.Text = L10n.T("操作失败，请查看下方记录"); if (!IsDisposed) MessageBox.Show(this, ex.Message, L10n.T("操作失败"), MessageBoxButtons.OK, MessageBoxIcon.Error); }
        finally
        {
            _operation = null;
            if (!IsDisposed) { foreach (var control in _actions) control.Enabled = true; _cancel.Enabled = false; _progress.Visible = false; }
        }
    }
    private async Task FindDevicesAsync(CancellationToken ct) => await FindDevicesAsync(ct, null);
    private async Task FindDevicesAsync(CancellationToken ct, string? preferred)
    {
        preferred ??= (_devices.SelectedItem as AndroidDevice)?.Serial;
        await _adb.DiscoverNetworkDevicesAsync(ct);
        var devices = await _adb.DevicesAsync(ct);
        _devices.Items.Clear(); _devices.Items.AddRange(devices.Cast<object>().ToArray());
        var chosen = devices.FirstOrDefault(d => d.Serial == preferred) ?? (devices.Count == 1 ? devices[0] : null);
        if (chosen is not null) _devices.SelectedItem = chosen;
        else { _apps = []; _loadedSerial = null; BindApps(); }
        Log(devices.Count == 0 ? L10n.T("未找到 ADB 设备。检查 USB 驱动与授权，或确认设备和电脑在同一局域网且已开启无线调试。非标准端口可手动填写 IP 和端口。") : L10n.F("发现 {0} 台设备。", devices.Count) + (devices.Count > 1 && chosen is null ? L10n.T("请选择目标设备后读取应用。") : ""));
    }
    private async Task ReadAppsAsync(string serial, CancellationToken ct)
    {
        _status.Text = L10n.T("读取用户 0 的应用、APK 路径与大小…");
        var apps = await _adb.AppsAsync(serial, ct);
        _fingerprint = await _adb.ShellAsync(serial, "getprop ro.build.fingerprint", ct);
        _locale = await _adb.ShellAsync(serial, "getprop persist.sys.locale", ct);
        if (string.IsNullOrWhiteSpace(_locale)) _locale = "en";
        foreach (var app in apps) _metadata.Apply(app, MetadataStore.CacheKey(_fingerprint, app, _locale));
        _apps = apps; _loadedSerial = serial; BindApps();
        Log(L10n.F("已读取 {0} 个包，系统包 {1}，用户包 {2}；容量为 base/split APK 合计。卸载是否获准以设备实际返回为准。", apps.Count, apps.Count(a => a.IsSystem), apps.Count(a => !a.IsSystem)));
        if (!_labels.Checked) return;
        var reader = new ApkLabelReader(_adb);
        using var gate = new SemaphoreSlim(2);
        int completed = 0, actual = 0, fallback = 0;
        try
        {
            await Task.WhenAll(apps.Select(async app =>
            {
                await gate.WaitAsync(ct);
                try
                {
                    string key = MetadataStore.CacheKey(_fingerprint, app, _locale);
                    if (!_metadata.HasLabel(key))
                    {
                        var file = app.Files.FirstOrDefault(f => f.Path.EndsWith("/base.apk")) ?? app.Files.FirstOrDefault();
                        string? label = file is not null ? await reader.ReadAsync(serial, file, _locale, ct) : null;
                        _metadata.SetLabel(key, label?.Trim() ?? "");
                    }
                    _metadata.Apply(app, key);
                    if (app.NameSourceKey == "APK 标签") actual++; else fallback++;
                }
                catch (OperationCanceledException) { throw; }
                catch (Exception ex) { fallback++; Log(L10n.F("名称回退 {0}：{1}", app.Package, ex.Message)); }
                finally
                {
                    completed++; gate.Release();
                    if (!IsDisposed) _status.Text = L10n.F("读取应用名 {0}/{1}；可随时取消，已读列表会保留", completed, apps.Count);
                }
            }));
        }
        finally { _metadata.SaveLabels(); }
        Log(L10n.F("应用名读取完成：APK 标签 {0}，映射/自定义/包名回退 {1}。用途来自内置说明或自定义备注。", actual, fallback));
        BindApps();
    }
    private void BindApps()
    {
        if (IsDisposed) return;
        string? selected = Selected?.Package;
        string search = _search.Text.Trim();
        IEnumerable<AndroidApp> rows = _apps.Where(a => (_filter.SelectedIndex != 1 || a.IsSystem) && (_filter.SelectedIndex != 2 || !a.IsSystem));
        if (search.Length > 0) rows = rows.Where(a => a.Name.Contains(search, StringComparison.OrdinalIgnoreCase) || a.Package.Contains(search, StringComparison.OrdinalIgnoreCase) || a.Purpose.Contains(search, StringComparison.OrdinalIgnoreCase));
        Func<AndroidApp, IComparable?> key = _sort switch { nameof(AndroidApp.Name) => a => a.Name, nameof(AndroidApp.Package) => a => a.Package, nameof(AndroidApp.Purpose) => a => a.Purpose, nameof(AndroidApp.Type) => a => a.Type, nameof(AndroidApp.Removable) => a => a.Removable, _ => a => a.Bytes ?? -1 };
        var list = (_descending ? rows.OrderByDescending(key) : rows.OrderBy(key)).ThenBy(a => a.Package).ToList();
        _grid.DataSource = new BindingList<AndroidApp>(list);
        foreach (DataGridViewColumn c in _grid.Columns) c.HeaderCell.SortGlyphDirection = SortOrder.None;
        string sortColumn = _sort == nameof(AndroidApp.Bytes) ? nameof(AndroidApp.SizeMB) : _sort;
        if (_grid.Columns.Contains(sortColumn)) _grid.Columns[sortColumn]!.HeaderCell.SortGlyphDirection = _descending ? SortOrder.Descending : SortOrder.Ascending;
        if (selected is not null) foreach (DataGridViewRow row in _grid.Rows) if ((row.DataBoundItem as AndroidApp)?.Package == selected) { _grid.CurrentCell = row.Cells[0]; break; }
        _status.Text = L10n.F("显示 {0} / {1} 个包 · APK 合计 {2:N2} MB · 用户 0", list.Count, _apps.Count, _apps.Sum(a => a.Bytes ?? 0) / 1_000_000d);
        ShowDetails();
    }
    private void ShowDetails()
    {
        var app = Selected;
        _details.Text = app is null ? "" : L10n.F("{0}  ·  {1}  ·  名称来源：{2}  ·  APK 文件：{3}\r\n", app.Package, app.Type, app.NameSource, app.Files.Count) + string.Join("; ", app.Files.Select(f => f.Path));
    }
    private async Task InstallAsync()
    {
        if (_operation is not null) return;
        string serial;
        try { serial = CurrentDevice(); } catch (Exception ex) { MessageBox.Show(this, ex.Message); return; }
        using var dialog = new OpenFileDialog { Filter = "Android APK (*.apk)|*.apk", Title = L10n.T("选择要安装的 APK"), CheckFileExists = true, Multiselect = false };
        if (dialog.ShowDialog(this) != DialogResult.OK) return;
        if (ConfirmDialog.Ask(this, L10n.T("确认安装"), L10n.F("设备：{0}\nAPK：{1}\n\n安装或覆盖更新此 APK？同签名更新会保留应用数据；版本降级或签名不匹配会返回失败。", serial, dialog.FileName)) != DialogResult.Yes) return;
        await RunAsync(L10n.T("正在安装 APK…"), async ct => { Log(await _adb.InstallAsync(serial, dialog.FileName, ct)); await ReadAppsAsync(serial, ct); });
    }
    private async Task UninstallAsync()
    {
        if (_operation is not null || Selected is not AndroidApp app) return;
        string serial;
        try { serial = CurrentDevice(); if (serial != _loadedSerial) throw new InvalidOperationException(L10n.T("请先读取当前设备的应用。")); } catch (Exception ex) { MessageBox.Show(this, ex.Message); return; }
        string warning = app.IsSystem
            ? L10n.T("这是系统应用。将仅对 Android 用户 0 卸载，系统分区中的 APK 保留。\n该用户的应用数据会删除。系统功能可能依赖此包，卸载后可能异常。")
            : L10n.T("将卸载此应用及其应用数据。");
        string question = L10n.F("设备：{0}\n应用：{1}\n包名：{2}\n\n{3}\n\n确定卸载吗？", serial, app.Name, app.Package, warning);
        if (ConfirmDialog.Ask(this, L10n.T("确认卸载"), question) != DialogResult.Yes) return;
        await RunAsync(L10n.T("正在卸载…"), async ct => { Log(await _adb.UninstallAsync(serial, app, ct)); await ReadAppsAsync(serial, ct); });
    }
    private async Task CaptureScreenshotAsync()
    {
        if (_operation is not null) return;
        string serial;
        try { serial = CurrentDevice(); }
        catch (Exception ex) { MessageBox.Show(this, ex.Message); return; }
        var device = _devices.SelectedItem as AndroidDevice;
        string directory = _settings.EffectiveScreenshotDirectory;
        await RunAsync(L10n.T("正在截取设备屏幕…"), async ct =>
        {
            byte[] png = await _adb.CaptureScreenPngAsync(serial, ct);
            Directory.CreateDirectory(directory);
            string path = Path.Combine(directory, ScreenshotService.CreateFileName(device?.Model ?? "Android"));
            await Task.Run(() => ScreenshotService.SavePng(png, path), ct);
            Log(L10n.F("已保存截图：{0}", path));
        });
    }
    private void ChooseScreenshotFolder()
    {
        string current = _settings.EffectiveScreenshotDirectory;
        string initial = Directory.Exists(current) ? current : AppContext.BaseDirectory;
        using var dialog = new FolderBrowserDialog
        {
            Description = L10n.T("选择截图保存目录"),
            UseDescriptionForTitle = true,
            ShowNewFolderButton = true,
            SelectedPath = initial
        };
        if (dialog.ShowDialog(this) != DialogResult.OK) return;
        string previous = _settings.ScreenshotDirectory;
        try
        {
            _settings.ScreenshotDirectory = Path.GetFullPath(dialog.SelectedPath);
            _settings.Save(_metadata.DirectoryPath);
            UpdateScreenshotFolderToolTip();
            Log(L10n.T("截图目录已保存：") + _settings.EffectiveScreenshotDirectory);
        }
        catch (Exception ex)
        {
            _settings.ScreenshotDirectory = previous;
            UpdateScreenshotFolderToolTip();
            Log(L10n.T("截图目录保存失败：") + ex.Message);
            MessageBox.Show(this, ex.Message, L10n.T("操作失败"), MessageBoxButtons.OK, MessageBoxIcon.Error);
        }
    }
    private void UpdateScreenshotFolderToolTip() => _toolTip.SetToolTip(_screenshotFolder, _settings.EffectiveScreenshotDirectory);
    private void EditNote()
    {
        if (Selected is not AndroidApp app || _operation is not null) return;
        using var dialog = new NoteDialog(app, _metadata.Note(app.Package));
        if (dialog.ShowDialog(this) != DialogResult.OK) return;
        try { _metadata.SetNote(app.Package, dialog.Note); _metadata.Apply(app, MetadataStore.CacheKey(_fingerprint, app, _locale)); BindApps(); Log(L10n.T("已保存本地应用说明：") + app.Package); }
        catch (Exception ex) { MessageBox.Show(this, L10n.T("保存说明失败：") + ex.Message); }
    }
    private void Log(string message)
    {
        if (InvokeRequired)
        {
            try { BeginInvoke(new Action<string>(Log), message); } catch (InvalidOperationException) { }
            return;
        }
        string line = $"[{DateTime.Now:HH:mm:ss}] {message}\r\n";
        if (!IsDisposed) { if (_log.TextLength > 180000) _log.Clear(); _log.AppendText(line); }
        try { Directory.CreateDirectory(_metadata.DirectoryPath); File.AppendAllText(Path.Combine(_metadata.DirectoryPath, "operations.log"), $"{DateTime.Now:yyyy-MM-dd} {line}"); } catch { }
    }
}

internal sealed class NoteDialog : Form
{
    private readonly TextBox _name = new() { Dock = DockStyle.Fill };
    private readonly TextBox _purpose = new() { Dock = DockStyle.Fill, Multiline = true, MaxLength = 2000 };
    public UserNote Note => new(_name.Text.Trim(), _purpose.Text.Trim());
    public NoteDialog(AndroidApp app, UserNote? note)
    {
        Icon = AppBranding.CreateIcon();
        Text = L10n.T("编辑本地说明"); Font = new("Microsoft YaHei UI", 9); Size = new(630, 340); MinimumSize = Size; StartPosition = FormStartPosition.CenterParent;
        var layout = new TableLayoutPanel { Dock = DockStyle.Fill, Padding = new(16), RowCount = 6, ColumnCount = 1 };
        layout.RowStyles.Add(new(SizeType.Absolute, 32)); layout.RowStyles.Add(new(SizeType.Absolute, 26)); layout.RowStyles.Add(new(SizeType.Absolute, 34)); layout.RowStyles.Add(new(SizeType.Absolute, 26)); layout.RowStyles.Add(new(SizeType.Percent, 100)); layout.RowStyles.Add(new(SizeType.Absolute, 42));
        layout.Controls.Add(new Label { Text = app.Package, AutoSize = true }, 0, 0);
        layout.Controls.Add(new Label { Text = L10n.T("自定义名称（留空使用 APK 标签 / 内置名称）"), AutoSize = true }, 0, 1); layout.Controls.Add(_name, 0, 2);
        layout.Controls.Add(new Label { Text = L10n.T("用途备注（留空使用内置说明）"), AutoSize = true }, 0, 3); layout.Controls.Add(_purpose, 0, 4);
        _name.Text = note?.Name ?? ""; _purpose.Text = note?.Purpose ?? "";
        var buttons = new FlowLayoutPanel { Dock = DockStyle.Fill, FlowDirection = FlowDirection.RightToLeft };
        var save = new Button { Text = L10n.T("保存"), DialogResult = DialogResult.OK, AutoSize = true }; var cancel = new Button { Text = L10n.T("取消"), DialogResult = DialogResult.Cancel, AutoSize = true };
        buttons.Controls.Add(save); buttons.Controls.Add(cancel); layout.Controls.Add(buttons, 0, 5); Controls.Add(layout); AcceptButton = save; CancelButton = cancel;
    }
}
