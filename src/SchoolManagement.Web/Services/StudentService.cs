using Microsoft.EntityFrameworkCore;
using SchoolManagement.Web.Common;
using SchoolManagement.Web.Data;
using SchoolManagement.Web.Entities;

namespace SchoolManagement.Web.Services;

public sealed class StudentListQuery
{
    public string? Search { get; set; }
    public int? ClassId { get; set; }
    private string? _sort;

    /// <summary>The sort key. When none is given, one class's list follows the official list numbers ("no"); otherwise names.</summary>
    public string Sort { get => _sort ?? (ClassId is null ? "name" : "no"); set => _sort = value; }
    public string Dir { get; set; } = "asc";
    public int Page { get; set; } = 1;
    public int PageSize { get; set; } = 25;

    public bool HasFilters => !string.IsNullOrWhiteSpace(Search) || ClassId is not null;
}

public sealed record StudentRow(int Id, string FullName, int ClassId, string ClassName, bool ClassActive, DateTime CreatedAt, DateTime UpdatedAt,
    string? NameMarker = null, string? HighlightColor = null, string? NameColor = null, string? Religion = null, string? SecondLanguage = null,
    DateOnly? BirthDate = null, DateOnly? AdmissionApplicationDate = null, DismissalMethod? DismissalMethod = null, string? ParentContactNumber = null, int? ListNumber = null)
{
    /// <summary>The parent's WhatsApp chat link, or null when the number is missing or its country is not certain.</summary>
    public string? ParentWhatsApp => WhatsApp.Link(ParentContactNumber);

    /// <summary>The name exactly as the official name list printed it (with its mark).</summary>
    public string PrintedName => StudentMarks.Printed(FullName, NameMarker);

    /// <summary>The second language's name (French, Deutsch), or null.</summary>
    public string? SecondLanguageName => StudentMarks.LanguageName(SecondLanguage);
}
/// <summary>
/// The student profile's details (birth date, admission application date, dismissal method, parent contact). Every value is
/// optional; on an update the given values replace the stored ones (the edit form always sends the current values).
/// </summary>
public sealed class StudentDetailsInput
{
    public DateOnly? BirthDate { get; set; }
    public DateOnly? AdmissionApplicationDate { get; set; }
    public DismissalMethod? DismissalMethod { get; set; }
    public string? ParentContactNumber { get; set; }
}

public sealed record StudentTransferHistoryRow(int Id, int StudentId, string StudentName, int FromClassId, string FromClassName, int ToClassId, string ToClassName, DateTime TransferredAt, string? TransferredBy);

public interface IStudentService
{
    Task<int> CountAsync(CancellationToken ct = default);
    Task<PagedResult<StudentRow>> ListAsync(StudentListQuery query, CancellationToken ct = default);

    /// <summary>
    /// Whether any student matching the search / class filter (on any page) has a second language: the list shows its
    /// Second Language column only then, so it stays the same while paging and sorting through one result set.
    /// </summary>
    Task<bool> AnySecondLanguageAsync(StudentListQuery query, CancellationToken ct = default);
    Task<IReadOnlyList<StudentRow>> ListAllAsync(StudentListQuery query, CancellationToken ct = default);
    Task<StudentRow?> GetAsync(int id, CancellationToken ct = default);
    /// <param name="details">The profile details; null leaves them empty (imports, older callers).</param>
    Task<ServiceResult> CreateAsync(string fullName, int classId, CancellationToken ct = default, StudentDetailsInput? details = null);

    /// <param name="details">The profile details to store; null keeps the stored ones unchanged.</param>
    Task<ServiceResult> UpdateAsync(int id, string fullName, int classId, CancellationToken ct = default, StudentDetailsInput? details = null);
    Task<ServiceResult> DeleteAsync(int id, CancellationToken ct = default);
    Task<StudentRow?> FindDuplicateAsync(string fullName, int classId, int? exceptId, CancellationToken ct = default);
    Task<ServiceResult> TransferClassAsync(int studentId, int targetClassId, string? operatorName, CancellationToken ct = default);
    Task<IReadOnlyList<StudentTransferHistoryRow>> GetTransferHistoryAsync(int studentId, CancellationToken ct = default);
}

public sealed class StudentService(SchoolDbContext db) : IStudentService
{
    public Task<int> CountAsync(CancellationToken ct = default) => db.Students.CountAsync(ct);

    public async Task<PagedResult<StudentRow>> ListAsync(StudentListQuery q, CancellationToken ct = default)
    {
        var filtered = Filter(q);
        var total = await filtered.CountAsync(ct);
        var size = Paging.NormalizePageSize(q.PageSize);
        var page = Paging.ClampPage(q.Page, total, size);

        var items = await Project(Sort(filtered, q)).Skip((page - 1) * size).Take(size).ToListAsync(ct);
        return new PagedResult<StudentRow> { Items = items, Page = page, PageSize = size, TotalCount = total };
    }

    public Task<bool> AnySecondLanguageAsync(StudentListQuery q, CancellationToken ct = default) =>
        Filter(q).AnyAsync(s => s.SecondLanguage != null && s.SecondLanguage != "", ct);

    public async Task<IReadOnlyList<StudentRow>> ListAllAsync(StudentListQuery q, CancellationToken ct = default) =>
        await Project(Sort(Filter(q), q)).ToListAsync(ct);

    public Task<StudentRow?> GetAsync(int id, CancellationToken ct = default) =>
        Project(db.Students.AsNoTracking().Where(s => s.Id == id)).FirstOrDefaultAsync(ct);

    public async Task<ServiceResult> CreateAsync(string fullName, int classId, CancellationToken ct = default, StudentDetailsInput? details = null)
    {
        var detailCheck = ValidateDetails(details);
        if (!detailCheck.Succeeded) return detailCheck;
        var check = await ValidateAsync(fullName, classId, null, null, ct);
        if (!check.Succeeded) return check;

        var entity = new Student
        {
            FullName = TextNormalizer.CleanText(fullName),
            NormalizedName = TextNormalizer.NameKey(fullName),
            SchoolClassId = classId,
        };
        if (details is not null) ApplyDetails(entity, details);
        db.Students.Add(entity);
        if (!await TrySaveAsync(ct)) return Duplicate();
        return ServiceResult.Ok(entity.Id);
    }

    public async Task<ServiceResult> UpdateAsync(int id, string fullName, int classId, CancellationToken ct = default, StudentDetailsInput? details = null)
    {
        var entity = await db.Students.FirstOrDefaultAsync(s => s.Id == id, ct);
        if (entity is null) return ServiceResult.Fail("", "This student no longer exists.");
        var detailCheck = ValidateDetails(details);
        if (!detailCheck.Succeeded) return detailCheck;

        var check = await ValidateAsync(fullName, classId, id, entity.SchoolClassId, ct);
        if (!check.Succeeded) return check;

        entity.FullName = TextNormalizer.CleanText(fullName);
        entity.NormalizedName = TextNormalizer.NameKey(fullName);
        entity.SchoolClassId = classId;
        if (details is not null)
        {
            // A date of birth changed by an administrator is logged like a student's change (Source = Admin), so the
            // Student Accounts → Profile changes history is complete. Nothing else is logged here.
            if (entity.BirthDate != details.BirthDate)
                db.StudentProfileChanges.Add(new StudentProfileChange
                {
                    StudentId = id, Field = StudentProfileField.BirthDate, Source = StudentChangeSource.Admin, ChangedAt = DateTime.UtcNow,
                    OldValue = entity.BirthDate?.ToString("yyyy-MM-dd", System.Globalization.CultureInfo.InvariantCulture),
                    NewValue = details.BirthDate?.ToString("yyyy-MM-dd", System.Globalization.CultureInfo.InvariantCulture),
                    ActorName = "Administrator", ReviewedAt = DateTime.UtcNow, ReviewedBy = "Administrator",
                });
            ApplyDetails(entity, details);
        }
        if (!await TrySaveAsync(ct)) return Duplicate();
        return ServiceResult.Ok(id);
    }

    public async Task<ServiceResult> DeleteAsync(int id, CancellationToken ct = default)
    {
        // Arrival history is kept: a student with arrival records is not deleted.
        var arrivals = await db.StudentArrivals.CountAsync(a => a.StudentId == id, ct);
        if (arrivals > 0)
            return ServiceResult.Fail("", $"This student has {arrivals} arrival record(s), which are kept as attendance history. Move them to another class instead of deleting.");
        var lessons = await db.SessionAttendance.CountAsync(r => r.StudentId == id, ct);
        if (lessons > 0)
            return ServiceResult.Fail("", $"This student has {lessons} lesson attendance record(s), which are kept as attendance history. Move them to another class instead of deleting.");
        var incidents = await db.IncidentStudents.CountAsync(i => i.StudentId == id, ct);
        if (incidents > 0)
            return ServiceResult.Fail("", $"This student is named in {incidents} incident report(s), which are kept as confidential records. Move them to another class instead of deleting.");
        var belongings = await db.BelongingsRecords.CountAsync(b => b.StudentId == id, ct);
        if (belongings > 0)
            return ServiceResult.Fail("", $"This student has {belongings} belongings record(s), which are kept as history. Move them to another class instead of deleting.");
        // Student Affairs keeps the student's file (guardians, documents, evidence, requests) as history: those rows refer
        // to the student without cascading, so a delete would otherwise fail in the database.
        var affairs = await db.StudentGuardians.CountAsync(g => g.StudentId == id, ct)
                      + await db.StudentDocuments.CountAsync(d => d.StudentId == id, ct)
                      + await db.StudentDocumentFollowUps.CountAsync(f => f.StudentId == id, ct)
                      + await db.GuardianLegalEvidenceStudents.CountAsync(e => e.StudentId == id, ct)
                      + await db.DismissalRequests.CountAsync(r => r.StudentId == id, ct)
                      + await db.StudentWithdrawals.CountAsync(w => w.StudentId == id, ct)
                      + await db.IssuedCertificates.CountAsync(c => c.StudentId == id, ct)
                      + await db.AdmissionApplications.CountAsync(a => a.StudentId == id, ct)
                      + await db.StudentRegistrations.CountAsync(r => r.StudentId == id, ct);
        if (affairs > 0)
            return ServiceResult.Fail("", $"This student has {affairs} Student Affairs record(s) (registration details, guardians, documents or requests), which are kept as the student's file. Move them to another class instead of deleting.");

        var deleted = await db.Students.Where(s => s.Id == id).ExecuteDeleteAsync(ct);
        return deleted == 0 ? ServiceResult.Fail("", "This student no longer exists.") : ServiceResult.Ok(id);
    }

    public Task<StudentRow?> FindDuplicateAsync(string fullName, int classId, int? exceptId, CancellationToken ct = default)
    {
        var key = TextNormalizer.NameKey(fullName);
        return Project(db.Students.AsNoTracking()
                .Where(s => s.NormalizedName == key && s.SchoolClassId == classId && s.Id != exceptId))
            .FirstOrDefaultAsync(ct);
    }

    public async Task<ServiceResult> TransferClassAsync(int studentId, int targetClassId, string? operatorName, CancellationToken ct = default)
    {
        await using var tx = await db.Database.BeginTransactionAsync(ct);
        var student = await db.Students.Include(s => s.SchoolClass).FirstOrDefaultAsync(s => s.Id == studentId, ct);
        if (student is null) return ServiceResult.Fail("", "This student no longer exists.");

        if (student.SchoolClassId == targetClassId)
            return ServiceResult.Fail("TargetClassId", "The student is already in this class.");

        var target = await db.Classes.FirstOrDefaultAsync(c => c.Id == targetClassId, ct);
        if (target is null || !target.IsActive)
            return ServiceResult.Fail("TargetClassId", "Choose an active class to transfer the student to.");

        var targetCount = await db.Students.CountAsync(s => s.SchoolClassId == targetClassId, ct);
        if (targetCount >= target.Capacity)
            return ServiceResult.Fail("TargetClassId", "This class is full. You cannot transfer this student to this class.");

        var hasDuplicate = await db.Students.AnyAsync(s => s.SchoolClassId == targetClassId && s.NormalizedName == student.NormalizedName, ct);
        if (hasDuplicate)
            return ServiceResult.Fail("TargetClassId", $"{target.Name} already has a student named \"{student.FullName}\".");

        var fromClassId = student.SchoolClassId;
        student.SchoolClassId = targetClassId;

        db.StudentTransfers.Add(new StudentTransferHistory
        {
            StudentId = student.Id,
            FromClassId = fromClassId,
            ToClassId = targetClassId,
            TransferredAt = DateTime.UtcNow,
            TransferredBy = operatorName
        });

        await db.SaveChangesAsync(ct);
        await tx.CommitAsync(ct);
        return ServiceResult.Ok(student.Id);
    }

    public async Task<IReadOnlyList<StudentTransferHistoryRow>> GetTransferHistoryAsync(int studentId, CancellationToken ct = default)
    {
        return await db.StudentTransfers.AsNoTracking()
            .Where(t => t.StudentId == studentId)
            .OrderByDescending(t => t.TransferredAt)
            .Select(t => new StudentTransferHistoryRow(t.Id, t.StudentId, t.Student.FullName, t.FromClassId, t.FromClass.Name, t.ToClassId, t.ToClass.Name, t.TransferredAt, t.TransferredBy))
            .ToListAsync(ct);
    }

    private async Task<ServiceResult> ValidateAsync(string fullName, int classId, int? exceptId, int? currentClassId, CancellationToken ct)
    {
        var result = ServiceResult.Ok();
        var name = TextNormalizer.CleanText(fullName);
        if (name.Length == 0) result.AddError("FullName", "Enter the student's full name.");
        else if (name.Length > Student.NameMaxLength) result.AddError("FullName", $"Use {Student.NameMaxLength} characters or fewer.");
        else if (!TextNormalizer.ContainsLetter(name)) result.AddError("FullName", "The name must contain letters.");

        var cls = await db.Classes.AsNoTracking().FirstOrDefaultAsync(c => c.Id == classId, ct);
        if (cls is null) result.AddError("SchoolClassId", "Choose a class from the list.");
        // An inactive class can be kept by a student already in it, but nobody new is placed there.
        else if (!cls.IsActive && cls.Id != currentClassId) result.AddError("SchoolClassId", $"{cls.Name} is inactive. Choose an active class.");
        else if (cls.Id != currentClassId)
        {
            var count = await db.Students.CountAsync(s => s.SchoolClassId == classId && s.Id != (exceptId ?? 0), ct);
            if (count >= cls.Capacity)
            {
                // Model-level as well, so the message is visible even when the form shows no class dropdown.
                result.AddError("", $"{cls.Name} is full ({count}/{cls.Capacity} students). Increase its capacity on the Classes page or choose another class.");
            }
        }

        if (!result.Succeeded) return result;

        var duplicate = await FindDuplicateAsync(name, classId, exceptId, ct);
        if (duplicate is not null) return Duplicate(duplicate.FullName, duplicate.ClassName);
        return result;
    }

    /// <summary>Server-side rules of the profile details (the same messages as the form).</summary>
    public static ServiceResult ValidateDetails(StudentDetailsInput? d)
    {
        var result = ServiceResult.Ok();
        if (d is null) return result;
        var today = SchoolWeek.Today;
        if (d.BirthDate is { } birth && (birth < StudentProfileRules.EarliestBirth || birth > today))
            result.AddError("BirthDate", $"Enter a birth date between {StudentProfileRules.Date(StudentProfileRules.EarliestBirth)} and today.");
        if (d.AdmissionApplicationDate is { } applied && (applied < StudentProfileRules.EarliestApplication || applied > today.AddYears(1)))
            result.AddError("AdmissionApplicationDate", $"Enter an application date between {StudentProfileRules.Date(StudentProfileRules.EarliestApplication)} and one year from today.");
        else if (d.AdmissionApplicationDate is { } a && d.BirthDate is { } b && a < b)
            result.AddError("AdmissionApplicationDate", "The application date cannot be before the birth date.");
        if (d.DismissalMethod is { } m && !Enum.IsDefined(m)) result.AddError("DismissalMethod", "Choose Bus, Car or Not recorded.");
        var phone = TextNormalizer.CleanPhone(d.ParentContactNumber);
        if (phone.Length > Student.ParentContactMaxLength) result.AddError("ParentContactNumber", $"Use {Student.ParentContactMaxLength} characters or fewer.");
        else if (!TextNormalizer.IsValidPhone(phone))
            result.AddError("ParentContactNumber", "Enter a valid phone number: digits, spaces or dashes, optional + and country code at the start (6–15 digits).");
        return result;
    }

    private static void ApplyDetails(Student entity, StudentDetailsInput d)
    {
        var phone = TextNormalizer.CleanPhone(d.ParentContactNumber);
        entity.BirthDate = d.BirthDate;
        entity.AdmissionApplicationDate = d.AdmissionApplicationDate;
        entity.DismissalMethod = d.DismissalMethod;
        entity.ParentContactNumber = phone.Length == 0 ? null : phone;
    }

    private static ServiceResult Duplicate(string? name = null, string? className = null) =>
        ServiceResult.Fail("FullName", name is null
            ? "A student with this name is already in this class."
            : $"\"{name}\" is already in {className}.");

    private IQueryable<Student> Filter(StudentListQuery q)
    {
        var query = db.Students.AsNoTracking();
        var term = TextNormalizer.NameKey(q.Search);
        if (term.Length > 0) query = query.Where(s => s.NormalizedName.Contains(term));
        if (q.ClassId is { } classId) query = query.Where(s => s.SchoolClassId == classId);
        return query;
    }

    private static IQueryable<Student> Sort(IQueryable<Student> query, StudentListQuery q)
    {
        var desc = string.Equals(q.Dir, "desc", StringComparison.OrdinalIgnoreCase);
        return (q.Sort?.ToLowerInvariant()) switch
        {
            "class" => desc
                ? query.OrderByDescending(s => s.SchoolClass.SortOrder).ThenByDescending(s => s.SchoolClass.Name).ThenBy(s => s.FullName)
                : query.OrderBy(s => s.SchoolClass.SortOrder).ThenBy(s => s.SchoolClass.Name).ThenBy(s => s.FullName),
            // The official name list's numbers: numbered students first, by class, then number.
            "no" => desc
                ? query.OrderBy(s => s.ListNumber == null).ThenBy(s => s.SchoolClass.SortOrder).ThenBy(s => s.SchoolClass.Name).ThenByDescending(s => s.ListNumber).ThenBy(s => s.FullName)
                : query.OrderBy(s => s.ListNumber == null).ThenBy(s => s.SchoolClass.SortOrder).ThenBy(s => s.SchoolClass.Name).ThenBy(s => s.ListNumber).ThenBy(s => s.FullName),
            "created" => desc
                ? query.OrderByDescending(s => s.CreatedAt).ThenByDescending(s => s.Id)
                : query.OrderBy(s => s.CreatedAt).ThenBy(s => s.Id),
            // REL and Second Language: students without a value last, then by name.
            "rel" => desc
                ? query.OrderBy(s => s.Religion == null).ThenByDescending(s => s.Religion).ThenBy(s => s.FullName)
                : query.OrderBy(s => s.Religion == null).ThenBy(s => s.Religion).ThenBy(s => s.FullName),
            "lang" => desc
                ? query.OrderBy(s => s.SecondLanguage == null).ThenByDescending(s => s.SecondLanguage).ThenBy(s => s.FullName)
                : query.OrderBy(s => s.SecondLanguage == null).ThenBy(s => s.SecondLanguage).ThenBy(s => s.FullName),
            _ => desc
                ? query.OrderByDescending(s => s.FullName).ThenByDescending(s => s.Id)
                : query.OrderBy(s => s.FullName).ThenBy(s => s.Id),
        };
    }

    private static IQueryable<StudentRow> Project(IQueryable<Student> query) =>
        query.Select(s => new StudentRow(s.Id, s.FullName, s.SchoolClassId, s.SchoolClass.Name, s.SchoolClass.IsActive, s.CreatedAt, s.UpdatedAt,
            s.NameMarker, s.HighlightColor, s.NameColor, s.Religion, s.SecondLanguage,
            s.BirthDate, s.AdmissionApplicationDate, s.DismissalMethod, s.ParentContactNumber, s.ListNumber));

    private async Task<bool> TrySaveAsync(CancellationToken ct)
    {
        try
        {
            await db.SaveChangesAsync(ct);
            return true;
        }
        catch (DbUpdateException ex) when (DbErrors.IsUniqueViolation(ex))
        {
            db.ChangeTracker.Clear();
            return false;
        }
    }
}
