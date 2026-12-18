using System.ComponentModel;
using System.Drawing.Drawing2D;

namespace LinkHubUpdater;

internal sealed record ThemePalette(
    Color Canvas,
    Color Surface,
    Color SurfaceAlt,
    Color Border,
    Color BorderStrong,
    Color Text,
    Color Muted,
    Color Accent,
    Color AccentHover,
    Color AccentSoft,
    Color AccentFill,
    Color AccentFillHover,
    Color OnAccent,
    Color Success,
    Color SuccessSoft,
    Color Warning,
    Color WarningSoft,
    Color Danger,
    Color DangerSoft,
    Color DisabledBg,
    Color DisabledInk,
    Color GridHeader,
    Color GridAltRow,
    Color GridSelection,
    Color GridLine,
    Color Track,
    Color OnStatus);

internal static class UiTheme
{
    private static readonly ThemePalette _palette = new(
        Canvas: Color.FromArgb(244, 247, 251),
        Surface: Color.White,
        SurfaceAlt: Color.FromArgb(248, 250, 252),
        Border: Color.FromArgb(226, 232, 240),
        BorderStrong: Color.FromArgb(203, 213, 225),
        Text: Color.FromArgb(31, 41, 55),
        Muted: Color.FromArgb(100, 116, 139),
        Accent: Color.FromArgb(37, 99, 235),
        AccentHover: Color.FromArgb(29, 78, 216),
        AccentSoft: Color.FromArgb(232, 241, 255),
        AccentFill: Color.FromArgb(37, 99, 235),
        AccentFillHover: Color.FromArgb(29, 78, 216),
        OnAccent: Color.White,
        Success: Color.FromArgb(22, 130, 86),
        SuccessSoft: Color.FromArgb(232, 246, 240),
        Warning: Color.FromArgb(180, 120, 15),
        WarningSoft: Color.FromArgb(255, 247, 224),
        Danger: Color.FromArgb(185, 28, 28),
        DangerSoft: Color.FromArgb(254, 242, 242),
        DisabledBg: Color.FromArgb(229, 235, 244),
        DisabledInk: Color.FromArgb(125, 140, 160),
        GridHeader: Color.FromArgb(246, 248, 251),
        GridAltRow: Color.FromArgb(251, 252, 254),
        GridSelection: Color.FromArgb(232, 241, 255),
        GridLine: Color.FromArgb(226, 232, 240),
        Track: Color.FromArgb(232, 237, 244),
        OnStatus: Color.White);

    public static Color Canvas => _palette.Canvas;
    public static Color Surface => _palette.Surface;
    public static Color SurfaceAlt => _palette.SurfaceAlt;
    public static Color Border => _palette.Border;
    public static Color BorderStrong => _palette.BorderStrong;
    public static Color Text => _palette.Text;
    public static Color Muted => _palette.Muted;
    public static Color Accent => _palette.Accent;
    public static Color AccentHover => _palette.AccentHover;
    public static Color AccentSoft => _palette.AccentSoft;
    public static Color AccentFill => _palette.AccentFill;
    public static Color AccentFillHover => _palette.AccentFillHover;
    public static Color OnAccent => _palette.OnAccent;
    public static Color Success => _palette.Success;
    public static Color SuccessSoft => _palette.SuccessSoft;
    public static Color Warning => _palette.Warning;
    public static Color WarningSoft => _palette.WarningSoft;
    public static Color Danger => _palette.Danger;
    public static Color DangerSoft => _palette.DangerSoft;
    public static Color DisabledBg => _palette.DisabledBg;
    public static Color DisabledInk => _palette.DisabledInk;
    public static Color GridHeader => _palette.GridHeader;
    public static Color GridAltRow => _palette.GridAltRow;
    public static Color GridSelection => _palette.GridSelection;
    public static Color GridLine => _palette.GridLine;
    public static Color Track => _palette.Track;
    public static Color OnStatus => _palette.OnStatus;

    public static Font CreateBodyFont(float size = 10f, FontStyle style = FontStyle.Regular)
    {
        UiWeight weight = (style & FontStyle.Bold) != 0 ? UiWeight.SemiBold : UiWeight.Regular;
        return UiFont.Latin(size, weight);
    }

    public static void StylePrimary(Button button)
    {
        if (button is FluentButton fluent) fluent.Variant = ButtonVariant.Primary;
        Configure(button, true);
    }

    public static void StyleSecondary(Button button)
    {
        if (button is FluentButton fluent) fluent.Variant = ButtonVariant.Secondary;
        Configure(button, false);
    }

    public static void StyleGhost(Button button)
    {
        if (button is FluentButton fluent) fluent.Variant = ButtonVariant.Ghost;
        button.FlatStyle = FlatStyle.Flat;
        button.FlatAppearance.BorderSize = 0;
        button.BackColor = Color.Transparent;
        button.ForeColor = Accent;
        button.Font = UiFont.Latin(10f, UiWeight.SemiBold);
        button.Cursor = Cursors.Hand;
        button.Margin = new Padding(5, 3, 5, 3);
        button.MinimumSize = new Size(96, 40);
    }

    private static void Configure(Button button, bool primary)
    {
        button.FlatStyle = FlatStyle.Flat;
        button.FlatAppearance.BorderSize = 0;
        button.BackColor = primary ? AccentFill : Surface;
        button.ForeColor = primary ? OnAccent : Text;
        button.Font = UiFont.Latin(10f, UiWeight.SemiBold);
        button.Cursor = Cursors.Hand;
        button.Margin = new Padding(5, 3, 5, 3);
        button.MinimumSize = new Size(primary ? 118 : 96, 40);
    }

    internal static GraphicsPath RoundedPath(Rectangle bounds, int radius)
    {
        int diameter = Math.Min(radius * 2, Math.Min(bounds.Width, bounds.Height));
        var path = new GraphicsPath();
        if (diameter <= 0)
        {
            path.AddRectangle(bounds);
            return path;
        }

        var arc = new Rectangle(bounds.X, bounds.Y, diameter, diameter);
        path.AddArc(arc, 180, 90);
        arc.X = bounds.Right - diameter;
        path.AddArc(arc, 270, 90);
        arc.Y = bounds.Bottom - diameter;
        path.AddArc(arc, 0, 90);
        arc.X = bounds.X;
        path.AddArc(arc, 90, 90);
        path.CloseFigure();
        return path;
    }
}

internal sealed class BufferedTable : TableLayoutPanel
{
    public BufferedTable()
    {
        DoubleBuffered = true;
        AutoSizeMode = AutoSizeMode.GrowAndShrink;
    }
}

internal sealed class BufferedFlow : FlowLayoutPanel
{
    public BufferedFlow()
    {
        DoubleBuffered = true;
        AutoSizeMode = AutoSizeMode.GrowAndShrink;
    }
}

internal sealed class DeviceGrid : DataGridView
{
    public DeviceGrid() => DoubleBuffered = true;
}

internal enum ButtonVariant
{
    Primary,
    Secondary,
    Ghost
}

internal sealed class FluentButton : Button
{
    private bool _space;
    private readonly Font _symbols = new("Segoe MDL2 Assets", 11f);
    [Browsable(false)]
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    internal ButtonVariant Variant { get; set; } = ButtonVariant.Secondary;
    [Browsable(false)]
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    internal UiWeight Weight { get; set; } = UiWeight.SemiBold;
    [Browsable(false)]
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    internal float FontSize { get; set; } = 10f;
    [Browsable(false)]
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    internal bool Compact { get; set; }
    [DefaultValue("")]
    [Browsable(false)]
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    internal string Glyph { get; set; } = "";

    protected override void Dispose(bool disposing)
    {
        if (disposing) _symbols.Dispose();
        base.Dispose(disposing);
    }

    public FluentButton()
    {
        SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint |
            ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw | ControlStyles.Opaque, true);
        Font = UiFont.Latin(10f, UiWeight.SemiBold);
    }

    public override Size GetPreferredSize(Size proposedSize)
    {
        var textSize = MixedText.Measure(Text, FontSize, Weight);
        int horizontal = LogicalToDeviceUnits(Compact ? (Glyph.Length == 0 ? 26 : 44) : (Glyph.Length == 0 ? 34 : 54));
        int vertical = LogicalToDeviceUnits(Compact ? 10 : 18);
        return new Size(Math.Max(MinimumSize.Width, textSize.Width + horizontal),
            Math.Max(MinimumSize.Height, textSize.Height + vertical));
    }

    protected override void OnMouseEnter(EventArgs e)
    {
        base.OnMouseEnter(e);
        Invalidate();
    }

    protected override void OnMouseLeave(EventArgs e)
    {
        base.OnMouseLeave(e);
        Invalidate();
    }

    protected override void OnEnabledChanged(EventArgs e)
    {
        base.OnEnabledChanged(e);
        Invalidate();
    }

    protected override void OnGotFocus(EventArgs e)
    {
        base.OnGotFocus(e);
        Invalidate();
    }

    protected override void OnLostFocus(EventArgs e)
    {
        base.OnLostFocus(e);
        Invalidate();
    }

    protected override void OnKeyDown(KeyEventArgs e)
    {
        if (e.KeyCode == Keys.Space) { _space = true; Invalidate(); }
        base.OnKeyDown(e);
    }

    protected override void OnKeyUp(KeyEventArgs e)
    {
        if (e.KeyCode == Keys.Space) { _space = false; Invalidate(); }
        base.OnKeyUp(e);
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        var g = e.Graphics;
        g.Clear(Parent?.BackColor ?? UiTheme.Canvas);
        g.SmoothingMode = SmoothingMode.AntiAlias;
        bool hover = Enabled && ClientRectangle.Contains(PointToClient(MousePosition));
        bool down = Enabled && (_space || (hover && Capture && MouseButtons.HasFlag(MouseButtons.Left)));
        Color fill, ink, border, glyphInk;
        switch (Variant)
        {
            case ButtonVariant.Primary:
                fill = !Enabled ? UiTheme.DisabledBg : down ? UiTheme.AccentFillHover : hover ? UiTheme.AccentFillHover : UiTheme.AccentFill;
                ink = !Enabled ? UiTheme.DisabledInk : UiTheme.OnAccent;
                border = fill;
                glyphInk = ink;
                break;
            case ButtonVariant.Ghost:
                fill = !Enabled ? Parent?.BackColor ?? UiTheme.Canvas : down ? UiTheme.AccentSoft : hover ? UiTheme.AccentSoft : Parent?.BackColor ?? UiTheme.Canvas;
                ink = !Enabled ? UiTheme.DisabledInk : hover ? UiTheme.AccentHover : UiTheme.Accent;
                border = fill;
                glyphInk = ink;
                break;
            default:
                fill = !Enabled ? UiTheme.DisabledBg : down ? UiTheme.AccentSoft : hover ? UiTheme.AccentSoft : UiTheme.Surface;
                ink = !Enabled ? UiTheme.DisabledInk : hover ? UiTheme.Accent : UiTheme.Text;
                border = !Enabled ? UiTheme.DisabledBg : hover ? UiTheme.Accent : UiTheme.BorderStrong;
                glyphInk = !Enabled ? UiTheme.DisabledInk : hover ? UiTheme.AccentHover : UiTheme.Accent;
                break;
        }
        int inset = LogicalToDeviceUnits(2);
        var rect = Rectangle.Inflate(ClientRectangle, -inset, -inset);
        rect.Width--; rect.Height--;
        if (rect.Width < 2 || rect.Height < 2) return;
        using var path = UiTheme.RoundedPath(rect, LogicalToDeviceUnits(Compact ? 7 : 9));
        using var brush = new SolidBrush(fill);
        g.FillPath(brush, path);
        if (Variant != ButtonVariant.Ghost || Enabled)
        {
            using var edge = new Pen(border, DeviceDpi / 96f);
            g.DrawPath(edge, path);
        }
        if (Focused && ShowFocusCues)
        {
            using var focus = new Pen(ink, DeviceDpi / 96f) { DashStyle = DashStyle.Dot };
            using var ring = UiTheme.RoundedPath(Rectangle.Inflate(rect, -2 * inset, -2 * inset), LogicalToDeviceUnits(6));
            g.DrawPath(focus, ring);
        }
        if (down) rect.Y++;
        var textSize = MixedText.Measure(Text, FontSize, Weight);
        int iconSpace = Glyph.Length > 0 ? LogicalToDeviceUnits(Compact ? 20 : 24) : 0;
        int totalWidth = textSize.Width + iconSpace;
        int startX = rect.X + Math.Max(0, (rect.Width - totalWidth) / 2);
        if (Glyph.Length > 0)
        {
            var glyphBox = new Rectangle(startX, rect.Y, LogicalToDeviceUnits(Compact ? 20 : 23), rect.Height);
            TextRenderer.DrawText(g, Glyph, _symbols, glyphBox, glyphInk,
                TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPadding);
            startX += LogicalToDeviceUnits(Compact ? 20 : 23);
        }
        var textRect = new Rectangle(startX, rect.Y, Math.Max(1, rect.Right - startX - LogicalToDeviceUnits(4)), rect.Height);
        MixedText.Draw(g, Text, textRect, FontSize, Weight, ink, ContentAlignment.MiddleLeft);
    }
}

internal sealed class FluentCheckBox : CheckBox
{
    [Browsable(false)]
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    internal UiWeight Weight { get; set; } = UiWeight.SemiBold;
    [Browsable(false)]
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    internal float FontSize { get; set; } = 10f;

    public FluentCheckBox()
    {
        SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer |
                 ControlStyles.ResizeRedraw | ControlStyles.SupportsTransparentBackColor, true);
        AutoSize = true;
        BackColor = Color.Transparent;
        Cursor = Cursors.Hand;
    }

    public override Size GetPreferredSize(Size proposedSize)
    {
        var textSize = MixedText.Measure(Text, FontSize, Weight);
        return new Size(LogicalToDeviceUnits(23) + textSize.Width + LogicalToDeviceUnits(4),
            Math.Max(LogicalToDeviceUnits(22), textSize.Height + LogicalToDeviceUnits(4)));
    }

    protected override void OnCheckedChanged(EventArgs e)
    {
        base.OnCheckedChanged(e);
        Invalidate();
    }

    protected override void OnMouseEnter(EventArgs e)
    {
        base.OnMouseEnter(e);
        Invalidate();
    }

    protected override void OnMouseLeave(EventArgs e)
    {
        base.OnMouseLeave(e);
        Invalidate();
    }

    protected override void OnGotFocus(EventArgs e)
    {
        base.OnGotFocus(e);
        Invalidate();
    }

    protected override void OnLostFocus(EventArgs e)
    {
        base.OnLostFocus(e);
        Invalidate();
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        var g = e.Graphics;
        g.Clear(Parent?.BackColor ?? UiTheme.Surface);
        g.SmoothingMode = SmoothingMode.AntiAlias;
        float s = DeviceDpi / 96f;
        int boxSize = LogicalToDeviceUnits(16);
        var box = new Rectangle(LogicalToDeviceUnits(1), Math.Max(0, (Height - boxSize) / 2), boxSize, boxSize);
        bool hover = Enabled && ClientRectangle.Contains(PointToClient(MousePosition));
        Color fill = Checked ? (Enabled ? UiTheme.AccentFill : UiTheme.DisabledInk) : (Enabled ? UiTheme.Surface : UiTheme.SurfaceAlt);
        Color border = Checked ? fill : (hover && Enabled ? UiTheme.Accent : Enabled ? UiTheme.BorderStrong : UiTheme.Border);
        using (var path = UiTheme.RoundedPath(box, LogicalToDeviceUnits(4)))
        using (var brush = new SolidBrush(fill))
        using (var pen = new Pen(border, Math.Max(1f, s * 1.2f)))
        {
            g.FillPath(brush, path);
            g.DrawPath(pen, path);
        }
        if (Checked)
        {
            using var check = new Pen(UiTheme.OnAccent, Math.Max(1.6f, 1.8f * s)) { StartCap = LineCap.Round, EndCap = LineCap.Round };
            g.DrawLines(check,
            [
                new PointF(box.X + 4.1f * s, box.Y + 8.3f * s),
                new PointF(box.X + 7.1f * s, box.Y + 11.2f * s),
                new PointF(box.X + 12.1f * s, box.Y + 5.6f * s)
            ]);
        }
        if (Focused && ShowFocusCues)
        {
            using var focus = new Pen(UiTheme.Accent, s) { DashStyle = DashStyle.Dot };
            g.DrawRectangle(focus, 0, 1, Width - 1, Height - 2);
        }
        var textRect = new Rectangle(LogicalToDeviceUnits(23), 0, Math.Max(1, Width - LogicalToDeviceUnits(23)), Height);
        MixedText.Draw(g, Text, textRect, FontSize, Weight, Enabled ? ForeColor : UiTheme.DisabledInk, ContentAlignment.MiddleLeft);
    }
}

internal sealed class SurfacePanel : Panel
{
    [Browsable(false)]
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public int CornerRadius { get; set; } = 14;

    [Browsable(false)]
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public bool Alternate { get; set; }

    public SurfacePanel()
    {
        DoubleBuffered = true;
        BackColor = UiTheme.Surface;
        BorderStyle = BorderStyle.None;
        Padding = new Padding(20);
        SetStyle(ControlStyles.ResizeRedraw, true);
    }

    protected override void OnPaintBackground(PaintEventArgs e)
    {
        e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
        e.Graphics.Clear(Parent?.BackColor ?? UiTheme.Canvas);
        var bounds = new Rectangle(0, 0, Math.Max(1, Width - 1), Math.Max(1, Height - 1));
        using var path = UiTheme.RoundedPath(bounds, LogicalToDeviceUnits(CornerRadius));
        using var fill = new SolidBrush(Alternate ? UiTheme.SurfaceAlt : UiTheme.Surface);
        using var border = new Pen(UiTheme.Border);
        e.Graphics.FillPath(fill, path);
        e.Graphics.DrawPath(border, path);
    }
}

internal sealed class AccentProgressBar : Control
{
    private readonly System.Windows.Forms.Timer _timer = new() { Interval = 34 };
    private ProgressBarStyle _style = ProgressBarStyle.Continuous;
    private int _value;
    private int _marqueeOffset;

    [Browsable(false)]
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public ProgressBarStyle Style
    {
        get => _style;
        set
        {
            if (_style == value) return;
            _style = value;
            if (value == ProgressBarStyle.Marquee) _timer.Start();
            else _timer.Stop();
            Invalidate();
        }
    }

    [Browsable(false)]
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public int Value
    {
        get => _value;
        set
        {
            int next = Math.Clamp(value, 0, 100);
            if (_value == next) return;
            _value = next;
            Invalidate();
        }
    }

    [Browsable(false)]
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    internal double PreciseValue { get; set; }

    public AccentProgressBar()
    {
        Height = 12;
        MinimumSize = new Size(30, 10);
        SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint |
                 ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw |
                 ControlStyles.SupportsTransparentBackColor, true);
        BackColor = UiTheme.Surface;
        _timer.Tick += (_, _) =>
        {
            _marqueeOffset = (_marqueeOffset + 9) % Math.Max(1, Width + Width / 3);
            Invalidate();
        };
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        base.OnPaint(e);
        e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
        var track = new Rectangle(0, 1, Math.Max(1, Width - 1), Math.Max(2, Height - 2));
        using var trackPath = UiTheme.RoundedPath(track, track.Height / 2);
        using var trackBrush = new SolidBrush(UiTheme.Track);
        e.Graphics.FillPath(trackBrush, trackPath);

        int fillWidth;
        int x = 0;
        if (_style == ProgressBarStyle.Marquee)
        {
            fillWidth = Math.Max(28, Width / 4);
            x = _marqueeOffset - fillWidth;
        }
        else
        {
            double value = PreciseValue > 0 ? Math.Clamp(PreciseValue, 0, 100) : _value;
            fillWidth = (int)Math.Round((Width - 1) * (value / 100d));
        }
        if (fillWidth <= 0) return;

        var fill = new Rectangle(x, 1, fillWidth, Math.Max(2, Height - 2));
        var visible = Rectangle.Intersect(fill, track);
        if (visible.Width <= 0) return;
        using var fillPath = UiTheme.RoundedPath(visible, visible.Height / 2);
        using var fillBrush = new SolidBrush(UiTheme.Accent);
        e.Graphics.FillPath(fillBrush, fillPath);
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing) _timer.Dispose();
        base.Dispose(disposing);
    }
}

internal sealed class WorkflowStepper : Control
{
    private readonly string[] _captions = ["Prepare", "Devices", "Upgrade"];
    private int _currentStep;
    private bool _finished;

    public WorkflowStepper()
    {
        Height = 58;
        MinimumSize = new Size(420, 58);
        BackColor = UiTheme.Canvas;
        SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint |
            ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
    }

    public void SetLabels(string prepare, string devices, string upgrade)
    {
        if (_captions[0] == prepare && _captions[1] == devices && _captions[2] == upgrade) return;
        _captions[0] = prepare;
        _captions[1] = devices;
        _captions[2] = upgrade;
        Invalidate();
    }

    public void SetProgress(int currentStep, bool finished)
    {
        if (_currentStep == currentStep && _finished == finished) return;
        _currentStep = Math.Clamp(currentStep, 0, 2);
        _finished = finished;
        Invalidate();
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        base.OnPaint(e);
        var g = e.Graphics;
        g.SmoothingMode = SmoothingMode.AntiAlias;
        g.Clear(Parent?.BackColor ?? UiTheme.Canvas);
        int gap = LogicalToDeviceUnits(10);
        int segmentWidth = Math.Max(1, (Width - gap * 2) / 3);
        int height = Height - LogicalToDeviceUnits(4);
        int radius = LogicalToDeviceUnits(11);
        for (int i = 0; i < 3; ++i)
        {
            bool complete = _finished || i < _currentStep;
            bool active = !_finished && i == _currentStep;
            var rect = new Rectangle(i * (segmentWidth + gap), LogicalToDeviceUnits(1), segmentWidth, height);
            if (active)
            {
                using var bg = new SolidBrush(UiTheme.AccentSoft);
                using var bgPath = UiTheme.RoundedPath(rect, LogicalToDeviceUnits(12));
                g.FillPath(bg, bgPath);
            }
            else if (complete)
            {
                using var bg = new SolidBrush(UiTheme.SuccessSoft);
                using var bgPath = UiTheme.RoundedPath(rect, LogicalToDeviceUnits(12));
                g.FillPath(bg, bgPath);
            }
            int cx = rect.X + LogicalToDeviceUnits(16) + radius;
            int cy = rect.Y + rect.Height / 2;
            var circle = new Rectangle(cx - radius, cy - radius, radius * 2, radius * 2);
            Color circleFill = complete ? UiTheme.Success : active ? UiTheme.AccentFill : UiTheme.Surface;
            Color circleInk = complete || active ? UiTheme.OnStatus : UiTheme.Muted;
            using (var brush = new SolidBrush(circleFill)) g.FillEllipse(brush, circle);
            if (!complete && !active)
            {
                using var edge = new Pen(UiTheme.BorderStrong, Math.Max(1f, DeviceDpi / 96f));
                g.DrawEllipse(edge, circle);
            }
            if (complete)
            {
                using var pen = new Pen(UiTheme.OnStatus, Math.Max(1.6f, 1.8f * DeviceDpi / 96f))
                { StartCap = LineCap.Round, EndCap = LineCap.Round };
                float s = DeviceDpi / 96f;
                g.DrawLines(pen,
                [
                    new PointF(circle.X + 6.2f * s, circle.Y + 11.4f * s),
                    new PointF(circle.X + 10.2f * s, circle.Y + 15.2f * s),
                    new PointF(circle.X + 16.2f * s, circle.Y + 7.8f * s)
                ]);
            }
            else
            {
                string number = (i + 1).ToString();
                Font numberFont = UiFont.Latin(8.5f, UiWeight.Bold);
                var numberRect = circle;
                TextRenderer.DrawText(g, number, numberFont, numberRect, circleInk,
                    TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPadding);
            }
            var textRect = new Rectangle(cx + radius + LogicalToDeviceUnits(10), rect.Y,
                Math.Max(1, rect.Right - cx - radius - LogicalToDeviceUnits(16)), rect.Height);
            MixedText.Draw(g, _captions[i], textRect, 10f, active ? UiWeight.SemiBold : UiWeight.Medium,
                complete || active ? UiTheme.Text : UiTheme.Muted, ContentAlignment.MiddleLeft);
        }
    }
}

// Suspend nested layout engines from the outside in. Resume children first.
internal sealed class LayoutBatch : IDisposable
{
    private readonly List<Control> _panels = [];

    public LayoutBatch(Control root) => Suspend(root);

    private void Suspend(Control control)
    {
        control.SuspendLayout();
        _panels.Add(control);
        foreach (Control child in control.Controls)
            if (child is Panel) Suspend(child);
    }

    public void Dispose()
    {
        for (int i = _panels.Count - 1; i >= 0; i--) _panels[i].ResumeLayout(true);
    }
}

internal enum StatusKind
{
    Pending,
    Active,
    Success,
    Warning,
    Error
}

internal sealed class StatusIcon : Control
{
    private readonly System.Windows.Forms.Timer _timer = new() { Interval = 70 };
    private float _angle;
    private StatusKind _kind;

    [Browsable(false)]
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public StatusKind Kind
    {
        get => _kind;
        set
        {
            if (_kind == value) return;
            _kind = value;
            if (value == StatusKind.Active) _timer.Start();
            else _timer.Stop();
            Invalidate();
        }
    }

    public StatusIcon()
    {
        SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer |
                 ControlStyles.ResizeRedraw | ControlStyles.SupportsTransparentBackColor, true);
        Size = new Size(24, 24);
        TabStop = false;
        BackColor = Color.Transparent;
        _timer.Tick += (_, _) =>
        {
            _angle = (_angle + 36f) % 360f;
            Invalidate();
        };
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        base.OnPaint(e);
        var g = e.Graphics;
        g.SmoothingMode = SmoothingMode.AntiAlias;
        float side = Math.Min(Width, Height);
        if (side < 8) return;
        float stroke = Math.Max(1.6f, side * 0.11f);
        float d = side - stroke - 2.5f;
        var circle = new RectangleF((Width - d) / 2f, (Height - d) / 2f, d, d);
        switch (_kind)
        {
            case StatusKind.Pending:
                using (var pen = new Pen(UiTheme.Muted, stroke * 0.85f)) g.DrawEllipse(pen, circle);
                break;
            case StatusKind.Active:
                using (var track = new Pen(UiTheme.Border, stroke * 0.9f)) g.DrawEllipse(track, circle);
                using (var pen = new Pen(UiTheme.Accent, stroke * 1.05f) { StartCap = LineCap.Round, EndCap = LineCap.Round })
                    g.DrawArc(pen, circle, _angle, 120f);
                break;
            case StatusKind.Success:
                using (var brush = new SolidBrush(UiTheme.Success)) g.FillEllipse(brush, circle);
                using (var pen = new Pen(UiTheme.OnStatus, stroke * 0.95f) { StartCap = LineCap.Round, EndCap = LineCap.Round })
                    g.DrawLines(pen,
                    [
                        new PointF(circle.X + d * 0.25f, circle.Y + d * 0.52f),
                        new PointF(circle.X + d * 0.42f, circle.Y + d * 0.68f),
                        new PointF(circle.X + d * 0.74f, circle.Y + d * 0.34f)
                    ]);
                break;
            case StatusKind.Warning:
                using (var brush = new SolidBrush(UiTheme.Warning)) g.FillEllipse(brush, circle);
                using (var pen = new Pen(Color.White, stroke * 0.95f) { StartCap = LineCap.Round, EndCap = LineCap.Round })
                {
                    g.DrawLine(pen, circle.X + d * 0.5f, circle.Y + d * 0.25f, circle.X + d * 0.5f, circle.Y + d * 0.55f);
                    float dot = stroke * 1.05f;
                    g.FillEllipse(Brushes.White, circle.X + d * 0.5f - dot / 2f, circle.Y + d * 0.70f, dot, dot);
                }
                break;
            case StatusKind.Error:
                using (var brush = new SolidBrush(UiTheme.Danger)) g.FillEllipse(brush, circle);
                using (var pen = new Pen(UiTheme.OnStatus, stroke * 0.95f) { StartCap = LineCap.Round, EndCap = LineCap.Round })
                {
                    g.DrawLine(pen, circle.X + d * 0.33f, circle.Y + d * 0.33f, circle.X + d * 0.67f, circle.Y + d * 0.67f);
                    g.DrawLine(pen, circle.X + d * 0.67f, circle.Y + d * 0.33f, circle.X + d * 0.33f, circle.Y + d * 0.67f);
                }
                break;
        }
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing) _timer.Dispose();
        base.Dispose(disposing);
    }
}

internal sealed class FluentComboBox : Control
{
    private readonly List<object> _items = new();
    private readonly Font _chevron = new("Segoe MDL2 Assets", 9.5f);
    private int _selectedIndex = -1;

    public event EventHandler? SelectedIndexChanged;
    [Browsable(false)]
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public Func<object, string>? DisplaySelector { get; set; }
    [Browsable(false)]
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public float FontSize { get; set; } = 9.5f;

    public FluentComboBox()
    {
        SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer |
                 ControlStyles.ResizeRedraw | ControlStyles.Selectable | ControlStyles.SupportsTransparentBackColor, true);
        Height = 36;
        TabStop = true;
        Cursor = Cursors.Hand;
        BackColor = Color.Transparent;
    }

    public int Count => _items.Count;

    public object? this[int index] => index >= 0 && index < _items.Count ? _items[index] : null;

    [Browsable(false)]
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public int SelectedIndex
    {
        get => _selectedIndex;
        set
        {
            int next = Math.Max(-1, Math.Min(value, _items.Count - 1));
            if (_selectedIndex == next) return;
            _selectedIndex = next;
            Invalidate();
            SelectedIndexChanged?.Invoke(this, EventArgs.Empty);
        }
    }

    public object? SelectedItem => _selectedIndex >= 0 && _selectedIndex < _items.Count ? _items[_selectedIndex] : null;

    public void Clear()
    {
        _items.Clear();
        _selectedIndex = -1;
        Invalidate();
    }

    public void Add(object item)
    {
        _items.Add(item);
        Invalidate();
    }

    private string Display(object item) => DisplaySelector?.Invoke(item) ?? item?.ToString() ?? "";

    protected override void OnEnabledChanged(EventArgs e)
    {
        base.OnEnabledChanged(e);
        Invalidate();
    }

    protected override void OnGotFocus(EventArgs e)
    {
        base.OnGotFocus(e);
        Invalidate();
    }

    protected override void OnLostFocus(EventArgs e)
    {
        base.OnLostFocus(e);
        Invalidate();
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        var g = e.Graphics;
        g.Clear(Parent?.BackColor ?? UiTheme.Canvas);
        g.SmoothingMode = SmoothingMode.AntiAlias;
        var rect = Rectangle.Inflate(ClientRectangle, -1, -1);
        if (rect.Width < 2 || rect.Height < 2) return;
        using var path = UiTheme.RoundedPath(rect, LogicalToDeviceUnits(8));
        using var fill = new SolidBrush(Enabled ? UiTheme.Surface : UiTheme.DisabledBg);
        using var edge = new Pen(Focused ? UiTheme.Accent : UiTheme.BorderStrong, DeviceDpi / 96f);
        g.FillPath(fill, path);
        g.DrawPath(edge, path);
        string text = SelectedItem is null ? "" : Display(SelectedItem);
        int pad = LogicalToDeviceUnits(11);
        var textRect = new Rectangle(rect.X + pad, rect.Y, Math.Max(1, rect.Width - LogicalToDeviceUnits(34)), rect.Height);
        MixedText.Draw(g, text, textRect, FontSize, UiWeight.Regular, Enabled ? UiTheme.Text : UiTheme.DisabledInk);
        TextRenderer.DrawText(g, "\uE70D", _chevron,
            new Rectangle(rect.Right - LogicalToDeviceUnits(26), rect.Y, LogicalToDeviceUnits(20), rect.Height),
            Enabled ? UiTheme.Muted : UiTheme.DisabledInk,
            TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPadding);
    }

    protected override void OnMouseDown(MouseEventArgs e)
    {
        base.OnMouseDown(e);
        if (!Enabled || e.Button != MouseButtons.Left) return;
        Focus();
        ShowDropDown();
    }

    protected override void OnKeyDown(KeyEventArgs e)
    {
        base.OnKeyDown(e);
        if (!Enabled) return;
        if (e.KeyCode is Keys.Down or Keys.Up or Keys.Space or Keys.Enter)
        {
            ShowDropDown();
            e.Handled = true;
        }
    }

    private void ShowDropDown()
    {
        if (_items.Count == 0) return;
        var popup = new Form
        {
            FormBorderStyle = FormBorderStyle.None,
            ShowInTaskbar = false,
            StartPosition = FormStartPosition.Manual,
            BackColor = UiTheme.BorderStrong,
            Padding = new Padding(1),
            AutoScaleMode = AutoScaleMode.None,
            KeyPreview = true
        };
        int itemHeight = LogicalToDeviceUnits(34);
        var list = new ListBox
        {
            DrawMode = DrawMode.OwnerDrawFixed,
            ItemHeight = itemHeight,
            BorderStyle = BorderStyle.None,
            BackColor = UiTheme.Surface,
            ForeColor = UiTheme.Text,
            IntegralHeight = false,
            Font = UiFont.Latin(9.5f)
        };
        foreach (object item in _items) list.Items.Add(item);
        list.SelectedIndex = _selectedIndex;
        list.DrawItem += (_, e) =>
        {
            if (e.Index < 0) return;
            bool selected = (e.State & DrawItemState.Selected) != 0;
            using var background = new SolidBrush(selected ? UiTheme.AccentSoft : UiTheme.Surface);
            e.Graphics.FillRectangle(background, e.Bounds);
            var textRect = new Rectangle(e.Bounds.X + LogicalToDeviceUnits(10), e.Bounds.Y,
                e.Bounds.Width - LogicalToDeviceUnits(20), e.Bounds.Height);
            MixedText.Draw(e.Graphics, Display(_items[e.Index]), textRect, 9.5f,
                selected ? UiWeight.SemiBold : UiWeight.Regular, selected ? UiTheme.Accent : UiTheme.Text);
        };
        list.MouseUp += (_, e) =>
        {
            int index = list.IndexFromPoint(e.Location);
            if (index >= 0) SelectedIndex = index;
            popup.Close();
        };
        list.KeyDown += (_, e) =>
        {
            if (e.KeyCode == Keys.Escape) popup.Close();
            else if (e.KeyCode == Keys.Enter)
            {
                if (list.SelectedIndex >= 0) SelectedIndex = list.SelectedIndex;
                popup.Close();
            }
        };
        popup.Deactivate += (_, _) => popup.Close();
        list.Dock = DockStyle.Fill;
        popup.Controls.Add(list);
        int width = Width;
        foreach (object item in _items)
            width = Math.Max(width, MixedText.Measure(Display(item), 9.5f, UiWeight.Regular).Width + LogicalToDeviceUnits(40));
        width = Math.Min(width, LogicalToDeviceUnits(300));
        int height = Math.Min(_items.Count * itemHeight + 2, LogicalToDeviceUnits(380));
        var area = Screen.FromControl(this).WorkingArea;
        Point anchor = PointToScreen(Point.Empty);
        int x = anchor.X + Width - width;
        if (x < area.Left) x = anchor.X;
        if (x + width > area.Right) x = Math.Max(area.Left, area.Right - width);
        int y = PointToScreen(new Point(0, Height + LogicalToDeviceUnits(4))).Y;
        if (y + height > area.Bottom) y = Math.Max(area.Top, anchor.Y - height - LogicalToDeviceUnits(4));
        popup.Bounds = new Rectangle(x, y, width, height);
        popup.Show(this);
        list.Focus();
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing) _chevron.Dispose();
        base.Dispose(disposing);
    }
}
