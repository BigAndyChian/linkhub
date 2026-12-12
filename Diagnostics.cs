namespace LinkHubUpdater;

internal static class Diagnostics
{
    private static readonly Queue<string> Entries = new();
    public static void Record(string source, string? message)
    {
        var line = $"{DateTime.Now:yyyy-MM-dd HH:mm:ss} [{source}] {message}".ReplaceLineEndings(" ");
        lock (Entries)
        {
            if (Entries.Count >= 1500) Entries.Dequeue();
            Entries.Enqueue(line.Length > 512 ? line[..512] : line);
        }
    }

    public static string[] Snapshot() { lock (Entries) return Entries.ToArray(); }
}
