using System.Net;
using System.Runtime.InteropServices;

namespace LinkHubUpdater;

internal sealed class ConnectionDialog : Form
{
    [DllImport("user32.dll")]
    private static extern bool ReleaseCapture();
    [DllImport("user32.dll")]
    private static extern IntPtr SendMessage(IntPtr hWnd, int msg, IntPtr wParam, IntPtr lParam);

    private readonly InputField _ipField = new() { Width = 240, Height = 40, Margin = new Padding(0) };
    private readonly InputField _portField = new() { Width = 116, Height = 40, Margin = new Padding(0) };
    private readonly Label _error = new() { AutoSize = true, Margin = new Padding(0, 8, 0, 0), Visible = false, BackColor = Color.Transparent };
    public string Endpoint { get; private set; } = "";

    private TextBox _ip => _ipField.Box;
    private TextBox _port => _portField.Box;

    public ConnectionDialog()
    {
        Text = L("手动连接", "Manual connection");
        DoubleBuffered = true;
        AutoScaleDimensions = new SizeF(96, 96);
        AutoScaleMode = AutoScaleMode.Dpi;
        StartPosition = FormStartPosition.CenterParent;
        FormBorderStyle = FormBorderStyle.None;
        MinimizeBox = MaximizeBox = false;
        ShowInTaskbar = false;
        BackColor = Color.FromArgb(20, 22, 26);
        ForeColor = UiTheme.Text;
        Font = UiFont.ForText(Text, 9.75f, UiWeight.Regular);
        Padding = new Padding(0);

        int Px(int value) => LogicalToDeviceUnits(value);
        int width = Px(480);
        int pad = Px(22);
        int inner = width - pad * 2;

        var table = new TableLayoutPanel
        {
            ColumnCount = 1, RowCount = 0, AutoSize = true, AutoSizeMode = AutoSizeMode.GrowAndShrink,
            BackColor = BackColor, Margin = new Padding(0), Padding = new Padding(0),
            Location = new Point(pad, pad), Width = inner
        };
        table.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, inner));

        // Header.
        var header = new TableLayoutPanel
        {
            ColumnCount = 2, RowCount = 1, AutoSize = true, AutoSizeMode = AutoSizeMode.GrowAndShrink,
            BackColor = BackColor, Margin = new Padding(0), Dock = DockStyle.Fill
        };
        header.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, Px(42)));
        header.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        header.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        var disc = new DialogIconDisc(DialogTone.Accent, UiIcon.Link) { Anchor = AnchorStyles.Left, Margin = new Padding(0) };
        var titleLabel = new Label
        {
            Text = Text, AutoSize = true, ForeColor = UiTheme.Text, BackColor = Color.Transparent,
            Font = UiFont.ForText(Text, 12.5f, UiWeight.SemiBold), Margin = new Padding(0, Px(5), 0, 0), Anchor = AnchorStyles.Left
        };
        header.Controls.Add(disc, 0, 0);
        header.Controls.Add(titleLabel, 1, 0);
        AddRow(table, header);

        var instructions = new Label
        {
            AutoSize = true,
            MaximumSize = new Size(inner, 0),
            ForeColor = UiTheme.Muted,
            BackColor = Color.Transparent,
            Margin = new Padding(0, Px(12), 0, 0),
            Text = L("在设备的无线调试页面查看 IP 地址和连接端口，分别填写。不要填写配对端口。", "On the device's Wireless debugging screen, enter the IP address and connection port in separate fields. Do not use the pairing port.")
        };
        instructions.Font = UiFont.ForText(instructions.Text, 9.5f, UiWeight.Regular);
        AddRow(table, instructions, DockStyle.Fill);

        // Fields.
        _ip.Font = _port.Font = UiFont.Mono(9.75f, UiWeight.Regular);
        _ip.PlaceholderText = "192.168.1.100";
        _port.PlaceholderText = "37001";
        _port.MaxLength = 5;
        _ip.TextChanged += (_, _) => ClearError();
        _port.TextChanged += (_, _) => ClearError();
        string ipLabel = L("IP 地址", "IP address");
        string portLabel = L("端口", "Port");
        var fields = new TableLayoutPanel
        {
            ColumnCount = 2, RowCount = 2, AutoSize = true, AutoSizeMode = AutoSizeMode.GrowAndShrink,
            Margin = new Padding(0, Px(14), 0, 0), BackColor = BackColor, Dock = DockStyle.Fill
        };
        fields.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, Px(256)));
        fields.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        fields.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        fields.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        fields.Controls.Add(FieldLabel(ipLabel), 0, 0);
        fields.Controls.Add(FieldLabel(portLabel), 1, 0);
        _ipField.Anchor = AnchorStyles.Left | AnchorStyles.Right;
        _portField.Anchor = AnchorStyles.Left;
        _portField.Width = Px(140);
        fields.Controls.Add(_ipField, 0, 1);
        fields.Controls.Add(_portField, 1, 1);
        AddRow(table, fields, DockStyle.Fill);

        _error.Font = UiFont.ForText("!", 9.25f, UiWeight.Medium);
        _error.ForeColor = UiTheme.Danger;
        AddRow(table, _error, DockStyle.Fill);

        // Footer buttons.
        var buttons = new FlowLayoutPanel
        {
            FlowDirection = FlowDirection.RightToLeft, WrapContents = false, AutoSize = true,
            AutoSizeMode = AutoSizeMode.GrowAndShrink, BackColor = BackColor, Margin = new Padding(0, Px(18), 0, 0),
            Dock = DockStyle.Fill
        };
        var ok = new FluentButton
        {
            Text = L("连接", "Connect"), AutoSize = true, Variant = ButtonVariant.Primary, FontSize = 9.75f,
            Icon = UiIcon.Link, MinimumSize = new Size(Px(104), Px(40)), Margin = new Padding(Px(8), 0, 0, 0)
        };
        var cancel = new FluentButton
        {
            Text = L("取消", "Cancel"), AutoSize = true, Variant = ButtonVariant.Secondary, FontSize = 9.5f,
            MinimumSize = new Size(Px(84), Px(40)), Margin = new Padding(0), DialogResult = DialogResult.Cancel
        };
        cancel.Click += (_, _) => { DialogResult = DialogResult.Cancel; Close(); };
        ok.Click += (_, _) =>
        {
            if (!IPAddress.TryParse(_ip.Text.Trim(), out var address) ||
                !int.TryParse(_port.Text.Trim(), out int port) || port is < 1 or > 65535)
            {
                ShowError(L("请检查 IP 地址和端口（1–65535）。", "Enter a valid IP address and port (1–65535)."));
                return;
            }
            Endpoint = new IPEndPoint(address, port).ToString();
            DialogResult = DialogResult.OK;
        };
        buttons.Controls.Add(ok);
        buttons.Controls.Add(cancel);
        AddRow(table, buttons, DockStyle.Fill);
        AcceptButton = ok;
        CancelButton = cancel;

        Controls.Add(table);
        int height = pad * 2 + table.PreferredSize.Height;
        ClientSize = new Size(width, height);
        table.PerformLayout();
        height = pad * 2 + table.PreferredSize.Height;
        if (height != ClientSize.Height) ClientSize = new Size(width, height);

        KeyPreview = true;
        KeyDown += (_, e) =>
        {
            if (e.KeyCode == Keys.Escape) { DialogResult = DialogResult.Cancel; Close(); }
        };
        void Drag(object? sender, MouseEventArgs e)
        {
            if (e.Button != MouseButtons.Left) return;
            ReleaseCapture();
            SendMessage(Handle, 0xA1, (IntPtr)2, IntPtr.Zero);
        }
        MouseDown += Drag;
        table.MouseDown += Drag;
        header.MouseDown += Drag;
        titleLabel.MouseDown += Drag;
        Shown += (_, _) => _ip.Focus();
    }

    private static Label FieldLabel(string text) => new()
    {
        Text = text, AutoSize = true, ForeColor = UiTheme.Muted, BackColor = Color.Transparent,
        Font = UiFont.ForText(text, 9f, UiWeight.Medium), Margin = new Padding(0, 0, 0, 4)
    };

    private static void AddRow(TableLayoutPanel table, Control control, DockStyle dock = DockStyle.None)
    {
        int row = table.RowCount++;
        table.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        control.Margin = control.Margin;
        if (dock != DockStyle.None) control.Dock = dock;
        table.Controls.Add(control, 0, row);
    }

    private void ClearError()
    {
        if (!_error.Visible) return;
        _error.Visible = false;
    }

    private void ShowError(string message)
    {
        _error.Text = message;
        _error.Visible = true;
        PerformLayout();
    }

    protected override void OnResize(EventArgs e)
    {
        base.OnResize(e);
        var old = Region;
        if (Width > 0 && Height > 0)
            Region = new Region(UiTheme.RoundedPath(new RectangleF(0, 0, Width, Height), LogicalToDeviceUnits(18)));
        old?.Dispose();
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        base.OnPaint(e);
        var g = e.Graphics;
        g.SmoothingMode = System.Drawing.Drawing2D.SmoothingMode.AntiAlias;
        var rect = new RectangleF(0.5f, 0.5f, Width - 1.5f, Height - 1.5f);
        using var path = UiTheme.RoundedPath(rect, LogicalToDeviceUnits(18));
        using var edge = new Pen(UiTheme.HairlineStrongOpaque, Math.Max(1f, DeviceDpi / 96f));
        g.DrawPath(edge, path);
    }
}
