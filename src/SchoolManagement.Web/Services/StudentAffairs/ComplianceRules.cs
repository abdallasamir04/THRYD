using System.Globalization;
using Microsoft.EntityFrameworkCore;
using SchoolManagement.Web.Data;
using SchoolManagement.Web.Entities;

namespace SchoolManagement.Web.Services.StudentAffairs;

// Student Affairs P1 rules (STUDENT_AFFAIRS_RESEARCH.md §3.1, §5, §10). Pure functions where possible, so each rule has unit
// tests. No legal threshold is built in: age ranges are configured per grade, and the finance policy below only says what
// Student Affairs must never block; what it may block is configurable and marked for legal review.

// ============================================================================ admission age (§3.1)

public enum AgeOutcome
{
    /// <summary>No active rule for the grade: the age is shown for information and nothing is blocked.</summary>
    NotConfigured = 0,
    Eligible = 1,
    BelowMinimum = 2,
    AboveMaximum = 3,

    /// <summary>A rule exists but the age cannot be checked (no date of birth, no reference date): a person must decide.</summary>
    NeedsReview = 4,
}

/// <summary>A grade's configured range, in completed months (inclusive).</summary>
public sealed record AgeRange(int? MinMonths, int? MaxMonths, string? Source = null);

/// <summary>The result of the age check of one applicant, with the reason in words.</summary>
public sealed record AgeCheck(AgeOutcome Outcome, int? AgeMonths, DateOnly? Reference, AgeRange? Rule, string Explanation)
{
    /// <summary>Approving, offering or enrolling needs an authorised override with a reason.</summary>
    public bool NeedsOverride => Outcome is AgeOutcome.BelowMinimum or AgeOutcome.AboveMaximum or AgeOutcome.NeedsReview;

    public (int Years, int Months)? Age => AgeMonths is { } m ? (m / 12, m % 12) : null;

    public string Label => Outcome switch
    {
        AgeOutcome.Eligible => "Within the age range",
        AgeOutcome.BelowMinimum => "Below the minimum age",
        AgeOutcome.AboveMaximum => "Above the maximum age",
        AgeOutcome.NeedsReview => "Needs review",
        _ => "No age rule configured",
    };

    public string Tone => Outcome switch
    {
        AgeOutcome.Eligible => "success",
        AgeOutcome.BelowMinimum or AgeOutcome.AboveMaximum => "error",
        AgeOutcome.NeedsReview => "warning",
        _ => "neutral",
    };
}

public static class AdmissionAge
{
    /// <summary>1 October, the reference date of the ministry's admission rules (law 139/1981 art. 23; yearly admission rules).</summary>
    public const string DefaultMonthDay = "10-01";

    /// <summary>The configured "MM-dd", or 1 October when Settings hold no valid value.</summary>
    public static string MonthDay(string? configured) =>
        SaCalc.ReferenceDate(configured, 2000) is null ? DefaultMonthDay : configured!.Trim();

    /// <summary>
    /// The first day of an academic year: its earliest quarter start, or, when quarter dates are not recorded, 1 September of
    /// the first four-digit year in its name ("2026-2027" → 1 Sep 2026). Null when neither is known.
    /// </summary>
    public static DateOnly? YearStart(DateOnly? earliestQuarterStart, string? yearName)
    {
        if (earliestQuarterStart is { } q) return q;
        var digits = new string((yearName ?? "").TakeWhile(c => !char.IsDigit(c)).ToArray());
        var rest = (yearName ?? "")[digits.Length..];
        var year = new string(rest.TakeWhile(char.IsDigit).ToArray());
        return year.Length == 4 && int.TryParse(year, NumberStyles.None, CultureInfo.InvariantCulture, out var y) && y is > 1900 and < 3000 ? new DateOnly(y, 9, 1) : null;
    }

    /// <summary>Age in completed months on the reference date; null when the reference date is before the birth date.</summary>
    public static int? AgeInMonths(DateOnly birth, DateOnly reference) => SaCalc.AgeOn(birth, reference) is { } a ? a.Years * 12 + a.Months : null;

    public static string Months(int months)
    {
        var (y, m) = (months / 12, months % 12);
        var years = y == 1 ? "1 year" : $"{y} years";
        return m == 0 ? years : $"{years} {m} month{(m == 1 ? "" : "s")}";
    }

    public static string Range(AgeRange r) => (r.MinMonths, r.MaxMonths) switch
    {
        ({ } min, { } max) => $"{Months(min)} to {Months(max)}",
        ({ } min, null) => $"at least {Months(min)}",
        (null, { } max) => $"at most {Months(max)}",
        _ => "no limit",
    };

    /// <summary>Checks one applicant. <paramref name="referenceProblem"/> says why there is no reference date, when there is none.</summary>
    public static AgeCheck Check(DateOnly? birth, DateOnly? reference, string? referenceProblem, AgeRange? rule, string gradeLabel)
    {
        int? age = birth is { } b && reference is { } r ? AgeInMonths(b, r) : null;
        var on = reference is { } rd ? rd.ToString("d MMM yyyy", CultureInfo.InvariantCulture) : "the reference date";
        if (rule is null)
            return new AgeCheck(AgeOutcome.NotConfigured, age, reference, null,
                $"No age rule is configured for {gradeLabel} in Settings, so the age is shown for information only.");
        if (reference is null)
            return new AgeCheck(AgeOutcome.NeedsReview, null, null, rule, referenceProblem ?? "The reference date of the admission year is not known.");
        if (birth is null)
            return new AgeCheck(AgeOutcome.NeedsReview, null, reference, rule,
                $"The date of birth is not recorded, so the age cannot be checked against the {gradeLabel} rule ({Range(rule)} on {on}).");
        if (age is null)
            return new AgeCheck(AgeOutcome.NeedsReview, null, reference, rule, $"The date of birth is after {on}: check the date of birth.");
        if (rule.MinMonths is { } min && age < min)
            return new AgeCheck(AgeOutcome.BelowMinimum, age, reference, rule,
                $"{Months(age.Value)} on {on} is below the {gradeLabel} minimum of {Months(min)}.");
        if (rule.MaxMonths is { } max && age > max)
            return new AgeCheck(AgeOutcome.AboveMaximum, age, reference, rule,
                $"{Months(age.Value)} on {on} is above the {gradeLabel} maximum of {Months(max)}.");
        return new AgeCheck(AgeOutcome.Eligible, age, reference, rule, $"{Months(age.Value)} on {on} is within the {gradeLabel} range ({Range(rule)}).");
    }
}

// ============================================================================ educational guardianship (§5)

/// <summary>
/// Whether a person may take an educational decision (withdrawal, transfer) for a student. Numbers are stored on the
/// withdrawal as a snapshot. Custody, primary contact, living with the child and pickup rights never establish it.
/// </summary>
public enum EducationalAuthorityState : byte
{
    /// <summary>Recorded as educational guardian, backed by reviewed legal evidence that is in force.</summary>
    Verified = 1,

    /// <summary>Recorded as educational guardian on a school decision an authorised person recorded with a note.</summary>
    SchoolDecision = 2,

    /// <summary>Linked to the student but not recorded as holding educational guardianship.</summary>
    NotHolder = 3,

    /// <summary>Recorded as educational guardian, but what supports it was never recorded (links made before the check existed).</summary>
    BasisNotRecorded = 4,

    /// <summary>The evidence is recorded but not reviewed, or not yet in effect.</summary>
    EvidencePending = 5,

    EvidenceExpired = 6,

    /// <summary>The evidence was rejected or withdrawn.</summary>
    EvidenceInvalid = 7,

    /// <summary>The guardianship's review date has passed.</summary>
    ReviewOverdue = 8,

    /// <summary>The request names no guardian of the student.</summary>
    NoGuardianNamed = 9,

    /// <summary>The person is not (or no longer) linked to the student.</summary>
    NotLinked = 10,
}

/// <summary>The facts of one current guardian link that decide educational authority.</summary>
public sealed record AuthorityLink(string GuardianName, bool HasEducationalGuardianship, EducationalGuardianshipBasis? Basis, DateOnly? ReviewOn);

/// <summary>The facts of the evidence a link points to.</summary>
public sealed record AuthorityEvidence(LegalEvidenceStatus Status, DateOnly? EffectiveFrom, DateOnly? ExpiresOn);

public static class EducationalAuthority
{
    public static bool Authorizes(EducationalAuthorityState s) => s is EducationalAuthorityState.Verified or EducationalAuthorityState.SchoolDecision;

    public static string Label(EducationalAuthorityState s) => s switch
    {
        EducationalAuthorityState.Verified => "Educational guardian (reviewed evidence)",
        EducationalAuthorityState.SchoolDecision => "Educational guardian (school decision)",
        EducationalAuthorityState.NotHolder => "Not the educational guardian",
        EducationalAuthorityState.BasisNotRecorded => "Educational guardianship not supported",
        EducationalAuthorityState.EvidencePending => "Evidence not reviewed",
        EducationalAuthorityState.EvidenceExpired => "Evidence expired",
        EducationalAuthorityState.EvidenceInvalid => "Evidence rejected or withdrawn",
        EducationalAuthorityState.ReviewOverdue => "Guardianship review overdue",
        EducationalAuthorityState.NoGuardianNamed => "No guardian named",
        _ => "Not linked to the student",
    };

    public static string Tone(EducationalAuthorityState s) => Authorizes(s) ? "success" : s is EducationalAuthorityState.EvidencePending ? "warning" : "error";

    /// <summary>The state of one link on <paramref name="today"/>, with the reason in words.</summary>
    public static (EducationalAuthorityState State, string Explanation) Evaluate(AuthorityLink? link, AuthorityEvidence? evidence, DateOnly today)
    {
        if (link is null) return (EducationalAuthorityState.NotLinked, "This person is not a current guardian of the student.");
        var who = link.GuardianName;
        if (!link.HasEducationalGuardianship)
            return (EducationalAuthorityState.NotHolder,
                $"{who} is linked to the student but is not recorded as holding educational guardianship. Custody, being the primary contact, living with the student or pickup rights do not give it.");
        if (link.ReviewOn is { } review && review < today)
            return (EducationalAuthorityState.ReviewOverdue, $"{who}'s educational guardianship was due for review on {review:d MMM yyyy}. Review it before relying on it.");
        switch (link.Basis)
        {
            case EducationalGuardianshipBasis.SchoolDecision:
                return (EducationalAuthorityState.SchoolDecision, $"{who} holds educational guardianship on a recorded school decision.");
            case EducationalGuardianshipBasis.Evidence when evidence is not null:
                if (evidence.Status is LegalEvidenceStatus.Rejected or LegalEvidenceStatus.Withdrawn)
                    return (EducationalAuthorityState.EvidenceInvalid, $"The evidence behind {who}'s educational guardianship was rejected or withdrawn.");
                if (evidence.ExpiresOn is { } exp && exp < today)
                    return (EducationalAuthorityState.EvidenceExpired, $"The evidence behind {who}'s educational guardianship expired on {exp:d MMM yyyy}.");
                if (evidence.Status != LegalEvidenceStatus.Reviewed)
                    return (EducationalAuthorityState.EvidencePending, $"The evidence behind {who}'s educational guardianship has not been reviewed yet.");
                if (evidence.EffectiveFrom is { } from && from > today)
                    return (EducationalAuthorityState.EvidencePending, $"The evidence behind {who}'s educational guardianship takes effect on {from:d MMM yyyy}.");
                return (EducationalAuthorityState.Verified, $"{who} holds educational guardianship, backed by reviewed evidence.");
            default:
                return (EducationalAuthorityState.BasisNotRecorded,
                    $"{who} is marked as educational guardian, but no evidence or school decision supports it. Record the basis on the guardian link.");
        }
    }

    /// <summary>The authority of <paramref name="guardianId"/> for <paramref name="studentId"/> today, from the database.</summary>
    public static async Task<(EducationalAuthorityState State, string Explanation)> CheckAsync(SchoolDbContext db, int studentId, int? guardianId, DateOnly today, CancellationToken ct)
    {
        if (guardianId is not { } gid) return (EducationalAuthorityState.NoGuardianNamed, "The request does not name one of the student's guardians.");
        var link = await db.StudentGuardians.AsNoTracking().Where(l => l.StudentId == studentId && l.GuardianId == gid && l.EndedAt == null)
            .Select(l => new
            {
                l.Guardian.FullName, l.HasEducationalGuardianship, l.EducationalGuardianshipBasis, l.EducationalGuardianshipReviewOn,
                Evidence = l.EducationalGuardianshipEvidence == null ? null : new { l.EducationalGuardianshipEvidence.Status, l.EducationalGuardianshipEvidence.EffectiveFrom, l.EducationalGuardianshipEvidence.ExpiresOn },
            }).FirstOrDefaultAsync(ct);
        return Evaluate(link is null ? null : new AuthorityLink(link.FullName, link.HasEducationalGuardianship, link.EducationalGuardianshipBasis, link.EducationalGuardianshipReviewOn),
            link?.Evidence is { } e ? new AuthorityEvidence(e.Status, e.EffectiveFrom, e.ExpiresOn) : null, today);
    }
}

// ============================================================================ finance boundary (§10)

/// <summary>Student Affairs actions that a school might be tempted to tie to unpaid fees.</summary>
public enum FinanceSensitiveAction
{
    ExamParticipation,
    AttendanceRecording,
    EnrollmentCertificate,
    ApplicationOrInterviewFee,
    FileWithdrawalFee,
    WithdrawalClearance,
    TransferFileRelease,
}

public enum FinanceRule
{
    /// <summary>Unpaid fees must never block it.</summary>
    NeverBlocked,

    /// <summary>A charge that must not exist in THRYD.</summary>
    Prohibited,

    /// <summary>Clearance by its nature attests that nothing is owed: a Finance sign-off may hold it (configurable per department).</summary>
    ClearanceMayRequireFinance,

    /// <summary>Not encoded either way: the school's legal adviser decides.</summary>
    NeedsLegalReview,
}

/// <summary>
/// What unpaid fees may and may not affect in Student Affairs (decree 420/2014 art. 13/e and 32/4/c, research §10). Finance
/// owns fees, balances and payments: Student Affairs only reads a status (<see cref="IStudentFinanceStatusSource"/>, which
/// has no way to write) and never consults it for any action marked <see cref="FinanceRule.NeverBlocked"/>.
/// </summary>
public static class FinancialEligibility
{
    public static FinanceRule RuleFor(FinanceSensitiveAction action) => action switch
    {
        FinanceSensitiveAction.ExamParticipation or FinanceSensitiveAction.AttendanceRecording or FinanceSensitiveAction.EnrollmentCertificate => FinanceRule.NeverBlocked,
        FinanceSensitiveAction.ApplicationOrInterviewFee or FinanceSensitiveAction.FileWithdrawalFee => FinanceRule.Prohibited,
        FinanceSensitiveAction.WithdrawalClearance => FinanceRule.ClearanceMayRequireFinance,
        _ => FinanceRule.NeedsLegalReview,
    };

    public static bool MayBeBlockedByFees(FinanceSensitiveAction action) => RuleFor(action) == FinanceRule.ClearanceMayRequireFinance;

    public static string Explain(FinanceSensitiveAction action) => action switch
    {
        FinanceSensitiveAction.ExamParticipation => "A student may not be kept out of an examination for unpaid fees (decree 420/2014 art. 32).",
        FinanceSensitiveAction.AttendanceRecording => "Attendance is recorded for every student whatever their fees: it is never tied to payment.",
        FinanceSensitiveAction.EnrollmentCertificate => "An enrolment certificate states a fact (the student is enrolled) and is never held back for fees.",
        FinanceSensitiveAction.ApplicationOrInterviewFee => "Interview or application fees outside the approved fees are not allowed (art. 13/e); THRYD has none.",
        FinanceSensitiveAction.FileWithdrawalFee => "A fee for withdrawing the student's file is not allowed (art. 13/e); THRYD has none.",
        FinanceSensitiveAction.WithdrawalClearance => "Clearance attests that nothing is owed, so a Finance sign-off may hold it when Settings make that department blocking; an approver can still override it with a reason.",
        _ => "Whether the student's file may be held at transfer for unpaid fees is not settled (the ministry asks for a clearance but forbids blocking education): the school's legal adviser decides. THRYD does not hold the file.",
    };
}
