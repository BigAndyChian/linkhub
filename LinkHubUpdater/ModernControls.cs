using System.ComponentModel;
using System.Drawing.Drawing2D;

namespace LinkHubUpdater;

internal static class UiTheme
{
    public static readonly Color Canvas = Color.FromArgb(244, 247, 251);
    public static readonly Color Surface = Color.White;
    public static readonly Color Text = Color.FromArgb(31, 41, 55);
    public static readonly Color Muted = Color.FromArgb(99, 115, 135);
    public static readonly Color Border = Color.FromArgb(226, 232, 240);
    public static readonly Color Accent = Color.FromArgb(37, 99, 235);
    public static readonly Color AccentHover = Color.FromArgb(29, 78, 216);
    public static readonly Color AccentSoft = Color.FromArgb(232, 241, 255);
    public static readonly Color Success = Color.FromArgb(22, 130, 86);

    public static Font CreateBodyFont(float size = 10f, FontStyle style = FontStyle.Regular) => new("Segoe UI", size, style);

    public static void StylePrimary(Button button)
    {
        Configure(button, true);
    }

    public static void StyleSecondary(Button button) => Configure(button, false);

    private static void Configure(Button button, bool primary)
    {
        button.FlatStyle = FlatStyle.Flat;
        button.FlatAppearance.BorderSize = 0;
        button.BackColor = primary ? Accent : Surface;
        button.ForeColor = primary ? Color.White : Text;
        button.Font = new Font("Segoe UI Semibold", 10f);
        button.Cursor = Cursors.Hand;
        button.Margin = new Padding(5, 3, 5, 3);
        button.MinimumSize = new Size(primary ? 118 : 96, 42);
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
    public BufferedTable() => DoubleBuffered = true;
}

internal sealed class BufferedFlow : FlowLayoutPanel
{
    public BufferedFlow() => DoubleBuffered = true;
}

internal sealed class DeviceGrid : DataGridView
{
    public DeviceGrid() => DoubleBuffered = true;
}

internal sealed class FluentButton : Button
{
    private bool _space;
    private readonly Font _symbols = new("Segoe MDL2 Assets", 11f);
    [DefaultValue("")]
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
    }

    public override Size GetPreferredSize(Size proposedSize)
    {
        var size = TextRenderer.MeasureText(Text, Font, Size.Empty, TextFormatFlags.SingleLine | TextFormatFlags.NoPrefix);
        return new Size(Math.Max(MinimumSize.Width, size.Width + LogicalToDeviceUnits(Glyph.Length == 0 ? 30 : 50)),
            Math.Max(MinimumSize.Height, size.Height + LogicalToDeviceUnits(20)));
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

    protected override void OnLostFocus(EventArgs e)
    {
        _space = false;
        base.OnLostFocus(e);
        Invalidate();
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        var g = e.Graphics;
        g.Clear(Parent?.BackColor ?? UiTheme.Canvas);
        g.SmoothingMode = SmoothingMode.AntiAlias;
        bool primary = BackColor == UiTheme.Accent;
        bool hover = Enabled && ClientRectangle.Contains(PointToClient(MousePosition));
        bool down = Enabled && (_space || (hover && Capture && MouseButtons.HasFlag(MouseButtons.Left)));
        Color fill = !Enabled ? Color.FromArgb(229, 235, 244)
            : primary ? down ? Color.FromArgb(26, 64, 175) : hover ? UiTheme.AccentHover : UiTheme.Accent
            : down ? Color.FromArgb(218, 231, 253) : hover ? UiTheme.AccentSoft : UiTheme.Surface;
        Color ink = !Enabled ? Color.FromArgb(90, 106, 130)
            : primary ? Color.White : hover ? UiTheme.AccentHover : UiTheme.Text;
        int inset = LogicalToDeviceUnits(2);
        var rect = Rectangle.Inflate(ClientRectangle, -inset, -inset);
        rect.Width--; rect.Height--;
        if (rect.Width < 2 || rect.Height < 2) return;
        using var path = UiTheme.RoundedPath(rect, LogicalToDeviceUnits(9));
        using var brush = new SolidBrush(fill);
        using var edge = new Pen(primary || !Enabled ? fill : hover ? UiTheme.Accent : Color.FromArgb(201, 213, 229), DeviceDpi / 96f);
        g.FillPath(brush, path);
        g.DrawPath(edge, path);
        if (Focused && ShowFocusCues)
        {
            using var focus = new Pen(ink, DeviceDpi / 96f) { DashStyle = DashStyle.Dot };
            using var ring = UiTheme.RoundedPath(Rectangle.Inflate(rect, -2 * inset, -2 * inset), LogicalToDeviceUnits(6));
            g.DrawPath(focus, ring);
        }
        if (down) rect.Y++;
        if (Glyph.Length > 0)
        {
            int space = LogicalToDeviceUnits(23);
            int textWidth = TextRenderer.MeasureText(g, Text, Font, Size.Empty,
                TextFormatFlags.SingleLine | TextFormatFlags.NoPrefix | TextFormatFlags.NoPadding).Width;
            var glyphBox = new Rectangle(rect.X + (rect.Width - textWidth - space) / 2, rect.Y, space, rect.Height);
            TextRenderer.DrawText(g, Glyph, _symbols, glyphBox, primary || !Enabled ? ink : UiTheme.AccentHover,
                TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPadding);
            rect.X += space;
            rect.Width -= space;
        }
        TextRenderer.DrawText(g, Text, Font, rect, ink, TextFormatFlags.HorizontalCenter |
            TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine | TextFormatFlags.NoPrefix);
    }
}

internal sealed class SurfacePanel : Panel
{
    [Browsable(false)]
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public int CornerRadius { get; set; } = 14;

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
        using var fill = new SolidBrush(UiTheme.Surface);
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

    public AccentProgressBar()
    {
        Height = 12;
        MinimumSize = new Size(30, 12);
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
        using var trackBrush = new SolidBrush(Color.FromArgb(232, 237, 244));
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
            fillWidth = (int)Math.Round((Width - 1) * (_value / 100d));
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
    private static readonly Font MarkerFont = UiTheme.CreateBodyFont(9f, FontStyle.Bold);
    private static readonly Font ActiveFont = UiTheme.CreateBodyFont(9f, FontStyle.Bold);
    private static readonly Font CaptionFont = UiTheme.CreateBodyFont(9f);
    private readonly string[] _captions = ["Prepare", "Devices", "Upgrade"];
    private int _currentStep;
    private bool _finished;

    public WorkflowStepper()
    {
        Height = 66;
        MinimumSize = new Size(360, 66);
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
        e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
        int radius = LogicalToDeviceUnits(12);
        int left = Width / 6;
        int right = Math.Max(left + 1, Width - left);
        int y = LogicalToDeviceUnits(17);
        int[] centers = [left, left + (right - left) / 2, right];

        for (int i = 0; i < centers.Length - 1; i++)
        {
            bool complete = _finished || i < _currentStep;
            using var line = new Pen(complete ? UiTheme.Success : UiTheme.Border, 2.5f);
            e.Graphics.DrawLine(line, centers[i] + radius, y, centers[i + 1] - radius, y);
        }

        for (int i = 0; i < centers.Length; i++)
        {
            bool complete = _finished || i < _currentStep;
            bool active = !_finished && i == _currentStep;
            Color fill = complete ? UiTheme.Success : active ? UiTheme.Accent : Color.FromArgb(227, 232, 239);
            var circle = new Rectangle(centers[i] - radius, y - radius, radius * 2, radius * 2);
            using var brush = new SolidBrush(fill);
            e.Graphics.FillEllipse(brush, circle);
            string number = complete ? "✓" : (i + 1).ToString();
            TextRenderer.DrawText(e.Graphics, number, MarkerFont, circle,
                complete || active ? Color.White : UiTheme.Muted, TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPadding);

            int segmentWidth = Width / 3;
            var captionRect = new Rectangle(i * segmentWidth, LogicalToDeviceUnits(35), i == 2 ? Width - 2 * segmentWidth : segmentWidth, LogicalToDeviceUnits(24));
            TextRenderer.DrawText(e.Graphics, _captions[i], active ? ActiveFont : CaptionFont, captionRect,
                complete || active ? UiTheme.Text : UiTheme.Muted,
                TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix | TextFormatFlags.NoPadding);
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
