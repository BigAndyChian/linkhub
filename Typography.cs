using System.Drawing.Text;
using System.Reflection;
using System.Runtime.InteropServices;

namespace LinkHubUpdater;

internal enum UiWeight
{
    Regular,
    Medium,
    SemiBold,
    Bold
}

internal static class UiFont
{
    private static readonly object Gate = new();
    private static bool _initialized;
    private static readonly Dictionary<UiWeight, FontFamily> LatinFamilies = new();
    private static readonly Dictionary<(string Script, UiWeight Weight), FontFamily> ScriptFamilies = new();
    private static readonly Dictionary<(string Key, float Size, UiWeight Weight), Font> Fonts = new();
    private static readonly List<IntPtr> Pinned = new();
    private static readonly List<IntPtr> GdiFontHandles = new();
    private static readonly List<PrivateFontCollection> Collections = new();
    private static FontFamily? _latinFallback;
    private static FontFamily? _monoFamily;

    [DllImport("gdi32.dll")]
    private static extern IntPtr AddFontMemResourceEx(IntPtr fontData, uint dataSize, IntPtr reserved, out uint fontCount);

    private static void EnsureInitialized()
    {
        if (_initialized) return;
        lock (Gate)
        {
            if (_initialized) return;
            try { LoadLatinFonts(); }
            catch (Exception ex) when (ex is IOException or ArgumentException or ExternalException) { }
            try { LoadMonoFont(); }
            catch (Exception ex) when (ex is IOException or ArgumentException or ExternalException) { }
            try { _latinFallback = new FontFamily("Segoe UI"); }
            catch (ArgumentException) { }
            _initialized = true;
        }
    }

    private static void LoadLatinFonts()
    {
        var assembly = typeof(UiFont).Assembly;
        var resourceNames = assembly.GetManifestResourceNames();
        (UiWeight Weight, string Suffix)[] faces =
        [
            (UiWeight.Regular, "Figtree-Regular.ttf"),
            (UiWeight.Medium, "Figtree-Medium.ttf"),
            (UiWeight.SemiBold, "Figtree-SemiBold.ttf"),
            (UiWeight.Bold, "Figtree-Bold.ttf")
        ];
        foreach (var (weight, suffix) in faces)
        {
            string? resource = resourceNames.FirstOrDefault(name => name.EndsWith(suffix, StringComparison.OrdinalIgnoreCase));
            if (resource is null) continue;
            using var stream = assembly.GetManifestResourceStream(resource);
            if (stream is null) continue;
            byte[] data = new byte[stream.Length];
            stream.ReadExactly(data);
            IntPtr memory = Marshal.AllocHGlobal(data.Length);
            Marshal.Copy(data, 0, memory, data.Length);
            Pinned.Add(memory);
            try
            {
                IntPtr handle = AddFontMemResourceEx(memory, (uint)data.Length, IntPtr.Zero, out uint _);
                if (handle != IntPtr.Zero) GdiFontHandles.Add(handle);
            }
            catch (DllNotFoundException) { }
            catch (EntryPointNotFoundException) { }
            var collection = new PrivateFontCollection();
            collection.AddMemoryFont(memory, data.Length);
            Collections.Add(collection);
            if (collection.Families.Length > 0) LatinFamilies[weight] = collection.Families[0];
        }
    }

    private static void LoadMonoFont()
    {
        var assembly = typeof(UiFont).Assembly;
        string? resource = assembly.GetManifestResourceNames()
            .FirstOrDefault(name => name.EndsWith("JetBrainsMono-Variable.ttf", StringComparison.OrdinalIgnoreCase));
        if (resource is null) return;
        using var stream = assembly.GetManifestResourceStream(resource);
        if (stream is null) return;
        byte[] data = new byte[stream.Length];
        stream.ReadExactly(data);
        IntPtr memory = Marshal.AllocHGlobal(data.Length);
        Marshal.Copy(data, 0, memory, data.Length);
        Pinned.Add(memory);
        try
        {
            IntPtr handle = AddFontMemResourceEx(memory, (uint)data.Length, IntPtr.Zero, out uint _);
            if (handle != IntPtr.Zero) GdiFontHandles.Add(handle);
        }
        catch (DllNotFoundException) { }
        catch (EntryPointNotFoundException) { }
        var collection = new PrivateFontCollection();
        collection.AddMemoryFont(memory, data.Length);
        Collections.Add(collection);
        if (collection.Families.Length > 0) _monoFamily = collection.Families[0];
    }

    public static bool ContainsCjk(string? text)
    {
        if (string.IsNullOrEmpty(text)) return false;
        foreach (char c in text)
            if (IsCjk(c)) return true;
        return false;
    }

    private static bool IsCjk(char c) =>
        (c >= 0x2E80 && c <= 0x9FFF) ||
        (c >= 0xAC00 && c <= 0xD7AF) ||
        (c >= 0xF900 && c <= 0xFAFF) ||
        (c >= 0xFF00 && c <= 0xFFEF);

    private static bool IsSymbol(char c) =>
        (c >= 0x2190 && c <= 0x21FF) ||
        (c >= 0x25A0 && c <= 0x27BF);

    public static bool NeedsFallback(string? text)
    {
        if (string.IsNullOrEmpty(text)) return false;
        foreach (char c in text)
            if (IsCjk(c) || IsSymbol(c)) return true;
        return false;
    }

    private static string ScriptFor(string? text, string? language = null)
    {
        string code = language ?? UiText.LanguageCode;
        if (!string.IsNullOrEmpty(text))
        {
            foreach (char c in text)
            {
                if ((c >= 0x3040 && c <= 0x30FF)) return "ja";
                if ((c >= 0xAC00 && c <= 0xD7AF) || (c >= 0x1100 && c <= 0x11FF)) return "kr";
            }
        }
        return code switch
        {
            "ja" => "ja",
            "kr" => "kr",
            "zh-tw" => "zh-tw",
            "zh-cn" => "zh-cn",
            _ => "zh-cn"
        };
    }

    private static FontFamily? FindScriptFamily(string script, UiWeight weight)
    {
        var key = (script, weight);
        if (ScriptFamilies.TryGetValue(key, out var cached)) return cached;
        string[] names = script switch
        {
            "zh-tw" => ["Microsoft JhengHei UI", "Microsoft JhengHei", "DengXian", "Microsoft YaHei UI"],
            "ja" => ["Yu Gothic UI", "Meiryo UI", "MS UI Gothic", "DengXian", "Microsoft YaHei UI"],
            "kr" => ["Malgun Gothic", "Gulim", "DengXian", "Microsoft YaHei UI"],
            _ => ["DengXian", "等线", "Microsoft YaHei UI", "Microsoft YaHei", "SimSun"]
        };
        FontFamily? family = null;
        foreach (string name in names)
        {
            try { family = new FontFamily(name); break; }
            catch (ArgumentException) { }
        }
        if (family is not null) ScriptFamilies[key] = family;
        return family;
    }

    private static Font CreateFont(FontFamily? family, string cacheKey, float size, UiWeight weight, bool cjk)
    {
        var key = (cacheKey, size, weight);
        if (Fonts.TryGetValue(key, out var cached)) return cached;
        bool bold = weight is UiWeight.SemiBold or UiWeight.Bold;
        Font font;
        if (family is null)
            font = new Font("Segoe UI", size, bold ? FontStyle.Bold : FontStyle.Regular);
        else
        {
            FontStyle style = FontStyle.Regular;
            try { if (bold && family.IsStyleAvailable(FontStyle.Bold)) style = FontStyle.Bold; }
            catch (ArgumentException) { }
            font = new Font(family, size, style);
        }
        Fonts[key] = font;
        return font;
    }

    private static FontFamily? LatinFamily(UiWeight weight)
    {
        if (LatinFamilies.TryGetValue(weight, out var family)) return family;
        foreach (var fallback in new[] { UiWeight.SemiBold, UiWeight.Regular, UiWeight.Medium, UiWeight.Bold })
            if (LatinFamilies.TryGetValue(fallback, out family)) return family;
        return _latinFallback;
    }

    public static Font Latin(float size, UiWeight weight = UiWeight.Regular)
    {
        EnsureInitialized();
        return CreateFont(LatinFamily(weight), "latin", size, weight, false);
    }

    public static Font Cjk(float size, UiWeight weight = UiWeight.Regular, string? language = null)
    {
        EnsureInitialized();
        string script = string.IsNullOrEmpty(language) ? ScriptFor(null, null) : ScriptFor(null, language);
        return CreateFont(FindScriptFamily(script, weight), "cjk-" + script, size, weight, true);
    }

    public static Font Mono(float size, UiWeight weight = UiWeight.Regular)
    {
        EnsureInitialized();
        var key = ("mono", size, weight);
        if (Fonts.TryGetValue(key, out var cached)) return cached;
        bool bold = weight is UiWeight.SemiBold or UiWeight.Bold;
        Font font;
        FontFamily? family = _monoFamily;
        if (family is null)
        {
            foreach (string name in new[] { "Cascadia Mono", "Consolas" })
            {
                try { family = new FontFamily(name); break; }
                catch (ArgumentException) { }
            }
        }
        if (family is null)
            font = new Font("Consolas", size, bold ? FontStyle.Bold : FontStyle.Regular);
        else
        {
            FontStyle style = FontStyle.Regular;
            try { if (bold && family.IsStyleAvailable(FontStyle.Bold)) style = FontStyle.Bold; }
            catch (ArgumentException) { }
            font = new Font(family, size, style);
        }
        Fonts[key] = font;
        return font;
    }

    public static string MonoFamilyName
    {
        get
        {
            EnsureInitialized();
            return _monoFamily?.Name ?? "Consolas";
        }
    }

    public static Font ForText(string? text, float size, UiWeight weight = UiWeight.Regular)
    {
        EnsureInitialized();
        if (!NeedsFallback(text)) return CreateFont(LatinFamily(weight), "latin", size, weight, false);
        string script = ScriptFor(text);
        return CreateFont(FindScriptFamily(script, weight), "cjk-" + script, size, weight, true);
    }

    internal static Font Failback(float size, UiWeight weight = UiWeight.Regular) => Latin(size, weight);
}

internal static class MixedText
{
    private const TextFormatFlags MeasureFlags = TextFormatFlags.SingleLine | TextFormatFlags.NoPrefix | TextFormatFlags.NoPadding;

    private static List<(string Text, Font Font)> Split(string text, float size, UiWeight weight)
    {
        var runs = new List<(string Text, Font Font)>();
        if (string.IsNullOrEmpty(text)) return runs;
        int start = 0;
        bool currentCjk = false;
        bool hasRun = false;
        for (int i = 0; i <= text.Length; ++i)
        {
            if (i == text.Length)
            {
                if (hasRun && i > start) runs.Add((text[start..i], Pick(text[start..i], currentCjk, size, weight)));
                break;
            }
            bool cjk = UiFont.NeedsFallback(text[i].ToString());
            if (!hasRun)
            {
                hasRun = true;
                currentCjk = cjk;
                start = i;
            }
            else if (cjk != currentCjk)
            {
                runs.Add((text[start..i], Pick(text[start..i], currentCjk, size, weight)));
                start = i;
                currentCjk = cjk;
            }
        }
        return runs;
    }

    private static Font Pick(string run, bool cjk, float size, UiWeight weight)
    {
        if (!cjk) return UiFont.Latin(size, weight);
        if (run.Any(c => c >= 0x3040 && c <= 0x30FF)) return UiFont.Cjk(size, weight, "ja");
        if (run.Any(c => (c >= 0xAC00 && c <= 0xD7AF) || (c >= 0x1100 && c <= 0x11FF))) return UiFont.Cjk(size, weight, "kr");
        return UiFont.Cjk(size, weight);
    }

    public static Size Measure(string? text, float size, UiWeight weight)
    {
        int width = 0, height = 0;
        foreach (var (run, font) in Split(text ?? "", size, weight))
        {
            Size measured = TextRenderer.MeasureText(run, font, new Size(int.MaxValue, int.MaxValue), MeasureFlags);
            width += measured.Width;
            height = Math.Max(height, measured.Height);
        }
        return new Size(width, height);
    }

    public static void Draw(Graphics graphics, string? text, Rectangle bounds, float size, UiWeight weight, Color color,
        ContentAlignment alignment = ContentAlignment.MiddleLeft)
    {
        var runs = Split(text ?? "", size, weight);
        if (runs.Count == 0) return;
        var measured = new List<(string Text, Font Font, int Width)>();
        int totalWidth = 0;
        foreach (var (run, font) in runs)
        {
            int width = TextRenderer.MeasureText(graphics, run, font, new Size(int.MaxValue, int.MaxValue), MeasureFlags).Width;
            measured.Add((run, font, width));
            totalWidth += width;
        }
        int x = alignment switch
        {
            ContentAlignment.MiddleCenter or ContentAlignment.TopCenter or ContentAlignment.BottomCenter
                => bounds.X + Math.Max(0, (bounds.Width - totalWidth) / 2),
            ContentAlignment.MiddleRight or ContentAlignment.TopRight or ContentAlignment.BottomRight
                => bounds.Right - totalWidth,
            _ => bounds.X
        };
        var flags = TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine | TextFormatFlags.NoPrefix |
                    TextFormatFlags.NoPadding | TextFormatFlags.Left | TextFormatFlags.EndEllipsis;
        foreach (var (run, font, width) in measured)
        {
            var rect = new Rectangle(x, bounds.Y, Math.Min(width + 3, Math.Max(1, bounds.Right - x)), bounds.Height);
            if (rect.Width <= 0 || x >= bounds.Right) break;
            TextRenderer.DrawText(graphics, run, font, rect, color, flags);
            x += width;
        }
    }
}

// Monospaced text (JetBrains Mono) with CJK fallback, optional letter tracking and alignment.
internal static class MonoText
{
    private const TextFormatFlags MeasureFlags = TextFormatFlags.SingleLine | TextFormatFlags.NoPrefix |
                                                 TextFormatFlags.NoPadding | TextFormatFlags.NoClipping;
    private const TextFormatFlags DrawFlags = MeasureFlags | TextFormatFlags.Left | TextFormatFlags.VerticalCenter;

    private static List<(string Text, Font Font, bool Mono)> Split(string? text, float size, UiWeight weight)
    {
        var runs = new List<(string, Font, bool)>();
        if (string.IsNullOrEmpty(text)) return runs;
        int start = 0;
        bool currentFallback = false;
        bool hasRun = false;
        for (int i = 0; i <= text.Length; ++i)
        {
            if (i == text.Length)
            {
                if (hasRun && i > start)
                    runs.Add((text[start..i], Pick(text[start..i], currentFallback, size, weight), !currentFallback));
                break;
            }
            bool fallback = UiFont.NeedsFallback(text[i].ToString());
            if (!hasRun)
            {
                hasRun = true;
                currentFallback = fallback;
                start = i;
            }
            else if (fallback != currentFallback)
            {
                runs.Add((text[start..i], Pick(text[start..i], currentFallback, size, weight), !currentFallback));
                start = i;
                currentFallback = fallback;
            }
        }
        return runs;
    }

    private static Font Pick(string run, bool fallback, float size, UiWeight weight)
    {
        if (!fallback) return UiFont.Mono(size, weight);
        if (run.Any(c => c >= 0x3040 && c <= 0x30FF)) return UiFont.Cjk(size, weight, "ja");
        if (run.Any(c => (c >= 0xAC00 && c <= 0xD7AF) || (c >= 0x1100 && c <= 0x11FF))) return UiFont.Cjk(size, weight, "kr");
        return UiFont.Cjk(size, weight);
    }

    private static int LineHeight(Font font)
    {
        return TextRenderer.MeasureText("Ag", font, new Size(int.MaxValue, int.MaxValue), MeasureFlags).Height;
    }

    public static Size Measure(string? text, float size, UiWeight weight = UiWeight.Regular, float tracking = 0f)
    {
        var runs = Split(text, size, weight);
        if (runs.Count == 0)
            return new Size(0, LineHeight(UiFont.Mono(size, weight)));
        double width = 0;
        int height = 0;
        foreach (var (run, font, mono) in runs)
        {
            if (mono)
            {
                if (tracking <= 0f)
                    width += TextRenderer.MeasureText(run, font, new Size(int.MaxValue, int.MaxValue), MeasureFlags).Width;
                else
                {
                    for (int i = 0; i < run.Length; ++i)
                    {
                        width += TextRenderer.MeasureText(run[i].ToString(), font, new Size(int.MaxValue, int.MaxValue), MeasureFlags).Width;
                        if (i < run.Length - 1) width += tracking;
                    }
                }
                height = Math.Max(height, LineHeight(font));
            }
            else
            {
                var measured = MixedText.Measure(run, size, weight);
                width += measured.Width;
                height = Math.Max(height, measured.Height);
            }
        }
        return new Size((int)Math.Ceiling(width), height);
    }

    public static void Draw(Graphics graphics, string? text, Rectangle bounds, float size, UiWeight weight, Color color,
        ContentAlignment alignment = ContentAlignment.MiddleLeft, float tracking = 0f)
    {
        if (string.IsNullOrEmpty(text)) return;
        var runs = Split(text, size, weight);
        if (runs.Count == 0) return;
        var measured = new List<(string Text, Font Font, bool Mono, float Width)>();
        float total = 0;
        foreach (var (run, font, mono) in runs)
        {
            float width;
            if (mono)
            {
                if (tracking <= 0f)
                    width = TextRenderer.MeasureText(graphics, run, font, new Size(int.MaxValue, int.MaxValue), MeasureFlags).Width;
                else
                {
                    width = 0;
                    for (int i = 0; i < run.Length; ++i)
                    {
                        width += TextRenderer.MeasureText(graphics, run[i].ToString(), font, new Size(int.MaxValue, int.MaxValue), MeasureFlags).Width;
                        if (i < run.Length - 1) width += tracking;
                    }
                }
            }
            else
            {
                width = MixedText.Measure(run, size, weight).Width;
                if (tracking > 0f) width += tracking;
            }
            measured.Add((run, font, mono, width));
            total += width;
        }
        float x = alignment switch
        {
            ContentAlignment.MiddleCenter or ContentAlignment.TopCenter or ContentAlignment.BottomCenter
                => bounds.X + Math.Max(0f, (bounds.Width - total) / 2f),
            ContentAlignment.MiddleRight or ContentAlignment.TopRight or ContentAlignment.BottomRight
                => bounds.Right - total,
            _ => bounds.X
        };
        foreach (var (run, font, mono, width) in measured)
        {
            if (x >= bounds.Right) break;
            int ix = (int)Math.Round(x);
            if (mono)
            {
                if (tracking <= 0f)
                {
                    var flags = DrawFlags | TextFormatFlags.EndEllipsis;
                    var rect = new Rectangle(ix, bounds.Y, Math.Min((int)Math.Ceiling(width) + 3, Math.Max(1, bounds.Right - ix)), bounds.Height);
                    TextRenderer.DrawText(graphics, run, font, rect, color, flags);
                    x += width;
                }
                else
                {
                    for (int i = 0; i < run.Length; ++i)
                    {
                        string glyph = run[i].ToString();
                        int glyphWidth = TextRenderer.MeasureText(graphics, glyph, font, new Size(int.MaxValue, int.MaxValue), MeasureFlags).Width;
                        int px = (int)Math.Round(x);
                        if (run[i] != ' ' && px < bounds.Right)
                        {
                            var rect = new Rectangle(px, bounds.Y, glyphWidth + 2, bounds.Height);
                            TextRenderer.DrawText(graphics, glyph, font, rect, color, DrawFlags);
                        }
                        x += glyphWidth + tracking;
                    }
                }
            }
            else
            {
                var rect = new Rectangle(ix, bounds.Y, Math.Min((int)Math.Ceiling(width) + 3, Math.Max(1, bounds.Right - ix)), bounds.Height);
                MixedText.Draw(graphics, run, rect, size, weight, color, ContentAlignment.MiddleLeft);
                x += width;
            }
        }
    }
}
