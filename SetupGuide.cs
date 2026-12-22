using System.Drawing.Drawing2D;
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
        L("设置 → 关于平板电脑（About tablet），找到蓝框标出的「版本号（Version number / Build number）」这一行。", "Open Settings → About tablet and find the blue-framed Version number or Build number row."),
        L("设置 → 系统 → 开发者选项（Developer options），找到蓝框标出的「Wireless debugging（无线调试）」开关。", "Open Settings → System → Developer options and find the blue-framed Wireless debugging switch.")
    ];
    private readonly string[] _tapHints =
    [
        L("连续点按蓝框中的「版本号」7 次。", "Tap the blue-framed Version number row 7 times."),
        L("若无线调试已关闭，点按蓝框中的开关 1 次将其开启；已开启时请勿点按。", "If Wireless debugging is off, tap the blue-framed switch once to turn it on. Leave it alone if it is already on.")
    ];
    private readonly string[] _imageFiles = ["about-version.png", "wireless-debugging.png"];
    private readonly List<Image> _images = [];
    private readonly MonoLabel _eyebrow = new() { Text = "SETUP GUIDE", SizePt = 7.75f, Weight = UiWeight.SemiBold, Tracking = 0.9f, ForeColor = UiTheme.Accent, Margin = new Padding(0, 0, 0, 4), BackColor = Color.Transparent };
    private readonly Label _stepTitle = new() { AutoSize = true, ForeColor = UiTheme.Text, Margin = new Padding(0, 0, 0, 8), BackColor = Color.Transparent };
    private readonly Label _instructionsLabel = new() { AutoSize = true, MaximumSize = new Size(830, 0), Dock = DockStyle.Fill, TextAlign = ContentAlignment.TopLeft, ForeColor = UiTheme.Muted, Margin = new Padding(0, 0, 0, 8), BackColor = Color.Transparent };
    private readonly Label _tapHint = new() { AutoSize = true, MaximumSize = new Size(830, 0), ForeColor = UiTheme.Warning, BackColor = UiTheme.WarningWash, Padding = new Padding(12, 8, 12, 8), Margin = new Padding(0, 2, 0, 8) };
    private readonly SurfacePanel _pictureFrame = new() { Dock = DockStyle.Fill, Alternate = true, CornerRadius = 12, Padding = new Padding(10), Margin = new Padding(0, 4, 0, 12) };
    private readonly PictureBox _picture = new() { Dock = DockStyle.Fill, SizeMode = PictureBoxSizeMode.Zoom, BackColor = UiTheme.Canvas, Margin = new Padding(0) };
    private readonly FluentButton _previous = new() { AutoSize = true, Text = L("上一步", "Previous") };
    private readonly FluentButton _next = new() { AutoSize = true, Text = L("下一步", "Next"), TrailingIcon = UiIcon.ArrowRight };
    private readonly FluentButton _done = new() { AutoSize = true, Text = L("已完成", "Done"), Icon = UiIcon.Check, DialogResult = DialogResult.OK };
    private int _current;

    public SetupGuide()
    {
        Text = L("开启无线调试", "Wireless debugging");
        DoubleBuffered = true;
        AutoScaleDimensions = new SizeF(96, 96);
        AutoScaleMode = AutoScaleMode.Dpi;
        StartPosition = FormStartPosition.CenterParent;
        ClientSize = new Size(940, 720);
        MinimumSize = new Size(760, 600);
        BackColor = UiTheme.Canvas;
        ForeColor = UiTheme.Text;
        Font = UiFont.ForText(Text, 9.75f, UiWeight.Regular);
        UiTheme.ApplyDarkTitleBar(this);

        for (int i = 0; i < _imageFiles.Length; i++)
        {
            using var stream = Assembly.GetExecutingAssembly().GetManifestResourceStream("LinkHubUpdater.Assets.Setup." + _imageFiles[i])
                ?? throw new InvalidOperationException(L("缺少设备设置截图。", "Setup screenshot missing."));
            using var bitmap = Image.FromStream(stream);
            _images.Add(CreateAnnotatedImage(bitmap, i));
        }

        Padding = new Padding(14);
        var card = new SurfacePanel { Dock = DockStyle.Fill, Margin = new Padding(16), Padding = new Padding(22), CornerRadius = 16 };
        var layout = new BufferedTable { Dock = DockStyle.Fill, Padding = new Padding(2), ColumnCount = 1, RowCount = 6, BackColor = UiTheme.Surface };
        layout.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        layout.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        layout.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        layout.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        layout.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        layout.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        _pictureFrame.Controls.Add(_picture);
        layout.Controls.Add(_eyebrow, 0, 0);
        layout.Controls.Add(_stepTitle, 0, 1);
        layout.Controls.Add(_instructionsLabel, 0, 2);
        layout.Controls.Add(_tapHint, 0, 3);
        layout.Controls.Add(_pictureFrame, 0, 4);

        var buttons = new BufferedFlow { Dock = DockStyle.Fill, AutoSize = true, FlowDirection = FlowDirection.RightToLeft, BackColor = UiTheme.Surface, Margin = new Padding(0) };
        buttons.Controls.AddRange([_done, _next, _previous]);
        _next.TrailingIcon = UiIcon.ArrowRight;
        _done.Icon = UiIcon.Check;
        _previous.Icon = UiIcon.None;
        UiTheme.StylePrimary(_done);
        UiTheme.StylePrimary(_next);
        UiTheme.StyleSecondary(_previous);
        _next.Margin = new Padding(0, 2, 8, 2);
        _previous.Margin = new Padding(0, 2, 8, 2);
        buttons.Controls.SetChildIndex(_done, 0);
        layout.Controls.Add(buttons, 0, 5);
        card.Controls.Add(layout);
        Controls.Add(card);
        layout.Resize += (_, _) =>
        {
            var wrap = new Size(Math.Max(1, layout.ClientSize.Width - layout.Padding.Horizontal), 0);
            _instructionsLabel.MaximumSize = _tapHint.MaximumSize = _stepTitle.MaximumSize = wrap;
        };
        AutoScroll = true;
        Load += (_, _) =>
        {
            AutoScrollMinSize = LogicalToDeviceUnits(new Size(740, 550));
            var area = Screen.FromControl(this).WorkingArea;
            MinimumSize = new Size(Math.Min(area.Width, MinimumSize.Width), Math.Min(area.Height, MinimumSize.Height));
            Size = new Size(Math.Min(Width, area.Width), Math.Min(Height, area.Height));
        };

        _previous.Click += (_, _) => ShowStep(_current - 1);
        _next.Click += (_, _) => ShowStep(_current + 1);
        AcceptButton = _next;
        CancelButton = _done;
        ShowStep(0);
    }

    private void ShowStep(int index)
    {
        if (index < 0 || index >= _titles.Length) return;
        using var batch = new LayoutBatch(_stepTitle.Parent!);
        _current = index;
        _stepTitle.Text = _titles[index];
        _stepTitle.Font = UiFont.ForText(_stepTitle.Text, 14f, UiWeight.Bold);
        _instructionsLabel.Text = _instructions[index] + Environment.NewLine +
            L("截图中的菜单文字为英文。不同设备或系统语言的菜单名称可能略有不同。", "Menu labels in the screenshots are in English. Names may vary slightly by device or system language.");
        _instructionsLabel.Font = UiFont.ForText(_instructionsLabel.Text, 9.75f, UiWeight.Regular);
        _tapHint.Text = _tapHints[index];
        _tapHint.Font = UiFont.ForText(_tapHint.Text, 9.5f, UiWeight.SemiBold);
        _picture.Image = _images[index];
        _previous.Enabled = index > 0;
        _next.Enabled = index < _titles.Length - 1;
        _next.Visible = index < _titles.Length - 1;
        _done.Visible = index == _titles.Length - 1;
        AcceptButton = index == _titles.Length - 1 ? _done : _next;
    }

    private static Image CreateAnnotatedImage(Image source, int step)
    {
        var image = new Bitmap(source.Width, source.Height);
        using var graphics = Graphics.FromImage(image);
        graphics.SmoothingMode = SmoothingMode.AntiAlias;
        graphics.InterpolationMode = InterpolationMode.HighQualityBicubic;
        graphics.DrawImage(source, new Rectangle(0, 0, source.Width, source.Height));

        float scaleX = source.Width / 1280f;
        float scaleY = source.Height / 800f;
        Rectangle target = step == 0
            ? new Rectangle((int)(10 * scaleX), (int)(670 * scaleY), (int)(472 * scaleX), (int)(84 * scaleY))
            : new Rectangle((int)(1193 * scaleX), (int)(411 * scaleY), (int)(76 * scaleX), (int)(60 * scaleY));
        using var path = UiTheme.RoundedPath(target, (int)(12 * Math.Min(scaleX, scaleY)));
        using var glow = new Pen(Color.FromArgb(120, UiTheme.GuideHighlight), 22 * Math.Min(scaleX, scaleY)) { LineJoin = LineJoin.Round };
        using var halo = new Pen(Color.White, 15 * Math.Min(scaleX, scaleY)) { LineJoin = LineJoin.Round };
        using var outline = new Pen(UiTheme.GuideHighlight, 7 * Math.Min(scaleX, scaleY)) { LineJoin = LineJoin.Round };
        graphics.DrawPath(glow, path);
        graphics.DrawPath(halo, path);
        graphics.DrawPath(outline, path);
        return image;
    }

    protected override void Dispose(bool disposing)
    {
        base.Dispose(disposing);
        if (disposing)
            foreach (var image in _images) image.Dispose();
    }
}
