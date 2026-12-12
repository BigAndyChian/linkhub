using System.Reflection;

namespace LinkHubUpdater;

internal sealed class SetupGuide : Form
{
    private readonly List<Image> _images = [];

    public SetupGuide()
    {
        Text = L("开启无线调试", "Wireless debugging");
        StartPosition = FormStartPosition.CenterParent;
        ClientSize = new Size(825, 590);
        MinimumSize = new Size(565, 435);
        Font = new Font("Microsoft YaHei UI", 10);
        var layout = new TableLayoutPanel { Dock = DockStyle.Fill, Padding = new Padding(12), ColumnCount = 1, RowCount = 2 };
        layout.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        layout.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        var tabs = new TabControl { Dock = DockStyle.Fill };
        tabs.TabPages.Add(CreateStep(L("1. 开启开发者选项", "1. Enable developer options"),
            L("设置 → 关于平板电脑（About tablet）。向下找到「版本号（Version number / Build number）」，连续点按 7 次。", "Open Settings → About tablet. Tap Version number or Build number seven times."),
            "about-version.png"));
        tabs.TabPages.Add(CreateStep(L("2. 开启无线调试", "2. Enable wireless debugging"),
            L("设置 → 系统 → 开发者选项（Developer options）。找到「无线调试（Wireless debugging）」并开启。", "Open Settings → System → Developer options and turn on Wireless debugging."),
            "wireless-debugging.png"));
        layout.Controls.Add(tabs, 0, 0);
        var done = new Button { Text = L("关闭说明", "Close"), AutoSize = true, Anchor = AnchorStyles.Right, DialogResult = DialogResult.OK };
        layout.Controls.Add(done, 0, 1);
        CancelButton = done;
        Controls.Add(layout);
    }

    private TabPage CreateStep(string title, string instructions, string imageFile)
    {
        var page = new TabPage(title) { BackColor = Color.White, Padding = new Padding(12) };
        var content = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 1, RowCount = 2 };
        content.RowStyles.Add(new RowStyle(SizeType.Absolute, 64));
        content.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        content.Controls.Add(new Label
        {
            Text = instructions, Dock = DockStyle.Fill, TextAlign = ContentAlignment.MiddleLeft
        }, 0, 0);
        using var stream = Assembly.GetExecutingAssembly().GetManifestResourceStream("LinkHubUpdater.Assets.Setup." + imageFile)
            ?? throw new InvalidOperationException(L("缺少设备设置截图。", "Setup screenshot missing."));
        using var bitmap = Image.FromStream(stream);
        var image = new Bitmap(bitmap);
        _images.Add(image);
        content.Controls.Add(new PictureBox { Dock = DockStyle.Fill, SizeMode = PictureBoxSizeMode.Zoom, Image = image }, 0, 1);
        page.Controls.Add(content);
        return page;
    }

    protected override void Dispose(bool disposing)
    {
        base.Dispose(disposing);
        if (disposing)
            foreach (var image in _images) image.Dispose();
    }
}
