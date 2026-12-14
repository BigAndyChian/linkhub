using System.Reflection;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;

namespace LinkHubAppManager;

public sealed class MetadataStore
{
    private static readonly JsonSerializerOptions Json = new() { WriteIndented = true, PropertyNameCaseInsensitive = true };
    private readonly Dictionary<string, AppInfo> _catalog;
    private readonly Dictionary<string, UserNote> _notes;
    private readonly Dictionary<string, string> _labels;
    private readonly object _gate = new();
    private readonly HashSet<string> _unbacked = [];
    public string DirectoryPath { get; }
    public string Warning { get; private set; } = "";
    public MetadataStore(string directory)
    {
        DirectoryPath = directory;
        using var stream = Assembly.GetExecutingAssembly().GetManifestResourceStream("LinkHubAppManager.app-catalog.json")!;
        _catalog = JsonSerializer.Deserialize<Dictionary<string, AppInfo>>(stream, Json) ?? [];
        _notes = Load<UserNote>("descriptions.json");
        _labels = Load<string>("labels.json");
    }
    public static string FindDataDirectory()
    {
        string folder = Path.Combine(AppContext.BaseDirectory, "Data");
        try
        {
            Directory.CreateDirectory(folder);
            string probe = Path.Combine(folder, ".write-" + Guid.NewGuid().ToString("N"));
            File.WriteAllText(probe, ""); File.Delete(probe);
            return folder;
        }
        catch { return Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "LinkHubAppManager"); }
    }
    private Dictionary<string, T> Load<T>(string name)
    {
        string file = Path.Combine(DirectoryPath, name);
        if (!File.Exists(file)) return [];
        try { return JsonSerializer.Deserialize<Dictionary<string, T>>(File.ReadAllText(file), Json) ?? []; }
        catch (Exception ex)
        {
            Warning += L10n.F("无法读取 {0}：{1}。将先保留备份。\n", name, ex.Message);
            try { File.Copy(file, file + ".corrupt-" + DateTime.Now.ToString("yyyyMMdd-HHmmss"), true); }
            catch (Exception backup) { _unbacked.Add(name); Warning += L10n.T("备份失败：") + backup.Message + "\n"; }
            return [];
        }
    }
    public UserNote? Note(string package) => _notes.GetValueOrDefault(package);
    public void SetNote(string package, UserNote note)
    {
        if (string.IsNullOrWhiteSpace(note.Name) && string.IsNullOrWhiteSpace(note.Purpose)) _notes.Remove(package);
        else _notes[package] = note;
        SaveFile("descriptions.json", _notes);
    }
    public static string CacheKey(string fingerprint, AndroidApp app, string locale)
    {
        var data = "label-parser-v1|" + fingerprint + "|" + locale + "|" + app.Package + "|" + string.Join("|", app.Files.Select(f => $"{f.Path}:{f.Bytes}:{f.Modified}"));
        return Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(data)));
    }
    public bool HasLabel(string key) { lock (_gate) return _labels.ContainsKey(key); }
    public void SetLabel(string key, string label) { lock (_gate) _labels[key] = label; }
    public void SaveLabels() { lock (_gate) SaveFile("labels.json", _labels); }
    private void SaveFile<T>(string name, T data)
    {
        if (_unbacked.Contains(name)) throw new IOException(L10n.F("{0} 损坏且无法备份。为保留原文件，本次没有覆盖它。请先备份或修复该文件。", name));
        Directory.CreateDirectory(DirectoryPath);
        string target = Path.Combine(DirectoryPath, name), temp = target + "." + Guid.NewGuid().ToString("N") + ".tmp";
        try { File.WriteAllText(temp, JsonSerializer.Serialize(data, Json), new UTF8Encoding(false)); File.Move(temp, target, true); }
        finally { if (File.Exists(temp)) File.Delete(temp); }
    }
    public void Apply(AndroidApp app, string? key = null)
    {
        var known = Baseline(app);
        var note = Note(app.Package);
        string? label = null;
        lock (_gate) if (key is not null) _labels.TryGetValue(key, out label);
        app.Name = !string.IsNullOrWhiteSpace(note?.Name) ? note.Name : !string.IsNullOrWhiteSpace(label) ? label : known.Name;
        app.NameSource = !string.IsNullOrWhiteSpace(note?.Name) ? "自定义" : !string.IsNullOrWhiteSpace(label) ? "APK 标签" : known.Name == app.Package ? "包名" : "内置名称 / APK 目录";
        app.Purpose = !string.IsNullOrWhiteSpace(note?.Purpose) ? note.Purpose : known.Purpose;
    }
    private AppInfo Baseline(AndroidApp app)
    {
        if (_catalog.TryGetValue(app.Package, out var info)) return new(L10n.T(info.Name), L10n.T(info.Purpose));
        if (app.Package.StartsWith("com.android.internal.display.cutout.emulation."))
            return new(L10n.T("屏幕开孔模拟：") + app.Package.Split('.').Last(), L10n.T("开发者选项中的屏幕形状模拟资源覆盖"));
        if (app.Package.StartsWith("com.android.internal.systemui.navbar."))
            return new(L10n.T("导航样式：") + app.Package.Split('.').Last(), L10n.T("系统导航栏或手势导航资源覆盖"));
        if (app.Package.StartsWith("com.softwinner.theme."))
            return new(L10n.T("厂商主题：") + app.Package.Split('.').Last(), L10n.T("厂商颜色或图标形状主题资源覆盖"));
        if (app.Package.EndsWith(".config") || app.Package.EndsWith(".overlay")) return new(app.Package, L10n.T("系统配置资源覆盖包"));
        string? path = app.Files.FirstOrDefault()?.Path;
        string hint = path is not null && !path.StartsWith("/data/") ? Path.GetFileName(Path.GetDirectoryName(path))?.Split('@')[0] ?? app.Package : app.Package;
        return new(hint == "overlay" || hint == "framework" ? app.Package : hint, L10n.T("用途未知"));
    }
}
