using System.Net;

namespace LinkHubUpdater;

internal sealed class ConnectionDialog : Form
{
    private readonly TextBox _ip = new() { Width = 220, PlaceholderText = "192.168.1.100", BorderStyle = BorderStyle.FixedSingle };
    private readonly TextBox _port = new() { Width = 92, PlaceholderText = "37001", MaxLength = 5, BorderStyle = BorderStyle.FixedSingle };
    public string Endpoint { get; private set; } = "";

    public ConnectionDialog()
    {
        Text = L("手动连接", "Manual connection");
        DoubleBuffered = true;
        AutoScaleDimensions = new SizeF(96, 96);
        AutoScaleMode = AutoScaleMode.Dpi;
        StartPosition = FormStartPosition.CenterParent;
        FormBorderStyle = FormBorderStyle.FixedDialog;
        MinimizeBox = MaximizeBox = false;
        BackColor = UiTheme.Canvas;
        ForeColor = UiTheme.Text;
        Font = UiFont.ForText(Text, 10f, UiWeight.Regular);
        Padding = new Padding(14);
        AutoSize = true;
        AutoSizeMode = AutoSizeMode.GrowAndShrink;

        var card = new SurfacePanel { AutoSize = true, AutoSizeMode = AutoSizeMode.GrowAndShrink, Margin = new Padding(16), Padding = new Padding(22) };
        var panel = new BufferedFlow
        {
            AutoSize = true,
            FlowDirection = FlowDirection.TopDown,
            WrapContents = false,
            BackColor = UiTheme.Surface,
            Margin = new Padding(0)
        };
        var instructions = new Label
        {
            AutoSize = true,
            MaximumSize = new Size(450, 0),
            ForeColor = UiTheme.Muted,
            BackColor = Color.Transparent,
            Margin = new Padding(0, 0, 0, 6),
            Text = L("在设备的无线调试页面查看 IP 地址和连接端口，分别填写。不要填写配对端口。", "On the device's Wireless debugging screen, enter the IP address and connection port in separate fields. Do not use the pairing port.")
        };
        instructions.Font = UiFont.ForText(instructions.Text, 10f, UiWeight.Regular);
        panel.Controls.Add(instructions);

        _ip.Font = _port.Font = UiFont.Latin(10f, UiWeight.Regular);
        _ip.ForeColor = _port.ForeColor = UiTheme.Text;
        _ip.BackColor = _port.BackColor = UiTheme.Surface;
        _ip.Margin = _port.Margin = new Padding(0, 2, 0, 2);
        var fields = new BufferedFlow { AutoSize = true, WrapContents = false, Margin = new Padding(0, 8, 0, 12), BackColor = UiTheme.Surface };
        string ipLabel = L("IP 地址", "IP address");
        string portLabel = L("端口", "Port");
        fields.Controls.Add(new Label { Text = ipLabel, AutoSize = true, Anchor = AnchorStyles.Left, ForeColor = UiTheme.Muted, BackColor = Color.Transparent, Font = UiFont.ForText(ipLabel, 10f, UiWeight.Regular), Margin = new Padding(0, 8, 8, 0) });
        fields.Controls.Add(_ip);
        fields.Controls.Add(new Label { Text = portLabel, AutoSize = true, Anchor = AnchorStyles.Left, ForeColor = UiTheme.Muted, BackColor = Color.Transparent, Font = UiFont.ForText(portLabel, 10f, UiWeight.Regular), Margin = new Padding(16, 8, 8, 0) });
        fields.Controls.Add(_port);
        panel.Controls.Add(fields);

        var ok = new FluentButton { Text = L("连接", "Connect"), AutoSize = true };
        ok.Glyph = "\uE73E";
        UiTheme.StylePrimary(ok);
        ok.Click += (_, _) =>
        {
            if (!IPAddress.TryParse(_ip.Text.Trim(), out var address) ||
                !int.TryParse(_port.Text.Trim(), out int port) || port is < 1 or > 65535)
            {
                MessageBox.Show(this, L("请检查 IP 地址和端口（1–65535）。", "Enter a valid IP address and port (1–65535)."));
                return;
            }

            Endpoint = new IPEndPoint(address, port).ToString();
            DialogResult = DialogResult.OK;
        };
        panel.Controls.Add(ok);
        AcceptButton = ok;
        panel.Location = new Point(card.Padding.Left, card.Padding.Top);
        card.Location = new Point(Padding.Left, Padding.Top);
        card.Controls.Add(panel);
        Controls.Add(card);
    }
}
