using System.Text;
using LinkHubAppManager;

L10n.Initialize("zh-CN", System.Globalization.CultureInfo.GetCultureInfo("zh-CN"));

int passed = 0;
void Check(bool value, string name) { if (!value) throw new Exception("FAILED: " + name); Console.WriteLine("PASS: " + name); passed++; }
void Reject(Action action, string name) { try { action(); } catch (ArgumentException) { Check(true, name); return; } throw new Exception("Not rejected: " + name); }

Check(AdbClient.Endpoint("192.0.2.1", 5555) == "192.0.2.1:5555", "IPv4 endpoint");
Check(AdbClient.Endpoint("[2001:db8::1]", 5555) == "[2001:db8::1]:5555", "IPv6 endpoint");
Check(AdbClient.Endpoint("android.local", 5555) == "android.local:5555", "hostname endpoint");
Reject(() => AdbClient.Endpoint("x; whoami", 5555), "endpoint shell injection rejected");
Reject(() => AdbClient.Endpoint("127.0.0.1", 0), "invalid port rejected");
Reject(() => AdbClient.ValidatePackage("com.a;reboot"), "package injection rejected");
AdbClient.ValidatePackage("com.DeviceTest"); AdbClient.ValidatePackage("android");
Check(AdbClient.Quote("a'b") == "'a'\\''b'", "remote shell quote");
var app = new AndroidApp { Package = "com.example" };
app.Files.Add(new("/base.apk", 1000000, 1)); app.Files.Add(new("/split.apk", 500000, 1));
Check(app.Bytes == 1500000 && app.SizeMB == 1.5, "base plus split size / decimal MB");
app.Files.Add(new("/missing.apk", -1, 1)); Check(app.Bytes is null, "missing file does not become zero");

foreach (bool utf8 in new[] { true, false })
{
    var xml = Xml(utf8, false);
    Check(AndroidResources.ApplicationLabel(xml).Text == "Label 中文", "binary XML literal label " + (utf8 ? "UTF8" : "UTF16"));
}
Check(AndroidResources.ApplicationLabel(Xml(true, true)).Resource == 0x7f010000, "binary XML resource label");
foreach (var mode in new[] { (false, false), (true, false), (false, true), (true, true) })
{
    var table = Table(mode.Item1, mode.Item2);
    Check(AndroidResources.ResolveString(table, 0x7f010000, "en-US") == "Real App", $"default excludes pseudo locale, compact={mode.Item1}, sparse={mode.Item2}");
    Check(AndroidResources.ResolveString(table, 0x7f010000, "zh-CN") == "中文应用", "preferred Chinese label");
    Check(AndroidResources.ResolveString(table, 0x7f010000, "en-XA") == "[Pseudo App]", "explicit pseudo locale accepted");
}
var dir = Path.Combine(Path.GetTempPath(), "linkhub-manager-checks-" + Guid.NewGuid().ToString("N"));
Directory.CreateDirectory(dir);
var store = new MetadataStore(dir);
store.SetNote("com.termux", new("My Terminal", "User note"));
var terminal = new AndroidApp { Package = "com.termux" }; new MetadataStore(dir).Apply(terminal);
Check(terminal.Name == "My Terminal" && terminal.Purpose == "User note", "custom metadata persists");
File.WriteAllText(Path.Combine(dir, "descriptions.json"), "broken json");
var repaired = new MetadataStore(dir);
Check(repaired.Warning.Length > 0 && Directory.EnumerateFiles(dir, "*.corrupt-*").Any(), "invalid notes backed up");
Check(L10n.Resolve("system", System.Globalization.CultureInfo.GetCultureInfo("zh-TW")) == "zh-CN", "Chinese system resolves to simplified Chinese");
Check(L10n.Resolve("system", System.Globalization.CultureInfo.GetCultureInfo("de-DE")) == "en", "other system languages fall back to English");
Check(L10n.Resolve("en", System.Globalization.CultureInfo.GetCultureInfo("zh-CN")) == "en", "explicit English overrides system");
L10n.Select("en");
Check(L10n.T("大小（MB）") == "Size (MB)", "short English size header");
Check(new AndroidApp { IsSystem = true }.Type == "System app", "row type switches to English");
var origin = new AndroidApp { NameSource = "APK 标签" };
Check(origin.NameSource == "APK label" && origin.NameSourceKey == "APK 标签", "name origin remains stable across language switch");
store.SetNote("com.termux", new("我的终端", "我的备注")); store.Apply(terminal);
Check(terminal.Name == "我的终端" && terminal.Purpose == "我的备注", "custom notes are not translated");
store.SetNote("com.termux", new("", "")); store.Apply(terminal);
Check(terminal.Purpose == "Android terminal and Linux command-line environment", "built-in purposes switch to English");
new UserSettings { Language = "en" }.Save(dir);
Check(UserSettings.Load(dir).Language == "en", "language preference persists");
Check(UserSettings.Load(Path.Combine(dir, "missing")).Language == "system", "first run follows system by default");
foreach (var pair in L10n.EnglishTexts)
    Check(System.Text.CompositeFormat.Parse(pair.Key).MinimumArgumentCount == System.Text.CompositeFormat.Parse(pair.Value).MinimumArgumentCount, "translation placeholders: " + pair.Key.Split('\n')[0]);
L10n.Select("zh-CN");
Check(L10n.T("大小（MB）") == "大小（MB）" && origin.NameSource == "APK 标签", "switch back to Chinese");
Console.WriteLine($"{passed} checks passed. Temporary metadata: {dir}");

static byte[] Pool(string[] strings, bool utf8 = true)
{
    using var data = new MemoryStream(); using var dw = new BinaryWriter(data);
    var offsets = new List<uint>();
    foreach (string value in strings)
    {
        offsets.Add((uint)data.Position);
        if (utf8) { byte[] encoded = Encoding.UTF8.GetBytes(value); dw.Write((byte)value.Length); dw.Write((byte)encoded.Length); dw.Write(encoded); dw.Write((byte)0); }
        else { dw.Write((ushort)value.Length); dw.Write(Encoding.Unicode.GetBytes(value)); dw.Write((ushort)0); }
    }
    while (data.Length % 4 != 0) dw.Write((byte)0);
    using var output = new MemoryStream(); using var w = new BinaryWriter(output);
    int start = 28 + offsets.Count * 4;
    w.Write((ushort)1); w.Write((ushort)28); w.Write((uint)(start + data.Length)); w.Write((uint)offsets.Count); w.Write(0u); w.Write(utf8 ? 0x100u : 0u); w.Write((uint)start); w.Write(0u);
    foreach (uint offset in offsets) w.Write(offset);
    w.Write(data.ToArray()); return output.ToArray();
}
static byte[] Xml(bool utf8, bool reference)
{
    var pool = Pool(["manifest", "application", "label", "Label 中文"], utf8);
    using var output = new MemoryStream(); using var w = new BinaryWriter(output);
    w.Write((ushort)3); w.Write((ushort)8); w.Write((uint)(8 + pool.Length + 56)); w.Write(pool);
    w.Write((ushort)0x0102); w.Write((ushort)16); w.Write(56u); w.Write(0u); w.Write(uint.MaxValue);
    w.Write(uint.MaxValue); w.Write(1u); w.Write((ushort)20); w.Write((ushort)20); w.Write((ushort)1); w.Write((ushort)0); w.Write((ushort)0); w.Write((ushort)0);
    w.Write(uint.MaxValue); w.Write(2u); w.Write(3u); w.Write((ushort)8); w.Write((byte)0); w.Write((byte)(reference ? 1 : 3)); w.Write(reference ? 0x7f010000u : 3u);
    return output.ToArray();
}
static byte[] Type(string language, string country, uint index, bool compact, bool sparse)
{
    using var output = new MemoryStream(); using var w = new BinaryWriter(output);
    int size = 88 + (compact ? 8 : 16);
    w.Write((ushort)0x0201); w.Write((ushort)84); w.Write((uint)size); w.Write((byte)1); w.Write((byte)(sparse ? 1 : 0)); w.Write((ushort)0); w.Write(1u); w.Write(88u);
    byte[] config = new byte[64]; BitConverter.GetBytes(64u).CopyTo(config, 0);
    Encoding.ASCII.GetBytes(language).CopyTo(config, 8); Encoding.ASCII.GetBytes(country).CopyTo(config, 10); w.Write(config);
    w.Write(0u); // Dense entry offset 0, or sparse index=0/offset=0.
    if (compact) { w.Write((ushort)0); w.Write((ushort)0x0308); w.Write(index); }
    else { w.Write((ushort)8); w.Write((ushort)0); w.Write(0u); w.Write((ushort)8); w.Write((byte)0); w.Write((byte)3); w.Write(index); }
    return output.ToArray();
}
static byte[] Table(bool compact, bool sparse)
{
    var strings = Pool(["Real App", "[Pseudo App]", "中文应用"]);
    byte[][] types = [Type("en", "XA", 1, compact, sparse), Type("", "", 0, compact, sparse), Type("zh", "CN", 2, compact, sparse)];
    int packageSize = 288 + types.Sum(t => t.Length);
    using var output = new MemoryStream(); using var w = new BinaryWriter(output);
    w.Write((ushort)2); w.Write((ushort)12); w.Write((uint)(12 + strings.Length + packageSize)); w.Write(1u); w.Write(strings);
    w.Write((ushort)0x0200); w.Write((ushort)288); w.Write((uint)packageSize); w.Write(0x7fu); w.Write(new byte[276]);
    foreach (var type in types) w.Write(type); return output.ToArray();
}
