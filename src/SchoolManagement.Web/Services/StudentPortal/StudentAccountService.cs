using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using SchoolManagement.Web.Common;
using SchoolManagement.Web.Data;
using SchoolManagement.Web.Entities;
using SchoolManagement.Web.Services.Accounts;

namespace SchoolManagement.Web.Services.StudentPortal;

/// <summary>The signed-in Super Admin account an operation runs for (explicit, so a background run keeps its actor).</summary>
public sealed record Actor(string UserId, string Name);

/// <summary>One student on the Student Accounts page.</summary>
public sealed record StudentAccountRow(int StudentId, string FullName, int ClassId, string ClassName, int? ListNumber, StudentStatus Status,
    string? UserId, string? Email, bool Disabled, bool LockedOut, DateTime? LastLoginAt, DateTime? PasswordIssuedAt);

/// <summary>What a run would do for one student (dry run) or did.</summary>
public sealed record PlannedAccount(int StudentId, string FullName, int ClassId, string ClassName, string Outcome, string? Email, string? Reason, bool Compound, bool Numbered, bool StaffConflict);

public sealed class ProvisionPreview
{
    public int Considered { get; init; }
    public int Active { get; init; }
    public int ToCreate { get; init; }
    public int Existing { get; init; }
    public int Skipped { get; init; }
    public int NeedsReview { get; init; }
    public int Numbered { get; init; }
    public int Compound { get; init; }
    public int StaffConflicts { get; init; }
    public IReadOnlyList<PlannedAccount> Rows { get; init; } = [];
}

/// <summary>Result of an operation: counts and the export id, never a password.</summary>
public sealed record StudentAccountResult(bool Ok, string? Error, string? ExportId = null, int Issued = 0, int Failed = 0, string? Verification = null)
{
    public static StudentAccountResult Fail(string error) => new(false, error);
}

public sealed record CredentialExportRow(string Id, CredentialExportKind Kind, CredentialExportStatus Status, string FileName, string CreatedByUserId,
    string? CreatedByName, DateTime CreatedAt, int CredentialCount, int DownloadCount, DateTime? LastDownloadedAt, bool Mine);

public sealed record ExportDownload(string FileName, byte[] Content);

public interface IStudentAccountService
{
    Task<IReadOnlyList<StudentAccountRow>> ListAsync(CancellationToken ct = default);
    Task<ProvisionPreview> PreviewAsync(CancellationToken ct = default);
    Task<StudentAccountResult> ProvisionAllAsync(Actor actor, IProgress<(int Done, int Total)>? progress = null, CancellationToken ct = default);
    Task<StudentAccountResult> CreateOneAsync(int studentId, Actor actor, CancellationToken ct = default);
    Task<StudentAccountResult> ResetOneAsync(int studentId, Actor actor, CancellationToken ct = default);
    Task<StudentAccountResult> ResetClassAsync(int classId, Actor actor, CancellationToken ct = default);
    Task<IReadOnlyList<CredentialExportRow>> ExportsAsync(Actor actor, CancellationToken ct = default);
    Task<(ExportDownload? File, string? Error)> DownloadAsync(string id, Actor actor, string? ip, CancellationToken ct = default);
    Task<ServiceResult> DeleteExportAsync(string id, Actor actor, string? ip, CancellationToken ct = default);
}

/// <summary>
/// Student accounts (Super Admin only; the controller requires a signed-in Super Admin account and passes it as the
/// <see cref="Actor"/>). Accounts are linked to exactly one student and get the Student role; passwords come from the existing
/// <see cref="PasswordGenerator"/>, are stored only as Identity hashes and appear only in the generated workbook, which is kept
/// (outside the web root) until a Super Admin deletes it. Only the Super Admin who generated a workbook can download it; any
/// Super Admin can delete it. Every operation is audited without passwords.
/// </summary>
public sealed class StudentAccountService(SchoolDbContext db, UserManager<AppUser> users, RoleManager<IdentityRole> roles,
    ICredentialExportStore store, IOptions<AccountOptions> options, IHttpContextAccessor? http = null) : IStudentAccountService
{
    private string Domain => options.Value.EmailDomain;

    // ------------------------------------------------------------------ reading

    public async Task<IReadOnlyList<StudentAccountRow>> ListAsync(CancellationToken ct = default)
    {
        var students = await db.Students.AsNoTracking()
            .OrderBy(s => s.SchoolClass.SortOrder).ThenBy(s => s.SchoolClass.Name).ThenBy(s => s.ListNumber ?? int.MaxValue).ThenBy(s => s.FullName)
            .Select(s => new { s.Id, s.FullName, s.SchoolClassId, ClassName = s.SchoolClass.Name, s.ListNumber, s.Status }).ToListAsync(ct);
        var accounts = await db.Users.AsNoTracking().Where(u => u.StudentId != null)
            .Select(u => new { u.Id, u.StudentId, u.Email, u.IsDisabled, u.LockoutEnd, u.LastLoginAt }).ToListAsync(ct);
        var byStudent = accounts.ToDictionary(a => a.StudentId!.Value);
        var issued = await db.AccountAuditEvents.AsNoTracking()
            .Where(e => e.TargetStudentId != null && (e.Action == AccountAuditAction.AccountCreated || e.Action == AccountAuditAction.PasswordReset))
            .GroupBy(e => e.TargetStudentId!.Value).Select(g => new { StudentId = g.Key, At = g.Max(e => e.At) }).ToDictionaryAsync(x => x.StudentId, x => x.At, ct);
        var now = DateTimeOffset.UtcNow;
        return students.Select(s =>
        {
            var a = byStudent.GetValueOrDefault(s.Id);
            return new StudentAccountRow(s.Id, s.FullName, s.SchoolClassId, s.ClassName, s.ListNumber, s.Status, a?.Id, a?.Email, a?.IsDisabled ?? false,
                a?.LockoutEnd is { } end && end > now, a?.LastLoginAt, issued.TryGetValue(s.Id, out var at) ? at : null);
        }).ToList();
    }

    /// <summary>Every class that gets a worksheet: active classes and any class with students, in class order.</summary>
    private async Task<List<WorkbookClass>> ClassesAsync(CancellationToken ct) =>
        await db.Classes.AsNoTracking().Where(c => c.IsActive || c.Students.Any())
            .OrderBy(c => c.SortOrder).ThenBy(c => c.Name).Select(c => new WorkbookClass(c.Id, c.Name)).ToListAsync(ct);

    private sealed record StudentInfo(int Id, string FullName, int ClassId, string ClassName, int? ListNumber, StudentStatus Status, bool HasAccount);

    private async Task<List<StudentInfo>> StudentsAsync(Func<IQueryable<Student>, IQueryable<Student>>? scope, CancellationToken ct)
    {
        var q = db.Students.AsNoTracking();
        if (scope is not null) q = scope(q);
        return await q.OrderBy(s => s.Id)
            .Select(s => new StudentInfo(s.Id, s.FullName, s.SchoolClassId, s.SchoolClass.Name, s.ListNumber, s.Status, db.Users.Any(u => u.StudentId == s.Id)))
            .ToListAsync(ct);
    }

    /// <summary>
    /// The dry run: for every student (oldest record first, so the same state always gives the same addresses) what a full run
    /// would do and which address it would give. Taken addresses are every existing account's, case-insensitive.
    /// </summary>
    public async Task<ProvisionPreview> PreviewAsync(CancellationToken ct = default)
    {
        var (rows, _) = await PlanAsync(await StudentsAsync(null, ct), ct);
        return Preview(rows);
    }

    private static ProvisionPreview Preview(IReadOnlyList<PlannedAccount> rows) => new()
    {
        Considered = rows.Count,
        Active = rows.Count(r => r.Outcome != Outcomes.Skipped),
        ToCreate = rows.Count(r => r.Outcome == Outcomes.Create),
        Existing = rows.Count(r => r.Outcome == Outcomes.Existing),
        Skipped = rows.Count(r => r.Outcome == Outcomes.Skipped),
        NeedsReview = rows.Count(r => r.Outcome == Outcomes.NeedsReview),
        Numbered = rows.Count(r => r.Numbered),
        Compound = rows.Count(r => r.Compound),
        StaffConflicts = rows.Count(r => r.StaffConflict),
        Rows = rows,
    };

    private static class Outcomes
    {
        public const string Create = "Create";
        public const string Existing = "Existing";
        public const string Skipped = "Skipped";
        public const string NeedsReview = "Needs review";
        public const string Failed = "Failed";
        public const string Created = "Created";
        public const string Reset = "Reset";
    }

    private async Task<(List<PlannedAccount> Rows, HashSet<string> Taken)> PlanAsync(IReadOnlyList<StudentInfo> students, CancellationToken ct)
    {
        var existing = await db.Users.AsNoTracking().Where(u => u.Email != null).Select(u => new { u.Email, u.StudentId }).ToListAsync(ct);
        var taken = existing.Select(e => e.Email!.ToLowerInvariant()).ToHashSet(StringComparer.OrdinalIgnoreCase);
        var staffTaken = existing.Where(e => e.StudentId == null).Select(e => e.Email!.ToLowerInvariant()).ToHashSet(StringComparer.OrdinalIgnoreCase);
        var rows = new List<PlannedAccount>();
        foreach (var s in students.OrderBy(s => s.Id))
        {
            if (s.Status != StudentStatus.Active) { rows.Add(new(s.Id, s.FullName, s.ClassId, s.ClassName, Outcomes.Skipped, null, $"Status: {StudentStatusScope.Label(s.Status)}", false, false, false)); continue; }
            if (s.HasAccount) { rows.Add(new(s.Id, s.FullName, s.ClassId, s.ClassName, Outcomes.Existing, null, "Already has an account", false, false, false)); continue; }
            var (local, compound) = StudentLoginEmails.Plan(s.FullName);
            if (local is null) { rows.Add(new(s.Id, s.FullName, s.ClassId, s.ClassName, Outcomes.NeedsReview, null, "The name does not give a first and a second name in Latin letters", compound, false, false)); continue; }
            var plain = $"{local}@{Domain}";
            var email = LoginEmails.Unique(local, Domain, taken);
            var numbered = !email.Equals(plain, StringComparison.OrdinalIgnoreCase);
            rows.Add(new(s.Id, s.FullName, s.ClassId, s.ClassName, Outcomes.Create, email, null, compound, numbered, numbered && staffTaken.Contains(plain)));
        }
        return (rows, taken);
    }

    // ------------------------------------------------------------------ creating and resetting

    public async Task<StudentAccountResult> ProvisionAllAsync(Actor actor, IProgress<(int Done, int Total)>? progress = null, CancellationToken ct = default)
    {
        var students = await StudentsAsync(null, ct);
        var (plan, _) = await PlanAsync(students, ct);
        return await IssueAsync(CredentialExportKind.Provisioning, actor, students, plan, progress, ct);
    }

    public async Task<StudentAccountResult> CreateOneAsync(int studentId, Actor actor, CancellationToken ct = default)
    {
        var students = await StudentsAsync(q => q.Where(s => s.Id == studentId), ct);
        if (students.Count == 0) return StudentAccountResult.Fail("Student not found.");
        var s = students[0];
        if (s.Status != StudentStatus.Active) return StudentAccountResult.Fail("Only an active student can get an account.");
        if (s.HasAccount) return StudentAccountResult.Fail("This student already has an account. Use Reset password instead.");
        var (plan, _) = await PlanAsync(students, ct);
        if (plan[0].Outcome == Outcomes.NeedsReview) return StudentAccountResult.Fail(plan[0].Reason!);
        return await IssueAsync(CredentialExportKind.CreateAccount, actor, students, plan, null, ct);
    }

    public async Task<StudentAccountResult> ResetOneAsync(int studentId, Actor actor, CancellationToken ct = default)
    {
        var students = await StudentsAsync(q => q.Where(s => s.Id == studentId), ct);
        if (students.Count == 0) return StudentAccountResult.Fail("Student not found.");
        if (students[0].Status != StudentStatus.Active) return StudentAccountResult.Fail("Only an active student's password can be reset.");
        if (!students[0].HasAccount) return StudentAccountResult.Fail("This student has no account yet.");
        return await ResetAsync(CredentialExportKind.ResetPassword, actor, students, ct);
    }

    public async Task<StudentAccountResult> ResetClassAsync(int classId, Actor actor, CancellationToken ct = default)
    {
        var students = await StudentsAsync(q => q.Where(s => s.SchoolClassId == classId), ct);
        if (!students.Any(s => s.Status == StudentStatus.Active && s.HasAccount)) return StudentAccountResult.Fail("No active student of this class has an account.");
        return await ResetAsync(CredentialExportKind.ClassReset, actor, students, ct);
    }

    /// <summary>Creates the planned accounts. The workbook (with every planned password) is stored as Pending first, so a
    /// generated password can never be lost; when the run ends it is replaced by the final workbook and verified.</summary>
    private async Task<StudentAccountResult> IssueAsync(CredentialExportKind kind, Actor actor, IReadOnlyList<StudentInfo> students,
        IReadOnlyList<PlannedAccount> plan, IProgress<(int Done, int Total)>? progress, CancellationToken ct)
    {
        await EnsureRoleAsync();
        var toCreate = plan.Where(p => p.Outcome == Outcomes.Create).ToList();
        if (toCreate.Count == 0) return StudentAccountResult.Fail("There is no active student without an account.");
        var info = students.ToDictionary(s => s.Id);
        var planned = toCreate.Select(p => new IssuedCredential(p.StudentId, p.ClassId, p.FullName, info[p.StudentId].ListNumber, p.Email!, NewPassword())).ToList();

        var export = await StartExportAsync(kind, actor, students, plan, planned, ct);
        var issued = new List<IssuedCredential>();
        var outcomes = plan.ToDictionary(p => p.StudentId);
        var done = 0;
        foreach (var c in planned)
        {
            ct.ThrowIfCancellationRequested();
            var error = await CreateAccountAsync(c, actor, ct);
            if (error is null) { issued.Add(c); outcomes[c.StudentId] = outcomes[c.StudentId] with { Outcome = Outcomes.Created }; }
            else outcomes[c.StudentId] = outcomes[c.StudentId] with { Outcome = Outcomes.Failed, Reason = error };
            progress?.Report((++done, planned.Count));
        }
        return await FinishExportAsync(export, kind, actor, students, outcomes.Values.ToList(), issued, ct);
    }

    private async Task<StudentAccountResult> ResetAsync(CredentialExportKind kind, Actor actor, IReadOnlyList<StudentInfo> students, CancellationToken ct)
    {
        var ids = students.Select(s => s.Id).ToList();
        var accounts = await db.Users.Where(u => u.StudentId != null && ids.Contains(u.StudentId.Value)).ToListAsync(ct);
        var byStudent = accounts.ToDictionary(a => a.StudentId!.Value);
        var plan = students.Select(s => s.Status != StudentStatus.Active
                ? new PlannedAccount(s.Id, s.FullName, s.ClassId, s.ClassName, Outcomes.Skipped, null, $"Status: {StudentStatusScope.Label(s.Status)}", false, false, false)
                : !byStudent.TryGetValue(s.Id, out var a)
                    ? new PlannedAccount(s.Id, s.FullName, s.ClassId, s.ClassName, Outcomes.NeedsReview, null, "No account yet", false, false, false)
                    : new PlannedAccount(s.Id, s.FullName, s.ClassId, s.ClassName, Outcomes.Create, a.Email, null, false, false, false))
            .ToList();
        var planned = plan.Where(p => p.Outcome == Outcomes.Create)
            .Select(p => new IssuedCredential(p.StudentId, p.ClassId, p.FullName, students.First(s => s.Id == p.StudentId).ListNumber, p.Email!, NewPassword())).ToList();

        var export = await StartExportAsync(kind, actor, students, plan, planned, ct);
        var issued = new List<IssuedCredential>();
        var outcomes = plan.ToDictionary(p => p.StudentId);
        foreach (var c in planned)
        {
            var user = byStudent[c.StudentId];
            var token = await users.GeneratePasswordResetTokenAsync(user);
            var result = await users.ResetPasswordAsync(user, token, c.Password); // also renews the security stamp: open sessions end
            if (result.Succeeded)
            {
                await users.SetLockoutEndDateAsync(user, null);
                await users.ResetAccessFailedCountAsync(user);
                Audit(AccountAuditAction.PasswordReset, actor, user, c.StudentId, null, null, "Reset by the Super Admin (Student Accounts); new password only in the credentials workbook");
                await db.SaveChangesAsync(ct);
                issued.Add(c);
                outcomes[c.StudentId] = outcomes[c.StudentId] with { Outcome = Outcomes.Reset };
            }
            else outcomes[c.StudentId] = outcomes[c.StudentId] with { Outcome = Outcomes.Failed, Reason = string.Join("; ", result.Errors.Select(e => e.Description)) };
        }
        return await FinishExportAsync(export, kind, actor, students, outcomes.Values.ToList(), issued, ct);
    }

    /// <summary>A generated password that Identity's validators accept (regenerated in the practically impossible other case).</summary>
    private string NewPassword()
    {
        for (var i = 0; i < 20; i++)
        {
            var p = PasswordGenerator.New();
            if (p.Distinct().Count() >= users.Options.Password.RequiredUniqueChars) return p;
        }
        throw new InvalidOperationException("Could not generate a password.");
    }

    private async Task EnsureRoleAsync()
    {
        if (!await roles.RoleExistsAsync(AppRoles.Student)) await roles.CreateAsync(new IdentityRole(AppRoles.Student));
    }

    /// <summary>One student account: created with the password and linked to the student, then given the Student role.</summary>
    private async Task<string?> CreateAccountAsync(IssuedCredential c, Actor actor, CancellationToken ct)
    {
        var user = new AppUser
        {
            UserName = c.Email, Email = c.Email, EmailConfirmed = true, StudentId = c.StudentId,
            DisplayName = c.FullName.Length <= AppUser.DisplayNameMaxLength ? c.FullName : c.FullName[..AppUser.DisplayNameMaxLength],
            CreatedAt = DateTime.UtcNow, CreatedBy = actor.Name.Length <= 150 ? actor.Name : actor.Name[..150], LockoutEnabled = true,
        };
        IdentityResult created;
        try
        {
            created = await users.CreateAsync(user, c.Password);
        }
        catch (DbUpdateException)
        {
            db.ChangeTracker.Clear();
            return "The address or the student is already linked to another account.";
        }
        if (!created.Succeeded) return string.Join("; ", created.Errors.Select(e => e.Description));
        var role = await users.AddToRoleAsync(user, AppRoles.Student);
        if (!role.Succeeded)
        {
            await users.DeleteAsync(user);
            return "The Student role could not be given: " + string.Join("; ", role.Errors.Select(e => e.Description));
        }
        Audit(AccountAuditAction.AccountCreated, actor, user, c.StudentId, null, AppRoles.Student, "Student account; password only in the credentials workbook");
        await db.SaveChangesAsync(ct);
        return null;
    }

    // ------------------------------------------------------------------ the workbook

    private async Task<CredentialExport> StartExportAsync(CredentialExportKind kind, Actor actor, IReadOnlyList<StudentInfo> students,
        IReadOnlyList<PlannedAccount> plan, IReadOnlyList<IssuedCredential> planned, CancellationToken ct)
    {
        var now = DateTime.UtcNow;
        var export = new CredentialExport
        {
            Id = DiskCredentialExportStore.NewId(), Kind = kind, Status = CredentialExportStatus.Pending, FileName = StudentCredentialsWorkbook.FileName(now),
            CreatedByUserId = actor.UserId, CreatedByName = Cut(actor.Name, AppUser.DisplayNameMaxLength), CreatedAt = now, CredentialCount = planned.Count,
        };
        var classes = await ClassesAsync(ct);
        await store.WriteAsync(export.Id, StudentCredentialsWorkbook.Build(classes, planned, Summary(kind, actor, now, classes, students, plan)), ct);
        db.CredentialExports.Add(export);
        await db.SaveChangesAsync(ct);
        return export;
    }

    private async Task<StudentAccountResult> FinishExportAsync(CredentialExport export, CredentialExportKind kind, Actor actor, IReadOnlyList<StudentInfo> students,
        IReadOnlyList<PlannedAccount> outcomes, IReadOnlyList<IssuedCredential> issued, CancellationToken ct)
    {
        var classes = await ClassesAsync(ct);
        var content = StudentCredentialsWorkbook.Build(classes, issued, Summary(kind, actor, export.CreatedAt, classes, students, outcomes));
        await store.WriteAsync(export.Id, content, ct);
        var problem = StudentCredentialsWorkbook.Verify(await store.ReadAsync(export.Id, ct) ?? [], classes, issued);
        var tracked = await db.CredentialExports.FirstAsync(e => e.Id == export.Id, ct);
        tracked.Status = problem is null ? CredentialExportStatus.Ready : CredentialExportStatus.VerificationFailed;
        tracked.CredentialCount = issued.Count;
        var failed = outcomes.Count(o => o.Outcome == Outcomes.Failed);
        Audit(AccountAuditAction.CredentialsExported, actor, null, null, null, $"{issued.Count} credential(s)",
            $"{StudentCredentialsWorkbook.KindLabel(kind)}; export {export.Id[..8]}…; {failed} failed; {(problem is null ? "verified" : "verification failed: " + problem)}");
        await db.SaveChangesAsync(ct);
        return new StudentAccountResult(true, null, export.Id, issued.Count, failed, problem);
    }

    private static CredentialSummary Summary(CredentialExportKind kind, Actor actor, DateTime at, IReadOnlyList<WorkbookClass> classes,
        IReadOnlyList<StudentInfo> students, IReadOnlyList<PlannedAccount> rows)
    {
        bool IssuedOutcome(string o) => o is Outcomes.Create or Outcomes.Created or Outcomes.Reset;
        var byClass = rows.GroupBy(r => r.ClassId).ToDictionary(g => g.Key, g => g.ToList());
        var perClass = classes.Select(c =>
        {
            var r = byClass.GetValueOrDefault(c.Id) ?? [];
            return new ClassCount(c.Id, c.Name, r.Count, r.Count(x => x.Outcome != Outcomes.Skipped), r.Count(x => IssuedOutcome(x.Outcome)),
                r.Count(x => x.Outcome == Outcomes.Existing), r.Count(x => x.Outcome == Outcomes.Failed), r.Count(x => x.Outcome == Outcomes.Skipped),
                r.Count(x => x.Outcome == Outcomes.NeedsReview));
        }).ToList();
        return new CredentialSummary
        {
            Kind = kind, GeneratedAtUtc = at, GeneratedBy = actor.Name,
            Considered = rows.Count,
            Active = rows.Count(r => r.Outcome != Outcomes.Skipped),
            Issued = rows.Count(r => IssuedOutcome(r.Outcome)),
            Existing = rows.Count(r => r.Outcome == Outcomes.Existing),
            Failed = rows.Count(r => r.Outcome == Outcomes.Failed),
            Skipped = rows.Count(r => r.Outcome == Outcomes.Skipped),
            NeedsReview = rows.Count(r => r.Outcome == Outcomes.NeedsReview),
            NumberedAddresses = rows.Count(r => r.Numbered && IssuedOutcome(r.Outcome)),
            CompoundNames = rows.Count(r => r.Compound && IssuedOutcome(r.Outcome)),
            StaffConflicts = rows.Count(r => r.StaffConflict && IssuedOutcome(r.Outcome)),
            PerClass = perClass,
            Problems = rows.Where(r => r.Outcome is Outcomes.Failed or Outcomes.NeedsReview)
                .Select(r => new CredentialProblem(r.FullName, r.ClassName, r.Outcome, r.Reason ?? "")).ToList(),
        };
    }

    // ------------------------------------------------------------------ exports

    public async Task<IReadOnlyList<CredentialExportRow>> ExportsAsync(Actor actor, CancellationToken ct = default) =>
        await db.CredentialExports.AsNoTracking().Where(e => e.Status != CredentialExportStatus.Deleted).OrderByDescending(e => e.CreatedAt)
            .Select(e => new CredentialExportRow(e.Id, e.Kind, e.Status, e.FileName, e.CreatedByUserId, e.CreatedByName, e.CreatedAt, e.CredentialCount,
                e.DownloadCount, e.LastDownloadedAt, e.CreatedByUserId == actor.UserId))
            .ToListAsync(ct);

    /// <summary>Only the Super Admin account that generated the export can download it, as often as needed (each one audited).</summary>
    public async Task<(ExportDownload? File, string? Error)> DownloadAsync(string id, Actor actor, string? ip, CancellationToken ct = default)
    {
        if (!DiskCredentialExportStore.IsValidId(id)) return (null, "Export not found.");
        var export = await db.CredentialExports.FirstOrDefaultAsync(e => e.Id == id, ct);
        if (export is null || export.Status == CredentialExportStatus.Deleted) return (null, "Export not found.");
        if (export.CreatedByUserId != actor.UserId) return (null, "Only the Super Admin who generated this file can download it.");
        var content = await store.ReadAsync(id, ct);
        if (content is null) return (null, "The file is no longer on the server.");
        export.DownloadCount++;
        export.LastDownloadedAt = DateTime.UtcNow;
        Audit(AccountAuditAction.CredentialsDownloaded, actor, null, null, null, $"{export.CredentialCount} credential(s)", $"Export {id[..8]}… ({StudentCredentialsWorkbook.KindLabel(export.Kind)})", ip);
        await db.SaveChangesAsync(ct);
        return (new ExportDownload(export.FileName, content), null);
    }

    /// <summary>Any Super Admin may delete an export (the file goes; the metadata row stays, marked Deleted, for the audit).</summary>
    public async Task<ServiceResult> DeleteExportAsync(string id, Actor actor, string? ip, CancellationToken ct = default)
    {
        if (!DiskCredentialExportStore.IsValidId(id)) return ServiceResult.Fail("", "Export not found.");
        var export = await db.CredentialExports.FirstOrDefaultAsync(e => e.Id == id, ct);
        if (export is null || export.Status == CredentialExportStatus.Deleted) return ServiceResult.Fail("", "Export not found.");
        store.Delete(id);
        export.Status = CredentialExportStatus.Deleted;
        export.DeletedAt = DateTime.UtcNow;
        export.DeletedByUserId = actor.UserId;
        export.DeletedByName = Cut(actor.Name, AppUser.DisplayNameMaxLength);
        Audit(AccountAuditAction.CredentialsExportDeleted, actor, null, null, null, null,
            $"Export {id[..8]}… ({StudentCredentialsWorkbook.KindLabel(export.Kind)}, {export.CredentialCount} credential(s)) generated by {export.CreatedByName}", ip);
        await db.SaveChangesAsync(ct);
        return ServiceResult.Ok();
    }

    // ------------------------------------------------------------------ audit

    private void Audit(AccountAuditAction action, Actor actor, AppUser? target, int? studentId, string? oldValue, string? newValue, string? detail, string? ip = null) =>
        db.AccountAuditEvents.Add(new AccountAuditEvent
        {
            At = DateTime.UtcNow, Action = action, ActorUserId = actor.UserId, ActorName = Cut(actor.Name, AccountAuditEvent.TextMaxLength),
            TargetUserId = target?.Id, TargetStudentId = studentId ?? target?.StudentId, TargetName = Cut(target?.DisplayName, AccountAuditEvent.TextMaxLength),
            OldValue = Cut(oldValue, AccountAuditEvent.TextMaxLength), NewValue = Cut(newValue, AccountAuditEvent.TextMaxLength),
            Detail = Cut(detail, AccountAuditEvent.TextMaxLength), IpAddress = ip ?? http?.HttpContext?.Connection.RemoteIpAddress?.ToString(),
        });

    private static string? Cut(string? s, int max) => s is null ? null : s.Length <= max ? s : s[..max];
}
