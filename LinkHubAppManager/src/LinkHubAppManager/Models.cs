using System.ComponentModel;
using System.Runtime.CompilerServices;

namespace LinkHubAppManager;

public sealed record AndroidDevice(string Serial, string State, string Model)
{
    public override string ToString() => $"{Model}  ·  {Serial}  ·  {State switch { "device" => L10n.T("已连接"), "unauthorized" => L10n.T("请在设备上授权"), "offline" => L10n.T("离线"), _ => State }}";
}

public sealed record ApkFile(string Path, long Bytes, long Modified);
public sealed class AndroidApp : INotifyPropertyChanged
{
    private string _name = "";
    private string _purpose = L10n.T("用途未知");
    public string Package { get; init; } = "";
    public string Name { get => _name; set { _name = value; Changed(); } }
    public string Purpose { get => _purpose; set { _purpose = value; Changed(); } }
    public bool IsSystem { get; init; }
    public string Type => IsSystem ? L10n.T("系统应用") : L10n.T("用户应用");
    public List<ApkFile> Files { get; } = [];
    public long? Bytes => Files.Count == 0 || Files.Any(f => f.Bytes < 0) ? null : Files.Sum(f => f.Bytes);
    public double? SizeMB => Bytes is long n ? n / 1_000_000d : null;
    public string Removable => IsSystem ? L10n.T("可尝试：仅当前用户") : L10n.T("可尝试：普通卸载");
    public string NameSourceKey { get; private set; } = "包名";
    public string NameSource { get => L10n.T(NameSourceKey); set => NameSourceKey = value; }
    public event PropertyChangedEventHandler? PropertyChanged;
    private void Changed([CallerMemberName] string? name = null) => PropertyChanged?.Invoke(this, new(name));
}

public sealed record AppInfo(string Name, string Purpose);
public sealed record UserNote(string Name, string Purpose);
public sealed record ProcessResult(int ExitCode, byte[] Bytes, string Error)
{
    public string Text => System.Text.Encoding.UTF8.GetString(Bytes).Trim();
    public void EnsureSuccess()
    {
        if (ExitCode != 0) throw new IOException(string.Join("\n", new[] { Text, Error.Trim() }.Where(x => x.Length > 0)));
    }
}
