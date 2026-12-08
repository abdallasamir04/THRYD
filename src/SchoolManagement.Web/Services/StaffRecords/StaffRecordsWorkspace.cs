using System.Globalization;
using System.Text.RegularExpressions;
using Microsoft.EntityFrameworkCore;
using SchoolManagement.Web.Common;
using SchoolManagement.Web.Data;
using SchoolManagement.Web.Entities;

namespace SchoolManagement.Web.Services.StaffRecords;

// ============================================================ view data

/// <summary>The two record sections, mirroring the two source workbooks ("Current employees" and "New employees").</summary>
public enum RecordsSection { Current, New, Review }

/// <summary>What the Qualification cell shows: the recorded English title and its status, or the source wording awaiting a decision.</summary>
public sealed record QualificationCell(int? Id, string? Title, string? Detail, QualificationStatus? Status, string? SourceText, int Count)
{
    /// <summary>"Not Available": no record and nothing in the sources.</summary>
    public bool IsMissing => Id is null && SourceText is null;
    /// <summary>Only in a source (unclear wording or conflicting sources): a Super Admin records it from the editor.</summary>
    public bool IsSourceOnly => Id is null && SourceText is not null;
}

/// <summary>The record note as the table shows it: English first; the Arabic original kept with it.</summary>
public sealed record NoteCell(int? Id, string? Text, string? Original, bool Translated, int Versions);

/// <summary>A date recorded in THRYD, or (when none is) what the sources say, never applied without a decision.</summary>
public sealed record DateCell(DateOnly? Recorded, IReadOnlyList<DateOnly> Readings, string? SourceText)
{
    public bool IsUnconfirmed => Recorded is null && SourceText is not null;
    public bool IsAmbiguous => Recorded is null && Readings.Count != 1 && SourceText is not null;
}

public sealed class EmployeeRecordRow
{
    public required int StaffId { get; init; }
    public required string Name { get; init; }
    public string? Position { get; init; }
    public string? Department { get; init; }
    public bool IsManagement { get; init; }
    /// <summary>The source list's running number ("M"), when the person is on that list.</summary>
    public int? ListNumber { get; init; }
    /// <summary>The job as the source row writes it (shown only in the details).</summary>
    public string? SourceJob { get; init; }
    public required QualificationCell Qualification { get; init; }
    public string? Phone { get; init; }
    public string? SecondaryPhone { get; init; }
    public bool PhoneInReview { get; init; }
    public required DateCell Start { get; init; }
    public required DateCell Birth { get; init; }
    public int? GraduationYear { get; init; }
    public bool GraduationYearFromSource { get; init; }
    public string? Contract { get; init; }
    public required NoteCell Note { get; init; }
    public int OpenItems { get; init; }
}

public sealed class StaffRecordsPage
{
    public required RecordsSection Section { get; init; }
    public required IReadOnlyList<EmployeeRecordRow> Current { get; init; }
    public required IReadOnlyList<EmployeeRecordRow> New { get; init; }
    public required RecordsReview Review { get; init; }
}

public sealed record ReviewQualification(int StaffId, string Name, int? QualificationId, string? Title, QualificationStatus Status, string? Note, string? SourceText);
public sealed record ReviewStartDate(int StaffId, string Name, IReadOnlyList<(StaffSourceValue Value, IReadOnlyList<DateOnly> Readings)> Values, DateOnly? Agreed);
public sealed record ReviewValue(StaffSourceValue Value, string? StaffName, string? Current);

public sealed class RecordsReview
{
    public required IReadOnlyList<ReviewQualification> Qualifications { get; init; }
    public required IReadOnlyList<ReviewStartDate> StartDates { get; init; }
    public required IReadOnlyList<ReviewValue> Conflicts { get; init; }
    public required IReadOnlyList<ReviewValue> Dates { get; init; }
    /// <summary>Every other open source value (for example a qualification wording to verify): nothing open is left out of Review.</summary>
    public required IReadOnlyList<ReviewValue> Others { get; init; }
    public required IReadOnlyList<StaffSourceValue> Unclassified { get; init; }
    public required IReadOnlyList<StaffSourceGroup> Unmatched { get; init; }
    public int Open => Qualifications.Count + StartDates.Count + Conflicts.Count + Dates.Count + Others.Count + Unclassified.Count;
}

public sealed record RecordHistoryRow(long Id, string Field, string Label, string? OldValue, string? NewValue, DateTime ChangedAt, string? ChangedBy, string? Source, string? Reason);

public sealed class EmployeeRecordDetails
{
    public required EmployeeRecordRow Row { get; init; }
    public required StaffMember Staff { get; init; }
    public int? CurrentListNumber { get; init; }
    public int? NewListNumber { get; init; }
    public required IReadOnlyList<StaffQualification> Qualifications { get; init; }
    public required IReadOnlyList<StaffSourceGroup> Sources { get; init; }
    public required IReadOnlyList<RecordHistoryRow> History { get; init; }
}

public sealed class NoteEditor
{
    public required int StaffId { get; init; }
    public required string StaffName { get; init; }
    public StaffNote? Current { get; init; }
    public required IReadOnlyList<StaffNote> Versions { get; init; }
    public string? Text { get; set; }
    public string? Reason { get; set; }
}

public sealed class QualificationEditorInput
{
    public int? Id { get; set; }
    public string? Title { get; set; }
    public string? DegreeType { get; set; }
    public string? Faculty { get; set; }
    public string? Specialization { get; set; }
    public string? Institution { get; set; }
    public int? GraduationYear { get; set; }
    public string? Grade { get; set; }
    public string? ArabicText { get; set; }
    public QualificationStatus Status { get; set; } = QualificationStatus.Unverified;
    public string? VerificationNote { get; set; }
    public int? SupportingDocumentId { get; set; }
    public string? DocumentReference { get; set; }
    public string? Reason { get; set; }
    /// <summary>A new record's source cell (the original wording is taken from it on the server, never from the form).</summary>
    public int? SourceValueId { get; set; }
}

public sealed record DocumentOption(int Id, string Label);

public sealed class QualificationEditor
{
    public required int StaffId { get; init; }
    public required string StaffName { get; init; }
    public required QualificationEditorInput Input { get; init; }
    public StaffQualification? Record { get; init; }
    /// <summary>The wording exactly as extracted (the source cell), never editable.</summary>
    public string? Extracted { get; init; }
    public string? SourceReference { get; init; }
    public required IReadOnlyList<DocumentOption> Documents { get; init; }
    public required IReadOnlyList<RecordHistoryRow> History { get; init; }
    public string? Guidance { get; init; }
    /// <summary>Every qualification wording the current source workbooks hold for this person (evidence for the decision).</summary>
    public required IReadOnlyList<(string Where, string Text)> Wordings { get; init; }
}

public sealed class RecordDetailsInput
{
    public string? Phone { get; set; }
    public string? SecondaryPhone { get; set; }
    public DateOnly? DateOfBirth { get; set; }
    public DateOnly? StartDate { get; set; }
    public string? Contract { get; set; }
    public string? Reason { get; set; }
}

public sealed class RecordDetailsForm
{
    public required int StaffId { get; init; }
    public required string StaffName { get; init; }
    public required RecordDetailsInput Input { get; init; }
    public DateOnly? CurrentStart { get; init; }
}

// ============================================================ service

/// <summary>
/// Staff Records (Super Admin): the employee records as the source workbooks organize them — Current Employees (the Staff
/// List) and New Employees (the hiring report) — with editable notes in versions, the qualification editor, the record's
/// details and the field history. Every change is recorded (who, when, old and new value, and the reason when given).
/// </summary>
public interface IStaffRecordsWorkspace
{
    Task<StaffRecordsPage> PageAsync(RecordsSection section, CancellationToken ct = default);
    Task<EmployeeRecordDetails?> DetailsAsync(int staffId, CancellationToken ct = default);
    Task<NoteEditor?> NoteEditorAsync(int staffId, CancellationToken ct = default);
    Task<ServiceResult> SaveNoteAsync(int staffId, string? text, int? currentId, string? reason, CancellationToken ct = default);
    Task<QualificationEditor?> QualificationEditorAsync(int staffId, int? qualificationId, QualificationEditorInput? posted = null, CancellationToken ct = default);
    Task<ServiceResult> SaveQualificationAsync(int staffId, QualificationEditorInput input, CancellationToken ct = default);
    Task<RecordDetailsForm?> DetailsFormAsync(int staffId, CancellationToken ct = default);
    Task<ServiceResult> SaveDetailsAsync(int staffId, RecordDetailsInput input, CancellationToken ct = default);
    Task<IReadOnlyList<RecordHistoryRow>> HistoryAsync(int staffId, string? field, CancellationToken ct = default);
}

public sealed partial class StaffRecordsWorkspace(SchoolDbContext db, ICurrentUser user) : IStaffRecordsWorkspace
{
    private static readonly CultureInfo C = CultureInfo.InvariantCulture;
    public const string PageSource = "Staff Records";
    private const int GraduationCertificateTypeId = 4;
    private static readonly StaffNoteCategory[] ThreadCategories = [StaffNoteCategory.HiringPaperwork, StaffNoteCategory.RecordNote];

    /// <summary>The fields whose history can be opened from the records (history key → label).</summary>
    public static readonly IReadOnlyDictionary<string, string> HistoryFields = new Dictionary<string, string>
    {
        [nameof(StaffMember.FullName)] = "Employee name",
        [nameof(StaffMember.JobTitle)] = "Position",
        [nameof(StaffMember.DateOfBirth)] = "Date of birth",
        [nameof(StaffMember.ContractStartDate)] = "Start date",
        [nameof(StaffMember.ContactNumber)] = "Phone number",
        [nameof(StaffMember.SecondaryContactNumber)] = "Second phone number",
        [nameof(StaffMember.ContractStatus)] = "Contract",
        ["Qualification"] = "Qualification",
        [SchoolDbContext.QualificationField.GraduationYear] = "Graduation year",
        ["Notes"] = "Notes",
    };

    // ------------------------------------------------------------------ the records

    public async Task<StaffRecordsPage> PageAsync(RecordsSection section, CancellationToken ct = default)
    {
        var data = await LoadAsync(null, ct);
        var current = data.Staff.Where(s => s.ArchivedAt is null)
            .Select(s => Row(s, data, StaffSourceImporter.StaffListFile))
            .OrderBy(r => r.ListNumber is null).ThenBy(r => r.ListNumber).ThenBy(r => r.Name, StringComparer.OrdinalIgnoreCase).ToList();
        var hiringIds = data.Values.Where(v => v.Workbook == StaffSourceImporter.HiringReportFile && v.StaffMemberId is not null).Select(v => v.StaffMemberId!.Value).ToHashSet();
        var @new = data.Staff.Where(s => hiringIds.Contains(s.Id))
            .Select(s => Row(s, data, StaffSourceImporter.HiringReportFile))
            .OrderBy(r => r.ListNumber is null).ThenBy(r => r.ListNumber).ThenBy(r => r.Name, StringComparer.OrdinalIgnoreCase).ToList();
        return new StaffRecordsPage { Section = section, Current = current, New = @new, Review = Review(data) };
    }

    public async Task<EmployeeRecordDetails?> DetailsAsync(int staffId, CancellationToken ct = default)
    {
        var data = await LoadAsync(staffId, ct);
        var s = data.Staff.FirstOrDefault(x => x.Id == staffId);
        if (s is null) return null;
        var mine = data.Values.Where(v => v.StaffMemberId == staffId).ToList();
        return new EmployeeRecordDetails
        {
            Row = Row(s, data, mine.Any(v => v.Workbook == StaffSourceImporter.HiringReportFile) && !mine.Any(v => v.Workbook == StaffSourceImporter.StaffListFile && v.Worksheet == "Sheet1")
                ? StaffSourceImporter.HiringReportFile : StaffSourceImporter.StaffListFile),
            Staff = s,
            CurrentListNumber = ListNumber(mine, StaffSourceImporter.StaffListFile),
            NewListNumber = ListNumber(mine, StaffSourceImporter.HiringReportFile),
            Qualifications = data.Qualifications.Where(q => q.StaffMemberId == staffId).OrderBy(q => q.SortOrder).ThenBy(q => q.Id).ToList(),
            Sources = StaffRecordsService.Group(mine),
            History = await HistoryAsync(staffId, null, ct),
        };
    }

    private sealed record Data(List<StaffMember> Staff, List<StaffSourceValue> Values, List<StaffQualification> Qualifications, List<StaffNote> Notes,
        Dictionary<int, string> Departments);

    private async Task<Data> LoadAsync(int? staffId, CancellationToken ct)
    {
        var staff = await db.StaffMembers.AsNoTracking().Where(s => staffId == null || s.Id == staffId).OrderBy(s => s.Id).ToListAsync(ct);
        var values = await db.StaffSourceValues.AsNoTracking().Where(v => staffId == null || v.StaffMemberId == staffId).ToListAsync(ct);
        var quals = await db.StaffQualifications.AsNoTracking().Where(q => staffId == null || q.StaffMemberId == staffId).ToListAsync(ct);
        var notes = await db.StaffNotes.AsNoTracking().Where(n => (staffId == null || n.StaffMemberId == staffId) && ThreadCategories.Contains(n.Category)).ToListAsync(ct);
        var departments = await db.Departments.AsNoTracking().ToDictionaryAsync(d => d.Id, d => d.Name, ct);
        return new Data(staff, values, quals, notes, departments);
    }

    private static EmployeeRecordRow Row(StaffMember s, Data data, string listWorkbook)
    {
        var mine = data.Values.Where(v => v.StaffMemberId == s.Id).ToList();
        var quals = data.Qualifications.Where(q => q.StaffMemberId == s.Id).OrderBy(q => q.SortOrder).ThenBy(q => q.Id).ToList();
        var notes = data.Notes.Where(n => n.StaffMemberId == s.Id).ToList();
        var current = notes.Where(n => n.RemovedAt is null).OrderByDescending(n => n.CreatedAt).ThenByDescending(n => n.Id).FirstOrDefault();
        var latest = mine.Where(v => v.Workbook != StaffSourceImporter.OlderReportFile).ToList();
        var first = quals.FirstOrDefault();
        var yearSource = latest.Where(v => v.Field == StaffSourceField.GraduationYear).Select(v => int.TryParse(v.Value, NumberStyles.None, C, out var y) ? y : (int?)null)
            .Where(y => y is not null).Distinct().ToList();
        return new EmployeeRecordRow
        {
            StaffId = s.Id, Name = s.FullName, Position = s.JobTitle, IsManagement = s is ManagementMember,
            Department = s.DepartmentId is { } d ? data.Departments.GetValueOrDefault(d) : null,
            ListNumber = ListNumber(mine, listWorkbook),
            SourceJob = latest.Where(v => v.Workbook == listWorkbook && v.Field == StaffSourceField.JobTitle).Select(v => v.Value.Trim()).FirstOrDefault(),
            Qualification = Qualification(first, quals.Count, latest),
            Phone = s.ContactNumber, SecondaryPhone = s.SecondaryContactNumber,
            PhoneInReview = mine.Any(v => v.Field == StaffSourceField.Phone && v.IsOpen),
            Start = DateFrom(s.ContractStartDate, latest.Where(v => v.Field == StaffSourceField.StartDate)),
            Birth = DateFrom(s.DateOfBirth, latest.Where(v => v.Field == StaffSourceField.DateOfBirth)),
            GraduationYear = first?.GraduationYear ?? (yearSource.Count == 1 ? yearSource[0] : null),
            GraduationYearFromSource = first?.GraduationYear is null && yearSource.Count == 1,
            Contract = s.ContractStatus,
            Note = current is null ? new NoteCell(null, null, null, false, notes.Count)
                : new NoteCell(current.Id, current.Translation ?? current.Text, current.Translation is null ? null : current.Text, current.Translation is not null, notes.Count),
            OpenItems = mine.Count(v => v.IsOpen) + (quals.Any(q => q.VerificationStatus == QualificationStatus.NeedsReview) ? 1 : 0),
        };
    }

    private static QualificationCell Qualification(StaffQualification? q, int count, List<StaffSourceValue> latest)
    {
        if (q is not null)
            return new(q.Id, q.Title, string.Join(" · ", new[] { q.Specialization, q.Institution }.Where(x => !string.IsNullOrWhiteSpace(x))) is { Length: > 0 } d ? d : null,
                q.VerificationStatus, null, count);
        var source = latest.Where(StaffRecordsReconciler.IsQualification).Select(v => v.Value.Trim()).FirstOrDefault(v => v.Length > 0);
        return new(null, null, null, source is null ? null : QualificationStatus.NeedsReview, source, 0);
    }

    private static DateCell DateFrom(DateOnly? recorded, IEnumerable<StaffSourceValue> values)
    {
        if (recorded is not null) return new(recorded, [], null);
        var list = values.ToList();
        if (list.Count == 0) return new(null, [], null);
        // Every source's readings; a date is offered only when it is the one reading all of them share.
        var sets = list.Select(v => StaffRecordsService.DateReadings(v.Value)).Where(r => r.Count > 0).ToList();
        var common = sets.Count == 0 ? [] : sets.Skip(1).Aggregate((IEnumerable<DateOnly>)sets[0], (acc, r) => acc.Intersect(r)).ToList();
        return new(null, common.Count > 0 ? common : sets.SelectMany(r => r).Distinct().ToList(), list[0].Value);
    }

    private static int? ListNumber(IEnumerable<StaffSourceValue> values, string workbook) =>
        values.Where(v => v.Workbook == workbook && v.Field == StaffSourceField.RowNumber && (workbook != StaffSourceImporter.StaffListFile || v.Worksheet == "Sheet1"))
            .OrderBy(v => v.RowNumber).Select(v => LeadingNumber().Match(v.Value)).Where(m => m.Success)
            .Select(m => (int?)int.Parse(m.Value, C)).FirstOrDefault();

    [GeneratedRegex(@"^\d+")]
    private static partial Regex LeadingNumber();

    // ------------------------------------------------------------------ review queue

    private static RecordsReview Review(Data data)
    {
        var names = data.Staff.ToDictionary(s => s.Id);
        var active = data.Staff.Where(s => s.ArchivedAt is null).Select(s => s.Id).ToHashSet();
        var quals = new List<ReviewQualification>();
        // "Incomplete" describes the source (no degree level / field written); it is not a pending decision since 8 Dec 2026.
        foreach (var q in data.Qualifications.Where(q => active.Contains(q.StaffMemberId) && q.VerificationStatus is QualificationStatus.NeedsReview))
            quals.Add(new(q.StaffMemberId, names[q.StaffMemberId].FullName, q.Id, q.Title, q.VerificationStatus, q.VerificationNote, q.ArabicText ?? q.OriginalText));
        var withRecord = data.Qualifications.Select(q => q.StaffMemberId).ToHashSet();
        foreach (var g in data.Values.Where(v => v.StaffMemberId is { } id && active.Contains(id) && !withRecord.Contains(id) && StaffRecordsReconciler.IsQualification(v)
                     && v.Workbook != StaffSourceImporter.OlderReportFile && !string.IsNullOrWhiteSpace(v.Value)).GroupBy(v => v.StaffMemberId!.Value))
        {
            var plan = QualificationEvidence.For(g).Plan();
            quals.Add(new(g.Key, names[g.Key].FullName, null, plan.Title ?? plan.Suggestion, QualificationStatus.NeedsReview, plan.Note, g.First().Value.Trim()));
        }

        var starts = data.Values.Where(v => v.StaffMemberId is { } id && active.Contains(id) && v.Field == StaffSourceField.StartDate
                && v.Workbook != StaffSourceImporter.OlderReportFile && names[id].ContractStartDate is null && v.ReviewedAt is null && !string.IsNullOrWhiteSpace(v.Value))
            .GroupBy(v => v.StaffMemberId!.Value)
            .Select(g =>
            {
                var list = g.OrderBy(v => StaffRecordsService.SourceOrder(v.Workbook, v.Worksheet)).ThenBy(v => v.RowNumber)
                    .Select(v => (v, StaffRecordsService.DateReadings(v.Value))).ToList();
                var sets = list.Where(x => x.Item2.Count > 0).Select(x => x.Item2).ToList();
                var common = sets.Count == 0 ? [] : sets.Skip(1).Aggregate((IEnumerable<DateOnly>)sets[0], (acc, r) => acc.Intersect(r)).ToList();
                return new ReviewStartDate(g.Key, names[g.Key].FullName, list, common.Count == 1 ? common[0] : null);
            })
            .OrderBy(r => r.Name, StringComparer.OrdinalIgnoreCase).ToList();

        ReviewValue Item(StaffSourceValue v)
        {
            var s = names[v.StaffMemberId!.Value];
            return new(v, s.FullName, v.Field switch
            {
                StaffSourceField.Phone => s.ContactNumber,
                StaffSourceField.DateOfBirth => s.DateOfBirth?.ToString("d MMM yyyy", C),
                StaffSourceField.JobTitle => s.JobTitle,
                _ when StaffRecordsReconciler.IsQualification(v) => data.Qualifications.Where(q => q.StaffMemberId == s.Id).OrderBy(q => q.SortOrder).Select(q => q.Title).FirstOrDefault(),
                _ => null,
            });
        }
        var open = data.Values.Where(v => v.IsOpen && v.StaffMemberId is { } id && active.Contains(id)).OrderBy(v => names[v.StaffMemberId!.Value].FullName).ThenBy(v => v.RowNumber).ToList();
        return new RecordsReview
        {
            Qualifications = quals.OrderBy(q => q.Status).ThenBy(q => q.Name, StringComparer.OrdinalIgnoreCase).ToList(),
            StartDates = starts,
            Conflicts = open.Where(v => v.Field == StaffSourceField.Phone).Select(Item).ToList(),
            Dates = open.Where(v => v.Field == StaffSourceField.DateOfBirth).Select(Item).ToList(),
            // Start dates have their own list (grouped per person); every other open value is listed here.
            Others = open.Where(v => v.Field is not (StaffSourceField.Phone or StaffSourceField.DateOfBirth or StaffSourceField.StartDate)).Select(Item).ToList(),
            Unclassified = data.Values.Where(v => v.Field is StaffSourceField.Unlabelled or StaffSourceField.Other).OrderBy(v => v.Workbook).ThenBy(v => v.RowNumber).ToList(),
            Unmatched = StaffRecordsService.Group(data.Values.Where(v => v.StaffMemberId is null)),
        };
    }

    // ------------------------------------------------------------------ notes (versions; nothing is overwritten)

    public async Task<NoteEditor?> NoteEditorAsync(int staffId, CancellationToken ct = default)
    {
        var s = await db.StaffMembers.AsNoTracking().Where(x => x.Id == staffId).Select(x => new { x.Id, x.FullName }).FirstOrDefaultAsync(ct);
        if (s is null) return null;
        var versions = await db.StaffNotes.AsNoTracking().Where(n => n.StaffMemberId == staffId && ThreadCategories.Contains(n.Category))
            .OrderByDescending(n => n.CreatedAt).ThenByDescending(n => n.Id).ToListAsync(ct);
        var current = versions.FirstOrDefault(n => n.RemovedAt is null);
        return new NoteEditor { StaffId = s.Id, StaffName = s.FullName, Current = current, Versions = versions, Text = current?.Translation ?? current?.Text };
    }

    public async Task<ServiceResult> SaveNoteAsync(int staffId, string? text, int? currentId, string? reason, CancellationToken ct = default)
    {
        if (!await db.StaffMembers.AnyAsync(s => s.Id == staffId, ct)) return ServiceResult.Fail("", "This staff member no longer exists.");
        var body = (text ?? "").Trim();
        if (body.Length > StaffNote.TextMaxLength) return ServiceResult.Fail("Text", $"Use {StaffNote.TextMaxLength} characters or fewer.");
        if (reason is { Length: > StaffChangeLog.ReasonMaxLength }) return ServiceResult.Fail("Reason", $"Use {StaffChangeLog.ReasonMaxLength} characters or fewer.");
        var current = await db.StaffNotes.Where(n => n.StaffMemberId == staffId && ThreadCategories.Contains(n.Category) && n.RemovedAt == null)
            .OrderByDescending(n => n.CreatedAt).ThenByDescending(n => n.Id).FirstOrDefaultAsync(ct);
        // Someone else saved a newer version since the editor was opened: never overwrite it silently.
        if (current?.Id != currentId)
            return ServiceResult.Fail("Text", "The note was changed by someone else after you opened it. Close the editor and open it again to see the latest version.");
        var shown = current?.Translation ?? current?.Text;
        if (body == (shown ?? "")) return ServiceResult.Fail("Text", body.Length == 0 ? "Write the note." : "The note is unchanged.");

        var now = DateTime.UtcNow;
        var by = user.AccountName();
        await using var tx = db.Database.CurrentTransaction is null ? await db.Database.BeginTransactionAsync(ct) : null;
        StaffNote? next = null;
        if (body.Length > 0)
        {
            next = new StaffNote { StaffMemberId = staffId, Category = StaffNoteCategory.RecordNote, Text = body, Source = PageSource, CreatedAt = now, CreatedBy = by };
            db.StaffNotes.Add(next);
            await db.SaveChangesAsync(ct);
        }
        if (current is not null)
        {
            // The previous version is kept as it was: marked removed (replaced), never edited or deleted.
            current.RemovedAt = now;
            current.RemovedBy = by;
            current.ReplacedById = next?.Id;
        }
        db.StaffChangeLogs.Add(new StaffChangeLog
        {
            StaffMemberId = staffId, Field = "Notes", OldValue = Cut(shown, StaffChangeLog.ValueMaxLength), NewValue = body.Length == 0 ? null : Cut(body, StaffChangeLog.ValueMaxLength),
            ChangedAt = now, ChangedBy = by, Source = $"{PageSource} · Notes", Entity = "Note", EntityId = next?.Id ?? current?.Id,
            Reason = string.IsNullOrWhiteSpace(reason) ? null : reason.Trim(),
        });
        await db.SaveChangesAsync(ct);
        if (tx is not null) await tx.CommitAsync(ct);
        return ServiceResult.Ok(next?.Id ?? 0);
    }

    // ------------------------------------------------------------------ qualifications

    public async Task<QualificationEditor?> QualificationEditorAsync(int staffId, int? qualificationId, QualificationEditorInput? posted = null, CancellationToken ct = default)
    {
        var s = await db.StaffMembers.AsNoTracking().Where(x => x.Id == staffId).Select(x => new { x.Id, x.FullName }).FirstOrDefaultAsync(ct);
        if (s is null) return null;
        var quals = await db.StaffQualifications.AsNoTracking().Where(q => q.StaffMemberId == staffId).OrderBy(q => q.SortOrder).ThenBy(q => q.Id).ToListAsync(ct);
        var q = qualificationId is { } qid ? quals.FirstOrDefault(x => x.Id == qid) : null;
        if (qualificationId is not null && q is null) return null;
        var values = await db.StaffSourceValues.AsNoTracking().Where(v => v.StaffMemberId == staffId).ToListAsync(ct);
        var source = (q?.SourceValueId ?? posted?.SourceValueId) is { } sv ? values.FirstOrDefault(v => v.Id == sv) : null;
        string? guidance = null;

        var input = posted;
        if (input is null && q is not null)
        {
            input = new QualificationEditorInput
            {
                Id = q.Id, Title = q.Title, DegreeType = q.DegreeType, Faculty = q.Faculty, Specialization = q.Specialization, Institution = q.Institution,
                GraduationYear = q.GraduationYear, Grade = q.Grade, ArabicText = q.ArabicText, Status = q.VerificationStatus, VerificationNote = q.VerificationNote,
                SupportingDocumentId = q.SupportingDocumentId, DocumentReference = q.DocumentReference,
            };
        }
        else if (input is null)
        {
            // A new record, started from the sources: the checked reading when there is one; otherwise a faithful rendering that keeps
            // the uncertainty visible. Nothing is saved until a Super Admin saves it.
            var latest = values.Where(v => v.Workbook != StaffSourceImporter.OlderReportFile).ToList();
            var evidence = QualificationEvidence.For(latest);
            var plan = evidence.Plan();
            source = evidence.Arabic.FirstOrDefault() ?? evidence.English.FirstOrDefault();
            var suggestion = source is null ? null : QualificationReadings.Suggestion(source.Value);
            var reading = source is null ? null : QualificationReadings.Read(source.Value);
            input = new QualificationEditorInput
            {
                Title = plan.Title ?? suggestion?.Title ?? reading?.Title, DegreeType = plan.DegreeType ?? suggestion?.DegreeType ?? reading?.DegreeType,
                Specialization = plan.Specialization ?? suggestion?.Specialization, Institution = plan.Institution ?? suggestion?.Institution, Grade = plan.Grade,
                GraduationYear = plan.Year, ArabicText = evidence.Arabic.Select(v => v.Value.Trim()).FirstOrDefault(QualificationReadings.IsArabic),
                Status = source is null ? QualificationStatus.Unverified : plan.Status, VerificationNote = source is null ? null : plan.Note, SourceValueId = source?.Id,
            };
            guidance = source is null ? null : "Started from the source wording. Check it before saving: nothing is recorded until you save.";
        }

        var docs = await db.StaffDocuments.AsNoTracking()
            .Where(d => d.StaffMemberId == staffId && d.StaffDocumentTypeId == GraduationCertificateTypeId && d.RemovedAt == null && d.ReplacedById == null)
            .OrderByDescending(d => d.UploadedAt).Select(d => new { d.Id, d.FileName, d.UploadedAt, d.Status }).ToListAsync(ct);
        return new QualificationEditor
        {
            StaffId = s.Id, StaffName = s.FullName, Input = input, Record = q,
            Extracted = q?.OriginalText ?? source?.Value,
            SourceReference = source is not null ? SourceReference(source) : q?.Source is { } legacy ? StaffRecordsLabels.Readable(ReadableSource(legacy)) : null,
            Documents = docs.Select(d => new DocumentOption(d.Id, $"Graduation certificate · {d.FileName} · uploaded {Ui.Date(d.UploadedAt)} · {d.Status}")).ToList(),
            History = q is null ? [] : (await HistoryAsync(staffId, "Qualification", ct)).Where(h => h.Field == "Qualification" || h.Field.StartsWith("Qualification.", StringComparison.Ordinal)).ToList(),
            Guidance = guidance,
            Wordings = values.Where(v => v.Workbook != StaffSourceImporter.OlderReportFile && StaffRecordsReconciler.IsQualification(v) && !string.IsNullOrWhiteSpace(v.Value))
                .OrderBy(v => StaffRecordsService.SourceOrder(v.Workbook, v.Worksheet)).ThenBy(v => v.RowNumber)
                .Select(v => ($"{StaffRecordsService.SourceDescription(v.Workbook, v.Worksheet)} · row {v.RowNumber}", v.Value.Trim())).Distinct().ToList(),
        };
    }

    public async Task<ServiceResult> SaveQualificationAsync(int staffId, QualificationEditorInput x, CancellationToken ct = default)
    {
        if (!await db.StaffMembers.AnyAsync(s => s.Id == staffId, ct)) return ServiceResult.Fail("", "This staff member no longer exists.");
        var result = ServiceResult.Ok();
        var title = TextNormalizer.CleanText(x.Title);
        if (title.Length == 0) result.AddError(nameof(x.Title), "Enter the English qualification.");
        Check(result, nameof(x.Title), title, StaffQualification.TitleMaxLength);
        Check(result, nameof(x.DegreeType), x.DegreeType, StaffQualification.DegreeTypeMaxLength);
        Check(result, nameof(x.Faculty), x.Faculty, StaffQualification.FacultyMaxLength);
        Check(result, nameof(x.Specialization), x.Specialization, StaffQualification.SpecializationMaxLength);
        Check(result, nameof(x.Institution), x.Institution, StaffQualification.InstitutionMaxLength);
        Check(result, nameof(x.Grade), x.Grade, StaffQualification.GradeMaxLength);
        Check(result, nameof(x.ArabicText), x.ArabicText, StaffQualification.OriginalTextMaxLength);
        Check(result, nameof(x.VerificationNote), x.VerificationNote, StaffQualification.VerificationNoteMaxLength);
        Check(result, nameof(x.DocumentReference), x.DocumentReference, StaffQualification.DocumentReferenceMaxLength);
        Check(result, nameof(x.Reason), x.Reason, StaffChangeLog.ReasonMaxLength);
        if (x.GraduationYear is { } y && (y < StaffQualification.MinYear || y > SchoolWeek.Today.Year + 1))
            result.AddError(nameof(x.GraduationYear), $"Enter a year between {StaffQualification.MinYear} and {SchoolWeek.Today.Year + 1}.");
        if (!Enum.IsDefined(x.Status)) result.AddError(nameof(x.Status), "Choose a verification status.");
        if (x.SupportingDocumentId is { } doc && !await db.StaffDocuments.AnyAsync(d => d.Id == doc && d.StaffMemberId == staffId && d.RemovedAt == null, ct))
            result.AddError(nameof(x.SupportingDocumentId), "This document is not on this staff member's record.");
        // Verified needs evidence: a document in THRYD or a written reference to the document that was checked.
        if (x.Status == QualificationStatus.Verified && x.SupportingDocumentId is null && string.IsNullOrWhiteSpace(x.DocumentReference))
            result.AddError(nameof(x.DocumentReference), "To mark it Verified, choose the supporting document or describe the document you checked. A translation alone is not evidence.");
        if (!result.Succeeded) return result;

        StaffQualification q;
        if (x.Id is { } id)
        {
            var found = await db.StaffQualifications.FirstOrDefaultAsync(r => r.Id == id && r.StaffMemberId == staffId, ct);
            if (found is null) return ServiceResult.Fail("", "This qualification no longer exists.");
            q = found;
        }
        else
        {
            // Correcting is editing the existing record: a second record with the same qualification is refused.
            var same = await db.StaffQualifications.Where(r => r.StaffMemberId == staffId).Select(r => new { r.Title, r.GraduationYear }).ToListAsync(ct);
            if (same.Any(r => string.Equals(r.Title, title, StringComparison.OrdinalIgnoreCase) && (r.GraduationYear == x.GraduationYear || r.GraduationYear is null || x.GraduationYear is null)))
                return ServiceResult.Fail(nameof(x.Title), "This qualification is already recorded for this person. Edit the existing record instead of adding it again.");
            var order = await db.StaffQualifications.Where(r => r.StaffMemberId == staffId).Select(r => (int?)r.SortOrder).MaxAsync(ct) ?? 0;
            var from = x.SourceValueId is { } sv ? await db.StaffSourceValues.FirstOrDefaultAsync(v => v.Id == sv && v.StaffMemberId == staffId, ct) : null;
            q = new StaffQualification
            {
                StaffMemberId = staffId, SortOrder = order + 1, CreatedBy = user.AccountName(),
                OriginalText = from is null ? null : Cut(from.Value, StaffQualification.OriginalTextMaxLength),
                Source = from is null ? PageSource : Cut($"{from.Workbook} · {from.Worksheet} · row {from.RowNumber} · column {from.Column}", StaffQualification.SourceMaxLength),
                SourceValueId = from?.Id,
            };
            if (from is not null && from.ReviewedAt is null)
            {
                from.ReviewedAt = DateTime.UtcNow;
                from.ReviewedBy = user.AccountName();
                from.Resolution = Cut($"Recorded as a qualification in Staff Records: {title}.", StaffSourceValue.ResolutionMaxLength);
            }
            db.StaffQualifications.Add(q);
        }
        var wasVerified = q.VerificationStatus == QualificationStatus.Verified;
        q.Title = title;
        q.DegreeType = Clean(x.DegreeType);
        q.Faculty = Clean(x.Faculty);
        q.Specialization = Clean(x.Specialization);
        q.Institution = Clean(x.Institution);
        q.GraduationYear = x.GraduationYear;
        q.Grade = Clean(x.Grade);
        // The Arabic is kept exactly as typed (only trimmed): it may be a correction of the extracted wording.
        q.ArabicText = string.IsNullOrWhiteSpace(x.ArabicText) ? null : x.ArabicText.Trim();
        q.VerificationStatus = x.Status;
        q.VerificationNote = Clean(x.VerificationNote);
        q.SupportingDocumentId = x.SupportingDocumentId;
        q.DocumentReference = Clean(x.DocumentReference);
        if (x.Status == QualificationStatus.Verified && !wasVerified) { q.VerifiedAt = DateTime.UtcNow; q.VerifiedBy = user.AccountName(); }
        if (x.Status != QualificationStatus.Verified) { q.VerifiedAt = null; q.VerifiedBy = null; }
        q.UpdatedBy = user.AccountName();
        using (StaffChangeScope.Begin(null, $"{PageSource} · Qualification editor", x.Reason))
            await db.SaveChangesAsync(ct);
        return ServiceResult.Ok(q.Id);
    }

    // ------------------------------------------------------------------ record details (phone, dates, contract)

    public async Task<RecordDetailsForm?> DetailsFormAsync(int staffId, CancellationToken ct = default)
    {
        var s = await db.StaffMembers.AsNoTracking().FirstOrDefaultAsync(x => x.Id == staffId, ct);
        if (s is null) return null;
        return new RecordDetailsForm
        {
            StaffId = s.Id, StaffName = s.FullName, CurrentStart = s.ContractStartDate,
            Input = new RecordDetailsInput
            {
                Phone = s.ContactNumber, SecondaryPhone = s.SecondaryContactNumber, DateOfBirth = s.DateOfBirth, StartDate = s.ContractStartDate, Contract = s.ContractStatus,
            },
        };
    }

    public async Task<ServiceResult> SaveDetailsAsync(int staffId, RecordDetailsInput x, CancellationToken ct = default)
    {
        var s = await db.StaffMembers.FirstOrDefaultAsync(r => r.Id == staffId, ct);
        if (s is null) return ServiceResult.Fail("", "This staff member no longer exists.");
        var result = ServiceResult.Ok();
        var phone = TextNormalizer.CleanPhone(x.Phone);
        if (phone.Length > StaffMember.ContactMaxLength) result.AddError(nameof(x.Phone), $"Use {StaffMember.ContactMaxLength} characters or fewer.");
        else if (!TextNormalizer.IsValidPhone(phone)) result.AddError(nameof(x.Phone), "Enter a valid phone number: digits, spaces or dashes, optional + at the start (6–15 digits).");
        else if (phone.Length > 0 && StaffSourceImporter.PhoneKey(phone) != StaffSourceImporter.PhoneKey(s.ContactNumber))
        {
            var key = StaffSourceImporter.PhoneKey(phone);
            var others = await db.StaffMembers.AsNoTracking().Where(o => o.Id != staffId && o.ArchivedAt == null && (o.ContactNumber != null || o.SecondaryContactNumber != null))
                .Select(o => new { o.Id, o.FullName, o.ContactNumber, o.SecondaryContactNumber }).ToListAsync(ct);
            var owner = others.FirstOrDefault(o => StaffSourceImporter.PhoneKey(o.ContactNumber) == key || StaffSourceImporter.PhoneKey(o.SecondaryContactNumber) == key);
            if (owner is not null) result.AddError(nameof(x.Phone), $"This number belongs to #{owner.Id} {owner.FullName}.");
        }
        if (StaffRecordsService.CheckSecondaryPhone(x.SecondaryPhone, phone, out var second) is { } secondError) result.AddError(nameof(x.SecondaryPhone), secondError);
        var today = SchoolWeek.Today;
        if (x.DateOfBirth is { } dob && (dob > today.AddYears(-14) || dob < today.AddYears(-90)))
            result.AddError(nameof(x.DateOfBirth), "Enter a date of birth between 14 and 90 years ago.");
        if (x.StartDate is { } start)
        {
            if (s.ContractEndDate is { } end && end < start) result.AddError(nameof(x.StartDate), "The contract end date is earlier than this date. Change the contract first.");
            if (s.ProbationStartDate is { } ps && ps < start) result.AddError(nameof(x.StartDate), "The probation period starts before this date. Change the employment details first.");
        }
        Check(result, nameof(x.Contract), x.Contract, StaffMember.ContractStatusMaxLength);
        Check(result, nameof(x.Reason), x.Reason, StaffChangeLog.ReasonMaxLength);
        if (!result.Succeeded) return result;

        s.ContactNumber = phone.Length == 0 ? null : phone;
        s.NormalizedContact = TextNormalizer.PhoneKey(phone);
        s.SecondaryContactNumber = second.Length == 0 ? null : second;
        s.DateOfBirth = x.DateOfBirth;
        s.ContractStartDate = x.StartDate;
        s.ContractStatus = Clean(x.Contract);
        using (StaffChangeScope.Begin(null, $"{PageSource} · Record details", x.Reason))
            await db.SaveChangesAsync(ct);
        return ServiceResult.Ok(s.Id);
    }

    // ------------------------------------------------------------------ history

    public async Task<IReadOnlyList<RecordHistoryRow>> HistoryAsync(int staffId, string? field, CancellationToken ct = default)
    {
        var query = db.StaffChangeLogs.AsNoTracking().Where(c => c.StaffMemberId == staffId);
        if (field is "Qualification") query = query.Where(c => c.Field == "Qualification" || c.Field.StartsWith("Qualification."));
        else if (field is "Notes") query = query.Where(c => c.Field == "Notes" || c.Field == "NoteTranslation");
        else if (field is not null) query = query.Where(c => c.Field == field);
        var rows = await query.OrderByDescending(c => c.ChangedAt).ThenByDescending(c => c.Id).Take(300).ToListAsync(ct);
        return rows.Select(r => new RecordHistoryRow(r.Id, r.Field, SchoolDbContext.TrackedStaffFields.GetValueOrDefault(r.Field, r.Field),
            Show(r.Field, r.OldValue), Show(r.Field, r.NewValue), r.ChangedAt, r.ChangedBy, r.Source, r.Reason)).ToList();
    }

    private static string? Show(string field, string? v) => v is null ? null : field switch
    {
        nameof(StaffMember.DateOfBirth) or nameof(StaffMember.ContractStartDate) or nameof(StaffMember.ContractEndDate)
            => DateOnly.TryParseExact(v, "yyyy-MM-dd", C, DateTimeStyles.None, out var d) ? d.ToString("d MMM yyyy", C) : v,
        SchoolDbContext.QualificationField.Status => Enum.TryParse<QualificationStatus>(v, out var st) ? StaffRecordsReconciler.StatusLabel(st) : v,
        _ => v,
    };

    // ------------------------------------------------------------------ helpers

    /// <summary>A readable source reference (for the audit sections only; never shown as a qualification).</summary>
    public static string SourceReference(StaffSourceValue v) =>
        $"{StaffRecordsService.SourceDescription(v.Workbook, v.Worksheet)} · row {v.RowNumber} · column {v.Column}{(v.Header is { } h && !string.IsNullOrWhiteSpace(h) ? $" ({h.Trim()})" : " (no header)")}";

    private static string ReadableSource(string source) => source
        .Replace(StaffSourceImporter.StaffListFile + " · Sheet1", "Staff list · current employees", StringComparison.Ordinal)
        .Replace(StaffSourceImporter.HiringReportFile + " · Sheet1", "Hiring report · new employees", StringComparison.Ordinal);

    private static void Check(ServiceResult r, string field, string? value, int max)
    {
        if (value is not null && value.Trim().Length > max) r.AddError(field, $"Use {max} characters or fewer.");
    }

    private static string? Clean(string? value) => TextNormalizer.CleanText(value) is { Length: > 0 } v ? v : null;
    private static string? Cut(string? value, int max) => value is { Length: > 0 } v && v.Length > max ? v[..max] : value;
}
