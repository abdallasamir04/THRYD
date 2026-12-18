using Microsoft.EntityFrameworkCore;
using SchoolManagement.Web.Common;
using SchoolManagement.Web.Data;
using SchoolManagement.Web.Entities;

namespace SchoolManagement.Web.Services.StudentAffairs;

/// <summary>
/// The guardian-consent rules shared by every module that records answers in <c>GuardianConsents</c> (blueprint D2): Student
/// Affairs for purposes 1–5 and Health &amp; Clinic for 6–7. One validation of the answer, one superseding step (the previous
/// answer is kept and marked superseded; one current answer per purpose), one revocation rule and one list of the student's
/// current guardians with their legal and educational-guardianship flags (shown for the reviewer to judge: THRYD decides no
/// eligibility rule). Each module still checks its own permissions and purposes before calling these.
/// </summary>
public static class GuardianConsentRules
{
    /// <summary>
    /// Checks the answer fields and adds errors to <paramref name="result"/> under the form's field names. Returns the cleaned
    /// wording version (null when missing).
    /// </summary>
    public static async Task<string?> ValidateAnswerAsync(SchoolDbContext db, ServiceResult result, int studentId, int? guardianId, ConsentStatus status,
        string? wordingVersion, DateOnly? answeredOn, ConsentMethod? method, CancellationToken ct)
    {
        if (status is not (ConsentStatus.Requested or ConsentStatus.Granted or ConsentStatus.Declined))
            result.AddError("Status", "Choose Pending answer, Granted or Declined. A revocation is recorded on the granted consent.");
        var version = SaText.Clean(wordingVersion, GuardianConsent.WordingVersionMaxLength);
        if (version is null) result.AddError("WordingVersion", "Enter the version of the consent wording the guardian received.");
        var answered = status != ConsentStatus.Requested;
        var today = SchoolTime.Current.Today;
        if (answered && answeredOn is null) result.AddError("AnsweredOn", "Enter the date the guardian answered.");
        if (answeredOn is { } on && (on > today || on < today.AddYears(-20))) result.AddError("AnsweredOn", "Enter a date that is not in the future.");
        if (answered && (method is not { } m || !Enum.IsDefined(m))) result.AddError("Method", "Say how the answer was given.");
        if (guardianId is not { } gid || !await db.StudentGuardians.AnyAsync(l => l.StudentId == studentId && l.GuardianId == gid && l.EndedAt == null, ct))
            result.AddError("GuardianId", "Choose one of the student's current guardians.");
        return version;
    }

    /// <summary>
    /// Inside the caller's transaction: marks the current answer for the purpose superseded, adds <paramref name="consent"/>
    /// and links the two. Returns the previous answer (null when none). The caller adds its activity entries, saves and commits.
    /// </summary>
    public static async Task<GuardianConsent?> SupersedeAndAddAsync(SchoolDbContext db, GuardianConsent consent, CancellationToken ct)
    {
        // The previous answer is kept and marked superseded first (one current answer per purpose is a unique index).
        var previous = await db.GuardianConsents.FirstOrDefaultAsync(c => c.StudentId == consent.StudentId && c.Purpose == consent.Purpose && c.SupersededAt == null, ct);
        if (previous is not null)
        {
            previous.SupersededAt = SchoolTime.Current.UtcNow;
            await db.SaveChangesAsync(ct);
        }
        db.GuardianConsents.Add(consent);
        await db.SaveChangesAsync(ct);
        if (previous is not null) previous.SupersededById = consent.Id;
        return previous;
    }

    /// <summary>Revokes a granted, current consent (changes the entity; the caller saves). Fails with the reason why not.</summary>
    public static ServiceResult Revoke(GuardianConsent c, DateOnly? revokedOn, string? reason, string? by)
    {
        if (c.SupersededAt is not null) return ServiceResult.Fail("", "A newer answer replaced this consent: revoke the current one.");
        if (c.Status != ConsentStatus.Granted) return ServiceResult.Fail("", "Only a granted consent can be revoked.");
        reason = SaText.Clean(reason, GuardianConsent.NoteMaxLength);
        if (reason is null) return ServiceResult.Fail("note", "Give the reason the guardian gave (or how the revocation was received).");
        var today = SchoolTime.Current.Today;
        var on = revokedOn ?? today;
        if (on > today || (c.AnsweredOn is { } granted && on < granted)) return ServiceResult.Fail("revokedOn", "The revocation date must be between the consent date and today.");
        c.Status = ConsentStatus.Revoked;
        c.RevokedOn = on;
        c.RevokedAt = SchoolTime.Current.UtcNow;
        c.RevokedBy = by;
        c.RevocationReason = reason;
        return ServiceResult.Ok(c.Id);
    }

    /// <summary>The student's current guardians, with a note when one is not recorded as legal or educational guardian.</summary>
    public static async Task<IReadOnlyList<(int Id, string Label)>> GuardianOptionsAsync(SchoolDbContext db, int studentId, CancellationToken ct)
    {
        var links = await db.StudentGuardians.AsNoTracking().Where(l => l.StudentId == studentId && l.EndedAt == null)
            .OrderByDescending(l => l.IsPrimary).ThenBy(l => l.Guardian.FullName)
            .Select(l => new { l.GuardianId, l.Guardian.FullName, l.Relationship, l.RelationshipOther, l.IsLegalGuardian, l.HasEducationalGuardianship }).ToListAsync(ct);
        return links.Select(l => (l.GuardianId, $"{l.FullName} ({SaLabels.Relationship(l.Relationship, l.RelationshipOther)})"
            + (l.IsLegalGuardian == true || l.HasEducationalGuardianship ? "" : " · not recorded as legal or educational guardian"))).ToList();
    }

    /// <summary>What a new answer would replace ("Granted by … on … (wording …)"), or null.</summary>
    public static async Task<string?> ReplacesAsync(SchoolDbContext db, int studentId, ConsentPurpose purpose, CancellationToken ct)
    {
        var current = await db.GuardianConsents.AsNoTracking().Where(c => c.StudentId == studentId && c.Purpose == purpose && c.SupersededAt == null)
            .Select(c => new { c.Status, c.Guardian.FullName, c.AnsweredOn, c.WordingVersion }).FirstOrDefaultAsync(ct);
        return current is null ? null
            : $"{ConsentLabels.State(ConsentLabels.StateOf(current.Status))} by {current.FullName}{(current.AnsweredOn is { } d ? $" on {d:d MMM yyyy}" : "")} (wording {current.WordingVersion})";
    }
}
