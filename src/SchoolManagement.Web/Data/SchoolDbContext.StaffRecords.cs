using System.Globalization;
using Microsoft.AspNetCore.Http;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.ChangeTracking;
using Microsoft.EntityFrameworkCore.Infrastructure;
using SchoolManagement.Web.Entities;

namespace SchoolManagement.Web.Data;

/// <summary>
/// Staff profile records: qualifications, restricted HR notes, source workbook values and the change history of staff fields.
/// Every save records the changed staff profile fields (old value, new value, who, when, through what) in StaffChangeLogs,
/// whichever page or service changed them; bulk updates that bypass the change tracker (ExecuteUpdate) are not seen.
/// </summary>
public partial class SchoolDbContext
{
    public DbSet<StaffQualification> StaffQualifications => Set<StaffQualification>();
    public DbSet<StaffNote> StaffNotes => Set<StaffNote>();
    public DbSet<StaffSourceValue> StaffSourceValues => Set<StaffSourceValue>();
    public DbSet<StaffChangeLog> StaffChangeLogs => Set<StaffChangeLog>();

    private static void ConfigureStaffRecords(ModelBuilder b)
    {
        b.Entity<StaffMember>().Property(x => x.DateOfBirth);
        b.Entity<StaffMember>().Property(x => x.ContractStatus).HasMaxLength(StaffMember.ContractStatusMaxLength);

        b.Entity<StaffQualification>(e =>
        {
            e.ToTable("StaffQualifications", t =>
            {
                t.HasCheckConstraint("CK_StaffQualifications_Year",
                    $"[GraduationYear] IS NULL OR [GraduationYear] BETWEEN {StaffQualification.MinYear} AND {StaffQualification.MaxYear}");
                t.HasCheckConstraint("CK_StaffQualifications_Status", "[VerificationStatus] BETWEEN 1 AND 4");
            });
            e.Property(x => x.DegreeType).HasMaxLength(StaffQualification.DegreeTypeMaxLength);
            e.Property(x => x.Faculty).HasMaxLength(StaffQualification.FacultyMaxLength);
            e.Property(x => x.ArabicText).HasMaxLength(StaffQualification.OriginalTextMaxLength);
            // Existing rows become "Unverified" (recorded from a source, not checked against a document).
            e.Property(x => x.VerificationStatus).HasDefaultValue(QualificationStatus.Unverified).HasSentinel((QualificationStatus)0);
            e.Property(x => x.VerificationNote).HasMaxLength(StaffQualification.VerificationNoteMaxLength);
            e.Property(x => x.DocumentReference).HasMaxLength(StaffQualification.DocumentReferenceMaxLength);
            e.Property(x => x.VerifiedBy).HasMaxLength(StaffChangeLog.ByMaxLength);
            e.HasOne<StaffDocument>().WithMany().HasForeignKey(x => x.SupportingDocumentId).OnDelete(DeleteBehavior.NoAction);
            e.HasOne<StaffSourceValue>().WithMany().HasForeignKey(x => x.SourceValueId).OnDelete(DeleteBehavior.NoAction);
            e.Property(x => x.Title).HasMaxLength(StaffQualification.TitleMaxLength).IsRequired();
            e.Property(x => x.Specialization).HasMaxLength(StaffQualification.SpecializationMaxLength);
            e.Property(x => x.Institution).HasMaxLength(StaffQualification.InstitutionMaxLength);
            e.Property(x => x.Grade).HasMaxLength(StaffQualification.GradeMaxLength);
            e.Property(x => x.Notes).HasMaxLength(StaffQualification.NotesMaxLength);
            e.Property(x => x.OriginalText).HasMaxLength(StaffQualification.OriginalTextMaxLength);
            e.Property(x => x.Source).HasMaxLength(StaffQualification.SourceMaxLength);
            e.Property(x => x.CreatedBy).HasMaxLength(StaffChangeLog.ByMaxLength);
            e.Property(x => x.UpdatedBy).HasMaxLength(StaffChangeLog.ByMaxLength);
            e.HasOne(x => x.StaffMember).WithMany().HasForeignKey(x => x.StaffMemberId).OnDelete(DeleteBehavior.Cascade);
            e.HasIndex(x => new { x.StaffMemberId, x.SortOrder });
        });

        b.Entity<StaffNote>(e =>
        {
            e.ToTable("StaffNotes", t => t.HasCheckConstraint("CK_StaffNotes_Category", "[Category] BETWEEN 1 AND 3"));
            e.Property(x => x.Translation).HasMaxLength(StaffNote.TextMaxLength);
            e.Property(x => x.TranslatedBy).HasMaxLength(StaffChangeLog.ByMaxLength);
            e.HasOne<StaffNote>().WithMany().HasForeignKey(x => x.ReplacedById).OnDelete(DeleteBehavior.NoAction);
            e.Property(x => x.Text).HasMaxLength(StaffNote.TextMaxLength).IsRequired();
            e.Property(x => x.Source).HasMaxLength(StaffNote.SourceMaxLength);
            e.Property(x => x.CreatedBy).HasMaxLength(StaffChangeLog.ByMaxLength);
            e.Property(x => x.RemovedBy).HasMaxLength(StaffChangeLog.ByMaxLength);
            e.HasOne(x => x.StaffMember).WithMany().HasForeignKey(x => x.StaffMemberId).OnDelete(DeleteBehavior.Cascade);
            e.HasIndex(x => new { x.StaffMemberId, x.CreatedAt });
        });

        b.Entity<StaffSourceValue>(e =>
        {
            e.ToTable("StaffSourceValues", t =>
            {
                t.HasCheckConstraint("CK_StaffSourceValues_Status", "[Status] BETWEEN 1 AND 7");
                t.HasCheckConstraint("CK_StaffSourceValues_Field", "[Field] BETWEEN 0 AND 11");
            });
            e.Property(x => x.Workbook).HasMaxLength(StaffSourceValue.WorkbookMaxLength).IsRequired();
            e.Property(x => x.Worksheet).HasMaxLength(StaffSourceValue.WorksheetMaxLength).IsRequired();
            e.Property(x => x.Column).HasMaxLength(StaffSourceValue.ColumnMaxLength).IsUnicode(false).IsRequired();
            e.Property(x => x.Header).HasMaxLength(StaffSourceValue.HeaderMaxLength);
            e.Property(x => x.Value).HasMaxLength(StaffSourceValue.ValueMaxLength).IsRequired();
            e.Property(x => x.SourceName).HasMaxLength(StaffSourceValue.NameMaxLength).IsRequired();
            e.Property(x => x.Note).HasMaxLength(StaffSourceValue.NoteMaxLength);
            e.Property(x => x.MatchEvidence).HasMaxLength(StaffSourceValue.MatchMaxLength);
            e.Property(x => x.ImportBatch).HasMaxLength(StaffSourceValue.BatchMaxLength).IsRequired();
            e.Property(x => x.ReviewedBy).HasMaxLength(StaffChangeLog.ByMaxLength);
            e.Property(x => x.Resolution).HasMaxLength(StaffSourceValue.ResolutionMaxLength);
            e.Ignore(x => x.IsOpen);
            // A staff record is archived rather than deleted; if one is deleted its source rows stay, as unattached rows.
            e.HasOne(x => x.StaffMember).WithMany().HasForeignKey(x => x.StaffMemberId).OnDelete(DeleteBehavior.SetNull);
            // One row per source cell: re-running the import never duplicates a value.
            e.HasIndex(x => new { x.Workbook, x.Worksheet, x.RowNumber, x.Column }).IsUnique().HasDatabaseName("UX_StaffSourceValues_Cell");
            e.HasIndex(x => new { x.StaffMemberId, x.Status });
            e.HasIndex(x => x.Status);
        });

        b.Entity<StaffChangeLog>(e =>
        {
            e.ToTable("StaffChangeLogs");
            e.Property(x => x.Field).HasMaxLength(StaffChangeLog.FieldMaxLength).IsRequired();
            e.Property(x => x.OldValue).HasMaxLength(StaffChangeLog.ValueMaxLength);
            e.Property(x => x.NewValue).HasMaxLength(StaffChangeLog.ValueMaxLength);
            e.Property(x => x.ChangedBy).HasMaxLength(StaffChangeLog.ByMaxLength);
            e.Property(x => x.Source).HasMaxLength(StaffChangeLog.SourceMaxLength);
            e.Property(x => x.Entity).HasMaxLength(StaffChangeLog.EntityMaxLength).IsUnicode(false);
            e.Property(x => x.Reason).HasMaxLength(StaffChangeLog.ReasonMaxLength);
            e.HasOne(x => x.StaffMember).WithMany().HasForeignKey(x => x.StaffMemberId).OnDelete(DeleteBehavior.Cascade);
            e.HasIndex(x => new { x.StaffMemberId, x.ChangedAt });
            e.HasIndex(x => new { x.StaffMemberId, x.Field });
        });
    }

    // ------------------------------------------------------------------ change history

    /// <summary>The staff profile fields whose changes are recorded (property name → shown label).</summary>
    public static readonly IReadOnlyDictionary<string, string> TrackedStaffFields = new Dictionary<string, string>
    {
        [nameof(StaffMember.FullName)] = "Full name",
        [nameof(StaffMember.JobTitle)] = "Job title",
        [nameof(StaffMember.ContactNumber)] = "Phone number",
        [nameof(StaffMember.SecondaryContactNumber)] = "Second phone number",
        [nameof(StaffMember.DateOfBirth)] = "Date of birth",
        [nameof(StaffMember.ContractStatus)] = "Contract",
        [nameof(StaffMember.DepartmentId)] = "Department",
        [nameof(StaffMember.Subcategory)] = "Subcategory",
        [nameof(StaffMember.Subject)] = "Subject",
        [nameof(StaffMember.ContractStartDate)] = "Contract start date",
        [nameof(StaffMember.ContractEndDate)] = "Contract end date",
        [nameof(StaffMember.ProbationLength)] = "Probation length",
        [nameof(StaffMember.ProbationStartDate)] = "Probation start date",
        [nameof(StaffMember.ProbationEndDate)] = "Probation end date",
        [nameof(StaffMember.EmploymentType)] = "Employment type",
        [nameof(StaffMember.WorkingHoursType)] = "Working hours",
        [nameof(StaffMember.WorkStart)] = "Work start",
        [nameof(StaffMember.WorkEnd)] = "Work end",
        [nameof(StaffMember.ArchivedAt)] = "Archived",
        [nameof(StaffMember.ArchiveReason)] = "Archive reason",
        [nameof(ManagementMember.Email)] = "Work e-mail",
        [nameof(ManagementMember.AppointedOn)] = "Appointed on",
        [nameof(ManagementMember.Position)] = "Leadership position",
        [nameof(ManagementMember.CustomPositionId)] = "Operation Team position",
        ["Qualification"] = "Qualification",
        [QualificationField.Title] = "Qualification (English)",
        [QualificationField.ArabicText] = "Qualification (Arabic)",
        [QualificationField.DegreeType] = "Degree type",
        [QualificationField.Faculty] = "Faculty / college",
        [QualificationField.Specialization] = "Specialization",
        [QualificationField.Institution] = "University",
        [QualificationField.GraduationYear] = "Graduation year",
        [QualificationField.Grade] = "Grade",
        [QualificationField.Status] = "Qualification status",
        [QualificationField.Document] = "Supporting document",
        ["Notes"] = "Notes",
        ["NoteTranslation"] = "Notes (English translation)",
    };

    /// <summary>The field names under which qualification changes are recorded (one history row per changed field).</summary>
    public static class QualificationField
    {
        public const string Title = "Qualification.Title", ArabicText = "Qualification.ArabicText", DegreeType = "Qualification.DegreeType",
            Faculty = "Qualification.Faculty", Specialization = "Qualification.Specialization", Institution = "Qualification.Institution",
            GraduationYear = "Qualification.GraduationYear", Grade = "Qualification.Grade", Status = "Qualification.Status", Document = "Qualification.Document";

        /// <summary>Entity property → history field name.</summary>
        public static readonly IReadOnlyDictionary<string, string> Properties = new Dictionary<string, string>
        {
            [nameof(StaffQualification.Title)] = Title, [nameof(StaffQualification.ArabicText)] = ArabicText,
            [nameof(StaffQualification.DegreeType)] = DegreeType, [nameof(StaffQualification.Faculty)] = Faculty,
            [nameof(StaffQualification.Specialization)] = Specialization, [nameof(StaffQualification.Institution)] = Institution,
            [nameof(StaffQualification.GraduationYear)] = GraduationYear, [nameof(StaffQualification.Grade)] = Grade,
            [nameof(StaffQualification.VerificationStatus)] = Status, [nameof(StaffQualification.SupportingDocumentId)] = Document,
            [nameof(StaffQualification.DocumentReference)] = Document,
        };
    }

    /// <summary>Records the pending changes of staff profile fields and qualifications as StaffChangeLog rows (same save).</summary>
    private void CaptureStaffChanges()
    {
        // Entries<T>() detects pending changes itself (when automatic detection is on, as everywhere in the app).
        List<StaffChangeLog>? logs = null;
        var now = DateTime.UtcNow;
        var (by, source) = StaffChangeScope.Resolve(this);

        foreach (var entry in ChangeTracker.Entries<StaffMember>())
        {
            if (entry.State != EntityState.Modified) continue;
            foreach (var p in entry.Properties)
            {
                if (!p.IsModified || !TrackedStaffFields.ContainsKey(p.Metadata.Name)) continue;
                var before = Show(p.OriginalValue);
                var after = Show(p.CurrentValue);
                if (before == after) continue;
                (logs ??= []).Add(Log(entry.Entity.Id, p.Metadata.Name, before, after, "Staff", null));
            }
        }

        foreach (var entry in ChangeTracker.Entries<StaffQualification>())
        {
            var q = entry.Entity;
            switch (entry.State)
            {
                case EntityState.Added:
                    // The new record's id is known only once saved: it is filled in by FillPendingIds after the save.
                    var added = Log(q.StaffMemberId, "Qualification", null, Describe(q), "Qualification", null);
                    (logs ??= []).Add(added);
                    (_pendingIds ??= []).Add((added, entry));
                    break;
                case EntityState.Deleted:
                    (logs ??= []).Add(Log(q.StaffMemberId, "Qualification", Describe(entry, original: true), null, "Qualification", q.Id));
                    break;
                case EntityState.Modified:
                    var before = Describe(entry, original: true);
                    var after = Describe(q);
                    if (before != after) (logs ??= []).Add(Log(q.StaffMemberId, "Qualification", before, after, "Qualification", q.Id));
                    // One row per changed field, so the history of a single field (e.g. the Arabic text) can be shown.
                    foreach (var p in entry.Properties)
                    {
                        if (!p.IsModified || !QualificationField.Properties.TryGetValue(p.Metadata.Name, out var field)) continue;
                        var (o, n) = (Show(p.OriginalValue), Show(p.CurrentValue));
                        if (o != n) (logs ??= []).Add(Log(q.StaffMemberId, field, o, n, "Qualification", q.Id));
                    }
                    break;
            }
        }

        if (logs is not null) StaffChangeLogs.AddRange(logs);

        StaffChangeLog Log(int staffId, string field, string? before, string? after, string entity, int? entityId) => new()
        {
            StaffMemberId = staffId, Field = field, OldValue = Cut(before), NewValue = Cut(after), ChangedAt = now, ChangedBy = by, Source = source,
            Entity = entity, EntityId = entityId, Reason = StaffChangeScope.CurrentReason,
        };
    }

    private List<(StaffChangeLog Log, EntityEntry<StaffQualification> Entry)>? _pendingIds;

    /// <summary>After a save: the history rows of qualifications added in it get the new records' ids (saved again if any).</summary>
    private bool FillPendingIds()
    {
        if (_pendingIds is null) return false;
        foreach (var (log, entry) in _pendingIds) log.EntityId = entry.Entity.Id;
        _pendingIds = null;
        return true;
    }

    private static string? Cut(string? value) => value is { Length: > StaffChangeLog.ValueMaxLength } v ? v[..StaffChangeLog.ValueMaxLength] : value;

    private static string? Show(object? value) => value switch
    {
        null => null,
        string s => s.Length == 0 ? null : s,
        DateOnly d => d.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture),
        DateTime dt => dt.ToString("yyyy-MM-dd HH:mm", CultureInfo.InvariantCulture),
        TimeOnly t => t.ToString("HH:mm", CultureInfo.InvariantCulture),
        Enum e => e.ToString(),
        IFormattable f => f.ToString(null, CultureInfo.InvariantCulture),
        _ => value.ToString(),
    };

    private static string Describe(StaffQualification q) => Describe(q.Title, q.Specialization, q.Institution, q.GraduationYear, q.Grade);

    private static string Describe(EntityEntry<StaffQualification> entry, bool original) => Describe(
        (string)entry.Property(x => x.Title).OriginalValue, entry.Property(x => x.Specialization).OriginalValue,
        entry.Property(x => x.Institution).OriginalValue, entry.Property(x => x.GraduationYear).OriginalValue, entry.Property(x => x.Grade).OriginalValue);

    private static string Describe(string title, string? specialization, string? institution, int? year, string? grade) =>
        string.Join(" · ", new[] { title, specialization, institution, year?.ToString(CultureInfo.InvariantCulture), grade }.Where(s => !string.IsNullOrWhiteSpace(s)));
}

/// <summary>
/// Who is changing staff records and through what, for the change history. A command or service can name its own
/// (e.g. the Excel import) with <see cref="Begin"/>; otherwise the signed-in user (or the Super Admin / "Working as" person)
/// and the page's path are recorded.
/// </summary>
public static class StaffChangeScope
{
    private static readonly AsyncLocal<(string? By, string? Source)?> Current = new();
    private static readonly AsyncLocal<string?> CurrentReasonValue = new();

    /// <summary>The reason given for the changes being saved (recorded on every history row of the save).</summary>
    public static string? CurrentReason => CurrentReasonValue.Value is { Length: > StaffChangeLog.ReasonMaxLength } r ? r[..StaffChangeLog.ReasonMaxLength] : CurrentReasonValue.Value;

    /// <summary>Who, through what, and why (the reason is optional).</summary>
    public static IDisposable Begin(string? by, string source, string? reason)
    {
        var previous = Current.Value;
        var previousReason = CurrentReasonValue.Value;
        Current.Value = (by, source);
        CurrentReasonValue.Value = string.IsNullOrWhiteSpace(reason) ? null : reason.Trim();
        return new ResetBoth(previous, previousReason);
    }

    private sealed class ResetBoth((string? By, string? Source)? previous, string? reason) : IDisposable
    {
        public void Dispose() { Current.Value = previous; CurrentReasonValue.Value = reason; }
    }

    public static IDisposable Begin(string? by, string source)
    {
        var previous = Current.Value;
        Current.Value = (by, source);
        return new Reset(previous);
    }

    internal static (string? By, string? Source) Resolve(DbContext db)
    {
        var scoped = Current.Value;
        var http = db.GetService<IDbContextOptions>().FindExtension<CoreOptionsExtension>()?.ApplicationServiceProvider
            ?.GetService(typeof(IHttpContextAccessor)) is IHttpContextAccessor accessor ? accessor.HttpContext : null;
        var by = scoped?.By ?? Actor(http);
        var source = scoped?.Source ?? (http is null ? "System" : $"{http.Request.Method} {http.Request.Path}");
        return (by is { Length: > StaffChangeLog.ByMaxLength } b ? b[..StaffChangeLog.ByMaxLength] : by,
            source is { Length: > StaffChangeLog.SourceMaxLength } s ? s[..StaffChangeLog.SourceMaxLength] : source);
    }

    /// <summary>Without a database query (the save is in progress): the account's display name, the "Working as" id, or the Super Admin.</summary>
    private static string? Actor(HttpContext? http)
    {
        if (http is null) return "System";
        if (http.User.Identity is { IsAuthenticated: true } identity)
            return http.User.FindFirst(Services.Accounts.AccountClaims.DisplayName)?.Value ?? identity.Name;
        return int.TryParse(http.Request.Cookies[Services.HttpCurrentUser.OperatorCookie], out var id)
            ? $"Staff #{id} (Working as)" : Services.CurrentUserNames.SuperAdmin;
    }

    private sealed class Reset((string? By, string? Source)? previous) : IDisposable
    {
        public void Dispose() => Current.Value = previous;
    }
}
