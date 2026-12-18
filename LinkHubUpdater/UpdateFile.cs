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
    internal static Uri Source { get; set; } = new("https://files.bestcon.net.cn/LinkHub/updates/latest.apk");
    private static readonly HttpClient Http = new(new HttpClientHandler { AllowAutoRedirect = false })
    {
        Timeout = TimeSpan.FromMinutes(2)
    };
    private const int ParallelDownloads = 4;
    private const int ChunkSize = 8 * 1024 * 1024;
    private const int MaxAttempts = 3;
    private static readonly TimeSpan ReadIdleTimeout = TimeSpan.FromMinutes(2);
    private sealed record CacheStamp(string Sha256, string ETag);
    private sealed record PartialStamp(string ETag, long TotalBytes, int ChunkSize, bool[] Completed);

    private sealed class RangeChangedException(string message) : IOException(message) { }

    public static async Task<UpdateFile> DownloadAsync(IProgress<Transfer> progress, CancellationToken cancellation)
    {
        var ct = cancellation;
        string folder = System.IO.Path.Combine(AppContext.BaseDirectory, "Cache");
        Directory.CreateDirectory(folder);
        string path = System.IO.Path.Combine(folder, "latest.apk");
        string stampPath = System.IO.Path.Combine(folder, "latest.json");
        string partial = path + ".part";
        string stampPartial = stampPath + ".part";
        string partialStampPath = partial + ".state.json";
        string partialStampTemp = partialStampPath + ".part";
        TryDelete(stampPartial);

        string? localHash = File.Exists(path) ? await HashAsync(path, ct).ConfigureAwait(false) : null;
        var stamp = localHash is null ? null : ReadStamp(stampPath);
        EntityTagHeaderValue? validator = null;
        if (stamp?.Sha256 == localHash && stamp is not null &&
            EntityTagHeaderValue.TryParse(stamp.ETag, out var tag) && !tag.IsWeak && tag.Tag != "*")
            validator = tag;

        EntityTagHeaderValue? probeValidator = validator;
        for (int generation = 0; generation < 2; ++generation)
        {
            using var probe = await GetAsync(probeValidator, 0, 0, null, revalidate: true, ct: ct).ConfigureAwait(false);
            if (probe.StatusCode == HttpStatusCode.NotModified)
            {
                if (localHash is not null && probeValidator is not null &&
                    probe.Headers.ETag is { IsWeak: false } confirmed && confirmed.Equals(probeValidator))
                {
                    ClearPartial(partial, partialStampPath, partialStampTemp);
                    long version = ReadVersion(path);
                    await ApkSignature.VerifyAsync(path, ct).ConfigureAwait(false);
                    return new UpdateFile(path, version, true, localHash!);
                }
                if (generation == 0)
                {
                    probeValidator = null;
                    continue;
                }
                throw new IOException(L("服务器返回了无法验证的缓存响应。", "The server returned an unverifiable cache response."));
            }

            if (localHash is not null && validator is not null && probe.IsSuccessStatusCode &&
                probe.Headers.ETag is { IsWeak: false } current && current.Equals(validator))
            {
                ClearPartial(partial, partialStampPath, partialStampTemp);
                long version = ReadVersion(path);
                await ApkSignature.VerifyAsync(path, ct).ConfigureAwait(false);
                return new UpdateFile(path, version, true, localHash);
            }

            if (probe.StatusCode == HttpStatusCode.NotFound)
                throw new IOException(L("服务器暂未提供 latest.apk（HTTP 404）。请稍后重试。", "latest.apk is unavailable (HTTP 404). Try later."));
            if (probe.StatusCode == HttpStatusCode.OK)
                return await SaveSingleResponseAsync(probe, progress, localHash, ct).ConfigureAwait(false);

            if (probe.StatusCode == HttpStatusCode.PartialContent && TryGetRangeMetadata(probe, out var rangeTag, out long total))
            {
                probe.Dispose();
                try
                {
                    await DownloadRangesAsync(partial, partialStampPath, partialStampTemp, rangeTag, total, progress, ct).ConfigureAwait(false);
                    return await FinalizePartialAsync(partial, partialStampPath, partialStampTemp, stampPath, stampPartial,
                        path, localHash, rangeTag, total, ct).ConfigureAwait(false);
                }
                catch (RangeChangedException) when (generation == 0)
                {
                    ClearPartial(partial, partialStampPath, partialStampTemp);
                    probeValidator = null;
                    continue;
                }
                catch (RangeChangedException)
                {
                    ClearPartial(partial, partialStampPath, partialStampTemp);
                    using var full = await GetAsync(null, null, null, null, revalidate: true, ct: ct).ConfigureAwait(false);
                    return await SaveSingleResponseAsync(full, progress, localHash, ct).ConfigureAwait(false);
                }
            }

            if (probe.StatusCode is not (HttpStatusCode.RequestedRangeNotSatisfiable or HttpStatusCode.MethodNotAllowed or HttpStatusCode.NotImplemented))
                probe.EnsureSuccessStatusCode();
            probe.Dispose();
            using var response = await GetAsync(null, null, null, null, revalidate: true, ct: ct).ConfigureAwait(false);
            return await SaveSingleResponseAsync(response, progress, localHash, ct).ConfigureAwait(false);
        }
        throw new IOException(L("服务器文件在协商下载方式时持续变化，请重试。", "The server file kept changing while negotiating the download. Try again."));
    }

    private static async Task<HttpResponseMessage> GetAsync(
        EntityTagHeaderValue? validator, long? rangeStart, long? rangeEnd, EntityTagHeaderValue? ifRange,
        bool revalidate, CancellationToken ct)
    {
        using var request = new HttpRequestMessage(HttpMethod.Get, Source);
        if (revalidate) request.Headers.CacheControl = new CacheControlHeaderValue { NoCache = true };
        if (validator is not null) request.Headers.IfNoneMatch.Add(validator);
        if (rangeStart is not null || rangeEnd is not null)
        {
            if (rangeStart is null || rangeEnd is null) throw new ArgumentException(L("范围的起点与终点皆为必要欄位。", "Both range bounds are required."));
            request.Headers.Range = new RangeHeaderValue(rangeStart, rangeEnd);
        }
        if (ifRange is not null) request.Headers.IfRange = new RangeConditionHeaderValue(ifRange);
        return await Http.SendAsync(request, HttpCompletionOption.ResponseHeadersRead, ct).ConfigureAwait(false);
    }

    private static bool TryGetRangeMetadata(HttpResponseMessage response, out EntityTagHeaderValue tag, out long total)
    {
        tag = null!;
        total = 0;
        if (response.Headers.ETag is not { IsWeak: false } strongTag || strongTag.Tag == "*") return false;
        var range = response.Content.Headers.ContentRange;
        if (range is null || !string.Equals(range.Unit, "bytes", StringComparison.OrdinalIgnoreCase) ||
            range.From != 0 || range.To != 0 || range.Length is not long length || length <= 0)
            return false;
        tag = strongTag;
        total = length;
        return true;
    }

    private static async Task<UpdateFile> SaveSingleResponseAsync(
        HttpResponseMessage response, IProgress<Transfer> progress, string? localHash, CancellationToken ct)
    {
        if (response.StatusCode == HttpStatusCode.NotFound)
            throw new IOException(L("服务器暂未提供 latest.apk（HTTP 404）。请稍后重试。", "latest.apk is unavailable (HTTP 404). Try later."));
        response.EnsureSuccessStatusCode();
        if (response.StatusCode != HttpStatusCode.OK)
            throw new IOException(LF("服务器返回了非完整下载响应（HTTP {0}）。", "Incomplete download (HTTP {0}).", (int)response.StatusCode));

        string folder = System.IO.Path.Combine(AppContext.BaseDirectory, "Cache");
        Directory.CreateDirectory(folder);
        string path = System.IO.Path.Combine(folder, "latest.apk");
        string partial = path + ".part";
        string partialStampPath = partial + ".state.json";
        string partialStampTemp = partialStampPath + ".part";
        string stampPath = System.IO.Path.Combine(folder, "latest.json");
        string stampPartial = stampPath + ".part";
        ClearPartial(partial, partialStampPath, partialStampTemp);

        long? size = response.Content.Headers.ContentLength;
        await using (var input = await response.Content.ReadAsStreamAsync(ct).ConfigureAwait(false))
        await using (var output = new FileStream(partial, FileMode.Create, FileAccess.Write, FileShare.None, 131072, true))
            await Transfer.CopyAsync(input, output, size, progress, ct, ReadIdleTimeout).ConfigureAwait(false);

        return await FinalizePartialAsync(partial, partialStampPath, partialStampTemp, stampPath, stampPartial,
            path, localHash, response.Headers.ETag, size, ct).ConfigureAwait(false);
    }

    private static async Task DownloadRangesAsync(
        string partial, string statePath, string stateTemp, EntityTagHeaderValue tag, long total,
        IProgress<Transfer> progress, CancellationToken ct)
    {
        if (total <= 0) throw new IOException(L("升级文件大小无效。", "The update file has an invalid size."));
        long count64 = 1 + (total - 1) / ChunkSize;
        if (count64 <= 0 || count64 > int.MaxValue) throw new IOException(L("升级文件过大，无法安全分段。", "The update file is too large to segment safely."));
        int count = (int)count64;
        var saved = ReadPartialStamp(statePath);
        bool resume = saved is not null && saved.ETag == tag.ToString() && saved.TotalBytes == total &&
            saved.ChunkSize == ChunkSize && saved.Completed is { Length: var completedLength } && completedLength == count &&
            File.Exists(partial) && new FileInfo(partial).Length == total;
        bool[] completed;
        if (resume)
            completed = saved!.Completed;
        else
        {
            TryDelete(stateTemp);
            await using var initialized = new FileStream(partial, FileMode.Create, FileAccess.Write, FileShare.None, 1,
                FileOptions.Asynchronous | FileOptions.RandomAccess);
            initialized.SetLength(total);
            initialized.Flush(flushToDisk: true);
            completed = new bool[count];
            await SavePartialStampAsync(statePath, stateTemp, new PartialStamp(tag.ToString(), total, ChunkSize, completed), ct)
                .ConfigureAwait(false);
        }

        var progressBytes = new long[count];
        var pending = new List<int>();
        long lastProgressReportTick = -1;
        for (int i = 0; i < count; ++i)
        {
            long segmentLength = SegmentLength(i, total);
            if (completed[i]) Interlocked.Exchange(ref progressBytes[i], segmentLength);
            else pending.Add(i);
        }
        ReportProgressForced();
        if (pending.Count == 0) return;

        await using var output = new FileStream(partial, FileMode.Open, FileAccess.Write, FileShare.Read,
            131072, FileOptions.Asynchronous | FileOptions.RandomAccess);
        using var workersCancellation = CancellationTokenSource.CreateLinkedTokenSource(ct);
        using var stateGate = new SemaphoreSlim(1, 1);
        int next = -1;

        async Task WorkerAsync()
        {
            try
            {
                while (true)
                {
                    workersCancellation.Token.ThrowIfCancellationRequested();
                    int position = Interlocked.Increment(ref next);
                    if (position >= pending.Count) return;
                    int index = pending[position];
                    long start = (long)index * ChunkSize;
                    long end = Math.Min(total - 1, start + ChunkSize - 1);
                    await DownloadSegmentAsync(index, start, end, total, tag, output.SafeFileHandle,
                        progressBytes, completed, statePath, stateTemp, stateGate, ReportProgress,
                        workersCancellation.Token).ConfigureAwait(false);
                }
            }
            catch
            {
                workersCancellation.Cancel();
                throw;
            }
        }

        try
        {
            int workerCount = Math.Min(ParallelDownloads, pending.Count);
            await Task.WhenAll(Enumerable.Range(0, workerCount).Select(_ => WorkerAsync())).ConfigureAwait(false);
        }
        catch
        {
            workersCancellation.Cancel();
            throw;
        }

        ReportProgressForced();

        void ReportProgress()
        {
            long now = Environment.TickCount64;
            while (true)
            {
                long previous = Interlocked.Read(ref lastProgressReportTick);
                if (previous >= 0 && now - previous < 150) return;
                if (Interlocked.CompareExchange(ref lastProgressReportTick, now, previous) == previous) break;
            }
            EmitProgress();
        }

        void ReportProgressForced()
        {
            Interlocked.Exchange(ref lastProgressReportTick, Environment.TickCount64);
            EmitProgress();
        }

        void EmitProgress()
        {
            long received = 0;
            for (int i = 0; i < progressBytes.Length; ++i) received += Interlocked.Read(ref progressBytes[i]);
            progress.Report(new(received, total));
        }
    }

    private static async Task DownloadSegmentAsync(
        int index, long start, long end, long total, EntityTagHeaderValue tag, Microsoft.Win32.SafeHandles.SafeFileHandle file,
        long[] progressBytes, bool[] completed, string statePath, string stateTemp, SemaphoreSlim stateGate,
        Action reportProgress, CancellationToken ct)
    {
        long expected = end - start + 1;
        for (int attempt = 0; ; ++attempt)
        {
            long received = 0;
            Interlocked.Exchange(ref progressBytes[index], 0);
            reportProgress();
            try
            {
                // The fresh probe selected the entity; If-Range prevents mixing it with a stale cached version.
                using var response = await GetAsync(null, start, end, tag, revalidate: false, ct: ct).ConfigureAwait(false);
                if (response.StatusCode is HttpStatusCode.OK or HttpStatusCode.PreconditionFailed or HttpStatusCode.RequestedRangeNotSatisfiable)
                    throw new RangeChangedException(L("下载期间服务器文件表示已变更。", "The server representation changed during the download."));
                response.EnsureSuccessStatusCode();
                if (response.StatusCode != HttpStatusCode.PartialContent ||
                    response.Headers.ETag is not { IsWeak: false } responseTag || !responseTag.Equals(tag))
                    throw new RangeChangedException(L("服务器未返回请求的数据范围。", "The server did not return the requested entity range."));
                var range = response.Content.Headers.ContentRange;
                if (range is null || !string.Equals(range.Unit, "bytes", StringComparison.OrdinalIgnoreCase) ||
                    range.From != start || range.To != end || range.Length != total)
                    throw new RangeChangedException(L("服务器返回的 Content-Range 不匹配。", "The server returned a mismatched Content-Range."));
                if (response.Content.Headers.ContentLength is long contentLength && contentLength != expected)
                    throw new RangeChangedException(L("服务器返回的范围长度不符合预期。", "The server returned an unexpected range length."));

                await using var input = await response.Content.ReadAsStreamAsync(ct).ConfigureAwait(false);
                var buffer = new byte[131072];
                while (true)
                {
                    int read = await ReadWithIdleTimeoutAsync(input, buffer, ct).ConfigureAwait(false);
                    if (read == 0) break;
                    if (received + read > expected)
                        throw new RangeChangedException(L("服务器发送的字节数超出请求。", "The server sent more bytes than requested."));
                    await RandomAccess.WriteAsync(file, buffer.AsMemory(0, read), start + received, ct).ConfigureAwait(false);
                    received += read;
                    Interlocked.Exchange(ref progressBytes[index], received);
                    reportProgress();
                }
                if (received != expected) throw new IOException(L("下载分段提前结束。", "The downloaded segment ended early."));
                RandomAccess.FlushToDisk(file);

                await stateGate.WaitAsync(ct).ConfigureAwait(false);
                try
                {
                    completed[index] = true;
                    await SavePartialStampAsync(statePath, stateTemp,
                        new PartialStamp(tag.ToString(), total, ChunkSize, completed.ToArray()), ct).ConfigureAwait(false);
                }
                finally { stateGate.Release(); }
                return;
            }
            catch (RangeChangedException) { throw; }
            catch (OperationCanceledException) when (ct.IsCancellationRequested) { throw; }
            catch (Exception ex) when (attempt + 1 < MaxAttempts && IsRetryable(ex))
            {
                Interlocked.Exchange(ref progressBytes[index], 0);
                reportProgress();
                await Task.Delay(TimeSpan.FromSeconds(1 << attempt), ct).ConfigureAwait(false);
            }
        }
    }

    private static bool IsRetryable(Exception ex)
    {
        if (ex is HttpRequestException request)
        {
            var status = request.StatusCode;
            return status is null || status == HttpStatusCode.RequestTimeout || status == HttpStatusCode.TooManyRequests ||
                status is HttpStatusCode value && (int)value >= 500;
        }
        return ex is IOException or OperationCanceledException;
    }

    private static long SegmentLength(int index, long total)
    {
        long start = (long)index * ChunkSize;
        return Math.Min(total - start, ChunkSize);
    }

    private static async Task<int> ReadWithIdleTimeoutAsync(Stream input, Memory<byte> buffer, CancellationToken ct)
    {
        using var idle = CancellationTokenSource.CreateLinkedTokenSource(ct);
        idle.CancelAfter(ReadIdleTimeout);
        return await input.ReadAsync(buffer, idle.Token).ConfigureAwait(false);
    }

    private static async Task<UpdateFile> FinalizePartialAsync(
        string partial, string partialStampPath, string partialStampTemp, string stampPath, string stampPartial,
        string path, string? localHash, EntityTagHeaderValue? tag, long? expectedSize, CancellationToken ct)
    {
        long actualSize = new FileInfo(partial).Length;
        if (expectedSize is long size && actualSize != size)
            throw new IOException(L("收到的文件长度与预期不符。", "Downloaded file length does not match the expected size."));

        long version;
        try
        {
            version = ReadVersion(partial);
            await ApkSignature.VerifyAsync(partial, ct).ConfigureAwait(false);
        }
        catch (InvalidDataException)
        {
            ClearPartial(partial, partialStampPath, partialStampTemp);
            throw;
        }
        string cloudHash = await HashAsync(partial, ct).ConfigureAwait(false);
        bool reused = localHash == cloudHash;
        ct.ThrowIfCancellationRequested();
        if (!reused) File.Move(partial, path, overwrite: true);
        else TryDelete(partial);
        if (tag is { IsWeak: false } strongTag && strongTag.Tag != "*")
        {
            await File.WriteAllTextAsync(stampPartial, JsonSerializer.Serialize(new CacheStamp(cloudHash, strongTag.ToString())), ct)
                .ConfigureAwait(false);
            File.Move(stampPartial, stampPath, overwrite: true);
        }
        else
            TryDelete(stampPath);
        TryDelete(partialStampPath);
        TryDelete(partialStampTemp);
        return new UpdateFile(path, version, reused, cloudHash);
    }

    private static PartialStamp? ReadPartialStamp(string path)
    {
        try { return JsonSerializer.Deserialize<PartialStamp>(File.ReadAllText(path)); }
        catch (IOException) { return null; }
        catch (JsonException) { return null; }
        catch (UnauthorizedAccessException) { return null; }
    }

    private static async Task SavePartialStampAsync(string path, string temp, PartialStamp stamp, CancellationToken ct)
    {
        TryDelete(temp);
        await File.WriteAllTextAsync(temp, JsonSerializer.Serialize(stamp), ct).ConfigureAwait(false);
        File.Move(temp, path, overwrite: true);
    }

    private static void ClearPartial(string partial, string statePath, string stateTemp)
    {
        TryDelete(partial);
        TryDelete(statePath);
        TryDelete(stateTemp);
    }

    public static async Task<UpdateFile> LoadLocalAsync(string path, CancellationToken ct)
    {
        using var guard = File.OpenRead(path);
        long version = await Task.Run(() => ReadVersion(path), ct).ConfigureAwait(false);
        await ApkSignature.VerifyAsync(path, ct).ConfigureAwait(false);
        return new UpdateFile(path, version, false, await HashAsync(path, ct).ConfigureAwait(false));
    }

    public async Task<FileStream> OpenVerifiedAsync(CancellationToken ct)
    {
        var input = new FileStream(Path, FileMode.Open, FileAccess.Read, FileShare.Read, 131072, true);
        try
        {
            if (Convert.ToHexString(await SHA256.HashDataAsync(input, ct).ConfigureAwait(false)) != Sha256)
                throw new InvalidDataException(L("升级文件已变化，请重新加载。", "The APK has changed. Reload it before updating."));
            await ApkSignature.VerifyAsync(Path, ct).ConfigureAwait(false);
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

    public static async Task CopyAsync(
        Stream from, Stream to, long? size, IProgress<Transfer> progress, CancellationToken ct, TimeSpan? idleTimeout = null)
    {
        var buffer = new byte[131072];
        long received = 0, last = -1;
        int read;
        while (true)
        {
            if (idleTimeout is TimeSpan timeout)
            {
                using var idle = CancellationTokenSource.CreateLinkedTokenSource(ct);
                idle.CancelAfter(timeout);
                read = await from.ReadAsync(buffer.AsMemory(), idle.Token).ConfigureAwait(false);
            }
            else
                read = await from.ReadAsync(buffer.AsMemory(), ct).ConfigureAwait(false);
            if (read == 0) break;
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
