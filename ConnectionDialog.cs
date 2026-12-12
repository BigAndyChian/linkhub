using System.Net;

namespace LinkHubUpdater;

internal sealed class ConnectionDialog : Form
{
    private readonly TextBox _address = new() { Width = 390, PlaceholderText = "192.168.1.100:37001" };
    private readonly TextBox _code = new() { Width = 180, MaxLength = 6, UseSystemPasswordChar = true };
    public string Endpoint { get; private set; } = "";
    public string Code => _code.Text;

    public ConnectionDialog()
    {
        Text = "无线配对";
        StartPosition = FormStartPosition.CenterParent;
        FormBorderStyle = FormBorderStyle.FixedDialog;
        MinimizeBox = MaximizeBox = false;
        AutoSize = true;
        AutoSizeMode = AutoSizeMode.GrowAndShrink;
        var panel = new FlowLayoutPanel { AutoSize = true, FlowDirection = FlowDirection.TopDown,
            WrapContents = false, Padding = new Padding(14) };
        panel.Controls.Add(new Label { AutoSize = true, MaximumSize = new Size(390, 0),
            Text = "在无线调试中选择「使用配对码配对设备」，填写弹窗中的 IP:配对端口和六位配对码。" });
        panel.Controls.Add(_address);
        _code.PlaceholderText = "六位配对码";
        panel.Controls.Add(_code);
        var ok = new Button { Text = "配对", AutoSize = true };
        ok.Click += (_, _) =>
        {
            if (!IPEndPoint.TryParse(_address.Text.Trim(), out var ep) || ep.Port == 0 ||
                !System.Text.RegularExpressions.Regex.IsMatch(Code, "^[0-9]{6}$"))
            {
                MessageBox.Show(this, "请检查 IP 地址、端口及配对码。");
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
