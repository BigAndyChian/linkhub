using System.Drawing.Drawing2D;
using System.Globalization;
using System.Runtime.InteropServices;

namespace LinkHubUpdater;

internal sealed partial class UpdaterForm : Form
{
    private readonly Adb _adb = new();
    private readonly CancellationTokenSource _lifetime = new();

    // Shell: custom title bar, header, stepper, content, footer.
    private readonly TitleBar _titleBar = new();
    private readonly BrandMark _brandMark = new() { Margin = new Padding(0, 0, 10, 0) };
    private readonly Label _title = new() { AutoSize = true, Margin = new Padding(0), BackColor = Color.Transparent };
    private readonly Chip _versionBadge = new()
    {
        Tone = ChipTone.Neutral, Pill = false, Mono = true, FontSize = 8.25f,
        Margin = new Padding(12, 0, 0, 0), HorizontalPadding = 10
    };
    private readonly FluentComboBox _language = new() { Width = 190, Height = 36, Margin = new Padding(0), FontSize = 9.25f };
    private readonly WorkflowStepper _stepper = new() { Dock = DockStyle.Fill, Margin = new Padding(0) };
    private readonly MonoLabel _footerHint = new()
    {
        SizePt = 7.75f, Weight = UiWeight.Medium, Tracking = 0.7f, ForeColor = UiTheme.Muted,
        Anchor = AnchorStyles.Left, Margin = new Padding(0), BackColor = Color.Transparent
    };

    // Welcome page (01).
    private readonly StatusIcon _downloadIcon0 = new() { Size = new Size(22, 22), Margin = new Padding(0, 0, 9, 0), Anchor = AnchorStyles.Left };
    private readonly StatusIcon _connectedIcon0 = new() { Size = new Size(22, 22), Margin = new Padding(0, 0, 9, 0), Anchor = AnchorStyles.Left };
    private readonly Label _download0 = new() { AutoSize = true, Margin = new Padding(0), BackColor = Color.Transparent };
    private readonly Label _connected0 = new() { AutoSize = true, Margin = new Padding(0), BackColor = Color.Transparent };
    private readonly Chip _apkBadge = new() { Tone = ChipTone.Muted, Pill = true, Mono = false, FontSize = 8.25f, Weight = UiWeight.SemiBold, HorizontalPadding = 10, Anchor = AnchorStyles.Right, Margin = new Padding(8, 2, 0, 0) };
    private readonly Chip _connectChip = new() { Tone = ChipTone.Muted, Pill = true, Mono = false, FontSize = 8.25f, Weight = UiWeight.SemiBold, HorizontalPadding = 10, Anchor = AnchorStyles.Right, Margin = new Padding(8, 2, 0, 0) };
    private readonly MonoLabel _updateEyebrow = new() { Text = "01 — UPDATE FILE", SizePt = 7.75f, Weight = UiWeight.SemiBold, Tracking = 0.9f, ForeColor = UiTheme.Accent, Margin = new Padding(0), BackColor = Color.Transparent };
    private readonly MonoLabel _connectEyebrow = new() { Text = "02 — DEVICE CONNECTION", SizePt = 7.75f, Weight = UiWeight.SemiBold, Tracking = 0.9f, ForeColor = UiTheme.Accent, Margin = new Padding(0), BackColor = Color.Transparent };
    private readonly MonoLabel _upgradeEyebrow = new() { Text = "03 — UPGRADE & VERIFY", SizePt = 7.75f, Weight = UiWeight.SemiBold, Tracking = 0.9f, ForeColor = UiTheme.Accent, Margin = new Padding(0), BackColor = Color.Transparent };
    private readonly MonoLabel _resultsEyebrow = new() { Text = "03 — UPGRADE & VERIFY", SizePt = 7.75f, Weight = UiWeight.SemiBold, Tracking = 0.9f, ForeColor = UiTheme.Accent, Margin = new Padding(0), BackColor = Color.Transparent };
    private readonly Label _updateTitle = new() { AutoSize = true, Margin = new Padding(0), BackColor = Color.Transparent };
    private readonly Label _updateDescription = new() { AutoSize = true, Margin = new Padding(0, 8, 0, 0), BackColor = Color.Transparent };
    private readonly Label _welcomeTitle = new() { AutoSize = true, Margin = new Padding(0), BackColor = Color.Transparent };
    private readonly Label _connectDescription = new() { AutoSize = true, Margin = new Padding(0, 8, 0, 0), BackColor = Color.Transparent };
    private readonly WelcomeDeviceList _welcomeList = new() { Anchor = AnchorStyles.Left | AnchorStyles.Right | AnchorStyles.Top, Margin = new Padding(0, 6, 0, 0), Visible = false };
    private readonly AccentProgressBar _bar = new() { Dock = DockStyle.Fill, Height = 6, MinimumSize = new Size(30, 6), Margin = new Padding(0, 12, 0, 0) };
    private readonly Label _meter = new() { AutoSize = true, Margin = new Padding(0), BackColor = Color.Transparent };
    private readonly Label _downloadPercent = new() { AutoSize = true, Margin = new Padding(8, 0, 0, 0), BackColor = Color.Transparent, Text = "" };
    private readonly Label _status = new() { AutoSize = true, Margin = new Padding(0), BackColor = Color.Transparent };

    // Selection page (02).
    private readonly StatusIcon _downloadIcon1 = new() { Size = new Size(22, 22), Margin = new Padding(0, 0, 8, 0), Anchor = AnchorStyles.None };
    private readonly StatusIcon _connectedIcon1 = new() { Size = new Size(22, 22), Margin = new Padding(0, 0, 8, 0), Anchor = AnchorStyles.None };
    private readonly StatusIcon _versionsIcon1 = new() { Size = new Size(22, 22), Margin = new Padding(0, 0, 8, 0), Anchor = AnchorStyles.None };
    private readonly Label _download1 = new() { AutoSize = false, TextAlign = ContentAlignment.MiddleLeft, Dock = DockStyle.Fill, Margin = new Padding(0), BackColor = Color.Transparent };
    private readonly Label _connected1 = new() { AutoSize = false, TextAlign = ContentAlignment.MiddleLeft, Dock = DockStyle.Fill, Margin = new Padding(0), BackColor = Color.Transparent };
    private readonly Label _versions1 = new() { AutoSize = false, TextAlign = ContentAlignment.MiddleLeft, Dock = DockStyle.Fill, Margin = new Padding(0), BackColor = Color.Transparent };
    private readonly Label _notice = new() { AutoSize = true, Margin = new Padding(4, 0, 4, 8), Visible = false, BackColor = Color.Transparent };
    private readonly Label _emptyLabel = new() { AutoSize = true, TextAlign = ContentAlignment.MiddleCenter, Margin = new Padding(0), Visible = false, BackColor = Color.Transparent };
    private readonly FluentButton _emptyAction = new() { AutoSize = true, Visible = false };
    private readonly Panel _emptyPanel = new() { Dock = DockStyle.Fill, BackColor = UiTheme.Surface, Visible = false };
    private readonly Chip _deviceChip = new() { Tone = ChipTone.Accent, Pill = true, Mono = false, FontSize = 8.25f, Weight = UiWeight.SemiBold, HorizontalPadding = 10, Margin = new Padding(10, 5, 0, 0), Anchor = AnchorStyles.Left };
    private readonly Chip _resultsChip = new() { Tone = ChipTone.SuccessOutline, Pill = true, Mono = false, FontSize = 8.25f, Weight = UiWeight.SemiBold, HorizontalPadding = 10, Margin = new Padding(0) };
    private readonly BufferedTable _updateActions = new() { AutoSize = true, AutoSizeMode = AutoSizeMode.GrowAndShrink, ColumnCount = 2, RowCount = 1, Margin = new Padding(0, 8, 0, 0), BackColor = UiTheme.Surface, Dock = DockStyle.Fill };
    private readonly BufferedTable _welcomeActions = new() { AutoSize = true, AutoSizeMode = AutoSizeMode.GrowAndShrink, ColumnCount = 2, RowCount = 1, Margin = new Padding(0, 8, 0, 0), BackColor = UiTheme.Surface, Dock = DockStyle.Fill };
    private readonly Label _termuxNote = new() { AutoSize = true, Margin = new Padding(0), BackColor = Color.Transparent };
    private readonly Label _portNote = new() { AutoSize = true, Margin = new Padding(27, 2, 0, 0), BackColor = Color.Transparent };
    private readonly Label _cleanNote = new() { AutoSize = true, Margin = new Padding(27, 2, 0, 0), BackColor = Color.Transparent };
    private readonly GlyphIcon _termuxGlyph = new() { Icon = UiIcon.AlertTriangle, IconColor = UiTheme.Warning, Size = new Size(16, 16), Margin = new Padding(4, 1, 8, 0), Anchor = AnchorStyles.Left };
    private readonly Panel _termuxRow = new() { AutoSize = true, BackColor = Color.Transparent, Margin = new Padding(0, 8, 0, 0), Visible = false };
    private readonly System.Windows.Forms.Timer _detectionTimer = new() { Interval = 8_000 };

    // Upgrade page (03).
    private readonly Label _upgradeTitle = new() { AutoSize = true, Margin = new Padding(0), BackColor = Color.Transparent };
    private readonly Label _upgradePercent = new() { AutoSize = true, Margin = new Padding(0), TextAlign = ContentAlignment.MiddleRight, BackColor = Color.Transparent };
    private readonly Label _upgradeCaption = new() { AutoSize = true, Margin = new Padding(0, 0, 2, 0), BackColor = Color.Transparent, TextAlign = ContentAlignment.MiddleRight };
    private readonly Label _upgradeHint = new() { AutoSize = true, Margin = new Padding(0, 4, 0, 0), BackColor = Color.Transparent };
    private readonly AccentProgressBar _upgradeBar = new() { Dock = DockStyle.Fill, Height = 6, MinimumSize = new Size(30, 6), Margin = new Padding(0, 14, 0, 12) };
    private readonly UpgradeStageRail _upgradeRail = new() { Dock = DockStyle.Fill, Height = 30, Margin = new Padding(0, 0, 0, 0), BackColor = Color.Transparent };

    // Results page (03 finished).
    private readonly Label _resultsTitle = new() { AutoSize = true, Margin = new Padding(0), BackColor = Color.Transparent };
    private readonly Label _resultsSubtitle = new() { AutoSize = true, Margin = new Padding(0, 4, 0, 0), BackColor = Color.Transparent };
    private readonly Label _verifiedLabel = new() { AutoSize = true, Margin = new Padding(7, 12, 0, 0), BackColor = Color.Transparent };
    private readonly Label _warningLabel = new() { AutoSize = true, Margin = new Padding(7, 12, 0, 0), BackColor = Color.Transparent };
    private readonly Label _failedLabel = new() { AutoSize = true, Margin = new Padding(7, 12, 0, 0), BackColor = Color.Transparent };
    private readonly Label _cancelledLabel = new() { AutoSize = true, Margin = new Padding(7, 12, 0, 0), BackColor = Color.Transparent };
    private readonly Label _verifiedCount = new() { AutoSize = true, Margin = new Padding(0), BackColor = Color.Transparent, Text = "0" };
    private readonly Label _warningCount = new() { AutoSize = true, Margin = new Padding(0), BackColor = Color.Transparent, Text = "0" };
    private readonly Label _failedCount = new() { AutoSize = true, Margin = new Padding(0), BackColor = Color.Transparent, Text = "0" };
    private readonly Label _cancelledCount = new() { AutoSize = true, Margin = new Padding(0), BackColor = Color.Transparent, Text = "0" };
    private readonly Panel _cancelledTile = new() { BackColor = UiTheme.SurfaceAlt, Padding = new Padding(14, 8, 8, 8), Margin = new Padding(0), Dock = DockStyle.Fill, Visible = false };
    private readonly Panel _verifiedTile = new() { BackColor = UiTheme.SurfaceAlt, Padding = new Padding(14, 8, 8, 8), Margin = new Padding(0), Dock = DockStyle.Fill };
    private readonly Panel _warningTile = new() { BackColor = UiTheme.SurfaceAlt, Padding = new Padding(14, 8, 8, 8), Margin = new Padding(0), Dock = DockStyle.Fill };
    private readonly Panel _failedTile = new() { BackColor = UiTheme.SurfaceAlt, Padding = new Padding(14, 8, 8, 8), Margin = new Padding(0), Dock = DockStyle.Fill };

    // Page containers.
    private readonly BufferedTable _shell = new() { Dock = DockStyle.Fill, ColumnCount = 1, RowCount = 5, BackColor = UiTheme.Canvas };
    private readonly Panel _contentHost = new() { Dock = DockStyle.Fill, BackColor = UiTheme.Canvas, Padding = new Padding(16, 14, 16, 14) };
    private readonly BufferedTable _page0 = new() { Dock = DockStyle.Fill, ColumnCount = 2, RowCount = 1, BackColor = UiTheme.Canvas, Margin = new Padding(0) };
    private readonly BufferedTable _page1 = new() { Dock = DockStyle.Fill, ColumnCount = 1, RowCount = 4, BackColor = UiTheme.Canvas, Margin = new Padding(0) };
    private readonly BufferedTable _page2 = new() { Dock = DockStyle.Fill, ColumnCount = 1, RowCount = 2, BackColor = UiTheme.Canvas, Margin = new Padding(0) };
    private readonly BufferedTable _page3 = new() { Dock = DockStyle.Fill, ColumnCount = 1, RowCount = 2, BackColor = UiTheme.Canvas, Margin = new Padding(0) };
    private readonly SurfacePanel _updateCard = new() { Dock = DockStyle.Fill, Padding = new Padding(20, 16, 20, 16), Margin = new Padding(0, 0, 6, 0), CornerRadius = 16 };
    private readonly SurfacePanel _welcomeCard = new() { Dock = DockStyle.Fill, Padding = new Padding(20, 16, 20, 16), Margin = new Padding(6, 0, 0, 0), CornerRadius = 16 };
    private readonly SurfacePanel _statusStrip = new() { Dock = DockStyle.Fill, Padding = new Padding(4, 9, 4, 9), Margin = new Padding(0, 0, 0, 10), CornerRadius = 14 };
    private readonly SurfacePanel _optionsCard = new() { Dock = DockStyle.Fill, Padding = new Padding(16, 10, 16, 10), Margin = new Padding(0, 0, 0, 10), CornerRadius = 14, AutoSize = true, AutoSizeMode = AutoSizeMode.GrowAndShrink };
    private readonly SurfacePanel _deviceCard = new() { Dock = DockStyle.Fill, Padding = new Padding(0), Margin = new Padding(0), CornerRadius = 14 };
    private readonly SurfacePanel _upgradeCard = new() { Dock = DockStyle.Fill, Padding = new Padding(20, 14, 20, 14), Margin = new Padding(0, 0, 0, 10), CornerRadius = 16, AutoSize = true, AutoSizeMode = AutoSizeMode.GrowAndShrink };
    private readonly SurfacePanel _resultsCard = new() { Dock = DockStyle.Fill, Padding = new Padding(20, 14, 20, 14), Margin = new Padding(0, 0, 0, 10), CornerRadius = 16, AutoSize = true, AutoSizeMode = AutoSizeMode.GrowAndShrink };
    private readonly BufferedTable _updateLayout = new() { Dock = DockStyle.Fill, ColumnCount = 1, RowCount = 8, BackColor = UiTheme.Surface, Margin = new Padding(0), AutoSize = true, AutoSizeMode = AutoSizeMode.GrowAndShrink };
    private readonly BufferedTable _welcomeLayout = new() { Dock = DockStyle.Fill, ColumnCount = 1, RowCount = 6, BackColor = UiTheme.Surface, Margin = new Padding(0), AutoSize = true, AutoSizeMode = AutoSizeMode.GrowAndShrink };
    private readonly BufferedTable _optionsGrid = new() { Dock = DockStyle.Fill, ColumnCount = 1, RowCount = 3, BackColor = UiTheme.Surface, Margin = new Padding(0), AutoSize = true, AutoSizeMode = AutoSizeMode.GrowAndShrink };
    private readonly BufferedTable _deviceLayout = new() { Dock = DockStyle.Fill, ColumnCount = 1, RowCount = 2, BackColor = UiTheme.Surface, Margin = new Padding(0) };
    private readonly BufferedTable _upgradeLayout = new() { Dock = DockStyle.Fill, ColumnCount = 1, RowCount = 3, BackColor = UiTheme.Surface, Margin = new Padding(0), AutoSize = true, AutoSizeMode = AutoSizeMode.GrowAndShrink };
    private readonly BufferedTable _resultsLayout = new() { Dock = DockStyle.Fill, ColumnCount = 1, RowCount = 3, BackColor = UiTheme.Surface, Margin = new Padding(0), AutoSize = true, AutoSizeMode = AutoSizeMode.GrowAndShrink };
    private readonly BufferedTable _footer = new() { Dock = DockStyle.Fill, ColumnCount = 3, RowCount = 1, BackColor = UiTheme.Canvas, Margin = new Padding(0), Padding = new Padding(24, 0, 24, 0) };
    private readonly BufferedTable _stripGrid = new() { Dock = DockStyle.Fill, ColumnCount = 3, RowCount = 1, Margin = new Padding(0), BackColor = UiTheme.Surface };
    private readonly BufferedTable _resultsStrip = new() { Dock = DockStyle.Fill, ColumnCount = 4, RowCount = 1, Margin = new Padding(0, 12, 0, 0), BackColor = UiTheme.SurfaceAlt };
    private readonly BufferedTable _deviceHeader = new() { Dock = DockStyle.Fill, AutoSize = true, ColumnCount = 2, RowCount = 1, Margin = new Padding(0), Padding = new Padding(16, 8, 12, 8), BackColor = UiTheme.Surface };
    private readonly BufferedFlow _deviceTools = new() { AutoSize = true, WrapContents = false, FlowDirection = FlowDirection.RightToLeft, Margin = new Padding(0), BackColor = UiTheme.Surface, Anchor = AnchorStyles.Right };
    private readonly FlowLayoutPanel _deviceTitleFlow = new() { AutoSize = true, AutoSizeMode = AutoSizeMode.GrowAndShrink, WrapContents = false, FlowDirection = FlowDirection.LeftToRight, Margin = new Padding(0), BackColor = UiTheme.Surface, Anchor = AnchorStyles.Left };
    private readonly Panel _gridHost = new() { Dock = DockStyle.Fill, Margin = new Padding(0), BackColor = UiTheme.Surface };
    private readonly Label _deviceTitle = new() { AutoSize = true, Margin = new Padding(0, 4, 0, 0), BackColor = Color.Transparent };
    private readonly DataGridViewCheckBoxColumn _termux = new() { HeaderText = "", FillWeight = 104, SortMode = DataGridViewColumnSortMode.NotSortable };
    private readonly HashSet<string> _removeTermux = new(StringComparer.Ordinal);
    private static string KeyFor(Device d) => string.IsNullOrWhiteSpace(d.Serial) || d.Serial == "unknown" ? d.Endpoint : d.Serial;
    private readonly FluentCheckBox _clean = new() { AutoSize = true, Margin = new Padding(0), Weight = UiWeight.SemiBold, FontSize = 9.75f };
    private readonly FluentCheckBox _fixedPort = new() { AutoSize = true, Checked = ReadFixedPortPreference(), Margin = new Padding(0), Weight = UiWeight.SemiBold, FontSize = 9.75f };
    private readonly DeviceGrid _grid = new()
    {
        Dock = DockStyle.Fill, BackgroundColor = Color.FromArgb(20, 22, 26), RowHeadersVisible = false,
        AllowUserToAddRows = false, AllowUserToDeleteRows = false, AllowUserToResizeRows = false,
        AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill, SelectionMode = DataGridViewSelectionMode.FullRowSelect
    };
    private readonly FluentButton _next = new() { AutoSize = true, MinimumSize = new Size(128, 42) };
    private readonly FluentButton _secondary = new() { AutoSize = false, MinimumSize = new Size(90, 40), Dock = DockStyle.Fill, Margin = new Padding(0, 0, 5, 0) };
    private readonly FluentButton _local = new() { AutoSize = false, MinimumSize = new Size(90, 40), Dock = DockStyle.Fill, Margin = new Padding(5, 0, 0, 0) };
    private readonly FluentButton _manual = new() { AutoSize = false, MinimumSize = new Size(90, 40), Dock = DockStyle.Fill, Margin = new Padding(0, 0, 5, 0) };
    private readonly FluentButton _guide = new() { AutoSize = false, MinimumSize = new Size(90, 40), Dock = DockStyle.Fill, Margin = new Padding(5, 0, 0, 0) };
    private readonly FluentButton _manualP1 = new() { AutoSize = true, MinimumSize = new Size(112, 38), Margin = new Padding(12, 0, 0, 0) };
    private readonly FluentButton _selectAll = new() { AutoSize = true, MinimumSize = new Size(82, 30), Compact = true, FontSize = 8.75f, Weight = UiWeight.Medium, Margin = new Padding(4, 1, 0, 1) };
    private readonly FluentButton _rescan = new() { AutoSize = true, MinimumSize = new Size(82, 30), Compact = true, FontSize = 8.75f, Weight = UiWeight.Medium, Margin = new Padding(4, 1, 0, 1) };

    private BufferedTable _header = new();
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
    private int _hoverRow = -1;
    private double _lastDownloadPercent;

    private enum TextRole
    {
        Normal,
        Muted,
        Accent,
        Success,
        Warning,
        Danger
    }

    private readonly record struct RowStatus(TextRole Role, UiWeight Weight, StatusKind Kind);

    private sealed record VersionInfo(long Current, long Target, bool Eligible);

    private static string CleanLabel => L("全新安装（卸载旧版并删除应用数据）", "Clean install (uninstall and delete app data)");
    private static string CleanShort => L("全新安装", "Clean install");
    private static string CleanHelperText => L("取消勾选「全新安装」即可正常升级；删除 Termux 不需要开启「全新安装」。", "Clear Clean install to perform a normal update. Removing Termux does not require Clean install.");
    private static string TermuxPrompt => L("找到旧版本Termux，LinkHub已不需要该服务，是否删除？（若有数据请事先备份）",
        "Old Termux found. LinkHub no longer needs this service. Remove it? Back up your data first.");
    private static string TermuxHeader => L("删除 Termux", "Remove Termux");
    private static string PortOptionLabel => L("升级后切换到 TCP 调试端口 5555", "Switch to TCP debugging on port 5555 after updating");
    private static string PortNoteText => L("启用 5555 会使用传统 TCP 调试。重启后是否保持开启由设备固件决定。", "Port 5555 uses legacy TCP debugging. Persistence after a reboot depends on the firmware.");

    [DllImport("user32.dll")]
    private static extern bool ReleaseCapture();
    [DllImport("user32.dll")]
    private static extern IntPtr SendMessage(IntPtr hWnd, int msg, IntPtr wParam, IntPtr lParam);

    [StructLayout(LayoutKind.Sequential)]
    private struct POINT { public int X; public int Y; }

    [StructLayout(LayoutKind.Sequential)]
    private struct MINMAXINFO
    {
        public POINT ptReserved;
        public POINT ptMaxSize;
        public POINT ptMaxPosition;
        public POINT ptMinTrackSize;
        public POINT ptMaxTrackSize;
    }

    public UpdaterForm()
    {
        Text = $"LinkHub Updater {typeof(UpdaterForm).Assembly.GetName().Version?.ToString(3)}";
        var appIcon = Icon.ExtractAssociatedIcon(Application.ExecutablePath);
        if (appIcon is not null) Icon = appIcon;
        Font = UiFont.Latin(9.75f, UiWeight.Regular);
        ClientSize = new Size(920, 620);
        AutoScroll = true;
        DoubleBuffered = true;
        AutoScaleDimensions = new SizeF(96, 96);
        AutoScaleMode = AutoScaleMode.Dpi;
        StartPosition = FormStartPosition.CenterScreen;
        BackColor = UiTheme.Canvas;
        ForeColor = UiTheme.Text;
        Padding = new Padding(0);
        FormBorderStyle = FormBorderStyle.None;
        _titleBar.Bind(this);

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
        _grid.CellMouseEnter += (_, e) =>
        {
            if (e.RowIndex == _hoverRow) return;
            int old = _hoverRow;
            _hoverRow = e.RowIndex;
            if (old >= 0 && old < _grid.Rows.Count) _grid.InvalidateRow(old);
            if (e.RowIndex >= 0 && e.RowIndex < _grid.Rows.Count) _grid.InvalidateRow(e.RowIndex);
        };
        _grid.MouseLeave += (_, _) =>
        {
            int old = _hoverRow;
            _hoverRow = -1;
            if (old >= 0 && old < _grid.Rows.Count) _grid.InvalidateRow(old);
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
            bool proceed = UiDialog.Confirm(this, Text,
                L("请仅选择来源可信的 LinkHub APK。继续加载所选文件？", "Only load LinkHub APKs from a trusted source. Continue with this file?"),
                L("继续", "Continue"), L("取消", "Cancel"), false, DialogTone.Warning);
            if (!proceed) return;
            await DownloadAsync(dialog.FileName);
        };
        _manual.Click += async (_, _) => await ConnectManuallyAsync();
        _manualP1.Click += async (_, _) => await ConnectManuallyAsync();
        _emptyAction.Click += async (_, _) => await ConnectManuallyAsync();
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
            UpdateDeviceChip();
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
        ApplyTheme();
        ApplyLanguage();
        UpdateWindowLimits();
        Load += (_, _) =>
        {
            MaximizedBounds = Screen.FromControl(this).WorkingArea;
            UpdateWindowLimits();
            UpdateTextWrap();
            UpdateDeviceCardHeight();
            FitWindowHeight();
        };
        DpiChanged += (_, _) => BeginInvoke(UpdateWindowLimits);
    }

    protected override void WndProc(ref Message m)
    {
        const int WM_NCHITTEST = 0x0084;
        const int WM_GETMINMAXINFO = 0x0024;
        if (m.Msg == WM_NCHITTEST && WindowState == FormWindowState.Normal)
        {
            base.WndProc(ref m);
            if ((int)m.Result == 1 && m.LParam != IntPtr.Zero)
            {
                long lp = m.LParam.ToInt64();
                var screen = new Point((short)(lp & 0xFFFF), (short)((lp >> 16) & 0xFFFF));
                Point p = PointToClient(screen);
                int grip = LogicalToDeviceUnits(6);
                bool left = p.X < grip, right = p.X >= ClientSize.Width - grip;
                bool top = p.Y < grip, bottom = p.Y >= ClientSize.Height - grip;
                if (left && top) m.Result = (IntPtr)13;
                else if (right && top) m.Result = (IntPtr)14;
                else if (left && bottom) m.Result = (IntPtr)16;
                else if (right && bottom) m.Result = (IntPtr)17;
                else if (left) m.Result = (IntPtr)10;
                else if (right) m.Result = (IntPtr)11;
                else if (top) m.Result = (IntPtr)12;
                else if (bottom) m.Result = (IntPtr)15;
            }
            return;
        }
        if (m.Msg == WM_GETMINMAXINFO)
        {
            base.WndProc(ref m);
            if (MinimumSize != Size.Empty && m.LParam != IntPtr.Zero)
            {
                var info = Marshal.PtrToStructure<MINMAXINFO>(m.LParam);
                info.ptMinTrackSize.X = Math.Max(info.ptMinTrackSize.X, MinimumSize.Width);
                info.ptMinTrackSize.Y = Math.Max(info.ptMinTrackSize.Y, MinimumSize.Height);
                Marshal.StructureToPtr(info, m.LParam, false);
            }
            return;
        }
        base.WndProc(ref m);
    }

    private void BuildHeader()
    {
        var brand = new BufferedTable
        {
            AutoSize = true, AutoSizeMode = AutoSizeMode.GrowAndShrink, ColumnCount = 3, RowCount = 1,
            Margin = new Padding(0), BackColor = UiTheme.Surface, Anchor = AnchorStyles.Left
        };
        brand.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
        brand.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
        brand.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
        brand.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        _brandMark.Anchor = AnchorStyles.Left;
        _title.Anchor = AnchorStyles.Left;
        _versionBadge.Anchor = AnchorStyles.Left;
        brand.Controls.Add(_brandMark, 0, 0);
        brand.Controls.Add(_title, 1, 0);
        brand.Controls.Add(_versionBadge, 2, 0);

        _header = new BufferedTable
        {
            Dock = DockStyle.Fill, ColumnCount = 2, RowCount = 1, Margin = new Padding(0), Padding = new Padding(16, 0, 16, 0),
            BackColor = UiTheme.Surface
        };
        _header.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        _header.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
        _header.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        _language.Anchor = AnchorStyles.Right;
        _language.BackColor = Color.Transparent;
        _header.Controls.Add(brand, 0, 0);
        _header.Controls.Add(_language, 1, 0);
        _header.Paint += (_, e) =>
        {
            using var pen = new Pen(UiTheme.HairlineOpaque);
            e.Graphics.DrawLine(pen, 0, _header.Height - 1, _header.Width, _header.Height - 1);
        };
    }

    private void BuildPages()
    {
        // ----- Page 0: asymmetric welcome workspace -----
        _page0.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 56));
        _page0.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 44));
        _page0.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        BuildUpdateCard();
        BuildWelcomeCard();
        _page0.Controls.Add(_updateCard, 0, 0);
        _page0.Controls.Add(_welcomeCard, 1, 0);

        // ----- Page 1: selection -----
        BuildStatusStrip();
        BuildOptionsCard();
        _page1.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        _page1.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        _page1.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        _page1.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        _page1.Controls.Add(_statusStrip, 0, 0);
        _page1.Controls.Add(_optionsCard, 0, 1);
        _page1.Controls.Add(_notice, 0, 2);
        _page1.Controls.Add(_deviceCard, 0, 3);

        // ----- Page 2: upgrading -----
        BuildUpgradeCard();
        _page2.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        _page2.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        _page2.Controls.Add(_upgradeCard, 0, 0);
        _page2.Controls.Add(_deviceCard, 0, 1);

        // ----- Page 3: results -----
        BuildResultsCard();
        _page3.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        _page3.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        _page3.Controls.Add(_resultsCard, 0, 0);
        _page3.Controls.Add(_deviceCard, 0, 1);

        BuildDeviceCard();
        _contentHost.Controls.Add(_page0);
        _contentHost.Controls.Add(_page1);
        _contentHost.Controls.Add(_page2);
        _contentHost.Controls.Add(_page3);
    }

    private void BuildUpdateCard()
    {
        var header = new BufferedTable { Dock = DockStyle.Fill, AutoSize = true, AutoSizeMode = AutoSizeMode.GrowAndShrink, ColumnCount = 2, RowCount = 1, Margin = new Padding(0), BackColor = UiTheme.Surface };
        header.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        header.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
        header.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        var heading = new BufferedTable { AutoSize = true, AutoSizeMode = AutoSizeMode.GrowAndShrink, ColumnCount = 1, RowCount = 2, Margin = new Padding(0), BackColor = UiTheme.Surface };
        heading.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
        heading.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        heading.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        _updateTitle.Margin = new Padding(0, 2, 0, 0);
        heading.Controls.Add(_updateEyebrow, 0, 0);
        heading.Controls.Add(_updateTitle, 0, 1);
        header.Controls.Add(heading, 0, 0);
        header.Controls.Add(_apkBadge, 1, 0);

        // Status row: icon + state label.
        var statusRow = new SurfacePanel { Alternate = true, CornerRadius = 10, Padding = new Padding(14, 10, 14, 10), Margin = new Padding(0, 12, 0, 0), Dock = DockStyle.Fill, AutoSize = true, AutoSizeMode = AutoSizeMode.GrowAndShrink };
        var statusTable = new BufferedTable { Dock = DockStyle.Fill, AutoSize = true, AutoSizeMode = AutoSizeMode.GrowAndShrink, ColumnCount = 2, RowCount = 1, Margin = new Padding(0), BackColor = UiTheme.SurfaceAlt };
        statusTable.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
        statusTable.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        statusTable.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        statusTable.Controls.Add(_downloadIcon0, 0, 0);
        statusTable.Controls.Add(_download0, 1, 0);
        statusRow.Controls.Add(statusTable);

        var meterRow = new BufferedTable { Dock = DockStyle.Fill, AutoSize = true, AutoSizeMode = AutoSizeMode.GrowAndShrink, ColumnCount = 2, RowCount = 1, Margin = new Padding(0, 6, 0, 0), BackColor = UiTheme.Surface };
        meterRow.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        meterRow.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
        meterRow.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        _meter.Anchor = AnchorStyles.Left;
        _downloadPercent.Anchor = AnchorStyles.Right;
        meterRow.Controls.Add(_meter, 0, 0);
        meterRow.Controls.Add(_downloadPercent, 1, 0);

        for (int i = 0; i < 8; i++) _updateLayout.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        _updateLayout.RowStyles[6] = new RowStyle(SizeType.Percent, 100);
        _updateActions.ColumnCount = 2;
        _updateActions.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50));
        _updateActions.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50));
        _updateActions.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        _updateActions.Controls.Add(_secondary, 0, 0);
        _updateActions.Controls.Add(_local, 1, 0);
        _updateLayout.Controls.Add(header, 0, 0);
        _updateLayout.Controls.Add(_updateDescription, 0, 1);
        _updateLayout.Controls.Add(statusRow, 0, 2);
        _updateLayout.Controls.Add(_bar, 0, 3);
        _updateLayout.Controls.Add(meterRow, 0, 4);
        _updateLayout.Controls.Add(_status, 0, 5);
        _updateLayout.Controls.Add(new Panel { Dock = DockStyle.Fill, BackColor = UiTheme.Surface, Margin = new Padding(0) }, 0, 6);
        _updateLayout.Controls.Add(_updateActions, 0, 7);
        _updateCard.Controls.Add(_updateLayout);
    }

    private void BuildWelcomeCard()
    {
        var header = new BufferedTable { Dock = DockStyle.Fill, AutoSize = true, AutoSizeMode = AutoSizeMode.GrowAndShrink, ColumnCount = 2, RowCount = 1, Margin = new Padding(0), BackColor = UiTheme.Surface };
        header.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        header.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
        header.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        var heading = new BufferedTable { AutoSize = true, AutoSizeMode = AutoSizeMode.GrowAndShrink, ColumnCount = 1, RowCount = 2, Margin = new Padding(0), BackColor = UiTheme.Surface };
        heading.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
        heading.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        heading.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        _welcomeTitle.Margin = new Padding(0, 2, 0, 0);
        heading.Controls.Add(_connectEyebrow, 0, 0);
        heading.Controls.Add(_welcomeTitle, 0, 1);
        header.Controls.Add(heading, 0, 0);
        header.Controls.Add(_connectChip, 1, 0);

        var connectedPanel = new SurfacePanel { Alternate = true, CornerRadius = 10, Padding = new Padding(14, 10, 14, 10), Margin = new Padding(0, 12, 0, 0), Dock = DockStyle.Fill, AutoSize = true, AutoSizeMode = AutoSizeMode.GrowAndShrink };
        var connectedTable = new BufferedTable { Dock = DockStyle.Fill, AutoSize = true, AutoSizeMode = AutoSizeMode.GrowAndShrink, ColumnCount = 2, RowCount = 1, Margin = new Padding(0), BackColor = UiTheme.SurfaceAlt };
        connectedTable.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
        connectedTable.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        connectedTable.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        connectedTable.Controls.Add(_connectedIcon0, 0, 0);
        connectedTable.Controls.Add(_connected0, 1, 0);
        connectedPanel.Controls.Add(connectedTable);

        for (int i = 0; i < 6; i++) _welcomeLayout.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        _welcomeLayout.RowStyles[4] = new RowStyle(SizeType.Percent, 100);
        _welcomeActions.ColumnCount = 2;
        _welcomeActions.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50));
        _welcomeActions.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50));
        _welcomeActions.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        _welcomeActions.Controls.Add(_manual, 0, 0);
        _welcomeActions.Controls.Add(_guide, 1, 0);
        _welcomeLayout.Controls.Add(header, 0, 0);
        _welcomeLayout.Controls.Add(connectedPanel, 0, 1);
        _welcomeLayout.Controls.Add(_connectDescription, 0, 2);
        _welcomeLayout.Controls.Add(_welcomeList, 0, 3);
        _welcomeLayout.Controls.Add(new Panel { Dock = DockStyle.Fill, BackColor = UiTheme.Surface, Margin = new Padding(0) }, 0, 4);
        _welcomeLayout.Controls.Add(_welcomeActions, 0, 5);
        _welcomeCard.Controls.Add(_welcomeLayout);
    }

    private void BuildStatusStrip()
    {
        _stripGrid.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 33.33f));
        _stripGrid.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 33.34f));
        _stripGrid.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 33.33f));
        _stripGrid.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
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
        _statusStrip.MinimumSize = new Size(0, 50);
    }

    private static BufferedTable StatusCell(StatusIcon icon, Label label)
    {
        var cell = new BufferedTable { Dock = DockStyle.Fill, ColumnCount = 2, RowCount = 1, Margin = new Padding(4, 0, 4, 0), BackColor = UiTheme.Surface };
        cell.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
        cell.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        cell.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        cell.Controls.Add(icon, 0, 0);
        cell.Controls.Add(label, 1, 0);
        return cell;
    }

    private static SurfacePanel OptionRow(FluentCheckBox check, Label helper)
    {
        var card = new SurfacePanel
        {
            Alternate = true, CornerRadius = 10, Padding = new Padding(12, 8, 12, 8),
            Dock = DockStyle.Fill, AutoSize = true, AutoSizeMode = AutoSizeMode.GrowAndShrink,
            Margin = new Padding(0, 0, 0, 8)
        };
        var table = new BufferedTable
        {
            Dock = DockStyle.Fill, AutoSize = true, AutoSizeMode = AutoSizeMode.GrowAndShrink,
            ColumnCount = 1, RowCount = 2, Margin = new Padding(0), BackColor = UiTheme.SurfaceAlt
        };
        table.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        table.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        table.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        check.Anchor = AnchorStyles.Left;
        table.Controls.Add(check, 0, 0);
        table.Controls.Add(helper, 1, 0);
        card.Controls.Add(table);
        return card;
    }

    private void BuildOptionsCard()
    {
        _fixedPort.ForeColor = UiTheme.Text;
        _clean.ForeColor = UiTheme.Text;
        _portNote.ForeColor = UiTheme.Muted;
        _cleanNote.ForeColor = UiTheme.Muted;
        _termuxNote.ForeColor = UiTheme.Warning;
        var portRow = OptionRow(_fixedPort, _portNote);
        var cleanRow = OptionRow(_clean, _cleanNote);
        cleanRow.Margin = new Padding(0, 0, 0, 4);

        // Amber Termux note row.
        _termuxRow.Controls.Add(_termuxNote);
        var noteTable = new TableLayoutPanel
        {
            Dock = DockStyle.Fill, AutoSize = true, AutoSizeMode = AutoSizeMode.GrowAndShrink,
            ColumnCount = 2, RowCount = 1, Margin = new Padding(0), BackColor = UiTheme.Surface
        };
        noteTable.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
        noteTable.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        noteTable.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        noteTable.Controls.Add(_termuxGlyph, 0, 0);
        noteTable.Controls.Add(_termuxNote, 1, 0);
        _termuxRow.Controls.Clear();
        _termuxRow.Controls.Add(noteTable);
        _termuxRow.Height = noteTable.PreferredSize.Height;
        noteTable.Resize += (_, _) => { if (_termuxRow.Height != noteTable.Height) _termuxRow.Height = noteTable.Height; };

        _optionsGrid.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        _optionsGrid.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        _optionsGrid.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        _optionsGrid.Controls.Add(portRow, 0, 0);
        _optionsGrid.Controls.Add(cleanRow, 0, 1);
        _optionsGrid.Controls.Add(_termuxRow, 0, 2);
        _optionsCard.Controls.Add(_optionsGrid);
    }

    private void BuildUpgradeCard()
    {
        var header = new BufferedTable { Dock = DockStyle.Fill, AutoSize = true, AutoSizeMode = AutoSizeMode.GrowAndShrink, ColumnCount = 2, RowCount = 1, Margin = new Padding(0), BackColor = UiTheme.Surface };
        header.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        header.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
        header.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        var left = new BufferedTable { Dock = DockStyle.Fill, AutoSize = true, AutoSizeMode = AutoSizeMode.GrowAndShrink, ColumnCount = 1, RowCount = 3, Margin = new Padding(0), BackColor = UiTheme.Surface };
        left.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        left.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        left.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        left.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        _upgradeTitle.Margin = new Padding(0, 2, 0, 0);
        left.Controls.Add(_upgradeEyebrow, 0, 0);
        left.Controls.Add(_upgradeTitle, 0, 1);
        left.Controls.Add(_upgradeHint, 0, 2);
        var right = new BufferedTable { AutoSize = true, AutoSizeMode = AutoSizeMode.GrowAndShrink, ColumnCount = 1, RowCount = 2, Margin = new Padding(16, 0, 0, 0), BackColor = UiTheme.Surface, Anchor = AnchorStyles.Top | AnchorStyles.Right };
        right.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
        right.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        right.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        right.Controls.Add(_upgradePercent, 0, 0);
        right.Controls.Add(_upgradeCaption, 0, 1);
        header.Controls.Add(left, 0, 0);
        header.Controls.Add(right, 1, 0);

        _upgradeLayout.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        _upgradeLayout.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        _upgradeLayout.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        _upgradeLayout.Controls.Add(header, 0, 0);
        _upgradeLayout.Controls.Add(_upgradeBar, 0, 1);
        _upgradeLayout.Controls.Add(_upgradeRail, 0, 2);
        _upgradeCard.Controls.Add(_upgradeLayout);
    }

    private void BuildResultsCard()
    {
        var header = new BufferedTable { Dock = DockStyle.Fill, AutoSize = true, AutoSizeMode = AutoSizeMode.GrowAndShrink, ColumnCount = 2, RowCount = 1, Margin = new Padding(0), BackColor = UiTheme.Surface };
        header.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        header.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
        header.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        var left = new BufferedTable { Dock = DockStyle.Fill, AutoSize = true, AutoSizeMode = AutoSizeMode.GrowAndShrink, ColumnCount = 1, RowCount = 3, Margin = new Padding(0), BackColor = UiTheme.Surface };
        left.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        left.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        left.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        left.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        _resultsTitle.Margin = new Padding(0, 2, 0, 0);
        left.Controls.Add(_resultsEyebrow, 0, 0);
        left.Controls.Add(_resultsTitle, 0, 1);
        left.Controls.Add(_resultsSubtitle, 0, 2);
        var right = new BufferedTable { AutoSize = true, AutoSizeMode = AutoSizeMode.GrowAndShrink, ColumnCount = 1, RowCount = 1, Margin = new Padding(8, 2, 0, 0), BackColor = UiTheme.Surface, Anchor = AnchorStyles.Top | AnchorStyles.Right };
        right.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
        right.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        right.Controls.Add(_resultsChip, 0, 0);
        header.Controls.Add(left, 0, 0);
        header.Controls.Add(right, 1, 0);

        _resultsStrip.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 25));
        _resultsStrip.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 25));
        _resultsStrip.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 25));
        _resultsStrip.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 25));
        _resultsStrip.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        FillTile(_verifiedTile, new StatusIcon { Kind = StatusKind.Success }, _verifiedCount, _verifiedLabel);
        FillTile(_warningTile, new StatusIcon { Kind = StatusKind.Warning }, _warningCount, _warningLabel);
        FillTile(_failedTile, new StatusIcon { Kind = StatusKind.Error }, _failedCount, _failedLabel);
        FillTile(_cancelledTile, new StatusIcon { Kind = StatusKind.Cancelled }, _cancelledCount, _cancelledLabel);
        _resultsStrip.Controls.Add(_verifiedTile, 0, 0);
        _resultsStrip.Controls.Add(_warningTile, 1, 0);
        _resultsStrip.Controls.Add(_failedTile, 2, 0);
        _resultsStrip.Controls.Add(_cancelledTile, 3, 0);
        _resultsStrip.Paint += (_, e) =>
        {
            using var pen = new Pen(UiTheme.HairlineStrongOpaque);
            int top = LogicalToDeviceUnits(10), bottom = _resultsStrip.Height - LogicalToDeviceUnits(10);
            for (int i = 1; i <= 3; ++i)
            {
                int x = _resultsStrip.Width * i / 4;
                if (bottom > top) e.Graphics.DrawLine(pen, x, top, x, bottom);
            }
        };

        _resultsLayout.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        _resultsLayout.RowStyles.Add(new RowStyle(SizeType.Absolute, 72));
        _resultsLayout.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        _resultsLayout.Controls.Add(header, 0, 0);
        _resultsLayout.Controls.Add(_resultsStrip, 0, 1);
        _resultsLayout.Controls.Add(new Panel { Dock = DockStyle.Fill, BackColor = UiTheme.Surface, Height = 2, Margin = new Padding(0) }, 0, 2);
        _resultsCard.Controls.Add(_resultsLayout);
    }

    private static void FillTile(Panel tile, StatusIcon icon, Label count, Label caption)
    {
        var flow = new FlowLayoutPanel
        {
            Dock = DockStyle.Fill, FlowDirection = FlowDirection.LeftToRight, WrapContents = false,
            BackColor = UiTheme.SurfaceAlt, Margin = new Padding(0), Padding = new Padding(0), AutoScroll = false
        };
        icon.Size = new Size(24, 24);
        icon.Margin = new Padding(0, 5, 8, 0);
        count.Font = UiFont.Mono(18f, UiWeight.Bold);
        count.ForeColor = UiTheme.Text;
        caption.ForeColor = UiTheme.Muted;
        flow.Controls.Add(icon);
        flow.Controls.Add(count);
        flow.Controls.Add(caption);
        tile.Controls.Add(flow);
    }

    private void BuildDeviceCard()
    {
        _deviceHeader.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        _deviceHeader.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
        _deviceHeader.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        _deviceTitleFlow.Controls.Add(_deviceTitle);
        _deviceTitleFlow.Controls.Add(_deviceChip);
        _deviceTools.Controls.Add(_rescan);
        _deviceTools.Controls.Add(_selectAll);
        _deviceHeader.Controls.Add(_deviceTitleFlow, 0, 0);
        _deviceHeader.Controls.Add(_deviceTools, 1, 0);

        _gridHost.Controls.Add(_emptyPanel);

        var emptyLayout = new BufferedTable
        {
            Dock = DockStyle.Fill, ColumnCount = 1, RowCount = 3, Margin = new Padding(0),
            BackColor = UiTheme.Surface, Padding = new Padding(12, 10, 12, 12)
        };
        emptyLayout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        emptyLayout.RowStyles.Add(new RowStyle(SizeType.Percent, 50));
        emptyLayout.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        emptyLayout.RowStyles.Add(new RowStyle(SizeType.Percent, 50));
        var art = new EmptyStateArt { Anchor = AnchorStyles.Bottom, Margin = new Padding(0, 0, 0, 2) };
        var textStack = new FlowLayoutPanel
        {
            AutoSize = true, AutoSizeMode = AutoSizeMode.GrowAndShrink, FlowDirection = FlowDirection.TopDown,
            WrapContents = false, Anchor = AnchorStyles.None, BackColor = UiTheme.Surface, Margin = new Padding(0)
        };
        _emptyLabel.Anchor = AnchorStyles.None;
        _emptyAction.Anchor = AnchorStyles.None;
        _emptyAction.Margin = new Padding(0, 8, 0, 0);
        textStack.Controls.Add(_emptyLabel);
        textStack.Controls.Add(_emptyAction);
        emptyLayout.Controls.Add(art, 0, 0);
        emptyLayout.Controls.Add(textStack, 0, 1);
        emptyLayout.Controls.Add(new Panel { Dock = DockStyle.Fill, BackColor = UiTheme.Surface, Margin = new Padding(0) }, 0, 2);
        _emptyPanel.Controls.Add(emptyLayout);

        _deviceLayout.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        _deviceLayout.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        _deviceLayout.Controls.Add(_deviceHeader, 0, 0);
        _deviceLayout.Controls.Add(_gridHost, 0, 1);
        _deviceCard.Controls.Add(_deviceLayout);

        ConfigureGrid();
        _gridHost.Controls.Add(_grid);
        _grid.BringToFront();
    }

    private void ConfigureGrid()
    {
        _grid.Columns.Add(new DataGridViewCheckBoxColumn { HeaderText = "", FillWeight = 56, SortMode = DataGridViewColumnSortMode.NotSortable });
        foreach (var (name, weight) in new[] { ("LinkHub", 120), ("IP and port", 150), ("Versions", 150), ("Status", 210) })
            _grid.Columns.Add(new DataGridViewTextBoxColumn { HeaderText = name, FillWeight = weight, ReadOnly = true, SortMode = DataGridViewColumnSortMode.NotSortable });
        _grid.Columns.Add(_termux);
        _grid.EnableHeadersVisualStyles = false;
        _grid.BorderStyle = BorderStyle.None;
        _grid.CellBorderStyle = DataGridViewCellBorderStyle.None;
        _grid.ColumnHeadersBorderStyle = DataGridViewHeaderBorderStyle.None;
        _grid.ColumnHeadersHeightSizeMode = DataGridViewColumnHeadersHeightSizeMode.DisableResizing;
        _grid.RowTemplate.Height = 42;
        _grid.ColumnHeadersDefaultCellStyle.WrapMode = DataGridViewTriState.False;
        _grid.AdvancedCellBorderStyle.All = DataGridViewAdvancedCellBorderStyle.None;
        _grid.AdvancedColumnHeadersBorderStyle.All = DataGridViewAdvancedCellBorderStyle.None;
        _grid.DefaultCellStyle.SelectionBackColor = UiTheme.GridSelection;
        _grid.DefaultCellStyle.SelectionForeColor = UiTheme.Text;
        _grid.DefaultCellStyle.BackColor = UiTheme.Surface;
        _grid.DefaultCellStyle.ForeColor = UiTheme.Text;
        _grid.ColumnHeadersDefaultCellStyle.BackColor = UiTheme.Surface;
        _grid.ColumnHeadersDefaultCellStyle.ForeColor = UiTheme.Dim;
        _grid.ColumnHeadersDefaultCellStyle.SelectionBackColor = UiTheme.Surface;
        _grid.ColumnHeadersDefaultCellStyle.SelectionForeColor = UiTheme.Dim;
        _grid.CellPainting += PaintGridCell;
        _grid.ShowCellToolTips = true;
        _grid.TabIndex = 0;
        _grid.StandardTab = true;
    }

    private void BuildFooter()
    {
        _footer.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        _footer.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
        _footer.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
        _footer.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        _footerHint.Anchor = AnchorStyles.Left;
        _manualP1.Anchor = AnchorStyles.Left;
        _next.Anchor = AnchorStyles.Right;
        _footer.Controls.Add(_footerHint, 0, 0);
        _footer.Controls.Add(_manualP1, 1, 0);
        _footer.Controls.Add(_next, 2, 0);
        _footer.Paint += (_, e) =>
        {
            using var pen = new Pen(UiTheme.HairlineOpaque);
            e.Graphics.DrawLine(pen, 0, 0, _footer.Width, 0);
        };
    }

    private void BuildShell()
    {
        // Header sits on Graphite Panel, title bar on Obsidian.
        var chrome = new Panel { Dock = DockStyle.Fill, Margin = new Padding(0), BackColor = UiTheme.Canvas };
        chrome.Controls.Add(_header);
        _shell.RowStyles.Add(new RowStyle(SizeType.Absolute, 32));
        _shell.RowStyles.Add(new RowStyle(SizeType.Absolute, 56));
        _shell.RowStyles.Add(new RowStyle(SizeType.Absolute, 44));
        _shell.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        _shell.RowStyles.Add(new RowStyle(SizeType.Absolute, 56));
        _shell.Padding = new Padding(0);
        _shell.BackColor = UiTheme.Canvas;
        _shell.Controls.Add(_titleBar, 0, 0);
        _shell.Controls.Add(chrome, 0, 1);
        _shell.Controls.Add(_stepper, 0, 2);
        _shell.Controls.Add(_contentHost, 0, 3);
        _shell.Controls.Add(_footer, 0, 4);
        Controls.Add(_shell);
        _shell.SizeChanged += (_, _) =>
        {
            UpdateTextWrap();
            UpdateDeviceCardHeight();
        };

        _next.Icon = UiIcon.None;
        _next.TrailingIcon = UiIcon.ArrowRight;
        _manual.Icon = UiIcon.Link;
        _manualP1.Icon = UiIcon.Link;
        _guide.Icon = UiIcon.Book;
        _local.Icon = UiIcon.FileText;
        _secondary.Icon = UiIcon.Refresh;
        _selectAll.Icon = UiIcon.SelectAll;
        _rescan.Icon = UiIcon.Refresh;
        _emptyAction.Icon = UiIcon.Link;
        UiTheme.StylePrimary(_next);
        _next.FontSize = 10.25f;
        _next.MinimumSize = new Size(128, 42);
        foreach (Button button in new[] { _secondary, _local, _manual, _manualP1, _guide, _selectAll, _rescan, _emptyAction }) UiTheme.StyleSecondary(button);
        UiTheme.StyleCompact(_selectAll);
        UiTheme.StyleCompact(_rescan);
        UiTheme.StyleSecondary(_emptyAction);
        _emptyAction.FontSize = 9.25f;
        _emptyAction.MinimumSize = new Size(120, 36);
        _secondary.FontSize = _local.FontSize = _manual.FontSize = _guide.FontSize = 9.75f;
        _manualP1.FontSize = 9.25f;
        _manualP1.MinimumSize = new Size(112, 38);
        _bar.State = ProgressState.Normal;
        _upgradeBar.State = ProgressState.Normal;
    }

    private void ApplyTheme()
    {
        SuspendLayout();
        try
        {
            BackColor = UiTheme.Canvas;
            ForeColor = UiTheme.Text;
            ApplySurfaceColors(_shell, UiTheme.Canvas);
            _header.BackColor = UiTheme.Surface;
            _fixedPort.ForeColor = UiTheme.Text;
            _clean.ForeColor = UiTheme.Text;
            _termuxNote.ForeColor = UiTheme.Warning;
            _portNote.ForeColor = UiTheme.Muted;
            _cleanNote.ForeColor = UiTheme.Muted;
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
                Color surfaceBg = surface.FillColor ?? (surface.Alternate ? UiTheme.SurfaceAlt : UiTheme.Surface);
                surface.BackColor = surfaceBg;
                ApplySurfaceColors(surface, surfaceBg);
            }
            else if (child is FluentButton or FluentComboBox or StatusIcon or AccentProgressBar or WorkflowStepper
                     or DeviceGrid or Chip or MonoLabel or GlyphIcon or BrandMark or TitleBar or WelcomeDeviceList
                     or UpgradeStageRail or EmptyStateArt or InputField or DialogIconDisc)
            {
                child.BackColor = background;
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
        _grid.DefaultCellStyle.BackColor = UiTheme.Surface;
        _grid.DefaultCellStyle.ForeColor = UiTheme.Text;
        _grid.DefaultCellStyle.SelectionBackColor = UiTheme.GridSelection;
        _grid.DefaultCellStyle.SelectionForeColor = UiTheme.Text;
        _grid.ColumnHeadersDefaultCellStyle.BackColor = UiTheme.Surface;
        _grid.ColumnHeadersDefaultCellStyle.ForeColor = UiTheme.Dim;
        _grid.ColumnHeadersDefaultCellStyle.SelectionBackColor = UiTheme.Surface;
        _grid.ColumnHeadersDefaultCellStyle.SelectionForeColor = UiTheme.Dim;
        _grid.Invalidate();
    }

    private void SetLabel(Label label, string text, float size, UiWeight weight, TextRole role)
    {
        label.Text = text;
        label.Font = UiFont.ForText(text, size, weight);
        label.ForeColor = RoleColor(role);
        label.Tag = role;
    }

    private void SetRowStatus(DataGridViewRow row, string text, TextRole role, UiWeight weight, StatusKind? kind = null)
    {
        var cell = row.Cells[4];
        cell.Value = text;
        cell.Style.ForeColor = RoleColor(role);
        StatusKind resolved = kind ?? role switch
        {
            TextRole.Success => StatusKind.Success,
            TextRole.Warning => StatusKind.Warning,
            TextRole.Danger => StatusKind.Error,
            TextRole.Accent => StatusKind.Active,
            _ => StatusKind.None
        };
        cell.Tag = new RowStatus(role, weight, resolved);
        if (row.Index >= 0 && row.Index < _grid.Rows.Count) _grid.InvalidateRow(row.Index);
    }

    private static string StripStatusPrefix(string text) => text.TrimStart('○', '✓', ' ', '\u00A0');

    // ----- Custom device grid painting -----

    private void PaintGridCell(object? sender, DataGridViewCellPaintingEventArgs e)
    {
        if (e.Graphics is null || e.ColumnIndex < 0) return;
        var g = e.Graphics;
        var bounds = e.CellBounds;
        float s = DeviceDpi / 96f;

        if (e.RowIndex < 0)
        {
            using (var bg = new SolidBrush(UiTheme.Surface)) g.FillRectangle(bg, bounds);
            using (var line = new Pen(UiTheme.GridLine, Math.Max(1f, s)))
                g.DrawLine(line, bounds.Left, bounds.Bottom - 1, bounds.Right, bounds.Bottom - 1);
            string text = _grid.Columns[e.ColumnIndex].HeaderText ?? "";
            if (text.Length > 0)
            {
                var tb = new Rectangle(bounds.Left + (int)(14 * s), bounds.Top, Math.Max(1, bounds.Width - (int)(20 * s)), bounds.Height - 1);
                ContentAlignment align = e.ColumnIndex == 0 || e.ColumnIndex == _termux.Index
                    ? (e.ColumnIndex == 0 ? ContentAlignment.MiddleLeft : ContentAlignment.MiddleLeft)
                    : ContentAlignment.MiddleLeft;
                MonoText.Draw(g, text.ToUpperInvariant(), tb, 7.75f, UiWeight.Medium, UiTheme.Dim, align, 0.6f);
            }
            e.Handled = true;
            return;
        }

        var row = _grid.Rows[e.RowIndex];
        bool eligible = true;
        if (row.Tag is Device d && _apk is { } apk) eligible = apk.Version > d.Version;
        bool selected = _grid.Columns[0].Visible && row.Cells[0].Value is true;
        bool highlight = (_page <= 2) && selected;
        bool hovered = e.RowIndex == _hoverRow;
        Color rowBg = highlight ? UiTheme.CopperWash : hovered ? UiTheme.RowHover : UiTheme.Surface;
        using (var bg = new SolidBrush(rowBg)) g.FillRectangle(bg, bounds);
        using (var line = new Pen(UiTheme.GridLine, Math.Max(1f, s)))
            g.DrawLine(line, bounds.Left, bounds.Bottom - 1, bounds.Right, bounds.Bottom - 1);

        int firstVisible = 0;
        for (int i = 0; i < _grid.Columns.Count; ++i)
            if (_grid.Columns[i].Visible) { firstVisible = i; break; }
        if (highlight && e.ColumnIndex == firstVisible)
        {
            using var bar = new SolidBrush(UiTheme.Accent);
            g.FillRectangle(bar, bounds.X, bounds.Y, Math.Max(2, (int)Math.Round(2 * s)), bounds.Height - 1);
        }

        g.SmoothingMode = SmoothingMode.AntiAlias;
        if (e.ColumnIndex == 0 || (e.ColumnIndex == _termux.Index && row.Cells[_termux.Index] is DataGridViewCheckBoxCell))
        {
            bool isChecked = row.Cells[e.ColumnIndex].Value is true;
            bool readOnly = _grid.ReadOnly || _grid.Columns[e.ColumnIndex].ReadOnly || row.Cells[e.ColumnIndex].ReadOnly;
            int size = (int)Math.Round(17 * s);
            var box = new Rectangle(bounds.X + (bounds.Width - size) / 2, bounds.Y + (bounds.Height - size) / 2, size, size);
            DrawGridCheckBox(g, box, isChecked, !readOnly, s);
            e.Handled = true;
            return;
        }
        if (e.ColumnIndex == _termux.Index)
        {
            string dash = row.Cells[e.ColumnIndex].Value?.ToString() ?? "";
            MonoText.Draw(g, dash, new Rectangle(bounds.X + (int)(14 * s), bounds.Y, bounds.Width - (int)(20 * s), bounds.Height - 1),
                9f, UiWeight.Regular, UiTheme.Dim, ContentAlignment.MiddleLeft);
            e.Handled = true;
            return;
        }

        switch (e.ColumnIndex)
        {
            case 1:
            {
                string text = row.Cells[1].Value?.ToString() ?? "";
                int dot = Math.Max(4, (int)Math.Round(5 * s));
                int dotX = bounds.X + (int)(16 * s);
                int dotY = bounds.Y + (bounds.Height - 1 - dot) / 2;
                using (var dotBrush = new SolidBrush(eligible ? UiTheme.Accent : Color.FromArgb(120, UiTheme.Accent)))
                    g.FillEllipse(dotBrush, dotX, dotY, dot, dot);
                var tr = new Rectangle(dotX + dot + (int)(8 * s), bounds.Y, Math.Max(1, bounds.Right - (dotX + dot + (int)(10 * s)) - (int)(8 * s)), bounds.Height - 1);
                MixedText.Draw(g, text, tr, 10f, UiWeight.SemiBold, eligible ? UiTheme.Text : UiTheme.Muted, ContentAlignment.MiddleLeft);
                break;
            }
            case 2:
            {
                string text = row.Cells[2].Value?.ToString() ?? "";
                var tr = new Rectangle(bounds.X + (int)(14 * s), bounds.Y, Math.Max(1, bounds.Width - (int)(20 * s)), bounds.Height - 1);
                MonoText.Draw(g, text, tr, 9f, UiWeight.Regular, eligible ? UiTheme.Muted : UiTheme.Dim, ContentAlignment.MiddleLeft);
                break;
            }
            case 3:
            {
                var tr = new Rectangle(bounds.X + (int)(14 * s), bounds.Y, Math.Max(1, bounds.Width - (int)(18 * s)), bounds.Height - 1);
                if (row.Cells[3].Tag is VersionInfo info)
                {
                    if (info.Eligible)
                    {
                        float x = tr.X;
                        string oldText = info.Current.ToString(CultureInfo.InvariantCulture);
                        string arrow = "  →  ";
                        string target = info.Target.ToString(CultureInfo.InvariantCulture);
                        int oldW = MonoText.Measure(oldText, 9f, UiWeight.Regular).Width;
                        int arrowW = MonoText.Measure(arrow, 9f, UiWeight.Regular).Width;
                        int targetW = MonoText.Measure(target, 9f, UiWeight.SemiBold).Width;
                        MonoText.Draw(g, oldText, new Rectangle((int)x, tr.Y, Math.Max(1, tr.Right - (int)x), tr.Height), 9f, UiWeight.Regular, UiTheme.Muted, ContentAlignment.MiddleLeft);
                        x += oldW;
                        MonoText.Draw(g, arrow, new Rectangle((int)x, tr.Y, Math.Max(1, tr.Right - (int)x), tr.Height), 9f, UiWeight.Regular, UiTheme.Accent, ContentAlignment.MiddleLeft);
                        x += arrowW;
                        MonoText.Draw(g, target, new Rectangle((int)x, tr.Y, Math.Max(1, tr.Right - (int)x), tr.Height), 9f, UiWeight.SemiBold, UiTheme.Text, ContentAlignment.MiddleLeft);
                    }
                    else
                    {
                        MonoText.Draw(g, info.Target.ToString(CultureInfo.InvariantCulture), tr, 9f, UiWeight.Regular, UiTheme.Dim, ContentAlignment.MiddleLeft);
                    }
                }
                else
                {
                    MonoText.Draw(g, row.Cells[3].Value?.ToString() ?? "", tr, 9f, UiWeight.Regular, UiTheme.Muted, ContentAlignment.MiddleLeft);
                }
                break;
            }
            case 4:
            {
                string raw = row.Cells[4].Value?.ToString() ?? "";
                if (row.Cells[4].Tag is RowStatus status)
                {
                    Color ink = RoleColor(status.Role);
                    int iconSize = (int)Math.Round(18 * s);
                    int left = bounds.X + (int)(14 * s);
                    int textLeft = left;
                    if (status.Kind != StatusKind.None)
                    {
                        var ir = new RectangleF(left, bounds.Y + (bounds.Height - 1 - iconSize) / 2f, iconSize, iconSize);
                        switch (status.Kind)
                        {
                            case StatusKind.Success:
                                IconPainter.Draw(g, UiIcon.CheckCircle, ir, ink, 1.75f);
                                break;
                            case StatusKind.Warning:
                                IconPainter.Draw(g, UiIcon.AlertTriangle, ir, ink, 1.75f);
                                break;
                            case StatusKind.Error:
                                IconPainter.Draw(g, UiIcon.XCircle, ir, ink, 1.75f);
                                break;
                            case StatusKind.Pending:
                                IconPainter.Draw(g, UiIcon.Circle, ir, UiTheme.Dim, 1.6f);
                                break;
                            case StatusKind.Cancelled:
                                IconPainter.Draw(g, UiIcon.MinusCircle, ir, ink, 1.7f);
                                break;
                            case StatusKind.Active:
                            {
                                // Static copper ring + dot in the grid (the footer button carries the breathing state).
                                var center = new PointF(ir.X + ir.Width / 2f, ir.Y + ir.Height / 2f);
                                using (var ring = new Pen(UiTheme.Accent, Math.Max(1.6f, 1.8f * s)))
                                    g.DrawEllipse(ring, ir.X + 1, ir.Y + 1, ir.Width - 2, ir.Height - 2);
                                float dot = Math.Max(4f, 6f * s);
                                using var dotBrush = new SolidBrush(UiTheme.Accent);
                                g.FillEllipse(dotBrush, center.X - dot / 2f, center.Y - dot / 2f, dot, dot);
                                break;
                            }
                        }
                        textLeft = left + iconSize + (int)(8 * s);
                    }
                    string shown = status.Kind == StatusKind.None ? raw : StripStatusPrefix(raw);
                    var textRect = new Rectangle(textLeft, bounds.Y, Math.Max(1, bounds.Right - textLeft - (int)(10 * s)), bounds.Height - 1);
                    float fontSize = (status.Kind == StatusKind.Success || status.Kind == StatusKind.Active) ? 9.25f : 9.25f;
                    MixedText.Draw(g, shown, textRect, fontSize, status.Weight, ink, ContentAlignment.MiddleLeft);
                }
                break;
            }
        }
        e.Handled = true;
    }

    private static void DrawGridCheckBox(Graphics g, Rectangle box, bool isChecked, bool enabled, float s)
    {
        Color fill = isChecked
            ? (enabled ? UiTheme.Accent : UiTheme.Lifted)
            : (enabled ? UiTheme.SurfaceAlt : UiTheme.Lifted);
        Color border = isChecked
            ? fill
            : (enabled ? Color.FromArgb(70, UiTheme.Text) : UiTheme.BorderStrong);
        int radius = Math.Max(2, (int)Math.Round(5 * s));
        using (var path = UiTheme.RoundedPath(box, radius))
        using (var brush = new SolidBrush(fill))
        using (var pen = new Pen(border, Math.Max(1f, 1.1f * s)))
        {
            g.FillPath(brush, path);
            g.DrawPath(pen, path);
        }
        if (isChecked)
        {
            using var check = new Pen(enabled ? UiTheme.OnAccent : UiTheme.DisabledInk, Math.Max(1.6f, 1.8f * s))
            {
                StartCap = LineCap.Round, EndCap = LineCap.Round, LineJoin = LineJoin.Round
            };
            g.DrawLines(check,
            [
                new PointF(box.X + box.Width * 0.25f, box.Y + box.Height * 0.52f),
                new PointF(box.X + box.Width * 0.43f, box.Y + box.Height * 0.70f),
                new PointF(box.X + box.Width * 0.76f, box.Y + box.Height * 0.33f)
            ]);
        }
    }

    // ----- State helpers -----

    private void UpdateApkChip()
    {
        if (_apk is not null)
        {
            _apkBadge.Text = L("已就绪", "Ready");
            _apkBadge.Tone = ChipTone.Success;
        }
        else if (_downloadKind == StatusKind.Active)
        {
            _apkBadge.Text = L("下载中", "Downloading");
            _apkBadge.Tone = ChipTone.Accent;
        }
        else if (_downloadKind == StatusKind.Error)
        {
            _apkBadge.Text = L("下载失败", "Download failed");
            _apkBadge.Tone = ChipTone.Danger;
        }
        else
        {
            _apkBadge.Text = L("等待中", "Waiting");
            _apkBadge.Tone = ChipTone.Muted;
        }
    }

    private void UpdateConnectChip()
    {
        switch (_connectionKind)
        {
            case StatusKind.Success:
                _connectChip.Text = L("已连接", "Connected");
                _connectChip.Tone = ChipTone.Success;
                break;
            case StatusKind.Active:
                _connectChip.Text = L("发现中", "Discovering");
                _connectChip.Tone = ChipTone.Accent;
                break;
            case StatusKind.Warning:
                _connectChip.Text = L("发现中", "Discovering");
                _connectChip.Tone = ChipTone.Warning;
                break;
            case StatusKind.Error:
                _connectChip.Text = L("等待中", "Waiting");
                _connectChip.Tone = ChipTone.Warning;
                break;
            default:
                _connectChip.Text = L("等待中", "Waiting");
                _connectChip.Tone = ChipTone.Muted;
                break;
        }
    }

    private void UpdateDeviceChip()
    {
        if (_page == 1)
        {
            var selected = Selected();
            _deviceChip.Visible = selected.Length > 0;
            _deviceChip.Text = LF("已选 {0} 台", "Selected ({0})", selected.Length);
            _deviceChip.Tone = ChipTone.Accent;
        }
        else if (_page == 2)
        {
            _deviceChip.Visible = true;
            _deviceChip.Text = L("升级中", "Updating");
            _deviceChip.Tone = ChipTone.Accent;
        }
        else if (_page == 3)
        {
            _deviceChip.Visible = true;
            int.TryParse(_verifiedCount.Text, out int upgraded);
            _deviceChip.Text = LF("已升级 {0} 台", "Upgraded ({0})", upgraded);
            _deviceChip.Tone = ChipTone.Success;
        }
        else
        {
            _deviceChip.Visible = false;
        }
    }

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
        var header = _grid.ColumnHeadersDefaultCellStyle.Font ?? UiFont.Latin(8f, UiWeight.Medium);
        int[] baseWidths = [58, 100, 138, 148, 200, 104];
        foreach (DataGridViewColumn column in _grid.Columns)
        {
            int title = TextRenderer.MeasureText(column.HeaderText, header).Width + Px(26);
            column.MinimumWidth = Math.Max(title, Px(baseWidths[Math.Min(column.Index, baseWidths.Length - 1)]));
        }
        _grid.ColumnHeadersHeight = Px(36);
        _grid.RowTemplate.Height = Px(42);
        foreach (DataGridViewRow row in _grid.Rows) row.Height = Px(42);
        _shell.RowStyles[0].Height = Px(32);
        _shell.RowStyles[1].Height = Px(56);
        _shell.RowStyles[2].Height = Px(44);
        _shell.RowStyles[4].Height = Px(56);
        _resultsLayout.RowStyles[1].Height = Px(72);
        int columns = _grid.Columns.Cast<DataGridViewColumn>().Sum(c => c.MinimumWidth);
        int cardButtons = Math.Max(_secondary.PreferredSize.Width + _local.PreferredSize.Width + Px(16),
            _manual.PreferredSize.Width + _guide.PreferredSize.Width + Px(16));
        int width = Math.Max(Px(920), Math.Max(columns + Px(72), cardButtons + Px(160)));
        var content = new Size(width, Px(620));
        MinimumSize = new Size(Math.Min(work.Width, content.Width), Math.Min(work.Height, content.Height));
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
        int inner = Math.Max(Px(420), ClientSize.Width - Px(32));
        int updateInner = Math.Max(Px(200), (int)Math.Floor((inner - Px(12)) * 0.56) - Px(44));
        int welcomeInner = Math.Max(Px(160), (int)Math.Floor((inner - Px(12)) * 0.44) - Px(44));
        foreach (var label in new[] { _updateDescription, _status })
            label.MaximumSize = new Size(updateInner, 0);
        _meter.MaximumSize = new Size(Math.Max(Px(100), updateInner - Px(88)), 0);
        _download0.MaximumSize = new Size(Math.Max(Px(120), updateInner - Px(28 + 31)), 0);
        _connectDescription.MaximumSize = new Size(welcomeInner, 0);
        _connected0.MaximumSize = new Size(Math.Max(Px(110), welcomeInner - Px(28 + 31)), 0);
        int optionCol = Math.Max(Px(160), inner - Px(32 + 24 + 27));
        _portNote.MaximumSize = new Size(optionCol, 0);
        _cleanNote.MaximumSize = new Size(optionCol, 0);
        _termuxNote.MaximumSize = new Size(Math.Max(Px(160), inner - Px(32 + 28)), 0);
        _upgradeHint.MaximumSize = new Size(Math.Max(Px(180), inner - Px(40 + 190)), 0);
        _resultsSubtitle.MaximumSize = new Size(Math.Max(Px(180), inner - Px(40)), 0);
        _notice.MaximumSize = new Size(Math.Max(Px(160), inner - Px(8)), 0);
        _emptyLabel.MaximumSize = new Size(Math.Max(Px(160), inner - Px(64)), 0);
        UpdateStatusStripHeight();
    }

    private void UpdateStatusStripHeight()
    {
        if (_statusStrip.IsDisposed) return;
        int Px(int value) => LogicalToDeviceUnits(value);
        int inner = Math.Max(Px(420), ClientSize.Width - Px(32));
        int colWidth = Math.Max(Px(120), (inner - Px(8)) / 3);
        int textWidth = Math.Max(Px(60), colWidth - Px(42));
        int Measure(Label label)
        {
            string text = string.IsNullOrEmpty(label.Text) ? " " : label.Text;
            Font font = label.Font ?? UiFont.Latin(9f);
            return TextRenderer.MeasureText(text, font, new Size(textWidth, int.MaxValue),
                TextFormatFlags.WordBreak | TextFormatFlags.NoPrefix).Height;
        }
        int textHeight = Math.Max(Measure(_download1), Math.Max(Measure(_connected1), Measure(_versions1)));
        int height = Math.Max(Px(26), textHeight) + _statusStrip.Padding.Vertical + Px(4);
        if (_statusStrip.MinimumSize.Height != height) _statusStrip.MinimumSize = new Size(0, height);
        if (_statusStrip.Height != height) _statusStrip.Height = height;
        _statusStrip.Invalidate();
    }

    private void UpdateDeviceCardHeight()
    {
        if (_shell.IsDisposed) return;
        _gridHost.Invalidate();
    }

    private bool _fitting;

    protected override void OnLayout(LayoutEventArgs levent)
    {
        base.OnLayout(levent);
        if (_fitting || !IsHandleCreated || !Visible || WindowState != FormWindowState.Normal) return;
        _fitting = true;
        try { EnsureFit(); }
        catch (ObjectDisposedException) { }
        finally { _fitting = false; }
    }

    // Grow the window only when the active page no longer fits (never shrink a user-resized window).
    private void EnsureFit()
    {
        if (_page == 0) return;
        int Px(int value) => LogicalToDeviceUnits(value);
        PerformLayout();
        int rows = _grid.Rows.Count;
        int need = _deviceHeader.Height + _grid.ColumnHeadersHeight + _grid.RowTemplate.Height * Math.Clamp(rows, 1, 4) + Px(6);
        if (_page == 1 && rows == 0) need = Px(170);
        bool tight = _deviceCard.Height < need;
        if (_page == 1)
        {
            int fixedNeed = _statusStrip.Height + Px(10) + _optionsCard.Height + Px(10)
                            + (_notice.Visible ? _notice.Height + Px(8) : 0) + need;
            if (_page1.Height < fixedNeed) tight = true;
        }
        else if (_page == 2)
        {
            if (_page2.Height < _upgradeCard.Height + Px(10) + need) tight = true;
        }
        else if (_page == 3)
        {
            if (_page3.Height < _resultsCard.Height + Px(10) + need) tight = true;
        }
        if (tight) FitWindowHeight();
    }

    private void FitWindowHeight()
    {
        if (!IsHandleCreated || WindowState != FormWindowState.Normal) return;
        int Px(int value) => LogicalToDeviceUnits(value);
        var area = Screen.FromControl(this).WorkingArea;
        PerformLayout();
        int rows = _grid.Rows.Count;
        int gridRows = Math.Clamp(rows, 1, 4);
        int gridNeed = _grid.ColumnHeadersHeight + _grid.RowTemplate.Height * gridRows + Px(4);
        int deviceNeed = _deviceHeader.Height + gridNeed + Px(2);
        if (_page == 1 && rows == 0) deviceNeed = Px(170);
        var active = _page switch { 0 => _page0, 1 => _page1, 2 => _page2, _ => _page3 };
        int extra = Math.Max(0, ClientSize.Height - active.Height);
        int pageNeed;
        if (_page == 0)
        {
            pageNeed = active.Height;
        }
        else if (_page == 1)
        {
            pageNeed = _statusStrip.Height + Px(10) + _optionsCard.Height + Px(10)
                       + (_notice.Visible ? _notice.Height + Px(8) : 0) + deviceNeed;
        }
        else if (_page == 2)
        {
            pageNeed = _upgradeCard.Height + Px(10) + deviceNeed;
        }
        else
        {
            pageNeed = _resultsCard.Height + Px(10) + deviceNeed;
        }
        int target = Math.Max(Px(620), extra + pageNeed);
        if (_page > 0)
        {
            int deficit = deviceNeed - _deviceCard.Height;
            if (deficit > 0) target = Math.Max(target, ClientSize.Height + deficit + Px(4));
        }
        target = Math.Min(target, Math.Max(Px(620), area.Height));
        if (Math.Abs(ClientSize.Height - target) > 2)
        {
            ClientSize = new Size(ClientSize.Width, Math.Max(Px(620), target));
            PerformLayout();
        }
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
        bool marquee = _bar.Style == ProgressBarStyle.Marquee;
        var barState = _bar.State;
        int progress = _bar.Value;

        string version = typeof(UpdaterForm).Assembly.GetName().Version?.ToString(3) ?? "";
        Text = $"LinkHub Updater {version}";
        _title.Text = "LinkHub Updater";
        _title.Font = UiFont.Latin(16.5f, UiWeight.Bold);
        _title.ForeColor = UiTheme.Text;
        _versionBadge.Text = $"v{version}";
        _footerHint.Text = L("APK v2/v3 签名校验 · SHA-256 设备端复核", "APK v2/v3 signature · SHA-256 device verify");
        _footerHint.ForeColor = UiTheme.Muted;

        SetLabel(_updateTitle, L("升级文件", "Update file"), 13.5f, UiWeight.SemiBold, TextRole.Normal);
        SetLabel(_updateDescription, L("从 Cloudflare 下载最新 LinkHub APK，或安装本地 APK 文件。", "Download the latest LinkHub APK from Cloudflare or install a local file."), 9.5f, UiWeight.Regular, TextRole.Muted);
        SetLabel(_welcomeTitle, L("设备连接", "Device connection"), 13.5f, UiWeight.SemiBold, TextRole.Normal);
        SetLabel(_connectDescription, L("让电脑和 LinkHub 连接同一局域网并开启无线调试，工具会自动发现设备。", "Connect your PC and LinkHub to the same local network and turn on Wireless debugging. Devices are discovered automatically."), 9.5f, UiWeight.Regular, TextRole.Muted);
        SetLabel(_deviceTitle, LF("设备（{0}）", "Devices ({0})", _grid.Rows.Count), 11.5f, UiWeight.SemiBold, TextRole.Normal);
        SetLabel(_emptyLabel, L("尚未连接设备。请使用手动连接填写设备 IP 和端口。", "No devices connected. Use Manual connection to enter an IP and port."), 9.5f, UiWeight.Regular, TextRole.Muted);
        _emptyLabel.TextAlign = ContentAlignment.MiddleCenter;
        _manualEmptyText(L("手动连接设备", "Connect device manually"));
        _termuxNote.Text = TermuxPrompt;
        _termuxNote.Font = UiFont.ForText(TermuxPrompt, 9f, UiWeight.Regular);
        _termuxNote.Tag = TextRole.Warning;
        _termux.HeaderText = TermuxHeader;
        _clean.Text = CleanLabel;
        _fixedPort.Text = PortOptionLabel;
        _portNote.Text = PortNoteText;
        _portNote.Font = UiFont.ForText(PortNoteText, 9f, UiWeight.Regular);
        _portNote.Tag = TextRole.Muted;
        _cleanNote.Text = CleanHelperText;
        _cleanNote.Font = UiFont.ForText(CleanHelperText, 9f, UiWeight.Regular);
        _cleanNote.Tag = TextRole.Muted;
        _secondary.Text = L("重新下载", "Download again");
        _local.Text = L("本地APK安装", "Install local APK");
        _manual.Text = L("手动连接", "Manual connection");
        _manualP1.Text = L("手动连接设备", "Connect device manually");
        _guide.Text = L("查看图文说明", "Setup guide");
        _selectAll.Text = L("全选", "Select all");
        _rescan.Text = L("重新扫描", "Rescan");
        _grid.Columns[0].HeaderText = L("选择", "Select");
        _grid.Columns[1].HeaderText = "LinkHub";
        _grid.Columns[2].HeaderText = L("IP 和端口", "IP and port");
        _grid.Columns[3].HeaderText = L("版本比对", "Versions");
        _grid.Columns[4].HeaderText = L("状态", "Status");
        _upgradeCaption.Text = L("升级中", "Updating");
        _upgradeCaption.Font = UiFont.Latin(8.25f, UiWeight.Medium);
        _upgradeCaption.ForeColor = UiTheme.Muted;
        _upgradePercent.Font = UiFont.Mono(28f, UiWeight.Bold);
        _upgradePercent.ForeColor = UiTheme.Text;
        _meter.Font = UiFont.Mono(8.25f, UiWeight.Medium);
        _downloadPercent.Font = UiFont.Mono(18f, UiWeight.Bold);
        _downloadPercent.ForeColor = UiTheme.Text;
        _upgradeRail.SetLabels(L("版本校验", "Version check"), L("传输 APK", "Transfer APK"), L("设备端 SHA-256", "Device SHA-256"), L("安装并启动", "Install & launch"));
        _upgradeHint.Text = L("请保持 LinkHub 和电脑的网络连接。", "Keep your PC and LinkHub connected to the network.");
        _upgradeHint.Font = UiFont.ForText(_upgradeHint.Text, 9.5f, UiWeight.Regular);
        _upgradeHint.Tag = TextRole.Muted;
        SetLabel(_upgradeTitle, LF("正在升级 {0} 台设备…", "Updating {0} device(s)…", Math.Max(1, Selected().Length)), 13.5f, UiWeight.SemiBold, TextRole.Normal);
        SetLabel(_resultsTitle, L("升级结果", "Upgrade results"), 13.5f, UiWeight.SemiBold, TextRole.Normal);
        SetLabel(_resultsSubtitle, L("查看各台 LinkHub 的升级结果。", "Review the result for each LinkHub."), 9.5f, UiWeight.Regular, TextRole.Muted);
        SetLabel(_verifiedLabel, L("验证通过", "Verified"), 9f, UiWeight.Regular, TextRole.Muted);
        SetLabel(_warningLabel, L("有提示", "With warnings"), 9f, UiWeight.Regular, TextRole.Muted);
        SetLabel(_failedLabel, L("失败", "Failed"), 9f, UiWeight.Regular, TextRole.Muted);
        SetLabel(_cancelledLabel, L("已取消", "Cancelled"), 9f, UiWeight.Regular, TextRole.Muted);
        _verifiedCount.ForeColor = UiTheme.Success;
        _warningCount.ForeColor = UiTheme.Warning;
        _failedCount.ForeColor = UiTheme.Danger;
        _cancelledCount.ForeColor = UiTheme.Muted;
        _resultsChip.Text = L("已完成", "Done");
        _resultsChip.Tone = ChipTone.SuccessOutline;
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
            }
        }
        SetLabel(_status, status, 9.5f, UiWeight.Regular, _status.Tag is TextRole r ? r : TextRole.Muted);
        if (barState == ProgressState.Failed) MeterFailed(meter);
        else if (marquee) Meter(null, meter);
        else Meter(progress, meter);
        _language.Enabled = _page != 2;
    }

    private void _manualEmptyText(string text)
    {
        _emptyAction.Text = text;
    }

    private void RefreshChecks()
    {
        if (_page >= 2) return;
        var selected = Selected();
        bool downloading = _apk is null && _downloadKind == StatusKind.Active;
        string downloadText;
        if (_apk is not null)
            downloadText = LF("✓  升级文件（版本 {0}）", "✓  Update ready (version {0})", _apk.Version);
        else if (downloading)
            downloadText = L("正在下载升级文件…", "Downloading update…");
        else if (_downloadKind == StatusKind.Error)
            downloadText = L("升级文件尚未就绪", "Update file unavailable");
        else
            downloadText = L("○  准备升级文件", "○  Prepare update");
        string downloadClean = StripStatusPrefix(downloadText);
        var downloadRole = _apk is not null || downloading ? TextRole.Normal : TextRole.Muted;
        SetLabel(_download0, downloadClean, 10f, UiWeight.SemiBold, downloadRole);
        SetLabel(_download1, downloadClean, 9.5f, UiWeight.Medium, downloadRole);
        _downloadIcon0.Kind = _downloadKind;
        _downloadIcon1.Kind = _downloadKind;
        UpdateApkChip();

        string connectedText = StripStatusPrefix(_initialConnection());
        TextRole connectedRole = _connectionKind switch
        {
            StatusKind.Error => TextRole.Danger,
            StatusKind.Warning => TextRole.Warning,
            StatusKind.Pending => TextRole.Muted,
            StatusKind.Active => TextRole.Normal,
            _ => TextRole.Normal
        };
        SetLabel(_connected0, connectedText, 10f, UiWeight.SemiBold, connectedRole);
        _connectedIcon0.Kind = _connectionKind;
        UpdateConnectChip();
        _welcomeList.Update(_detected, _connectionKind);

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
        UpdateDeviceChip();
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
            var targetContent = _page == 1 ? _page1 : _page == 2 ? _page2 : _page3;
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
        _grid.ReadOnly = _page >= 2;
        _grid.Columns[0].Visible = _page == 1;
        bool empty = _page == 1 && _grid.Rows.Count == 0;
        _grid.Visible = !empty;
        _emptyPanel.Visible = empty;
        _emptyLabel.Visible = empty;
        _emptyAction.Visible = empty;
        if (empty)
        {
            _emptyPanel.BringToFront();
            _emptyLabel.BringToFront();
        }
        bool hasTermux = _page == 1 && _grid.Rows.Cast<DataGridViewRow>().Any(r => r.Tag is Device { HasTermux: true });
        _termuxRow.Visible = hasTermux;
        _termuxNote.Visible = hasTermux;
        _termuxGlyph.Visible = hasTermux;
        _termux.Visible = hasTermux;
        bool noticeVisible = _page == 1 && _notice.Text.Length > 0;
        _notice.Visible = noticeVisible;
        _page1.RowStyles[2].SizeType = noticeVisible ? SizeType.AutoSize : SizeType.Absolute;
        _page1.RowStyles[2].Height = 0;
        _manualP1.Visible = _page == 1;
        _selectAll.Visible = _page == 1;
        _rescan.Visible = _page == 1;
        _cancelledTile.Visible = _page == 3;
        _next.Busy = _page == 2;
        _next.Icon = UiIcon.None;
        _next.TrailingIcon = _page switch { 0 => UiIcon.ArrowRight, 1 => UiIcon.ArrowUp, 2 => UiIcon.None, _ => UiIcon.None };
        _next.Icon = _page == 3 ? UiIcon.Check : UiIcon.None;
        _next.Text = _page switch { 0 => L("继续", "Continue"), 1 => L("升级", "Update"), 2 => L("升级中", "Updating"), _ => L("关闭", "Close") };
        if (_page == 1)
        {
            // The step-2 call to action keeps the approved "下一步 · 升级" label.
            _next.Text = L("下一步 · 升级", "Update");
        }
        if (_page >= 2) _next.Enabled = _page == 3;
        _secondary.Enabled = !_busy && _page == 0;
        _local.Enabled = !_busy && _page == 0;
        _selectAll.Enabled = !_busy;
        _rescan.Enabled = !_busy;
        _manual.Enabled = !_busy;
        _manualP1.Enabled = !_busy;
        _emptyAction.Enabled = !_busy;
        _stepper.SetLabels(L("升级文件", "Update file"), L("选择设备", "Select devices"), L("升级与验证", "Upgrade & verify"));
        _stepper.SetProgress(_page switch { 0 => 0, 1 => 1, _ => 2 }, _page == 3);
        SetLabel(_deviceTitle, LF("设备（{0}）", "Devices ({0})", _grid.Rows.Count), 11.5f, UiWeight.SemiBold, TextRole.Normal);
        RefreshChecks();
        UpdateDeviceChip();
        batch.Dispose();
        UpdateTextWrap();
        PerformLayout();
        FitWindowHeight();
        _grid.Invalidate();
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
        if (_connectionKind == StatusKind.Pending) _connectionKind = StatusKind.Active;
        if (_page == 0) RefreshChecks();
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
        _bar.State = ProgressState.Normal;
        if (_bar.Style != style) _bar.Style = style;
        if (value is int number)
        {
            _bar.PreciseValue = 0;
            if (_bar.Value != number) _bar.Value = number;
            else _bar.Invalidate();
            _downloadPercent.Text = $"{number}%";
            _downloadPercent.Visible = true;
        }
        else
        {
            _downloadPercent.Visible = false;
        }
        if (!string.Equals(_meter.Text, label, StringComparison.Ordinal))
        {
            _meter.Text = label;
            _meter.Font = UiFont.Mono(8.25f, UiWeight.Medium);
        }
        _meter.ForeColor = UiTheme.Muted;
        _meter.Tag = TextRole.Muted;
    }

    private void MeterPrecise(double? percent, string label)
    {
        var style = percent is null ? ProgressBarStyle.Marquee : ProgressBarStyle.Continuous;
        _bar.State = ProgressState.Normal;
        if (_bar.Style != style) _bar.Style = style;
        if (percent is double value)
        {
            _lastDownloadPercent = Math.Clamp(value, 0, 100);
            int whole = (int)_lastDownloadPercent;
            _bar.PreciseValue = _lastDownloadPercent;
            if (_bar.Value != whole) _bar.Value = whole;
            else _bar.Invalidate();
            _downloadPercent.Text = $"{Math.Round(_lastDownloadPercent)}%";
            _downloadPercent.Visible = true;
        }
        else
        {
            _downloadPercent.Visible = false;
        }
        if (!string.Equals(_meter.Text, label, StringComparison.Ordinal))
        {
            _meter.Text = label;
            _meter.Font = UiFont.Mono(8.25f, UiWeight.Medium);
        }
        _meter.ForeColor = UiTheme.Muted;
        _meter.Tag = TextRole.Muted;
    }

    private void MeterFailed(string label)
    {
        _bar.Style = ProgressBarStyle.Continuous;
        _bar.State = ProgressState.Failed;
        if (_lastDownloadPercent > 0)
        {
            _bar.PreciseValue = _lastDownloadPercent;
            _bar.Value = (int)Math.Round(_lastDownloadPercent);
            _downloadPercent.Text = $"{Math.Round(_lastDownloadPercent)}%";
            _downloadPercent.Visible = true;
        }
        else
        {
            _bar.PreciseValue = 0;
            _bar.Value = 0;
            _downloadPercent.Visible = false;
        }
        _bar.Invalidate();
        _meter.Text = label;
        _meter.Font = UiFont.Mono(8.25f, UiWeight.Medium);
        _meter.ForeColor = UiTheme.Danger;
        _meter.Tag = TextRole.Danger;
    }

    private static int StageForPercent(int percent) => percent >= 90 ? 3 : percent >= 75 ? 2 : percent > 0 ? 1 : 0;

    private int StageFor(string activity, int percent)
    {
        if (activity == L("正在验证版本并启动", "Verifying version and launching") ||
            activity == L("Android 正在安装", "Installing on Android") ||
            activity == L("正在卸载旧版", "Uninstalling previous version") ||
            activity == L("正在配置并验证端口 5555", "Configuring and verifying port 5555"))
            return 3;
        if (activity == L("正在写入 Android 安装会话", "Writing APK to the Android install session")) return 2;
        if (activity == L("正在通过 ADB 文件同步传送升级文件", "Sending APK with ADB file sync")) return 1;
        return StageForPercent(percent);
    }

    private void UpdateUpgradeProgress(int percent)
    {
        int value = Math.Clamp(percent, 0, 100);
        _upgradeBar.State = ProgressState.Normal;
        _upgradeBar.PreciseValue = value;
        if (_upgradeBar.Value != value) _upgradeBar.Value = value;
        else _upgradeBar.Invalidate();
        _upgradePercent.Text = $"{value}%";
        _upgradePercent.ForeColor = UiTheme.Text;
        if (!_upgradeRail.Finished)
        {
            _upgradeRail.Percent = value;
            _upgradeRail.Stage = StageForPercent(value);
        }
        _upgradeRail.Invalidate();
    }

    private async Task DownloadAsync(string? localPath = null)
    {
        _downloadSource?.Cancel();
        using var operation = CancellationTokenSource.CreateLinkedTokenSource(_lifetime.Token);
        _downloadSource = operation;
        _local.Enabled = localPath == null;
        _busy = true;
        _apk = null;
        _lastDownloadPercent = 0;
        _downloadKind = StatusKind.Active;
        _bar.State = ProgressState.Normal;
        _bar.Style = ProgressBarStyle.Marquee;
        _downloadPercent.Visible = false;
        _downloadPercent.Text = "";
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
                    MeterPrecise(null, LF("已下载 {0}", "Downloaded {0}", amount));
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
            MeterFailed(L("升级文件尚未就绪", "Update file unavailable"));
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
        _emptyAction.Enabled = false;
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
            RefreshPage();
            UiDialog.Show(this, L("手动连接", "Manual connection"), message, DialogTone.Danger);
        }
        catch (Exception) when (_closing) { }
        finally
        {
            _busy = false;
            if (!_closing)
            {
                _manual.Enabled = true;
                _manualP1.Enabled = true;
                _emptyAction.Enabled = true;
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
            bool selected = eligible && (selectedEndpoints?.Contains(device.Endpoint) ?? devices.Count == 1);
            string status = eligible ? L("可以升级", "Ready to update") : L("当前版本已达到或高于升级包", "Already up to date or newer");
            string comparison = eligible ? $"{device.Version}  →  {apk.Version}" : apk.Version.ToString(CultureInfo.InvariantCulture);
            int index = _grid.Rows.Add(selected, device.Model, device.Endpoint, comparison, status);
            var row = _grid.Rows[index];
            row.Tag = device;
            row.Cells[0].ReadOnly = !eligible;
            row.Cells[3].Tag = new VersionInfo(device.Version, apk.Version, eligible);
            row.Cells[1].Style.ForeColor = eligible ? UiTheme.Text : UiTheme.Muted;
            row.Cells[2].Style.ForeColor = eligible ? UiTheme.Muted : UiTheme.Dim;
            SetRowStatus(row, status,
                eligible ? TextRole.Success : TextRole.Muted,
                eligible ? UiWeight.SemiBold : UiWeight.Regular,
                eligible ? StatusKind.Success : StatusKind.None);
            if (!device.HasTermux)
            {
                row.Cells[_termux.Index] = new DataGridViewTextBoxCell();
                row.Cells[_termux.Index].ReadOnly = true;
                row.Cells[_termux.Index].Value = "—";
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
            var facts = removalRows.Select(r => r.Tag is Device d ? $"{d.Model} · {d.Endpoint}" : "").Where(s => s.Length > 0).ToList();
            if (!UiDialog.Confirm(this, TermuxHeader,
                L("将永久删除以下设备用户 0 中的 Termux 及其数据：", "Permanently remove Termux and its data for user 0 on these devices?"),
                L("移除", "Remove"), L("取消", "Cancel"), true, DialogTone.Danger,
                facts: facts,
                hint: L("请先备份 Termux 数据，此操作无法撤销。", "Back up Termux data first. This cannot be undone."), hintDanger: true))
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
                        UiDialog.Show(this, CleanShort, $"{target.Model} · {target.Endpoint}\n\n{ex.Message}\n\n{hint}", DialogTone.Warning);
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
        bool ConfirmClean(Device target) => UiDialog.Confirm(this, CleanShort,
            L("将卸载 LinkHub 并永久删除本地应用数据。如果安装失败，设备可能没有可用的 LinkHub。继续吗？",
              "Uninstall LinkHub and permanently delete local app data? If installation fails, LinkHub may be unavailable."),
            L("继续", "Continue"), L("取消", "Cancel"), false, DialogTone.Warning,
            pairs: new[] { ($"{target.Model} · {target.Endpoint}", $"{target.Version} → {apk.Version}") });
        _page = 2;
        _busy = true;
        using (new LayoutBatch(this))
        {
            _grid.CurrentCell = null;
            foreach (DataGridViewRow row in _grid.Rows) row.Visible = rows.Contains(row);
            _upgradeRail.Finished = false;
            _upgradeRail.Stage = 0;
            _upgradeRail.Percent = 0;
            SetLabel(_upgradeTitle, LF("正在升级 {0} 台设备…", "Updating {0} device(s)…", rows.Length), 13.5f, UiWeight.SemiBold, TextRole.Normal);
            SetLabel(_upgradeHint, L("请保持 LinkHub 和电脑的网络连接。", "Keep your PC and LinkHub connected to the network."), 9.5f, UiWeight.Regular, TextRole.Muted);
            _upgradeCaption.Text = L("升级中", "Updating");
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
        _upgradeRail.Finished = true;
        _upgradeRail.Stage = 3;
        _upgradeRail.Percent = 100;
        _upgradeRail.Invalidate();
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
            SetRowStatus(row, L("等待升级", "Queued"), TextRole.Muted, UiWeight.Regular, StatusKind.Pending);
            await limiter.WaitAsync();
            bool finished = false;
            bool completedSuccessfully = false;
            try
            {
                var device = (Device)row.Tag!;
                string activity = L("正在连接", "Connecting");
                SetRowStatus(row, activity, TextRole.Normal, UiWeight.Regular, StatusKind.Active);
                var stage = new Progress<string>(value =>
                {
                    if (finished || activity == value) return;
                    activity = value;
                    Diagnostics.Record(device.Endpoint, value);
                    int percent = percentages[index];
                    if (percent < 100)
                        SetRowStatus(row, LF("{0} · {1}%", "{0} · {1}%", activity, percent), TextRole.Normal, UiWeight.Regular, StatusKind.Active);
                    if (_page == 2)
                    {
                        _upgradeRail.Stage = StageFor(activity, percent);
                        _upgradeRail.Percent = percent;
                        _upgradeRail.Invalidate();
                    }
                });
                var progress = new Progress<int>(value =>
                {
                    if (finished || value <= percentages[index] || value >= 100) return;
                    percentages[index] = Math.Max(value, percentages[index]);
                    if (_page == 2)
                    {
                        SetRowStatus(row, LF("{0} · {1}%", "{0} · {1}%", activity, percentages[index]), TextRole.Normal, UiWeight.Regular, StatusKind.Active);
                        int total = (int)percentages.Average();
                        UpdateUpgradeProgress(total);
                        _upgradeRail.Stage = StageFor(activity, percentages[index]);
                        _upgradeRail.Percent = percentages[index];
                        _upgradeRail.Invalidate();
                    }
                });
                string? warning = await _adb.UpgradeAsync(device, apk, fixedPort, progress, stage, _lifetime.Token, clean ? ConfirmClean : null, removals.Contains(row));
                ++succeeded;
                if (warning is not null) ++warnings;
                completedSuccessfully = true;
                SetRowStatus(row, warning ?? L("✓ 升级成功，已打开 App", "✓ Updated and launched"),
                    warning is null ? TextRole.Success : TextRole.Warning, UiWeight.SemiBold,
                    warning is null ? StatusKind.Success : StatusKind.Warning);
            }
            catch (OperationCanceledException) when (clean && !_lifetime.IsCancellationRequested)
            {
                cancelled++;
                SetRowStatus(row, L("已取消，未卸载。", "Cancelled. Nothing removed."), TextRole.Muted, UiWeight.Regular, StatusKind.Cancelled);
            }
            catch (Exception ex)
            {
                string text = !clean && ex.Message.Contains("INSTALL_FAILED_INSUFFICIENT_STORAGE", StringComparison.Ordinal)
                    ? L("失败：设备可用安装空间不足。", "Failed – insufficient device storage.")
                    : LF("失败：{0}", "Failed – {0}", Short(UiText.TranslateExisting(ex.Message)));
                SetRowStatus(row, text, TextRole.Danger, UiWeight.Regular, StatusKind.Error);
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
