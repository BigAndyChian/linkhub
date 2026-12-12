using System.Net;

namespace LinkHubUpdater;

internal sealed class ConnectionDialog : Form
{
    private readonly TextBox _address = new() { Width = 390, PlaceholderText = "192.168.1.100:37001" };
    private readonly TextBox _code = new() { Width = 180, MaxLength = 6, UseSystemPasswordChar = true };
    public string Endpoint { get; private set; } = "";
    public string Code => _code.Text;

    public ConnectionDialog(bool pair = true)
    {
        Text = pair ? L("无线配对", "Pair") : L("手动连接", "Connect");
        StartPosition = FormStartPosition.CenterParent;
        FormBorderStyle = FormBorderStyle.FixedDialog;
        MinimizeBox = MaximizeBox = false;
        AutoSize = true;
        AutoSizeMode = AutoSizeMode.GrowAndShrink;
        var panel = new FlowLayoutPanel { AutoSize = true, FlowDirection = FlowDirection.TopDown,
            WrapContents = false, Padding = new Padding(14) };
        panel.Controls.Add(new Label { AutoSize = true, MaximumSize = new Size(390, 0),
            Text = pair ? L("在无线调试中选择「使用配对码配对设备」，填写弹窗中的 IP:配对端口和六位配对码。", "Under Wireless debugging, choose Pair device with pairing code. Enter the IP:pairing port and six-digit code from the popup.") : L("输入无线调试首页的 IP:连接端口，不能使用配对端口。已使用传统 TCP 调试的设备可填 5555 端口。", "Enter the IP:connection port on the Wireless debugging screen. The pairing port is separate. For legacy TCP debugging, use port 5555.") });
        panel.Controls.Add(_address);
        _code.PlaceholderText = L("六位配对码", "Six-digit code");
        if (pair) panel.Controls.Add(_code);
        var ok = new Button { Text = pair ? L("配对", "Pair") : L("连接", "Connect"), AutoSize = true };
        ok.Click += (_, _) =>
        {
            if (!IPEndPoint.TryParse(_address.Text.Trim(), out var ep) || ep.Port == 0 ||
                pair && !System.Text.RegularExpressions.Regex.IsMatch(Code, "^[0-9]{6}$"))
            {
                MessageBox.Show(this, pair ? L("请检查 IP 地址、端口及配对码。", "Check the IP address, port and pairing code.") : L("请检查 IP 地址和端口。", "Check the IP address and port."));
                return;
            }
            Endpoint = ep.ToString();
            DialogResult = DialogResult.OK;
        };
        panel.Controls.Add(ok);
        AcceptButton = ok;
        Controls.Add(panel);
    }
}
