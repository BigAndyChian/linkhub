using System.Buffers.Binary;
using System.IO.Compression;
using System.Text;

namespace LinkHubAppManager;

// Binary XML / resources.arsc structures follow AOSP androidfw/ResourceTypes.h.
// Read only the ZIP directory, manifest and string resources over ADB.
public sealed class ApkLabelReader(AdbClient adb)
{
    private sealed record Entry(ushort Method, uint Compressed, uint Expanded, uint Offset);
    public async Task<string?> ReadAsync(string serial, ApkFile file, string locale, CancellationToken ct)
    {
        if (file.Bytes < 22) return null;
        int length = (int)Math.Min(file.Bytes, 65557);
        var tail = await adb.ReadRangeAsync(serial, file.Path, file.Bytes - length, length, ct);
        int eocd = -1;
        for (int i = tail.Length - 22; i >= 0; i--)
            if (U32(tail, i) == 0x06054b50 && i + 22 + U16(tail, i + 20) == tail.Length) { eocd = i; break; }
        if (eocd < 0) throw new InvalidDataException(L10n.T("没有找到 APK ZIP 目录。"));
        uint size = U32(tail, eocd + 12), offset = U32(tail, eocd + 16);
        if (size > 16 * 1024 * 1024 || offset == uint.MaxValue) throw new InvalidDataException(L10n.T("ZIP64 或过大的 APK 目录暂不解析标签。"));
        var directory = await adb.ReadRangeAsync(serial, file.Path, offset, (int)size, ct);
        var entries = new Dictionary<string, Entry>(StringComparer.Ordinal);
        for (int p = 0; p + 46 <= directory.Length && U32(directory, p) == 0x02014b50;)
        {
            int names = U16(directory, p + 28), extras = U16(directory, p + 30), comments = U16(directory, p + 32);
            if (p + 46 + names > directory.Length) break;
            string name = Encoding.UTF8.GetString(directory, p + 46, names);
            if (name is "AndroidManifest.xml" or "resources.arsc")
                entries[name] = new(U16(directory, p + 10), U32(directory, p + 20), U32(directory, p + 24), U32(directory, p + 42));
            p += 46 + names + extras + comments;
        }
        if (!entries.TryGetValue("AndroidManifest.xml", out var manifestEntry)) return null;
        var label = AndroidResources.ApplicationLabel(await ExtractAsync(manifestEntry));
        if (!string.IsNullOrWhiteSpace(label.Text)) return label.Text;
        if (label.Resource == 0 || !entries.TryGetValue("resources.arsc", out var resourceEntry)) return null;
        return AndroidResources.ResolveString(await ExtractAsync(resourceEntry), label.Resource, locale);

        async Task<byte[]> ExtractAsync(Entry entry)
        {
            if (entry.Compressed > 48 * 1024 * 1024 || entry.Expanded > 64 * 1024 * 1024) throw new InvalidDataException(L10n.T("APK 字符串资源过大，使用包名映射。"));
            var local = await adb.ReadRangeAsync(serial, file.Path, entry.Offset, 30, ct);
            if (U32(local, 0) != 0x04034b50) throw new InvalidDataException(L10n.T("APK ZIP 条目无效。"));
            long dataOffset = (long)entry.Offset + 30 + U16(local, 26) + U16(local, 28);
            if (entry.Compressed == 0) return [];
            var bytes = await adb.ReadRangeAsync(serial, file.Path, dataOffset, checked((int)entry.Compressed), ct);
            if (entry.Method == 0) return bytes;
            if (entry.Method != 8) throw new InvalidDataException(L10n.T("不支持的 APK 压缩方式。"));
            using var deflate = new DeflateStream(new MemoryStream(bytes), CompressionMode.Decompress);
            using var output = new MemoryStream();
            var chunk = new byte[65536];
            int n;
            while ((n = await deflate.ReadAsync(chunk, ct)) > 0)
            {
                if (output.Length + n > 64 * 1024 * 1024) throw new InvalidDataException(L10n.T("APK 资源解压超过上限。"));
                await output.WriteAsync(chunk.AsMemory(0, n), ct);
            }
            if (output.Length != entry.Expanded) throw new InvalidDataException(L10n.T("APK 资源长度不匹配。"));
            return output.ToArray();
        }
    }
    internal static ushort U16(byte[] b, int p) => BinaryPrimitives.ReadUInt16LittleEndian(b.AsSpan(p, 2));
    internal static uint U32(byte[] b, int p) => BinaryPrimitives.ReadUInt32LittleEndian(b.AsSpan(p, 4));
}

internal static class AndroidResources
{
    private static ushort U16(byte[] b, int p) => ApkLabelReader.U16(b, p);
    private static uint U32(byte[] b, int p) => ApkLabelReader.U32(b, p);
    private sealed record Chunk(int Offset, ushort Type, int Header, int Size);
    private static IEnumerable<Chunk> Chunks(byte[] b, int start, int end)
    {
        for (int p = start; p + 8 <= end;)
        {
            int size = checked((int)U32(b, p + 4)), header = U16(b, p + 2);
            if (size < 8 || header < 8 || header > size || (long)p + size > end) throw new InvalidDataException(L10n.T("Android 资源块长度无效。"));
            yield return new(p, U16(b, p), header, size);
            p += size;
        }
    }
    private sealed class Pool
    {
        private readonly byte[] _b;
        private readonly int _end, _strings, _offsets, _count;
        private readonly bool _utf8;
        public Pool(byte[] b, Chunk c)
        {
            _b = b; _end = c.Offset + c.Size;
            _count = checked((int)U32(b, c.Offset + 8));
            _utf8 = (U32(b, c.Offset + 16) & 0x100) != 0;
            _strings = checked(c.Offset + (int)U32(b, c.Offset + 20));
            _offsets = c.Offset + c.Header;
            if (_count < 0 || (long)_offsets + _count * 4L > _end) throw new InvalidDataException(L10n.T("字符串池无效。"));
        }
        public string? Get(uint index)
        {
            if (index >= _count) return null;
            int p = checked(_strings + (int)U32(_b, _offsets + (int)index * 4));
            if (p < _strings || p >= _end) return null;
            if (_utf8)
            {
                _ = Len8(ref p); int n = Len8(ref p);
                return (long)p + n > _end ? null : Encoding.UTF8.GetString(_b, p, n);
            }
            int length = U16(_b, p); p += 2;
            if ((length & 0x8000) != 0) { length = ((length & 0x7fff) << 16) | U16(_b, p); p += 2; }
            return (long)p + length * 2L > _end ? null : Encoding.Unicode.GetString(_b, p, length * 2);
        }
        private int Len8(ref int p) { int n = _b[p++]; if ((n & 0x80) != 0) n = ((n & 0x7f) << 8) | _b[p++]; return n; }
    }
    public static (string? Text, uint Resource) ApplicationLabel(byte[] manifest)
    {
        if (manifest.Length < 8 || U16(manifest, 0) != 3) return (null, 0);
        Pool? strings = null;
        foreach (var c in Chunks(manifest, U16(manifest, 2), manifest.Length))
        {
            if (c.Type == 1) strings = new(manifest, c);
            if (c.Type != 0x0102 || strings is null || c.Size < 36 || strings.Get(U32(manifest, c.Offset + 20)) != "application") continue;
            int first = c.Offset + 16 + U16(manifest, c.Offset + 24), attrSize = U16(manifest, c.Offset + 26), count = U16(manifest, c.Offset + 28);
            if (attrSize < 20 || (long)first + attrSize * count > c.Offset + c.Size) return (null, 0);
            for (int i = 0; i < count; i++)
            {
                int p = first + i * attrSize;
                if (strings.Get(U32(manifest, p + 4)) != "label") continue;
                byte type = manifest[p + 15]; uint data = U32(manifest, p + 16);
                if (type == 3) return (strings.Get(data), 0);
                if (type == 1) return (null, data);
                uint raw = U32(manifest, p + 8);
                return raw == uint.MaxValue ? (null, 0u) : (strings.Get(raw), 0u);
            }
        }
        return (null, 0);
    }
    public static string? ResolveString(byte[] b, uint id, string locale)
    {
        if (b.Length < 12 || U16(b, 0) != 2) return null;
        var top = Chunks(b, U16(b, 2), b.Length).ToList();
        var poolChunk = top.FirstOrDefault(c => c.Type == 1);
        if (poolChunk is null) return null;
        var pool = new Pool(b, poolChunk);
        var packages = top.Where(c => c.Type == 0x0200).ToList();
        var visited = new HashSet<uint>();
        return Resolve(id);

        string? Resolve(uint resource)
        {
            if (!visited.Add(resource) || visited.Count > 12) return null;
            string? selected = null; int best = int.MinValue; uint reference = 0;
            foreach (var package in packages)
            {
                if (U32(b, package.Offset + 8) != resource >> 24) continue;
                uint typeOffset = package.Header >= 288 ? U32(b, package.Offset + 284) : 0;
                foreach (var c in Chunks(b, package.Offset + package.Header, package.Offset + package.Size).Where(c => c.Type == 0x0201))
                {
                    int p = c.Offset;
                    if (c.Header < 24 || b[p + 8] + typeOffset != ((resource >> 16) & 255)) continue;
                    uint count = U32(b, p + 12), start = U32(b, p + 16), wanted = resource & 0xffff, offset = uint.MaxValue;
                    byte flags = b[p + 9];
                    if ((flags & 1) != 0)
                    {
                        for (uint n = 0; n < count; n++)
                        {
                            int ep = checked(p + c.Header + (int)n * 4);
                            if (ep + 4 > p + c.Size) break;
                            if (U16(b, ep) == wanted) { offset = (uint)U16(b, ep + 2) * 4; break; }
                        }
                    }
                    else if (wanted < count)
                    {
                        int width = (flags & 2) != 0 ? 2 : 4;
                        int op = checked(p + c.Header + (int)wanted * width);
                        if (op + width > p + c.Size) continue;
                        if (width == 2) { ushort n = U16(b, op); if (n != ushort.MaxValue) offset = (uint)n * 4; }
                        else offset = U32(b, op);
                    }
                    if (offset == uint.MaxValue) continue;
                    long entryLong = (long)p + start + offset;
                    if (entryLong < p || entryLong + 8 > p + c.Size) continue;
                    int entry = (int)entryLong; ushort entryFlags = U16(b, entry + 2);
                    byte dataType; uint data;
                    if ((entryFlags & 8) != 0) { dataType = (byte)(entryFlags >> 8); data = U32(b, entry + 4); }
                    else
                    {
                        if ((entryFlags & 1) != 0) continue;
                        int vp = entry + U16(b, entry);
                        if (vp + 8 > p + c.Size) continue;
                        dataType = b[vp + 3]; data = U32(b, vp + 4);
                    }
                    if (dataType is not (1 or 3)) continue;
                    int score = LocaleScore(b, p + 20, c.Header - 20, locale);
                    if (score == int.MinValue || score <= best) continue;
                    string? text = dataType == 3 ? pool.Get(data) : null;
                    if (dataType == 3 && string.IsNullOrWhiteSpace(text)) continue;
                    best = score; selected = text; reference = dataType == 1 ? data : 0;
                }
            }
            return selected ?? (reference != 0 ? Resolve(reference) : null);
        }
    }
    private static int LocaleScore(byte[] b, int p, int length, string locale)
    {
        if (length < 12) return 10;
        string lang = Language(b[p + 8], b[p + 9]);
        string country = b[p + 10] == 0 ? "" : Encoding.ASCII.GetString(b, p + 10, 2);
        var parts = locale.Replace('_', '-').Split('-');
        string preferred = parts[0], region = parts.LastOrDefault(x => x.Length == 2 && x != preferred) ?? "";
        if (country is "XA" or "XB" && !locale.Equals(lang + "-" + country, StringComparison.OrdinalIgnoreCase)) return int.MinValue;
        if (lang.Length == 0) return 50;
        if (lang.Equals(preferred, StringComparison.OrdinalIgnoreCase)) return country.Equals(region, StringComparison.OrdinalIgnoreCase) ? 110 : country.Length == 0 ? 100 : 40;
        return lang == "en" ? 60 : 0;
    }
    private static string Language(byte a, byte b)
    {
        if (a == 0) return "";
        if ((a & 128) == 0) return new string([(char)a, (char)b]);
        return new string([(char)('a' + (b & 31)), (char)('a' + ((b & 224) >> 5) + ((a & 3) << 3)), (char)('a' + ((a & 124) >> 2))]);
    }
}
