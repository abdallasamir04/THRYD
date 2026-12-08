using Microsoft.EntityFrameworkCore;
using SchoolManagement.Web.Common;
using SchoolManagement.Web.Data;
using SchoolManagement.Web.Entities;
using SchoolManagement.Web.Services.Accounts;

namespace SchoolManagement.Web.Services;

/// <summary>
/// Whether a student was expected at school on a date. A student is Active on a date unless their latest status change
/// effective on or before that date says otherwise; with no change at all they are Active. Every roster that decides who is
/// expected (arrival, session attendance, belongings) uses this one rule, so a leaver is never expected after leaving and the
/// automatic finalizer never writes absences for them, while their history before that date stays exactly as recorded.
/// </summary>
public static class StudentStatusScope
{
    /// <summary>The students who were Active on <paramref name="date"/> (translates to SQL; no global filter is involved).</summary>
    public static IQueryable<Student> ActiveOn(this IQueryable<Student> students, SchoolDbContext db, DateOnly date) =>
        students.Where(s =>
            (db.StudentStatusChanges
                .Where(c => c.StudentId == s.Id && c.EffectiveFrom <= date)
                .OrderByDescending(c => c.EffectiveFrom).ThenByDescending(c => c.Id)
                .Select(c => (StudentStatus?)c.Status)
                .FirstOrDefault() ?? StudentStatus.Active) == StudentStatus.Active);

    /// <summary>The students who were Active on either date (e.g. the first or last day of a week, for a report of that week).</summary>
    public static IQueryable<Student> ActiveOnEither(this IQueryable<Student> students, SchoolDbContext db, DateOnly a, DateOnly b) =>
        students.Where(s =>
            (db.StudentStatusChanges.Where(c => c.StudentId == s.Id && c.EffectiveFrom <= a)
                .OrderByDescending(c => c.EffectiveFrom).ThenByDescending(c => c.Id)
                .Select(c => (StudentStatus?)c.Status).FirstOrDefault() ?? StudentStatus.Active) == StudentStatus.Active
            || (db.StudentStatusChanges.Where(c => c.StudentId == s.Id && c.EffectiveFrom <= b)
                .OrderByDescending(c => c.EffectiveFrom).ThenByDescending(c => c.Id)
                .Select(c => (StudentStatus?)c.Status).FirstOrDefault() ?? StudentStatus.Active) == StudentStatus.Active);

    /// <summary>The students who are Active today (the current status column, kept in step with the history).</summary>
    public static IQueryable<Student> CurrentlyActive(this IQueryable<Student> students) =>
        students.Where(s => s.Status == StudentStatus.Active);

    public static string Label(StudentStatus s) => s switch
    {
        StudentStatus.Active => "Active",
        StudentStatus.Inactive => "Inactive",
        StudentStatus.Left => "Left",
        StudentStatus.Transferred => "Transferred",
        StudentStatus.Graduated => "Graduated",
        _ => "Unknown",
    };
}

public sealed record StudentStatusRow(StudentStatus Status, DateOnly EffectiveFrom, string? Reason, DateTime ChangedAt, string? ChangedBy);

public sealed record StudentStatusResult(bool Ok, string? Error = null, bool AccountChanged = false)
{
    public static StudentStatusResult Fail(string e) => new(false, e);
}

/// <summary>
/// Changes a student's status (administrators only; the controller enforces who may call it). The history row, the current
/// status column and the student's sign-in account change in one transaction: leaving disables the account and renews its
/// security stamp (so an open session ends within a minute); returning to Active re-enables it. Records are never deleted.
/// </summary>
public interface IStudentStatusService
{
    Task<IReadOnlyList<StudentStatusRow>> HistoryAsync(int studentId);
    Task<StudentStatusResult> ChangeAsync(int studentId, StudentStatus status, DateOnly effectiveFrom, string? reason);
}

public class StudentStatusService(SchoolDbContext db, ICurrentUser me, IAccountAudit audit, IHttpContextAccessor http) : IStudentStatusService
{
    public async Task<IReadOnlyList<StudentStatusRow>> HistoryAsync(int studentId) =>
        await db.StudentStatusChanges.AsNoTracking().Where(c => c.StudentId == studentId)
            .OrderByDescending(c => c.EffectiveFrom).ThenByDescending(c => c.Id)
            .Select(c => new StudentStatusRow(c.Status, c.EffectiveFrom, c.Reason, c.ChangedAt, c.ChangedBy))
            .ToListAsync();

    public async Task<StudentStatusResult> ChangeAsync(int studentId, StudentStatus status, DateOnly effectiveFrom, string? reason)
    {
        if (!Enum.IsDefined(status)) return StudentStatusResult.Fail("Choose a valid status.");
        reason = string.IsNullOrWhiteSpace(reason) ? null : reason.Trim();
        if (reason is { Length: > StudentStatusChange.ReasonMaxLength }) return StudentStatusResult.Fail("The reason is too long.");
        if (status != StudentStatus.Active && reason is null) return StudentStatusResult.Fail("Give a reason for the change.");

        var today = SchoolTime.Current.Today;
        if (effectiveFrom > today) return StudentStatusResult.Fail("The date cannot be in the future.");

        var student = await db.Students.FirstOrDefaultAsync(s => s.Id == studentId);
        if (student is null) return StudentStatusResult.Fail("Student not found.");

        // Effective dates move forward only, so the history stays a clean timeline.
        var latest = await db.StudentStatusChanges.Where(c => c.StudentId == studentId)
            .OrderByDescending(c => c.EffectiveFrom).ThenByDescending(c => c.Id).FirstOrDefaultAsync();
        if (latest is not null && effectiveFrom < latest.EffectiveFrom)
            return StudentStatusResult.Fail($"The date cannot be earlier than the last change ({latest.EffectiveFrom:d MMM yyyy}).");
        var current = latest?.Status ?? StudentStatus.Active;
        if (current == status) return StudentStatusResult.Fail($"The student is already {StudentStatusScope.Label(status)}.");

        var actor = me.AccountName();
        var actorId = http.HttpContext?.User.FindFirst(System.Security.Claims.ClaimTypes.NameIdentifier)?.Value;
        await using var tx = await db.Database.BeginTransactionAsync();
        db.StudentStatusChanges.Add(new StudentStatusChange
        {
            StudentId = studentId, Status = status, EffectiveFrom = effectiveFrom, Reason = reason,
            ChangedAt = DateTime.UtcNow, ChangedBy = Trim(actor, StudentStatusChange.ActorMaxLength), ActorUserId = actorId,
        });
        student.Status = status; // the current column is the latest history row (dates are never in the future)

        var account = await db.Users.FirstOrDefaultAsync(u => u.StudentId == studentId);
        var accountChanged = false;
        if (account is not null)
        {
            var disable = status != StudentStatus.Active;
            if (account.IsDisabled != disable)
            {
                account.IsDisabled = disable;
                account.SecurityStamp = Guid.NewGuid().ToString(); // ends open sessions at the next stamp check
                accountChanged = true;
            }
        }
        await audit.AddAsync(AccountAuditAction.StudentStatusChanged, account, StudentStatusScope.Label(current),
            $"{StudentStatusScope.Label(status)} from {effectiveFrom:yyyy-MM-dd}",
            accountChanged ? (status == StudentStatus.Active ? "Account re-enabled" : "Account disabled") : null,
            targetName: student.FullName, targetStudentId: studentId);
        await db.SaveChangesAsync();
        await tx.CommitAsync();
        return new StudentStatusResult(true, AccountChanged: accountChanged);
    }

    private static string? Trim(string? s, int max) => s is null ? null : s.Length <= max ? s : s[..max];
}
