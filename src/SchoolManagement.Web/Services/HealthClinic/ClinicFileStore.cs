using System.Security.Cryptography;

namespace SchoolManagement.Web.Services.HealthClinic;

/// <summary>
/// Clinic file storage on disk, like the other THRYD modules' files: a folder of its own outside wwwroot
/// (<c>Storage:ClinicFiles</c>, default App_Data/clinic-files). Stored names are random (32 hex characters), so an uploaded name can
/// never choose a path. The SHA-256 recorded at upload is checked on every opening: a changed or replaced file is not returned.
/// </summary>
public interface IClinicFileStore
{
    Task<StoredClinicFile> SaveAsync(Stream content, CancellationToken ct = default);

    /// <summary>The file, or null when it does not exist or no longer matches the SHA-256 recorded at upload.</summary>
    Task<Stream?> OpenAsync(string storedName, string expectedSha256, CancellationToken ct = default);

    /// <summary>
    /// Removes a file whose database row was never saved (an upload that failed after the file was written). Never used for a
    /// file a saved row points to: clinic files are removed with a reason on their row and kept.
    /// </summary>
    void DeleteUnsaved(string storedName);

    /// <summary>
    /// Deletion after the retention period (Phase 2 photos): the file is overwritten with random bytes, then removed. The database
    /// row stays, marked destroyed, as evidence that the file existed and when it was destroyed.
    /// </summary>
    Task<bool> DestroyAsync(string storedName, CancellationToken ct = default);
}

/// <summary>A saved clinic file: its random stored name, SHA-256 (hex) and length.</summary>
public sealed record StoredClinicFile(string StoredName, string Sha256, long Length);

public sealed class ClinicFileStore : IClinicFileStore
{
    /// <summary>The largest clinic file accepted.</summary>
    public const long MaxFileBytes = 25L * 1024 * 1024;

    private readonly string _root;

    public ClinicFileStore(IConfiguration config, IWebHostEnvironment env)
        : this(DiskTaskFileStore.RootOf(config["Storage:ClinicFiles"], env, "clinic-files"))
    {
    }

    public ClinicFileStore(string root) => _root = Path.GetFullPath(root);

    public async Task<StoredClinicFile> SaveAsync(Stream content, CancellationToken ct = default)
    {
        Directory.CreateDirectory(_root);
        var name = Guid.NewGuid().ToString("N");
        var path = PathOf(name);
        try
        {
            await using var file = new FileStream(path, FileMode.CreateNew, FileAccess.Write, FileShare.None, 81920, useAsync: true);
            using var sha = IncrementalHash.CreateHash(HashAlgorithmName.SHA256);
            var buffer = new byte[81920];
            long total = 0;
            int n;
            while ((n = await content.ReadAsync(buffer, ct)) > 0)
            {
                total += n;
                if (total > MaxFileBytes) throw new InvalidOperationException("The file is too large.");
                sha.AppendData(buffer, 0, n);
                await file.WriteAsync(buffer.AsMemory(0, n), ct);
            }
            return new StoredClinicFile(name, Convert.ToHexStringLower(sha.GetHashAndReset()), total);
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
        var result = new MemoryStream();
        await using (var file = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.Read, 81920, useAsync: true))
            await file.CopyToAsync(result, ct);
        var actual = Convert.ToHexStringLower(SHA256.HashData(result.GetBuffer().AsSpan(0, (int)result.Length)));
        if (!string.Equals(actual, expectedSha256, StringComparison.OrdinalIgnoreCase))
        {
            await result.DisposeAsync();
            return null;
        }
        result.Position = 0;
        return result;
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
                RandomNumberGenerator.Fill(buffer.AsSpan(0, n));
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
