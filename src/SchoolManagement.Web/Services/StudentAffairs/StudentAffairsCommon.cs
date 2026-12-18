using Microsoft.EntityFrameworkCore;
using SchoolManagement.Web.Common;
using SchoolManagement.Web.Data;
using SchoolManagement.Web.Entities;
using SchoolManagement.Web.Services.Erp;

namespace SchoolManagement.Web.Services.StudentAffairs;

/// <summary>Plain-English labels and badge tones for Student Affairs values.</summary>
public static class SaLabels
{
    public const string NotRecorded = "Not recorded";

    public static string Or(string? value) => string.IsNullOrWhiteSpace(value) ? NotRecorded : value;

    public static string Gender(Gender? g) => g switch { Entities.Gender.Male => "Male", Entities.Gender.Female => "Female", _ => NotRecorded };

    public static string Relationship(GuardianRelationship r, string? other = null) => r switch
    {
        GuardianRelationship.Father => "Father",
        GuardianRelationship.Mother => "Mother",
        GuardianRelationship.LegalGuardian => "Legal guardian",
        GuardianRelationship.Grandparent => "Grandparent",
        GuardianRelationship.Sibling => "Sibling",
        GuardianRelationship.UncleAunt => "Uncle / aunt",
        _ => string.IsNullOrWhiteSpace(other) ? "Other" : other!,
    };

    public static string Admission(AdmissionStatus s) => s switch
    {
        AdmissionStatus.Inquiry => "Inquiry",
        AdmissionStatus.Applied => "Applied",
        AdmissionStatus.DocumentsPending => "Documents pending",
        AdmissionStatus.UnderReview => "Under review",
        AdmissionStatus.Assessment => "Assessment",
        AdmissionStatus.Approved => "Approved",
        AdmissionStatus.Offered => "Offered",
        AdmissionStatus.Enrolled => "Enrolled",
        AdmissionStatus.Waitlisted => "Waitlisted",
        AdmissionStatus.Rejected => "Rejected",
        AdmissionStatus.Withdrawn => "Withdrawn",
        AdmissionStatus.Declined => "Offer declined",
        _ => s.ToString(),
    };

    public static string AdmissionTone(AdmissionStatus s) => s switch
    {
        AdmissionStatus.Enrolled => "success",
        AdmissionStatus.Approved or AdmissionStatus.Offered => "primary",
        AdmissionStatus.Rejected or AdmissionStatus.Withdrawn or AdmissionStatus.Declined => "neutral",
        AdmissionStatus.Waitlisted or AdmissionStatus.DocumentsPending => "warning",
        _ => "primary",
    };

    public static string Source(AdmissionSource s) => s switch
    {
        AdmissionSource.WalkIn => "Walk-in",
        AdmissionSource.Phone => "Phone call",
        AdmissionSource.Website => "Website",
        AdmissionSource.Referral => "Referral",
        AdmissionSource.Sibling => "Sibling at the school",
        AdmissionSource.SocialMedia => "Social media",
        _ => "Other",
    };

    public static string Withdrawal(WithdrawalStatus s) => s switch
    {
        WithdrawalStatus.Requested => "Requested",
        WithdrawalStatus.InClearance => "In clearance",
        WithdrawalStatus.Approved => "Approved",
        WithdrawalStatus.Completed => "Completed",
        WithdrawalStatus.Rejected => "Rejected",
        WithdrawalStatus.Cancelled => "Cancelled",
        _ => s.ToString(),
    };

    public static string WithdrawalTone(WithdrawalStatus s) => s switch
    {
        WithdrawalStatus.Completed => "success",
        WithdrawalStatus.Approved => "primary",
        WithdrawalStatus.Rejected or WithdrawalStatus.Cancelled => "neutral",
        _ => "warning",
    };

    public static string WithdrawalType(WithdrawalType t) => t switch
    {
        Entities.WithdrawalType.TransferToSchool => "Transfer to another school",
        Entities.WithdrawalType.Withdrawal => "Withdrawal",
        Entities.WithdrawalType.Relocation => "Relocation",
        _ => "Other",
    };

    public static string Clearance(ClearanceStatus s) => s switch
    {
        ClearanceStatus.Pending => "Pending",
        ClearanceStatus.Cleared => "Cleared",
        ClearanceStatus.Blocked => "Blocked",
        ClearanceStatus.Overridden => "Overridden",
        _ => s.ToString(),
    };

    public static string ClearanceTone(ClearanceStatus s) => s switch
    {
        ClearanceStatus.Cleared => "success",
        ClearanceStatus.Blocked => "error",
        ClearanceStatus.Overridden => "primary",
        _ => "warning",
    };

    public static string Dismissal(DismissalStatus s) => s switch
    {
        DismissalStatus.Requested => "Requested",
        DismissalStatus.Approved => "Approved · not released",
        DismissalStatus.Rejected => "Rejected",
        DismissalStatus.Released => "Released",
        DismissalStatus.Cancelled => "Cancelled",
        _ => s.ToString(),
    };

    public static string DismissalTone(DismissalStatus s) => s switch
    {
        DismissalStatus.Released => "success",
        DismissalStatus.Approved => "primary",
        DismissalStatus.Rejected or DismissalStatus.Cancelled => "neutral",
        _ => "warning",
    };

    public static string DismissalKind(DismissalKind k) => k == Entities.DismissalKind.EarlyDismissal ? "Early dismissal" : "Temporary pickup";

    public static string Channel(RequestChannel c) => c switch
    {
        RequestChannel.Phone => "Phone call",
        RequestChannel.InPerson => "In person",
        RequestChannel.WrittenNote => "Written note",
        RequestChannel.Clinic => "Clinic",
        _ => "Other",
    };

    public static string Document(StudentDocumentStatus? s) => s switch
    {
        StudentDocumentStatus.Submitted => "Submitted",
        StudentDocumentStatus.Verified => "Verified",
        StudentDocumentStatus.Rejected => "Rejected",
        StudentDocumentStatus.Waived => "Waived",
        _ => "Missing",
    };

    public static string DocumentTone(StudentDocumentStatus? s) => s switch
    {
        StudentDocumentStatus.Verified => "success",
        StudentDocumentStatus.Submitted => "primary",
        StudentDocumentStatus.Waived => "neutral",
        StudentDocumentStatus.Rejected => "error",
        _ => "warning",
    };

    /// <summary>Yes / No for a recorded answer; "Not recorded" when nobody has said (never inferred).</summary>
    public static string YesNoNotRecorded(bool? value) => value switch { true => "Yes", false => "No", _ => NotRecorded };

    public static string EvidenceKind(LegalEvidenceKind k) => k switch
    {
        LegalEvidenceKind.Custody => "Custody order",
        LegalEvidenceKind.LegalGuardianship => "Legal guardianship",
        LegalEvidenceKind.EducationalGuardianship => "Educational guardianship decision",
        LegalEvidenceKind.CourtOrder => "Court order",
        _ => "Other legal document",
    };

    public static string Evidence(EvidenceState s) => s switch
    {
        EvidenceState.Uploaded => "Uploaded",
        EvidenceState.PendingReview => "Pending review",
        EvidenceState.Reviewed => "Reviewed",
        EvidenceState.Rejected => "Rejected",
        EvidenceState.Expired => "Expired",
        _ => "Withdrawn",
    };

    public static string EvidenceTone(EvidenceState s) => s switch
    {
        EvidenceState.Reviewed => "success",
        EvidenceState.PendingReview => "primary",
        EvidenceState.Uploaded => "neutral",
        EvidenceState.Withdrawn => "neutral",
        _ => "error",
    };

    public static string Proposal(DuplicateProposalStatus s) => s switch
    {
        DuplicateProposalStatus.Pending => "Waiting for review",
        DuplicateProposalStatus.Rejected => "Different people",
        DuplicateProposalStatus.Merged => "Merged",
        _ => "Out of date",
    };

    public static string ProposalTone(DuplicateProposalStatus s) => s switch
    {
        DuplicateProposalStatus.Pending => "warning",
        DuplicateProposalStatus.Merged => "success",
        _ => "neutral",
    };

    public static string FollowUp(DocumentFollowUpStatus s) => s switch
    {
        DocumentFollowUpStatus.Open => "Open",
        DocumentFollowUpStatus.Contacted => "Family contacted",
        DocumentFollowUpStatus.Promised => "Family promised it",
        _ => "Closed",
    };

    public static string MissingState(DocumentMissingState s) => s == DocumentMissingState.Pending ? "Pending (requested from the family)" : "Not provided";

    /// <summary>Masks an identity number for lists (last 4 digits).</summary>
    public static string Masked(string? value) => string.IsNullOrWhiteSpace(value) ? NotRecorded
        : value.Length <= 4 ? "••••" : new string('•', Math.Min(value.Length - 4, 10)) + value[^4..];
}

/// <summary>Small text helpers shared by the Student Affairs services.</summary>
public static class SaText
{
    public static string? Clean(string? value, int max)
    {
        var clean = TextNormalizer.CleanText(value);
        if (string.IsNullOrEmpty(clean)) return null;
        return clean.Length <= max ? clean : clean[..max];
    }

    /// <summary>Digits only (the matching key for phone numbers); "" when none.</summary>
    public static string Digits(string? phone) => new((phone ?? "").Where(char.IsDigit).ToArray());

    /// <summary>A national ID or passport: letters and digits only, upper case.</summary>
    public static string? IdNumber(string? value, int max)
    {
        var clean = new string((value ?? "").Where(char.IsLetterOrDigit).ToArray()).ToUpperInvariant();
        return clean.Length == 0 ? null : clean.Length <= max ? clean : clean[..max];
    }
}

/// <summary>A student as Student Affairs lists show them.</summary>
public sealed record SaStudentRow(int Id, string FullName, string ClassName, int ClassId, int? ListNumber, StudentStatus Status);

/// <summary>Student look-ups shared by the Student Affairs services (always within the viewer's reach).</summary>
public static class SaStudents
{
    public static IQueryable<SaStudentRow> Rows(IQueryable<Student> students) =>
        students.Select(s => new SaStudentRow(s.Id, s.FullName, s.SchoolClass.Name, s.SchoolClassId, s.ListNumber, s.Status));

    /// <summary>The student when it exists and the permission reaches them; null otherwise (never says which).</summary>
    public static async Task<SaStudentRow?> FindAsync(SchoolDbContext db, IStudentAffairsAccess access, StudentAffairsPermission permission, int studentId, CancellationToken ct)
    {
        await access.EnsureAsync(permission, ct);
        var reach = await access.StudentsAsync(permission, ct);
        var row = await Rows(db.Students.AsNoTracking().Where(s => s.Id == studentId)).FirstOrDefaultAsync(ct);
        return row is not null && reach.CoversClass(row.ClassId) ? row : null;
    }

    /// <summary>Search for the student pickers (name or list number), within the permission's reach; current students first.</summary>
    public static async Task<IReadOnlyList<SaStudentRow>> SearchAsync(SchoolDbContext db, IStudentAffairsAccess access, StudentAffairsPermission permission,
        string? term, bool activeOnly, CancellationToken ct, int take = 25)
    {
        await access.EnsureAsync(permission, ct);
        var reach = await access.StudentsAsync(permission, ct);
        var q = reach.Filter(db.Students.AsNoTracking(), s => s.SchoolClassId);
        if (activeOnly) q = q.Where(s => s.Status == StudentStatus.Active);
        var t = TextNormalizer.CleanText(term);
        if (!string.IsNullOrEmpty(t)) q = q.Where(s => s.FullName.Contains(t) || s.SchoolClass.Name.Contains(t));
        return await Rows(q.OrderBy(s => s.SchoolClass.SortOrder).ThenBy(s => s.SchoolClass.Name).ThenBy(s => s.ListNumber).ThenBy(s => s.FullName)).Take(take).ToListAsync(ct);
    }
}

/// <summary>Display helpers of the Student Affairs pages.</summary>
public static class SaUi
{
    public static string Iso(DateOnly? d) => d is { } x ? x.ToString("yyyy-MM-dd", System.Globalization.CultureInfo.InvariantCulture) : "";
    public static string Day(DateOnly? d) => d is { } x ? x.ToString("d MMM yyyy", System.Globalization.CultureInfo.InvariantCulture) : SaLabels.NotRecorded;
    public static string Time(TimeOnly? t) => t is { } x ? x.ToString("HH:mm", System.Globalization.CultureInfo.InvariantCulture) : "";
    public static string Badge(string tone) => $"badge badge--{tone} badge--dot";
    /// <summary>A detail value: the text, or "Not recorded" in the muted missing-value style (saf-missing) when there is none.</summary>
    public static Microsoft.AspNetCore.Html.IHtmlContent Value(string? text) => text is null || text == SaLabels.NotRecorded
        ? new Microsoft.AspNetCore.Html.HtmlString($"<span class=\"saf-missing\">{SaLabels.NotRecorded}</span>")
        : new Microsoft.AspNetCore.Html.HtmlString(System.Net.WebUtility.HtmlEncode(text));
}
