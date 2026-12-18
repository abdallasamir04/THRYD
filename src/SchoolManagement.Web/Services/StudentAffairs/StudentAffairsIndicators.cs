using Microsoft.EntityFrameworkCore;
using SchoolManagement.Web.Common;
using SchoolManagement.Web.Data;
using SchoolManagement.Web.Entities;

namespace SchoolManagement.Web.Services.StudentAffairs;

/// <summary>
/// One figure with its definition. <see cref="Value"/> is null when it cannot be calculated; <see cref="Unavailable"/> then
/// says why (no data, or a setting the school has not made yet). No figure is ever filled with an invented number.
/// </summary>
public sealed record Indicator(string Key, string Area, string Label, decimal? Value, bool IsPercent, string? Href, string Formula, string Source,
    string NullRule, string? Unavailable = null, string Tone = "neutral");

public sealed class IndicatorsPage
{
    public required DateTime CalculatedAt { get; init; }
    public required DateOnly Today { get; init; }
    public required IReadOnlyList<Indicator> Items { get; init; }
    public required int StudentsInScope { get; init; }
    public required IReadOnlyList<(CompletenessRule Rule, CompletenessLevel Level)> Levels { get; init; }
    public required IReadOnlyList<(string Name, CompletenessLevel Level)> DocumentLevels { get; init; }
    public required StudentFinanceStatus Finance { get; init; }
    public required bool CanConfigure { get; init; }
    public IEnumerable<Indicator> Area(string area) => Items.Where(i => i.Area == area);
}

public interface IStudentAffairsIndicatorService
{
    Task<IndicatorsPage> PageAsync(CancellationToken ct = default);

    /// <summary>The dashboard figures (a subset of the page, the same formulas).</summary>
    Task<IReadOnlyList<Indicator>> DashboardAsync(CancellationToken ct = default);
}

public sealed class StudentAffairsIndicatorService(SchoolDbContext db, IStudentAffairsAccess access, IStudentFinanceStatusSource finance) : IStudentAffairsIndicatorService
{
    public const string AgeReferenceSetting = "StudentAffairs.Admissions.AgeReferenceDate";

    public static readonly string[] DashboardKeys =
    [
        "incomplete-records", "missing-documents", "documents-pending", "no-primary", "no-educational",
        "admissions-pending", "withdrawals-pending", "evidence-pending", "evidence-expired", "follow-ups-open",
    ];

    public async Task<IReadOnlyList<Indicator>> DashboardAsync(CancellationToken ct = default)
    {
        var all = await ComputeAsync(ct);
        return DashboardKeys.Select(k => all.Items.FirstOrDefault(i => i.Key == k)).OfType<Indicator>().ToList();
    }

    public Task<IndicatorsPage> PageAsync(CancellationToken ct = default) => ComputeAsync(ct);

    private async Task<IndicatorsPage> ComputeAsync(CancellationToken ct)
    {
        await access.EnsureAsync(StudentAffairsPermission.RecordsView, ct);
        var today = SchoolTime.Current.Today;
        var reach = await access.StudentsAsync(StudentAffairsPermission.RecordsView, ct);
        var active = reach.Filter(db.Students.AsNoTracking().Where(s => s.Status == StudentStatus.Active), s => s.SchoolClassId);
        var ids = await active.Select(s => s.Id).ToListAsync(ct);
        var completeness = await StudentCompleteness.ComputeAsync(db, ids, ct);
        var items = new List<Indicator>();
        string Tone(decimal? v) => v is > 0 ? "warning" : "neutral";
        void Count(string key, string area, string label, int value, string? href, string formula, string source, string tone = "auto") =>
            items.Add(new Indicator(key, area, label, value, false, href, formula, source, "A count: 0 when nothing matches.", null, tone == "auto" ? Tone(value) : tone));
        void Rate(string key, string area, string label, decimal? value, string? href, string formula, string source, string nullRule, string? unavailable = null) =>
            items.Add(new Indicator(key, area, label, value, true, href, formula, source, nullRule, value is null ? unavailable ?? "Not available: no records to divide by." : null));

        // ---------------------------------------------------------------- data quality
        const string registration = "Student records, registration details, guardian links, student documents and follow-ups";
        Count("students-active", "Data quality", "Active students", ids.Count, "/student-affairs/records", "Students with status Active in your scope.", "Students", "neutral");
        var complete = completeness.Values.Count(c => c.MandatoryComplete);
        Rate("records-complete", "Data quality", "Records with every mandatory item", SaCalc.Percent(complete, ids.Count), "/student-affairs/records?show=all",
            "Active students whose mandatory items are all satisfied ÷ active students × 100. Items set to Not applicable are not counted.", registration,
            "Not available when there are no active students.");
        Count("incomplete-records", "Data quality", "Incomplete records", ids.Count - complete, "/student-affairs/records?show=incomplete",
            "Active students with at least one mandatory item missing (each student counted once).", registration);
        var missingDocs = completeness.Values.Sum(c => c.Missing(CompletenessLevel.Mandatory).Count(i => i.Area == StudentCompleteness.DocumentArea));
        Count("missing-documents", "Data quality", "Missing mandatory documents", missingDocs, "/student-affairs/records?show=missingdocs",
            "Mandatory document types (Settings → Document types) not on file, summed over active students. Waived types are not counted; an expired or rejected copy counts as missing.",
            "Document types, student documents");
        var activeDocs = db.StudentDocuments.AsNoTracking().Where(d => d.RemovedAt == null && d.StudentId != null && active.Any(s => s.Id == d.StudentId));
        Count("documents-pending", "Data quality", "Documents awaiting verification", await activeDocs.CountAsync(d => d.Status == StudentDocumentStatus.Submitted, ct),
            "/student-affairs/records?show=pendingdocs", "Student documents with status Submitted (not yet verified or rejected).", "Student documents");
        Count("documents-expired", "Data quality", "Expired documents", await activeDocs.CountAsync(d => (d.Status == StudentDocumentStatus.Verified || d.Status == StudentDocumentStatus.Submitted)
            && d.ExpiryDate != null && d.ExpiryDate < today, ct), "/student-affairs/records?show=expireddocs",
            "Verified or submitted documents whose expiry date is before today.", "Student documents (types that track expiry)");
        var followUps = db.StudentDocumentFollowUps.AsNoTracking().Where(f => f.FollowUpStatus != DocumentFollowUpStatus.Closed && active.Any(s => s.Id == f.StudentId));
        Count("follow-ups-open", "Data quality", "Open document follow-ups", await followUps.CountAsync(ct), "/student-affairs/records?show=followup",
            "Document follow-ups that are not closed.", "Document follow-ups");
        Count("follow-ups-overdue", "Data quality", "Overdue follow-ups", await followUps.CountAsync(f => f.DueOn != null && f.DueOn < today, ct), "/student-affairs/records?show=followup",
            "Open follow-ups whose due date is before today.", "Document follow-ups");

        // ---------------------------------------------------------------- guardians
        var guardianCan = await access.HasAsync(StudentAffairsPermission.GuardiansView, ct);
        if (guardianCan)
        {
            var links = db.StudentGuardians.AsNoTracking().Where(l => l.EndedAt == null);
            var noGuardian = await active.CountAsync(s => !links.Any(l => l.StudentId == s.Id), ct);
            var withGuardian = ids.Count - noGuardian;
            var noPrimary = await active.CountAsync(s => links.Any(l => l.StudentId == s.Id) && !links.Any(l => l.StudentId == s.Id && l.IsPrimary), ct);
            var noEducational = await active.CountAsync(s => links.Any(l => l.StudentId == s.Id) && !links.Any(l => l.StudentId == s.Id && l.HasEducationalGuardianship), ct);
            var noEmergency = await active.CountAsync(s => links.Any(l => l.StudentId == s.Id) && !links.Any(l => l.StudentId == s.Id && l.IsEmergencyContact), ct);
            Count("no-guardian", "Guardians", "Without a guardian", noGuardian, "/student-affairs/records?show=noguardian", "Active students with no current guardian link.", "Guardian links");
            Count("no-primary", "Guardians", "No primary contact", noPrimary, "/student-affairs/records?show=noprimary",
                "Active students with at least one guardian but none marked primary (students with no guardian are counted above, not here).", "Guardian links");
            Count("no-educational", "Guardians", "No educational guardian recorded", noEducational, "/student-affairs/records?show=noeducational",
                "Active students with at least one guardian but none recorded as holding educational guardianship.", "Guardian links");
            Count("no-emergency", "Guardians", "No emergency contact", noEmergency, "/student-affairs/records?show=noemergency",
                "Active students with at least one guardian but none marked as an emergency contact.", "Guardian links");
            Rate("primary-rate", "Guardians", "Students with a primary contact", SaCalc.Percent(withGuardian - noPrimary, ids.Count), null,
                "Active students with a current primary guardian ÷ active students × 100.", "Guardian links", "Not available when there are no active students.");
            Count("restrictions-ended", "Guardians", "Pickup restrictions past their end date", await active.CountAsync(s => links.Any(l => l.StudentId == s.Id && l.PickupRestricted
                && l.PickupRestrictionValidUntil != null && l.PickupRestrictionValidUntil < today), ct), "/student-affairs/records?show=restrictionended",
                "Current links still marked restricted whose recorded end date is before today. The restriction stays until a person lifts it.", "Guardian links");
            if (await access.HasAsync(StudentAffairsPermission.DuplicatesReview, ct))
                Count("duplicates-pending", "Guardians", "Possible duplicate guardians", await db.GuardianDuplicateProposals.CountAsync(p => p.Status == DuplicateProposalStatus.Pending, ct),
                    "/student-affairs/guardians/duplicates", "Duplicate proposals waiting for review (never merged automatically).", "Duplicate proposals");
        }

        // ---------------------------------------------------------------- legal evidence
        if (await access.HasAsync(StudentAffairsPermission.EvidenceView, ct))
        {
            var ev = db.LegalEvidence.AsNoTracking().Where(e => e.Students.Any(s => active.Any(a => a.Id == s.StudentId)));
            var open = ev.Where(e => e.Status == LegalEvidenceStatus.Uploaded || e.Status == LegalEvidenceStatus.PendingReview || e.Status == LegalEvidenceStatus.Reviewed);
            Count("evidence-pending", "Legal evidence", "Evidence awaiting review", await open.CountAsync(e => e.Status != LegalEvidenceStatus.Reviewed && (e.ExpiresOn == null || e.ExpiresOn >= today), ct),
                "/student-affairs/evidence?show=pending", "Evidence recorded or sent for review, not reviewed, rejected or withdrawn, and not expired.", "Legal evidence");
            Count("evidence-expired", "Legal evidence", "Expired evidence", await open.CountAsync(e => e.ExpiresOn != null && e.ExpiresOn < today, ct),
                "/student-affairs/evidence?show=expired", "Open evidence whose expiry date is before today.", "Legal evidence");
            Count("evidence-no-copy", "Legal evidence", "Evidence without a copy", await open.CountAsync(e => e.StoredName == null, ct),
                "/student-affairs/evidence?show=no-copy", "Open evidence with no uploaded copy.", "Legal evidence");
            var warn = await LegalEvidenceService.ExpiryWarningDaysAsync(db, ct);
            if (warn is { } w)
                Count("evidence-expiring", "Legal evidence", $"Expiring within {w} days", await open.CountAsync(e => e.ExpiresOn != null && e.ExpiresOn >= today && e.ExpiresOn <= today.AddDays(w), ct),
                    "/student-affairs/evidence?show=expiring", $"Open evidence whose expiry date is between today and today + {w} days (the window is a Settings value).", "Legal evidence");
            else
                items.Add(new Indicator("evidence-expiring", "Legal evidence", "Expiring soon", null, false, null,
                    "Open evidence expiring within the warning window.", "Legal evidence", "Needs the warning window.", "Awaiting policy configuration: set the warning window in Settings."));
        }

        // ---------------------------------------------------------------- admissions
        if (await access.HasAsync(StudentAffairsPermission.AdmissionsView, ct))
        {
            var apps = (await db.AdmissionApplications.AsNoTracking().GroupBy(a => new { a.AcademicYearId, a.Status, a.TargetGrade })
                .Select(g => new { g.Key.AcademicYearId, g.Key.Status, g.Key.TargetGrade, C = g.Count() }).ToListAsync(ct)).Where(a => reach.CoversGrade(a.TargetGrade)).ToList();
            AdmissionStatus[] pending = [AdmissionStatus.Applied, AdmissionStatus.DocumentsPending, AdmissionStatus.UnderReview, AdmissionStatus.Assessment, AdmissionStatus.Approved, AdmissionStatus.Offered, AdmissionStatus.Waitlisted];
            Count("admissions-pending", "Admissions", "Applications in progress", apps.Where(a => pending.Contains(a.Status)).Sum(a => a.C), "/student-affairs/admissions?tab=review",
                "Applications from Applied up to Offered or Waitlisted (not yet enrolled, rejected, withdrawn or declined).", "Admission applications");
            var yearId = apps.Select(a => (int?)a.AcademicYearId).Max();
            var year = yearId is null ? null : await db.AcademicYears.AsNoTracking().Where(y => y.Id == yearId).Select(y => y.Name).FirstOrDefaultAsync(ct);
            var ofYear = apps.Where(a => a.AcademicYearId == yearId).ToList();
            var applications = ofYear.Where(a => a.Status != AdmissionStatus.Inquiry).Sum(a => a.C);
            Rate("admissions-conversion", "Admissions", $"Application to enrolment{(year is null ? "" : $" ({year})")}",
                SaCalc.ApplicationConversion(ofYear.Where(a => a.Status == AdmissionStatus.Enrolled).Sum(a => a.C), applications), "/student-affairs/admissions?tab=enrolled",
                "Enrolled ÷ applications that passed the inquiry stage × 100, for the latest admission year with applications.", "Admission applications",
                "Not available when that year has no applications.");
            Rate("inquiry-conversion", "Admissions", $"Inquiry to application{(year is null ? "" : $" ({year})")}",
                SaCalc.InquiryConversion(applications, ofYear.Sum(a => a.C)), "/student-affairs/admissions?tab=inquiry",
                "Applications ÷ (inquiries + applications) × 100, same year.", "Admission applications", "Not available when that year has no inquiries or applications.");
            var reference = await db.Settings.AsNoTracking().Where(s => s.Key == AgeReferenceSetting).Select(s => s.Value).FirstOrDefaultAsync(ct);
            var monthDay = AdmissionAge.MonthDay(reference);
            var configured = SaCalc.ReferenceDate(reference, 2000) is not null;
            items.Add(new Indicator("age-reference", "Admissions", "Age reference date", null, false, null,
                "Applicant age is completed years and months on the reference date of the admission year (1 October unless Settings say otherwise).", "Settings",
                "Always available: 1 October is used until Settings give another date.",
                $"{SaCalc.ReferenceDate(monthDay, 2000):d MMMM} each year{(configured ? " (set in Settings)." : " (the ministry's date; no other date is set in Settings).")}"));
            var rules = await db.AdmissionAgeRules.AsNoTracking().CountAsync(r => r.IsActive, ct);
            items.Add(new Indicator("age-rules", "Admissions", "Grades with an age rule", rules, false, "/student-affairs/settings#age-rules",
                "Grades with an active admission age rule in Settings. Grades without one are not checked.", "Admission age rules", "A count: 0 when no rule is set.",
                null, rules == 0 ? "warning" : "neutral"));
        }

        // ---------------------------------------------------------------- attendance and withdrawals
        if (await access.HasAsync(StudentAffairsPermission.AttendanceView, ct))
            Count("attendance-open", "Attendance", "Open attendance follow-ups", await reach.Filter(db.AttendanceAlerts.AsNoTracking(), a => a.SchoolClassId)
                .CountAsync(a => a.Status == AttendanceAlertStatus.Open || a.Status == AttendanceAlertStatus.FollowUp, ct), "/student-affairs/attendance",
                "Attendance alerts (repeated absence or lateness, raised by the attendance module's own rules) that are open or being followed up, as on the Attendance follow-up page.", "Attendance alerts");
        if (await access.HasAsync(StudentAffairsPermission.WithdrawalsView, ct))
        {
            var withdrawals = reach.Filter(db.StudentWithdrawals.AsNoTracking(), w => w.Student.SchoolClassId);
            Count("withdrawals-pending", "Withdrawals", "Withdrawals in progress", await withdrawals.CountAsync(w => w.Status == WithdrawalStatus.Requested
                || w.Status == WithdrawalStatus.InClearance || w.Status == WithdrawalStatus.Approved, ct), "/student-affairs/withdrawals",
                "Withdrawals requested, in clearance or approved but not completed.", "Withdrawals");
            var quarters = await db.AcademicQuarters.AsNoTracking().Select(q => new { q.AcademicYearId, q.AcademicYear.Name, q.StartDate, q.EndDate }).ToListAsync(ct);
            var window = quarters.GroupBy(q => new { q.AcademicYearId, q.Name })
                .Where(g => g.All(q => q.StartDate != null && q.EndDate != null))
                .Select(g => new { g.Key.Name, Start = g.Min(q => q.StartDate!.Value), End = g.Max(q => q.EndDate!.Value) })
                .FirstOrDefault(y => y.Start <= today && today <= y.End);
            if (window is null)
                items.Add(new Indicator("withdrawal-rate", "Withdrawals", "Withdrawal rate this year", null, true, null,
                    "Withdrawals completed this academic year ÷ (active students + those withdrawals) × 100.", "Withdrawals, academic quarters",
                    "Needs the dates of every quarter of the current academic year.", "Not available: the current academic year's quarter dates are not all set."));
            else
            {
                var done = await withdrawals.CountAsync(w => w.Status == WithdrawalStatus.Completed && w.EffectiveDate >= window.Start && w.EffectiveDate <= window.End, ct);
                Rate("withdrawal-rate", "Withdrawals", $"Withdrawal rate {window.Name}", SaCalc.WithdrawalRate(done, ids.Count), "/student-affairs/withdrawals",
                    $"Withdrawals completed with an effective date from {window.Start:d MMM yyyy} to {window.End:d MMM yyyy} ÷ (active students + those withdrawals) × 100.",
                    "Withdrawals, academic quarters", "Not available when there are no students.");
            }
        }

        var levels = await StudentCompleteness.LevelsAsync(db, ct);
        var types = await db.StudentDocumentTypes.AsNoTracking().Where(t => t.IsActive).OrderBy(t => t.SortOrder).ToListAsync(ct);
        return new IndicatorsPage
        {
            CalculatedAt = SchoolTime.Current.UtcNow, Today = today, Items = items, StudentsInScope = ids.Count,
            Levels = StudentCompleteness.Rules.Select(r => (r, levels[r.Key])).ToList(),
            DocumentLevels = types.Select(t => (t.Name, StudentCompleteness.LevelOf(t))).ToList(),
            Finance = await finance.StatusAsync(0, ct),
            CanConfigure = await access.HasAsync(StudentAffairsPermission.SettingsManage, ct),
        };
    }
}
