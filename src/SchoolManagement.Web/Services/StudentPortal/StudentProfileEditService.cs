using System.Buffers.Binary;
using System.Globalization;
using Microsoft.EntityFrameworkCore;
using SchoolManagement.Web.Common;
using SchoolManagement.Web.Data;
using SchoolManagement.Web.Entities;

namespace SchoolManagement.Web.Services.StudentPortal;

public sealed record ProfileEditResult(bool Ok, string? Error = null)
{
    public static ProfileEditResult Fail(string e) => new(false, e);
}

/// <summary>Who is changing a student's profile (the student in the portal, or an administrator), for the audit.</summary>
public sealed record ProfileEditor(StudentChangeSource Source, string? UserId, string? Name, string? IpAddress);

/// <summary>
/// The only details a student may change (Decision 7 / 17): their photo and their date of birth. Changes apply at once, are
/// recorded in <see cref="StudentProfileChange"/> (old and new value, who, when, from where) and are reviewed afterwards by
/// an administrator. Every other detail is read-only for students and is never bound from a student form.
/// </summary>
public interface IStudentProfileEditService
{
    Task<ProfileEditResult> SetPhotoAsync(int studentId, IFormFile? file, ProfileEditor editor, CancellationToken ct = default);
    Task<ProfileEditResult> RemovePhotoAsync(int studentId, ProfileEditor editor, CancellationToken ct = default);
    Task<ProfileEditResult> SetBirthDateAsync(int studentId, DateOnly? birthDate, long? version, ProfileEditor editor, CancellationToken ct = default);
}

public sealed class StudentProfileEditService(SchoolDbContext db, IStudentPhotoStore photos) : IStudentProfileEditService
{
    public const int MinSide = 200;
    public const int MaxSide = 6000;
    public const int PhotoChangesPerDay = 10;

    private void Log(int studentId, StudentProfileField field, string? oldValue, string? newValue, ProfileEditor editor) =>
        db.StudentProfileChanges.Add(new StudentProfileChange
        {
            StudentId = studentId, Field = field, OldValue = Cut(oldValue, StudentProfileChange.ValueMaxLength), NewValue = Cut(newValue, StudentProfileChange.ValueMaxLength),
            Source = editor.Source, ChangedAt = DateTime.UtcNow, ActorUserId = editor.UserId, ActorName = Cut(editor.Name, StudentProfileChange.ActorMaxLength),
            IpAddress = Cut(editor.IpAddress, 64),
        });

    private async Task<string?> PhotoLimitAsync(int studentId, ProfileEditor editor, CancellationToken ct)
    {
        if (editor.Source != StudentChangeSource.Student) return null;
        var since = SchoolTime.Current.StartOfDayUtc(SchoolTime.Today);
        var n = await db.StudentProfileChanges.CountAsync(c => c.StudentId == studentId && c.Field == StudentProfileField.Photo
            && c.Source == StudentChangeSource.Student && c.ChangedAt >= since, ct);
        return n >= PhotoChangesPerDay ? $"You can change your photo up to {PhotoChangesPerDay} times a day. Try again tomorrow." : null;
    }

    public async Task<ProfileEditResult> SetPhotoAsync(int studentId, IFormFile? file, ProfileEditor editor, CancellationToken ct = default)
    {
        if (file is null || file.Length == 0) return ProfileEditResult.Fail("Choose a photo.");
        if (!await db.Students.AnyAsync(s => s.Id == studentId, ct)) return ProfileEditResult.Fail("Student not found.");
        if (await PhotoLimitAsync(studentId, editor, ct) is { } limit) return ProfileEditResult.Fail(limit);
        var (content, ext, error) = await StudentPhotoRules.ReadAsync(file, ct);
        if (content is null) return ProfileEditResult.Fail(error!);
        await using (content)
        {
            var bytes = content.ToArray();
            var size = ImageHeader.Dimensions(bytes, ext!);
            if (size is not { } wh) return ProfileEditResult.Fail("This file is not a valid JPG or PNG image.");
            if (wh.Width < MinSide || wh.Height < MinSide) return ProfileEditResult.Fail($"The photo is too small. Use one at least {MinSide} × {MinSide} pixels.");
            if (wh.Width > MaxSide || wh.Height > MaxSide) return ProfileEditResult.Fail($"The photo is too large. Use one at most {MaxSide} × {MaxSide} pixels.");
            var clean = ext == "png" ? ImageHeader.StripPng(bytes) : ImageHeader.StripJpeg(bytes);
            if (clean is null) return ProfileEditResult.Fail("This file is not a valid JPG or PNG image.");
            var had = photos.Find(studentId) is not null;
            await photos.SaveAsync(studentId, ext!, new MemoryStream(clean), ct);
            Log(studentId, StudentProfileField.Photo, had ? "Photo" : "No photo",
                $"{ext!.ToUpperInvariant()} {wh.Width}×{wh.Height}, {Math.Max(1, clean.Length / 1024).ToString(CultureInfo.InvariantCulture)} KB", editor);
            await db.SaveChangesAsync(ct);
        }
        return new ProfileEditResult(true);
    }

    public async Task<ProfileEditResult> RemovePhotoAsync(int studentId, ProfileEditor editor, CancellationToken ct = default)
    {
        if (!await db.Students.AnyAsync(s => s.Id == studentId, ct)) return ProfileEditResult.Fail("Student not found.");
        if (photos.Find(studentId) is null) return ProfileEditResult.Fail("There is no photo to remove.");
        if (await PhotoLimitAsync(studentId, editor, ct) is { } limit) return ProfileEditResult.Fail(limit);
        photos.Delete(studentId);
        Log(studentId, StudentProfileField.Photo, "Photo", "No photo", editor);
        await db.SaveChangesAsync(ct);
        return new ProfileEditResult(true);
    }

    /// <summary>The school year's reference date: 1 September of the year the current school year started.</summary>
    public static DateOnly ReferenceDate(DateOnly today) => new(today.Month >= 9 ? today.Year : today.Year - 1, 9, 1);

    public async Task<ProfileEditResult> SetBirthDateAsync(int studentId, DateOnly? birthDate, long? version, ProfileEditor editor, CancellationToken ct = default)
    {
        if (birthDate is not { } dob) return ProfileEditResult.Fail("Enter your date of birth.");
        var today = SchoolTime.Today;
        if (dob > today) return ProfileEditResult.Fail("The date of birth cannot be in the future.");
        var reference = ReferenceDate(today);
        var age = reference.Year - dob.Year - (dob > reference.AddYears(-(reference.Year - dob.Year)) ? 1 : 0);
        if (age is < 2 or > 20) return ProfileEditResult.Fail("Check the date of birth: it does not fit a school student.");

        var student = await db.Students.FirstOrDefaultAsync(s => s.Id == studentId, ct);
        if (student is null) return ProfileEditResult.Fail("Student not found.");
        if (version is { } v && student.UpdatedAt.Ticks != v) return ProfileEditResult.Fail("Your profile was changed meanwhile. Check it and try again.");
        // The school's record says the family applied after the birth (database rule): keep it consistent.
        if (student.AdmissionApplicationDate is { } applied && applied < dob)
            return ProfileEditResult.Fail("Check the date of birth: it is after the school's admission date. Ask the school if it is right.");
        if (student.BirthDate == dob) return new ProfileEditResult(true);
        var old = student.BirthDate;
        student.BirthDate = dob;
        Log(studentId, StudentProfileField.BirthDate, old?.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture), dob.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture), editor);
        try
        {
            await db.SaveChangesAsync(ct);
        }
        catch (DbUpdateException)
        {
            return ProfileEditResult.Fail("The date of birth could not be saved. Check it and try again.");
        }
        return new ProfileEditResult(true);
    }

    private static string? Cut(string? s, int max) => s is null ? null : s.Length <= max ? s : s[..max];
}

/// <summary>
/// Reads JPEG / PNG dimensions from the file header and removes embedded metadata (location, camera, text) without decoding
/// the image (no image library): JPEG APP1 (EXIF / XMP), APP3–APP13, APP15 and comments; PNG tEXt, zTXt, iTXt, eXIf and tIME
/// chunks. Colour information (JFIF, ICC profile, Adobe) and the image data are kept byte for byte.
/// </summary>
public static class ImageHeader
{
    public static (int Width, int Height)? Dimensions(byte[] b, string ext) => ext == "png" ? PngSize(b) : JpegSize(b);

    private static readonly byte[] PngSignature = [0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A];

    private static (int, int)? PngSize(byte[] b)
    {
        if (b.Length < 24 || !b.AsSpan(0, 8).SequenceEqual(PngSignature) || b[12] != (byte)'I' || b[13] != (byte)'H' || b[14] != (byte)'D' || b[15] != (byte)'R') return null;
        var w = BinaryPrimitives.ReadInt32BigEndian(b.AsSpan(16));
        var h = BinaryPrimitives.ReadInt32BigEndian(b.AsSpan(20));
        return w > 0 && h > 0 ? (w, h) : null;
    }

    private static (int, int)? JpegSize(byte[] b)
    {
        if (b.Length < 4 || b[0] != 0xFF || b[1] != 0xD8) return null;
        var i = 2;
        while (i + 4 <= b.Length)
        {
            if (b[i] != 0xFF) return null;
            var marker = b[i + 1];
            if (marker == 0xFF) { i++; continue; }
            if (marker is 0xD8 or 0x01 || marker is >= 0xD0 and <= 0xD7) { i += 2; continue; }
            var len = (b[i + 2] << 8) | b[i + 3];
            if (len < 2 || i + 2 + len > b.Length) return null;
            if (marker is >= 0xC0 and <= 0xCF && marker is not (0xC4 or 0xC8 or 0xCC))
            {
                if (len < 7) return null;
                var h = (b[i + 5] << 8) | b[i + 6];
                var w = (b[i + 7] << 8) | b[i + 8];
                return w > 0 && h > 0 ? (w, h) : null;
            }
            if (marker == 0xDA) return null; // start of scan before a frame header
            i += 2 + len;
        }
        return null;
    }

    private static bool DropJpegSegment(byte marker) =>
        marker == 0xE1 || marker is >= 0xE3 and <= 0xED || marker == 0xEF || marker == 0xFE;

    public static byte[]? StripJpeg(byte[] b)
    {
        if (b.Length < 4 || b[0] != 0xFF || b[1] != 0xD8) return null;
        using var o = new MemoryStream(b.Length);
        o.Write(b, 0, 2);
        var i = 2;
        while (i + 4 <= b.Length)
        {
            if (b[i] != 0xFF) return null;
            var marker = b[i + 1];
            if (marker == 0xFF) { i++; continue; }
            if (marker is 0x01 || marker is >= 0xD0 and <= 0xD7) { o.Write(b, i, 2); i += 2; continue; }
            var len = (b[i + 2] << 8) | b[i + 3];
            if (len < 2 || i + 2 + len > b.Length) return null;
            if (marker == 0xDA)
            {
                o.Write(b, i, b.Length - i); // the scan and everything after it, unchanged
                return o.ToArray();
            }
            if (!DropJpegSegment(marker)) o.Write(b, i, 2 + len);
            i += 2 + len;
        }
        return null;
    }

    private static readonly HashSet<string> PngDrop = new(StringComparer.Ordinal) { "tEXt", "zTXt", "iTXt", "eXIf", "tIME" };

    public static byte[]? StripPng(byte[] b)
    {
        if (b.Length < 8 || !b.AsSpan(0, 8).SequenceEqual(PngSignature)) return null;
        using var o = new MemoryStream(b.Length);
        o.Write(b, 0, 8);
        var i = 8;
        while (i + 12 <= b.Length)
        {
            var len = BinaryPrimitives.ReadInt32BigEndian(b.AsSpan(i));
            if (len < 0 || i + 12L + len > b.Length) return null;
            var type = System.Text.Encoding.ASCII.GetString(b, i + 4, 4);
            if (!PngDrop.Contains(type)) o.Write(b, i, 12 + len);
            i += 12 + len;
            if (type == "IEND") return o.ToArray();
        }
        return null;
    }
}
