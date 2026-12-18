using System.Buffers.Binary;
using System.Diagnostics;
using System.Globalization;
using System.Security.Cryptography;
using System.Text;
using Microsoft.Extensions.Options;

namespace SchoolManagement.Web.Services.HealthClinic;

// ============================================================================ keys

/// <summary>
/// One clinic data key (AES-256). The material never leaves this assembly's crypto classes, and the key never prints it:
/// <see cref="ToString"/> shows only the version.
/// </summary>
[DebuggerDisplay("Clinic key v{Version}")]
public sealed class ClinicKey
{
    public const int SizeBytes = 32;

    internal ClinicKey(int version, byte[] material)
    {
        if (version < 1) throw new ArgumentOutOfRangeException(nameof(version));
        if (material.Length != SizeBytes) throw new ArgumentException("A clinic key is 256 bits.", nameof(material));
        Version = version;
        Material = material;
    }

    public int Version { get; }
    internal byte[] Material { get; }

    public override string ToString() => $"Clinic key v{Version}";
}

/// <summary>
/// The clinic's data keys by version: the current one encrypts, every known one decrypts. Phase 1a has only development and
/// in-memory test key rings; the production key ring (wrapped by a certificate, backed up separately) is not built.
/// </summary>
public interface IClinicKeyRing
{
    /// <summary>The ring holds a development key, never acceptable for real medical data. Known without loading any key.</summary>
    bool IsDevelopmentKey { get; }

    ClinicKey Current();

    /// <summary>The key of a version, or null when the ring does not know it.</summary>
    ClinicKey? Find(int version);
}

/// <summary>Keys held in memory only (tests). Never registered in the application.</summary>
public sealed class InMemoryClinicKeyRing : IClinicKeyRing
{
    private readonly Dictionary<int, ClinicKey> _keys;
    private readonly int _current;

    public InMemoryClinicKeyRing(int currentVersion, IReadOnlyDictionary<int, byte[]> keys, bool isDevelopmentKey = true)
    {
        _keys = keys.ToDictionary(k => k.Key, k => new ClinicKey(k.Key, k.Value.ToArray()));
        if (!_keys.ContainsKey(currentVersion)) throw new ArgumentException("The current key version must be in the ring.", nameof(currentVersion));
        _current = currentVersion;
        IsDevelopmentKey = isDevelopmentKey;
    }

    /// <summary>A ring with fresh random keys for versions 1…<paramref name="versions"/>, the last one current.</summary>
    public static InMemoryClinicKeyRing Random(int versions = 1) =>
        new(versions, Enumerable.Range(1, versions).ToDictionary(v => v, _ => RandomNumberGenerator.GetBytes(ClinicKey.SizeBytes)));

    public bool IsDevelopmentKey { get; }
    public ClinicKey Current() => _keys[_current];
    public ClinicKey? Find(int version) => _keys.GetValueOrDefault(version);
}

/// <summary>
/// The development key ring: one random AES-256 key kept in a file <b>outside the repository and the web root</b>
/// (<see cref="HealthClinicOptions.DevelopmentKeyDirectory"/>, default %LOCALAPPDATA%\THRYD\HealthClinic\dev-keys). The file is
/// created only the first time encryption is used, never at startup, and its content is never logged. Always a development
/// key: the application refuses to start with it while real medical data is approved (<see cref="HealthClinicStartup"/>).
/// </summary>
public sealed class DevelopmentClinicKeyRing : IClinicKeyRing
{
    public const int Version = 1;
    public const string FileName = "clinic-dev-key-v1.txt";
    private const string Header = "THRYD HEALTH CLINIC DEVELOPMENT KEY v1 - NOT FOR REAL MEDICAL DATA";

    private readonly string _directory;
    private readonly string _contentRoot;
    private readonly Lock _gate = new();
    private ClinicKey? _key;

    public DevelopmentClinicKeyRing(IOptions<HealthClinicOptions> options, IWebHostEnvironment env)
        : this(options.Value.DevelopmentKeyDirectory is { Length: > 0 } d ? d : HealthClinicOptions.DefaultDevelopmentKeyDirectory(), env.ContentRootPath)
    {
    }

    public DevelopmentClinicKeyRing(string directory, string contentRoot)
    {
        _directory = Path.GetFullPath(directory);
        _contentRoot = Path.GetFullPath(contentRoot);
    }

    public bool IsDevelopmentKey => true;

    public ClinicKey Current() => Load();

    public ClinicKey? Find(int version) => version == Version ? Load() : null;

    private ClinicKey Load()
    {
        lock (_gate)
        {
            if (_key is not null) return _key;
            // Never inside the application (and so never inside the repository, App_Data or wwwroot).
            var repository = Directory.GetParent(_contentRoot)?.Parent?.FullName ?? _contentRoot;
            if (IsInside(_directory, _contentRoot) || IsInside(_directory, repository))
                throw new ClinicCryptoException("The development key folder must be outside the application and its repository.");
            var path = Path.Combine(_directory, FileName);
            if (!File.Exists(path))
            {
                Directory.CreateDirectory(_directory);
                var fresh = RandomNumberGenerator.GetBytes(ClinicKey.SizeBytes);
                try
                {
                    using var file = new FileStream(path, FileMode.CreateNew, FileAccess.Write, FileShare.None);
                    using var writer = new StreamWriter(file, new UTF8Encoding(false));
                    writer.Write(Header + "\n" + Convert.ToBase64String(fresh) + "\n");
                }
                catch (IOException) when (File.Exists(path)) { /* another process created it first: read theirs */ }
                finally { CryptographicOperations.ZeroMemory(fresh); }
            }
            var lines = File.ReadAllLines(path);
            byte[] material;
            try { material = lines.Length >= 2 && lines[0] == Header ? Convert.FromBase64String(lines[1].Trim()) : []; }
            catch (FormatException) { material = []; }
            if (material.Length != ClinicKey.SizeBytes) throw new ClinicCryptoException("The development key file is not valid.");
            return _key = new ClinicKey(Version, material);
        }
    }

    private static bool IsInside(string path, string root)
    {
        var p = Path.TrimEndingDirectorySeparator(path) + Path.DirectorySeparatorChar;
        var r = Path.TrimEndingDirectorySeparator(root) + Path.DirectorySeparatorChar;
        return p.StartsWith(r, StringComparison.OrdinalIgnoreCase);
    }
}

/// <summary>
/// A clinic value or file could not be encrypted or decrypted. The message is always generic: it never contains plaintext,
/// ciphertext, key material or the associated data.
/// </summary>
public sealed class ClinicCryptoException(string message = ClinicCryptoException.Generic) : CryptographicException(message)
{
    public const string Generic = "The protected health information could not be read. It may have been changed or the key is not available.";
}

// ============================================================================ field values

/// <summary>
/// Field-level encryption of clinic text values: AES-256-GCM with a fresh random 96-bit nonce per value and a 128-bit tag.
/// Stored form: <c>v{keyVersion}:</c> + base64(nonce ‖ ciphertext ‖ tag). The associated data binds the value to its place
/// (table, column, row key) and its key version, so a value copied to another row or column does not decrypt. Any change,
/// a wrong key, an unknown version or the wrong place fails with <see cref="ClinicCryptoException"/>.
/// </summary>
public sealed class ClinicFieldCipher(IClinicKeyRing keys)
{
    public const int NonceSize = 12;
    public const int TagSize = 16;

    public string Encrypt(string plaintext, ClinicFieldContext context)
    {
        ArgumentNullException.ThrowIfNull(plaintext);
        var key = keys.Current();
        var plain = Encoding.UTF8.GetBytes(plaintext);
        var output = new byte[NonceSize + plain.Length + TagSize];
        var nonce = output.AsSpan(0, NonceSize);
        RandomNumberGenerator.Fill(nonce);
        try
        {
            using var gcm = new AesGcm(key.Material, TagSize);
            gcm.Encrypt(nonce, plain, output.AsSpan(NonceSize, plain.Length), output.AsSpan(NonceSize + plain.Length, TagSize), context.AssociatedData(key.Version));
        }
        finally { CryptographicOperations.ZeroMemory(plain); }
        return Prefix(key.Version) + Convert.ToBase64String(output);
    }

    public string Decrypt(string stored, ClinicFieldContext context)
    {
        if (!TryParse(stored, out var version, out var data)) throw new ClinicCryptoException();
        var key = keys.Find(version) ?? throw new ClinicCryptoException();
        if (data.Length < NonceSize + TagSize) throw new ClinicCryptoException();
        var cipherLength = data.Length - NonceSize - TagSize;
        var plain = new byte[cipherLength];
        try
        {
            using var gcm = new AesGcm(key.Material, TagSize);
            gcm.Decrypt(data.AsSpan(0, NonceSize), data.AsSpan(NonceSize, cipherLength), data.AsSpan(NonceSize + cipherLength, TagSize), plain, context.AssociatedData(version));
            return Encoding.UTF8.GetString(plain);
        }
        catch (CryptographicException) { throw new ClinicCryptoException(); }
        finally { CryptographicOperations.ZeroMemory(plain); }
    }

    /// <summary>The key version a stored value was written with (for re-encryption under a newer key), or null if malformed.</summary>
    public static int? VersionOf(string? stored) => TryParse(stored, out var v, out _) ? v : null;

    private static string Prefix(int version) => "v" + version.ToString(CultureInfo.InvariantCulture) + ":";

    private static bool TryParse(string? stored, out int version, out byte[] data)
    {
        version = 0;
        data = [];
        if (stored is null || stored.Length < 4 || stored[0] != 'v') return false;
        var colon = stored.IndexOf(':');
        if (colon < 2 || colon > 11) return false;
        var digits = stored.AsSpan(1, colon - 1);
        foreach (var ch in digits) if (ch is < '0' or > '9') return false;
        if (!int.TryParse(digits, NumberStyles.None, CultureInfo.InvariantCulture, out version) || version < 1) return false;
        try { data = Convert.FromBase64String(stored[(colon + 1)..]); }
        catch (FormatException) { return false; }
        return true;
    }
}

/// <summary>Where an encrypted value lives: its table, column and row key (bound into the associated data).</summary>
public sealed record ClinicFieldContext(string Table, string Column, string RowKey)
{
    internal byte[] AssociatedData(int keyVersion)
    {
        if (string.IsNullOrEmpty(Table) || string.IsNullOrEmpty(Column) || string.IsNullOrEmpty(RowKey))
            throw new ArgumentException("An encrypted value needs its table, column and row.");
        // Length-prefixed parts: "a|bc" and "ab|c" can never produce the same associated data.
        return Encoding.UTF8.GetBytes(string.Join("\u001f", "THRYD-HC-FIELD", "v" + keyVersion.ToString(CultureInfo.InvariantCulture),
            Part(Table), Part(Column), Part(RowKey)));
        static string Part(string s) => s.Length.ToString(CultureInfo.InvariantCulture) + ":" + s;
    }
}

// ============================================================================ files

/// <summary>
/// Chunked authenticated encryption of clinic files (AES-256-GCM). Layout: a header (magic "THCF", format 1, key version,
/// chunk size, a random 16-byte file id), then chunks of [plaintext length (4)] [nonce (12)] [ciphertext] [tag (16)]. Each
/// chunk's associated data binds the header, the chunk's index and whether it is the last chunk, so reordering, dropping,
/// duplicating or truncating chunks, changing the header or appending data all fail. Decryption verifies every chunk before
/// any plaintext is returned, then checks the plaintext SHA-256 recorded at upload.
/// </summary>
public sealed class ClinicFileCipher(IClinicKeyRing keys)
{
    public const int DefaultChunkSize = 64 * 1024;
    public const long MaxFileBytes = 25L * 1024 * 1024;
    private static readonly byte[] Magic = "THCF"u8.ToArray();
    private const byte FormatVersion = 1;
    private const int HeaderSize = 4 + 1 + 4 + 4 + 16;
    private const int NonceSize = 12;
    private const int TagSize = 16;

    /// <summary>Encrypts <paramref name="plaintext"/> into <paramref name="output"/>; returns the key version, plaintext SHA-256 and length.</summary>
    public async Task<ClinicFileSeal> EncryptAsync(Stream plaintext, Stream output, int chunkSize = DefaultChunkSize, CancellationToken ct = default)
    {
        if (chunkSize is < 1024 or > 1024 * 1024) throw new ArgumentOutOfRangeException(nameof(chunkSize));
        var key = keys.Current();
        var header = new byte[HeaderSize];
        Magic.CopyTo(header, 0);
        header[4] = FormatVersion;
        BinaryPrimitives.WriteInt32LittleEndian(header.AsSpan(5), key.Version);
        BinaryPrimitives.WriteInt32LittleEndian(header.AsSpan(9), chunkSize);
        RandomNumberGenerator.Fill(header.AsSpan(13, 16));
        await output.WriteAsync(header, ct);

        using var sha = IncrementalHash.CreateHash(HashAlgorithmName.SHA256);
        using var gcm = new AesGcm(key.Material, TagSize);
        var current = new byte[chunkSize];
        var next = new byte[chunkSize];
        var currentLength = await FillAsync(plaintext, current, ct);
        long index = 0, total = 0;
        while (true)
        {
            var nextLength = currentLength == chunkSize ? await FillAsync(plaintext, next, ct) : 0;
            var isLast = nextLength == 0;
            total += currentLength;
            if (total > MaxFileBytes) throw new ClinicCryptoException("The file is too large.");
            sha.AppendData(current, 0, currentLength);

            var record = new byte[4 + NonceSize + currentLength + TagSize];
            BinaryPrimitives.WriteInt32LittleEndian(record, currentLength);
            var nonce = record.AsSpan(4, NonceSize);
            RandomNumberGenerator.Fill(nonce);
            gcm.Encrypt(nonce, current.AsSpan(0, currentLength), record.AsSpan(4 + NonceSize, currentLength),
                record.AsSpan(4 + NonceSize + currentLength, TagSize), ChunkData(header, index, isLast));
            await output.WriteAsync(record, ct);
            if (isLast) break;
            (current, next) = (next, current);
            currentLength = nextLength;
            index++;
        }
        CryptographicOperations.ZeroMemory(current);
        CryptographicOperations.ZeroMemory(next);
        return new ClinicFileSeal(key.Version, Convert.ToHexStringLower(sha.GetHashAndReset()), total);
    }

    /// <summary>
    /// Decrypts and verifies a whole file into memory; returns it only when every chunk authenticates, the stream ends exactly
    /// after the last chunk, and (when given) the plaintext SHA-256 matches. Otherwise throws <see cref="ClinicCryptoException"/>.
    /// </summary>
    public async Task<MemoryStream> DecryptAsync(Stream encrypted, string? expectedSha256 = null, CancellationToken ct = default)
    {
        // The encrypted file is bounded: read it whole (refusing anything larger), so "last chunk" simply means "ends at the end".
        var data = await ReadBoundedAsync(encrypted, ct);
        if (data.Length < HeaderSize || !data.AsSpan(0, 4).SequenceEqual(Magic) || data[4] != FormatVersion) throw new ClinicCryptoException();
        var header = data[..HeaderSize];
        var version = BinaryPrimitives.ReadInt32LittleEndian(header.AsSpan(5));
        var chunkSize = BinaryPrimitives.ReadInt32LittleEndian(header.AsSpan(9));
        if (chunkSize is < 1024 or > 1024 * 1024) throw new ClinicCryptoException();
        var key = keys.Find(version) ?? throw new ClinicCryptoException();

        var result = new MemoryStream();
        using var sha = IncrementalHash.CreateHash(HashAlgorithmName.SHA256);
        using var gcm = new AesGcm(key.Material, TagSize);
        var plain = new byte[chunkSize];
        var offset = HeaderSize;
        long index = 0;
        try
        {
            while (true)
            {
                if (data.Length - offset < 4 + NonceSize + TagSize) throw new ClinicCryptoException();     // ended without a last chunk
                var length = BinaryPrimitives.ReadInt32LittleEndian(data.AsSpan(offset));
                if (length < 0 || length > chunkSize || data.Length - offset - 4 - NonceSize - TagSize < length) throw new ClinicCryptoException();
                var end = offset + 4 + NonceSize + length + TagSize;
                var isLast = end == data.Length;
                try
                {
                    gcm.Decrypt(data.AsSpan(offset + 4, NonceSize), data.AsSpan(offset + 4 + NonceSize, length),
                        data.AsSpan(offset + 4 + NonceSize + length, TagSize), plain.AsSpan(0, length), ChunkData(header, index, isLast));
                }
                catch (CryptographicException) { throw new ClinicCryptoException(); }
                if (!isLast && length != chunkSize) throw new ClinicCryptoException();
                sha.AppendData(plain, 0, length);
                await result.WriteAsync(plain.AsMemory(0, length), ct);
                if (isLast) break;
                offset = end;
                index++;
            }
            var actual = Convert.ToHexStringLower(sha.GetHashAndReset());
            if (expectedSha256 is not null && !CryptographicOperations.FixedTimeEquals(Encoding.ASCII.GetBytes(actual), Encoding.ASCII.GetBytes(expectedSha256.ToLowerInvariant())))
                throw new ClinicCryptoException();
        }
        catch
        {
            ClearAndDispose(result);
            throw;
        }
        finally
        {
            CryptographicOperations.ZeroMemory(plain);
        }
        result.Position = 0;
        return result;
    }

    /// <summary>The largest encrypted file accepted: the plaintext limit plus the header and every chunk's overhead.</summary>
    private const long MaxEncryptedBytes = MaxFileBytes + HeaderSize + (MaxFileBytes / 1024 + 1) * (4 + NonceSize + TagSize);

    private static async Task<byte[]> ReadBoundedAsync(Stream s, CancellationToken ct)
    {
        using var buffer = new MemoryStream();
        var chunk = new byte[81920];
        int n;
        while ((n = await s.ReadAsync(chunk, ct)) > 0)
        {
            if (buffer.Length + n > MaxEncryptedBytes) throw new ClinicCryptoException();
            buffer.Write(chunk, 0, n);
        }
        return buffer.ToArray();
    }

    private static byte[] ChunkData(byte[] header, long index, bool isLast)
    {
        var data = new byte[header.Length + 8 + 1];
        header.CopyTo(data, 0);
        BinaryPrimitives.WriteInt64LittleEndian(data.AsSpan(header.Length), index);
        data[^1] = isLast ? (byte)1 : (byte)0;
        return data;
    }

    private static void ClearAndDispose(MemoryStream stream)
    {
        if (stream.TryGetBuffer(out var buffer)) CryptographicOperations.ZeroMemory(buffer.AsSpan());
        stream.Dispose();
    }

    private static Task<int> FillAsync(Stream s, byte[] buffer, CancellationToken ct) => FillAsync(s, buffer.AsMemory(), ct);

    private static async Task<int> FillAsync(Stream s, Memory<byte> buffer, CancellationToken ct)
    {
        var read = 0;
        while (read < buffer.Length)
        {
            var n = await s.ReadAsync(buffer[read..], ct);
            if (n == 0) break;
            read += n;
        }
        return read;
    }
}

/// <summary>What encryption recorded about a file: the key version, the plaintext SHA-256 (hex) and its length.</summary>
public sealed record ClinicFileSeal(int KeyVersion, string Sha256, long Length);

// ============================================================================ encrypted file store

/// <summary>
/// Clinic file storage: every file encrypted with <see cref="ClinicFileCipher"/> before it touches the disk, in a folder of its
/// own outside wwwroot (<c>Storage:ClinicFiles</c>, default App_Data/clinic-files). Stored names are random (32 hex
/// characters), so an uploaded name can never choose a path. Opening verifies the whole file before returning anything.
/// </summary>
public interface IClinicFileStore
{
    Task<StoredClinicFile> SaveAsync(Stream plaintext, CancellationToken ct = default);

    /// <summary>The verified plaintext, or null when no such file exists. Tampering or a wrong hash throws <see cref="ClinicCryptoException"/>.</summary>
    Task<Stream?> OpenAsync(string storedName, string expectedSha256, CancellationToken ct = default);

    /// <summary>
    /// Removes a file whose database row was never saved (an upload that failed after the file was written). Never used for a
    /// file a saved row points to: clinic files are removed with a reason on their row and kept.
    /// </summary>
    void DeleteUnsaved(string storedName);

    /// <summary>
    /// Secure deletion after the retention period (Phase 2 photos): the encrypted file is overwritten with random bytes, then
    /// removed. The database row stays, marked destroyed, as evidence that the file existed and when it was destroyed.
    /// </summary>
    Task<bool> DestroyAsync(string storedName, CancellationToken ct = default);
}

public sealed record StoredClinicFile(string StoredName, int KeyVersion, string Sha256, long Length);

public sealed class EncryptedClinicFileStore : IClinicFileStore
{
    private readonly string _root;
    private readonly ClinicFileCipher _cipher;

    public EncryptedClinicFileStore(IConfiguration config, IWebHostEnvironment env, IClinicKeyRing keys)
        : this(DiskTaskFileStore.RootOf(config["Storage:ClinicFiles"], env, "clinic-files"), keys)
    {
    }

    public EncryptedClinicFileStore(string root, IClinicKeyRing keys)
    {
        _root = Path.GetFullPath(root);
        _cipher = new ClinicFileCipher(keys);
    }

    public async Task<StoredClinicFile> SaveAsync(Stream plaintext, CancellationToken ct = default)
    {
        Directory.CreateDirectory(_root);
        var name = Guid.NewGuid().ToString("N");
        var path = PathOf(name);
        try
        {
            await using var file = new FileStream(path, FileMode.CreateNew, FileAccess.Write, FileShare.None, 81920, useAsync: true);
            var seal = await _cipher.EncryptAsync(plaintext, file, ct: ct);
            return new StoredClinicFile(name, seal.KeyVersion, seal.Sha256, seal.Length);
        }
        catch
        {
            try { File.Delete(path); } catch (IOException) { /* nothing more to do */ }
            throw;
        }
    }

    public async Task<Stream?> OpenAsync(string storedName, string expectedSha256, CancellationToken ct = default)
    {
        var path = PathOf(storedName);
        if (!File.Exists(path)) return null;
        await using var file = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.Read, 81920, useAsync: true);
        return await _cipher.DecryptAsync(file, expectedSha256, ct);
    }

    public void DeleteUnsaved(string storedName)
    {
        try { File.Delete(PathOf(storedName)); }
        catch (IOException) { /* nothing more to do */ }
    }

    public async Task<bool> DestroyAsync(string storedName, CancellationToken ct = default)
    {
        var path = PathOf(storedName);
        if (!File.Exists(path)) return false;
        await using (var file = new FileStream(path, FileMode.Open, FileAccess.Write, FileShare.None, 81920, useAsync: true))
        {
            var buffer = new byte[81920];
            var remaining = file.Length;
            while (remaining > 0)
            {
                var n = (int)Math.Min(buffer.Length, remaining);
                System.Security.Cryptography.RandomNumberGenerator.Fill(buffer.AsSpan(0, n));
                await file.WriteAsync(buffer.AsMemory(0, n), ct);
                remaining -= n;
            }
            await file.FlushAsync(ct);
        }
        File.Delete(path);
        return true;
    }

    private string PathOf(string storedName)
    {
        if (storedName.Length != 32 || !storedName.All(Uri.IsHexDigit))
            throw new ArgumentException("Invalid stored file name.", nameof(storedName));
        return Path.Combine(_root, storedName);
    }
}
