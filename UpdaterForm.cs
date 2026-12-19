using System.Drawing.Drawing2D;
using System.Globalization;

namespace LinkHubUpdater;

internal sealed partial class UpdaterForm : Form
{
    private readonly Adb _adb = new();
    private readonly CancellationTokenSource _lifetime = new();
    private readonly Label _title = new() { AutoSize = true, Margin = new Padding(0, 1, 8, 0) };
    private readonly Label _versionBadge = new() { AutoSize = true, Padding = new Padding(7, 2, 7, 2), Margin = new Padding(2, 9, 0, 0) };
    private readonly PictureBox _brandIcon = new() { Size = new Size(34, 34), SizeMode = PictureBoxSizeMode.Zoom, Margin = new Padding(0, 1, 8, 0), BackColor = Color.Transparent };
    private readonly FluentComboBox _language = new() { Width = 180, Height = 34, Margin = new Padding(0, 3, 0, 0), FontSize = 9.5f };
    private readonly WorkflowStepper _stepper = new() { Dock = DockStyle.Fill, Margin = new Padding(0, 2, 0, 4) };
    private readonly StatusIcon _downloadIcon0 = new() { Margin = new Padding(0, 2, 8, 0) };
    private readonly StatusIcon _connectedIcon0 = new() { Margin = new Padding(0, 2, 8, 0) };
    private readonly Label _download0 = new() { AutoSize = true, Margin = new Padding(0) };
    private readonly Label _connected0 = new() { AutoSize = true, Margin = new Padding(0) };
    private readonly StatusIcon _downloadIcon1 = new() { Margin = new Padding(0, 2, 7, 0) };
    private readonly StatusIcon _connectedIcon1 = new() { Margin = new Padding(0, 2, 7, 0) };
    private readonly StatusIcon _versionsIcon1 = new() { Margin = new Padding(0, 2, 7, 0) };
    private readonly Label _download1 = new() { AutoSize = true, Margin = new Padding(0) };
    private readonly Label _connected1 = new() { AutoSize = true, Margin = new Padding(0) };
    private readonly Label _versions1 = new() { AutoSize = true, Margin = new Padding(0) };
    private readonly Label _apkBadge = new() { AutoSize = true, Padding = new Padding(8, 3, 8, 3), Margin = new Padding(0), Visible = false };
    private readonly Label _updateTitle = new() { AutoSize = true, Margin = new Padding(0) };
    private readonly Label _updateDescription = new() { AutoSize = true, Margin = new Padding(0, 8, 0, 0) };
    private readonly Label _welcomeTitle = new() { AutoSize = true, Margin = new Padding(0) };
    private readonly Label _connectDescription = new() { AutoSize = true, Margin = new Padding(0, 8, 0, 0) };
    private readonly Label _deviceTitle = new() { AutoSize = true, Margin = new Padding(0, 6, 0, 0) };
    private readonly Label _notice = new() { AutoSize = true, Margin = new Padding(2, 0, 0, 6), Visible = false };
    private readonly Label _emptyLabel = new() { Dock = DockStyle.Fill, TextAlign = ContentAlignment.MiddleCenter, Margin = new Padding(0), Visible = false };
    private readonly AccentProgressBar _bar = new() { Dock = DockStyle.Top, Height = 10, MinimumSize = new Size(30, 10), Margin = new Padding(0, 2, 0, 6) };
    private readonly Label _meter = new() { AutoSize = true, Margin = new Padding(0, 0, 0, 2) };
    private readonly Label _status = new() { AutoSize = true, Margin = new Padding(0) };
    private readonly AccentProgressBar _upgradeBar = new() { Dock = DockStyle.Top, Height = 10, MinimumSize = new Size(30, 10), Margin = new Padding(0, 10, 0, 8) };
    private readonly Label _upgradeTitle = new() { AutoSize = true, Margin = new Padding(0) };
    private readonly Label _upgradePercent = new() { AutoSize = true, Margin = new Padding(0), TextAlign = ContentAlignment.MiddleRight };
    private readonly Label _upgradeHint = new() { AutoSize = true, Margin = new Padding(0) };
    private readonly Label _resultsTitle = new() { AutoSize = true, Margin = new Padding(0) };
    private readonly Label _resultsSubtitle = new() { AutoSize = true, Margin = new Padding(0, 4, 0, 0) };
    private readonly Label _verifiedLabel = new() { AutoSize = true, Margin = new Padding(0) };
    private readonly Label _warningLabel = new() { AutoSize = true, Margin = new Padding(0) };
    private readonly Label _failedLabel = new() { AutoSize = true, Margin = new Padding(0) };
    private readonly Label _cancelledLabel = new() { AutoSize = true, Margin = new Padding(0) };
    private readonly Label _verifiedCount = new() { AutoSize = true, Margin = new Padding(0) };
    private readonly Label _warningCount = new() { AutoSize = true, Margin = new Padding(0) };
    private readonly Label _failedCount = new() { AutoSize = true, Margin = new Padding(0) };
    private readonly Label _cancelledCount = new() { AutoSize = true, Margin = new Padding(0) };
    private readonly SurfacePanel _cancelledTile = new() { Alternate = true, CornerRadius = 10, Padding = new Padding(12, 8, 14, 8), AutoSize = true, AutoSizeMode = AutoSizeMode.GrowAndShrink, MinimumSize = new Size(156, 0), Margin = new Padding(0, 0, 10, 0) };
    private readonly SurfacePanel _verifiedTile = new() { Alternate = true, CornerRadius = 10, Padding = new Padding(12, 8, 14, 8), AutoSize = true, AutoSizeMode = AutoSizeMode.GrowAndShrink, MinimumSize = new Size(156, 0), Margin = new Padding(0, 0, 10, 0) };
    private readonly SurfacePanel _warningTile = new() { Alternate = true, CornerRadius = 10, Padding = new Padding(12, 8, 14, 8), AutoSize = true, AutoSizeMode = AutoSizeMode.GrowAndShrink, MinimumSize = new Size(156, 0), Margin = new Padding(0, 0, 10, 0) };
    private readonly SurfacePanel _failedTile = new() { Alternate = true, CornerRadius = 10, Padding = new Padding(12, 8, 14, 8), AutoSize = true, AutoSizeMode = AutoSizeMode.GrowAndShrink, MinimumSize = new Size(156, 0), Margin = new Padding(0, 0, 10, 0) };

    private readonly BufferedTable _shell = new() { Dock = DockStyle.Fill, ColumnCount = 1, RowCount = 4, BackColor = UiTheme.Canvas };
    private readonly Panel _contentHost = new() { Dock = DockStyle.Fill, BackColor = UiTheme.Canvas };
    private readonly BufferedTable _page0 = new() { Dock = DockStyle.Fill, ColumnCount = 2, RowCount = 1, BackColor = UiTheme.Canvas, Margin = new Padding(0) };
    private readonly BufferedTable _page1 = new() { Dock = DockStyle.Fill, ColumnCount = 1, RowCount = 1, BackColor = UiTheme.Canvas, Margin = new Padding(0) };
    private readonly BufferedTable _page2 = new() { Dock = DockStyle.Fill, ColumnCount = 1, RowCount = 1, BackColor = UiTheme.Canvas, Margin = new Padding(0) };
    private readonly BufferedTable _page3 = new() { Dock = DockStyle.Fill, ColumnCount = 1, RowCount = 1, BackColor = UiTheme.Canvas, Margin = new Padding(0) };
    private readonly BufferedTable _page1Content = new() { Dock = DockStyle.Fill, ColumnCount = 1, RowCount = 4, BackColor = UiTheme.Canvas, Margin = new Padding(0), AutoSize = true, AutoSizeMode = AutoSizeMode.GrowAndShrink };
    private readonly BufferedTable _page2Content = new() { Dock = DockStyle.Fill, ColumnCount = 1, RowCount = 2, BackColor = UiTheme.Canvas, Margin = new Padding(0), AutoSize = true, AutoSizeMode = AutoSizeMode.GrowAndShrink };
    private readonly BufferedTable _page3Content = new() { Dock = DockStyle.Fill, ColumnCount = 1, RowCount = 2, BackColor = UiTheme.Canvas, Margin = new Padding(0), AutoSize = true, AutoSizeMode = AutoSizeMode.GrowAndShrink };
    private readonly SurfacePanel _updateCard = new() { Dock = DockStyle.Fill, Padding = new Padding(18, 14, 18, 14), Margin = new Padding(0, 0, 7, 0), CornerRadius = 12, AutoSize = true, AutoSizeMode = AutoSizeMode.GrowAndShrink };
    private readonly SurfacePanel _welcomeCard = new() { Dock = DockStyle.Fill, Padding = new Padding(18, 14, 18, 14), Margin = new Padding(7, 0, 0, 0), CornerRadius = 12, AutoSize = true, AutoSizeMode = AutoSizeMode.GrowAndShrink };
    private readonly SurfacePanel _statusStrip = new() { Dock = DockStyle.Fill, Padding = new Padding(12, 9, 12, 9), Margin = new Padding(0, 0, 0, 8), CornerRadius = 11 };
    private readonly SurfacePanel _optionsCard = new() { Dock = DockStyle.Fill, Padding = new Padding(16, 10, 16, 10), Margin = new Padding(0, 0, 0, 8), CornerRadius = 11, AutoSize = true, AutoSizeMode = AutoSizeMode.GrowAndShrink };
    private readonly SurfacePanel _deviceCard = new() { Dock = DockStyle.Fill, Padding = new Padding(0), Margin = new Padding(0), CornerRadius = 12, AutoSize = true, AutoSizeMode = AutoSizeMode.GrowAndShrink };
    private readonly SurfacePanel _upgradeCard = new() { Dock = DockStyle.Fill, Padding = new Padding(18, 12, 18, 12), Margin = new Padding(0, 0, 0, 8), CornerRadius = 12, AutoSize = true, AutoSizeMode = AutoSizeMode.GrowAndShrink };
    private readonly SurfacePanel _resultsCard = new() { Dock = DockStyle.Fill, Padding = new Padding(18, 12, 18, 12), Margin = new Padding(0, 0, 0, 8), CornerRadius = 12, AutoSize = true, AutoSizeMode = AutoSizeMode.GrowAndShrink };
    private readonly BufferedTable _updateLayout = new() { Dock = DockStyle.Fill, ColumnCount = 1, RowCount = 5, BackColor = UiTheme.Surface, Margin = new Padding(0), AutoSize = true, AutoSizeMode = AutoSizeMode.GrowAndShrink };
    private readonly BufferedTable _welcomeLayout = new() { Dock = DockStyle.Fill, ColumnCount = 1, RowCount = 4, BackColor = UiTheme.Surface, Margin = new Padding(0), AutoSize = true, AutoSizeMode = AutoSizeMode.GrowAndShrink };
    private readonly BufferedTable _optionsGrid = new() { Dock = DockStyle.Fill, ColumnCount = 1, RowCount = 4, BackColor = UiTheme.Surface, Margin = new Padding(0), AutoSize = true, AutoSizeMode = AutoSizeMode.GrowAndShrink };
    private readonly BufferedTable _deviceLayout = new() { Dock = DockStyle.Fill, ColumnCount = 1, RowCount = 2, BackColor = UiTheme.Surface, Margin = new Padding(0), AutoSize = true, AutoSizeMode = AutoSizeMode.GrowAndShrink };
    private readonly BufferedTable _upgradeLayout = new() { Dock = DockStyle.Fill, ColumnCount = 1, RowCount = 3, BackColor = UiTheme.Surface, Margin = new Padding(0), AutoSize = true, AutoSizeMode = AutoSizeMode.GrowAndShrink };
    private readonly BufferedTable _resultsLayout = new() { Dock = DockStyle.Fill, ColumnCount = 1, RowCount = 3, BackColor = UiTheme.Surface, Margin = new Padding(0), AutoSize = true, AutoSizeMode = AutoSizeMode.GrowAndShrink };
    private readonly BufferedTable _footer = new() { Dock = DockStyle.Fill, ColumnCount = 2, RowCount = 1, BackColor = UiTheme.Canvas, Margin = new Padding(0, 4, 0, 0), Padding = new Padding(0, 10, 0, 0), AutoSize = true };
    private readonly BufferedFlow _footerLeft = new() { AutoSize = true, WrapContents = false, FlowDirection = FlowDirection.LeftToRight, Margin = new Padding(0), BackColor = UiTheme.Canvas };
    private readonly BufferedFlow _footerRight = new() { AutoSize = true, WrapContents = false, FlowDirection = FlowDirection.RightToLeft, Margin = new Padding(0), BackColor = UiTheme.Canvas };
    private readonly BufferedFlow _updateActions = new() { AutoSize = true, WrapContents = false, FlowDirection = FlowDirection.LeftToRight, Margin = new Padding(0, 10, 0, 0), BackColor = UiTheme.Surface };
    private readonly BufferedFlow _welcomeActions = new() { AutoSize = true, WrapContents = false, FlowDirection = FlowDirection.LeftToRight, Margin = new Padding(0, 10, 0, 0), BackColor = UiTheme.Surface };
    private readonly BufferedTable _stripGrid = new() { Dock = DockStyle.Fill, ColumnCount = 3, RowCount = 1, Margin = new Padding(0), BackColor = UiTheme.Surface };
    private readonly BufferedFlow _deviceTools = new() { AutoSize = true, WrapContents = false, FlowDirection = FlowDirection.RightToLeft, Margin = new Padding(0), BackColor = UiTheme.Surface };
    private readonly Panel _gridHost = new() { Anchor = AnchorStyles.Left | AnchorStyles.Right | AnchorStyles.Top, Height = 140, Margin = new Padding(6, 0, 6, 4), BackColor = UiTheme.Surface };
    private readonly Label _termuxNote = new() { AutoSize = true, Margin = new Padding(0, 8, 0, 0) };
    private readonly DataGridViewCheckBoxColumn _termux = new() { HeaderText = "", FillWeight = 110, SortMode = DataGridViewColumnSortMode.NotSortable };
    private readonly HashSet<string> _removeTermux = new(StringComparer.Ordinal);
    private static string KeyFor(Device d) => string.IsNullOrWhiteSpace(d.Serial) || d.Serial == "unknown" ? d.Endpoint : d.Serial;
    private readonly FluentCheckBox _clean = new() { AutoSize = true, Margin = new Padding(0), Weight = UiWeight.SemiBold, FontSize = 10f };
    private readonly FluentCheckBox _fixedPort = new() { AutoSize = true, Checked = ReadFixedPortPreference(), Margin = new Padding(0), Weight = UiWeight.SemiBold, FontSize = 10f };
    private readonly Label _portNote = new() { AutoSize = true, Margin = new Padding(22, 4, 8, 0) };
    private readonly DeviceGrid _grid = new()
    {
        Dock = DockStyle.Fill, BackgroundColor = Color.White, RowHeadersVisible = false,
        AllowUserToAddRows = false, AllowUserToDeleteRows = false, AllowUserToResizeRows = false,
        AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill, SelectionMode = DataGridViewSelectionMode.FullRowSelect
    };
    private readonly FluentButton _next = new() { AutoSize = true, MinimumSize = new Size(112, 38) };
    private readonly FluentButton _secondary = new() { AutoSize = true, MinimumSize = new Size(100, 38) };
    private readonly FluentButton _local = new() { AutoSize = true, MinimumSize = new Size(100, 38) };
    private readonly FluentButton _manual = new() { AutoSize = true, MinimumSize = new Size(100, 38) };
    private readonly FluentButton _manualP1 = new() { AutoSize = true, MinimumSize = new Size(100, 38) };
    private readonly FluentButton _guide = new() { AutoSize = true, MinimumSize = new Size(100, 38) };
    private readonly FluentButton _selectAll = new() { AutoSize = true, MinimumSize = new Size(82, 30), Compact = true, FontSize = 9f, Weight = UiWeight.Medium };
    private readonly FluentButton _rescan = new() { AutoSize = true, MinimumSize = new Size(82, 30), Compact = true, FontSize = 9f, Weight = UiWeight.Medium };
    private readonly System.Windows.Forms.Timer _detectionTimer = new() { Interval = 8_000 };
    private IReadOnlyList<Device> _detected = Array.Empty<Device>();
    private Task<IReadOnlyList<Device>>? _activeDiscovery;
    private Func<string> _initialConnection = () => L("○  正在检测无线调试连接…", "○  Checking wireless debugging connections…");
    private StatusKind _connectionKind = StatusKind.Pending;
    private StatusKind _downloadKind = StatusKind.Pending;
    private bool _detecting;
    private bool _changingLanguage;
    private int _manualConnectionGeneration;
    private UpdateFile? _apk;
    private int _page;
    private bool _busy;
    private bool _closing;
    private CancellationTokenSource? _downloadSource;
    private bool _changingRows;

    private enum TextRole
    {
        Normal,
        Muted,
        Accent,
        Success,
        Warning,
        Danger
    }

    private readonly record struct RowStatus(TextRole Role, UiWeight Weight);

    private static string CleanLabel => L("全新安装（卸载旧版并删除应用数据）", "Clean install (uninstall and delete app data)");
    private static string TermuxPrompt => L("找到旧版本Termux，LinkHub已不需要该服务，是否删除？（若有数据请事先备份）",
        "Old Termux found. LinkHub no longer needs this service. Remove it? Back up your data first.");
    private static string TermuxHeader => L("删除 Termux", "Remove Termux");
    private static string PortOptionLabel => L("升级后切换到 TCP 调试端口 5555", "Switch to TCP debugging on port 5555 after updating");
    private static string PortNoteText => L("启用 5555 会使用传统 TCP 调试。重启后是否保持开启由设备固件决定。", "Port 5555 uses legacy TCP debugging. Persistence after a reboot depends on the firmware.");

    public UpdaterForm()
    {
        Text = $"LinkHub Updater {typeof(UpdaterForm).Assembly.GetName().Version?.ToString(3)}";
        var appIcon = Icon.ExtractAssociatedIcon(Application.ExecutablePath);
        if (appIcon is not null)
        {
            Icon = appIcon;
            _brandIcon.Image = appIcon.ToBitmap();
        }
        Font = UiFont.Latin(10f, UiWeight.Regular);
        ClientSize = new Size(900, 540);
        AutoScroll = true;
        DoubleBuffered = true;
        AutoScaleDimensions = new SizeF(96, 96);
        AutoScaleMode = AutoScaleMode.Dpi;
        StartPosition = FormStartPosition.CenterScreen;
        BackColor = UiTheme.Canvas;
        ForeColor = UiTheme.Text;
        Padding = new Padding(0);

        _title.Font = UiFont.Latin(21f, UiWeight.Bold);
        _title.ForeColor = UiTheme.Text;
        _versionBadge.BackColor = UiTheme.AccentSoft;
        _versionBadge.ForeColor = UiTheme.Accent;
        _versionBadge.Font = UiFont.Latin(8.5f, UiWeight.SemiBold);

        BuildHeader();
        BuildPages();
        BuildFooter();
        BuildShell();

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

        _language.DisplaySelector = item => ((LanguageOption)item).Name;
        _language.SelectedIndexChanged += (_, _) =>
        {
            if (_changingLanguage || _language.SelectedItem is not LanguageOption option) return;
            UiText.SetLanguage(option.Code);
            ApplyLanguage();
        };
        _local.Click += async (_, _) =>
        {
            using var dialog = new OpenFileDialog { Filter = L("Android APK|*.apk", "Android APK|*.apk") };
            if (dialog.ShowDialog(this) != DialogResult.OK) return;
            if (MessageBox.Show(this, L("请仅选择来源可信的 LinkHub APK。继续加载所选文件？", "Only load LinkHub APKs from a trusted source. Continue with this file?"),
                Text, MessageBoxButtons.OKCancel) != DialogResult.OK) return;
            await DownloadAsync(dialog.FileName);
        };
        _manual.Click += async (_, _) => await ConnectManuallyAsync();
        _manualP1.Click += async (_, _) => await ConnectManuallyAsync();
        _secondary.Click += async (_, _) => await DownloadAsync();
        _rescan.Click += async (_, _) => await DiscoverAsync();
        _guide.Click += (_, _) =>
        {
            using var guide = new SetupGuide();
            guide.ShowDialog(this);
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
        _detectionTimer.Tick += async (_, _) => await DetectOnWelcomeAsync();
        _fixedPort.CheckedChanged += (_, _) => SaveFixedPortPreference(_fixedPort.Checked);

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
        PopulateLanguageOptions();
        Diagnostics.Record("Updater", Application.ProductVersion);
        ApplyLanguage();
        ApplyTheme();
        UpdateWindowLimits();
        Load += (_, _) =>
        {
            UpdateWindowLimits();
            UpdateTextWrap();
            UpdateDeviceCardHeight();
            FitWindowHeight();
        };
        DpiChanged += (_, _) => BeginInvoke(UpdateWindowLimits);
    }

    private void BuildHeader()
    {
        var brand = new BufferedFlow { AutoSize = true, WrapContents = false, FlowDirection = FlowDirection.LeftToRight, Margin = new Padding(0), BackColor = UiTheme.Canvas };
        brand.Controls.Add(_brandIcon);
        brand.Controls.Add(_title);
        brand.Controls.Add(_versionBadge);
        var right = new BufferedFlow { AutoSize = true, WrapContents = false, FlowDirection = FlowDirection.LeftToRight, Anchor = AnchorStyles.Right, Margin = new Padding(0), BackColor = UiTheme.Canvas };
        _language.BackColor = Color.Transparent;
        right.Controls.Add(_language);
        var header = new BufferedTable { Dock = DockStyle.Fill, AutoSize = true, ColumnCount = 2, RowCount = 1, Margin = new Padding(0, 0, 0, 2), BackColor = UiTheme.Canvas };
        header.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        header.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
        header.Controls.Add(brand, 0, 0);
        header.Controls.Add(right, 1, 0);
        _header = header;
    }

    private BufferedTable _header = new();

    private void BuildPages()
    {
        // Page 0: update file + device connection cards, centered vertically
        _page0.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50));
        _page0.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50));
        _page0.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        for (int i = 0; i < 5; i++) _updateLayout.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        var updateHeader = new BufferedTable { Dock = DockStyle.Fill, AutoSize = true, ColumnCount = 2, RowCount = 1, Margin = new Padding(0), BackColor = UiTheme.Surface };
        updateHeader.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        updateHeader.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
        updateHeader.Controls.Add(_updateTitle, 0, 0);
        updateHeader.Controls.Add(_apkBadge, 1, 0);
        var downloadRow = new BufferedFlow { AutoSize = true, WrapContents = false, FlowDirection = FlowDirection.LeftToRight, Margin = new Padding(0, 8, 0, 0), BackColor = UiTheme.Surface };
        downloadRow.Controls.Add(_downloadIcon0);
        downloadRow.Controls.Add(_download0);
        var progressStack = new BufferedTable { Dock = DockStyle.Fill, AutoSize = true, AutoSizeMode = AutoSizeMode.GrowAndShrink, ColumnCount = 1, RowCount = 3, Margin = new Padding(0, 6, 0, 0), BackColor = UiTheme.Surface };
        progressStack.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        progressStack.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        progressStack.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        progressStack.Controls.Add(_bar, 0, 0);
        progressStack.Controls.Add(_meter, 0, 1);
        progressStack.Controls.Add(_status, 0, 2);
        _bar.BackColor = UiTheme.Surface;
        _updateActions.Controls.Add(_secondary);
        _updateActions.Controls.Add(_local);
        _updateActions.Margin = new Padding(0, 8, 0, 0);
        _secondary.Margin = new Padding(0, 2, 8, 2);
        _local.Margin = new Padding(0, 2, 0, 2);
        _updateLayout.Controls.Add(updateHeader, 0, 0);
        _updateLayout.Controls.Add(downloadRow, 0, 1);
        _updateLayout.Controls.Add(_updateDescription, 0, 2);
        _updateLayout.Controls.Add(progressStack, 0, 3);
        _updateLayout.Controls.Add(_updateActions, 0, 4);
        _updateCard.Controls.Add(_updateLayout);

        for (int i = 0; i < 4; i++) _welcomeLayout.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        var connectedRow = new BufferedFlow { AutoSize = true, WrapContents = false, FlowDirection = FlowDirection.LeftToRight, Margin = new Padding(0, 8, 0, 0), BackColor = UiTheme.Surface };
        connectedRow.Controls.Add(_connectedIcon0);
        connectedRow.Controls.Add(_connected0);
        _welcomeActions.Controls.Add(_manual);
        _welcomeActions.Controls.Add(_guide);
        _welcomeActions.Margin = new Padding(0, 8, 0, 0);
        _manual.Margin = new Padding(0, 2, 8, 2);
        _guide.Margin = new Padding(0, 2, 0, 2);
        _welcomeLayout.Controls.Add(_welcomeTitle, 0, 0);
        _welcomeLayout.Controls.Add(connectedRow, 0, 1);
        _welcomeLayout.Controls.Add(_connectDescription, 0, 2);
        _welcomeLayout.Controls.Add(_welcomeActions, 0, 3);
        _welcomeCard.Controls.Add(_welcomeLayout);

        _page0.Controls.Add(_updateCard, 0, 0);
        _page0.Controls.Add(_welcomeCard, 1, 0);

        // Page 1: status strip, options, notice and device card
        _page1.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        _stripGrid.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 33.33f));
        _stripGrid.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 33.34f));
        _stripGrid.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 33.33f));
        _stripGrid.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        _download1.AutoSize = false;
        _download1.TextAlign = ContentAlignment.MiddleLeft;
        _download1.Dock = DockStyle.Fill;
        _connected1.AutoSize = false;
        _connected1.TextAlign = ContentAlignment.MiddleLeft;
        _connected1.Dock = DockStyle.Fill;
        _versions1.AutoSize = false;
        _versions1.TextAlign = ContentAlignment.MiddleLeft;
        _versions1.Dock = DockStyle.Fill;
        _stripGrid.Controls.Add(StatusCell(_downloadIcon1, _download1), 0, 0);
        _stripGrid.Controls.Add(StatusCell(_connectedIcon1, _connected1), 1, 0);
        _stripGrid.Controls.Add(StatusCell(_versionsIcon1, _versions1), 2, 0);
        _statusStrip.Controls.Add(_stripGrid);
        _statusStrip.Paint += (_, e) =>
        {
            using var pen = new Pen(UiTheme.Border);
            int x1 = _statusStrip.Width / 3;
            int x2 = _statusStrip.Width * 2 / 3;
            int top = LogicalToDeviceUnits(12);
            int bottom = _statusStrip.Height - LogicalToDeviceUnits(12);
            if (bottom > top)
            {
                e.Graphics.DrawLine(pen, x1, top, x1, bottom);
                e.Graphics.DrawLine(pen, x2, top, x2, bottom);
            }
        };
        _optionsGrid.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        for (int i = 0; i < 4; i++) _optionsGrid.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        _portNote.Margin = new Padding(22, 2, 0, 0);
        _clean.Margin = new Padding(0, 3, 0, 0);
        _termuxNote.Margin = new Padding(0, 4, 0, 0);
        _optionsGrid.Controls.Add(_fixedPort, 0, 0);
        _optionsGrid.Controls.Add(_portNote, 0, 1);
        _optionsGrid.Controls.Add(_clean, 0, 2);
        _optionsGrid.Controls.Add(_termuxNote, 0, 3);
        _optionsCard.Controls.Add(_optionsGrid);
        _page1Content.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        for (int i = 0; i < 4; i++) _page1Content.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        _page1Content.Controls.Add(_statusStrip, 0, 0);
        _page1Content.Controls.Add(_optionsCard, 0, 1);
        _page1Content.Controls.Add(_notice, 0, 2);
        _page1.Controls.Add(_page1Content, 0, 0);

        // Page 2: upgrade progress + device card
        _page2.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        var upgradeHeader = new BufferedTable { Dock = DockStyle.Fill, AutoSize = true, ColumnCount = 2, RowCount = 1, Margin = new Padding(0), BackColor = UiTheme.Surface };
        upgradeHeader.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        upgradeHeader.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
        upgradeHeader.Controls.Add(_upgradeTitle, 0, 0);
        upgradeHeader.Controls.Add(_upgradePercent, 1, 0);
        _upgradeLayout.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        _upgradeLayout.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        _upgradeLayout.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        _upgradeLayout.Controls.Add(upgradeHeader, 0, 0);
        _upgradeLayout.Controls.Add(_upgradeBar, 0, 1);
        _upgradeLayout.Controls.Add(_upgradeHint, 0, 2);
        _upgradeBar.BackColor = UiTheme.Surface;
        _upgradeCard.Controls.Add(_upgradeLayout);
        _page2Content.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        _page2Content.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        _page2Content.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        _page2Content.Controls.Add(_upgradeCard, 0, 0);
        _page2.Controls.Add(_page2Content, 0, 0);

        // Page 3: results summary + device card
        _page3.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        BuildStatTiles();
        _resultsLayout.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        _resultsLayout.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        _resultsLayout.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        var resultFlow = new BufferedFlow { AutoSize = true, WrapContents = true, FlowDirection = FlowDirection.LeftToRight, Margin = new Padding(0, 6, 0, 0), BackColor = UiTheme.Surface };
        resultFlow.Controls.Add(_verifiedTile);
        resultFlow.Controls.Add(_warningTile);
        resultFlow.Controls.Add(_failedTile);
        resultFlow.Controls.Add(_cancelledTile);
        _cancelledTile.Visible = false;
        _resultsLayout.Controls.Add(_resultsTitle, 0, 0);
        _resultsLayout.Controls.Add(_resultsSubtitle, 0, 1);
        _resultsLayout.Controls.Add(resultFlow, 0, 2);
        _resultsCard.Controls.Add(_resultsLayout);
        _page3Content.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        _page3Content.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        _page3Content.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        _page3Content.Controls.Add(_resultsCard, 0, 0);
        _page3.Controls.Add(_page3Content, 0, 0);

        // Device card
        _deviceTitle.Margin = new Padding(0, 2, 0, 0);
        _deviceHeader = new BufferedTable { Dock = DockStyle.Fill, AutoSize = true, ColumnCount = 2, RowCount = 1, Margin = new Padding(0), Padding = new Padding(14, 6, 10, 2), BackColor = UiTheme.Surface };
        _deviceHeader.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        _deviceHeader.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
        _deviceTools.Controls.Add(_rescan);
        _deviceTools.Controls.Add(_selectAll);
        _selectAll.Margin = new Padding(4, 1, 0, 1);
        _rescan.Margin = new Padding(4, 1, 0, 1);
        _deviceHeader.Controls.Add(_deviceTitle, 0, 0);
        _deviceHeader.Controls.Add(_deviceTools, 1, 0);
        _deviceLayout.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        _deviceLayout.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        _gridHost.Controls.Add(_emptyLabel);
        _gridHost.Controls.Add(_grid);
        _deviceLayout.Controls.Add(_deviceHeader, 0, 0);
        _deviceLayout.Controls.Add(_gridHost, 0, 1);
        _deviceCard.Controls.Add(_deviceLayout);

        ConfigureGrid();
        _page1Content.Controls.Add(_deviceCard, 0, 3);
        _contentHost.Controls.Add(_page0);
        _contentHost.Controls.Add(_page1);
        _contentHost.Controls.Add(_page2);
        _contentHost.Controls.Add(_page3);
    }

    private static BufferedTable StatusCell(StatusIcon icon, Label label)
    {
        var cell = new BufferedTable { Dock = DockStyle.Fill, ColumnCount = 2, RowCount = 1, Margin = new Padding(0), BackColor = UiTheme.Surface };
        cell.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
        cell.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        cell.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        icon.Anchor = AnchorStyles.None;
        icon.Margin = new Padding(0, 0, 10, 0);
        label.Margin = new Padding(0);
        cell.Controls.Add(icon, 0, 0);
        cell.Controls.Add(label, 1, 0);
        return cell;
    }

    private BufferedTable _deviceHeader = new();

    private void BuildStatTiles()
    {
        void FillTile(SurfacePanel tile, StatusIcon icon, Label count, Label caption)
        {
            var flow = new BufferedFlow { AutoSize = true, WrapContents = false, FlowDirection = FlowDirection.LeftToRight, BackColor = UiTheme.SurfaceAlt, Margin = new Padding(0) };
            icon.Size = new Size(24, 24);
            icon.Margin = new Padding(0, 5, 9, 0);
            var texts = new BufferedTable { AutoSize = true, AutoSizeMode = AutoSizeMode.GrowAndShrink, ColumnCount = 1, RowCount = 2, Margin = new Padding(0), BackColor = UiTheme.SurfaceAlt };
            texts.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
            texts.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            texts.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            count.Text = "0";
            count.Font = UiFont.Latin(16f, UiWeight.Bold);
            count.ForeColor = UiTheme.Text;
            texts.Controls.Add(count, 0, 0);
            texts.Controls.Add(caption, 0, 1);
            flow.Controls.Add(icon);
            flow.Controls.Add(texts);
            tile.Controls.Add(flow);
        }
        FillTile(_verifiedTile, new StatusIcon { Kind = StatusKind.Success }, _verifiedCount, _verifiedLabel);
        FillTile(_warningTile, new StatusIcon { Kind = StatusKind.Warning }, _warningCount, _warningLabel);
        FillTile(_failedTile, new StatusIcon { Kind = StatusKind.Error }, _failedCount, _failedLabel);
        FillTile(_cancelledTile, new StatusIcon { Kind = StatusKind.Pending }, _cancelledCount, _cancelledLabel);
    }

    private static BufferedFlow StatusGroup(StatusIcon icon, Label label)
    {
        var group = new BufferedFlow { AutoSize = true, WrapContents = false, FlowDirection = FlowDirection.LeftToRight, Margin = new Padding(0, 2, 22, 2), BackColor = UiTheme.Surface };
        group.Controls.Add(icon);
        group.Controls.Add(label);
        return group;
    }

    private void ConfigureGrid()
    {
        _grid.Columns.Add(new DataGridViewCheckBoxColumn { HeaderText = "", FillWeight = 82, SortMode = DataGridViewColumnSortMode.NotSortable });
        foreach (var (name, weight) in new[] { ("LinkHub", 85), ("IP and port", 115), ("Versions", 112), ("Status", 175) })
            _grid.Columns.Add(new DataGridViewTextBoxColumn { HeaderText = name, FillWeight = weight, ReadOnly = true, SortMode = DataGridViewColumnSortMode.NotSortable });
        _grid.Columns.Add(_termux);
        _termux.HeaderCell.Style.Alignment = _termux.DefaultCellStyle.Alignment = DataGridViewContentAlignment.MiddleCenter;
        _grid.EnableHeadersVisualStyles = false;
        _grid.BorderStyle = BorderStyle.None;
        _grid.CellBorderStyle = DataGridViewCellBorderStyle.SingleHorizontal;
        _grid.ColumnHeadersBorderStyle = DataGridViewHeaderBorderStyle.None;
        _grid.ColumnHeadersHeight = 38;
        _grid.ColumnHeadersHeightSizeMode = DataGridViewColumnHeadersHeightSizeMode.DisableResizing;
        _grid.RowTemplate.Height = 40;
        _grid.RowTemplate.DefaultCellStyle.Padding = new Padding(5, 2, 5, 2);
        _grid.DefaultCellStyle.Padding = new Padding(5, 2, 5, 2);
        _grid.ColumnHeadersDefaultCellStyle.WrapMode = DataGridViewTriState.False;
        _grid.Columns[0].HeaderCell.Style.Alignment = DataGridViewContentAlignment.MiddleCenter;
        _grid.Columns[0].DefaultCellStyle.Alignment = DataGridViewContentAlignment.MiddleCenter;
        ((DataGridViewCheckBoxColumn)_grid.Columns[0]).FlatStyle = FlatStyle.Flat;
        _grid.CellPainting += PaintGridCheckBox;
    }

    private void PaintGridCheckBox(object? sender, DataGridViewCellPaintingEventArgs e)
    {
        if (e.RowIndex < 0 || e.ColumnIndex < 0) return;
        bool selectColumn = e.ColumnIndex == 0;
        bool termuxColumn = e.ColumnIndex == _termux.Index && _grid.Rows[e.RowIndex].Cells[_termux.Index] is DataGridViewCheckBoxCell;
        if (!selectColumn && !termuxColumn) return;
        e.Paint(e.ClipBounds, DataGridViewPaintParts.Background | DataGridViewPaintParts.Border);
        bool isChecked = e.Value is true;
        bool readOnly = _grid.ReadOnly || _grid.Columns[e.ColumnIndex].ReadOnly || _grid.Rows[e.RowIndex].Cells[e.ColumnIndex].ReadOnly;
        bool enabled = !readOnly;
        int size = LogicalToDeviceUnits(16);
        var bounds = e.CellBounds;
        var box = new Rectangle(bounds.X + (bounds.Width - size) / 2, bounds.Y + (bounds.Height - size) / 2, size, size);
        e.Graphics!.SmoothingMode = SmoothingMode.AntiAlias;
        Color fill = isChecked
            ? (enabled ? UiTheme.AccentFill : UiTheme.DisabledInk)
            : (enabled ? UiTheme.Surface : UiTheme.SurfaceAlt);
        Color border = isChecked ? fill : (enabled ? UiTheme.BorderStrong : UiTheme.Border);
        using (var path = UiTheme.RoundedPath(box, LogicalToDeviceUnits(4)))
        using (var brush = new SolidBrush(fill))
        using (var pen = new Pen(border, Math.Max(1f, DeviceDpi / 96f)))
        {
            e.Graphics.FillPath(brush, path);
            e.Graphics.DrawPath(pen, path);
        }
        if (isChecked)
        {
            float s = DeviceDpi / 96f;
            using var check = new Pen(UiTheme.OnAccent, Math.Max(1.6f, 1.8f * s)) { StartCap = LineCap.Round, EndCap = LineCap.Round };
            e.Graphics.DrawLines(check,
            [
                new PointF(box.X + 4.1f * s, box.Y + 8.3f * s),
                new PointF(box.X + 7.1f * s, box.Y + 11.2f * s),
                new PointF(box.X + 12.1f * s, box.Y + 5.6f * s)
            ]);
        }
        e.Handled = true;
    }

    private void BuildFooter()
    {
        _footer.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        _footer.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
        _footer.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        _footer.Controls.Add(_footerLeft, 0, 0);
        _footer.Controls.Add(_footerRight, 1, 0);
        _footerLeft.Controls.Add(_manualP1);
        _footerRight.Controls.Add(_next);
        _manualP1.Margin = new Padding(0, 3, 0, 3);
        _next.Margin = new Padding(0, 3, 0, 3);
        _footer.Paint += (_, e) =>
        {
            using var pen = new Pen(UiTheme.Border);
            e.Graphics.DrawLine(pen, 0, 0, _footer.Width, 0);
        };
    }

    private void BuildShell()
    {
        _shell.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        _shell.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        _shell.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        _shell.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        _shell.Padding = new Padding(20, 10, 20, 10);
        _shell.Controls.Add(_header, 0, 0);
        _shell.Controls.Add(_stepper, 0, 1);
        _shell.Controls.Add(_contentHost, 0, 2);
        _shell.Controls.Add(_footer, 0, 3);
        Controls.Add(_shell);
        _shell.SizeChanged += (_, _) =>
        {
            UpdateTextWrap();
            UpdateDeviceCardHeight();
        };

        _next.Glyph = "\uE72A";
        _manual.Glyph = "\uE710";
        _manualP1.Glyph = "\uE710";
        _guide.Glyph = "\uE897";
        _local.Glyph = "\uE8E5";
        _secondary.Glyph = "\uE72C";
        _selectAll.Glyph = "\uE8B3";
        _rescan.Glyph = "\uE72C";
        UiTheme.StylePrimary(_next);
        foreach (Button button in new[] { _secondary, _local, _manual, _manualP1, _guide, _selectAll, _rescan }) UiTheme.StyleSecondary(button);
        _selectAll.MinimumSize = new Size(86, 32);
        _rescan.MinimumSize = new Size(86, 32);
    }

    private void ApplyTheme()
    {
        SuspendLayout();
        try
        {
            BackColor = UiTheme.Canvas;
            ForeColor = UiTheme.Text;
            ApplySurfaceColors(_shell, UiTheme.Canvas);
            _versionBadge.BackColor = UiTheme.AccentSoft;
            _apkBadge.BackColor = UiTheme.AccentSoft;
            _fixedPort.ForeColor = UiTheme.Text;
            _clean.ForeColor = UiTheme.Warning;
            _termuxNote.ForeColor = UiTheme.Warning;
            ApplyLabelRoles(this);
            StyleGridTheme();
            if (_page < 2) RefreshChecks();
            PerformLayout();
        }
        finally { ResumeLayout(true); }
        _footer.Invalidate();
        _shell.Invalidate(true);
        Invalidate();
    }

    private void ApplySurfaceColors(Control parent, Color background)
    {
        foreach (Control child in parent.Controls)
        {
            if (child is SurfacePanel surface)
            {
                surface.BackColor = surface.Alternate ? UiTheme.SurfaceAlt : UiTheme.Surface;
                ApplySurfaceColors(surface, surface.BackColor);
            }
            else if (child is FluentButton or FluentComboBox or StatusIcon or AccentProgressBar or WorkflowStepper or DeviceGrid or PictureBox)
            {
                // Custom-painted controls read colors from UiTheme directly.
            }
            else if (child is Label label)
            {
                label.BackColor = Color.Transparent;
            }
            else if (child is CheckBox check)
            {
                check.BackColor = Color.Transparent;
            }
            else
            {
                child.BackColor = background;
                ApplySurfaceColors(child, background);
            }
        }
    }

    private static Color RoleColor(TextRole role) => role switch
    {
        TextRole.Normal => UiTheme.Text,
        TextRole.Muted => UiTheme.Muted,
        TextRole.Accent => UiTheme.Accent,
        TextRole.Success => UiTheme.Success,
        TextRole.Warning => UiTheme.Warning,
        TextRole.Danger => UiTheme.Danger,
        _ => UiTheme.Text
    };

    private void ApplyLabelRoles(Control parent)
    {
        foreach (Control child in parent.Controls)
        {
            if (child is Label label && label.Tag is TextRole role)
                label.ForeColor = RoleColor(role);
            if (child.HasChildren) ApplyLabelRoles(child);
        }
    }

    private void StyleGridTheme()
    {
        _grid.BackgroundColor = UiTheme.Surface;
        _grid.GridColor = UiTheme.GridLine;
        _grid.DefaultCellStyle.BackColor = UiTheme.Surface;
        _grid.DefaultCellStyle.ForeColor = UiTheme.Text;
        _grid.DefaultCellStyle.SelectionBackColor = UiTheme.GridSelection;
        _grid.DefaultCellStyle.SelectionForeColor = UiTheme.Text;
        _grid.AlternatingRowsDefaultCellStyle.BackColor = UiTheme.GridAltRow;
        _grid.ColumnHeadersDefaultCellStyle.BackColor = UiTheme.GridHeader;
        _grid.ColumnHeadersDefaultCellStyle.ForeColor = UiTheme.Muted;
        _grid.ColumnHeadersDefaultCellStyle.SelectionBackColor = UiTheme.GridHeader;
        _grid.ColumnHeadersDefaultCellStyle.SelectionForeColor = UiTheme.Muted;
        foreach (DataGridViewRow row in _grid.Rows)
        {
            for (int c = 1; c <= 3; ++c) row.Cells[c].Style.ForeColor = UiTheme.Text;
            if (row.Cells[4].Tag is RowStatus status)
            {
                row.Cells[4].Style.ForeColor = RoleColor(status.Role);
                row.Cells[4].Style.Font = UiFont.ForText(row.Cells[4].Value?.ToString(), 9.5f, status.Weight);
            }
            if (row.Cells[5].Tag is string && row.Cells[5].Value is "—") row.Cells[5].Style.ForeColor = UiTheme.Muted;
        }
        _grid.Invalidate();
    }

    private void SetLabel(Label label, string text, float size, UiWeight weight, TextRole role)
    {
        label.Text = text;
        label.Font = UiFont.ForText(text, size, weight);
        label.ForeColor = RoleColor(role);
        label.Tag = role;
    }

    private void SetRowStatus(DataGridViewRow row, string text, TextRole role, UiWeight weight)
    {
        var cell = row.Cells[4];
        cell.Value = text;
        cell.Style.ForeColor = RoleColor(role);
        cell.Style.Font = UiFont.ForText(text, 9.5f, weight);
        cell.Tag = new RowStatus(role, weight);
    }

    private static string StripStatusPrefix(string text) => text.TrimStart('○', '✓', ' ', '\u00A0');

    private async void StartDiscovery(object? sender, EventArgs e)
    {
        _detectionTimer.Start();
        await Task.WhenAll(DownloadAsync(), DetectOnWelcomeAsync());
    }

    private void UpdateWindowLimits()
    {
        int Px(int value) => LogicalToDeviceUnits(value);
        var area = Screen.FromControl(this).WorkingArea;
        var work = area.Size;
        var header = _grid.ColumnHeadersDefaultCellStyle.Font ?? UiFont.Latin(9f, UiWeight.SemiBold);
        int[] baseWidths = [66, 90, 120, 110, 150, 96];
        foreach (DataGridViewColumn column in _grid.Columns)
        {
            int title = TextRenderer.MeasureText(column.HeaderText, header).Width + Px(24);
            column.MinimumWidth = Math.Max(title, Px(baseWidths[Math.Min(column.Index, baseWidths.Length - 1)]));
        }
        _grid.ColumnHeadersHeight = Px(38);
        _grid.RowTemplate.Height = Px(40);
        foreach (DataGridViewRow row in _grid.Rows) row.Height = Px(40);
        int columns = _grid.Columns.Cast<DataGridViewColumn>().Sum(c => c.MinimumWidth);
        int cardButtons = Math.Max(_secondary.PreferredSize.Width + _local.PreferredSize.Width + Px(16),
            _manual.PreferredSize.Width + _guide.PreferredSize.Width + Px(16));
        int width = Math.Max(Px(880), Math.Max(columns + Px(88), cardButtons + Px(140)));
        var content = new Size(width, Px(360));
        var outer = SizeFromClientSize(content);
        MinimumSize = new Size(Math.Min(work.Width, outer.Width), Math.Min(work.Height, outer.Height));
        AutoScrollMinSize = content;
        if (WindowState == FormWindowState.Normal)
        {
            Size = new Size(Math.Min(work.Width, Math.Max(Width, MinimumSize.Width)), Math.Min(work.Height, Math.Max(Height, MinimumSize.Height)));
            if (Bounds.IntersectsWith(area))
                Location = new Point(Math.Clamp(Left, area.Left, area.Right - Width),
                    Math.Clamp(Top, area.Top, area.Bottom - Height));
        }
        UpdateTextWrap();
    }

    private void UpdateTextWrap()
    {
        if (_shell.IsDisposed) return;
        int Px(int value) => LogicalToDeviceUnits(value);
        int inner = Math.Max(Px(360), ClientSize.Width - _shell.Padding.Horizontal);
        int cardInner = Math.Max(Px(180), (inner - Px(14)) / 2 - Px(44));
        foreach (var label in new[] { _updateDescription, _connectDescription, _download0, _connected0 })
            label.MaximumSize = new Size(cardInner, 0);
        int optionCol = Math.Max(Px(200), inner - Px(68));
        _portNote.MaximumSize = new Size(optionCol, 0);
        _termuxNote.MaximumSize = new Size(Math.Max(Px(200), inner - Px(44)), 0);
        _upgradeHint.MaximumSize = new Size(Math.Max(Px(220), inner - Px(48)), 0);
        _resultsSubtitle.MaximumSize = new Size(Math.Max(Px(220), inner - Px(48)), 0);
        _status.MaximumSize = new Size(Math.Max(Px(160), cardInner), 0);
        _notice.MaximumSize = new Size(Math.Max(Px(220), inner - Px(24)), 0);
        _emptyLabel.MaximumSize = new Size(0, 0);
        UpdateStatusStripHeight();
    }

    private void UpdateStatusStripHeight()
    {
        if (_statusStrip.IsDisposed) return;
        int Px(int value) => LogicalToDeviceUnits(value);
        int inner = Math.Max(Px(360), ClientSize.Width - _shell.Padding.Horizontal);
        int colWidth = Math.Max(Px(140), (inner - Px(24)) / 3);
        int textWidth = Math.Max(Px(70), colWidth - Px(42));
        int Measure(Label label)
        {
            string text = string.IsNullOrEmpty(label.Text) ? " " : label.Text;
            return TextRenderer.MeasureText(text, label.Font, new Size(textWidth, int.MaxValue),
                TextFormatFlags.WordBreak | TextFormatFlags.NoPrefix).Height;
        }
        int textHeight = Math.Max(Measure(_download1), Math.Max(Measure(_connected1), Measure(_versions1)));
        int height = Math.Max(Px(24), textHeight) + _statusStrip.Padding.Vertical + Px(2);
        if (_statusStrip.Height != height) _statusStrip.Height = height;
        _statusStrip.Invalidate();
    }

    private void UpdateDeviceCardHeight()
    {
        if (_shell.IsDisposed) return;
        int Px(int value) => LogicalToDeviceUnits(value);
        int rows = Math.Clamp(_grid.Rows.Count, 1, 4);
        int gridHeight = _grid.ColumnHeadersHeight + rows * _grid.RowTemplate.Height + Px(4);
        if (_gridHost.Height != gridHeight) _gridHost.Height = gridHeight;
    }

    private void FitWindowHeight()
    {
        if (!IsHandleCreated || WindowState != FormWindowState.Normal) return;
        int Px(int value) => LogicalToDeviceUnits(value);
        UpdateDeviceCardHeight();
        PerformLayout();
        int contentHeight;
        if (_page == 0)
        {
            contentHeight = Math.Max(_updateCard.PreferredSize.Height, _welcomeCard.PreferredSize.Height) + Px(2);
        }
        else
        {
            var content = _page == 1 ? _page1Content : _page == 2 ? _page2Content : _page3Content;
            contentHeight = content.PreferredSize.Height + Px(2);
        }
        int chrome = _shell.Padding.Vertical + _header.Height + _header.Margin.Vertical
                   + _stepper.Height + _stepper.Margin.Vertical
                   + _footer.Height + _footer.Margin.Vertical + Px(2);
        int target = Math.Max(Px(330), chrome + contentHeight);
        var area = Screen.FromControl(this).WorkingArea;
        int maxClient = Math.Max(Px(330), area.Height - (Height - ClientSize.Height));
        target = Math.Min(target, maxClient);
        if (Math.Abs(ClientSize.Height - target) > 2)
            ClientSize = new Size(ClientSize.Width, target);
    }

    private DataGridViewRow[] Selected() => _grid.Rows.Cast<DataGridViewRow>()
        .Where(row => row.Cells[0].Value is true && row.Tag is Device).ToArray();

    private void PopulateLanguageOptions()
    {
        _changingLanguage = true;
        try
        {
            _language.Clear();
            _language.Add(new LanguageOption("auto", $"{L("自动", "Automatic")} ({UiText.LanguageName(UiText.SystemLanguageCode)})"));
            foreach (var (code, name) in new[]
            {
                ("en", "English"), ("es", "Español"), ("fr", "Français"), ("de", "Deutsch"),
                ("it", "Italiano"), ("cz", "Čeština"), ("hu", "Magyar"), ("ja", "日本語"),
                ("kr", "한국어"), ("zh-tw", "繁體中文"), ("zh-cn", "简体中文")
            })
                _language.Add(new LanguageOption(code, name));
            int selected = Enumerable.Range(0, _language.Count)
                .FirstOrDefault(index => ((LanguageOption)_language[index]!).Code == UiText.LanguageSelection);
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
        _title.Text = "LinkHub Updater";
        _title.Font = UiFont.Latin(21f, UiWeight.Bold);
        _versionBadge.Text = $"v{typeof(UpdaterForm).Assembly.GetName().Version?.ToString(3)}";
        _versionBadge.Font = UiFont.Latin(8.5f, UiWeight.SemiBold);
        SetLabel(_updateTitle, L("升级文件", "Update file"), 12.5f, UiWeight.SemiBold, TextRole.Normal);
        SetLabel(_updateDescription, L("从 Cloudflare 下载最新 LinkHub APK，或安装本地 APK 文件。", "Download the latest LinkHub APK from Cloudflare or install a local file."), 9.5f, UiWeight.Regular, TextRole.Muted);
        SetLabel(_welcomeTitle, L("设备连接", "Device connection"), 12.5f, UiWeight.SemiBold, TextRole.Normal);
        SetLabel(_connectDescription, L("让电脑和 LinkHub 连接同一局域网并开启无线调试，工具会自动发现设备。", "Connect your PC and LinkHub to the same local network and turn on Wireless debugging. Devices are discovered automatically."), 9.5f, UiWeight.Regular, TextRole.Muted);
        SetLabel(_deviceTitle, LF("设备（{0}）", "Devices ({0})", _grid.Rows.Count), 11.5f, UiWeight.SemiBold, TextRole.Normal);
        SetLabel(_emptyLabel, L("尚未连接设备。请使用手动连接填写设备 IP 和端口。", "No devices connected. Use Manual connection to enter an IP and port."), 10f, UiWeight.Regular, TextRole.Muted);
        _emptyLabel.TextAlign = ContentAlignment.MiddleCenter;
        _termuxNote.Text = TermuxPrompt;
        _termuxNote.Font = UiFont.ForText(TermuxPrompt, 9f, UiWeight.Regular);
        _termuxNote.Tag = TextRole.Warning;
        _termux.HeaderText = TermuxHeader;
        _clean.Text = CleanLabel;
        _fixedPort.Text = PortOptionLabel;
        _portNote.Text = PortNoteText;
        _portNote.Font = UiFont.ForText(PortNoteText, 9f, UiWeight.Regular);
        _portNote.Tag = TextRole.Muted;
        _secondary.Text = L("重新下载", "Download again");
        _local.Text = L("本地APK安装", "Install local APK");
        _manual.Text = L("手动连接", "Manual connection");
        _manualP1.Text = L("手动连接设备", "Connect device manually");
        _guide.Text = L("查看图文说明", "Setup guide");
        _selectAll.Text = L("全选", "Select all");
        _rescan.Text = L("重新扫描", "Rescan");
        _grid.Columns[0].HeaderText = L("选择", "Select");
        _grid.Columns[2].HeaderText = L("IP 和端口", "IP and port");
        _grid.Columns[3].HeaderText = L("版本比对", "Versions");
        _grid.Columns[4].HeaderText = L("状态", "Status");
        string headers = string.Join(" ", _grid.Columns.Cast<DataGridViewColumn>().Select(c => c.HeaderText));
        _grid.ColumnHeadersDefaultCellStyle.Font = UiFont.ForText(headers, 9f, UiWeight.SemiBold);
        _grid.DefaultCellStyle.Font = UiFont.ForText(headers, 9.5f, UiWeight.Regular);
        _upgradeHint.Text = L("请保持 LinkHub 和电脑的网络连接。", "Keep your PC and LinkHub connected to the network.");
        _upgradeHint.Font = UiFont.ForText(_upgradeHint.Text, 9.5f, UiWeight.Regular);
        _upgradeHint.Tag = TextRole.Muted;
        SetLabel(_resultsTitle, L("升级结果", "Upgrade results"), 12.5f, UiWeight.SemiBold, TextRole.Normal);
        SetLabel(_resultsSubtitle, L("查看各台 LinkHub 的升级结果。", "Review the result for each LinkHub."), 9.5f, UiWeight.Regular, TextRole.Muted);
        SetLabel(_verifiedLabel, L("验证通过", "Verified"), 9f, UiWeight.Regular, TextRole.Muted);
        SetLabel(_warningLabel, L("有提示", "With warnings"), 9f, UiWeight.Regular, TextRole.Muted);
        SetLabel(_failedLabel, L("失败", "Failed"), 9f, UiWeight.Regular, TextRole.Muted);
        SetLabel(_cancelledLabel, L("已取消", "Cancelled"), 9f, UiWeight.Regular, TextRole.Muted);
        _verifiedCount.ForeColor = UiTheme.Success;
        _warningCount.ForeColor = UiTheme.Warning;
        _failedCount.ForeColor = UiTheme.Danger;
        _cancelledCount.ForeColor = UiTheme.Muted;
        PopulateLanguageOptions();
        RefreshPage();
        UpdateTextWrap();
        UpdateWindowLimits();

        foreach (DataGridViewRow row in _grid.Rows)
        {
            if (row.Cells.Count > 4 && row.Cells[4].Value is string value)
            {
                string translated = UiText.TranslateExisting(value);
                row.Cells[4].Value = translated;
                if (row.Cells[4].Tag is RowStatus rs)
                    row.Cells[4].Style.Font = UiFont.ForText(translated, 9.5f, rs.Weight);
            }
        }
        SetLabel(_status, status, 9.5f, UiWeight.Regular, _status.Tag is TextRole r ? r : TextRole.Muted);
        if (marquee) Meter(null, meter);
        else Meter(progress, meter);
        _language.Enabled = _page != 2;
    }

    private void RefreshChecks()
    {
        if (_page >= 2) return;
        var selected = Selected();
        string downloadText = _apk is null ? L("○  准备升级文件", "○  Prepare update") : LF("✓  升级文件（版本 {0}）", "✓  Update ready (version {0})", _apk.Version);
        string downloadClean = StripStatusPrefix(downloadText);
        var downloadRole = _apk is null ? TextRole.Muted : TextRole.Normal;
        SetLabel(_download0, downloadClean, 10.5f, UiWeight.SemiBold, downloadRole);
        SetLabel(_download1, downloadClean, 9.5f, UiWeight.Medium, downloadRole);
        _downloadIcon0.Kind = _downloadKind;
        _downloadIcon1.Kind = _downloadKind;
        _apkBadge.Visible = _apk is not null;
        if (_apk is not null) _apkBadge.Text = $"v{_apk.Version}";
        _apkBadge.Font = UiFont.Latin(9f, UiWeight.SemiBold);
        _apkBadge.ForeColor = UiTheme.Accent;
        _apkBadge.Tag = TextRole.Accent;

        if (_page == 0)
        {
            string connectedText = StripStatusPrefix(_initialConnection());
            TextRole connectedRole = _connectionKind switch
            {
                StatusKind.Error => TextRole.Danger,
                StatusKind.Warning => TextRole.Warning,
                StatusKind.Pending => TextRole.Muted,
                _ => TextRole.Normal
            };
            SetLabel(_connected0, connectedText, 10.5f, UiWeight.SemiBold, connectedRole);
            _connectedIcon0.Kind = _connectionKind;
        }
        else
        {
            _connectedIcon0.Kind = _connectionKind;
        }

        int connected = _grid.Rows.Count;
        string connectedPage = connected == 0 ? L("○  连接设备调试端口", "○  Connect devices") : LF("✓  连接设备调试端口（{0} 台）", "✓  Connected devices ({0})", connected);
        SetLabel(_connected1, StripStatusPrefix(connectedPage), 9.5f, UiWeight.Medium, connected == 0 ? TextRole.Muted : TextRole.Normal);
        _connectedIcon1.Kind = connected == 0 ? StatusKind.Pending : StatusKind.Success;
        _versions1.Text = selected.Length switch
        {
            0 => L("○  版本比对", "○  Check versions"),
            1 => LF("✓  版本对比通过（{0} > {1}）", "✓  Version check passed ({0} > {1})", _apk?.Version, ((Device)selected[0].Tag!).Version),
            _ => LF("✓  版本对比通过（{0} 台，各设备版本见表格）", "✓  Version check passed for {0} devices. See the table for details.", selected.Length)
        };
        SetLabel(_versions1, StripStatusPrefix(_versions1.Text), 9.5f, UiWeight.Medium, selected.Length == 0 ? TextRole.Muted : TextRole.Normal);
        _versionsIcon1.Kind = selected.Length == 0 ? StatusKind.Pending : StatusKind.Success;
        UpdateStatusStripHeight();
        _language.Enabled = _page != 2;
        _next.Enabled = !_busy && _apk is not null && (_page == 0 ? _detected.Count > 0 : selected.Length > 0);
    }

    private void RefreshPage()
    {
        var batch = new LayoutBatch(this);
        var targetPage = _page switch { 0 => _page0, 1 => _page1, 2 => _page2, _ => _page3 };
        _page0.Visible = ReferenceEquals(targetPage, _page0);
        _page1.Visible = ReferenceEquals(targetPage, _page1);
        _page2.Visible = ReferenceEquals(targetPage, _page2);
        _page3.Visible = ReferenceEquals(targetPage, _page3);
        if (_page > 0)
        {
            var targetContent = _page == 1 ? _page1Content : _page == 2 ? _page2Content : _page3Content;
            int row = _page == 1 ? 3 : 1;
            if (_deviceCard.Parent != targetContent)
            {
                _deviceCard.Parent?.Controls.Remove(_deviceCard);
                targetContent.Controls.Add(_deviceCard, 0, row);
            }
            _deviceCard.Dock = DockStyle.Fill;
            _deviceCard.Margin = new Padding(0);
        }
        _deviceCard.Visible = _page > 0;
        _deviceLayout.Dock = DockStyle.Fill;
        _grid.ReadOnly = _page >= 2;
        _grid.Columns[0].Visible = _page == 1;
        bool empty = _page == 1 && _grid.Rows.Count == 0;
        _grid.Visible = !empty;
        _emptyLabel.Visible = empty;
        if (empty) _emptyLabel.BringToFront();
        _termuxNote.Visible = _page == 1 && _grid.Rows.Cast<DataGridViewRow>().Any(r => r.Tag is Device { HasTermux: true });
        _termux.Visible = _termuxNote.Visible;
        _notice.Visible = _page == 1 && _notice.Text.Length > 0;
        _manualP1.Visible = _page == 1;
        _selectAll.Visible = _page == 1;
        _rescan.Visible = _page == 1;
        _next.Glyph = _page switch { 0 => "\uE72A", 1 => "\uE74A", 2 => "\uE895", _ => "\uE73E" };
        _next.Text = _page switch { 0 => L("继续", "Continue"), 1 => L("下一步 · 升级", "Update"), 2 => L("升级中", "Updating"), _ => L("关闭", "Close") };
        if (_page >= 2) _next.Enabled = _page == 3;
        _secondary.Enabled = !_busy;
        _selectAll.Enabled = !_busy;
        _rescan.Enabled = !_busy;
        _manual.Enabled = !_busy;
        _manualP1.Enabled = !_busy;
        _stepper.SetLabels(L("升级文件", "Update file"), L("选择设备", "Select devices"), L("升级与验证", "Upgrade & verify"));
        _stepper.SetProgress(_page switch { 0 => 0, 1 => 1, _ => 2 }, _page == 3);
        SetLabel(_deviceTitle, LF("设备（{0}）", "Devices ({0})", _grid.Rows.Count), 11.5f, UiWeight.SemiBold, TextRole.Normal);
        RefreshChecks();
        batch.Dispose();
        UpdateTextWrap();
        UpdateDeviceCardHeight();
        PerformLayout();
        FitWindowHeight();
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
            _connectionKind = devices.Count > 0 ? StatusKind.Success : StatusKind.Pending;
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
            _connectionKind = StatusKind.Warning;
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
        if (value is int number)
        {
            _bar.PreciseValue = 0;
            if (_bar.Value != number) _bar.Value = number;
            else _bar.Invalidate();
        }
        if (!string.Equals(_meter.Text, label, StringComparison.Ordinal))
        {
            _meter.Text = label;
            _meter.Font = UiFont.ForText(label, 9f, UiWeight.SemiBold);
        }
        _meter.ForeColor = UiTheme.Accent;
        _meter.Tag = TextRole.Accent;
    }

    private void MeterPrecise(double? percent, string label)
    {
        var style = percent is null ? ProgressBarStyle.Marquee : ProgressBarStyle.Continuous;
        if (_bar.Style != style) _bar.Style = style;
        if (percent is double value)
        {
            int whole = (int)Math.Clamp(value, 0, 100);
            _bar.PreciseValue = value;
            if (_bar.Value != whole) _bar.Value = whole;
            else _bar.Invalidate();
        }
        if (!string.Equals(_meter.Text, label, StringComparison.Ordinal))
        {
            _meter.Text = label;
            _meter.Font = UiFont.ForText(label, 9f, UiWeight.SemiBold);
        }
        _meter.ForeColor = UiTheme.Accent;
        _meter.Tag = TextRole.Accent;
    }

    private void UpdateUpgradeProgress(int percent)
    {
        int value = Math.Clamp(percent, 0, 100);
        _upgradeBar.PreciseValue = value;
        if (_upgradeBar.Value != value) _upgradeBar.Value = value;
        else _upgradeBar.Invalidate();
        SetLabel(_upgradePercent, $"{value}%", 17f, UiWeight.Bold, TextRole.Accent);
    }

    private async Task DownloadAsync(string? localPath = null)
    {
        _downloadSource?.Cancel();
        using var operation = CancellationTokenSource.CreateLinkedTokenSource(_lifetime.Token);
        _downloadSource = operation;
        _local.Enabled = localPath == null;
        _busy = true;
        _apk = null;
        _downloadKind = StatusKind.Active;
        SetLabel(_status, localPath != null ? L("正在检查本地 APK…", "Checking local APK…") : L("正在比对本地缓存和服务器上的升级文件…", "Comparing the cached APK with the server…"), 9.5f, UiWeight.Regular, TextRole.Muted);
        Meter(null, L("正在检查升级文件", "Checking update"));
        RefreshPage();
        try
        {
            var progress = new Progress<Transfer>(p =>
            {
                if (operation != _downloadSource || _closing || !_busy || _page != 0) return;
                string amount = $"{p.Bytes / 1048576d:N1} MB";
                if (p.Total is long total && total > 0)
                {
                    string totalText = $"{total / 1048576d:N1} MB";
                    double precise = 100d * p.Bytes / total;
                    MeterPrecise(precise, LF("正在下载 {0:0.0}% · {1} / {2}", "Downloading {0:0.0}% · {1} / {2}", precise, amount, totalText));
                    string status = L("正在下载升级文件…", "Downloading update…");
                    if (!string.Equals(_status.Text, status, StringComparison.Ordinal))
                        SetLabel(_status, status, 9.5f, UiWeight.Regular, TextRole.Muted);
                }
                else
                {
                    MeterPrecise(null, LF("Downloaded {0}", "已下载 {0}", amount));
                    string status = L("服务器未提供文件总大小。", "The server did not report a file size.");
                    if (!string.Equals(_status.Text, status, StringComparison.Ordinal))
                        SetLabel(_status, status, 9.5f, UiWeight.Regular, TextRole.Muted);
                }
            });
            var apk = localPath == null
                ? await UpdateFile.DownloadAsync(progress, operation.Token)
                : await UpdateFile.LoadLocalAsync(localPath, operation.Token);
            if (_closing || operation != _downloadSource) return;
            _apk = apk;
            _downloadKind = StatusKind.Success;
            Diagnostics.Record("APK", $"{apk.Version} SHA256={apk.Sha256}");
            Meter(100, localPath != null ? L("本地 APK 已加载", "Local APK loaded") : apk.Reused ? L("缓存已验证 100%", "Cache verified 100%") : L("下载 100%", "Downloaded 100%"));
            string message = localPath != null ? $"SHA-256  {apk.Sha256}" : apk.Reused
                ? L("本地 APK 与云端一致，已使用缓存。自动发现设备后可点击继续，也可手动连接。", "The cached APK matches the server. Continue after a device is discovered, or connect manually.")
                : L("下载完成，升级文件已保存到 Cache。自动发现设备后可点击继续，也可手动连接。", "APK saved to Cache. Continue after a device is discovered, or connect manually.");
            SetLabel(_status, message, 9.5f, UiWeight.Regular, TextRole.Muted);
        }
        catch (Exception ex) when (!_closing)
        {
            if (operation != _downloadSource) return;
            Diagnostics.Record("APK", ex.Message);
            _downloadKind = StatusKind.Error;
            SetLabel(_status, Short(ex switch
            {
                UnauthorizedAccessException when localPath != null => L("无法读取所选 APK，请检查文件权限。", "Cannot read this APK. Check file permissions."),
                UnauthorizedAccessException => L("无法写入软件目录下的 Cache。请把整套软件解压到可写目录后重试。", "Cannot write to Cache. Extract the entire ZIP to a writable folder and try again."),
                OperationCanceledException => L("检查或下载超时，请重试。", "Request timed out. Try again."),
                _ => ex.Message
            }), 9.5f, UiWeight.Regular, TextRole.Danger);
            Meter(0, L("升级文件尚未就绪", "Update file unavailable"));
        }
        catch (Exception) when (_closing) { }
        finally
        {
            if (_downloadSource == operation)
            {
                _downloadSource = null;
                _busy = false;
                if (!_closing)
                {
                    _local.Enabled = true;
                    RefreshPage();
                }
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
        _busy = true;
        _manual.Enabled = false;
        _manualP1.Enabled = false;
        _connectionKind = StatusKind.Active;
        _initialConnection = () => L("正在连接指定设备…", "Connecting to the specified device…");
        if (_page == 1) SetLabel(_notice, StripStatusPrefix(_initialConnection()), 9.5f, UiWeight.Regular, TextRole.Muted);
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
            _connectionKind = StatusKind.Success;
            _initialConnection = () => LF("✓  已手动连接 {0} 台设备", "✓  Manually connected devices ({0})", devices.Count);
            Diagnostics.Record(device.Endpoint, $"{device.Model} v{device.Version}");
            if (_page == 1)
            {
                _notice.Text = "";
                ShowDevices(_detected, previouslySelected);
            }
        }
        catch (Exception ex) when (!_closing)
        {
            Diagnostics.Record(dialog.Endpoint, ex.Message);
            _connectionKind = StatusKind.Error;
            _initialConnection = () => L("手动连接失败，请检查 IP、端口和设备授权。", "Manual connection failed. Check the IP, port and device authorization.");
            string message = Short(ex.Message);
            if (_page == 1) SetLabel(_notice, message, 9.5f, UiWeight.Regular, TextRole.Danger);
            MessageBox.Show(this, message);
        }
        catch (Exception) when (_closing) { }
        finally
        {
            _busy = false;
            if (!_closing)
            {
                _manual.Enabled = true;
                _manualP1.Enabled = true;
                RefreshPage();
            }
        }
    }

    private async Task DiscoverAsync()
    {
        if (_busy || _apk is null || _closing) return;
        _busy = true;
        SetLabel(_notice, L("正在自动发现设备并读取已安装版本…", "Discovering devices and reading installed versions…"), 9.5f, UiWeight.Regular, TextRole.Muted);
        RefreshPage();
        try
        {
            var devices = await FindDevicesAsync();
            if (_closing) return;
            _detected = devices;
            _notice.Text = "";
            ShowDevices(devices);
        }
        catch (Exception ex) when (!_closing)
        {
            Diagnostics.Record("ADB", ex.Message);
            SetLabel(_notice, Short(ex.Message), 9.5f, UiWeight.Regular, TextRole.Danger);
        }
        catch (Exception) when (_closing) { }
        finally
        {
            _busy = false;
            if (!_closing) RefreshPage();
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
        RefreshPage();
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
            string status = eligible ? L("可以升级", "Ready to update") : L("当前版本已达到或高于升级包", "Already up to date or newer");
            int index = _grid.Rows.Add(selected, device.Model, device.Endpoint,
                $"{apk.Version} {comparison} {device.Version}", status);
            var row = _grid.Rows[index];
            row.Tag = device;
            row.Cells[0].ReadOnly = !eligible;
            foreach (int col in new[] { 1, 2, 3 })
            {
                row.Cells[col].Style.Font = col == 1 ? UiFont.ForText(device.Model, 9.5f, UiWeight.Regular) : UiFont.Latin(9.5f, UiWeight.Regular);
                row.Cells[col].Style.ForeColor = UiTheme.Text;
            }
            SetRowStatus(row, status, eligible ? TextRole.Normal : TextRole.Muted, eligible ? UiWeight.Medium : UiWeight.Regular);
            if (!device.HasTermux)
            {
                row.Cells[_termux.Index] = new DataGridViewTextBoxCell();
                row.Cells[_termux.Index].ReadOnly = true;
                row.Cells[_termux.Index].Value = "—";
                row.Cells[_termux.Index].Style.Font = UiFont.Latin(9.5f, UiWeight.Regular);
                row.Cells[_termux.Index].Style.ForeColor = UiTheme.Muted;
                row.Cells[_termux.Index].Tag = "termux-none";
            }
            else
            {
                row.Cells[_termux.Index].Value = eligible && _removeTermux.Contains(KeyFor(device));
                row.Cells[_termux.Index].ReadOnly = !eligible;
            }
        }
        _notice.Text = "";
        SetLabel(_deviceTitle, LF("设备（{0}）", "Devices ({0})", devices.Count), 11.5f, UiWeight.SemiBold, TextRole.Normal);
        RefreshChecks();
        UpdateDeviceCardHeight();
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
        if (clean)
        {
            _busy = true;
            _next.Enabled = false;
            try
            {
                foreach (var row in rows)
                {
                    var target = (Device)row.Tag!;
                    try
                    {
                        await _adb.ValidateCleanInstallAsync(target, _lifetime.Token);
                    }
                    catch (IOException ex)
                    {
                        _busy = false;
                        RefreshPage();
                        string hint = L("取消勾选「全新安装」即可正常升级；删除 Termux 不需要开启「全新安装」。", "Clear Clean install to perform a normal update. Removing Termux does not require Clean install.");
                        MessageBox.Show(this, $"{target.Model} · {target.Endpoint}\n\n{ex.Message}\n\n{hint}", CleanLabel, MessageBoxButtons.OK, MessageBoxIcon.Warning);
                        return;
                    }
                    catch (OperationCanceledException)
                    {
                        _busy = false;
                        RefreshPage();
                        return;
                    }
                }
            }
            catch { _busy = false; RefreshPage(); throw; }
        }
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
            SetLabel(_upgradeTitle, LF("正在升级 {0} 台设备…", "Updating {0} device(s)…", rows.Length), 12.5f, UiWeight.SemiBold, TextRole.Normal);
            SetLabel(_upgradeHint, L("请保持 LinkHub 和电脑的网络连接。", "Keep your PC and LinkHub connected to the network."), 9.5f, UiWeight.Regular, TextRole.Muted);
            UpdateUpgradeProgress(0);
            RefreshPage();
        }
        var percentages = new int[rows.Length];
        int succeeded = 0;
        int warnings = 0;
        int cancelled = 0;
        var limiter = new SemaphoreSlim(clean ? 1 : 3);
        await Task.WhenAll(rows.Select(UpgradeOneAsync));
        limiter.Dispose();
        _busy = false;
        _page = 3;
        int failed = rows.Length - succeeded - cancelled;
        _verifiedCount.Text = succeeded.ToString();
        _warningCount.Text = warnings.ToString();
        _failedCount.Text = failed.ToString();
        _cancelledCount.Text = cancelled.ToString();
        _verifiedCount.ForeColor = UiTheme.Success;
        _warningCount.ForeColor = UiTheme.Warning;
        _failedCount.ForeColor = UiTheme.Danger;
        _cancelledCount.ForeColor = UiTheme.Muted;
        _cancelledTile.Visible = cancelled > 0;
        RefreshPage();

        async Task UpgradeOneAsync(DataGridViewRow row, int index)
        {
            SetRowStatus(row, L("等待升级", "Queued"), TextRole.Muted, UiWeight.Regular);
            await limiter.WaitAsync();
            bool finished = false;
            bool completedSuccessfully = false;
            try
            {
                var device = (Device)row.Tag!;
                string activity = L("正在连接", "Connecting");
                SetRowStatus(row, activity, TextRole.Normal, UiWeight.Regular);
                var stage = new Progress<string>(value =>
                {
                    if (finished || activity == value) return;
                    activity = value;
                    Diagnostics.Record(device.Endpoint, value);
                    if (percentages[index] < 100)
                        SetRowStatus(row, LF("{0} · {1}%", "{0} · {1}%", activity, percentages[index]), TextRole.Normal, UiWeight.Regular);
                });
                var progress = new Progress<int>(value =>
                {
                    if (finished || value <= percentages[index] || value >= 100) return;
                    percentages[index] = Math.Max(value, percentages[index]);
                    if (_page == 2)
                    {
                        SetRowStatus(row, LF("{0} · {1}%", "{0} · {1}%", activity, percentages[index]), TextRole.Normal, UiWeight.Regular);
                        int total = (int)percentages.Average();
                        UpdateUpgradeProgress(total);
                    }
                });
                string? warning = await _adb.UpgradeAsync(device, apk, fixedPort, progress, stage, _lifetime.Token, clean ? ConfirmClean : null, removals.Contains(row));
                ++succeeded;
                if (warning is not null) ++warnings;
                completedSuccessfully = true;
                SetRowStatus(row, warning ?? L("✓ 升级成功，已打开 App", "✓ Updated and launched"),
                    warning is null ? TextRole.Success : TextRole.Warning, UiWeight.SemiBold);
            }
            catch (OperationCanceledException) when (clean && !_lifetime.IsCancellationRequested)
            {
                cancelled++;
                SetRowStatus(row, L("已取消，未卸载。", "Cancelled. Nothing removed."), TextRole.Muted, UiWeight.Regular);
            }
            catch (Exception ex)
            {
                string text = !clean && ex.Message.Contains("INSTALL_FAILED_INSUFFICIENT_STORAGE", StringComparison.Ordinal)
                    ? L("失败：设备可用安装空间不足。", "Failed – insufficient device storage.")
                    : LF("失败：{0}", "Failed – {0}", Short(UiText.TranslateExisting(ex.Message)));
                SetRowStatus(row, text, TextRole.Danger, UiWeight.Regular);
            }
            finally
            {
                finished = true;
                Diagnostics.Record(((Device)row.Tag!).Endpoint, row.Cells[4].Value?.ToString());
                if (completedSuccessfully) percentages[index] = 100;
                int total = (int)percentages.Average();
                UpdateUpgradeProgress(total);
                limiter.Release();
            }
        }
    }

    private static string Short(string text)
    {
        text = text.Trim();
        return text.Length > 320 ? text[..320] + "…" : text;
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
}
