using Microsoft.EntityFrameworkCore;
using SchoolManagement.Web.Common;
using SchoolManagement.Web.Data;
using SchoolManagement.Web.Entities;
using SchoolManagement.Web.Services.Erp;

namespace SchoolManagement.Web.Services.HealthClinic;

/// <summary>Shared helpers for the Phase 1d/1e clinic services.</summary>
public static class ClinicAccessExtensions
{
    /// <summary>True when the request holds at least one of the permissions (each still checked by the clinic's own rules).</summary>
    public static async Task<bool> HasAnyAsync(this IClinicAccess clinic, CancellationToken ct, params ClinicPermission[] permissions)
    {
        foreach (var p in permissions)
            if (await clinic.HasAsync(p, ct)) return true;
        return false;
    }

    /// <summary>Throws <see cref="ModuleAccessDeniedException"/> unless the request holds at least one of the permissions.</summary>
    public static async Task EnsureAnyAsync(this IClinicAccess clinic, CancellationToken ct, params ClinicPermission[] permissions)
    {
        clinic.EnsureVerified();
        if (!await clinic.HasAnyAsync(ct, permissions)) await clinic.EnsureAsync(permissions[0], ct);   // throws with the module's message
    }
}

/// <summary>
/// Field history of the clinic's Phase 1d records in the existing <see cref="HealthRecordChange"/> table (encrypted before and
/// after values, who and when). Saved with the caller's next SaveChanges.
/// </summary>
public sealed class ClinicHistory(SchoolDbContext db, ClinicFieldCipher cipher, ICurrentUser user)
{
    private const string ChangesTable = "HealthRecordChanges";

    public void Add(int studentId, string recordType, int recordId, string field, HealthRecordChangeKind kind, string? before, string? after)
    {
        var row = new HealthRecordChange
        {
            StudentId = studentId, RecordType = recordType, RecordId = recordId, Field = field, Kind = kind,
            ChangedAt = SchoolTime.Current.UtcNow, ChangedBy = ModuleActivityLog.Cut(user.AccountName(), HealthRecordChange.ActorMaxLength), ChangedByStaffId = user.StaffId,
        };
        var key = row.RecordKey.ToString("N");
        row.BeforeValue = before is null ? null : cipher.Encrypt(before, new ClinicFieldContext(ChangesTable, nameof(row.BeforeValue), key));
        row.AfterValue = after is null ? null : cipher.Encrypt(after, new ClinicFieldContext(ChangesTable, nameof(row.AfterValue), key));
        db.HealthRecordChanges.Add(row);
    }

    public string? Seal(string? plain, string table, string column, Guid recordKey) =>
        plain is null ? null : cipher.Encrypt(plain, new ClinicFieldContext(table, column, recordKey.ToString("N")));

    public string? Open(string? stored, string table, string column, Guid recordKey) =>
        stored is null ? null : cipher.Decrypt(stored, new ClinicFieldContext(table, column, recordKey.ToString("N")));

    public string? Actor(int max = 150) => ModuleActivityLog.Cut(user.AccountName(), max);
}

/// <summary>Active students by name or list number, for the clinic's "choose a student" steps (callers check their permission first).</summary>
public static class ClinicStudentSearch
{
    public static async Task<List<ClinicSearchRow>> SearchAsync(SchoolDbContext db, string? term, CancellationToken ct)
    {
        var clean = TextNormalizer.CleanText(term);
        if (clean.Length == 0) return [];
        var q = db.Students.AsNoTracking().Where(s => s.Status == StudentStatus.Active);
        q = int.TryParse(clean, System.Globalization.NumberStyles.None, System.Globalization.CultureInfo.InvariantCulture, out var n)
            ? q.Where(s => s.ListNumber == n || s.FullName.Contains(clean)) : q.Where(s => s.FullName.Contains(clean));
        return await q.OrderBy(s => s.FullName).Take(30).Select(s => new ClinicSearchRow(s.Id, s.FullName, s.SchoolClass.Name, s.ListNumber, null)).ToListAsync(ct);
    }
}
