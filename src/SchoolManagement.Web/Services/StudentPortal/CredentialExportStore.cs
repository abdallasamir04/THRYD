using System.Security.Cryptography;

namespace SchoolManagement.Web.Services.StudentPortal;

/// <summary>
/// Where generated student credential workbooks are kept: one .xlsx file per export, named by its random id, in a folder
/// outside the web root (App_Data/secure-exports by default, "Storage:CredentialExports" to move it), so a workbook is never a
/// static file and is reachable only through the Super Admin download action. Files stay until a Super Admin deletes them.
/// </summary>
public interface ICredentialExportStore
{
    Task WriteAsync(string id, byte[] content, CancellationToken ct = default);
    Task<byte[]?> ReadAsync(string id, CancellationToken ct = default);
    bool Exists(string id);
    void Delete(string id);
}

public sealed class DiskCredentialExportStore : ICredentialExportStore
{
    private readonly string _root;

    public DiskCredentialExportStore(IConfiguration config, IWebHostEnvironment env)
        : this(DiskTaskFileStore.RootOf(config["Storage:CredentialExports"], env, "secure-exports"))
    {
    }

    public DiskCredentialExportStore(string root)
    {
        _root = root;
        Directory.CreateDirectory(_root);
    }

    /// <summary>A new random 128-bit export id (lower-case hex): unpredictable, and safe as a file name.</summary>
    public static string NewId() => Convert.ToHexStringLower(RandomNumberGenerator.GetBytes(16));

    /// <summary>Only ids this store could have created: 32 hex characters (never a path).</summary>
    public static bool IsValidId(string? id) => id is { Length: 32 } && id.All(char.IsAsciiHexDigitLower);

    private string PathOf(string id) =>
        IsValidId(id) ? Path.Combine(_root, id + ".xlsx") : throw new ArgumentException("Not an export id.", nameof(id));

    public async Task WriteAsync(string id, byte[] content, CancellationToken ct = default)
    {
        var path = PathOf(id);
        var temp = path + ".tmp";
        await File.WriteAllBytesAsync(temp, content, ct);
        File.Move(temp, path, overwrite: true); // a reader never sees half a file
    }

    public async Task<byte[]?> ReadAsync(string id, CancellationToken ct = default)
    {
        var path = PathOf(id);
        return File.Exists(path) ? await File.ReadAllBytesAsync(path, ct) : null;
    }

    public bool Exists(string id) => File.Exists(PathOf(id));

    public void Delete(string id)
    {
        var path = PathOf(id);
        if (File.Exists(path)) File.Delete(path);
    }
}
