using System.Buffers.Binary;
using System.IO.Compression;
using System.Net;
using System.Net.Http.Headers;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;

namespace LinkHubUpdater;

internal sealed record UpdateFile(string Path, long Version, bool Reused, string Sha256)
{
    public const string Package = "com.linknlink.app.device.isg";
    private static readonly Uri Source = new("https://files.bestcon.net.cn/LinkHub/updates/latest.apk");
    private static readonly HttpClient Http = new(new HttpClientHandler { AllowAutoRedirect = false });
    private sealed record CacheStamp(string Sha256, string ETag);

    public static async Task<UpdateFile> DownloadAsync(IProgress<Transfer> progress, CancellationToken cancellation)
    {
        using var timeout = CancellationTokenSource.CreateLinkedTokenSource(cancellation);
        timeout.CancelAfter(TimeSpan.FromMinutes(30));
        var ct = timeout.Token;
        string folder = System.IO.Path.Combine(AppContext.BaseDirectory, "Cache");
        Directory.CreateDirectory(folder);
        string path = System.IO.Path.Combine(folder, "latest.apk");
        string stampPath = System.IO.Path.Combine(folder, "latest.json");
        string partial = path + ".part";
        string stampPartial = stampPath + ".part";
        TryDelete(partial);
        TryDelete(stampPartial);

        string? localHash = File.Exists(path) ? await HashAsync(path, ct).ConfigureAwait(false) : null;
        var stamp = localHash is null ? null : ReadStamp(stampPath);
        EntityTagHeaderValue? validator = null;
        if (stamp?.Sha256 == localHash && stamp is not null &&
            EntityTagHeaderValue.TryParse(stamp.ETag, out var tag) && !tag.IsWeak && tag.Tag != "*")
            validator = tag;

        try
        {
            if (validator is not null)
            {
                using var cachedResponse = await GetAsync(validator, ct).ConfigureAwait(false);
                if (cachedResponse.StatusCode == HttpStatusCode.NotModified &&
                    cachedResponse.Headers.ETag is { IsWeak: false } confirmed && confirmed.Equals(validator))
                    return new UpdateFile(path, ReadVersion(path), true, localHash!);
                if (cachedResponse.StatusCode != HttpStatusCode.NotModified)
                    return await SaveResponseAsync(cachedResponse).ConfigureAwait(false);
            }
            using var response = await GetAsync(null, ct).ConfigureAwait(false);
            return await SaveResponseAsync(response).ConfigureAwait(false);
        }
        finally
        {
            TryDelete(partial);
            TryDelete(stampPartial);
        }

        async Task<UpdateFile> SaveResponseAsync(HttpResponseMessage response)
        {
            if (response.StatusCode == HttpStatusCode.NotFound)
                throw new IOException(L("服务器暂未提供 latest.apk（HTTP 404）。请稍后重试。", "latest.apk is unavailable (HTTP 404). Try later."));
            response.EnsureSuccessStatusCode();
            if (response.StatusCode != HttpStatusCode.OK)
                throw new IOException(L($"服务器返回了非完整下载响应（HTTP {(int)response.StatusCode}）。", $"Incomplete download (HTTP {(int)response.StatusCode})."));
            long? size = response.Content.Headers.ContentLength;
            await using (var input = await response.Content.ReadAsStreamAsync(ct).ConfigureAwait(false))
            await using (var output = new FileStream(partial, FileMode.CreateNew, FileAccess.Write, FileShare.None, 131072, true))
                await Transfer.CopyAsync(input, output, size, progress, ct).ConfigureAwait(false);

            long version = ReadVersion(partial);
            string cloudHash = await HashAsync(partial, ct).ConfigureAwait(false);
            bool reused = localHash == cloudHash;
            ct.ThrowIfCancellationRequested();
            if (!reused) File.Move(partial, path, overwrite: true);
            if (response.Headers.ETag is { IsWeak: false } strongTag && strongTag.Tag != "*")
            {
                await File.WriteAllTextAsync(stampPartial, JsonSerializer.Serialize(new CacheStamp(cloudHash, strongTag.ToString())), ct)
                    .ConfigureAwait(false);
                File.Move(stampPartial, stampPath, overwrite: true);
            }
            else
                TryDelete(stampPath);
            return new UpdateFile(path, version, reused, cloudHash);
        }
    }

    private static async Task<HttpResponseMessage> GetAsync(EntityTagHeaderValue? validator, CancellationToken ct)
    {
        using var request = new HttpRequestMessage(HttpMethod.Get, Source);
        request.Headers.CacheControl = new CacheControlHeaderValue { NoCache = true };
        if (validator is not null) request.Headers.IfNoneMatch.Add(validator);
        return await Http.SendAsync(request, HttpCompletionOption.ResponseHeadersRead, ct).ConfigureAwait(false);
    }

    public static async Task<UpdateFile> LoadLocalAsync(string path, CancellationToken ct)
    {
        using var guard = File.OpenRead(path);
        long version = await Task.Run(() => ReadVersion(path), ct).ConfigureAwait(false);
        return new UpdateFile(path, version, false, await HashAsync(path, ct).ConfigureAwait(false));
    }

    public async Task<FileStream> OpenVerifiedAsync(CancellationToken ct)
    {
        var input = new FileStream(Path, FileMode.Open, FileAccess.Read, FileShare.Read, 131072, true);
        try
        {
            if (Convert.ToHexString(await SHA256.HashDataAsync(input, ct).ConfigureAwait(false)) != Sha256)
                throw new InvalidDataException(L("升级文件已变化，请重新加载。", "The APK has changed. Reload it before updating."));
            input.Position = 0;
            return input;
        }
        catch { input.Dispose(); throw; }
    }

    private static async Task<string> HashAsync(string path, CancellationToken ct)
    {
        await using var input = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.Read, 131072, true);
        return Convert.ToHexString(await SHA256.HashDataAsync(input, ct).ConfigureAwait(false));
    }

    private static CacheStamp? ReadStamp(string path)
    {
        try { return JsonSerializer.Deserialize<CacheStamp>(File.ReadAllText(path)); }
        catch (IOException) { return null; }
        catch (JsonException) { return null; }
    }

    private static void TryDelete(string path)
    {
        try { File.Delete(path); } catch (IOException) { } catch (UnauthorizedAccessException) { }
    }

    private static long ReadVersion(string path)
    {
        using var archive = ZipFile.OpenRead(path);
        var entry = archive.GetEntry("AndroidManifest.xml");
        if (entry is null || entry.Length is < 8 or > 4_000_000)
            throw new InvalidDataException(L("升级文件缺少有效的 AndroidManifest.xml。", "Missing or invalid AndroidManifest.xml."));
        byte[] bytes = new byte[(int)entry.Length];
        using (var stream = entry.Open()) stream.ReadExactly(bytes);

        ushort U16(int p) => BinaryPrimitives.ReadUInt16LittleEndian(bytes.AsSpan(p, 2));
        uint U32(int p) => BinaryPrimitives.ReadUInt32LittleEndian(bytes.AsSpan(p, 4));
        var strings = new Dictionary<uint, string>();
        uint count = 0;
        int pool = 0, poolEnd = 0, offsets = 0, start = 0;
        bool utf8 = false;
        int ReadLength8(ref int p)
        {
            int n = bytes[p++];
            return (n & 128) == 0 ? n : ((n & 127) << 8) | bytes[p++];
        }
        string? Get(uint index)
        {
            if (index >= count) return null;
            if (strings.TryGetValue(index, out var cached)) return cached;
            int p = checked(start + (int)U32(checked(offsets + (int)index * 4)));
            if (p < start || p >= poolEnd) throw new InvalidDataException(L("APK 字符串池无效。", "Invalid APK string pool."));
            int length;
            if (utf8)
            {
                _ = ReadLength8(ref p);
                length = ReadLength8(ref p);
            }
            else
            {
                length = U16(p);
                p += 2;
                if ((length & 32768) != 0)
                {
                    length = ((length & 32767) << 16) | U16(p);
                    p += 2;
                }
                length = checked(length * 2);
            }
            if ((long)p + length > poolEnd) throw new InvalidDataException(L("APK 字符串长度无效。", "Invalid APK string length."));
            return strings[index] = (utf8 ? Encoding.UTF8 : Encoding.Unicode).GetString(bytes, p, length);
        }

        if (U16(0) != 3 || U16(2) < 8 || U32(4) != bytes.Length)
            throw new InvalidDataException(L("APK 清单格式无效。", "Invalid APK manifest format."));
        for (int p = U16(2); p + 8 <= bytes.Length;)
        {
            int header = U16(p + 2), size = checked((int)U32(p + 4));
            if (header < 8 || size < header || (long)p + size > bytes.Length)
                throw new InvalidDataException(L("APK 清单结构无效。", "Invalid APK manifest structure."));
            if (U16(p) == 1 && header >= 28)
            {
                pool = p;
                poolEnd = p + size;
                count = U32(p + 8);
                utf8 = (U32(p + 16) & 256) != 0;
                offsets = p + header;
                start = checked(pool + (int)U32(p + 20));
                if (start < offsets || start > poolEnd || offsets + 4L * count > start)
                    throw new InvalidDataException(L("APK 字符串池结构无效。", "Invalid APK string pool structure."));
                strings.Clear();
            }
            if (pool != 0 && U16(p) == 0x0102 && size >= 36 && Get(U32(p + 20)) == "manifest")
            {
                int first = p + 16 + U16(p + 24), stride = U16(p + 26), attributes = U16(p + 28);
                if (first < p + 36 || stride < 20 || first + (long)stride * attributes > p + size)
                    throw new InvalidDataException(L("APK 清单属性无效。", "Invalid APK manifest attributes."));
                string? package = null;
                uint? minor = null;
                uint major = 0;
                for (int i = 0; i < attributes; ++i)
                {
                    int a = first + stride * i;
                    string? name = Get(U32(a + 4)), ns = Get(U32(a));
                    byte type = bytes[a + 15];
                    uint data = U32(a + 16);
                    if (name == "package" && ns is null && type == 3) package = Get(data);
                    if (ns != "http://schemas.android.com/apk/res/android" || type is not (16 or 17)) continue;
                    if (name == "versionCode") minor = data;
                    if (name == "versionCodeMajor") major = data;
                }
                if (package != Package) throw new InvalidDataException(L("下载的 APK 包名不是 LinkHub App。", "The APK package name does not match LinkHub App."));
                if (minor is null || major > int.MaxValue) break;
                return ((long)major << 32) | minor.Value;
            }
            p += size;
        }
        throw new InvalidDataException(L("无法从升级 APK 读取 versionCode。", "Cannot read the APK versionCode."));
    }
}

internal readonly record struct Transfer(long Bytes, long? Total)
{
    public int? Percent => Total > 0 ? (int)Math.Clamp(100.0 * Bytes / Total.Value, 0, 100) : null;

    public static async Task CopyAsync(Stream from, Stream to, long? size, IProgress<Transfer> progress, CancellationToken ct)
    {
        var buffer = new byte[131072];
        long received = 0, last = -1;
        int read;
        while ((read = await from.ReadAsync(buffer.AsMemory(), ct)) > 0)
        {
            await to.WriteAsync(buffer.AsMemory(0, read), ct);
            received += read;
            long tick = Environment.TickCount64;
            if (last < 0 || tick - last >= 150)
            {
                last = tick;
                progress.Report(new(received, size));
            }
        }
        if (size is not null && received != size) throw new IOException(L("收到的文件长度与预期不符。", "Downloaded file length does not match the expected size."));
        progress.Report(new(received, size));
    }
}
