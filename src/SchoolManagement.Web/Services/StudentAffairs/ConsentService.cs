using System.ComponentModel.DataAnnotations;
using Microsoft.EntityFrameworkCore;
using SchoolManagement.Web.Common;
using SchoolManagement.Web.Data;
using SchoolManagement.Web.Entities;
using SchoolManagement.Web.Services.Erp;

namespace SchoolManagement.Web.Services.StudentAffairs;

/// <summary>The state shown for one purpose: Missing when nothing is recorded (never assumed granted).</summary>
public enum ConsentState
{
    Missing,
    Requested,
    Granted,
    Declined,
    Revoked,
}

public static class ConsentLabels
{
    /// <summary>
    /// The purposes Student Affairs records and shows: its own, 1–5 (ConsentPurposeOwnership). Health &amp; Clinic purposes (6–8)
    /// never appear on Student Affairs pages, counts, filters or forms (blueprint D2).
    /// </summary>
    public static readonly IReadOnlyList<ConsentPurpose> Purposes = HealthClinic.ConsentPurposeOwnership.StudentAffairs;

    /// <summary>Whether Student Affairs owns <paramref name="p"/> (records, lists, revokes and opens it).</summary>
    public static bool IsOwn(ConsentPurpose p) => HealthClinic.ConsentPurposeOwnership.Owns(ErpModule.StudentAffairs, p);

    public static string Purpose(ConsentPurpose p) => p switch
    {
        ConsentPurpose.PersonalData => "Personal data processing",
        ConsentPurpose.Photography => "Photography and publication",
        ConsentPurpose.TripsActivities => "Trips and activities",
        ConsentPurpose.EmergencyMedical => "Emergency medical procedures",
        ConsentPurpose.ElectronicCommunication => "Electronic communication",
        _ => "Health & Clinic consent",
    };

    public static string Short(ConsentPurpose p) => p switch
    {
        ConsentPurpose.PersonalData => "Data",
        ConsentPurpose.Photography => "Photos",
        ConsentPurpose.TripsActivities => "Trips",
        ConsentPurpose.EmergencyMedical => "Medical",
        ConsentPurpose.ElectronicCommunication => "E-comms",
        _ => "Health",
    };

    public static string Description(ConsentPurpose p) => p switch
    {
        ConsentPurpose.PersonalData => "Collecting and processing the student's personal data for school administration.",
        ConsentPurpose.Photography => "Taking photos or videos of the student and publishing them (website, social media, printed material).",
        ConsentPurpose.TripsActivities => "Taking part in trips and activities outside the regular timetable.",
        ConsentPurpose.EmergencyMedical => "Emergency medical procedures when the guardian cannot be reached. Health data is sensitive.",
        ConsentPurpose.ElectronicCommunication => "Contacting the family by e-mail, messaging apps or SMS.",
        _ => "Recorded and shown by Health & Clinic only.",
    };

    public static string State(ConsentState s) => s switch
    {
        ConsentState.Missing => "Not recorded",
        ConsentState.Requested => "Pending answer",
        ConsentState.Granted => "Granted",
        ConsentState.Declined => "Declined",
        _ => "Revoked",
    };

    public static string Tone(ConsentState s) => s switch
    {
        ConsentState.Granted => "success",
        ConsentState.Requested => "primary",
        ConsentState.Declined or ConsentState.Revoked => "error",
        _ => "warning",
    };

    public static string Method(ConsentMethod? m) => m switch
    {
        ConsentMethod.SignedPaper => "Signed paper form",
        ConsentMethod.InPerson => "In person at the office",
        ConsentMethod.Electronic => "Electronic form",
        ConsentMethod.Other => "Other",
        _ => SaLabels.NotRecorded,
    };

    public static ConsentState StateOf(ConsentStatus? s) => s switch
    {
        ConsentStatus.Requested => ConsentState.Requested,
        ConsentStatus.Granted => ConsentState.Granted,
        ConsentStatus.Declined => ConsentState.Declined,
        ConsentStatus.Revoked => ConsentState.Revoked,
        _ => ConsentState.Missing,
    };
}

public sealed record ConsentHistoryRow(int Id, ConsentPurpose Purpose, ConsentStatus Status, string GuardianName, string WordingVersion, string? WordingText,
    DateOnly? AnsweredOn, ConsentMethod? Method, string? Notes, string? RecordedBy, DateTime CreatedAt, DateOnly? RevokedOn, string? RevokedBy,
    string? RevocationReason, DateTime? SupersededAt, bool HasCopy, string? FileName)
{
    public bool IsCurrent => SupersededAt is null;
}

public sealed record ConsentLine(ConsentPurpose Purpose, ConsentState State, ConsentHistoryRow? Current, IReadOnlyList<ConsentHistoryRow> History);

public sealed class StudentConsentsPage
{
    public required SaStudentRow Student { get; init; }
    public required IReadOnlyList<ConsentLine> Lines { get; init; }
    public required bool CanManage { get; init; }
    public required bool HasGuardian { get; init; }
}

public sealed class ConsentQuery
{
    public ConsentPurpose? Purpose { get; set; }

    /// <summary>A <see cref="ConsentState"/> name; only with a purpose.</summary>
    public string? State { get; set; }
    public int? ClassId { get; set; }
    public string? Search { get; set; }
    public int Page { get; set; } = 1;
}

public sealed record ConsentListRow(SaStudentRow Student, IReadOnlyDictionary<ConsentPurpose, ConsentState> States);

public sealed class ConsentListPage
{
    public required ConsentQuery Query { get; init; }
    public required PagedResult<ConsentListRow> Rows { get; init; }
    public required IReadOnlyList<(int Id, string Name)> Classes { get; init; }

    /// <summary>Students in scope with each purpose's state (counts).</summary>
    public required IReadOnlyDictionary<ConsentPurpose, IReadOnlyDictionary<ConsentState, int>> Counts { get; init; }
    public required int Students { get; init; }
}

public sealed class ConsentForm
{
    public int StudentId { get; set; }
    public string? StudentName { get; set; }
    public ConsentPurpose Purpose { get; set; } = ConsentPurpose.PersonalData;

    [Required(ErrorMessage = "Choose the guardian who answered.")]
    public int? GuardianId { get; set; }

    /// <summary>Requested, Granted or Declined (a revocation is recorded on a granted consent).</summary>
    public ConsentStatus Status { get; set; } = ConsentStatus.Granted;

    [Required(ErrorMessage = "Enter the version of the consent wording."), StringLength(GuardianConsent.WordingVersionMaxLength)]
    public string? WordingVersion { get; set; }

    [StringLength(GuardianConsent.WordingTextMaxLength)] public string? WordingText { get; set; }
    public DateOnly? AnsweredOn { get; set; }
    public ConsentMethod? Method { get; set; }
    [StringLength(GuardianConsent.NoteMaxLength)] public string? Notes { get; set; }
    public IFormFile? File { get; set; }

    public IReadOnlyList<(int Id, string Label)> Guardians { get; set; } = [];

    /// <summary>The answer this one replaces, if any (shown on the form).</summary>
    public string? Replaces { get; set; }
}

public interface IConsentService
{
    Task<StudentConsentsPage?> StudentAsync(int studentId, CancellationToken ct = default);
    Task<ConsentListPage> ListAsync(ConsentQuery query, CancellationToken ct = default);
    Task<ConsentForm?> FormAsync(int studentId, ConsentPurpose purpose, CancellationToken ct = default);
    Task FillOptionsAsync(ConsentForm form, CancellationToken ct = default);
    Task<ServiceResult> RecordAsync(ConsentForm form, CancellationToken ct = default);
    Task<ServiceResult> RevokeAsync(int consentId, DateOnly? revokedOn, string? reason, CancellationToken ct = default);
    Task<DocumentFile?> OpenAsync(int consentId, CancellationToken ct = default);
}

/// <summary>
/// Guardian consents per purpose (Personal Data Protection Law 151/2020; research §13). Each purpose is recorded on its own;
/// nothing is assumed for students without a record. The lawful basis, age thresholds and wording are for the school's
/// data-protection owner to confirm: THRYD records what the school collects and never blocks another workflow on it.
/// </summary>
public sealed class ConsentService(SchoolDbContext db, IStudentAffairsAccess access, IModuleActivityLog activity, ISensitiveAccessLogger sensitive,
    StudentDocumentFiles files, ICurrentUser user) : IConsentService
{
    /// <summary>Student Affairs' own purposes (1–5): every query here stays inside them.</summary>
    private static readonly ConsentPurpose[] OwnPurposes = [.. ConsentLabels.Purposes];

    public const string RecordType = "Consent";
    private const int PageSize = 25;

    private static IQueryable<ConsentHistoryRow> Rows(IQueryable<GuardianConsent> q) => q.Select(c => new ConsentHistoryRow(c.Id, c.Purpose, c.Status,
        c.Guardian.FullName, c.WordingVersion, c.WordingText, c.AnsweredOn, c.Method, c.Notes, c.RecordedBy, c.CreatedAt, c.RevokedOn, c.RevokedBy,
        c.RevocationReason, c.SupersededAt, c.StoredName != null, c.FileName));

    public async Task<StudentConsentsPage?> StudentAsync(int studentId, CancellationToken ct = default)
    {
        var student = await SaStudents.FindAsync(db, access, StudentAffairsPermission.ConsentsView, studentId, ct);
        if (student is null) return null;
        var history = await Rows(db.GuardianConsents.AsNoTracking().Where(c => c.StudentId == studentId && OwnPurposes.Contains(c.Purpose))
            .OrderByDescending(c => c.CreatedAt).ThenByDescending(c => c.Id)).ToListAsync(ct);
        await sensitive.RecordAsync(ErpModule.StudentAffairs, RecordType, studentId, "Consent records", ct);
        return new StudentConsentsPage
        {
            Student = student,
            Lines = ConsentLabels.Purposes.Select(p =>
            {
                var of = history.Where(h => h.Purpose == p).ToList();
                var current = of.FirstOrDefault(h => h.IsCurrent);
                return new ConsentLine(p, ConsentLabels.StateOf(current?.Status), current, of);
            }).ToList(),
            CanManage = await access.HasAsync(StudentAffairsPermission.ConsentsManage, ct),
            HasGuardian = await db.StudentGuardians.AnyAsync(l => l.StudentId == studentId && l.EndedAt == null, ct),
        };
    }

    public async Task<ConsentListPage> ListAsync(ConsentQuery query, CancellationToken ct = default)
    {
        await access.EnsureAsync(StudentAffairsPermission.ConsentsView, ct);
        var reach = await access.StudentsAsync(StudentAffairsPermission.ConsentsView, ct);
        var students = reach.Filter(db.Students.AsNoTracking().Where(s => s.Status == StudentStatus.Active), s => s.SchoolClassId);
        var inScope = await students.CountAsync(ct);
        var current = db.GuardianConsents.AsNoTracking().Where(c => c.SupersededAt == null && OwnPurposes.Contains(c.Purpose));

        // Counts per purpose and state for the students in scope (one grouped query).
        var grouped = await current.Where(c => students.Any(s => s.Id == c.StudentId)).GroupBy(c => new { c.Purpose, c.Status })
            .Select(g => new { g.Key.Purpose, g.Key.Status, C = g.Count() }).ToListAsync(ct);
        var counts = ConsentLabels.Purposes.ToDictionary(p => p, p =>
        {
            var d = Enum.GetValues<ConsentState>().ToDictionary(s => s, _ => 0);
            foreach (var g in grouped.Where(g => g.Purpose == p)) d[ConsentLabels.StateOf(g.Status)] += g.C;
            d[ConsentState.Missing] = inScope - grouped.Where(g => g.Purpose == p).Sum(g => g.C);
            return (IReadOnlyDictionary<ConsentState, int>)d;
        });

        if (query.ClassId is { } cid) students = students.Where(s => s.SchoolClassId == cid);
        var term = TextNormalizer.CleanText(query.Search);
        if (!string.IsNullOrEmpty(term)) students = students.Where(s => s.FullName.Contains(term));
        if (query.Purpose is { } purpose && ConsentLabels.IsOwn(purpose) && Enum.TryParse<ConsentState>(query.State, true, out var state))
        {
            var forPurpose = current.Where(c => c.Purpose == purpose);
            students = state switch
            {
                ConsentState.Missing => students.Where(s => !forPurpose.Any(c => c.StudentId == s.Id)),
                ConsentState.Requested => students.Where(s => forPurpose.Any(c => c.StudentId == s.Id && c.Status == ConsentStatus.Requested)),
                ConsentState.Granted => students.Where(s => forPurpose.Any(c => c.StudentId == s.Id && c.Status == ConsentStatus.Granted)),
                ConsentState.Declined => students.Where(s => forPurpose.Any(c => c.StudentId == s.Id && c.Status == ConsentStatus.Declined)),
                _ => students.Where(s => forPurpose.Any(c => c.StudentId == s.Id && c.Status == ConsentStatus.Revoked)),
            };
            query.State = state.ToString();
        }
        else query.State = null;

        var total = await students.CountAsync(ct);
        var page = Paging.ClampPage(query.Page, total, PageSize);
        query.Page = page;
        var rows = await SaStudents.Rows(students.OrderBy(s => s.SchoolClass.SortOrder).ThenBy(s => s.SchoolClass.Name).ThenBy(s => s.ListNumber).ThenBy(s => s.FullName)
            .Skip((page - 1) * PageSize).Take(PageSize)).ToListAsync(ct);
        var ids = rows.Select(r => r.Id).ToList();
        var states = (await current.Where(c => ids.Contains(c.StudentId)).Select(c => new { c.StudentId, c.Purpose, c.Status }).ToListAsync(ct))
            .GroupBy(c => c.StudentId).ToDictionary(g => g.Key, g => g.ToDictionary(c => c.Purpose, c => ConsentLabels.StateOf(c.Status)));
        var classes = (await reach.Filter(db.Classes.AsNoTracking().Where(c => c.IsActive), c => c.Id).OrderBy(c => c.SortOrder).ThenBy(c => c.Name)
            .Select(c => new { c.Id, c.Name }).ToListAsync(ct)).Select(c => (c.Id, c.Name)).ToList();
        return new ConsentListPage
        {
            Query = query, Classes = classes, Counts = counts, Students = inScope,
            Rows = new PagedResult<ConsentListRow>
            {
                Items = rows.Select(r => new ConsentListRow(r, ConsentLabels.Purposes.ToDictionary(p => p,
                    p => states.TryGetValue(r.Id, out var d) && d.TryGetValue(p, out var st) ? st : ConsentState.Missing))).ToList(),
                TotalCount = total, Page = page, PageSize = PageSize,
            },
        };
    }

    public async Task<ConsentForm?> FormAsync(int studentId, ConsentPurpose purpose, CancellationToken ct = default)
    {
        var student = await SaStudents.FindAsync(db, access, StudentAffairsPermission.ConsentsManage, studentId, ct);
        if (student is null || !ConsentLabels.IsOwn(purpose)) return null;
        var form = new ConsentForm { StudentId = studentId, StudentName = student.FullName, Purpose = purpose, AnsweredOn = SchoolTime.Current.Today, Method = ConsentMethod.SignedPaper };
        // The wording version last used for this purpose (the school's own reference): a starting value, never required to match.
        form.WordingVersion = await db.GuardianConsents.AsNoTracking().Where(c => c.Purpose == purpose).OrderByDescending(c => c.Id).Select(c => c.WordingVersion).FirstOrDefaultAsync(ct);
        await FillOptionsAsync(form, ct);
        return form;
    }

    public async Task FillOptionsAsync(ConsentForm form, CancellationToken ct = default)
    {
        form.Guardians = await GuardianConsentRules.GuardianOptionsAsync(db, form.StudentId, ct);
        form.Replaces = await GuardianConsentRules.ReplacesAsync(db, form.StudentId, form.Purpose, ct);
    }

    public async Task<ServiceResult> RecordAsync(ConsentForm form, CancellationToken ct = default)
    {
        var student = await SaStudents.FindAsync(db, access, StudentAffairsPermission.ConsentsManage, form.StudentId, ct);
        if (student is null) return ServiceResult.Fail("", "This student no longer exists.");
        var result = new ServiceResult();
        if (!ConsentLabels.IsOwn(form.Purpose)) result.AddError(nameof(form.Purpose), "Choose the purpose.");
        var version = await GuardianConsentRules.ValidateAnswerAsync(db, result, form.StudentId, form.GuardianId, form.Status, form.WordingVersion, form.AnsweredOn, form.Method, ct);
        if (!result.Succeeded) return result;
        var answered = form.Status != ConsentStatus.Requested;

        string? storedName = null;
        var consent = new GuardianConsent
        {
            StudentId = form.StudentId, GuardianId = form.GuardianId!.Value, Purpose = form.Purpose, Status = form.Status, WordingVersion = version!,
            WordingText = SaText.Clean(form.WordingText, GuardianConsent.WordingTextMaxLength), AnsweredOn = answered ? form.AnsweredOn : form.AnsweredOn,
            Method = answered ? form.Method : form.Method is { } mm && Enum.IsDefined(mm) ? mm : null, Notes = SaText.Clean(form.Notes, GuardianConsent.NoteMaxLength),
            RecordedBy = user.AccountName(), RecordedByStaffId = user.StaffId,
        };
        if (form.File is { } file)
        {
            var extension = TaskAttachmentRules.ExtensionOf(file.FileName);
            if (!StudentDocumentFiles.Allowed.Contains(extension)) return ServiceResult.Fail(nameof(form.File), "Upload a PDF, PNG or JPG file.");
            if (file.Length == 0) return ServiceResult.Fail(nameof(form.File), "The file is empty.");
            if (file.Length > StudentDocumentFiles.MaxBytes) return ServiceResult.Fail(nameof(form.File), "The file is larger than 15 MB.");
            await using var buffer = new MemoryStream();
            await file.CopyToAsync(buffer, ct);
            var head = buffer.GetBuffer().AsSpan(0, (int)Math.Min(buffer.Length, 2048));
            if (TaskAttachmentRules.CheckContent(extension, head, buffer) is { } bad) return ServiceResult.Fail(nameof(form.File), bad);
            storedName = Guid.NewGuid().ToString("N");
            var name = TaskAttachmentRules.CleanName(file.FileName, extension);
            if (name.Length > GuardianConsent.FileNameMaxLength) name = name[^GuardianConsent.FileNameMaxLength..];
            consent.FileName = name; consent.Extension = extension; consent.SizeBytes = buffer.Length; consent.StoredName = storedName;
            consent.Sha256 = TaskAttachmentRules.Sha256Hex(buffer);
            await files.Store.SaveAsync(storedName, buffer, ct);
        }

        try
        {
            await using var tx = await db.Database.BeginTransactionAsync(ct);
            var previous = await GuardianConsentRules.SupersedeAndAddAsync(db, consent, ct);
            var guardianName = await db.Guardians.Where(g => g.Id == consent.GuardianId).Select(g => g.FullName).FirstAsync(ct);
            var summary = $"{ConsentLabels.Purpose(consent.Purpose)}: {ConsentLabels.State(ConsentLabels.StateOf(consent.Status))} by {guardianName} · wording {consent.WordingVersion}"
                + (previous is null ? "" : $" · replaces the answer of {previous.CreatedAt:d MMM yyyy}");
            activity.Add(ErpModule.StudentAffairs, StudentRecordService.RecordType, consent.StudentId, previous is null ? "Consent recorded" : "Consent replaced", summary);
            activity.Add(ErpModule.StudentAffairs, RecordType, consent.Id, "Recorded", summary);
            await db.SaveChangesAsync(ct);
            await tx.CommitAsync(ct);
        }
        catch (DbUpdateException)
        {
            if (storedName is not null) files.Store.Delete(storedName);
            db.ChangeTracker.Clear();
            return ServiceResult.Fail("", "Someone else recorded an answer for this purpose at the same time. Reload the page and try again.");
        }
        return ServiceResult.Ok(consent.Id);
    }

    public async Task<ServiceResult> RevokeAsync(int consentId, DateOnly? revokedOn, string? reason, CancellationToken ct = default)
    {
        await access.EnsureAsync(StudentAffairsPermission.ConsentsManage, ct);
        var c = await db.GuardianConsents.Include(x => x.Student).Include(x => x.Guardian).FirstOrDefaultAsync(x => x.Id == consentId, ct);
        var reach = await access.StudentsAsync(StudentAffairsPermission.ConsentsManage, ct);
        if (c is null || !ConsentLabels.IsOwn(c.Purpose) || !reach.CoversClass(c.Student.SchoolClassId)) return ServiceResult.Fail("", "This consent no longer exists.");
        var revoked = GuardianConsentRules.Revoke(c, revokedOn, reason, user.AccountName());
        if (!revoked.Succeeded) return revoked;
        var summary = $"{ConsentLabels.Purpose(c.Purpose)}: revoked by {c.Guardian.FullName} on {c.RevokedOn:d MMM yyyy} · {c.RevocationReason}";
        activity.Add(ErpModule.StudentAffairs, StudentRecordService.RecordType, c.StudentId, "Consent revoked", summary);
        activity.Add(ErpModule.StudentAffairs, RecordType, c.Id, "Revoked", summary);
        try { await db.SaveChangesAsync(ct); }
        catch (DbUpdateConcurrencyException) { return ServiceResult.Fail("", "Someone else changed this consent. Reload the page."); }
        return ServiceResult.Ok(c.Id);
    }

    public async Task<DocumentFile?> OpenAsync(int consentId, CancellationToken ct = default)
    {
        await access.EnsureAsync(StudentAffairsPermission.ConsentsView, ct);
        var c = await db.GuardianConsents.AsNoTracking().Where(x => x.Id == consentId)
            .Select(x => new { x.StudentId, x.Student.SchoolClassId, x.StoredName, x.FileName, x.Extension, x.Purpose }).FirstOrDefaultAsync(ct);
        var reach = await access.StudentsAsync(StudentAffairsPermission.ConsentsView, ct);
        // A Health & Clinic consent's copy lives in clinic storage and is opened there, never here.
        if (c?.StoredName is null || !ConsentLabels.IsOwn(c.Purpose) || !reach.CoversClass(c.SchoolClassId)) return null;
        var stream = files.Store.Open(c.StoredName);
        if (stream is null) return null;
        await sensitive.RecordAsync(ErpModule.StudentAffairs, RecordType, consentId, "Signed consent copy", ct);
        return new DocumentFile(c.FileName ?? "consent", TaskAttachmentRules.ContentType(c.Extension ?? "pdf"), stream);
    }
}
