using System.Reflection;

namespace LinkHubUpdater;

internal sealed class SetupGuide : Form
{
    private readonly string[] _titles =
    [
        L("1. 开启开发者选项", "1. Enable developer options"),
        L("2. 开启无线调试", "2. Enable wireless debugging")
    ];
    private readonly string[] _instructions =
    [
        L("设置 → 关于平板电脑（About tablet）。向下找到「版本号（Version number / Build number）」，连续点按 7 次。", "Open Settings → About tablet. Tap Version number or Build number seven times."),
        L("设置 → 系统 → 开发者选项（Developer options）。找到「无线调试（Wireless debugging）」并开启。", "Open Settings → System → Developer options and turn on Wireless debugging.")
    ];
    private readonly string[] _imageFiles = ["about-version.png", "wireless-debugging.png"];
    private readonly List<Image> _images = [];
    private readonly Label _stepTitle = new() { AutoSize = true, Font = new Font("Segoe UI", 17, FontStyle.Bold), ForeColor = UiTheme.Text, Margin = new Padding(0, 0, 0, 8) };
    private readonly Label _instructionsLabel = new() { Dock = DockStyle.Fill, TextAlign = ContentAlignment.TopLeft, ForeColor = UiTheme.Muted, Margin = new Padding(0, 0, 0, 10) };
    private readonly PictureBox _picture = new() { Dock = DockStyle.Fill, SizeMode = PictureBoxSizeMode.Zoom, BackColor = Color.FromArgb(249, 250, 252), BorderStyle = BorderStyle.FixedSingle, Margin = new Padding(0, 6, 0, 12) };
    private readonly FluentButton _previous = new() { AutoSize = true, Text = L("上一步", "Previous") };
    private readonly FluentButton _next = new() { AutoSize = true, Text = L("下一步", "Next") };
    private readonly FluentButton _done = new() { AutoSize = true, Text = L("已完成", "Done"), DialogResult = DialogResult.OK };
    private int _current;

    public SetupGuide()
    {
        Text = L("开启无线调试", "Wireless debugging");
        StartPosition = FormStartPosition.CenterParent;
        ClientSize = new Size(920, 670);
        MinimumSize = new Size(740, 560);
        BackColor = UiTheme.Canvas;
        ForeColor = UiTheme.Text;
        Font = UiTheme.CreateBodyFont(10f);

        for (int i = 0; i < _imageFiles.Length; i++)
        {
            using var stream = Assembly.GetExecutingAssembly().GetManifestResourceStream("LinkHubUpdater.Assets.Setup." + _imageFiles[i])
                ?? throw new InvalidOperationException(L("缺少设备设置截图。", "Setup screenshot missing."));
            using var bitmap = Image.FromStream(stream);
            _images.Add(new Bitmap(bitmap));
        }

        var card = new SurfacePanel { Dock = DockStyle.Fill, Margin = new Padding(16), Padding = new Padding(22) };
        var layout = new TableLayoutPanel { Dock = DockStyle.Fill, Padding = new Padding(2), ColumnCount = 1, RowCount = 4, BackColor = Color.Transparent };
        layout.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        layout.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        layout.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        layout.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        layout.Controls.Add(_stepTitle, 0, 0);
        layout.Controls.Add(_instructionsLabel, 0, 1);
        layout.Controls.Add(_picture, 0, 2);

        var buttons = new FlowLayoutPanel { Dock = DockStyle.Fill, AutoSize = true, FlowDirection = FlowDirection.RightToLeft, BackColor = Color.Transparent };
        buttons.Controls.AddRange([_done, _next, _previous]);
        UiTheme.StylePrimary(_done);
        UiTheme.StylePrimary(_next);
        UiTheme.StyleSecondary(_previous);
        buttons.Controls.SetChildIndex(_done, 0);
        layout.Controls.Add(buttons, 0, 3);
        card.Controls.Add(layout);
        Controls.Add(card);

        _previous.Click += (_, _) => ShowStep(_current - 1);
        _next.Click += (_, _) => ShowStep(_current + 1);
        AcceptButton = _next;
        CancelButton = _done;
        ShowStep(0);
    }

    private void ShowStep(int index)
    {
        if (index < 0 || index >= _titles.Length) return;
        _current = index;
        _stepTitle.Text = _titles[index];
        _instructionsLabel.Text = _instructions[index] + Environment.NewLine + Environment.NewLine +
            L("截图中的菜单文字为英文。不同设备或系统语言的菜单名称可能略有不同。", "Menu labels in the screenshots are in English. Names may vary slightly by device or system language.");
        _picture.Image = _images[index];
        _previous.Enabled = index > 0;
        _next.Enabled = index < _titles.Length - 1;
        _next.Visible = index < _titles.Length - 1;
        _done.Visible = index == _titles.Length - 1;
    }

    protected override void Dispose(bool disposing)
    {
        base.Dispose(disposing);
        if (disposing)
            foreach (var image in _images) image.Dispose();
    }
}
