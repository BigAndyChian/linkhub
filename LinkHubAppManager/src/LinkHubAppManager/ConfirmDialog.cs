namespace LinkHubAppManager;

// App-owned buttons follow the selected language even if the Windows UI differs.
internal sealed class ConfirmDialog : Form
{
    private ConfirmDialog(string title, string message)
    {
        Text = title; Icon = AppBranding.CreateIcon(); Font = new("Microsoft YaHei UI", 9F);
        ClientSize = new(700, 350); FormBorderStyle = FormBorderStyle.FixedDialog;
        StartPosition = FormStartPosition.CenterParent; MinimizeBox = false; MaximizeBox = false;
        var layout = new TableLayoutPanel { Dock = DockStyle.Fill, RowCount = 2, ColumnCount = 1, Padding = new(20) };
        layout.RowStyles.Add(new(SizeType.Percent, 100)); layout.RowStyles.Add(new(SizeType.Absolute, 46));
        layout.Controls.Add(new Label { Text = message, Dock = DockStyle.Fill, UseMnemonic = false }, 0, 0);
        var buttons = new FlowLayoutPanel { Dock = DockStyle.Fill, FlowDirection = FlowDirection.RightToLeft };
        var no = new Button { Text = L10n.T("否"), DialogResult = DialogResult.No, Width = 100, Height = 30, TabIndex = 0 };
        var yes = new Button { Text = L10n.T("是"), DialogResult = DialogResult.Yes, Width = 100, Height = 30, TabIndex = 1 };
        buttons.Controls.Add(no); buttons.Controls.Add(yes); layout.Controls.Add(buttons, 0, 1); Controls.Add(layout);
        AcceptButton = no; CancelButton = no;
    }
    public static DialogResult Ask(IWin32Window owner, string title, string message)
    {
        using var dialog = new ConfirmDialog(title, message);
        return dialog.ShowDialog(owner);
    }
}
