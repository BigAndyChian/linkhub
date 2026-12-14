using System.Text;

namespace LinkHubUpdater;

internal static class Diagnostics
{
    private const int MemoryEntryLimit = 1500;
    private const int MaxLogBytes = 10 * 1024 * 1024;
    private static readonly Queue<string> Entries = new();
    private static readonly string LogPath = Path.Combine(AppContext.BaseDirectory, "log", "LinkHubUpdater.log");

    public static void Record(string source, string? message)
    {
        var line = $"{DateTime.Now:yyyy-MM-dd HH:mm:ss} [{source}] {message}".ReplaceLineEndings(" ");
        if (line.Length > 512) line = line[..512];
        byte[] bytes = Encoding.UTF8.GetBytes(line + Environment.NewLine);

        lock (Entries)
        {
            if (Entries.Count >= MemoryEntryLimit) Entries.Dequeue();
            Entries.Enqueue(line);
            try
            {
                Directory.CreateDirectory(Path.GetDirectoryName(LogPath)!);
                using (var output = new FileStream(LogPath, FileMode.Append, FileAccess.Write, FileShare.Read))
                    output.Write(bytes);
                TrimFileIfNeeded();
            }
            catch (IOException) { }
            catch (UnauthorizedAccessException) { }
        }
    }

    private static void TrimFileIfNeeded()
    {
        var info = new FileInfo(LogPath);
        if (info.Length <= MaxLogBytes) return;

        byte[] bytes = File.ReadAllBytes(LogPath);
        int offset = Math.Max(0, bytes.Length - MaxLogBytes);
        while (offset < bytes.Length && bytes[offset] != (byte)'\n') offset++;
        if (offset < bytes.Length) offset++;

        string temp = LogPath + ".trim";
        File.WriteAllBytes(temp, bytes.AsSpan(offset).ToArray());
        File.Move(temp, LogPath, overwrite: true);
    }

    public static string[] Snapshot() { lock (Entries) return Entries.ToArray(); }
}
