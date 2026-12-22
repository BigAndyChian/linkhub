using System.ComponentModel;
using System.Drawing.Drawing2D;
using System.Runtime.InteropServices;

namespace LinkHubUpdater;

internal sealed record ThemePalette(
    Color Canvas,
    Color Surface,
    Color SurfaceAlt,
    Color Lifted,
    Color Border,
    Color BorderStrong,
    Color Text,
    Color Muted,
    Color Dim,
    Color Accent,
    Color AccentHover,
    Color AccentPressed,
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
    // Nocturnal Screening Room tokens (see .stitch/DESIGN.md).
    private static readonly ThemePalette _palette = new(
        Canvas: Color.FromArgb(12, 13, 16),          // Obsidian Stage #0C0D10
        Surface: Color.FromArgb(20, 22, 26),         // Graphite Panel #14161A
        SurfaceAlt: Color.FromArgb(27, 30, 36),      // Raised Graphite #1B1E24
        Lifted: Color.FromArgb(35, 39, 48),          // Lifted Graphite #232730
        Border: Color.FromArgb(20, 243, 239, 230),   // Hairline rgba(243,239,230,.08)
        BorderStrong: Color.FromArgb(41, 243, 239, 230), // Hairline Strong rgba(...,.16)
        Text: Color.FromArgb(243, 239, 230),         // Bone White #F3EFE6
        Muted: Color.FromArgb(163, 158, 147),        // Warm Mist #A39E93
        Dim: Color.FromArgb(111, 107, 99),           // Dim Ash #6F6B63
        Accent: Color.FromArgb(232, 112, 58),        // Ember Copper #E8703A
        AccentHover: Color.FromArgb(242, 133, 81),   // Copper Hover #F28551
        AccentPressed: Color.FromArgb(207, 94, 44),  // Copper Pressed #CF5E2C
        AccentSoft: Color.FromArgb(36, 232, 112, 58),// Copper Tint rgba(...,.14)
        AccentFill: Color.FromArgb(232, 112, 58),
        AccentFillHover: Color.FromArgb(242, 133, 81),
        OnAccent: Color.FromArgb(24, 13, 7),         // Ink on Copper #180D07
        Success: Color.FromArgb(99, 201, 155),       // Signal Green #63C99B
        SuccessSoft: Color.FromArgb(36, 99, 201, 155),
        Warning: Color.FromArgb(227, 178, 92),       // Signal Amber #E3B25C
        WarningSoft: Color.FromArgb(36, 227, 178, 92),
        Danger: Color.FromArgb(239, 110, 98),        // Signal Red #EF6E62
        DangerSoft: Color.FromArgb(36, 239, 110, 98),
        DisabledBg: Color.FromArgb(35, 39, 48),
        DisabledInk: Color.FromArgb(111, 107, 99),
        GridHeader: Color.FromArgb(20, 22, 26),
        GridAltRow: Color.FromArgb(20, 22, 26),
        GridSelection: Color.FromArgb(50, 35, 31),
        GridLine: Color.FromArgb(38, 39, 42),
        Track: Color.FromArgb(35, 39, 48),
        OnStatus: Color.FromArgb(12, 13, 16));

    public static Color Canvas => _palette.Canvas;
    public static Color Surface => _palette.Surface;
    public static Color SurfaceAlt => _palette.SurfaceAlt;
    public static Color Lifted => _palette.Lifted;
    public static Color Border => _palette.Border;
    public static Color BorderStrong => _palette.BorderStrong;
    public static Color Text => _palette.Text;
    public static Color Muted => _palette.Muted;
    public static Color Dim => _palette.Dim;
    public static Color Accent => _palette.Accent;
    public static Color AccentHover => _palette.AccentHover;
    public static Color AccentPressed => _palette.AccentPressed;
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

    // Opaque blends for surfaces that cannot alpha-composite (DataGridView, native controls).
    public static Color HairlineOpaque => Color.FromArgb(38, 39, 42);
    public static Color HairlineStrongOpaque => Color.FromArgb(56, 57, 59);
    public static Color CopperWash => Color.FromArgb(50, 35, 31);
    public static Color CopperWashHover => Color.FromArgb(58, 40, 34);
    public static Color SuccessWash => Color.FromArgb(31, 47, 44);
    public static Color WarningWash => Color.FromArgb(49, 44, 35);
    public static Color DangerWash => Color.FromArgb(51, 34, 36);
    public static Color RowHover => Color.FromArgb(29, 32, 39);
    // Highlight used only to annotate the embedded setup screenshots (copy refers to a blue frame).
    public static Color GuideHighlight => Color.FromArgb(59, 130, 246);

    public static Font CreateBodyFont(float size = 9.75f, FontStyle style = FontStyle.Regular)
    {
        UiWeight weight = (style & FontStyle.Bold) != 0 ? UiWeight.SemiBold : UiWeight.Regular;
        return UiFont.Latin(size, weight);
    }

    public static void StylePrimary(Button button)
    {
        if (button is FluentButton fluent)
        {
            fluent.Variant = ButtonVariant.Primary;
            fluent.FontSize = 9.75f;
        }
        Configure(button, 124, 42);
    }

    public static void StyleSecondary(Button button)
    {
        if (button is FluentButton fluent)
        {
            fluent.Variant = ButtonVariant.Secondary;
            fluent.FontSize = 9.5f;
        }
        Configure(button, 112, 38);
    }

    public static void StyleCompact(Button button)
    {
        if (button is FluentButton fluent)
        {
            fluent.Variant = ButtonVariant.Secondary;
            fluent.FontSize = 8.75f;
            fluent.Weight = UiWeight.Medium;
            fluent.Compact = true;
        }
        Configure(button, 84, 30);
    }

    public static void StyleGhost(Button button)
    {
        if (button is FluentButton fluent)
        {
            fluent.Variant = ButtonVariant.Ghost;
            fluent.FontSize = 9.5f;
        }
        Configure(button, 92, 36);
        button.ForeColor = Accent;
    }

    public static void StyleDestructive(Button button)
    {
        if (button is FluentButton fluent)
        {
            fluent.Variant = ButtonVariant.Destructive;
            fluent.FontSize = 9.75f;
        }
        Configure(button, 112, 38);
    }

    private static void Configure(Button button, int minWidth, int minHeight)
    {
        button.FlatStyle = FlatStyle.Flat;
        button.FlatAppearance.BorderSize = 0;
        button.BackColor = Color.Transparent;
        button.ForeColor = Text;
        button.Font = UiFont.Latin(9.5f, UiWeight.SemiBold);
        button.Cursor = Cursors.Hand;
        button.MinimumSize = new Size(minWidth, minHeight);
    }

    [DllImport("dwmapi.dll")]
    private static extern int DwmSetWindowAttribute(IntPtr hwnd, int attribute, ref int value, int size);

    public static void ApplyDarkTitleBar(Form form)
    {
        void Apply()
        {
            try
            {
                if (!form.IsHandleCreated) return;
                int enabled = 1;
                if (DwmSetWindowAttribute(form.Handle, 20, ref enabled, sizeof(int)) != 0)
                    DwmSetWindowAttribute(form.Handle, 19, ref enabled, sizeof(int));
            }
            catch (DllNotFoundException) { }
            catch (EntryPointNotFoundException) { }
        }
        if (form.IsHandleCreated) Apply();
        form.HandleCreated += (_, _) => Apply();
    }

    internal static GraphicsPath RoundedPath(Rectangle bounds, int radius)
    {
        int diameter = Math.Min(Math.Max(0, radius) * 2, Math.Min(bounds.Width, bounds.Height));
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

    internal static GraphicsPath RoundedPath(RectangleF bounds, float radius)
    {
        float diameter = Math.Min(Math.Max(0, radius) * 2f, Math.Min(bounds.Width, bounds.Height));
        var path = new GraphicsPath();
        if (diameter <= 0.01f)
        {
            path.AddRectangle(bounds);
            return path;
        }
        var arc = new RectangleF(bounds.X, bounds.Y, diameter, diameter);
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
    Ghost,
    Destructive
}

internal enum UiIcon
{
    None,
    Link,
    ArrowRight,
    ArrowUp,
    Refresh,
    FileText,
    Globe,
    ChevronDown,
    Check,
    CheckCircle,
    AlertTriangle,
    AlertCircle,
    XCircle,
    MinusCircle,
    Circle,
    X,
    Minus,
    Square,
    Restore,
    Trash,
    SelectAll,
    Book,
    Dot
}

internal static class IconPainter
{
    public static void Draw(Graphics g, UiIcon icon, RectangleF r, Color color, float stroke = 1.6f)
    {
        if (icon == UiIcon.None) return;
        var state = g.Save();
        g.SmoothingMode = SmoothingMode.AntiAlias;
        float s = Math.Min(r.Width, r.Height);
        float ox = r.X + (r.Width - s) / 2f;
        float oy = r.Y + (r.Height - s) / 2f;
        PointF P(float x, float y) => new(ox + x * s, oy + y * s);
        float strokeWidth = Math.Max(1f, stroke * s / 24f);
        using var pen = new Pen(color, strokeWidth)
        {
            StartCap = LineCap.Round,
            EndCap = LineCap.Round,
            LineJoin = LineJoin.Round
        };
        switch (icon)
        {
            case UiIcon.Link:
                g.TranslateTransform(ox + s / 2f, oy + s / 2f);
                g.RotateTransform(-45f);
                using (var pathA = UiTheme.RoundedPath(new RectangleF(-0.40f * s, -0.15f * s, 0.46f * s, 0.30f * s), 0.15f * s))
                using (var pathB = UiTheme.RoundedPath(new RectangleF(-0.06f * s, -0.15f * s, 0.46f * s, 0.30f * s), 0.15f * s))
                {
                    using var linkPen = new Pen(color, Math.Max(1f, pen.Width * 1.08f)) { LineJoin = LineJoin.Round };
                    g.DrawPath(linkPen, pathA);
                    g.DrawPath(linkPen, pathB);
                }
                break;
            case UiIcon.ArrowRight:
                g.DrawLine(pen, P(0.18f, 0.5f), P(0.82f, 0.5f));
                g.DrawLines(pen, [P(0.56f, 0.24f), P(0.82f, 0.5f), P(0.56f, 0.76f)]);
                break;
            case UiIcon.ArrowUp:
                g.DrawLine(pen, P(0.5f, 0.82f), P(0.5f, 0.18f));
                g.DrawLines(pen, [P(0.24f, 0.44f), P(0.5f, 0.18f), P(0.76f, 0.44f)]);
                break;
            case UiIcon.Refresh:
            {
                var arc = new RectangleF(P(0.2f, 0.2f).X, P(0.2f, 0.2f).Y, 0.6f * s, 0.6f * s);
                g.DrawArc(pen, arc, -55f, 292f);
                double theta = (-55f + 292f) * Math.PI / 180d;
                float cx = arc.X + arc.Width / 2f, cy = arc.Y + arc.Height / 2f;
                float px = cx + (float)Math.Cos(theta) * arc.Width / 2f;
                float py = cy + (float)Math.Sin(theta) * arc.Height / 2f;
                float tx = -(float)Math.Sin(theta), ty = (float)Math.Cos(theta);
                float nx = (float)Math.Cos(theta), ny = (float)Math.Sin(theta);
                float wing = 0.17f * s, spread = 0.10f * s;
                g.DrawLine(pen, px - tx * wing + nx * spread, py - ty * wing + ny * spread, px, py);
                g.DrawLine(pen, px - tx * wing - nx * spread, py - ty * wing - ny * spread, px, py);
                break;
            }
            case UiIcon.FileText:
                using (var path = UiTheme.RoundedPath(Rectangle.Round(new RectangleF(P(0.25f, 0.1f).X, P(0.25f, 0.1f).Y, 0.5f * s, 0.8f * s)), (int)(0.07f * s)))
                    g.DrawPath(pen, path);
                g.DrawLine(pen, P(0.37f, 0.36f), P(0.63f, 0.36f));
                g.DrawLine(pen, P(0.37f, 0.52f), P(0.63f, 0.52f));
                g.DrawLine(pen, P(0.37f, 0.68f), P(0.54f, 0.68f));
                break;
            case UiIcon.Globe:
                g.DrawEllipse(pen, P(0.16f, 0.16f).X, P(0.16f, 0.16f).Y, 0.68f * s, 0.68f * s);
                g.DrawEllipse(pen, P(0.35f, 0.16f).X, P(0.35f, 0.16f).Y, 0.30f * s, 0.68f * s);
                g.DrawLine(pen, P(0.17f, 0.5f), P(0.83f, 0.5f));
                break;
            case UiIcon.ChevronDown:
                g.DrawLines(pen, [P(0.24f, 0.4f), P(0.5f, 0.66f), P(0.76f, 0.4f)]);
                break;
            case UiIcon.Check:
                g.DrawLines(pen, [P(0.18f, 0.52f), P(0.41f, 0.75f), P(0.82f, 0.28f)]);
                break;
            case UiIcon.CheckCircle:
                g.DrawEllipse(pen, P(0.1f, 0.1f).X, P(0.1f, 0.1f).Y, 0.8f * s, 0.8f * s);
                g.DrawLines(pen, [P(0.31f, 0.52f), P(0.44f, 0.65f), P(0.69f, 0.36f)]);
                break;
            case UiIcon.AlertTriangle:
                using (var path = new GraphicsPath())
                {
                    path.AddLines([P(0.5f, 0.13f), P(0.9f, 0.83f), P(0.1f, 0.83f)]);
                    path.CloseFigure();
                    g.DrawPath(pen, path);
                }
                g.DrawLine(pen, P(0.5f, 0.38f), P(0.5f, 0.6f));
                using (var dot = new SolidBrush(color))
                    g.FillEllipse(dot, ox + 0.5f * s - pen.Width * 0.55f, oy + 0.71f * s - pen.Width * 0.55f, pen.Width * 1.1f, pen.Width * 1.1f);
                break;
            case UiIcon.AlertCircle:
            case UiIcon.XCircle:
                g.DrawEllipse(pen, P(0.1f, 0.1f).X, P(0.1f, 0.1f).Y, 0.8f * s, 0.8f * s);
                if (icon == UiIcon.AlertCircle)
                {
                    g.DrawLine(pen, P(0.5f, 0.3f), P(0.5f, 0.56f));
                    using var dot = new SolidBrush(color);
                    g.FillEllipse(dot, ox + 0.5f * s - pen.Width * 0.55f, oy + 0.69f * s - pen.Width * 0.55f, pen.Width * 1.1f, pen.Width * 1.1f);
                }
                else
                {
                    g.DrawLine(pen, P(0.33f, 0.33f), P(0.67f, 0.67f));
                    g.DrawLine(pen, P(0.67f, 0.33f), P(0.33f, 0.67f));
                }
                break;
            case UiIcon.MinusCircle:
                g.DrawEllipse(pen, P(0.1f, 0.1f).X, P(0.1f, 0.1f).Y, 0.8f * s, 0.8f * s);
                g.DrawLine(pen, P(0.31f, 0.5f), P(0.69f, 0.5f));
                break;
            case UiIcon.Circle:
                g.DrawEllipse(pen, P(0.14f, 0.14f).X, P(0.14f, 0.14f).Y, 0.72f * s, 0.72f * s);
                break;
            case UiIcon.X:
                g.DrawLine(pen, P(0.24f, 0.24f), P(0.76f, 0.76f));
                g.DrawLine(pen, P(0.76f, 0.24f), P(0.24f, 0.76f));
                break;
            case UiIcon.Minus:
                g.DrawLine(pen, P(0.2f, 0.5f), P(0.8f, 0.5f));
                break;
            case UiIcon.Square:
                using (var path = UiTheme.RoundedPath(new RectangleF(P(0.2f, 0.2f).X, P(0.2f, 0.2f).Y, 0.6f * s, 0.6f * s), 0.07f * s))
                    g.DrawPath(pen, path);
                break;
            case UiIcon.Restore:
                using (var path = UiTheme.RoundedPath(new RectangleF(P(0.18f, 0.3f).X, P(0.18f, 0.3f).Y, 0.5f * s, 0.5f * s), 0.06f * s))
                    g.DrawPath(pen, path);
                g.DrawLines(pen, [P(0.34f, 0.3f), P(0.34f, 0.16f), P(0.82f, 0.16f), P(0.82f, 0.62f), P(0.68f, 0.62f)]);
                break;
            case UiIcon.Trash:
                g.DrawLine(pen, P(0.15f, 0.27f), P(0.85f, 0.27f));
                g.DrawLines(pen, [P(0.38f, 0.27f), P(0.38f, 0.15f), P(0.62f, 0.15f), P(0.62f, 0.27f)]);
                g.DrawLines(pen, [P(0.24f, 0.27f), P(0.28f, 0.86f), P(0.72f, 0.86f), P(0.76f, 0.27f)]);
                g.DrawLine(pen, P(0.42f, 0.42f), P(0.43f, 0.72f));
                g.DrawLine(pen, P(0.58f, 0.42f), P(0.57f, 0.72f));
                break;
            case UiIcon.SelectAll:
                using (var path = UiTheme.RoundedPath(new RectangleF(P(0.14f, 0.14f).X, P(0.14f, 0.14f).Y, 0.72f * s, 0.72f * s), 0.1f * s))
                    g.DrawPath(pen, path);
                g.DrawLines(pen, [P(0.32f, 0.52f), P(0.45f, 0.65f), P(0.68f, 0.37f)]);
                break;
            case UiIcon.Book:
                using (var path = new GraphicsPath())
                {
                    path.AddBezier(P(0.5f, 0.26f), P(0.39f, 0.18f), P(0.23f, 0.18f), P(0.12f, 0.23f));
                    path.AddLine(P(0.12f, 0.23f), P(0.12f, 0.78f));
                    path.AddBezier(P(0.12f, 0.78f), P(0.23f, 0.73f), P(0.39f, 0.73f), P(0.5f, 0.82f));
                    path.AddBezier(P(0.5f, 0.82f), P(0.61f, 0.73f), P(0.77f, 0.73f), P(0.88f, 0.78f));
                    path.AddLine(P(0.88f, 0.78f), P(0.88f, 0.23f));
                    path.AddBezier(P(0.88f, 0.23f), P(0.77f, 0.18f), P(0.61f, 0.18f), P(0.5f, 0.26f));
                    g.DrawPath(pen, path);
                }
                g.DrawLine(pen, P(0.5f, 0.26f), P(0.5f, 0.82f));
                break;
            case UiIcon.Dot:
                using (var brush = new SolidBrush(color))
                    g.FillEllipse(brush, ox + 0.3f * s, oy + 0.3f * s, 0.4f * s, 0.4f * s);
                break;
        }
        g.Restore(state);
    }
}

internal sealed class FluentButton : Button
{
    private bool _space;
    private bool _hover;
    private readonly System.Windows.Forms.Timer _pulse = new() { Interval = 50 };
    private float _phase;

    [Browsable(false)]
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    internal ButtonVariant Variant { get; set; } = ButtonVariant.Secondary;
    [Browsable(false)]
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    internal UiWeight Weight { get; set; } = UiWeight.SemiBold;
    [Browsable(false)]
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    internal float FontSize { get; set; } = 9.5f;
    [Browsable(false)]
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    internal bool Compact { get; set; }
    [Browsable(false)]
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    internal UiIcon Icon { get; set; } = UiIcon.None;
    [Browsable(false)]
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    internal UiIcon TrailingIcon { get; set; } = UiIcon.None;
    [Browsable(false)]
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    internal bool Busy
    {
        get => _busy;
        set
        {
            if (_busy == value) return;
            _busy = value;
            if (value) _pulse.Start(); else _pulse.Stop();
            Invalidate();
        }
    }
    private bool _busy;

    public FluentButton()
    {
        SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint |
            ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw | ControlStyles.Opaque, true);
        Font = UiFont.Latin(9.5f, UiWeight.SemiBold);
        _pulse.Tick += (_, _) => { _phase += 0.16f; Invalidate(); };
    }

    public override Size GetPreferredSize(Size proposedSize)
    {
        var textSize = MixedText.Measure(Text, FontSize, Weight);
        int icon = LogicalToDeviceUnits(Compact ? 14 : 16);
        int gap = LogicalToDeviceUnits(Compact ? 5 : 7);
        int icons = (Icon != UiIcon.None ? 1 : 0) + (TrailingIcon != UiIcon.None ? 1 : 0);
        int horizontal = LogicalToDeviceUnits(Compact ? 20 : 28) + (icons > 0 ? icon * icons + gap * icons : 0);
        int vertical = LogicalToDeviceUnits(Compact ? 8 : 12);
        return new Size(Math.Max(MinimumSize.Width, textSize.Width + horizontal),
            Math.Max(MinimumSize.Height, textSize.Height + vertical));
    }

    protected override void OnTextChanged(EventArgs e)
    {
        base.OnTextChanged(e);
        if (AutoSize && Parent is not null) Parent.PerformLayout();
        Invalidate();
    }

    protected override void OnMouseEnter(EventArgs e) { base.OnMouseEnter(e); _hover = true; Invalidate(); }
    protected override void OnMouseLeave(EventArgs e) { base.OnMouseLeave(e); _hover = false; Invalidate(); }
    protected override void OnEnabledChanged(EventArgs e) { base.OnEnabledChanged(e); Invalidate(); }
    protected override void OnGotFocus(EventArgs e) { base.OnGotFocus(e); Invalidate(); }
    protected override void OnLostFocus(EventArgs e) { base.OnLostFocus(e); Invalidate(); }
    protected override void OnKeyDown(KeyEventArgs e) { if (e.KeyCode == Keys.Space) { _space = true; Invalidate(); } base.OnKeyDown(e); }
    protected override void OnKeyUp(KeyEventArgs e) { if (e.KeyCode == Keys.Space) { _space = false; Invalidate(); } base.OnKeyUp(e); }

    protected override void OnPaint(PaintEventArgs e)
    {
        var g = e.Graphics;
        g.Clear(Parent?.BackColor ?? UiTheme.Canvas);
        g.SmoothingMode = SmoothingMode.AntiAlias;
        bool hover = Enabled && _hover;
        bool down = Enabled && (_space || (hover && Capture && MouseButtons.HasFlag(MouseButtons.Left)));
        Color fill, ink, border, iconInk;
        bool borderVisible = true;
        switch (Variant)
        {
            case ButtonVariant.Primary:
                fill = !Enabled ? (Busy ? UiTheme.Lifted : UiTheme.Lifted) : down ? UiTheme.AccentPressed : hover ? UiTheme.AccentHover : UiTheme.Accent;
                ink = !Enabled ? (Busy ? UiTheme.Text : UiTheme.DisabledInk) : UiTheme.OnAccent;
                border = fill;
                borderVisible = false;
                iconInk = Busy && !Enabled ? UiTheme.Accent : ink;
                break;
            case ButtonVariant.Destructive:
                fill = !Enabled ? UiTheme.Lifted : down ? Color.FromArgb(64, UiTheme.Danger) : hover ? Color.FromArgb(46, UiTheme.Danger) : UiTheme.DangerSoft;
                ink = !Enabled ? UiTheme.DisabledInk : UiTheme.Danger;
                border = Enabled ? UiTheme.Danger : UiTheme.Border;
                iconInk = ink;
                break;
            case ButtonVariant.Ghost:
                fill = !Enabled ? UiTheme.DisabledBg : down ? UiTheme.Lifted : hover ? UiTheme.SurfaceAlt : Color.Transparent;
                ink = !Enabled ? UiTheme.DisabledInk : hover ? UiTheme.Text : UiTheme.Muted;
                border = fill;
                borderVisible = false;
                iconInk = ink;
                break;
            default:
                if (Compact)
                {
                    fill = !Enabled ? UiTheme.Lifted : down ? UiTheme.Lifted : hover ? UiTheme.Lifted : Color.Transparent;
                    ink = !Enabled ? UiTheme.DisabledInk : UiTheme.Text;
                    border = !Enabled ? UiTheme.HairlineOpaque : hover ? Color.FromArgb(70, UiTheme.Text) : UiTheme.BorderStrong;
                }
                else
                {
                    fill = !Enabled ? UiTheme.Lifted : down ? UiTheme.Lifted : hover ? UiTheme.Lifted : UiTheme.SurfaceAlt;
                    ink = !Enabled ? UiTheme.DisabledInk : UiTheme.Text;
                    border = !Enabled ? UiTheme.HairlineOpaque : hover ? Color.FromArgb(70, UiTheme.Text) : UiTheme.BorderStrong;
                }
                borderVisible = true;
                iconInk = !Enabled ? UiTheme.DisabledInk : hover ? UiTheme.Text : UiTheme.Muted;
                break;
        }
        int inset = LogicalToDeviceUnits(1);
        var rect = Rectangle.Inflate(ClientRectangle, -inset, -inset);
        rect.Width--; rect.Height--;
        if (rect.Width < 2 || rect.Height < 2) return;
        int radius = LogicalToDeviceUnits(Compact ? 8 : 11);
        using var path = UiTheme.RoundedPath(rect, radius);
        using (var brush = new SolidBrush(fill))
            g.FillPath(brush, path);
        if (borderVisible && fill.A > 0)
        {
            using var edge = new Pen(border, Math.Max(1f, DeviceDpi / 96f));
            g.DrawPath(edge, path);
        }
        else if (borderVisible && Variant == ButtonVariant.Secondary)
        {
            using var edge = new Pen(border, Math.Max(1f, DeviceDpi / 96f));
            g.DrawPath(edge, path);
        }
        if (Focused && ShowFocusCues)
        {
            using var focus = new Pen(Color.FromArgb(110, UiTheme.Accent), Math.Max(2f, 2f * DeviceDpi / 96f));
            using var ring = UiTheme.RoundedPath(Rectangle.Inflate(rect, -inset * 2, -inset * 2), Math.Max(2, radius - 2));
            g.DrawPath(focus, ring);
        }
        if (down) rect.Y += LogicalToDeviceUnits(1);
        var textSize = MixedText.Measure(Text, FontSize, Weight);
        int iconSize = LogicalToDeviceUnits(Compact ? 14 : 16);
        int gap = LogicalToDeviceUnits(Compact ? 5 : 7);
        int leading = Busy ? iconSize + gap : Icon != UiIcon.None ? iconSize + gap : 0;
        int trailing = TrailingIcon != UiIcon.None ? iconSize + gap : 0;
        int totalWidth = leading + textSize.Width + trailing;
        int startX = rect.X + Math.Max(0, (rect.Width - totalWidth) / 2);
        if (Busy)
        {
            float alpha = 0.55f + 0.45f * (float)((Math.Sin(_phase) + 1) / 2);
            var dotRect = new RectangleF(startX, rect.Y + (rect.Height - iconSize) / 2f + LogicalToDeviceUnits(1), iconSize, iconSize);
            using var halo = new SolidBrush(Color.FromArgb((int)(70 * alpha), UiTheme.Accent));
            g.FillEllipse(halo, dotRect.X - iconSize * 0.18f, dotRect.Y - iconSize * 0.18f, iconSize * 1.36f, iconSize * 1.36f);
            using var dot = new SolidBrush(UiTheme.Accent);
            g.FillEllipse(dot, dotRect.X + iconSize * 0.30f, dotRect.Y + iconSize * 0.30f, iconSize * 0.4f, iconSize * 0.4f);
            startX += leading;
        }
        else if (Icon != UiIcon.None)
        {
            var iconRect = new RectangleF(startX, rect.Y + (rect.Height - iconSize) / 2f + LogicalToDeviceUnits(1), iconSize, iconSize);
            IconPainter.Draw(g, Icon, iconRect, iconInk, 1.75f);
            startX += leading;
        }
        var textRect = new Rectangle(startX, rect.Y, Math.Max(1, textSize.Width + LogicalToDeviceUnits(4)), rect.Height);
        MixedText.Draw(g, Text, textRect, FontSize, Weight, ink, ContentAlignment.MiddleLeft);
        startX += textSize.Width;
        if (TrailingIcon != UiIcon.None)
        {
            startX += gap;
            var iconRect = new RectangleF(startX, rect.Y + (rect.Height - iconSize) / 2f + LogicalToDeviceUnits(1), iconSize, iconSize);
            IconPainter.Draw(g, TrailingIcon, iconRect, iconInk, 1.75f);
        }
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing) _pulse.Dispose();
        base.Dispose(disposing);
    }
}

internal sealed class FluentCheckBox : CheckBox
{
    private bool _hover;
    [Browsable(false)]
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    internal UiWeight Weight { get; set; } = UiWeight.SemiBold;
    [Browsable(false)]
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    internal float FontSize { get; set; } = 9.25f;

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
        return new Size(LogicalToDeviceUnits(27) + textSize.Width + LogicalToDeviceUnits(2),
            Math.Max(LogicalToDeviceUnits(24), textSize.Height + LogicalToDeviceUnits(2)));
    }

    protected override void OnTextChanged(EventArgs e)
    {
        base.OnTextChanged(e);
        if (AutoSize && Parent is not null) Parent.PerformLayout();
        Invalidate();
    }

    protected override void OnCheckedChanged(EventArgs e) { base.OnCheckedChanged(e); Invalidate(); }
    protected override void OnMouseEnter(EventArgs e) { base.OnMouseEnter(e); _hover = true; Invalidate(); }
    protected override void OnMouseLeave(EventArgs e) { base.OnMouseLeave(e); _hover = false; Invalidate(); }
    protected override void OnGotFocus(EventArgs e) { base.OnGotFocus(e); Invalidate(); }
    protected override void OnLostFocus(EventArgs e) { base.OnLostFocus(e); Invalidate(); }

    protected override void OnPaint(PaintEventArgs e)
    {
        var g = e.Graphics;
        if (BackColor.A == 255 && Parent is not null) g.Clear(Parent.BackColor);
        else g.Clear(Parent?.BackColor ?? UiTheme.Surface);
        g.SmoothingMode = SmoothingMode.AntiAlias;
        float s = DeviceDpi / 96f;
        int boxSize = LogicalToDeviceUnits(17);
        var box = new Rectangle(LogicalToDeviceUnits(1), Math.Max(0, (Height - boxSize) / 2), boxSize, boxSize);
        Color fill = Checked ? (Enabled ? UiTheme.Accent : UiTheme.Lifted) : (Enabled ? UiTheme.SurfaceAlt : UiTheme.Lifted);
        Color border = Checked ? (Enabled ? UiTheme.Accent : UiTheme.Dim) : (_hover && Enabled ? UiTheme.Accent : Enabled ? Color.FromArgb(70, UiTheme.Text) : UiTheme.BorderStrong);
        using (var path = UiTheme.RoundedPath(box, LogicalToDeviceUnits(5)))
        using (var brush = new SolidBrush(fill))
        using (var pen = new Pen(border, Math.Max(1f, s * 1.1f)))
        {
            g.FillPath(brush, path);
            g.DrawPath(pen, path);
        }
        if (Checked)
        {
            using var check = new Pen(UiTheme.OnAccent, Math.Max(1.7f, 1.9f * s)) { StartCap = LineCap.Round, EndCap = LineCap.Round, LineJoin = LineJoin.Round };
            g.DrawLines(check,
            [
                new PointF(box.X + 4.2f * s, box.Y + 8.8f * s),
                new PointF(box.X + 7.3f * s, box.Y + 11.8f * s),
                new PointF(box.X + 12.8f * s, box.Y + 5.8f * s)
            ]);
        }
        if (Focused && ShowFocusCues)
        {
            using var focus = new Pen(Color.FromArgb(120, UiTheme.Accent), s);
            using var ring = UiTheme.RoundedPath(new Rectangle(0, 0, Width - 1, Height - 1), LogicalToDeviceUnits(5));
            g.DrawPath(focus, ring);
        }
        var textRect = new Rectangle(LogicalToDeviceUnits(27), 0, Math.Max(1, Width - LogicalToDeviceUnits(27)), Height);
        MixedText.Draw(g, Text, textRect, FontSize, Weight, Enabled ? ForeColor : UiTheme.DisabledInk, ContentAlignment.MiddleLeft);
    }
}

internal sealed class SurfacePanel : Panel
{
    private Color? _fillColor;
    private Color? _borderColor;

    [Browsable(false)]
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public int CornerRadius { get; set; } = 16;

    [Browsable(false)]
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public bool Alternate { get; set; }

    [Browsable(false)]
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public Color? FillColor
    {
        get => _fillColor;
        set { _fillColor = value; BackColor = value ?? (Alternate ? UiTheme.SurfaceAlt : UiTheme.Surface); Invalidate(); }
    }

    [Browsable(false)]
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public Color? BorderColor
    {
        get => _borderColor;
        set { _borderColor = value; Invalidate(); }
    }

    public SurfacePanel()
    {
        DoubleBuffered = true;
        BackColor = UiTheme.Surface;
        BorderStyle = BorderStyle.None;
        Padding = new Padding(16);
        SetStyle(ControlStyles.ResizeRedraw, true);
    }

    protected override void OnPaintBackground(PaintEventArgs e)
    {
        e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
        e.Graphics.Clear(Parent?.BackColor ?? UiTheme.Canvas);
        var bounds = new Rectangle(0, 0, Math.Max(1, Width - 1), Math.Max(1, Height - 1));
        using var path = UiTheme.RoundedPath(bounds, LogicalToDeviceUnits(CornerRadius));
        using var fill = new SolidBrush(_fillColor ?? (Alternate ? UiTheme.SurfaceAlt : UiTheme.Surface));
        using var border = new Pen(_borderColor ?? UiTheme.Border);
        e.Graphics.FillPath(fill, path);
        e.Graphics.DrawPath(border, path);
    }
}

internal enum ChipTone
{
    Neutral,
    Muted,
    Accent,
    Success,
    Warning,
    Danger,
    SuccessOutline,
    AccentOutline
}

internal sealed class Chip : Control
{
    private ChipTone _tone = ChipTone.Neutral;

    [Browsable(false)]
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public ChipTone Tone
    {
        get => _tone;
        set { if (_tone == value) return; _tone = value; Invalidate(); }
    }
    [Browsable(false)]
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public bool Mono { get; set; } = true;
    [Browsable(false)]
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public float FontSize { get; set; } = 8.25f;
    [Browsable(false)]
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public UiWeight Weight { get; set; } = UiWeight.SemiBold;
    [Browsable(false)]
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public bool Pill { get; set; } = true;
    [Browsable(false)]
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public int HorizontalPadding { get; set; } = 9;

    public Chip()
    {
        SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer |
                 ControlStyles.ResizeRedraw | ControlStyles.SupportsTransparentBackColor, true);
        BackColor = Color.Transparent;
        AutoSize = true;
        TabStop = false;
    }

    public override Size GetPreferredSize(Size proposedSize)
    {
        Size ts = Mono ? MonoText.Measure(Text, FontSize, Weight, 0.2f) : MixedText.Measure(Text, FontSize, Weight);
        int height = LogicalToDeviceUnits(22);
        return new Size(ts.Width + LogicalToDeviceUnits(HorizontalPadding * 2), Math.Max(height, ts.Height + LogicalToDeviceUnits(5)));
    }

    protected override void OnTextChanged(EventArgs e)
    {
        base.OnTextChanged(e);
        Relayout();
    }

    private void Relayout()
    {
        if (AutoSize)
        {
            var next = GetPreferredSize(Size.Empty);
            if (Size != next) Size = next;
        }
        Invalidate();
    }

    protected override void OnParentChanged(EventArgs e) { base.OnParentChanged(e); Relayout(); }
    protected override void OnFontChanged(EventArgs e) { base.OnFontChanged(e); Relayout(); }

    protected override void OnPaint(PaintEventArgs e)
    {
        var g = e.Graphics;
        g.Clear(Parent?.BackColor ?? UiTheme.Surface);
        g.SmoothingMode = SmoothingMode.AntiAlias;
        Color fill, border, ink;
        switch (Tone)
        {
            case ChipTone.Accent:
                fill = UiTheme.CopperWash; border = Color.Transparent; ink = UiTheme.Accent; break;
            case ChipTone.Success:
                fill = UiTheme.SuccessWash; border = Color.Transparent; ink = UiTheme.Success; break;
            case ChipTone.Warning:
                fill = UiTheme.WarningWash; border = Color.Transparent; ink = UiTheme.Warning; break;
            case ChipTone.Danger:
                fill = UiTheme.DangerWash; border = Color.Transparent; ink = UiTheme.Danger; break;
            case ChipTone.Muted:
                fill = UiTheme.SurfaceAlt; border = Color.Transparent; ink = UiTheme.Muted; break;
            case ChipTone.SuccessOutline:
                fill = Color.Transparent; border = Color.FromArgb(90, UiTheme.Success); ink = UiTheme.Success; break;
            case ChipTone.AccentOutline:
                fill = UiTheme.CopperWash; border = Color.FromArgb(150, UiTheme.Accent); ink = UiTheme.Text; break;
            default:
                fill = UiTheme.SurfaceAlt; border = UiTheme.BorderStrong; ink = UiTheme.Muted; break;
        }
        var rect = new Rectangle(0, 0, Width - 1, Height - 1);
        int radius = Pill ? rect.Height / 2 : LogicalToDeviceUnits(7);
        using var path = UiTheme.RoundedPath(rect, radius);
        if (fill.A > 0)
        {
            using var brush = new SolidBrush(fill);
            g.FillPath(brush, path);
        }
        if (border.A > 0)
        {
            using var pen = new Pen(border, Math.Max(1f, DeviceDpi / 96f));
            g.DrawPath(pen, path);
        }
        if (Mono)
            MonoText.Draw(g, Text, ClientRectangle, FontSize, Weight, ink, ContentAlignment.MiddleCenter, 0.2f);
        else
            MixedText.Draw(g, Text, ClientRectangle, FontSize, Weight, ink, ContentAlignment.MiddleCenter);
    }
}

// Small auto-sized vector icon.
internal sealed class GlyphIcon : Control
{
    private UiIcon _icon = UiIcon.None;
    private Color _iconColor = UiTheme.Muted;
    [Browsable(false)]
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public UiIcon Icon { get => _icon; set { _icon = value; Invalidate(); } }
    [Browsable(false)]
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public Color IconColor { get => _iconColor; set { _iconColor = value; Invalidate(); } }
    [Browsable(false)]
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public float Stroke { get; set; } = 1.7f;

    public GlyphIcon()
    {
        SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer |
                 ControlStyles.ResizeRedraw | ControlStyles.SupportsTransparentBackColor, true);
        BackColor = Color.Transparent;
        Size = new Size(18, 18);
        TabStop = false;
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        base.OnPaint(e);
        var r = new RectangleF(0, 0, Width, Height);
        float side = Math.Min(r.Width, r.Height);
        r = new RectangleF((r.Width - side) / 2f, (r.Height - side) / 2f, side, side);
        IconPainter.Draw(e.Graphics, _icon, r, _iconColor, Stroke);
    }
}

// Letter-spaced monospace label (eyebrows, footer hints).
internal sealed class MonoLabel : Control
{
    private float _size = 8.25f;
    private float _tracking = 0.8f;
    private UiWeight _weight = UiWeight.Medium;

    [Browsable(false)]
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public float SizePt { get => _size; set { _size = value; Relayout(); } }
    [Browsable(false)]
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public UiWeight Weight { get => _weight; set { _weight = value; Relayout(); } }
    [Browsable(false)]
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public float Tracking { get => _tracking; set { _tracking = value; Relayout(); } }
    [Browsable(false)]
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public bool Upper { get; set; }

    public MonoLabel()
    {
        SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer |
                 ControlStyles.ResizeRedraw | ControlStyles.SupportsTransparentBackColor, true);
        BackColor = Color.Transparent;
        AutoSize = true;
        TabStop = false;
    }

    public override Size GetPreferredSize(Size proposedSize)
    {
        string text = Upper ? (Text ?? "").ToUpperInvariant() : Text ?? "";
        Size ts = MonoText.Measure(text, SizePt, Weight, Tracking);
        return new Size(ts.Width + LogicalToDeviceUnits(2), Math.Max(ts.Height, LogicalToDeviceUnits(16)));
    }

    private void Relayout()
    {
        if (AutoSize)
        {
            var next = GetPreferredSize(Size.Empty);
            if (Size != next) Size = next;
        }
        Invalidate();
    }

    protected override void OnTextChanged(EventArgs e)
    {
        base.OnTextChanged(e);
        Relayout();
    }

    protected override void OnParentChanged(EventArgs e) { base.OnParentChanged(e); Relayout(); }

    protected override void OnPaint(PaintEventArgs e)
    {
        base.OnPaint(e);
        string text = Upper ? (Text ?? "").ToUpperInvariant() : Text ?? "";
        MonoText.Draw(e.Graphics, text, ClientRectangle, SizePt, Weight, ForeColor, ContentAlignment.MiddleLeft, Tracking);
    }
}

internal sealed class BrandMark : Control
{
    public BrandMark()
    {
        SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer |
                 ControlStyles.ResizeRedraw | ControlStyles.SupportsTransparentBackColor, true);
        BackColor = Color.Transparent;
        Size = new Size(28, 28);
        TabStop = false;
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        var g = e.Graphics;
        g.SmoothingMode = SmoothingMode.AntiAlias;
        var rect = new Rectangle(0, 0, Width - 1, Height - 1);
        using (var path = UiTheme.RoundedPath(rect, LogicalToDeviceUnits(8)))
        using (var fill = new SolidBrush(UiTheme.Accent))
            g.FillPath(fill, path);
        float side = Math.Min(Width, Height) * 0.62f;
        IconPainter.Draw(g, UiIcon.Link, new RectangleF((Width - side) / 2f, (Height - side) / 2f, side, side), UiTheme.OnAccent, 2.6f);
    }
}

internal sealed class TitleBar : Control
{
    private Form? _form;
    private int _hover = -1;

    [DllImport("user32.dll")]
    private static extern bool ReleaseCapture();
    [DllImport("user32.dll")]
    private static extern IntPtr SendMessage(IntPtr hWnd, int msg, IntPtr wParam, IntPtr lParam);

    public TitleBar()
    {
        SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer |
                 ControlStyles.ResizeRedraw | ControlStyles.Opaque, true);
        BackColor = UiTheme.Canvas;
        Height = 32;
        TabStop = false;
        Dock = DockStyle.Fill;
    }

    public void Bind(Form form)
    {
        _form = form;
        form.Resize += (_, _) => Invalidate();
        form.Activated += (_, _) => Invalidate();
        form.Deactivate += (_, _) => Invalidate();
    }

    private int ButtonWidth => LogicalToDeviceUnits(34);

    private Rectangle ButtonRect(int index)
    {
        int bw = ButtonWidth;
        return new Rectangle(Width - (3 - index) * bw, 0, bw, Height);
    }

    private int HitButton(Point p)
    {
        for (int i = 0; i < 3; ++i)
            if (ButtonRect(i).Contains(p)) return i;
        return -1;
    }

    private void Perform(int index)
    {
        if (_form is null) return;
        switch (index)
        {
            case 0: _form.WindowState = FormWindowState.Minimized; break;
            case 1: _form.WindowState = _form.WindowState == FormWindowState.Maximized ? FormWindowState.Normal : FormWindowState.Maximized; Invalidate(); break;
            case 2: _form.Close(); break;
        }
    }

    protected override void OnMouseMove(MouseEventArgs e)
    {
        base.OnMouseMove(e);
        int hover = HitButton(e.Location);
        if (hover != _hover) { _hover = hover; Invalidate(); }
    }

    protected override void OnMouseLeave(EventArgs e)
    {
        base.OnMouseLeave(e);
        if (_hover != -1) { _hover = -1; Invalidate(); }
    }

    protected override void OnMouseDown(MouseEventArgs e)
    {
        base.OnMouseDown(e);
        if (e.Button != MouseButtons.Left || _form is null) return;
        int hit = HitButton(e.Location);
        if (hit >= 0) { Perform(hit); return; }
        if (e.Clicks >= 2) { Perform(1); return; }
        ReleaseCapture();
        SendMessage(_form.Handle, 0xA1, (IntPtr)2, IntPtr.Zero);
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        var g = e.Graphics;
        g.Clear(UiTheme.Canvas);
        g.SmoothingMode = SmoothingMode.AntiAlias;
        int s = LogicalToDeviceUnits(14);
        var mark = new Rectangle(LogicalToDeviceUnits(12), (Height - s) / 2, s, s);
        using (var path = UiTheme.RoundedPath(mark, LogicalToDeviceUnits(4)))
        using (var fill = new SolidBrush(UiTheme.Accent))
            g.FillPath(fill, path);
        float glyph = s * 0.72f;
        IconPainter.Draw(g, UiIcon.Link, new RectangleF(mark.X + (s - glyph) / 2f, mark.Y + (s - glyph) / 2f, glyph, glyph), UiTheme.OnAccent, 2.8f);
        var titleRect = new Rectangle(mark.Right + LogicalToDeviceUnits(8), 0, Math.Max(10, Width - mark.Right - 110), Height);
        MixedText.Draw(g, "LinkHub Updater", titleRect, 8.75f, UiWeight.Regular, UiTheme.Muted, ContentAlignment.MiddleLeft);
        using (var line = new Pen(UiTheme.HairlineOpaque))
            g.DrawLine(line, 0, Height - 1, Width, Height - 1);
        for (int i = 0; i < 3; ++i)
        {
            var rect = ButtonRect(i);
            bool hover = i == _hover;
            if (hover)
            {
                var back = Rectangle.Inflate(rect, -LogicalToDeviceUnits(2), -LogicalToDeviceUnits(3));
                using var path = UiTheme.RoundedPath(back, LogicalToDeviceUnits(5));
                using var fill = new SolidBrush(i == 2 ? UiTheme.DangerSoft : UiTheme.SurfaceAlt);
                g.FillPath(fill, path);
            }
            Color ink = hover ? (i == 2 ? UiTheme.Danger : UiTheme.Text) : UiTheme.Muted;
            float cx = rect.X + rect.Width / 2f, cy = rect.Y + rect.Height / 2f;
            float sc = DeviceDpi / 96f;
            using var pen = new Pen(ink, Math.Max(1f, 1.15f * sc)) { StartCap = LineCap.Round, EndCap = LineCap.Round };
            switch (i)
            {
                case 0:
                    g.DrawLine(pen, cx - 5 * sc, cy, cx + 5 * sc, cy);
                    break;
                case 1:
                    if (_form?.WindowState == FormWindowState.Maximized)
                    {
                        g.DrawRectangle(pen, cx - 4.5f * sc, cy - 3.5f * sc, 7.5f * sc, 7.5f * sc);
                        g.DrawLines(pen, [new PointF(cx - 2.5f * sc, cy - 5.2f * sc), new PointF(cx + 4.8f * sc, cy - 5.2f * sc), new PointF(cx + 4.8f * sc, cy + 2.6f * sc)]);
                    }
                    else
                        g.DrawRectangle(pen, cx - 4.5f * sc, cy - 4.5f * sc, 9 * sc, 9 * sc);
                    break;
                case 2:
                    g.DrawLine(pen, cx - 4.6f * sc, cy - 4.6f * sc, cx + 4.6f * sc, cy + 4.6f * sc);
                    g.DrawLine(pen, cx + 4.6f * sc, cy - 4.6f * sc, cx - 4.6f * sc, cy + 4.6f * sc);
                    break;
            }
        }
    }
}

internal enum ProgressState
{
    Normal,
    Failed,
    Paused
}

internal sealed class AccentProgressBar : Control
{
    private readonly System.Windows.Forms.Timer _timer = new() { Interval = 33 };
    private ProgressBarStyle _style = ProgressBarStyle.Continuous;
    private ProgressState _state = ProgressState.Normal;
    private int _value;
    private int _marqueeOffset;
    private float _phase;

    [Browsable(false)]
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public ProgressBarStyle Style
    {
        get => _style;
        set
        {
            if (_style == value) return;
            _style = value;
            UpdateTimer();
            Invalidate();
        }
    }

    [Browsable(false)]
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public ProgressState State
    {
        get => _state;
        set { _state = value; Invalidate(); }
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
            UpdateTimer();
            Invalidate();
        }
    }

    [Browsable(false)]
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    internal double PreciseValue { get; set; }

    public AccentProgressBar()
    {
        Height = 6;
        MinimumSize = new Size(30, 6);
        SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint |
                 ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw |
                 ControlStyles.SupportsTransparentBackColor, true);
        BackColor = Color.Transparent;
        _timer.Tick += (_, _) =>
        {
            _phase += 0.1f;
            if (_style == ProgressBarStyle.Marquee)
                _marqueeOffset = (_marqueeOffset + Math.Max(2, Width / 70)) % Math.Max(1, Width + Width / 3);
            Invalidate();
        };
    }

    private void UpdateTimer()
    {
        bool animate = _style == ProgressBarStyle.Marquee || (_value > 0 && Visible);
        if (animate && IsHandleCreated && Visible) { if (!_timer.Enabled) _timer.Start(); }
        else if (_timer.Enabled) _timer.Stop();
    }

    protected override void OnHandleCreated(EventArgs e) { base.OnHandleCreated(e); UpdateTimer(); }
    protected override void OnVisibleChanged(EventArgs e)
    {
        base.OnVisibleChanged(e);
        if (!Visible) _timer.Stop();
        else UpdateTimer();
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        base.OnPaint(e);
        var g = e.Graphics;
        g.SmoothingMode = SmoothingMode.AntiAlias;
        var track = new RectangleF(0, 0, Math.Max(1, Width), Math.Max(2, Height));
        using (var trackPath = UiTheme.RoundedPath(track, track.Height / 2f))
        using (var trackBrush = new SolidBrush(UiTheme.Track))
            g.FillPath(trackBrush, trackPath);

        Color fillColor = _state switch
        {
            ProgressState.Failed => UiTheme.Danger,
            ProgressState.Paused => UiTheme.Warning,
            _ => UiTheme.Accent
        };
        float alpha = 0.86f + 0.14f * (float)((Math.Sin(_phase) + 1) / 2);
        float fillX, fillWidth;
        if (_style == ProgressBarStyle.Marquee)
        {
            fillWidth = Math.Max(24, Width * 0.35f);
            fillX = _marqueeOffset - fillWidth;
        }
        else
        {
            double value = PreciseValue > 0 ? Math.Clamp(PreciseValue, 0, 100) : _value;
            fillX = 0;
            fillWidth = (float)(Width * (value / 100d));
        }
        if (fillWidth <= 0.5f) return;
        var fill = new RectangleF(fillX, 0, fillWidth, Math.Max(2, Height));
        var visible = RectangleF.Intersect(fill, track);
        if (visible.Width <= 0.5f) return;
        using var fillPath = UiTheme.RoundedPath(visible, visible.Height / 2f);
        using var fillBrush = new SolidBrush(Color.FromArgb((int)(255 * alpha), fillColor));
        g.FillPath(fillBrush, fillPath);
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing) _timer.Dispose();
        base.Dispose(disposing);
    }
}

internal sealed class WorkflowStepper : Control
{
    private readonly System.Windows.Forms.Timer _timer = new() { Interval = 50 };
    private readonly string[] _captions = ["Prepare", "Devices", "Upgrade"];
    private int _currentStep;
    private bool _finished;
    private float _phase;

    public WorkflowStepper()
    {
        Height = 44;
        MinimumSize = new Size(420, 44);
        BackColor = UiTheme.Canvas;
        SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint |
            ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
        _timer.Tick += (_, _) => { _phase += 0.14f; Invalidate(); };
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
        UpdateTimer();
        Invalidate();
    }

    private void UpdateTimer()
    {
        bool animate = !_finished && IsHandleCreated && Visible;
        if (animate) { if (!_timer.Enabled) _timer.Start(); }
        else if (_timer.Enabled) _timer.Stop();
    }

    protected override void OnHandleCreated(EventArgs e) { base.OnHandleCreated(e); UpdateTimer(); }
    protected override void OnVisibleChanged(EventArgs e) { base.OnVisibleChanged(e); UpdateTimer(); }

    protected override void OnPaint(PaintEventArgs e)
    {
        base.OnPaint(e);
        var g = e.Graphics;
        g.SmoothingMode = SmoothingMode.AntiAlias;
        g.Clear(Parent?.BackColor ?? UiTheme.Canvas);
        using (var line = new Pen(UiTheme.HairlineOpaque))
            g.DrawLine(line, 0, Height - 1, Width, Height - 1);
        int pad = LogicalToDeviceUnits(16);
        int available = Math.Min(Width - pad * 2, LogicalToDeviceUnits(680));
        if (available < 100) return;
        const float fontSize = 9f;
        int node = LogicalToDeviceUnits(20);
        int gapNode = LogicalToDeviceUnits(8);
        int capsulePad = LogicalToDeviceUnits(11);
        int capsuleHeight = LogicalToDeviceUnits(32);
        int centerY = (Height - 1) / 2;
        int radius = capsuleHeight / 2;
        string[] texts = new string[3];
        bool[] done = new bool[3];
        bool[] active = new bool[3];
        float[] widths = new float[3];
        float textWidthTotal = 0;
        for (int i = 0; i < 3; ++i)
        {
            done[i] = _finished || i < _currentStep;
            active[i] = !_finished && i == _currentStep;
            texts[i] = $"{i + 1:00} {_captions[i]}";
            UiWeight weight = active[i] ? UiWeight.SemiBold : UiWeight.Medium;
            float textW = MonoText.Measure(texts[i], fontSize, weight).Width;
            textWidthTotal += textW;
            widths[i] = node + gapNode + textW + (done[i] || active[i] ? capsulePad * 2 : 0);
        }
        float connectors = available - (widths[0] + widths[1] + widths[2]);
        float connector = Math.Max(LogicalToDeviceUnits(8), connectors / 2f);
        float total = widths[0] + widths[1] + widths[2] + connector * 2;
        float x = (Width - total) / 2f;
        if (x < pad) x = pad;
        float[] left = new float[3];
        float[] right = new float[3];
        for (int i = 0; i < 3; ++i) { left[i] = x; right[i] = x + widths[i]; x = right[i] + connector; }

        for (int i = 0; i < 1; ++i)
        {
            // Connector lines drawn behind capsules.
        }
        using (var connectorPen = new Pen(done[0] ? Color.FromArgb(55, UiTheme.Success) : UiTheme.HairlineOpaque))
        using (var connectorPen2 = new Pen(done[1] ? Color.FromArgb(55, UiTheme.Success) : UiTheme.HairlineOpaque))
        {
            g.DrawLine(connectorPen, right[0] + LogicalToDeviceUnits(6), centerY, left[1] - LogicalToDeviceUnits(6), centerY);
            g.DrawLine(connectorPen2, right[1] + LogicalToDeviceUnits(6), centerY, left[2] - LogicalToDeviceUnits(6), centerY);
        }

        float breath = 0.5f + 0.5f * (float)Math.Sin(_phase);
        for (int i = 0; i < 3; ++i)
        {
            var capsule = new RectangleF(left[i], centerY - capsuleHeight / 2f + 0.5f, widths[i], capsuleHeight);
            if (active[i] || done[i])
            {
                Color fill = done[i] ? UiTheme.SuccessWash : UiTheme.CopperWash;
                Color border = done[i] ? Color.FromArgb(74, UiTheme.Success) : Color.FromArgb(190, UiTheme.Accent);
                using var path = UiTheme.RoundedPath(capsule, radius);
                using var brush = new SolidBrush(fill);
                using var pen = new Pen(border, Math.Max(1f, DeviceDpi / 96f));
                g.FillPath(brush, path);
                g.DrawPath(pen, path);
            }
            float nodeX = left[i] + (done[i] || active[i] ? capsulePad : 0) + node / 2f;
            float nodeY = centerY;
            if (done[i])
            {
                float d = LogicalToDeviceUnits(19);
                var circle = new RectangleF(nodeX - d / 2f, nodeY - d / 2f, d, d);
                using (var brush = new SolidBrush(UiTheme.Success)) g.FillEllipse(brush, circle);
                using var pen = new Pen(UiTheme.OnStatus, Math.Max(1.6f, 1.8f * DeviceDpi / 96f)) { StartCap = LineCap.Round, EndCap = LineCap.Round, LineJoin = LineJoin.Round };
                g.DrawLines(pen,
                [
                    new PointF(circle.X + d * 0.26f, circle.Y + d * 0.52f),
                    new PointF(circle.X + d * 0.43f, circle.Y + d * 0.68f),
                    new PointF(circle.X + d * 0.75f, circle.Y + d * 0.34f)
                ]);
            }
            else if (active[i])
            {
                float halo = LogicalToDeviceUnits(27) + LogicalToDeviceUnits(3) * breath;
                using (var haloBrush = new SolidBrush(Color.FromArgb((int)(34 + 34 * breath), UiTheme.Accent)))
                    g.FillEllipse(haloBrush, nodeX - halo / 2f, nodeY - halo / 2f, halo, halo);
                float ring = LogicalToDeviceUnits(17);
                using (var ringPen = new Pen(UiTheme.Accent, Math.Max(1.8f, 2f * DeviceDpi / 96f)))
                    g.DrawEllipse(ringPen, nodeX - ring / 2f, nodeY - ring / 2f, ring, ring);
                float dot = LogicalToDeviceUnits(6);
                using var dotBrush = new SolidBrush(UiTheme.Accent);
                g.FillEllipse(dotBrush, nodeX - dot / 2f, nodeY - dot / 2f, dot, dot);
            }
            else
            {
                float ring = LogicalToDeviceUnits(15);
                using var ringPen = new Pen(UiTheme.Dim, Math.Max(1.2f, 1.4f * DeviceDpi / 96f));
                g.DrawEllipse(ringPen, nodeX - ring / 2f, nodeY - ring / 2f, ring, ring);
            }
            float textX = left[i] + (done[i] || active[i] ? capsulePad : 0) + node + gapNode;
            var textRect = new RectangleF(textX, centerY - capsuleHeight / 2f, Math.Max(1, right[i] - textX - (done[i] || active[i] ? capsulePad - 2 : 0)), capsuleHeight);
            Color textColor = done[i] ? UiTheme.Success : active[i] ? UiTheme.Text : UiTheme.Dim;
            UiWeight weight = active[i] ? UiWeight.SemiBold : UiWeight.Medium;
            MonoText.Draw(g, texts[i], Rectangle.Round(textRect), fontSize, weight, textColor, ContentAlignment.MiddleLeft);
        }
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing) _timer.Dispose();
        base.Dispose(disposing);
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
    None,
    Pending,
    Active,
    Success,
    Warning,
    Error,
    Cancelled
}

internal sealed class StatusIcon : Control
{
    private readonly System.Windows.Forms.Timer _timer = new() { Interval = 50 };
    private float _phase;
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
            UpdateTimer();
            Invalidate();
        }
    }

    public StatusIcon()
    {
        SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer |
                 ControlStyles.ResizeRedraw | ControlStyles.SupportsTransparentBackColor, true);
        Size = new Size(22, 22);
        TabStop = false;
        BackColor = Color.Transparent;
        _timer.Tick += (_, _) => { _phase += 0.14f; Invalidate(); };
    }

    private void UpdateTimer()
    {
        bool animate = _kind == StatusKind.Active && IsHandleCreated && Visible;
        if (animate) { if (!_timer.Enabled) _timer.Start(); }
        else if (_timer.Enabled) _timer.Stop();
    }

    protected override void OnHandleCreated(EventArgs e) { base.OnHandleCreated(e); UpdateTimer(); }
    protected override void OnVisibleChanged(EventArgs e) { base.OnVisibleChanged(e); UpdateTimer(); }

    protected override void OnPaint(PaintEventArgs e)
    {
        base.OnPaint(e);
        var g = e.Graphics;
        float side = Math.Min(Width, Height);
        if (side < 6 || _kind == StatusKind.None) return;
        var rect = new RectangleF((Width - side) / 2f, (Height - side) / 2f, side, side);
        float stroke = Math.Max(1.5f, side * 0.085f);
        switch (_kind)
        {
            case StatusKind.Active:
            {
                float breath = 0.5f + 0.5f * (float)Math.Sin(_phase);
                float halo = side * (0.84f + 0.12f * breath);
                var center = new PointF(Width / 2f, Height / 2f);
                using (var haloBrush = new SolidBrush(Color.FromArgb((int)(34 + 34 * breath), UiTheme.Accent)))
                    g.FillEllipse(haloBrush, center.X - halo / 2f, center.Y - halo / 2f, halo, halo);
                float dot = side * 0.36f;
                using var dotBrush = new SolidBrush(UiTheme.Accent);
                g.FillEllipse(dotBrush, center.X - dot / 2f, center.Y - dot / 2f, dot, dot);
                break;
            }
            case StatusKind.Pending:
                IconPainter.Draw(g, UiIcon.Circle, rect, UiTheme.Dim, stroke * 18f / side);
                break;
            case StatusKind.Success:
                IconPainter.Draw(g, UiIcon.CheckCircle, rect, UiTheme.Success, stroke * 18f / side);
                break;
            case StatusKind.Warning:
                IconPainter.Draw(g, UiIcon.AlertTriangle, rect, UiTheme.Warning, stroke * 18f / side);
                break;
            case StatusKind.Error:
                IconPainter.Draw(g, UiIcon.XCircle, rect, UiTheme.Danger, stroke * 18f / side);
                break;
            case StatusKind.Cancelled:
                IconPainter.Draw(g, UiIcon.MinusCircle, rect, UiTheme.Dim, stroke * 18f / side);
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
    private int _selectedIndex = -1;
    private bool _hover;
    private bool _open;

    public event EventHandler? SelectedIndexChanged;
    [Browsable(false)]
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public Func<object, string>? DisplaySelector { get; set; }
    [Browsable(false)]
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public float FontSize { get; set; } = 9f;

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

    protected override void OnEnabledChanged(EventArgs e) { base.OnEnabledChanged(e); Invalidate(); }
    protected override void OnGotFocus(EventArgs e) { base.OnGotFocus(e); Invalidate(); }
    protected override void OnLostFocus(EventArgs e) { base.OnLostFocus(e); Invalidate(); }
    protected override void OnMouseEnter(EventArgs e) { base.OnMouseEnter(e); _hover = true; Invalidate(); }
    protected override void OnMouseLeave(EventArgs e) { base.OnMouseLeave(e); _hover = false; Invalidate(); }

    protected override void OnPaint(PaintEventArgs e)
    {
        var g = e.Graphics;
        g.Clear(Parent?.BackColor ?? UiTheme.Surface);
        g.SmoothingMode = SmoothingMode.AntiAlias;
        var rect = new Rectangle(0, 0, Math.Max(1, Width - 1), Math.Max(1, Height - 1));
        using var path = UiTheme.RoundedPath(rect, LogicalToDeviceUnits(10));
        using var fill = new SolidBrush(Enabled ? (_hover ? UiTheme.Lifted : UiTheme.SurfaceAlt) : UiTheme.SurfaceAlt);
        using var edge = new Pen(!Enabled ? UiTheme.HairlineOpaque : (Focused || _open) ? UiTheme.Accent : UiTheme.BorderStrong, Math.Max(1f, DeviceDpi / 96f));
        g.FillPath(fill, path);
        g.DrawPath(edge, path);
        float sc = DeviceDpi / 96f;
        float icon = 16 * sc;
        IconPainter.Draw(g, UiIcon.Globe, new RectangleF(10 * sc, (Height - icon) / 2f, icon, icon), Enabled ? UiTheme.Muted : UiTheme.DisabledInk, 1.7f);
        string text = SelectedItem is null ? "" : Display(SelectedItem);
        int textLeft = (int)(10 * sc + icon + 7 * sc);
        var textRect = new Rectangle(textLeft, 0, Math.Max(1, Width - textLeft - (int)(28 * sc)), Height);
        MixedText.Draw(g, text, textRect, FontSize, UiWeight.Regular, Enabled ? UiTheme.Text : UiTheme.DisabledInk, ContentAlignment.MiddleLeft);
        float chevron = 14 * sc;
        IconPainter.Draw(g, UiIcon.ChevronDown, new RectangleF(Width - 10 * sc - chevron, (Height - chevron) / 2f, chevron, chevron), Enabled ? UiTheme.Muted : UiTheme.DisabledInk, 1.7f);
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
        _open = true;
        Invalidate();
        var popup = new Form
        {
            FormBorderStyle = FormBorderStyle.None,
            ShowInTaskbar = false,
            StartPosition = FormStartPosition.Manual,
            BackColor = UiTheme.HairlineStrongOpaque,
            Padding = new Padding(1),
            AutoScaleMode = AutoScaleMode.None,
            KeyPreview = true
        };
        int scale = DeviceDpi;
        int itemHeight = LogicalToDeviceUnits(34);
        var list = new ListBox
        {
            DrawMode = DrawMode.OwnerDrawFixed,
            ItemHeight = itemHeight,
            BorderStyle = BorderStyle.None,
            BackColor = UiTheme.SurfaceAlt,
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
            using var background = new SolidBrush(selected ? UiTheme.CopperWash : UiTheme.SurfaceAlt);
            e.Graphics.FillRectangle(background, e.Bounds);
            string text = Display(_items[e.Index]);
            int checkSpace = LogicalToDeviceUnits(24);
            var textRect = new Rectangle(e.Bounds.X + LogicalToDeviceUnits(10), e.Bounds.Y,
                e.Bounds.Width - LogicalToDeviceUnits(10) - checkSpace, e.Bounds.Height);
            MixedText.Draw(e.Graphics, text, textRect, 9f,
                selected ? UiWeight.SemiBold : UiWeight.Regular, selected ? UiTheme.Text : UiTheme.Muted);
            bool current = e.Index == _selectedIndex;
            if (current)
            {
                int size = LogicalToDeviceUnits(15);
                IconPainter.Draw(e.Graphics, UiIcon.Check,
                    new RectangleF(e.Bounds.Right - LogicalToDeviceUnits(24), e.Bounds.Y + (e.Bounds.Height - size) / 2f, size, size),
                    UiTheme.Accent, 1.8f);
            }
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
        popup.FormClosed += (_, _) => { _open = false; Invalidate(); };
        popup.Deactivate += (_, _) => popup.Close();
        list.Dock = DockStyle.Fill;
        popup.Controls.Add(list);
        int width = Width;
        foreach (object item in _items)
            width = Math.Max(width, MixedText.Measure(Display(item), 9f, UiWeight.Regular).Width + LogicalToDeviceUnits(54));
        width = Math.Min(width, LogicalToDeviceUnits(320));
        int height = Math.Min(_items.Count * itemHeight + 2, LogicalToDeviceUnits(420));
        var area = Screen.FromControl(this).WorkingArea;
        Point anchor = PointToScreen(Point.Empty);
        int x = anchor.X + Width - width;
        if (x < area.Left) x = anchor.X;
        if (x + width > area.Right) x = Math.Max(area.Left, area.Right - width);
        int y = PointToScreen(new Point(0, Height + LogicalToDeviceUnits(5))).Y;
        if (y + height > area.Bottom) y = Math.Max(area.Top, anchor.Y - height - LogicalToDeviceUnits(5));
        popup.Bounds = new Rectangle(x, y, width, height);
        popup.Show(this);
        list.Focus();
    }
}

// Device list with shimmer skeleton rows, used on the welcome screen.
internal sealed class WelcomeDeviceList : Control
{
    private readonly System.Windows.Forms.Timer _timer = new() { Interval = 45 };
    private IReadOnlyList<Device> _devices = Array.Empty<Device>();
    private StatusKind _kind = StatusKind.Pending;
    private float _phase;
    private bool _skeleton;

    public WelcomeDeviceList()
    {
        SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer |
                 ControlStyles.ResizeRedraw | ControlStyles.SupportsTransparentBackColor, true);
        BackColor = Color.Transparent;
        _timer.Tick += (_, _) => { _phase += 0.12f; Invalidate(); };
    }

    public void Update(IReadOnlyList<Device> devices, StatusKind kind)
    {
        _devices = devices;
        _kind = kind;
        int rows = devices.Count > 0 ? Math.Min(devices.Count, 3) : (kind is StatusKind.Pending or StatusKind.Active ? 2 : 0);
        _skeleton = devices.Count == 0 && rows > 0;
        int height = rows * LogicalToDeviceUnits(42);
        Visible = rows > 0;
        if (Height != height) Height = height;
        if (_skeleton) { if (!_timer.Enabled) _timer.Start(); }
        else if (_timer.Enabled) _timer.Stop();
        Invalidate();
    }

    protected override void OnVisibleChanged(EventArgs e)
    {
        base.OnVisibleChanged(e);
        if (!Visible) _timer.Stop();
        else if (_skeleton) _timer.Start();
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        base.OnPaint(e);
        var g = e.Graphics;
        g.Clear(Parent?.BackColor ?? UiTheme.Surface);
        g.SmoothingMode = SmoothingMode.AntiAlias;
        int rowH = LogicalToDeviceUnits(42);
        if (_devices.Count > 0)
        {
            int count = Math.Min(_devices.Count, Math.Max(1, Height / Math.Max(1, rowH)));
            using var line = new Pen(UiTheme.HairlineOpaque);
            g.DrawLine(line, 0, 0, Width, 0);
            for (int i = 0; i < count && i < _devices.Count; ++i)
            {
                var d = _devices[i];
                int top = i * rowH;
                g.DrawLine(line, 0, top + rowH - 1, Width, top + rowH - 1);
                float dot = LogicalToDeviceUnits(5);
                using (var dotBrush = new SolidBrush(i == 0 ? UiTheme.Accent : Color.FromArgb(150, UiTheme.Accent)))
                    g.FillEllipse(dotBrush, LogicalToDeviceUnits(2), top + (rowH - dot) / 2f, dot, dot);
                int textLeft = LogicalToDeviceUnits(16);
                var nameRect = new Rectangle(textLeft, top, Math.Max(1, Width - textLeft - LogicalToDeviceUnits(130)), rowH);
                MonoText.Draw(g, d.Model, nameRect, 9f, UiWeight.SemiBold, UiTheme.Text, ContentAlignment.MiddleLeft);
                var endRect = new Rectangle(Width / 2, top, Math.Max(1, Width - Width / 2), rowH);
                MonoText.Draw(g, d.Endpoint, endRect, 8.25f, UiWeight.Regular, UiTheme.Muted, ContentAlignment.MiddleRight);
            }
            return;
        }
        if (!_skeleton) return;
        int rows = Math.Max(1, Height / Math.Max(1, rowH));
        using var hairline = new Pen(UiTheme.HairlineOpaque);
        float shimmer = 0.5f + 0.5f * (float)Math.Sin(_phase);
        Color bar = Blend(UiTheme.Lifted, UiTheme.SurfaceAlt, 0.25f + 0.35f * shimmer);
        g.DrawLine(hairline, 0, 0, Width, 0);
        for (int i = 0; i < rows; ++i)
        {
            int top = i * rowH;
            g.DrawLine(hairline, 0, top + rowH - 1, Width, top + rowH - 1);
            int barH = LogicalToDeviceUnits(11);
            int y = top + (rowH - barH) / 2;
            float leftW = Width * (i == 0 ? 0.38f : 0.31f);
            float rightW = Width * (i == 0 ? 0.20f : 0.25f);
            using var brush = new SolidBrush(bar);
            using (var path = UiTheme.RoundedPath(new RectangleF(0, y, leftW, barH), barH / 2f)) g.FillPath(brush, path);
            using (var path = UiTheme.RoundedPath(new RectangleF(Width - rightW, y, rightW, barH), barH / 2f)) g.FillPath(brush, path);
        }
    }

    private static Color Blend(Color a, Color b, float t) => Color.FromArgb(
        (int)(a.R + (b.R - a.R) * t), (int)(a.G + (b.G - a.G) * t), (int)(a.B + (b.B - a.B) * t));

    protected override void Dispose(bool disposing)
    {
        if (disposing) _timer.Dispose();
        base.Dispose(disposing);
    }
}

internal sealed class UpgradeStageRail : Control
{
    private string[] _labels = ["01 Version check", "02 Transfer APK", "03 Device SHA-256", "04 Install & launch"];
    private int _stage;
    private int _percent;
    private bool _finished;

    public UpgradeStageRail()
    {
        Height = 30;
        SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer |
                 ControlStyles.ResizeRedraw | ControlStyles.SupportsTransparentBackColor, true);
        BackColor = Color.Transparent;
    }

    public void SetLabels(params string[] labels)
    {
        if (labels.Length == 4) _labels = labels;
        Invalidate();
    }

    [Browsable(false)]
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public int Stage { get => _stage; set { _stage = Math.Clamp(value, 0, 3); Invalidate(); } }
    [Browsable(false)]
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public int Percent { get => _percent; set { _percent = Math.Clamp(value, 0, 100); Invalidate(); } }
    [Browsable(false)]
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public bool Finished { get => _finished; set { _finished = value; Invalidate(); } }

    protected override void OnPaint(PaintEventArgs e)
    {
        base.OnPaint(e);
        var g = e.Graphics;
        g.Clear(Parent?.BackColor ?? UiTheme.Surface);
        g.SmoothingMode = SmoothingMode.AntiAlias;
        const float fontSize = 8.25f;
        int node = LogicalToDeviceUnits(16);
        int gapNode = LogicalToDeviceUnits(7);
        int y = Height / 2;
        float[] widths = new float[4];
        for (int i = 0; i < 4; ++i)
        {
            string label = _labels[i] + (i == _stage && !_finished && _percent > 0 ? $" {_percent}%" : "");
            widths[i] = node + gapNode + MonoText.Measure(label, fontSize, i == _stage ? UiWeight.SemiBold : UiWeight.Medium).Width;
        }
        float connector = Math.Max(LogicalToDeviceUnits(8), (Width - widths.Sum()) / 3f);
        float total = widths.Sum() + connector * 3;
        float x = Math.Max(0, (Width - total) / 2f);
        using var linePen = new Pen(UiTheme.HairlineOpaque);
        for (int i = 0; i < 4; ++i)
        {
            bool complete = _finished || i < _stage;
            bool active = !_finished && i == _stage;
            float nodeX = x + node / 2f;
            if (complete)
            {
                var circle = new RectangleF(nodeX - node / 2f, y - node / 2f, node, node);
                using (var brush = new SolidBrush(UiTheme.Success)) g.FillEllipse(brush, circle);
                using var pen = new Pen(UiTheme.OnStatus, Math.Max(1.4f, 1.6f * DeviceDpi / 96f)) { StartCap = LineCap.Round, EndCap = LineCap.Round, LineJoin = LineJoin.Round };
                g.DrawLines(pen,
                [
                    new PointF(circle.X + node * 0.26f, circle.Y + node * 0.52f),
                    new PointF(circle.X + node * 0.43f, circle.Y + node * 0.68f),
                    new PointF(circle.X + node * 0.75f, circle.Y + node * 0.34f)
                ]);
            }
            else if (active)
            {
                using var pen = new Pen(UiTheme.Accent, Math.Max(1.6f, 1.8f * DeviceDpi / 96f));
                g.DrawEllipse(pen, nodeX - node / 2f, y - node / 2f, node, node);
                float dot = LogicalToDeviceUnits(6);
                using var dotBrush = new SolidBrush(UiTheme.Accent);
                g.FillEllipse(dotBrush, nodeX - dot / 2f, y - dot / 2f, dot, dot);
            }
            else
            {
                using var pen = new Pen(UiTheme.Dim, Math.Max(1.2f, 1.4f * DeviceDpi / 96f));
                g.DrawEllipse(pen, nodeX - node / 2f, y - node / 2f, node, node);
            }
            string label = _labels[i] + (i == _stage && !_finished && _percent > 0 ? $" {_percent}%" : "");
            var textRect = new Rectangle((int)(x + node + gapNode), 0, Math.Max(1, Width - (int)(x + node + gapNode)), Height);
            MonoText.Draw(g, label, textRect, fontSize, active ? UiWeight.SemiBold : UiWeight.Medium,
                complete ? UiTheme.Muted : active ? UiTheme.Text : UiTheme.Dim, ContentAlignment.MiddleLeft);
            if (i == _stage && !_finished && _percent > 0)
            {
                // Overdraw the percentage in copper.
                string baseLabel = _labels[i];
                int baseWidth = MonoText.Measure(baseLabel, fontSize, UiWeight.SemiBold).Width;
                var pctRect = new Rectangle((int)(x + node + gapNode) + baseWidth + LogicalToDeviceUnits(5), 0, LogicalToDeviceUnits(48), Height);
                MonoText.Draw(g, $"{_percent}%", pctRect, fontSize, UiWeight.SemiBold, UiTheme.Accent, ContentAlignment.MiddleLeft);
            }
            if (i < 3) g.DrawLine(linePen, x + widths[i] + LogicalToDeviceUnits(4), y, x + widths[i] + connector - LogicalToDeviceUnits(4), y);
            x += widths[i] + connector;
        }
    }
}

internal sealed class EmptyStateArt : Control
{
    public EmptyStateArt()
    {
        SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer |
                 ControlStyles.ResizeRedraw | ControlStyles.SupportsTransparentBackColor, true);
        BackColor = Color.Transparent;
        Size = new Size(84, 52);
        TabStop = false;
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        base.OnPaint(e);
        var g = e.Graphics;
        g.SmoothingMode = SmoothingMode.AntiAlias;
        float w = Width, h = Height, cx = w / 2f, cy = h / 2f;
        using var pen = new Pen(UiTheme.Dim, Math.Max(1.4f, 1.6f * DeviceDpi / 96f)) { StartCap = LineCap.Round, EndCap = LineCap.Round, LineJoin = LineJoin.Round };
        using var soft = new Pen(UiTheme.HairlineStrongOpaque, Math.Max(1.2f, 1.4f * DeviceDpi / 96f)) { StartCap = LineCap.Round, EndCap = LineCap.Round };
        var phone = new RectangleF(cx - 11, cy - 17, 22, 34);
        using (var path = UiTheme.RoundedPath(phone, 5)) g.DrawPath(pen, path);
        using (var dot = new SolidBrush(UiTheme.Dim)) g.FillEllipse(dot, cx - 1.5f, phone.Bottom - 6.5f, 3, 3);
        for (int i = 1; i <= 2; ++i)
        {
            float rx = 15 + i * 9, ry = 14 + i * 7;
            g.DrawArc(soft, cx - rx, cy - ry, rx * 2, ry * 2, -42, 84);
            g.DrawArc(soft, cx - rx, cy - ry, rx * 2, ry * 2, 138, 84);
        }
    }
}

internal sealed class Toast : Control
{
    private readonly System.Windows.Forms.Timer _timer = new() { Interval = 2600 };
    private Form? _owner;
    private Color _dot = UiTheme.Accent;

    public Toast()
    {
        SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer |
                 ControlStyles.ResizeRedraw, true);
        Visible = false;
        TabStop = false;
        _timer.Tick += (_, _) => { _timer.Stop(); Visible = false; };
    }

    public void ShowToast(Form owner, string text, Color? dot = null)
    {
        _owner = owner;
        Text = text;
        _dot = dot ?? UiTheme.Accent;
        Size = GetPreferredSize(Size.Empty);
        if (Parent is null) owner.Controls.Add(this);
        Reposition();
        Visible = true;
        BringToFront();
        _timer.Stop();
        _timer.Start();
        Invalidate();
    }

    public void Reposition()
    {
        if (_owner is null) return;
        int footer = DeviceDpi * 56 / 96;
        int x = Math.Max(0, (_owner.ClientSize.Width - Width) / 2);
        int y = Math.Max(0, _owner.ClientSize.Height - footer - Height - LogicalToDeviceUnits(12));
        Location = new Point(x, y);
    }

    public override Size GetPreferredSize(Size proposedSize)
    {
        var text = MixedText.Measure(Text, 9f, UiWeight.Regular);
        return new Size(text.Width + LogicalToDeviceUnits(48), Math.Max(LogicalToDeviceUnits(34), text.Height + LogicalToDeviceUnits(14)));
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        var g = e.Graphics;
        g.SmoothingMode = SmoothingMode.AntiAlias;
        var rect = new RectangleF(0, 0, Width - 1, Height - 1);
        using var path = UiTheme.RoundedPath(rect, rect.Height / 2f);
        using (var fill = new SolidBrush(UiTheme.Lifted)) g.FillPath(fill, path);
        using (var edge = new Pen(UiTheme.HairlineStrongOpaque, 1f)) g.DrawPath(edge, path);
        float dot = LogicalToDeviceUnits(6);
        using (var dotBrush = new SolidBrush(_dot)) g.FillEllipse(dotBrush, LogicalToDeviceUnits(15), (Height - dot) / 2f, dot, dot);
        var textRect = new Rectangle(LogicalToDeviceUnits(28), 0, Math.Max(1, Width - LogicalToDeviceUnits(40)), Height);
        MixedText.Draw(g, Text, textRect, 9f, UiWeight.Regular, UiTheme.Text, ContentAlignment.MiddleLeft);
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing) _timer.Dispose();
        base.Dispose(disposing);
    }
}

// Rounded dark input field hosting a borderless TextBox.
internal sealed class InputField : Control
{
    public TextBox Box { get; }

    public InputField()
    {
        SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer |
                 ControlStyles.ResizeRedraw | ControlStyles.Selectable, true);
        BackColor = UiTheme.SurfaceAlt;
        Box = new TextBox
        {
            BorderStyle = BorderStyle.None,
            BackColor = UiTheme.SurfaceAlt,
            ForeColor = UiTheme.Text,
            Font = UiFont.Mono(9.5f, UiWeight.Regular)
        };
        Height = 40;
        Controls.Add(Box);
        Box.GotFocus += (_, _) => Invalidate();
        Box.LostFocus += (_, _) => Invalidate();
        Click += (_, _) => Box.Focus();
    }

    protected override void OnResize(EventArgs e)
    {
        base.OnResize(e);
        int pad = LogicalToDeviceUnits(11);
        Box.Location = new Point(pad, Math.Max(0, (Height - Box.PreferredHeight) / 2));
        Box.Width = Math.Max(10, Width - pad * 2);
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        var g = e.Graphics;
        g.Clear(Parent?.BackColor ?? UiTheme.Canvas);
        g.SmoothingMode = SmoothingMode.AntiAlias;
        bool focused = Box.Focused;
        if (focused)
        {
            using var halo = UiTheme.RoundedPath(new RectangleF(0, 0, Width - 1, Height - 1), LogicalToDeviceUnits(12));
            using var haloBrush = new SolidBrush(Color.FromArgb(34, UiTheme.Accent));
            g.FillPath(haloBrush, halo);
        }
        var rect = new Rectangle(LogicalToDeviceUnits(2), LogicalToDeviceUnits(2), Width - LogicalToDeviceUnits(5), Height - LogicalToDeviceUnits(5));
        using var path = UiTheme.RoundedPath(rect, LogicalToDeviceUnits(10));
        using var fill = new SolidBrush(UiTheme.SurfaceAlt);
        using var edge = new Pen(focused ? UiTheme.Accent : UiTheme.BorderStrong, Math.Max(1f, DeviceDpi / 96f));
        g.FillPath(fill, path);
        g.DrawPath(edge, path);
    }
}

internal enum DialogTone
{
    Accent,
    Success,
    Warning,
    Danger
}

internal sealed class DialogIconDisc : Control
{
    private readonly DialogTone _tone;
    private readonly UiIcon _icon;

    public DialogIconDisc(DialogTone tone, UiIcon icon)
    {
        _tone = tone;
        _icon = icon;
        SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer |
                 ControlStyles.ResizeRedraw | ControlStyles.SupportsTransparentBackColor, true);
        BackColor = Color.Transparent;
        Size = new Size(32, 32);
        TabStop = false;
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        var g = e.Graphics;
        g.SmoothingMode = SmoothingMode.AntiAlias;
        Color ink, wash;
        switch (_tone)
        {
            case DialogTone.Success: ink = UiTheme.Success; wash = UiTheme.SuccessWash; break;
            case DialogTone.Warning: ink = UiTheme.Warning; wash = UiTheme.WarningWash; break;
            case DialogTone.Danger: ink = UiTheme.Danger; wash = UiTheme.DangerWash; break;
            default: ink = UiTheme.Accent; wash = UiTheme.CopperWash; break;
        }
        var circle = new RectangleF(0, 0, Width - 1, Height - 1);
        using (var fill = new SolidBrush(wash)) g.FillEllipse(fill, circle);
        using (var edge = new Pen(Color.FromArgb(64, ink), Math.Max(1f, DeviceDpi / 96f))) g.DrawEllipse(edge, circle);
        float side = Math.Min(Width, Height) * 0.52f;
        IconPainter.Draw(g, _icon, new RectangleF((Width - side) / 2f, (Height - side) / 2f, side, side), ink, 1.8f);
    }
}

// Borderless dark modal replacing the stock Windows MessageBox look.
internal sealed class UiDialog : Form
{
    [DllImport("user32.dll")]
    private static extern bool ReleaseCapture();
    [DllImport("user32.dll")]
    private static extern IntPtr SendMessage(IntPtr hWnd, int msg, IntPtr wParam, IntPtr lParam);

    private static readonly Color DialogSurface = Color.FromArgb(20, 22, 26);
    private Button? _accept;

    private UiDialog(string title, DialogTone tone, UiIcon icon, string message,
        IReadOnlyList<string>? facts, IReadOnlyList<(string Left, string Right)>? pairs,
        string? hint, bool hintDanger, string? primaryText, string? secondaryText, bool destructive, bool cancelDefault)
    {
        Text = title;
        FormBorderStyle = FormBorderStyle.None;
        ShowInTaskbar = false;
        StartPosition = FormStartPosition.Manual;
        AutoScaleMode = AutoScaleMode.Dpi;
        AutoScaleDimensions = new SizeF(96, 96);
        DoubleBuffered = true;
        KeyPreview = true;
        BackColor = DialogSurface;
        ForeColor = UiTheme.Text;
        Font = UiFont.Latin(9.75f, UiWeight.Regular);
        Padding = new Padding(0);

        int Px(int value) => LogicalToDeviceUnits(value);
        int width = Px(460);
        int pad = Px(22);
        int inner = width - pad * 2;

        var table = new TableLayoutPanel
        {
            ColumnCount = 1, RowCount = 0, AutoSize = true, AutoSizeMode = AutoSizeMode.GrowAndShrink,
            BackColor = DialogSurface, Margin = new Padding(0), Padding = new Padding(0), Location = new Point(pad, pad), Width = inner
        };
        table.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, inner));

        // Header: icon disc + title.
        var header = new TableLayoutPanel
        {
            ColumnCount = 2, RowCount = 1, AutoSize = true, AutoSizeMode = AutoSizeMode.GrowAndShrink,
            BackColor = DialogSurface, Margin = new Padding(0, 0, 0, 0), Dock = DockStyle.Fill
        };
        header.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, Px(42)));
        header.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        header.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        var disc = new DialogIconDisc(tone, icon) { Anchor = AnchorStyles.Left, Margin = new Padding(0) };
        var titleLabel = new Label
        {
            Text = title, AutoSize = true, ForeColor = UiTheme.Text, BackColor = Color.Transparent,
            Font = UiFont.ForText(title, 12.5f, UiWeight.SemiBold), Margin = new Padding(0, Px(5), 0, 0), Anchor = AnchorStyles.Left
        };
        header.Controls.Add(disc, 0, 0);
        header.Controls.Add(titleLabel, 1, 0);
        AddRow(table, header, new Padding(0, 0, 0, 0));

        // Body copy.
        var body = new Label
        {
            Text = message, AutoSize = true, MaximumSize = new Size(inner, 0), ForeColor = UiTheme.Muted,
            BackColor = Color.Transparent, Font = UiFont.ForText(message, 9.75f, UiWeight.Regular),
            Margin = new Padding(0, Px(12), 0, 0)
        };
        AddRow(table, body, new Padding(0, 0, 0, 0), DockStyle.Fill);

        // Device facts strip.
        if ((facts is { Count: > 0 }) || (pairs is { Count: > 0 }))
        {
            var strip = new SurfacePanel
            {
                Alternate = true, CornerRadius = 10, Padding = new Padding(Px(13), Px(9), Px(13), Px(9)),
                Margin = new Padding(0, Px(12), 0, 0), Dock = DockStyle.Fill
            };
            var factTable = new TableLayoutPanel
            {
                ColumnCount = 2, RowCount = 0, AutoSize = true, AutoSizeMode = AutoSizeMode.GrowAndShrink,
                BackColor = UiTheme.SurfaceAlt, Margin = new Padding(0), Dock = DockStyle.Fill
            };
            factTable.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
            factTable.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
            if (facts is not null)
            {
                foreach (var line in facts)
                {
                    int row = factTable.RowCount++;
                    factTable.RowStyles.Add(new RowStyle(SizeType.AutoSize));
                    var label = new Label
                    {
                        Text = line, AutoSize = true, ForeColor = UiTheme.Text, BackColor = Color.Transparent,
                        Font = UiFont.ForText(line, 9.5f, UiWeight.Medium), Margin = new Padding(0, Px(1), 0, Px(1))
                    };
                    factTable.Controls.Add(label, 0, row);
                    factTable.SetColumnSpan(label, 2);
                }
            }
            if (pairs is not null)
            {
                foreach (var (left, right) in pairs)
                {
                    int row = factTable.RowCount++;
                    factTable.RowStyles.Add(new RowStyle(SizeType.AutoSize));
                    var leftLabel = new Label
                    {
                        Text = left, AutoSize = true, ForeColor = UiTheme.Text, BackColor = Color.Transparent,
                        Font = UiFont.ForText(left, 9.5f, UiWeight.Medium), Margin = new Padding(0, Px(1), Px(8), Px(1))
                    };
                    var rightLabel = new MonoLabel
                    {
                        Text = right, SizePt = 8.5f, Weight = UiWeight.Medium, Tracking = 0f, ForeColor = UiTheme.Muted,
                        Margin = new Padding(0, Px(2), 0, Px(1)), Anchor = AnchorStyles.Right
                    };
                    factTable.Controls.Add(leftLabel, 0, row);
                    factTable.Controls.Add(rightLabel, 1, row);
                }
            }
            strip.Controls.Add(factTable);
            AddRow(table, strip, new Padding(0, 0, 0, 0), DockStyle.Fill);
        }

        // Optional hint line with alert glyph.
        if (!string.IsNullOrEmpty(hint))
        {
            Color hintColor = hintDanger ? UiTheme.Danger : UiTheme.Warning;
            var hintRow = new TableLayoutPanel
            {
                ColumnCount = 2, RowCount = 1, AutoSize = true, AutoSizeMode = AutoSizeMode.GrowAndShrink,
                BackColor = DialogSurface, Margin = new Padding(0, Px(12), 0, 0), Dock = DockStyle.Fill
            };
            hintRow.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, Px(22)));
            hintRow.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
            hintRow.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            var glyph = new GlyphIcon { Icon = UiIcon.AlertTriangle, IconColor = hintColor, Size = new Size(Px(16), Px(16)), Anchor = AnchorStyles.Left, Margin = new Padding(0, Px(2), 0, 0) };
            var hintLabel = new Label
            {
                Text = hint, AutoSize = true, MaximumSize = new Size(inner - Px(22), 0), ForeColor = hintColor,
                BackColor = Color.Transparent, Font = UiFont.ForText(hint, 9.25f, UiWeight.Medium), Margin = new Padding(0)
            };
            hintRow.Controls.Add(glyph, 0, 0);
            hintRow.Controls.Add(hintLabel, 1, 0);
            AddRow(table, hintRow, new Padding(0, 0, 0, 0), DockStyle.Fill);
        }

        // Footer actions.
        var buttons = new FlowLayoutPanel
        {
            FlowDirection = FlowDirection.RightToLeft, WrapContents = false, AutoSize = true,
            AutoSizeMode = AutoSizeMode.GrowAndShrink, BackColor = DialogSurface, Margin = new Padding(0, Px(18), 0, 0),
            Dock = DockStyle.Fill
        };
        if (primaryText is not null)
        {
            var primary = new FluentButton
            {
                Text = primaryText, AutoSize = true, Variant = destructive ? ButtonVariant.Destructive : ButtonVariant.Primary,
                FontSize = 9.75f, MinimumSize = new Size(Px(96), Px(38)), Margin = new Padding(Px(8), 0, 0, 0),
                Icon = destructive ? UiIcon.Trash : UiIcon.None
            };
            primary.Click += (_, _) => { DialogResult = DialogResult.OK; Close(); };
            buttons.Controls.Add(primary);
            _accept = primary;
        }
        if (secondaryText is not null)
        {
            var secondary = new FluentButton
            {
                Text = secondaryText, AutoSize = true, Variant = ButtonVariant.Secondary, FontSize = 9.5f,
                MinimumSize = new Size(Px(84), Px(38)), Margin = new Padding(0), DialogResult = DialogResult.Cancel
            };
            secondary.Click += (_, _) => { DialogResult = DialogResult.Cancel; Close(); };
            buttons.Controls.Add(secondary);
            if (secondaryText == primaryText || cancelDefault || primaryText is null)
                _cancel = secondary;
            else if (_accept is null)
                _accept = secondary;
        }
        AddRow(table, buttons, new Padding(0, 0, 0, 0), DockStyle.Fill);

        Controls.Add(table);
        int height = pad * 2 + table.PreferredSize.Height;
        ClientSize = new Size(width, height);
        table.PerformLayout();
        height = pad * 2 + table.PreferredSize.Height;
        if (height != ClientSize.Height) ClientSize = new Size(width, height);

        AcceptButton = cancelDefault ? _cancel ?? _accept : _accept;
        CancelButton = _cancel ?? _accept;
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
        body.MouseDown += Drag;
        titleLabel.MouseDown += Drag;

        Shown += (_, _) =>
        {
            if (Owner is Form ownerForm && ownerForm.Visible)
            {
                var area = ownerForm.WindowState == FormWindowState.Normal
                    ? ownerForm.Bounds
                    : Screen.FromControl(ownerForm).WorkingArea;
                int x = area.Left + Math.Max(0, (area.Width - Width) / 2);
                int y = area.Top + Math.Max(0, (area.Height - Height) / 2);
                Location = new Point(x, y);
            }
            else
            {
                var screen = Screen.FromPoint(Cursor.Position).WorkingArea;
                Location = new Point(screen.Left + Math.Max(0, (screen.Width - Width) / 2), screen.Top + Math.Max(0, (screen.Height - Height) / 2));
            }
            if (_accept is not null && !_accept.DialogResult.Equals(DialogResult.Cancel)) _accept.Focus();
            else if (CancelButton is Button cancel) cancel.Focus();
        };
    }

    private Button? _cancel;

    private static void AddRow(TableLayoutPanel table, Control control, Padding margin, DockStyle dock = DockStyle.None)
    {
        int row = table.RowCount++;
        table.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        control.Margin = margin;
        if (dock != DockStyle.None) control.Dock = dock;
        table.Controls.Add(control, 0, row);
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
        g.SmoothingMode = SmoothingMode.AntiAlias;
        var rect = new RectangleF(0.5f, 0.5f, Width - 1.5f, Height - 1.5f);
        using var path = UiTheme.RoundedPath(rect, LogicalToDeviceUnits(18));
        using var edge = new Pen(UiTheme.HairlineStrongOpaque, Math.Max(1f, DeviceDpi / 96f));
        g.DrawPath(edge, path);
    }

    public static void Show(IWin32Window? owner, string title, string message, DialogTone tone = DialogTone.Accent)
    {
        string close = L("关闭", "Close");
        using var dialog = new UiDialog(title, tone, tone switch
        {
            DialogTone.Warning => UiIcon.AlertTriangle,
            DialogTone.Danger => UiIcon.XCircle,
            DialogTone.Success => UiIcon.CheckCircle,
            _ => UiIcon.FileText
        }, message, null, null, null, false, close, null, false, false);
        dialog.ShowDialog(owner);
    }

    public static bool Confirm(IWin32Window? owner, string title, string message, string primaryText, string secondaryText,
        bool destructive, DialogTone tone, IReadOnlyList<string>? facts = null, IReadOnlyList<(string Left, string Right)>? pairs = null,
        string? hint = null, bool hintDanger = false)
    {
        using var dialog = new UiDialog(title, tone, destructive ? UiIcon.Trash : tone == DialogTone.Warning ? UiIcon.AlertTriangle : UiIcon.CheckCircle,
            message, facts, pairs, hint, hintDanger, primaryText, secondaryText, destructive, true);
        return dialog.ShowDialog(owner) == DialogResult.OK;
    }
}
