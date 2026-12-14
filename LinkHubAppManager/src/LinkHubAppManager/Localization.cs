using System.Globalization;
using System.Reflection;
using System.Text.Json;

namespace LinkHubAppManager;

public static class L10n
{
    public const string ProductName = "LinkHub App Manager";
    private static readonly Dictionary<string, string> English = LoadEnglish();
    private static CultureInfo _systemUi = CultureInfo.CurrentUICulture;
    private static CultureInfo _systemFormat = CultureInfo.CurrentCulture;
    public static string Preference { get; private set; } = "system";
    public static bool IsChinese { get; private set; } = _systemUi.TwoLetterISOLanguageName == "zh";
    public static IReadOnlyDictionary<string, string> EnglishTexts => English;
    public static string? Source(string text) => English.ContainsKey(text) ? text : English.FirstOrDefault(pair => pair.Value == text).Key;
    private static Dictionary<string, string> LoadEnglish()
    {
        using var stream = Assembly.GetExecutingAssembly().GetManifestResourceStream("LinkHubAppManager.English.json")!;
        return JsonSerializer.Deserialize<Dictionary<string, string>>(stream) ?? [];
    }
    public static void Initialize(string preference, CultureInfo? systemUi = null, CultureInfo? systemFormat = null)
    {
        _systemUi = systemUi ?? CultureInfo.CurrentUICulture;
        _systemFormat = systemFormat ?? CultureInfo.CurrentCulture;
        Select(preference);
    }
    public static string Resolve(string preference, CultureInfo system) => preference switch
    {
        "zh-CN" => "zh-CN",
        "en" => "en",
        _ => system.TwoLetterISOLanguageName.Equals("zh", StringComparison.OrdinalIgnoreCase) ? "zh-CN" : "en"
    };
    public static void Select(string preference)
    {
        Preference = preference is "zh-CN" or "en" ? preference : "system";
        IsChinese = Resolve(Preference, _systemUi) == "zh-CN";
        var ui = CultureInfo.GetCultureInfo(IsChinese ? "zh-CN" : "en-US");
        var format = Preference == "system" ? _systemFormat : ui;
        CultureInfo.CurrentUICulture = ui; CultureInfo.DefaultThreadCurrentUICulture = ui;
        CultureInfo.CurrentCulture = format; CultureInfo.DefaultThreadCurrentCulture = format;
    }
    public static string T(string chinese) => IsChinese ? chinese : English.GetValueOrDefault(chinese, chinese);
    public static string F(string chinese, params object?[] args) => string.Format(CultureInfo.CurrentCulture, T(chinese), args);
}

public sealed class UserSettings
{
    public string Language { get; set; } = "system";
    public string ScreenshotDirectory { get; set; } = "";
    public string EffectiveScreenshotDirectory => string.IsNullOrWhiteSpace(ScreenshotDirectory)
        ? Path.Combine(AppContext.BaseDirectory, "Screenshots")
        : ScreenshotDirectory;
    public static UserSettings Load(string directory)
    {
        try { return JsonSerializer.Deserialize<UserSettings>(File.ReadAllText(Path.Combine(directory, "settings.json"))) ?? new(); }
        catch { return new(); }
    }
    public void Save(string directory)
    {
        Directory.CreateDirectory(directory);
        var target = Path.Combine(directory, "settings.json");
        var temp = target + "." + Guid.NewGuid().ToString("N") + ".tmp";
        try { File.WriteAllText(temp, JsonSerializer.Serialize(this, new JsonSerializerOptions { WriteIndented = true })); File.Move(temp, target, true); }
        finally { if (File.Exists(temp)) File.Delete(temp); }
    }
}
