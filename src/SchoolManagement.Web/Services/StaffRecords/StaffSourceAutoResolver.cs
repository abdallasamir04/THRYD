using System.Globalization;
using System.Text.RegularExpressions;
using Microsoft.EntityFrameworkCore;
using SchoolManagement.Web.Data;
using SchoolManagement.Web.Entities;

namespace SchoolManagement.Web.Services.StaffRecords;

/// <summary>
/// <c>dotnet run -- auto-resolve-staff-sources [--apply]</c>: settles every open staff source value automatically (no manual
/// review queue). Without --apply it runs inside a transaction that is rolled back (exact preview). Rules (owner, 8 Dec 2026):
/// <list type="number">
/// <item>People are the ones the importer already matched (StaffMemberId); nobody is created or merged.</item>
/// <item>The current employees workbook (Staff List, Sheet1) has priority over the hiring report; the hiring report fills what
/// the Staff List does not give. The older copy of the hiring report is never a witness.</item>
/// <item>Two sources of the same rank that disagree: the existing THRYD value is retained.</item>
/// <item>Typed dates are dd/MM/yyyy; an Excel date cell is read from its stored date value.</item>
/// <item>Every value gets an outcome (Applied / Existing value retained / Duplicate ignored / No valid source value) and a reason,
/// and every field change is written to the change history with that reason. Source values are never changed or deleted.</item>
/// </list>
/// Running it again changes nothing.
/// </summary>
public static class StaffSourceAutoResolveCommand
{
    public const string Name = "auto-resolve-staff-sources";

    public static async Task<int> RunAsync(WebApplication app, string[] args)
    {
        using var scope = app.Services.CreateScope();
        var r = await new StaffSourceAutoResolver(scope.ServiceProvider.GetRequiredService<SchoolDbContext>()).RunAsync(args.Contains("--apply"));
        foreach (var line in r.Lines) Console.WriteLine(line);
        return 0;
    }
}

public sealed class StaffSourceAutoResolveReport
{
    public List<string> Lines { get; } = [];
    public HashSet<int> Employees { get; } = [];
    public int ItemsResolved { get; set; }
    public int ValuesApplied { get; set; }
    public int RetainedForConflict { get; set; }
    public int RetainedOther { get; set; }
    public int NoValidValue { get; set; }
    public int Duplicates { get; set; }
    public int QualificationRecordsSettled { get; set; }
    public int OpenAfter { get; set; }
}

public sealed partial class StaffSourceAutoResolver(SchoolDbContext db)
{
    public const string By = "Automatic reconciliation";
    private static readonly CultureInfo C = CultureInfo.InvariantCulture;
    private static readonly DateOnly Today = DateOnly.FromDateTime(DateTime.Today);

    private sealed record Candidate(StaffSourceValue Value, int Rank, string? Key, string Shown);

    public async Task<StaffSourceAutoResolveReport> RunAsync(bool apply, CancellationToken ct = default)
    {
        var report = new StaffSourceAutoResolveReport();
        await using var tx = await db.Database.BeginTransactionAsync(ct);
        var staff = await db.StaffMembers.ToDictionaryAsync(s => s.Id, ct);
        var values = await db.StaffSourceValues.Where(v => v.StaffMemberId != null).ToListAsync(ct);
        var quals = await db.StaffQualifications.ToListAsync(ct);
        var now = DateTime.UtcNow;

        void Settle(StaffSourceValue v, string outcome, string reason, StaffSourceStatus? status = null)
        {
            var wasOpen = v.ReviewedAt is null && (v.Status is StaffSourceStatus.Conflict or StaffSourceStatus.NeedsVerification);
            v.ReviewedAt = now; v.ReviewedBy = By;
            v.Resolution = Cut($"{outcome}: {reason}", StaffSourceValue.ResolutionMaxLength);
            if (status is { } st) v.Status = st;
            if (wasOpen) report.ItemsResolved++;
            report.Employees.Add(v.StaffMemberId!.Value);
            switch (outcome)
            {
                case "No valid source value": report.NoValidValue++; break;
                case "Duplicate ignored": report.Duplicates++; break;
            }
            report.Lines.Add($"  #{v.StaffMemberId} {staff[v.StaffMemberId!.Value].FullName} · {v.Field} · {Short(v.Workbook)} r{v.RowNumber}{v.Column} \"{v.Value}\" → {outcome}: {reason}");
        }

        async Task Save(string reason)
        {
            using (StaffChangeScope.Begin(By, $"{By} · staff source workbooks (8 Dec 2026 rules)", reason))
                await db.SaveChangesAsync(ct);
        }

        // ---------------------------------------------------------------- phones, dates of birth, contract start dates
        foreach (var field in new[] { StaffSourceField.Phone, StaffSourceField.DateOfBirth, StaffSourceField.StartDate })
        {
            var groups = values.Where(v => v.Field == field && v.ReviewedAt is null && v.Workbook != StaffSourceImporter.OlderReportFile
                    && (v.Status is StaffSourceStatus.Conflict or StaffSourceStatus.NeedsVerification
                        || (field == StaffSourceField.StartDate && staff[v.StaffMemberId!.Value].ContractStartDate is null
                            && v.Status is StaffSourceStatus.Informational or StaffSourceStatus.Duplicate && !string.IsNullOrWhiteSpace(v.Value))))
                .GroupBy(v => v.StaffMemberId!.Value).OrderBy(g => g.Key).ToList();
            foreach (var g in groups)
            {
                var s = staff[g.Key];
                if (s.ArchivedAt is not null)
                {
                    foreach (var v in g) Settle(v, "Existing value retained", "the staff record is archived; nothing is applied to it.");
                    report.RetainedOther++;
                    await Save("Archived record: source values settled, nothing applied.");
                    continue;
                }
                var cands = g.Select(v => Read(field, v)).OrderBy(c => c.Rank).ThenBy(c => c.Value.RowNumber).ToList();
                foreach (var c in cands.Where(c => c.Key is null)) Settle(c.Value, "No valid source value", c.Shown);
                var valid = cands.Where(c => c.Key is not null).ToList();
                if (valid.Count == 0) { await Save("No valid source value."); continue; }

                var topRank = valid[0].Rank;
                var top = valid.Where(c => c.Rank == topRank).Select(c => c.Key!).Distinct().ToList();
                var current = Current(field, s);
                string? chosen;
                string reason;
                if (top.Count > 1)
                {
                    chosen = null;
                    reason = $"equally ranked rows of {Short(valid[0].Value.Workbook)} disagree ({string.Join(" / ", top)}); THRYD keeps {current ?? "no value"}.";
                }
                else
                {
                    chosen = top[0];
                    reason = topRank == 1 ? "the current employees workbook (Staff List) has priority" : "the hiring report gives the only value (not in the Staff List)";
                    if (valid.Any(c => c.Rank != topRank && c.Key != chosen)) reason += $"; the lower-priority value(s) {string.Join(" / ", valid.Where(c => c.Rank != topRank && c.Key != chosen).Select(c => c.Key).Distinct())} are not used";
                    reason += ".";
                }

                if (chosen is null)
                {
                    foreach (var c in valid) Settle(c.Value, "Existing value retained", reason);
                    report.RetainedForConflict++;
                    await Save(Cut("Existing value retained: " + reason, 300));
                    continue;
                }
                if (current == chosen)
                {
                    foreach (var c in valid) Settle(c.Value, "Existing value retained",
                        c.Key == chosen ? $"THRYD already holds {chosen}." : $"THRYD holds {chosen}, the value of the source with priority ({reason.TrimEnd('.')}).",
                        c.Key == chosen ? StaffSourceStatus.Matches : null);
                    await Save("Existing value matches the source.");
                    continue;
                }

                var blocker = await Blocker(field, s, chosen, ct);
                if (blocker is not null)
                {
                    foreach (var c in valid) Settle(c.Value, "Existing value retained", blocker);
                    report.RetainedOther++;
                    await Save(Cut("Existing value retained: " + blocker, 300));
                    continue;
                }

                var applied = Apply(field, s, chosen);
                report.ValuesApplied++;
                var first = valid.First(c => c.Key == chosen);
                var why = $"{applied} ({reason.TrimEnd('.')}).";
                foreach (var c in valid)
                {
                    if (c == first) Settle(c.Value, "Applied", why, StaffSourceStatus.Imported);
                    else if (c.Key == chosen) Settle(c.Value, "Duplicate ignored", $"same value as source value #{first.Value.Id}, which was applied.", StaffSourceStatus.Matches);
                    else Settle(c.Value, "Existing value retained", $"not applied: source value #{first.Value.Id} ({chosen}) was applied because {reason.TrimEnd('.')}.");
                }
                await Save(Cut($"Applied from {Short(first.Value.Workbook)} row {first.Value.RowNumber}: {reason}", 300));
            }
        }

        // ---------------------------------------------------------------- qualifications (source wording kept verbatim)
        var withRecord = quals.Select(q => q.StaffMemberId).ToHashSet();
        foreach (var g in values.Where(v => v.ReviewedAt is null && StaffRecordsReconciler.IsQualification(v)
                         && v.Status is StaffSourceStatus.Conflict or StaffSourceStatus.NeedsVerification)
                     .GroupBy(v => v.StaffMemberId!.Value).OrderBy(g => g.Key))
        {
            var s = staff[g.Key];
            if (s.ArchivedAt is not null)
            {
                foreach (var v in g) Settle(v, "Existing value retained", "the staff record is archived; nothing is applied to it.");
                await Save("Archived record.");
                continue;
            }
            if (withRecord.Contains(g.Key))
            {
                var mine = quals.Where(q => q.StaffMemberId == g.Key).ToList();
                foreach (var v in g)
                {
                    var same = mine.Any(q => QualificationReadings.Normalize(q.ArabicText) == QualificationReadings.Normalize(v.Value)
                                             || QualificationReadings.Normalize(q.OriginalText) == QualificationReadings.Normalize(v.Value));
                    if (same) Settle(v, "Existing value retained", "this wording is already on the qualification record.", StaffSourceStatus.Matches);
                    else
                    {
                        Settle(v, "Existing value retained", $"THRYD already holds \"{mine.OrderBy(q => q.SortOrder).First().Title}\"; the sources disagree and neither has clear priority for qualifications, so the existing record is kept. This wording stays on record as written.");
                        report.RetainedForConflict++;
                    }
                }
                await Save("Qualification: existing record retained.");
                continue;
            }

            // No record yet: one is recorded from the Staff List wording (kept verbatim; never marked Verified).
            var personValues = values.Where(v => v.StaffMemberId == g.Key).ToList();
            var plan = QualificationEvidence.For(personValues).Plan();
            var src = g.OrderBy(v => v.Workbook == StaffSourceImporter.StaffListFile ? 0 : 1).ThenBy(v => v.RowNumber).First();
            var text = src.Value.Trim();
            var reading = QualificationReadings.Read(text);
            var suggestion = QualificationReadings.Suggestion(text);
            var title = plan.Title ?? reading?.Title ?? suggestion?.Title ?? text;
            var degree = plan.DegreeType ?? reading?.DegreeType ?? suggestion?.DegreeType;
            var q = new StaffQualification
            {
                StaffMemberId = g.Key,
                Title = Cut(title, StaffQualification.TitleMaxLength),
                DegreeType = degree,
                Specialization = plan.Specialization ?? reading?.Specialization ?? suggestion?.Specialization,
                Institution = plan.Institution ?? reading?.Institution ?? suggestion?.Institution,
                GraduationYear = plan.Year,
                OriginalText = Cut(src.Value, StaffQualification.OriginalTextMaxLength),
                ArabicText = QualificationReadings.IsArabic(text) ? text : null,
                VerificationStatus = degree is null || degree == QualificationReadings.NotStated ? QualificationStatus.Incomplete : QualificationStatus.Unverified,
                VerificationNote = Cut($"{By} 8 Dec 2026: recorded from {Short(src.Workbook)} row {src.RowNumber}, column {src.Column}; the wording is kept exactly as written. "
                    + (reading is null ? QualificationReadings.Doubt(text) + " " : "") + "Not checked against a certificate.", StaffQualification.VerificationNoteMaxLength),
                Source = Cut($"{src.Workbook} · {src.Worksheet} · row {src.RowNumber}", StaffQualification.SourceMaxLength),
                SourceValueId = src.Id,
                SortOrder = 1,
                CreatedBy = By, UpdatedBy = By, CreatedAt = now, UpdatedAt = now,
            };
            db.StaffQualifications.Add(q);
            quals.Add(q);
            withRecord.Add(g.Key);
            report.ValuesApplied++;
            foreach (var v in g)
                if (v == src) Settle(v, "Applied", $"recorded as the qualification \"{q.Title}\" (original wording kept verbatim).", StaffSourceStatus.Imported);
                else Settle(v, "Duplicate ignored", $"source value #{src.Id} was recorded.", StaffSourceStatus.Matches);
            await Save("Qualification recorded from the source workbook.");
        }

        // Qualification records still flagged "Needs review": the existing record is retained (rule 4) and the flag is cleared.
        foreach (var q in quals.Where(q => q.VerificationStatus == QualificationStatus.NeedsReview && staff[q.StaffMemberId].ArchivedAt is null).ToList())
        {
            var was = q.VerificationNote;
            q.VerificationStatus = q.DegreeType is null || q.DegreeType == QualificationReadings.NotStated ? QualificationStatus.Incomplete : QualificationStatus.Unverified;
            q.VerificationNote = Cut($"{By} 8 Dec 2026: existing THRYD qualification retained (the sources disagree and neither has clear priority). Earlier note: {was}",
                StaffQualification.VerificationNoteMaxLength);
            q.UpdatedBy = By; q.UpdatedAt = now;
            report.QualificationRecordsSettled++;
            report.RetainedForConflict++;
            report.Employees.Add(q.StaffMemberId);
            report.Lines.Add($"  #{q.StaffMemberId} {staff[q.StaffMemberId].FullName} · qualification #{q.Id} \"{q.Title}\" → Existing value retained ({q.VerificationStatus}).");
            await Save("Qualification flag cleared: existing record retained (sources disagree, no clear priority).");
        }

        report.OpenAfter = await db.StaffSourceValues.CountAsync(v => v.StaffMemberId != null && v.ReviewedAt == null
            && (v.Status == StaffSourceStatus.Conflict || v.Status == StaffSourceStatus.NeedsVerification), ct)
            + await db.StaffQualifications.CountAsync(q => q.VerificationStatus == QualificationStatus.NeedsReview, ct);

        if (apply) await tx.CommitAsync(ct); else await tx.RollbackAsync(ct);
        report.Lines.Insert(0, $"{(apply ? "APPLIED" : "PREVIEW (rolled back)")}: employees {report.Employees.Count}; open items resolved {report.ItemsResolved}; "
            + $"values applied {report.ValuesApplied}; retained (conflict) {report.RetainedForConflict}; retained (other) {report.RetainedOther}; "
            + $"no valid value {report.NoValidValue}; duplicates {report.Duplicates}; qualification flags cleared {report.QualificationRecordsSettled}; open after {report.OpenAfter}.");
        return report;
    }

    // ------------------------------------------------------------------ reading and applying

    private static int Rank(StaffSourceValue v) =>
        v.Workbook == StaffSourceImporter.StaffListFile && v.Worksheet == "Sheet1" ? 1 : v.Workbook == StaffSourceImporter.HiringReportFile ? 2 : 3;

    private static Candidate Read(StaffSourceField field, StaffSourceValue v)
    {
        var rank = Rank(v);
        if (field == StaffSourceField.Phone)
        {
            var p = StaffSourceImporter.PhoneKey(v.Value);
            return MobilePhone().IsMatch(p) ? new(v, rank, p, p) : new(v, rank, null, $"\"{v.Value}\" is not a valid mobile number ({p.Length} digits).");
        }
        var d = ParseDate(v.Value);
        if (d is null) return new(v, rank, null, $"\"{v.Value}\" is not a date.");
        var date = d.Value;
        if (field == StaffSourceField.DateOfBirth)
        {
            var age = Today.Year - date.Year - (Today < date.AddYears(Today.Year - date.Year) ? 1 : 0);
            if (age is < 16 or > 80) return new(v, rank, null, $"{date.ToString("d MMM yyyy", C)} gives an age of {age}: not a valid date of birth.");
        }
        else if (date.Year < 1980 || date > Today.AddYears(1))
            return new(v, rank, null, $"{date.ToString("d MMM yyyy", C)} is not a plausible contract start date.");
        return new(v, rank, date.ToString("yyyy-MM-dd", C), date.ToString("d MMM yyyy", C));
    }

    /// <summary>An Excel date cell as stored ("Excel date yyyy-MM-dd"); typed text as dd/MM/yyyy (also d|M|yyyy, the stored form of the Staff List).</summary>
    public static DateOnly? ParseDate(string value)
    {
        if (ExcelDate().Match(value) is { Success: true } e)
            return DateOnly.TryParseExact($"{e.Groups[1].Value}-{e.Groups[2].Value}-{e.Groups[3].Value}", "yyyy-MM-dd", C, DateTimeStyles.None, out var x) ? x : null;
        if (TypedDate().Match(value) is { Success: true } t)
        {
            int day = int.Parse(t.Groups[1].Value, C), month = int.Parse(t.Groups[2].Value, C), year = int.Parse(t.Groups[3].Value, C);
            if (month is >= 1 and <= 12 && day >= 1 && day <= DateTime.DaysInMonth(year, month)) return new DateOnly(year, month, day);
        }
        return null;
    }

    private static string? Current(StaffSourceField field, StaffMember s) => field switch
    {
        StaffSourceField.Phone => string.IsNullOrWhiteSpace(s.ContactNumber) ? null : StaffSourceImporter.PhoneKey(s.ContactNumber),
        StaffSourceField.DateOfBirth => s.DateOfBirth?.ToString("yyyy-MM-dd", C),
        _ => s.ContractStartDate?.ToString("yyyy-MM-dd", C),
    };

    private async Task<string?> Blocker(StaffSourceField field, StaffMember s, string chosen, CancellationToken ct)
    {
        if (field == StaffSourceField.Phone)
        {
            var owner = await db.StaffMembers.AsNoTracking().Where(o => o.Id != s.Id && o.ArchivedAt == null && (o.NormalizedContact == chosen || o.NormalizedContact == "2" + chosen))
                .Select(o => new { o.Id, o.FullName }).FirstOrDefaultAsync(ct);
            return owner is null ? null : $"{chosen} is the phone number of #{owner.Id} {owner.FullName}; a number is never shared, so THRYD keeps {s.ContactNumber ?? "no number"}.";
        }
        if (field == StaffSourceField.StartDate)
        {
            var date = DateOnly.ParseExact(chosen, "yyyy-MM-dd", C);
            if (s.ContractEndDate is { } end && end < date) return $"the contract end date {end:yyyy-MM-dd} is before {chosen}.";
            if (s.ProbationStartDate is { } ps && ps < date) return $"the probation period starts ({ps:yyyy-MM-dd}) before {chosen}.";
        }
        return null;
    }

    private static string Apply(StaffSourceField field, StaffMember s, string chosen)
    {
        switch (field)
        {
            case StaffSourceField.Phone:
                var old = s.ContactNumber;
                s.ContactNumber = chosen;
                s.NormalizedContact = SchoolManagement.Web.Common.TextNormalizer.PhoneKey(chosen);
                // The previous number is not lost: it becomes the second phone when that slot is free.
                if (!string.IsNullOrWhiteSpace(old) && string.IsNullOrWhiteSpace(s.SecondaryContactNumber) && StaffSourceImporter.PhoneKey(old) != chosen)
                {
                    s.SecondaryContactNumber = StaffSourceImporter.PhoneKey(old);
                    return $"phone set to {chosen}; the previous number {old} moved to the second phone";
                }
                return $"phone set to {chosen} (was {old ?? "empty"})";
            case StaffSourceField.DateOfBirth:
                var was = s.DateOfBirth;
                s.DateOfBirth = DateOnly.ParseExact(chosen, "yyyy-MM-dd", C);
                return $"date of birth set to {s.DateOfBirth.Value.ToString("d MMM yyyy", C)} (was {was?.ToString("d MMM yyyy", C) ?? "empty"})";
            default:
                var before = s.ContractStartDate;
                s.ContractStartDate = DateOnly.ParseExact(chosen, "yyyy-MM-dd", C);
                return $"contract start date set to {s.ContractStartDate.Value.ToString("d MMM yyyy", C)} (was {before?.ToString("d MMM yyyy", C) ?? "empty"})";
        }
    }

    private static string Short(string workbook) =>
        workbook == StaffSourceImporter.StaffListFile ? "Staff List" : workbook == StaffSourceImporter.HiringReportFile ? "hiring report" : workbook;

    private static string Cut(string s, int max) => s.Length <= max ? s : s[..(max - 1)] + "…";

    [GeneratedRegex(@"^01[0125]\d{8}$")]
    private static partial Regex MobilePhone();

    [GeneratedRegex(@"^Excel date (\d{4})-(\d{2})-(\d{2})$")]
    private static partial Regex ExcelDate();

    [GeneratedRegex(@"^\s*(\d{1,2})\s*[/|\-.]\s*(\d{1,2})\s*[/|\-.]\s*(\d{4})\s*$")]
    private static partial Regex TypedDate();
}
