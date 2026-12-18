using System.ComponentModel.DataAnnotations;
using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using QuestPDF.Fluent;
using QuestPDF.Helpers;
using QuestPDF.Infrastructure;
using SchoolManagement.Web.Common;
using SchoolManagement.Web.Data;
using SchoolManagement.Web.Entities;
using SchoolManagement.Web.Services.Erp;
using SchoolManagement.Web.Services.Pdf;

namespace SchoolManagement.Web.Services.StudentAffairs;

/// <summary>
/// The official header printed on certificates. Every value comes from Student Affairs → Settings and stays empty until the
/// school provides it: THRYD never fills in a directorate, administration, Arabic school name or signatory.
/// </summary>
public sealed class OfficialHeader
{
    public const string DirectorateKey = "Official:DirectorateAr";
    public const string AdministrationKey = "Official:AdministrationAr";
    public const string SchoolNameArKey = "Official:SchoolNameAr";
    public const string SchoolNameEnKey = "Official:SchoolNameEn";
    public const string SignatoryNameKey = "Official:SignatoryName";
    public const string SignatoryTitleKey = "Official:SignatoryTitle";

    [StringLength(150)] public string? DirectorateAr { get; set; }
    [StringLength(150)] public string? AdministrationAr { get; set; }
    [StringLength(200)] public string? SchoolNameAr { get; set; }
    [StringLength(200)] public string? SchoolNameEn { get; set; }
    [StringLength(150)] public string? SignatoryName { get; set; }
    [StringLength(150)] public string? SignatoryTitle { get; set; }

    /// <summary>What is still missing before a certificate can be issued.</summary>
    public IReadOnlyList<string> Missing()
    {
        var list = new List<string>();
        if (string.IsNullOrWhiteSpace(DirectorateAr)) list.Add("Directorate (مديرية)");
        if (string.IsNullOrWhiteSpace(AdministrationAr)) list.Add("Educational administration (إدارة تعليمية)");
        if (string.IsNullOrWhiteSpace(SchoolNameAr)) list.Add("School name in Arabic");
        if (string.IsNullOrWhiteSpace(SignatoryName)) list.Add("Signatory name");
        if (string.IsNullOrWhiteSpace(SignatoryTitle)) list.Add("Signatory title");
        return list;
    }

    public static async Task<OfficialHeader> LoadAsync(SchoolDbContext db, CancellationToken ct)
    {
        var keys = new[] { DirectorateKey, AdministrationKey, SchoolNameArKey, SchoolNameEnKey, SignatoryNameKey, SignatoryTitleKey };
        var values = await db.Settings.AsNoTracking().Where(s => keys.Contains(s.Key)).ToDictionaryAsync(s => s.Key, s => s.Value, ct);
        return new OfficialHeader
        {
            DirectorateAr = values.GetValueOrDefault(DirectorateKey), AdministrationAr = values.GetValueOrDefault(AdministrationKey),
            SchoolNameAr = values.GetValueOrDefault(SchoolNameArKey), SchoolNameEn = values.GetValueOrDefault(SchoolNameEnKey),
            SignatoryName = values.GetValueOrDefault(SignatoryNameKey), SignatoryTitle = values.GetValueOrDefault(SignatoryTitleKey),
        };
    }
}

/// <summary>What an issued certificate printed (stored as JSON so a reprint is identical).</summary>
public sealed record CertificateSnapshot(string StudentName, string? StudentNameAr, string ClassName, string GradeLabel, string? AcademicYear,
    DateOnly? BirthDate, string? Nationality, string SchoolNameEn, OfficialHeaderSnapshot Header, string? AddressedTo, string? Purpose, DateOnly IssuedOn);

public sealed record OfficialHeaderSnapshot(string DirectorateAr, string AdministrationAr, string SchoolNameAr, string SignatoryName, string SignatoryTitle);

public sealed class CertificateForm
{
    public int StudentId { get; set; }
    public string? StudentName { get; set; }
    [StringLength(IssuedCertificate.TextMaxLength)] public string? AddressedTo { get; set; }
    [StringLength(IssuedCertificate.TextMaxLength)] public string? Purpose { get; set; }
    public IReadOnlyList<string> MissingHeader { get; set; } = [];
}

public sealed record CertificateRow(int Id, string Serial, int StudentId, string StudentName, string ClassName, DateTime IssuedAt, string? IssuedBy,
    string? AddressedTo, bool Voided, string? VoidReason);

public interface ICertificateService
{
    Task<OfficialHeader> HeaderAsync(CancellationToken ct = default);
    Task<ServiceResult> SaveHeaderAsync(OfficialHeader header, CancellationToken ct = default);
    Task<CertificateForm?> FormAsync(int studentId, CancellationToken ct = default);
    Task<ServiceResult> IssueAsync(CertificateForm form, CancellationToken ct = default);
    Task<(byte[] Pdf, string FileName)?> PdfAsync(int certificateId, bool reprint, CancellationToken ct = default);
    Task<ServiceResult> VoidAsync(int certificateId, string? reason, CancellationToken ct = default);
    Task<IReadOnlyList<CertificateRow>> LogAsync(CancellationToken ct = default);
}

public sealed class CertificateService(SchoolDbContext db, IStudentAffairsAccess access, ISerialNumberService serials, IModuleActivityLog activity,
    ISettingsService settings, ICurrentUser user, IWebHostEnvironment env) : ICertificateService
{
    public Task<OfficialHeader> HeaderAsync(CancellationToken ct = default) => OfficialHeader.LoadAsync(db, ct);

    public async Task<ServiceResult> SaveHeaderAsync(OfficialHeader header, CancellationToken ct = default)
    {
        await access.EnsureAsync(StudentAffairsPermission.SettingsManage, ct);
        var values = new Dictionary<string, string?>
        {
            [OfficialHeader.DirectorateKey] = SaText.Clean(header.DirectorateAr, 150),
            [OfficialHeader.AdministrationKey] = SaText.Clean(header.AdministrationAr, 150),
            [OfficialHeader.SchoolNameArKey] = SaText.Clean(header.SchoolNameAr, 200),
            [OfficialHeader.SchoolNameEnKey] = SaText.Clean(header.SchoolNameEn, 200),
            [OfficialHeader.SignatoryNameKey] = SaText.Clean(header.SignatoryName, 150),
            [OfficialHeader.SignatoryTitleKey] = SaText.Clean(header.SignatoryTitle, 150),
        };
        var existing = await db.Settings.Where(s => values.Keys.Contains(s.Key)).ToDictionaryAsync(s => s.Key, ct);
        foreach (var (key, value) in values)
        {
            if (existing.TryGetValue(key, out var row)) row.Value = value;
            else if (value is not null) db.Settings.Add(new AppSetting { Key = key, Value = value });
        }
        activity.Add(ErpModule.StudentAffairs, "Settings", 0, "Certificate header saved", $"{values.Count(v => v.Value is not null)} of {values.Count} values set");
        await db.SaveChangesAsync(ct);
        return ServiceResult.Ok();
    }

    public async Task<CertificateForm?> FormAsync(int studentId, CancellationToken ct = default)
    {
        var student = await SaStudents.FindAsync(db, access, StudentAffairsPermission.CertificatesIssue, studentId, ct);
        if (student is null) return null;
        return new CertificateForm { StudentId = studentId, StudentName = $"{student.FullName} · {student.ClassName}", MissingHeader = (await HeaderAsync(ct)).Missing() };
    }

    public async Task<ServiceResult> IssueAsync(CertificateForm form, CancellationToken ct = default)
    {
        var student = await SaStudents.FindAsync(db, access, StudentAffairsPermission.CertificatesIssue, form.StudentId, ct);
        if (student is null) return ServiceResult.Fail("", "This student no longer exists.");
        if (student.Status != StudentStatus.Active) return ServiceResult.Fail("", "An enrolment certificate is issued only for a current student.");
        var header = await HeaderAsync(ct);
        if (header.Missing() is { Count: > 0 } missing)
            return ServiceResult.Fail("", $"Complete the certificate header in Student Affairs → Settings first: {string.Join(", ", missing)}.");
        var reg = await db.StudentRegistrations.AsNoTracking().FirstOrDefaultAsync(r => r.StudentId == form.StudentId, ct);
        var birth = await db.Students.Where(s => s.Id == form.StudentId).Select(s => s.BirthDate).FirstAsync(ct);
        var profile = await settings.GetProfileAsync(ct);
        var today = SchoolTime.Current.Today;
        var snapshot = new CertificateSnapshot(student.FullName, reg?.FullNameAr, student.ClassName, GradeStage.Label(GradeStage.OfClass(student.ClassName)),
            profile.AcademicYear, birth, reg?.Nationality, header.SchoolNameEn ?? profile.SchoolName,
            new OfficialHeaderSnapshot(header.DirectorateAr!, header.AdministrationAr!, header.SchoolNameAr!, header.SignatoryName!, header.SignatoryTitle!),
            SaText.Clean(form.AddressedTo, IssuedCertificate.TextMaxLength), SaText.Clean(form.Purpose, IssuedCertificate.TextMaxLength), today);

        await using var tx = await db.Database.BeginTransactionAsync(ct);
        var cert = new IssuedCertificate
        {
            SerialNumber = await serials.NextAsync("CERT", today.Year, ct), Type = CertificateType.Enrollment, StudentId = form.StudentId,
            AddressedTo = snapshot.AddressedTo, Purpose = snapshot.Purpose, SnapshotJson = JsonSerializer.Serialize(snapshot),
            IssuedAt = SchoolTime.Current.UtcNow, IssuedBy = user.AccountName(), IssuedByStaffId = user.StaffId,
        };
        db.IssuedCertificates.Add(cert);
        await db.SaveChangesAsync(ct);
        activity.Add(ErpModule.StudentAffairs, StudentRecordService.RecordType, form.StudentId, "Enrolment certificate issued", $"{cert.SerialNumber}{(cert.AddressedTo is null ? "" : $" · to {cert.AddressedTo}")}");
        await db.SaveChangesAsync(ct);
        await tx.CommitAsync(ct);
        return ServiceResult.Ok(cert.Id);
    }

    private async Task<IssuedCertificate?> FindAsync(int id, StudentAffairsPermission permission, CancellationToken ct)
    {
        await access.EnsureAsync(permission, ct);
        var cert = await db.IssuedCertificates.Include(c => c.Student).FirstOrDefaultAsync(c => c.Id == id, ct);
        if (cert is null) return null;
        var reach = await access.StudentsAsync(permission, ct);
        return reach.CoversClass(cert.Student.SchoolClassId) ? cert : null;
    }

    public async Task<(byte[] Pdf, string FileName)?> PdfAsync(int certificateId, bool reprint, CancellationToken ct = default)
    {
        var cert = await FindAsync(certificateId, StudentAffairsPermission.DocumentsView, ct);
        if (cert is null) return null;
        var snapshot = JsonSerializer.Deserialize<CertificateSnapshot>(cert.SnapshotJson)!;
        if (reprint)
        {
            cert.ReprintCount++;
            activity.Add(ErpModule.StudentAffairs, StudentRecordService.RecordType, cert.StudentId, "Certificate printed", cert.SerialNumber);
            await db.SaveChangesAsync(ct);
        }
        var logo = env.WebRootFileProvider.GetFileInfo("img/moe-logo.png");
        byte[]? logoBytes = null;
        if (logo.Exists)
        {
            await using var s = logo.CreateReadStream();
            using var ms = new MemoryStream();
            await s.CopyToAsync(ms, ct);
            logoBytes = ms.ToArray();
        }
        return (CertificatePdf.Render(cert.SerialNumber, snapshot, cert.VoidedAt is not null, logoBytes), $"{cert.SerialNumber}.pdf");
    }

    public async Task<ServiceResult> VoidAsync(int certificateId, string? reason, CancellationToken ct = default)
    {
        var cert = await FindAsync(certificateId, StudentAffairsPermission.CertificatesVoid, ct);
        if (cert is null) return ServiceResult.Fail("", "This certificate no longer exists.");
        if (cert.VoidedAt is not null) return ServiceResult.Fail("", "This certificate is already void.");
        reason = SaText.Clean(reason, IssuedCertificate.TextMaxLength);
        if (reason is null) return ServiceResult.Fail("reason", "Give the reason for voiding.");
        cert.VoidedAt = SchoolTime.Current.UtcNow;
        cert.VoidedBy = user.AccountName();
        cert.VoidReason = reason;
        activity.Add(ErpModule.StudentAffairs, StudentRecordService.RecordType, cert.StudentId, "Certificate voided", $"{cert.SerialNumber} · {reason}");
        await db.SaveChangesAsync(ct);
        return ServiceResult.Ok(cert.Id);
    }

    public async Task<IReadOnlyList<CertificateRow>> LogAsync(CancellationToken ct = default)
    {
        await access.EnsureAsync(StudentAffairsPermission.DocumentsView, ct);
        var reach = await access.StudentsAsync(StudentAffairsPermission.DocumentsView, ct);
        return await reach.Filter(db.IssuedCertificates.AsNoTracking(), c => c.Student.SchoolClassId).OrderByDescending(c => c.IssuedAt).Take(100)
            .Select(c => new CertificateRow(c.Id, c.SerialNumber, c.StudentId, c.Student.FullName, c.Student.SchoolClass.Name, c.IssuedAt, c.IssuedBy, c.AddressedTo,
                c.VoidedAt != null, c.VoidReason)).ToListAsync(ct);
    }
}

/// <summary>The enrolment certificate: official Arabic header (right to left), English and Arabic statements, signatory block.</summary>
public static class CertificatePdf
{
    private static readonly string[] Fonts = ["Noto Sans Arabic", "Manrope", "Lato"];

    public static byte[] Render(string serial, CertificateSnapshot s, bool voided, byte[]? logo)
    {
        PdfExportService.EnsureConfigured();
        var arabicName = s.StudentNameAr ?? s.StudentName;
        return Document.Create(doc => doc.Page(page =>
        {
            page.Size(PageSizes.A4);
            page.Margin(42);
            page.DefaultTextStyle(x => x.FontFamily(Fonts).FontSize(11).FontColor("#131829").LineHeight(1.4f));
            page.Header().Row(row =>
            {
                row.RelativeItem().AlignLeft().Column(c =>
                {
                    c.Item().Text(s.SchoolNameEn).SemiBold().FontSize(12);
                    c.Item().Text($"No. {serial}").FontSize(9).FontColor("#5b6275");
                    c.Item().Text($"Date: {s.IssuedOn:d MMMM yyyy}").FontSize(9).FontColor("#5b6275");
                });
                if (logo is not null) row.ConstantItem(70).AlignCenter().Height(70).Image(logo).FitArea();
                row.RelativeItem().AlignRight().Column(c =>
                {
                    c.Item().AlignRight().Text("جمهورية مصر العربية").SemiBold().DirectionFromRightToLeft();
                    c.Item().AlignRight().Text(s.Header.DirectorateAr).DirectionFromRightToLeft();
                    c.Item().AlignRight().Text(s.Header.AdministrationAr).DirectionFromRightToLeft();
                    c.Item().AlignRight().Text(s.Header.SchoolNameAr).SemiBold().DirectionFromRightToLeft();
                });
            });
            page.Content().PaddingTop(36).Column(col =>
            {
                col.Spacing(14);
                col.Item().AlignCenter().Text("إفادة قيد").FontSize(20).Bold().DirectionFromRightToLeft();
                col.Item().AlignCenter().Text("Enrolment Certificate").FontSize(14).SemiBold().FontColor("#3d4458");
                if (s.AddressedTo is not null)
                    col.Item().AlignRight().Text($"إلى: {s.AddressedTo}").DirectionFromRightToLeft();
                col.Item().AlignRight().Text(
                    $"تشهد إدارة المدرسة بأن الطالب/ة {arabicName} مقيد/ة بالمدرسة بالصف {s.GradeLabel} (فصل {s.ClassName})"
                    + (s.AcademicYear is null ? "." : $" للعام الدراسي {s.AcademicYear}.")
                    + " وقد أعطيت هذه الإفادة بناءً على طلب ولي الأمر دون أدنى مسؤولية على المدرسة.").DirectionFromRightToLeft();
                col.Item().PaddingTop(6).LineHorizontal(0.6f).LineColor("#d8dbe4");
                if (s.AddressedTo is not null) col.Item().Text($"To: {s.AddressedTo}");
                col.Item().Text(t =>
                {
                    t.Span("This is to certify that ");
                    t.Span(s.StudentName).SemiBold();
                    t.Span($" is enrolled at {s.SchoolNameEn} in {s.GradeLabel} (class {s.ClassName})");
                    t.Span(s.AcademicYear is null ? "." : $" for the academic year {s.AcademicYear}.");
                    t.Span(" This certificate is issued at the request of the guardian.");
                });
                if (s.Purpose is not null) col.Item().Text($"Purpose: {s.Purpose}").FontColor("#3d4458");
                col.Item().PaddingTop(40).Row(row =>
                {
                    row.RelativeItem().Column(c =>
                    {
                        c.Item().Text("School stamp").FontColor("#8a90a2").FontSize(9);
                    });
                    row.RelativeItem().AlignRight().Column(c =>
                    {
                        c.Item().AlignRight().Text(s.Header.SignatoryTitle).SemiBold();
                        c.Item().AlignRight().Text(s.Header.SignatoryName);
                        c.Item().PaddingTop(28).AlignRight().Text("Signature: ____________________").FontColor("#8a90a2").FontSize(9);
                    });
                });
            });
            page.Footer().AlignCenter().Text(t =>
            {
                t.DefaultTextStyle(x => x.FontSize(8).FontColor("#8a90a2"));
                t.Span($"Certificate {serial} · issued {s.IssuedOn:yyyy-MM-dd} · valid only with the school stamp and signature");
            });
            if (voided)
                page.Foreground().AlignCenter().AlignMiddle().Rotate(-30).Text("VOID").FontSize(110).Bold().FontColor("#e5484d33");
        })).GeneratePdf();
    }
}
