using Microsoft.AspNetCore.Http;

namespace SchoolManagement.Web.Services;

/// <summary>A student's stored profile photo: the file, its content type and a version (last write) for cache-safe URLs.</summary>
public sealed record StudentPhoto(string Path, string ContentType, long Version)
{
    public string Url(int studentId) => $"/students/photo/{studentId}?v={Version}";
}

/// <summary>
/// Student profile photos, kept as files in a folder outside wwwroot (never served as static files), configured by
/// <c>Storage:StudentPhotos</c> (default <c>App_Data/student-photos</c>, like task attachments and HR documents). A student
/// has at most one photo, named after the student's id ("student-415.jpg"), so no database column or migration is needed
/// and an uploaded file name can never choose a path. Served only through the Students controller (Student Records access).
/// </summary>
public interface IStudentPhotoStore
{
    StudentPhoto? Find(int studentId);

    /// <summary>Saves (or replaces) the photo. <paramref name="extension"/> is "jpg" or "png" (from <see cref="StudentPhotoRules.ReadAsync"/>).</summary>
    Task SaveAsync(int studentId, string extension, Stream content, CancellationToken ct = default);

    /// <summary>Removes the photo, if any.</summary>
    void Delete(int studentId);
}

public sealed class DiskStudentPhotoStore : IStudentPhotoStore
{
    private static readonly string[] Extensions = ["jpg", "png"];
    private readonly string _root;

    public DiskStudentPhotoStore(IConfiguration config, IWebHostEnvironment env)
        : this(DiskTaskFileStore.RootOf(config["Storage:StudentPhotos"], env, "student-photos"))
    {
    }

    public DiskStudentPhotoStore(string root)
    {
        _root = root;
        Directory.CreateDirectory(_root);
    }

    public StudentPhoto? Find(int studentId)
    {
        if (studentId <= 0) return null;
        foreach (var ext in Extensions)
        {
            var path = PathOf(studentId, ext);
            if (File.Exists(path)) return new StudentPhoto(path, StudentPhotoRules.ContentType(ext), File.GetLastWriteTimeUtc(path).Ticks);
        }
        return null;
    }

    public async Task SaveAsync(int studentId, string extension, Stream content, CancellationToken ct = default)
    {
        if (studentId <= 0) throw new ArgumentOutOfRangeException(nameof(studentId));
        if (!Extensions.Contains(extension)) throw new ArgumentException("Only jpg and png photos are stored.", nameof(extension));
        // Written to a temporary file first, then moved into place: a failed upload never leaves half a photo.
        var temp = Path.Combine(_root, $"student-{studentId}.{Guid.NewGuid():N}.tmp");
        content.Position = 0;
        await using (var file = new FileStream(temp, FileMode.CreateNew, FileAccess.Write, FileShare.None, 81920, useAsync: true))
            await content.CopyToAsync(file, ct);
        foreach (var other in Extensions.Where(e => e != extension)) TryDelete(PathOf(studentId, other));
        File.Move(temp, PathOf(studentId, extension), overwrite: true);
    }

    public void Delete(int studentId)
    {
        if (studentId <= 0) return;
        foreach (var ext in Extensions) TryDelete(PathOf(studentId, ext));
    }

    private string PathOf(int studentId, string ext) => Path.Combine(_root, $"student-{studentId}.{ext}");

    private static void TryDelete(string path)
    {
        try { File.Delete(path); }
        catch (IOException) { /* in use: the next save or delete replaces it */ }
    }
}

/// <summary>What a student photo may be: a JPG or PNG image whose content matches its type, at most <see cref="MaxBytes"/>.</summary>
public static class StudentPhotoRules
{
    public const long MaxBytes = 5 * 1024 * 1024;
    public const string Accept = "image/jpeg,image/png,.jpg,.jpeg,.png";

    public static string ContentType(string extension) => extension == "png" ? "image/png" : "image/jpeg";

    /// <summary>The checked photo in memory with its stored extension ("jpg" / "png"), or the reason it is refused.</summary>
    public static async Task<(MemoryStream? Content, string? Extension, string? Error)> ReadAsync(IFormFile file, CancellationToken ct = default)
    {
        var ext = TaskAttachmentRules.ExtensionOf(file.FileName);
        if (ext is not ("jpg" or "jpeg" or "png")) return (null, null, "Use a JPG or PNG photo.");
        if (file.Length == 0) return (null, null, "This photo is empty. Choose another file.");
        if (file.Length > MaxBytes) return (null, null, "The photo is larger than 5 MB. Choose a smaller photo.");
        var content = new MemoryStream();
        await file.CopyToAsync(content, ct);
        var head = content.GetBuffer().AsSpan(0, (int)Math.Min(content.Length, 4096));
        if (TaskAttachmentRules.CheckContent(ext, head, content) is not null)
        {
            await content.DisposeAsync();
            return (null, null, "This file is not a valid JPG or PNG image.");
        }
        content.Position = 0;
        return (content, ext == "png" ? "png" : "jpg", null);
    }
}
