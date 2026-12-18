using System.Globalization;

namespace LinkHubUpdater;

internal sealed partial class UpdaterForm : Form
{
    private readonly Adb _adb = new();
    private readonly CancellationTokenSource _lifetime = new();
    private readonly Label _title = new() { AutoSize = true, Font = new Font("Segoe UI", 24, FontStyle.Bold), ForeColor = UiTheme.Text };
    private readonly Label _versionBadge = new() { AutoSize = true, BackColor = UiTheme.AccentSoft, ForeColor = UiTheme.Accent, Padding = new Padding(8, 4, 8, 4), Font = new Font("Segoe UI", 9, FontStyle.Bold) };
    private readonly PictureBox _brandIcon = new() { Size = new Size(38, 38), SizeMode = PictureBoxSizeMode.Zoom, Margin = new Padding(0, 1, 10, 0) };
    private readonly Label _message = new() { AutoSize = true, MaximumSize = new Size(790, 0), ForeColor = UiTheme.Muted };
    private readonly Label _status = new() { AutoSize = true, MaximumSize = new Size(790, 0), ForeColor = UiTheme.Muted };
    private readonly Label _download = new() { AutoSize = true, ForeColor = UiTheme.Text };
    private readonly Label _connected = new() { AutoSize = true, ForeColor = UiTheme.Text };
    private readonly Label _versions = new() { AutoSize = true, MaximumSize = new Size(790, 0), ForeColor = UiTheme.Text };
    private readonly AccentProgressBar _bar = new() { Dock = DockStyle.Top, Height = 12 };
    private readonly Label _meter = new()
    {
        AutoSize = false, Width = 520, Height = 24, TextAlign = ContentAlignment.MiddleLeft,
        ForeColor = UiTheme.Accent, Font = new Font("Segoe UI", 9, FontStyle.Bold)
    };
    private readonly WorkflowStepper _stepper = new() { Dock = DockStyle.Fill };
    private readonly SurfacePanel _summaryCard = new() { Dock = DockStyle.Fill, AutoSize = true, AutoSizeMode = AutoSizeMode.GrowAndShrink, Margin = new Padding(0, 0, 0, 12) };
    private readonly SurfacePanel _deviceCard = new() { Dock = DockStyle.Fill, Padding = new Padding(6, 10, 6, 10), Margin = new Padding(0) };
    private readonly Label _languageLabel = new() { AutoSize = true, Margin = new Padding(0, 7, 4, 0) };
    private readonly ComboBox _language = new() { DropDownStyle = ComboBoxStyle.DropDownList, Width = 200, Margin = new Padding(0, 1, 2, 0) };
    private static string CleanLabel => L("全新安装（卸载旧版并删除应用数据）", "Clean install (uninstall and delete app data)");
    private static string TermuxPrompt => L("找到旧版本Termux，LinkHub已不需要该服务，是否删除？（若有数据请事先备份）",
        "Old Termux found. LinkHub no longer needs this service. Remove it? Back up your data first.");
    private static string TermuxHeader => L("删除 Termux", "Remove Termux");
    private readonly Label _termuxNote = new() { Text = TermuxPrompt, AutoSize = true, ForeColor = Color.FromArgb(158, 61, 29), Margin = new Padding(3, 5, 3, 2) };
    private readonly DataGridViewCheckBoxColumn _termux = new() { HeaderText = TermuxHeader, FillWeight = 85, SortMode = DataGridViewColumnSortMode.NotSortable };
    private readonly HashSet<string> _removeTermux = new(StringComparer.Ordinal);
    private static string KeyFor(Device d) => string.IsNullOrWhiteSpace(d.Serial) || d.Serial == "unknown" ? d.Endpoint : d.Serial;
    private readonly CheckBox _clean = new() { AutoSize = true, Text = CleanLabel, ForeColor = Color.FromArgb(158, 61, 29), Margin = new Padding(3, 8, 3, 2) };
    private readonly CheckBox _fixedPort = new() { AutoSize = true, Checked = ReadFixedPortPreference(), Text = L("升级后切换到 TCP 调试端口 5555", "Switch to TCP debugging on port 5555 after updating") };
    private readonly Label _portNote = new()
    {
        AutoSize = true, ForeColor = SystemColors.GrayText, MaximumSize = new Size(680, 0),
        Text = L("启用 5555 会使用传统 TCP 调试。重启后是否保持开启由设备固件决定。", "Port 5555 uses legacy TCP debugging. Persistence after a reboot depends on the firmware.")
    };
    private readonly DeviceGrid _grid = new()
    {
        Dock = DockStyle.Fill, BackgroundColor = Color.White, RowHeadersVisible = false,
        AllowUserToAddRows = false, AllowUserToDeleteRows = false, AllowUserToResizeRows = false,
        AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill, SelectionMode = DataGridViewSelectionMode.FullRowSelect
    };
    private readonly FluentButton _next = new() { AutoSize = true, MinimumSize = new Size(108, 34) };
    private readonly FluentButton _secondary = new() { AutoSize = true, MinimumSize = new Size(108, 34) };
    private readonly FluentButton _selectAll = new() { AutoSize = true, MinimumSize = new Size(85, 34), Text = L("全选", "Select all") };
    private readonly FluentButton _guide = new() { AutoSize = true, MinimumSize = new Size(125, 34), Text = L("查看图文说明", "Setup guide") };
    private readonly System.Windows.Forms.Timer _detectionTimer = new() { Interval = 8_000 };
    private IReadOnlyList<Device> _detected = Array.Empty<Device>();
    private Task<IReadOnlyList<Device>>? _activeDiscovery;
    private Func<string> _initialConnection = () => L("○  正在检测无线调试连接…", "○  Checking wireless debugging connections…");
    private bool _detecting;
    private bool _changingLanguage;
    private int _manualConnectionGeneration;
    private UpdateFile? _apk;
    private int _page;
    private bool _busy;
    private bool _closing;
    private CancellationTokenSource? _downloadSource;
    private readonly FluentButton _local = new() { AutoSize = true, Text = L("本地APK安装", "Install local APK") };
    private readonly FluentButton _manual = new() { AutoSize = true, Text = L("手动连接", "Manual connection") };

    public UpdaterForm()
    {
        Text = $"LinkHub Updater {typeof(UpdaterForm).Assembly.GetName().Version?.ToString(3)}";
        Icon = Icon.ExtractAssociatedIcon(Application.ExecutablePath);
        if (Icon is not null) _brandIcon.Image = Icon.ToBitmap();
        Font = UiTheme.CreateBodyFont(10f);
        ClientSize = new Size(1000, 744);
        AutoScroll = true;
        DoubleBuffered = true;
        AutoScaleDimensions = new SizeF(96, 96);
        AutoScaleMode = AutoScaleMode.Dpi;
        StartPosition = FormStartPosition.CenterScreen;
        BackColor = UiTheme.Canvas;
        ForeColor = UiTheme.Text;
        Padding = new Padding(0);
        _language.FlatStyle = FlatStyle.Flat;
        _language.BackColor = Color.White;
        _language.ForeColor = UiTheme.Text;
        _language.Font = UiTheme.CreateBodyFont(9.5f);
        _language.DropDownWidth = 208;
        _fixedPort.FlatStyle = FlatStyle.Flat;
        _fixedPort.ForeColor = UiTheme.Text;
        _fixedPort.Font = UiTheme.CreateBodyFont(10f, FontStyle.Bold);
        _fixedPort.CheckedChanged += (_, _) => SaveFixedPortPreference(_fixedPort.Checked);
        _portNote.ForeColor = UiTheme.Muted;
        _portNote.MaximumSize = new Size(790, 0);
        _title.Margin = new Padding(0, 1, 10, 0);
        _versionBadge.Margin = new Padding(4, 10, 0, 0);

        _grid.Columns.Add(new DataGridViewCheckBoxColumn { HeaderText = L("选择", "Select"), FillWeight = 54, SortMode = DataGridViewColumnSortMode.NotSortable });
        foreach (var (name, weight) in new[] { ("LinkHub", 70), (L("IP 和端口", "IP and port"), 115), (L("版本比对", "Versions"), 116), (L("状态", "Status"), 185) })
            _grid.Columns.Add(new DataGridViewTextBoxColumn { HeaderText = name, FillWeight = weight, ReadOnly = true, SortMode = DataGridViewColumnSortMode.NotSortable });
        _grid.Columns.Add(_termux);
        _termux.HeaderCell.Style.Alignment = _termux.DefaultCellStyle.Alignment = DataGridViewContentAlignment.MiddleCenter;
        _grid.EnableHeadersVisualStyles = false;
        _grid.BorderStyle = BorderStyle.None;
        _grid.CellBorderStyle = DataGridViewCellBorderStyle.SingleHorizontal;
        _grid.ColumnHeadersBorderStyle = DataGridViewHeaderBorderStyle.None;
        _grid.ColumnHeadersHeight = 42;
        _grid.ColumnHeadersHeightSizeMode = DataGridViewColumnHeadersHeightSizeMode.DisableResizing;
        _grid.RowTemplate.Height = 46;
        _grid.RowTemplate.DefaultCellStyle.Padding = new Padding(6, 4, 6, 4);
        _grid.BackgroundColor = Color.White;
        _grid.GridColor = UiTheme.Border;
        _grid.Font = UiTheme.CreateBodyFont(9.5f);
        _grid.DefaultCellStyle.BackColor = Color.White;
        _grid.DefaultCellStyle.ForeColor = UiTheme.Text;
        _grid.DefaultCellStyle.SelectionBackColor = UiTheme.AccentSoft;
        _grid.DefaultCellStyle.SelectionForeColor = UiTheme.Text;
        _grid.DefaultCellStyle.Padding = new Padding(6, 4, 6, 4);
        _grid.AlternatingRowsDefaultCellStyle.BackColor = Color.FromArgb(251, 252, 254);
        _grid.ColumnHeadersDefaultCellStyle.BackColor = Color.FromArgb(246, 248, 251);
        _grid.ColumnHeadersDefaultCellStyle.ForeColor = UiTheme.Text;
        _grid.ColumnHeadersDefaultCellStyle.Font = UiTheme.CreateBodyFont(9f, FontStyle.Bold);
        _grid.ColumnHeadersDefaultCellStyle.SelectionBackColor = Color.FromArgb(246, 248, 251);
        _grid.ColumnHeadersDefaultCellStyle.SelectionForeColor = UiTheme.Muted;
        _grid.RowHeadersBorderStyle = DataGridViewHeaderBorderStyle.None;
        _grid.ColumnHeadersDefaultCellStyle.WrapMode = DataGridViewTriState.False;
        _grid.Columns[0].HeaderCell.Style.Alignment = DataGridViewContentAlignment.MiddleCenter;
        _grid.Columns[0].DefaultCellStyle.Alignment = DataGridViewContentAlignment.MiddleCenter;
        ((DataGridViewCheckBoxColumn)_grid.Columns[0]).FlatStyle = FlatStyle.Flat;
        _grid.CurrentCellDirtyStateChanged += (_, _) =>
        {
            if (_grid.IsCurrentCellDirty) _grid.CommitEdit(DataGridViewDataErrorContexts.Commit);
        };
        _grid.CellValueChanged += (_, e) =>
        {
            if (_changingRows || e.RowIndex < 0) return;
            if (e.ColumnIndex == 0) RefreshChecks();
            if (e.ColumnIndex == _termux.Index && _grid.Rows[e.RowIndex].Tag is Device d)
            {
                if (_grid.Rows[e.RowIndex].Cells[e.ColumnIndex].Value is true) _removeTermux.Add(KeyFor(d));
                else _removeTermux.Remove(KeyFor(d));
            }
        };
        _grid.CellToolTipTextNeeded += (_, e) =>
        {
            if (e.RowIndex >= 0 && e.ColumnIndex == 4)
                e.ToolTipText = _grid.Rows[e.RowIndex].Cells[4].Value?.ToString();
        };

        var layout = new BufferedTable
        {
            Dock = DockStyle.Fill, Padding = new Padding(28, 20, 28, 18), ColumnCount = 1, RowCount = 5,
            BackColor = UiTheme.Canvas
        };
        layout.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        layout.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        layout.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        layout.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        layout.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        var header = new BufferedTable { Dock = DockStyle.Fill, AutoSize = true, ColumnCount = 2, RowCount = 1, Margin = new Padding(0), BackColor = UiTheme.Canvas };
        header.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        header.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
        var brand = new BufferedFlow { AutoSize = true, WrapContents = false, FlowDirection = FlowDirection.LeftToRight, Margin = new Padding(0, 0, 0, 8), BackColor = UiTheme.Canvas };
        brand.Controls.Add(_brandIcon);
        brand.Controls.Add(_title);
        brand.Controls.Add(_versionBadge);
        var languagePicker = new BufferedFlow { AutoSize = true, WrapContents = false, FlowDirection = FlowDirection.LeftToRight, Anchor = AnchorStyles.Right, Margin = new Padding(0, 4, 0, 0), BackColor = UiTheme.Canvas };
        languagePicker.Controls.Add(_languageLabel);
        languagePicker.Controls.Add(_language);
        header.Controls.Add(brand, 0, 0);
        header.Controls.Add(languagePicker, 1, 0);
        layout.Controls.Add(header, 0, 0);

        var summaryLayout = new BufferedTable
        {
            Dock = DockStyle.Fill, AutoSize = true, AutoSizeMode = AutoSizeMode.GrowAndShrink,
            ColumnCount = 1, RowCount = 4, Margin = new Padding(0), BackColor = UiTheme.Surface
        };
        for (int i = 0; i < 4; i++) summaryLayout.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        _message.Margin = new Padding(0, 0, 0, 8);
        var checks = Stack(_download, _connected, _versions);
        var options = Stack(_fixedPort, _portNote, _clean, _termuxNote);
        var progress = Stack(_bar, _meter, _status);
        checks.Margin = new Padding(0, 6, 0, 6);
        options.Margin = new Padding(0, 8, 0, 6);
        progress.Margin = new Padding(0, 10, 0, 0);
        _bar.Margin = new Padding(0, 2, 0, 5);
        _meter.Margin = new Padding(0, 2, 0, 2);
        _status.Margin = new Padding(0, 1, 0, 0);
        summaryLayout.Controls.Add(_message, 0, 0);
        summaryLayout.Controls.Add(checks, 0, 1);
        summaryLayout.Controls.Add(options, 0, 2);
        summaryLayout.Controls.Add(progress, 0, 3);
        _summaryCard.Controls.Add(summaryLayout);
        _deviceCard.Controls.Add(_grid);
        layout.Controls.Add(_stepper, 0, 1);
        layout.Controls.Add(_summaryCard, 0, 2);
        layout.Controls.Add(_deviceCard, 0, 3);
        var buttons = new BufferedFlow { Dock = DockStyle.Fill, AutoSize = true, FlowDirection = FlowDirection.RightToLeft, BackColor = UiTheme.Canvas };
        layout.SizeChanged += (_, _) =>
        {
            int width = Math.Max(1, layout.ClientSize.Width - layout.Padding.Horizontal - buttons.Margin.Horizontal);
            buttons.MaximumSize = new Size(width, 0);
            int wrap = Math.Max(1, width - _summaryCard.Padding.Horizontal - LogicalToDeviceUnits(20));
            foreach (var label in new[] { _message, _connected, _versions, _status, _portNote, _termuxNote })
                label.MaximumSize = new Size(wrap, 0);
        };
        buttons.Controls.AddRange([_next, _secondary, _selectAll, _guide, _manual, _local]);
        _next.Glyph = "\uE72A";
        _manual.Glyph = "\uE710";
        _guide.Glyph = "\uE897";
        _local.Glyph = "\uE8E5";
        _secondary.Glyph = "\uE72C";
        _selectAll.Glyph = "\uE8B3";
        UiTheme.StylePrimary(_next);
        foreach (Button button in new[] { _secondary, _selectAll, _guide, _manual, _local }) UiTheme.StyleSecondary(button);
        buttons.Margin = new Padding(0, 10, 0, 0);
        buttons.Padding = new Padding(0, 2, 0, 0);
        _local.Click += async (_, _) =>
        {
            using var dialog = new OpenFileDialog { Filter = L("Android APK|*.apk", "Android APK|*.apk") };
            if (dialog.ShowDialog(this) != DialogResult.OK) return;
            if (MessageBox.Show(this, L("请仅选择来源可信的 LinkHub APK。继续加载所选文件？", "Only load LinkHub APKs from a trusted source. Continue with this file?"),
                Text, MessageBoxButtons.OKCancel) != DialogResult.OK) return;
            await DownloadAsync(dialog.FileName);
        };
        _manual.Click += async (_, _) => await ConnectManuallyAsync();
        Diagnostics.Record("Updater", Application.ProductVersion);
        layout.Controls.Add(buttons, 0, 4);
        Controls.Add(layout);

        _title.Text = "LinkHub Updater";
        _versionBadge.Text = $"v{typeof(UpdaterForm).Assembly.GetName().Version?.ToString(3)}";
        _stepper.SetLabels(L("升级文件", "Update file"), L("选择设备", "Select devices"), L("升级与验证", "Upgrade & verify"));
        PopulateLanguageOptions();
        _language.SelectedIndexChanged += (_, _) =>
        {
            if (_changingLanguage || _language.SelectedItem is not LanguageOption option) return;
            UiText.SetLanguage(option.Code);
            ApplyLanguage();
        };
        _selectAll.Click += (_, _) =>
        {
            _changingRows = true;
            try
            {
                foreach (DataGridViewRow row in _grid.Rows)
                    if (!row.Cells[0].ReadOnly) row.Cells[0].Value = true;
            }
            finally { _changingRows = false; }
            RefreshChecks();
        };
        _next.Click += async (_, _) =>
        {
            if (_page == 0 && _apk is not null && _detected.Count > 0)
            {
                using var batch = new LayoutBatch(this);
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
        Shown += StartDiscovery;
        FormClosed += (_, _) =>
        {
            _detectionTimer.Dispose();
            _brandIcon.Image?.Dispose();
        };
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
        Load += (_, _) => UpdateWindowLimits();
        DpiChanged += (_, _) => BeginInvoke(UpdateWindowLimits);
    }

    private async void StartDiscovery(object? sender, EventArgs e)
    {
        _detectionTimer.Start();
        await Task.WhenAll(DownloadAsync(), DetectOnWelcomeAsync());
    }

    private bool _changingRows;

    private void UpdateWindowLimits()
    {
        int Px(int value) => LogicalToDeviceUnits(value);
        var area = Screen.FromControl(this).WorkingArea;
        var work = area.Size;
        var header = _grid.ColumnHeadersDefaultCellStyle.Font!;
        foreach (DataGridViewColumn column in _grid.Columns)
        {
            int title = TextRenderer.MeasureText(column.HeaderText, header).Width + Px(24);
            column.MinimumWidth = Math.Max(title, Px(new[] { 78, 105, 160, 138, 190, 105 }[column.Index]));
        }
        _grid.ColumnHeadersHeight = Px(40);
        _grid.RowTemplate.Height = Px(44);
        foreach (DataGridViewRow row in _grid.Rows) row.Height = Px(44);
        _deviceCard.MinimumSize = new Size(0, Px(154));
        int columns = _grid.Columns.Cast<DataGridViewColumn>().Sum(c => c.MinimumWidth);
        int width = Math.Max(Px(940), columns + Px(104));
        if (_page == 0)
        {
            int actions = _next.Parent!.Controls.Cast<Button>().Where(b => b != _selectAll)
                .Sum(b => b.GetPreferredSize(Size.Empty).Width + b.Margin.Horizontal);
            width = Math.Max(width, Math.Min(work.Width - (Width - ClientSize.Width), actions + Px(60)));
        }
        var content = new Size(width, Px(710));
        var outer = SizeFromClientSize(content);
        MinimumSize = new Size(Math.Min(work.Width, outer.Width), Math.Min(work.Height, outer.Height));
        AutoScrollMinSize = content;
        if (WindowState == FormWindowState.Normal)
        {
            Size = new Size(Math.Min(work.Width, Width), Math.Min(work.Height, Height));
            if (Bounds.IntersectsWith(area))
                Location = new Point(Math.Clamp(Left, area.Left, area.Right - Width),
                    Math.Clamp(Top, area.Top, area.Bottom - Height));
        }
    }

    private static TableLayoutPanel Stack(params Control[] controls)
    {
        var panel = new BufferedTable { Dock = DockStyle.Fill, AutoSize = true, ColumnCount = 1, RowCount = controls.Length, BackColor = UiTheme.Surface };
        for (int i = 0; i < controls.Length; i++)
        {
            panel.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            panel.Controls.Add(controls[i], 0, i);
        }
        return panel;
    }

    private DataGridViewRow[] Selected() => _grid.Rows.Cast<DataGridViewRow>()
        .Where(row => row.Cells[0].Value is true && row.Tag is Device).ToArray();

    private void PopulateLanguageOptions()
    {
        _changingLanguage = true;
        try
        {
            _languageLabel.Text = L("语言", "Language");
            _language.Items.Clear();
            _language.Items.Add(new LanguageOption("auto", $"{L("自动", "Automatic")} ({UiText.LanguageName(UiText.SystemLanguageCode)})"));
            foreach (var (code, name) in new[]
            {
                ("en", "English"), ("es", "Español"), ("fr", "Français"), ("de", "Deutsch"),
                ("it", "Italiano"), ("cz", "Čeština"), ("hu", "Magyar"), ("ja", "日本語"),
                ("kr", "한국어"), ("zh-tw", "繁體中文"), ("zh-cn", "简体中文")
            })
                _language.Items.Add(new LanguageOption(code, name));
            _language.DisplayMember = nameof(LanguageOption.Name);
            int selected = Enumerable.Range(0, _language.Items.Count)
                .FirstOrDefault(index => ((LanguageOption)_language.Items[index]!).Code == UiText.LanguageSelection);
            _language.SelectedIndex = selected;
            _language.Enabled = _page != 2;
        }
        finally { _changingLanguage = false; }
    }

    private void ApplyLanguage()
    {
        using var batch = new LayoutBatch(this);
        string status = UiText.TranslateExisting(_status.Text);
        string meter = UiText.TranslateExisting(_meter.Text);
        int progress = _bar.Value;
        bool marquee = _bar.Style == ProgressBarStyle.Marquee;

        Text = $"LinkHub Updater {typeof(UpdaterForm).Assembly.GetName().Version?.ToString(3)}";
        _termuxNote.Text = TermuxPrompt;
        _termux.HeaderText = TermuxHeader;
        _clean.Text = CleanLabel;
        _fixedPort.Text = L("升级后切换到 TCP 调试端口 5555", "Switch to TCP debugging on port 5555 after updating");
        _portNote.Text = L("启用 5555 会使用传统 TCP 调试。重启后是否保持开启由设备固件决定。", "Port 5555 uses legacy TCP debugging. Persistence after a reboot depends on the firmware.");
        _selectAll.Text = L("全选", "Select all");
        _guide.Text = L("查看图文说明", "Setup guide");
        _local.Text = L("本地APK安装", "Install local APK");
        _grid.Columns[0].HeaderText = L("选择", "Select");
        _grid.Columns[2].HeaderText = L("IP 和端口", "IP and port");
        _grid.Columns[3].HeaderText = L("版本比对", "Versions");
        _grid.Columns[4].HeaderText = L("状态", "Status");
        PopulateLanguageOptions();
        RefreshPage();
        UpdateWindowLimits();

        foreach (DataGridViewRow row in _grid.Rows)
            if (row.Cells.Count > 4 && row.Cells[4].Value is string value)
                row.Cells[4].Value = UiText.TranslateExisting(value);
        _status.Text = status;
        Meter(marquee ? null : progress, meter);
        _language.Enabled = _page != 2;
    }

    private sealed record LanguageOption(string Code, string Name);

    private static string FixedPortSettingsPath() => Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "LinkHubUpdater", "fixed-port.txt");

    private static bool ReadFixedPortPreference()
    {
        try
        {
            string path = FixedPortSettingsPath();
            if (!File.Exists(path)) return true;
            return File.ReadAllText(path).Trim() switch
            {
                "false" or "0" => false,
                _ => true
            };
        }
        catch (IOException) { return true; }
        catch (UnauthorizedAccessException) { return true; }
    }

    private static void SaveFixedPortPreference(bool value)
    {
        try
        {
            string path = FixedPortSettingsPath();
            Directory.CreateDirectory(Path.GetDirectoryName(path)!);
            File.WriteAllText(path, value ? "true" : "false");
        }
        catch (IOException) { }
        catch (UnauthorizedAccessException) { }
    }

    private void RefreshChecks()
    {
        if (_page >= 2) return;
        var selected = Selected();
        _download.Text = _apk is null ? L("○  准备升级文件", "○  Prepare update") : LF("✓  升级文件（版本 {0}）", "✓  Update ready (version {0})", _apk.Version);
        int connected = _grid.Rows.Count;
        _connected.Text = _page == 0 ? _initialConnection()
            : connected == 0 ? L("○  连接设备调试端口", "○  Connect devices") : LF("✓  连接设备调试端口（{0} 台）", "✓  Connected devices ({0})", connected);
        _versions.Text = selected.Length switch
        {
            0 => L("○  版本比对", "○  Check versions"),
            1 => LF("✓  版本对比通过（{0} > {1}）", "✓  Version check passed ({0} > {1})", _apk?.Version, ((Device)selected[0].Tag!).Version),
            _ => LF("✓  版本对比通过（{0} 台，各设备版本见表格）", "✓  Version check passed for {0} devices. See the table for details.", selected.Length)
        };
        foreach (var check in new[] { _download, _connected, _versions })
            check.ForeColor = check.Text.StartsWith('✓') ? UiTheme.Success : UiTheme.Muted;
        _language.Enabled = _page != 2;
        _next.Enabled = !_busy && _apk is not null && (_page == 0 ? _detected.Count > 0 : selected.Length > 0);
    }

    private void RefreshPage()
    {
        using var batch = new LayoutBatch(this);
        _deviceCard.Visible = _page > 0;
        _bar.Visible = _meter.Visible = _page != 1;
        _status.Visible = _page != 1 || _status.Text.Length > 0;
        _bar.Parent!.Visible = _page != 1 || _status.Text.Length > 0;
        _grid.Visible = true;
        _grid.ReadOnly = _page >= 2;
        _grid.Columns[0].Visible = _page == 1;
        _termuxNote.Visible = _termux.Visible = _page == 1 && _grid.Rows.Cast<DataGridViewRow>().Any(r => r.Tag is Device { HasTermux: true });
        _clean.Visible = _fixedPort.Visible = _portNote.Visible = _page == 1;
        _connected.Visible = _page <= 1;
        _versions.Visible = _page == 1;
        _local.Visible = _guide.Visible = _page == 0;
        _manual.Visible = _page <= 1;
        _manual.Text = _page == 0 ? L("手动连接", "Manual connection") : L("手动连接设备", "Connect device manually");
        _manual.Enabled = !_busy;
        _download.Visible = _page <= 1;
        _selectAll.Visible = _page == 1;
        _selectAll.Enabled = !_busy;
        _secondary.Visible = _page <= 1;
        _secondary.Text = _page == 0 ? L("重新下载", "Download again") : L("重新扫描", "Rescan");
        _secondary.Enabled = !_busy;
        _next.Glyph = _page switch { 0 => "\uE72A", 1 => "\uE74A", 2 => "\uE895", _ => "\uE73E" };
        _next.Text = _page switch { 0 => L("继续", "Continue"), 1 => L("下一步 · 升级", "Update"), 2 => L("升级中", "Updating"), _ => L("关闭", "Close") };
        if (_page >= 2) _next.Enabled = _page == 3;
        _stepper.SetLabels(L("升级文件", "Update file"), L("选择设备", "Select devices"), L("升级与验证", "Upgrade & verify"));
        _stepper.SetProgress(_page switch { 0 => 0, 1 => 1, _ => 2 }, _page == 3);
        _message.Text = _page switch
        {
            0 => L("让电脑和 LinkHub 连接同一局域网，并开启设备的无线调试。工具会自动发现设备，也可点击「手动连接」填写 IP 和端口。\n如需查看设置方法，点击「查看图文说明」。", "Connect your PC and LinkHub to the same local network and turn on Wireless debugging. The app discovers devices automatically; you can also enter the IP and port manually.\nClick Setup guide for illustrated instructions."),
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
        if (_closing || _page != 0 || _detecting) return;
        _detecting = true;
        int connectionGeneration = _manualConnectionGeneration;
        try
        {
            var devices = await FindDevicesAsync();
            if (_closing || _page != 0) return;
            if (connectionGeneration != _manualConnectionGeneration)
                devices = MergeDevices(_detected, devices);
            _detected = devices;
            _initialConnection = devices.Count switch
            {
                0 => () => L("○  未找到设备，工具将自动重试；也可手动连接。", "○  No devices found. Retrying automatically; manual connection is also available."),
                1 => () => LF("✓  已连接 {0} · {1}", "✓  Connected to {0} · {1}", devices[0].Model, devices[0].Endpoint),
                _ => () => LF("✓  已发现 {0} 台 LinkHub", "✓  LinkHub devices found ({0})", devices.Count)
            };
        }
        catch (Exception) when (_closing) { }
        catch (Exception ex)
        {
            Diagnostics.Record("ADB", ex.Message);
            if (_page == 0)
                _initialConnection = () => L("○  自动发现暂时失败，工具会重试；也可手动连接。", "○  Automatic discovery failed temporarily. Retrying; manual connection is also available.");
        }
        finally
        {
            _detecting = false;
            if (!_closing && _page == 0) RefreshChecks();
        }
    }

    private static IReadOnlyList<Device> MergeDevices(IEnumerable<Device> current, IEnumerable<Device> discovered)
    {
        var devices = discovered.ToDictionary(d => d.Endpoint, StringComparer.OrdinalIgnoreCase);
        foreach (var device in current)
            devices.TryAdd(device.Endpoint, device);
        return devices.Values.OrderBy(d => d.Endpoint, StringComparer.Ordinal).ToArray();
    }

    private void Meter(int? value, string label)
    {
        var style = value is null ? ProgressBarStyle.Marquee : ProgressBarStyle.Continuous;
        if (_bar.Style != style) _bar.Style = style;
        if (value is int number && _bar.Value != number) _bar.Value = number;
        if (!string.Equals(_meter.Text, label, StringComparison.Ordinal)) _meter.Text = label;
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
                Meter(p.Percent, p.Percent is int percent ? LF("下载 {0}%   ·   {1}", "Downloading {0}%   ·   {1}", percent, amount) : LF("已下载 {0}", "Downloaded {0}", amount));
                string status = p.Percent is null ? L("服务器未提供文件总大小。", "The server did not report a file size.") : L("正在下载升级文件…", "Downloading update…");
                if (!string.Equals(_status.Text, status, StringComparison.Ordinal)) _status.Text = status;
            });
            var apk = localPath == null
                ? await UpdateFile.DownloadAsync(progress, operation.Token)
                : await UpdateFile.LoadLocalAsync(localPath, operation.Token);
            if (_closing || operation != _downloadSource) return;
            _apk = apk;
            Diagnostics.Record("APK", $"{apk.Version} SHA256={apk.Sha256}");
            Meter(100, localPath != null ? L("本地 APK 已加载", "Local APK loaded") : apk.Reused ? L("缓存已验证 100%", "Cache verified 100%") : L("下载 100%", "Downloaded 100%"));
            _status.Text = localPath != null ? $"SHA-256  {apk.Sha256}" : apk.Reused
                ? L("本地 APK 与云端一致，已使用缓存。自动发现设备后可点击继续，也可手动连接。", "The cached APK matches the server. Continue after a device is discovered, or connect manually.")
                : L("下载完成，升级文件已保存到 Cache。自动发现设备后可点击继续，也可手动连接。", "APK saved to Cache. Continue after a device is discovered, or connect manually.");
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

    private async Task ConnectManuallyAsync()
    {
        if (_busy || _page > 1 || _closing) return;
        using var dialog = new ConnectionDialog();
        if (dialog.ShowDialog(this) != DialogResult.OK || _closing) return;

        var previouslySelected = Selected().Select(row => ((Device)row.Tag!).Endpoint)
            .ToHashSet(StringComparer.OrdinalIgnoreCase);
        string previousMeter = _meter.Text;
        int previousProgress = _bar.Value;
        bool previousMarquee = _bar.Style == ProgressBarStyle.Marquee;
        bool connected = false;
        _busy = true;
        _manual.Enabled = false;
        _initialConnection = () => L("正在连接指定设备…", "Connecting to the specified device…");
        _status.Text = _initialConnection();
        Meter(null, L("正在连接", "Connecting"));
        RefreshPage();
        try
        {
            var device = await _adb.IdentifyAsync(dialog.Endpoint, _lifetime.Token);
            var devices = _detected.ToList();
            int existing = devices.FindIndex(d => string.Equals(d.Endpoint, device.Endpoint, StringComparison.OrdinalIgnoreCase));
            if (existing >= 0) devices[existing] = device;
            else devices.Add(device);
            _detected = devices;
            _manualConnectionGeneration++;
            _initialConnection = () => LF("✓  已手动连接 {0} 台设备", "✓  Manually connected devices ({0})", devices.Count);
            Diagnostics.Record(device.Endpoint, $"{device.Model} v{device.Version}");
            if (_page == 1) ShowDevices(_detected, previouslySelected);
            connected = true;
        }
        catch (Exception ex) when (!_closing)
        {
            Diagnostics.Record(dialog.Endpoint, ex.Message);
            _initialConnection = () => L("手动连接失败，请检查 IP、端口和设备授权。", "Manual connection failed. Check the IP, port and device authorization.");
            _status.Text = Short(ex.Message);
            MessageBox.Show(this, Short(ex.Message));
        }
        catch (Exception) when (_closing) { }
        finally
        {
            _busy = false;
            if (!_closing)
            {
                _manual.Enabled = true;
                if (connected)
                    Meter(_apk is null ? 0 : 100, _apk is null ? L("等待升级文件", "Waiting for update") : L("升级文件已就绪", "Update ready"));
                else
                    Meter(previousMarquee ? null : previousProgress, previousMeter);
                RefreshPage();
            }
        }
    }

    private async Task DiscoverAsync()
    {
        if (_busy || _apk is null || _closing) return;
        string previousMeter = _meter.Text;
        int previousProgress = _bar.Value;
        bool previousMarquee = _bar.Style == ProgressBarStyle.Marquee;
        bool discovered = false;
        _busy = true;
        _status.Text = L("正在自动发现设备并读取已安装版本…", "Discovering devices and reading installed versions…");
        Meter(null, L("正在扫描", "Scanning"));
        RefreshPage();
        try
        {
            var devices = await FindDevicesAsync();
            if (_closing) return;
            _detected = devices;
            ShowDevices(devices);
            discovered = true;
        }
        catch (Exception ex) when (!_closing)
        {
            Diagnostics.Record("ADB", ex.Message);
            _status.Text = Short(ex.Message);
        }
        catch (Exception) when (_closing) { }
        finally
        {
            _busy = false;
            if (!_closing)
            {
                if (discovered) Meter(100, L("升级文件已就绪", "Update ready"));
                else Meter(previousMarquee ? null : previousProgress, previousMeter);
                RefreshPage();
            }
        }
    }

    private void ShowDevices(IReadOnlyList<Device> devices, HashSet<string>? selectedEndpoints = null)
    {
        if (_apk is not { } apk) return;
        _changingRows = true;
        _grid.SuspendLayout();
        try { PopulateRows(devices, selectedEndpoints, apk); }
        finally
        {
            _grid.ResumeLayout();
            _changingRows = false;
        }
        RefreshChecks();
    }

    private void PopulateRows(IReadOnlyList<Device> devices, HashSet<string>? selectedEndpoints, UpdateFile apk)
    {
        _grid.Rows.Clear();
        foreach (var device in devices)
        {
            Diagnostics.Record(device.Endpoint, $"{device.Model} v{device.Version}");
            bool eligible = apk.Version > device.Version;
            string comparison = eligible ? ">" : apk.Version == device.Version ? "=" : "<";
            bool selected = eligible && (selectedEndpoints?.Contains(device.Endpoint) ?? devices.Count == 1);
            int index = _grid.Rows.Add(selected, device.Model, device.Endpoint,
                $"{apk.Version} {comparison} {device.Version}",
                eligible ? L("可以升级", "Ready to update") : L("当前版本已达到或高于升级包", "Already up to date or newer"));
            var row = _grid.Rows[index];
            row.Tag = device;
            row.Cells[0].ReadOnly = !eligible;
            if (!device.HasTermux)
            {
                row.Cells[_termux.Index] = new DataGridViewTextBoxCell();
                row.Cells[_termux.Index].ReadOnly = true;
                row.Cells[_termux.Index].Value = "—";
            }
            else
            {
                row.Cells[_termux.Index].Value = eligible && _removeTermux.Contains(KeyFor(device));
                row.Cells[_termux.Index].ReadOnly = !eligible;
            }
        }
        _status.Text = devices.Count == 0
            ? L("尚未连接设备。请使用手动连接填写设备 IP 和端口。", "No devices connected. Use Manual connection to enter an IP and port.")
            : "";
        Meter(100, L("升级文件已就绪", "Update ready"));
    }

    private async Task UpgradeAsync()
    {
        if (_busy || _apk is not { } apk) return;
        var rows = Selected();
        if (rows.Length == 0) return;
        var removalRows = rows.Where(r => r.Cells[_termux.Index].Value is true && r.Tag is Device { HasTermux: true }).ToArray();
        if (removalRows.Length > 0)
        {
            string list = string.Join("\n", removalRows.Select(r => r.Tag is Device d ? $"{d.Model} · {d.Endpoint}" : ""));
            if (MessageBox.Show(this,
                LF("将永久删除以下设备用户 0 中的 Termux 及其数据：\n\n{0}\n\n请先备份 Termux 数据，此操作无法撤销。",
                   "Permanently remove Termux and its data for user 0 on these devices?\n\n{0}\n\nBack up Termux data first. This cannot be undone.", list),
                TermuxHeader, MessageBoxButtons.YesNo, MessageBoxIcon.Warning, MessageBoxDefaultButton.Button2) != DialogResult.Yes)
                return;
        }
        var removals = rows.Where(r => r.Cells[_termux.Index].Value is true).ToHashSet();
        bool fixedPort = _fixedPort.Checked;
        bool clean = _clean.Checked;
        bool ConfirmClean(Device target) => MessageBox.Show(this,
            $"{target.Model} · {target.Endpoint}\n{target.Version} → {apk.Version}\n\n" +
            L("将卸载 LinkHub 并永久删除本地应用数据。如果安装失败，设备可能没有可用的 LinkHub。继续吗？",
              "Uninstall LinkHub and permanently delete local app data? If installation fails, LinkHub may be unavailable."),
            CleanLabel, MessageBoxButtons.YesNo, MessageBoxIcon.Warning, MessageBoxDefaultButton.Button2) == DialogResult.Yes;
        _page = 2;
        _busy = true;
        using (new LayoutBatch(this))
        {
            _grid.CurrentCell = null;
            foreach (DataGridViewRow row in _grid.Rows) row.Visible = rows.Contains(row);
            RefreshPage();
        }
        var percentages = new int[rows.Length];
        int succeeded = 0;
        int warnings = 0;
        int cancelled = 0;
        var limiter = new SemaphoreSlim(clean ? 1 : 3);
        _status.Text = LF("正在升级 {0} 台设备…", "Updating {0} device(s)…", rows.Length);
        Meter(0, L("升级 0%", "Updating 0%"));
        await Task.WhenAll(rows.Select(UpgradeOneAsync));
        limiter.Dispose();
        _busy = false;
        _page = 3;
        int finalProgress = (int)percentages.Average();
        Meter(finalProgress, LF("处理完成（{0}%）", "Complete ({0}%)", finalProgress));
        _status.Text = LF("版本验证通过 {0} 台（其中 {1} 台有提示），失败 {2} 台。", "Verified {0}, including {1} with warnings. Failed {2}.", succeeded, warnings, rows.Length - succeeded - cancelled);
        if (cancelled > 0) _status.Text += "  " + LF("已取消 {0} 台。", "Cancelled: {0}.", cancelled);
        RefreshPage();

        async Task UpgradeOneAsync(DataGridViewRow row, int index)
        {
            row.Cells[4].Value = L("等待升级", "Queued");
            await limiter.WaitAsync();
            bool finished = false;
            bool completedSuccessfully = false;
            try
            {
                var device = (Device)row.Tag!;
                string activity = L("正在连接", "Connecting");
                row.Cells[4].Value = activity;
                var stage = new Progress<string>(value =>
                {
                    if (finished || activity == value) return;
                    activity = value;
                    Diagnostics.Record(device.Endpoint, value);
                    if (percentages[index] < 100) row.Cells[4].Value = LF("{0} · {1}%", "{0} · {1}%", activity, percentages[index]);
                });
                var progress = new Progress<int>(value =>
                {
                    if (finished || value <= percentages[index] || value >= 100) return;
                    percentages[index] = Math.Max(value, percentages[index]);
                    if (_page == 2)
                    {
                        row.Cells[4].Value = LF("{0} · {1}%", "{0} · {1}%", activity, percentages[index]);
                        int total = (int)percentages.Average();
                        Meter(total, LF("升级 {0}%", "Updating {0}%", total));
                    }
                });
                string? warning = await _adb.UpgradeAsync(device, apk, fixedPort, progress, stage, _lifetime.Token, clean ? ConfirmClean : null, removals.Contains(row));
                ++succeeded;
                if (warning is not null) ++warnings;
                completedSuccessfully = true;
                row.Cells[4].Value = warning ?? L("✓ 升级成功，已打开 App", "✓ Updated and launched");
                row.Cells[4].Style.ForeColor = warning is null ? Color.DarkGreen : Color.DarkGoldenrod;
            }
            catch (OperationCanceledException) when (clean && !_lifetime.IsCancellationRequested)
            {
                cancelled++;
                row.Cells[4].Value = L("已取消，未卸载。", "Cancelled. Nothing removed.");
            }
            catch (Exception ex)
            {
                row.Cells[4].Value = !clean && ex.Message.Contains("INSTALL_FAILED_INSUFFICIENT_STORAGE", StringComparison.Ordinal)
                    ? L("失败：设备可用安装空间不足。", "Failed – insufficient device storage.")
                    : LF("失败：{0}", "Failed – {0}", Short(UiText.TranslateExisting(ex.Message)));
                row.Cells[4].Style.ForeColor = Color.DarkRed;
            }
            finally
            {
                finished = true;
                Diagnostics.Record(((Device)row.Tag!).Endpoint, row.Cells[4].Value?.ToString());
                if (completedSuccessfully) percentages[index] = 100;
                int total = (int)percentages.Average();
                Meter(total, LF("升级 {0}%", "Updating {0}%", total));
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
