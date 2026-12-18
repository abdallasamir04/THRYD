using Microsoft.EntityFrameworkCore;
using SchoolManagement.Web.Common;
using SchoolManagement.Web.Data;
using SchoolManagement.Web.Entities;

namespace SchoolManagement.Web.Services.StudentAffairs;

/// <summary>How much an item of a student's file counts. Stored in Settings by name.</summary>
public enum CompletenessLevel
{
    Mandatory = 1,
    Recommended = 2,
    Optional = 3,
    NotApplicable = 4,
}

/// <summary>
/// One configurable item of a student's file. <see cref="Default"/> is the level used until the school changes it in
/// Settings; the six original record gaps default to Mandatory (the behaviour before levels existed).
/// </summary>
public sealed record CompletenessRule(string Key, string Label, string Area, CompletenessLevel Default, string Explanation);

/// <summary>
/// The state shown for one item or document. Missing values are named for why they are missing; nothing is filled in.
/// </summary>
public enum ItemState
{
    Recorded,
    Verified,
    AwaitingVerification,
    Rejected,
    Expired,
    NotApplicable,
    Pending,
    NotProvided,
    MissingDocument,
    NotRecorded,
}

/// <summary>One item of one student's file, with its level, whether it is satisfied, and where to fix it.</summary>
public sealed record CompletenessItem(string Key, string Label, string Area, CompletenessLevel Level, ItemState State, bool Satisfied, string Explanation, string? FixHref)
{
    /// <summary>Counted in its level's figure (not-applicable items are not counted at all).</summary>
    public bool Counts => Level != CompletenessLevel.NotApplicable && State != ItemState.NotApplicable;
}

/// <summary>A student's completeness: figures per level, never one blended score (a missing mandatory item is not offset by optional ones).</summary>
public sealed record CompletenessResult(IReadOnlyList<CompletenessItem> Items)
{
    private IEnumerable<CompletenessItem> Of(CompletenessLevel level) => Items.Where(i => i.Counts && i.Level == level);
    public int MandatoryTotal => Of(CompletenessLevel.Mandatory).Count();
    public int MandatoryDone => Of(CompletenessLevel.Mandatory).Count(i => i.Satisfied);
    public int RecommendedTotal => Of(CompletenessLevel.Recommended).Count();
    public int RecommendedDone => Of(CompletenessLevel.Recommended).Count(i => i.Satisfied);
    public int OptionalTotal => Of(CompletenessLevel.Optional).Count();
    public int OptionalDone => Of(CompletenessLevel.Optional).Count(i => i.Satisfied);
    public bool MandatoryComplete => MandatoryDone == MandatoryTotal;

    /// <summary>Mandatory items satisfied ÷ mandatory items that apply × 100, one decimal; null when no item is mandatory.</summary>
    public decimal? MandatoryPercent => SaCalc.Percent(MandatoryDone, MandatoryTotal);
    public decimal? RecommendedPercent => SaCalc.Percent(RecommendedDone, RecommendedTotal);
    public IEnumerable<CompletenessItem> Missing(CompletenessLevel level) => Of(level).Where(i => !i.Satisfied);
}

public static class StudentCompleteness
{
    public const string SettingPrefix = "StudentAffairs.Completeness.";
    public const string DocumentArea = "Documents";

    public static readonly IReadOnlyList<CompletenessRule> Rules =
    [
        new("arabic-name", "Arabic name", "Registration", CompletenessLevel.Mandatory, "The name in Arabic as on the birth certificate."),
        new("identity", "National ID or passport", "Registration", CompletenessLevel.Mandatory, "One item: either number satisfies it."),
        new("nationality", "Nationality", "Registration", CompletenessLevel.Mandatory, "As recorded in the registration details."),
        new("gender", "Gender", "Registration", CompletenessLevel.Mandatory, "As recorded in the registration details."),
        new("birth-date", "Date of birth", "Registration", CompletenessLevel.Mandatory, "From the student record."),
        new("place-of-birth", "Place of birth", "Registration", CompletenessLevel.Optional, "As recorded in the registration details."),
        new("previous-school", "Previous school", "Registration", CompletenessLevel.Optional, "For students who joined from another school."),
        new("admission-date", "Admission date", "Registration", CompletenessLevel.Optional, "The date the student joined the school."),
        new("guardian", "A current guardian", "Guardians", CompletenessLevel.Mandatory, "At least one current guardian link."),
        new("primary-guardian", "Primary contact", "Guardians", CompletenessLevel.Recommended,
            "One current guardian marked as the primary contact. Not counted while the student has no guardian (that gap is counted once, above)."),
        new("educational-guardian", "Educational guardian recorded", "Guardians", CompletenessLevel.Recommended,
            "A current guardian recorded as holding educational guardianship. Not counted while the student has no guardian."),
        new("emergency-contact", "Emergency contact", "Guardians", CompletenessLevel.Recommended,
            "A current guardian marked as an emergency contact. Not counted while the student has no guardian."),
    ];

    public static string SettingKey(string key) => SettingPrefix + key;

    /// <summary>The configured level of every rule (the default where the school has not set one).</summary>
    public static async Task<Dictionary<string, CompletenessLevel>> LevelsAsync(SchoolDbContext db, CancellationToken ct)
    {
        var stored = await db.Settings.AsNoTracking().Where(s => s.Key.StartsWith(SettingPrefix)).ToDictionaryAsync(s => s.Key, s => s.Value, ct);
        return Rules.ToDictionary(r => r.Key, r => stored.GetValueOrDefault(SettingKey(r.Key)) is { } v && Enum.TryParse<CompletenessLevel>(v, out var l) && Enum.IsDefined(l) ? l : r.Default);
    }

    /// <summary>The level of a document type: Mandatory when required, Recommended when recommended, otherwise Optional.</summary>
    public static CompletenessLevel LevelOf(StudentDocumentType t) => t.IsRequired ? CompletenessLevel.Mandatory : t.IsRecommended ? CompletenessLevel.Recommended : CompletenessLevel.Optional;

    /// <summary>
    /// The state of one document type for one student, from its latest document (removed ones ignored) and the follow-up.
    /// Waived = Not applicable; a copy past its expiry = Expired; no document = Pending (requested), Not provided, or for a
    /// counted type Missing document (Not recorded when optional).
    /// </summary>
    public static ItemState DocumentState(StudentDocumentStatus? status, DateOnly? expiry, DocumentMissingState? followUp, CompletenessLevel level, DateOnly today) => status switch
    {
        StudentDocumentStatus.Waived => ItemState.NotApplicable,
        StudentDocumentStatus.Verified or StudentDocumentStatus.Submitted when expiry is { } e && e < today => ItemState.Expired,
        StudentDocumentStatus.Verified => ItemState.Verified,
        StudentDocumentStatus.Submitted => ItemState.AwaitingVerification,
        StudentDocumentStatus.Rejected => ItemState.Rejected,
        _ => followUp switch
        {
            DocumentMissingState.Pending => ItemState.Pending,
            DocumentMissingState.NotProvided => ItemState.NotProvided,
            _ => level is CompletenessLevel.Mandatory or CompletenessLevel.Recommended ? ItemState.MissingDocument : ItemState.NotRecorded,
        },
    };

    /// <summary>
    /// Whether a document type applies to a student, from what the file records (never assumed): transfer documents once a
    /// previous school is recorded; the educational guardianship order once a current educational guardian is not the father;
    /// case-by-case documents (equivalency, inclusion decision) only once the school has started one for the student.
    /// </summary>
    public static (bool Applies, string? Why) Applicability(DocumentApplicability rule, bool hasPreviousSchool, bool hasNonFatherEducationalGuardian, bool started) => rule switch
    {
        DocumentApplicability.TransferIn => hasPreviousSchool ? (true, null) : (false, "Applies to students who joined from another school (no previous school is recorded)."),
        DocumentApplicability.NonFatherEducationalGuardian => hasNonFatherEducationalGuardian ? (true, null)
            : (false, "Applies when the educational guardian is not the father (no such guardian is recorded)."),
        DocumentApplicability.CaseByCase => started ? (true, null) : (false, "Asked for case by case (not started for this student)."),
        _ => (true, null),
    };

    public static string ApplicabilityLabel(DocumentApplicability a) => a switch
    {
        DocumentApplicability.TransferIn => "Students joining from another school",
        DocumentApplicability.NonFatherEducationalGuardian => "When the educational guardian is not the father",
        DocumentApplicability.CaseByCase => "Case by case",
        _ => "Every student",
    };

    /// <summary>A document counts as on file while it awaits verification or is verified, and has not expired.</summary>
    public static bool DocumentSatisfied(ItemState state) => state is ItemState.Verified or ItemState.AwaitingVerification;

    private sealed record Facts(string? ArabicName, bool Identity, string? Nationality, Gender? Gender, DateOnly? Birth, string? PlaceOfBirth, string? PreviousSchool,
        DateOnly? AdmissionDate, int Guardians, bool Primary, bool Educational, bool Emergency);

    /// <summary>Completeness of many students at once (lists, dashboard, reports). One query per table, not per student.</summary>
    public static async Task<Dictionary<int, CompletenessResult>> ComputeAsync(SchoolDbContext db, IReadOnlyCollection<int> studentIds, CancellationToken ct)
    {
        var ids = studentIds.Distinct().ToList();
        var result = new Dictionary<int, CompletenessResult>();
        if (ids.Count == 0) return result;
        var today = SchoolTime.Current.Today;
        var levels = await LevelsAsync(db, ct);
        var regs = await db.StudentRegistrations.AsNoTracking().Where(r => ids.Contains(r.StudentId))
            .Select(r => new { r.StudentId, r.FullNameAr, Identity = r.NationalId != null || r.PassportNumber != null, r.Nationality, r.Gender, r.PlaceOfBirth, r.PreviousSchool, r.AdmissionDate })
            .ToDictionaryAsync(r => r.StudentId, ct);
        var births = await db.Students.AsNoTracking().Where(s => ids.Contains(s.Id)).Select(s => new { s.Id, s.BirthDate }).ToDictionaryAsync(s => s.Id, s => s.BirthDate, ct);
        var links = (await db.StudentGuardians.AsNoTracking().Where(l => l.EndedAt == null && ids.Contains(l.StudentId))
            .Select(l => new { l.StudentId, l.IsPrimary, l.HasEducationalGuardianship, l.IsEmergencyContact, l.Relationship }).ToListAsync(ct))
            .GroupBy(l => l.StudentId).ToDictionary(g => g.Key, g => (Count: g.Count(), Primary: g.Any(l => l.IsPrimary), Educational: g.Any(l => l.HasEducationalGuardianship),
                Emergency: g.Any(l => l.IsEmergencyContact), NonFatherEducational: g.Any(l => l.HasEducationalGuardianship && l.Relationship != GuardianRelationship.Father)));
        var types = await db.StudentDocumentTypes.AsNoTracking().Where(t => t.IsActive).OrderBy(t => t.SortOrder).ThenBy(t => t.Name).ToListAsync(ct);
        var docs = (await db.StudentDocuments.AsNoTracking().Where(d => d.StudentId != null && ids.Contains(d.StudentId.Value) && d.RemovedAt == null)
            .Select(d => new { StudentId = d.StudentId!.Value, d.Id, d.TypeId, d.Status, d.ExpiryDate }).ToListAsync(ct))
            .GroupBy(d => (d.StudentId, d.TypeId)).ToDictionary(g => g.Key, g => g.OrderByDescending(d => d.Id).First());
        var followUps = await db.StudentDocumentFollowUps.AsNoTracking().Where(f => ids.Contains(f.StudentId) && f.FollowUpStatus != DocumentFollowUpStatus.Closed)
            .Select(f => new { f.StudentId, f.TypeId, f.State }).ToDictionaryAsync(f => (f.StudentId, f.TypeId), f => f.State, ct);

        foreach (var id in ids)
        {
            regs.TryGetValue(id, out var r);
            links.TryGetValue(id, out var l);
            var f = new Facts(r?.FullNameAr, r?.Identity ?? false, r?.Nationality, r?.Gender, births.GetValueOrDefault(id), r?.PlaceOfBirth, r?.PreviousSchool, r?.AdmissionDate,
                l.Count, l.Primary, l.Educational, l.Emergency);
            var items = new List<CompletenessItem>(Rules.Count + types.Count);
            foreach (var rule in Rules)
            {
                var (has, applies) = rule.Key switch
                {
                    "arabic-name" => (f.ArabicName is not null, true),
                    "identity" => (f.Identity, true),
                    "nationality" => (f.Nationality is not null, true),
                    "gender" => (f.Gender is not null, true),
                    "birth-date" => (f.Birth is not null, true),
                    "place-of-birth" => (f.PlaceOfBirth is not null, true),
                    "previous-school" => (f.PreviousSchool is not null, true),
                    "admission-date" => (f.AdmissionDate is not null, true),
                    "guardian" => (f.Guardians > 0, true),
                    // Guardian details apply only once there is a guardian: one missing guardian is one gap, not four.
                    "primary-guardian" => (f.Primary, f.Guardians > 0),
                    "educational-guardian" => (f.Educational, f.Guardians > 0),
                    "emergency-contact" => (f.Emergency, f.Guardians > 0),
                    _ => (false, false),
                };
                var level = levels[rule.Key];
                var state = !applies || level == CompletenessLevel.NotApplicable ? ItemState.NotApplicable : has ? ItemState.Recorded : ItemState.NotRecorded;
                var fix = rule.Area == "Guardians" ? $"/student-affairs/guardians/link/{id}" : rule.Key == "birth-date" ? $"/students/profile/{id}/personal" : $"/student-affairs/records/{id}/edit";
                if (rule.Key is "primary-guardian" or "educational-guardian" or "emergency-contact") fix = $"/student-affairs/records/{id}#guardians";
                items.Add(new CompletenessItem(rule.Key, rule.Label, rule.Area, level, state, has, rule.Explanation, fix));
            }
            foreach (var t in types)
            {
                var level = LevelOf(t);
                docs.TryGetValue((id, t.Id), out var d);
                var hasFollowUp = followUps.TryGetValue((id, t.Id), out var fs);
                var (applies, why) = Applicability(t.Applicability, f.PreviousSchool is not null, l.NonFatherEducational, d is not null || hasFollowUp);
                var state = applies ? DocumentState(d?.Status, d?.ExpiryDate, hasFollowUp ? fs : null, level, today) : ItemState.NotApplicable;
                var fix = state is ItemState.AwaitingVerification ? $"/student-affairs/documents/student/{id}" : $"/student-affairs/documents/upload?studentId={id}&typeId={t.Id}";
                items.Add(new CompletenessItem($"doc-{t.Id}", t.Name, DocumentArea, level, state, DocumentSatisfied(state), why ?? t.Description ?? "Document", fix));
            }
            result[id] = new CompletenessResult(items);
        }
        return result;
    }

    public static string Label(CompletenessLevel l) => l switch
    {
        CompletenessLevel.Mandatory => "Mandatory",
        CompletenessLevel.Recommended => "Recommended",
        CompletenessLevel.Optional => "Optional",
        _ => "Not applicable",
    };

    public static string Label(ItemState s) => s switch
    {
        ItemState.Recorded => "Recorded",
        ItemState.Verified => "Verified",
        ItemState.AwaitingVerification => "Awaiting verification",
        ItemState.Rejected => "Rejected",
        ItemState.Expired => "Expired",
        ItemState.NotApplicable => "Not applicable",
        ItemState.Pending => "Pending",
        ItemState.NotProvided => "Not provided",
        ItemState.MissingDocument => "Missing document",
        _ => SaLabels.NotRecorded,
    };

    public static string Tone(ItemState s) => s switch
    {
        ItemState.Recorded or ItemState.Verified => "success",
        ItemState.AwaitingVerification or ItemState.Pending => "primary",
        ItemState.Rejected or ItemState.Expired or ItemState.MissingDocument => "error",
        ItemState.NotProvided => "warning",
        _ => "neutral",
    };
}
