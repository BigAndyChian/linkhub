using System.Buffers.Binary;
using System.Security.Cryptography;
using System.Security.Cryptography.X509Certificates;

namespace LinkHubUpdater;

internal static class ApkSignature
{
    private const long ChunkSize = 1024 * 1024;
    private const int MaxSigningBlockBytes = 64 * 1024 * 1024;
    private const uint V2BlockId = 0x7109871a;
    private const uint V3BlockId = 0xf05368c0;
    private static readonly byte[] Magic = "APK Sig Block 42"u8.ToArray();
    private static readonly string[] PinnedCertificates =
    [
        // CN=Yejing, OU=LinkLink, O=LinkLink (SHA-256 of the X.509 certificate)
        "4804D0E1EAAA845204DEB96AF81C3864F0F5C5EFD52F0DCB4FBD605E15C88531"
    ];

    internal static IReadOnlyCollection<string> TrustedCertificateSha256 { get; set; } = PinnedCertificates;

    private readonly record struct SignatureAlgorithm(uint Id, bool Ecdsa, bool Pss, HashAlgorithmName Hash);

    private sealed record ParsedSigner(string Fingerprint, List<(SignatureAlgorithm Algorithm, byte[] Digest)> Verified);

    private sealed record ZipLayout(
        long FileLength,
        long EocdOffset,
        long CentralDirectoryOffset,
        long CentralDirectorySize,
        long SigningBlockOffset,
        long SigningBlockSize)
    {
        public long PairsLength => SigningBlockSize - 24;
    }

    private ref struct Reader(ReadOnlySpan<byte> data)
    {
        private ReadOnlySpan<byte> _data = data;

        public readonly ReadOnlySpan<byte> Remaining => _data;

        public uint ReadUInt32()
        {
            if (_data.Length < 4) throw Invalid();
            uint value = BinaryPrimitives.ReadUInt32LittleEndian(_data);
            _data = _data[4..];
            return value;
        }

        public ReadOnlySpan<byte> ReadLengthPrefixed()
        {
            uint length = ReadUInt32();
            if (length > int.MaxValue || _data.Length < (int)length) throw Invalid();
            var value = _data[..(int)length];
            _data = _data[(int)length..];
            return value;
        }
    }

    public static Task<string> VerifyAsync(string path, CancellationToken ct) =>
        VerifyAsync(path, TrustedCertificateSha256, ct);

    internal static async Task<string> VerifyAsync(string path, IReadOnlyCollection<string> trustedFingerprints, CancellationToken ct)
    {
        await using var stream = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.Read, 131072,
            FileOptions.Asynchronous | FileOptions.RandomAccess);
        var layout = await ReadLayoutAsync(stream, ct).ConfigureAwait(false);
        byte[] pairs = new byte[checked((int)layout.PairsLength)];
        await ReadExactAsync(stream.SafeFileHandle, pairs, layout.SigningBlockOffset + 8, ct).ConfigureAwait(false);

        byte[]? v2 = null, v3 = null;
        int position = 0;
        while (position < pairs.Length)
        {
            if (pairs.Length - position < 12) throw Invalid();
            ulong pairSize = BinaryPrimitives.ReadUInt64LittleEndian(pairs.AsSpan(position, 8));
            if (pairSize < 4 || pairSize > (ulong)(pairs.Length - position - 8)) throw Invalid();
            uint id = BinaryPrimitives.ReadUInt32LittleEndian(pairs.AsSpan(position + 8, 4));
            int valueLength = (int)pairSize - 4;
            if (id == V2BlockId)
            {
                if (v2 is not null) throw Invalid();
                v2 = pairs.AsSpan(position + 12, valueLength).ToArray();
            }
            else if (id == V3BlockId)
            {
                if (v3 is not null) throw Invalid();
                v3 = pairs.AsSpan(position + 12, valueLength).ToArray();
            }
            position += 8 + (int)pairSize;
        }
        if (position != pairs.Length || (v2 is null && v3 is null)) throw Missing();

        var signers = new List<ParsedSigner>();
        if (v2 is not null) signers.AddRange(ParseBlock(v2));
        if (v3 is not null) signers.AddRange(ParseBlock(v3));
        if (signers.Count == 0) throw Invalid();

        var contentDigests = new Dictionary<HashAlgorithmName, byte[]>();
        foreach (var signer in signers)
        {
            foreach (var (algorithm, expectedDigest) in signer.Verified)
            {
                if (!contentDigests.TryGetValue(algorithm.Hash, out byte[]? computedDigest))
                {
                    computedDigest = await ComputeChunkedDigestAsync(stream, layout, algorithm.Hash, ct).ConfigureAwait(false);
                    contentDigests[algorithm.Hash] = computedDigest;
                }
                if (!CryptographicOperations.FixedTimeEquals(computedDigest, expectedDigest)) throw Invalid();
            }
        }
        foreach (var signer in signers)
            if (!trustedFingerprints.Any(trusted => trusted.Equals(signer.Fingerprint, StringComparison.OrdinalIgnoreCase)))
                throw Untrusted();
        return signers[0].Fingerprint;
    }

    private static async Task<ZipLayout> ReadLayoutAsync(FileStream stream, CancellationToken ct)
    {
        long fileLength = stream.Length;
        if (fileLength < 22 + 24) throw Invalid();
        int tailLength = (int)Math.Min(fileLength, 22 + 65535);
        byte[] tail = new byte[tailLength];
        await ReadExactAsync(stream.SafeFileHandle, tail, fileLength - tailLength, ct).ConfigureAwait(false);

        int eocd = -1;
        for (int i = tailLength - 22; i >= 0; --i)
        {
            if (BinaryPrimitives.ReadUInt32LittleEndian(tail.AsSpan(i, 4)) == 0x06054b50 &&
                i + 22 + BinaryPrimitives.ReadUInt16LittleEndian(tail.AsSpan(i + 20, 2)) == tailLength)
            {
                eocd = i;
                break;
            }
        }
        if (eocd < 0) throw Invalid();
        ushort disk = BinaryPrimitives.ReadUInt16LittleEndian(tail.AsSpan(eocd + 4, 2));
        ushort cdDisk = BinaryPrimitives.ReadUInt16LittleEndian(tail.AsSpan(eocd + 6, 2));
        ushort entriesOnDisk = BinaryPrimitives.ReadUInt16LittleEndian(tail.AsSpan(eocd + 8, 2));
        ushort totalEntries = BinaryPrimitives.ReadUInt16LittleEndian(tail.AsSpan(eocd + 10, 2));
        uint cdSize = BinaryPrimitives.ReadUInt32LittleEndian(tail.AsSpan(eocd + 12, 4));
        uint cdOffset = BinaryPrimitives.ReadUInt32LittleEndian(tail.AsSpan(eocd + 16, 4));
        if (disk != 0 || cdDisk != 0 || entriesOnDisk != totalEntries ||
            totalEntries == ushort.MaxValue || cdSize == uint.MaxValue || cdOffset == uint.MaxValue)
            throw Invalid();

        long eocdOffset = fileLength - tailLength + eocd;
        if (cdOffset < 24 || (long)cdOffset + cdSize > eocdOffset) throw Invalid();

        byte[] trailer = new byte[24];
        await ReadExactAsync(stream.SafeFileHandle, trailer, cdOffset - 24, ct).ConfigureAwait(false);
        if (!trailer.AsSpan(8, 16).SequenceEqual(Magic)) throw Missing();
        ulong blockSize = BinaryPrimitives.ReadUInt64LittleEndian(trailer.AsSpan(0, 8));
        if (blockSize < 24 || blockSize > MaxSigningBlockBytes || blockSize > (ulong)(cdOffset - 8)) throw Invalid();
        long blockOffset = cdOffset - (long)blockSize - 8;
        byte[] leading = new byte[8];
        await ReadExactAsync(stream.SafeFileHandle, leading, blockOffset, ct).ConfigureAwait(false);
        if (BinaryPrimitives.ReadUInt64LittleEndian(leading) != blockSize) throw Invalid();
        return new ZipLayout(fileLength, eocdOffset, cdOffset, cdSize, blockOffset, (long)blockSize);
    }

    private static List<ParsedSigner> ParseBlock(byte[] block)
    {
        var result = new List<ParsedSigner>();
        var root = new Reader(block);
        var signers = new Reader(root.ReadLengthPrefixed());
        if (root.Remaining.Length != 0) throw Invalid();
        while (signers.Remaining.Length > 0)
        {
            var signer = new Reader(signers.ReadLengthPrefixed());
            byte[] signedData = signer.ReadLengthPrefixed().ToArray();
            var signatureSequence = new Reader(signer.ReadLengthPrefixed());
            byte[] publicKey = signer.ReadLengthPrefixed().ToArray();
            if (signer.Remaining.Length != 0 || publicKey.Length == 0) throw Invalid();

            var signed = new Reader(signedData);
            var digestSequence = new Reader(signed.ReadLengthPrefixed());
            var digests = new Dictionary<uint, byte[]>();
            while (digestSequence.Remaining.Length > 0)
            {
                var record = new Reader(digestSequence.ReadLengthPrefixed());
                uint algorithmId = record.ReadUInt32();
                byte[] digest = record.ReadLengthPrefixed().ToArray();
                if (record.Remaining.Length != 0 || digests.ContainsKey(algorithmId)) throw Invalid();
                digests[algorithmId] = digest;
            }

            var certificateSequence = new Reader(signed.ReadLengthPrefixed());
            byte[]? signerCertificate = null;
            int certificateCount = 0;
            while (certificateSequence.Remaining.Length > 0)
            {
                byte[] certificate = certificateSequence.ReadLengthPrefixed().ToArray();
                if (certificateCount++ == 0) signerCertificate = certificate;
            }
            if (signerCertificate is null) throw Invalid();
            // Optional scheme-specific fields (additional attributes, v3 SDK range) follow the
            // certificates. They are covered by the signature and digest above, so leave them intact.

            X509Certificate2 x509;
            try { x509 = X509CertificateLoader.LoadCertificate(signerCertificate); }
            catch (Exception ex) when (ex is CryptographicException or ArgumentException) { throw Invalid(); }
            using var x509Scope = x509;
            byte[] certificateKey;
            try { certificateKey = x509.PublicKey.ExportSubjectPublicKeyInfo(); }
            catch (Exception ex) when (ex is CryptographicException or ArgumentException) { throw Invalid(); }
            if (!certificateKey.AsSpan().SequenceEqual(publicKey)) throw Invalid();
            string fingerprint = Convert.ToHexString(SHA256.HashData(signerCertificate));

            var signatures = new Dictionary<uint, byte[]>();
            while (signatureSequence.Remaining.Length > 0)
            {
                var record = new Reader(signatureSequence.ReadLengthPrefixed());
                uint algorithmId = record.ReadUInt32();
                byte[] signature = record.ReadLengthPrefixed().ToArray();
                if (record.Remaining.Length != 0 || signatures.ContainsKey(algorithmId)) throw Invalid();
                signatures[algorithmId] = signature;
            }

            var verified = new List<(SignatureAlgorithm, byte[])>();
            foreach (var (algorithmId, signature) in signatures)
            {
                if (!TryGetAlgorithm(algorithmId, out var algorithm)) continue;
                if (!digests.TryGetValue(algorithmId, out byte[]? expectedDigest)) throw Invalid();
                if (!VerifySignature(publicKey, algorithm, signedData, signature)) throw Invalid();
                verified.Add((algorithm, expectedDigest));
            }
            if (verified.Count == 0) throw Invalid();
            result.Add(new ParsedSigner(fingerprint, verified));
        }
        if (result.Count == 0) throw Invalid();
        return result;
    }

    private static bool TryGetAlgorithm(uint id, out SignatureAlgorithm algorithm)
    {
        algorithm = id switch
        {
            0x0101 => new(id, false, true, HashAlgorithmName.SHA256),
            0x0102 => new(id, false, true, HashAlgorithmName.SHA512),
            0x0103 => new(id, false, false, HashAlgorithmName.SHA256),
            0x0104 => new(id, false, false, HashAlgorithmName.SHA512),
            0x0201 => new(id, true, false, HashAlgorithmName.SHA256),
            0x0202 => new(id, true, false, HashAlgorithmName.SHA512),
            _ => default
        };
        return algorithm.Id != 0;
    }

    private static bool VerifySignature(ReadOnlySpan<byte> publicKey, SignatureAlgorithm algorithm,
        ReadOnlySpan<byte> data, ReadOnlySpan<byte> signature)
    {
        try
        {
            if (algorithm.Ecdsa)
            {
                using var ecdsa = ECDsa.Create();
                ecdsa.ImportSubjectPublicKeyInfo(publicKey, out int read);
                if (read != publicKey.Length) return false;
                return ecdsa.VerifyData(data, signature, algorithm.Hash, DSASignatureFormat.Rfc3279DerSequence);
            }
            using var rsa = RSA.Create();
            rsa.ImportSubjectPublicKeyInfo(publicKey, out int rsaRead);
            if (rsaRead != publicKey.Length) return false;
            return rsa.VerifyData(data, signature, algorithm.Hash,
                algorithm.Pss ? RSASignaturePadding.Pss : RSASignaturePadding.Pkcs1);
        }
        catch (CryptographicException) { return false; }
        catch (ArgumentException) { return false; }
    }

    private static async Task<byte[]> ComputeChunkedDigestAsync(FileStream stream, ZipLayout layout,
        HashAlgorithmName algorithm, CancellationToken ct)
    {
        long[] offsets = [0, layout.CentralDirectoryOffset, layout.EocdOffset];
        long[] lengths = [layout.SigningBlockOffset, layout.CentralDirectorySize, layout.FileLength - layout.EocdOffset];
        long chunkCount = 0;
        foreach (long length in lengths)
            chunkCount += (length + ChunkSize - 1) / ChunkSize;
        if (chunkCount <= 0 || chunkCount > uint.MaxValue) throw Invalid();
        if (layout.SigningBlockOffset > uint.MaxValue) throw Invalid();

        using var total = IncrementalHash.CreateHash(algorithm);
        byte[] prefix = new byte[5];
        prefix[0] = 0x5a;
        BinaryPrimitives.WriteUInt32LittleEndian(prefix.AsSpan(1), (uint)chunkCount);
        total.AppendData(prefix);

        byte[] buffer = new byte[ChunkSize];
        using var chunk = IncrementalHash.CreateHash(algorithm);
        for (int section = 0; section < offsets.Length; ++section)
        {
            long offset = offsets[section], remaining = lengths[section];
            bool firstChunk = true;
            while (remaining > 0)
            {
                int length = (int)Math.Min(ChunkSize, remaining);
                await ReadExactAsync(stream.SafeFileHandle, buffer.AsMemory(0, length), offset, ct).ConfigureAwait(false);
                if (section == 2 && firstChunk)
                {
                    if (length < 22) throw Invalid();
                    BinaryPrimitives.WriteUInt32LittleEndian(buffer.AsSpan(16, 4), (uint)layout.SigningBlockOffset);
                }
                firstChunk = false;
                prefix[0] = 0xa5;
                BinaryPrimitives.WriteUInt32LittleEndian(prefix.AsSpan(1), (uint)length);
                chunk.AppendData(prefix);
                chunk.AppendData(buffer.AsSpan(0, length));
                total.AppendData(chunk.GetHashAndReset());
                offset += length;
                remaining -= length;
            }
        }
        return total.GetHashAndReset();
    }

    private static async ValueTask ReadExactAsync(Microsoft.Win32.SafeHandles.SafeFileHandle handle, Memory<byte> buffer,
        long offset, CancellationToken ct)
    {
        int read = 0;
        while (read < buffer.Length)
        {
            int count = await RandomAccess.ReadAsync(handle, buffer[read..], offset + read, ct).ConfigureAwait(false);
            if (count <= 0) throw Invalid();
            read += count;
        }
    }

    private static InvalidDataException Invalid() =>
        new(L("APK 签名校验失败，文件可能已损坏或被篡改。", "APK signature verification failed. The file may be corrupted or modified."));

    private static InvalidDataException Missing() =>
        new(L("APK 缺少有效的 v2/v3 签名（未签名或仅使用旧版签名）。", "APK is not signed with APK Signature Scheme v2/v3."));

    private static InvalidDataException Untrusted() =>
        new(L("APK 签名证书不受信任。", "APK signer certificate is not trusted."));
}
