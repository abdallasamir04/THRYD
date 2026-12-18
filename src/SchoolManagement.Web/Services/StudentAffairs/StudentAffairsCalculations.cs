namespace SchoolManagement.Web.Services.StudentAffairs;

/// <summary>
/// Student Affairs formulas. Pure functions (no database, no clock): every page and report uses these, and each one has
/// unit tests. Rules: a rate whose denominator is zero is "not available" (null), never 0 % or 100 %; percentages are
/// rounded once, at the end, to one decimal, half away from zero; no threshold is built in.
/// </summary>
public static class SaCalc
{
    /// <summary>part ÷ whole × 100, rounded to one decimal (half away from zero). Null when whole is 0 or either is negative.</summary>
    public static decimal? Percent(int part, int whole) =>
        whole <= 0 || part < 0 ? null : Math.Round(part * 100m / whole, 1, MidpointRounding.AwayFromZero);

    /// <summary>
    /// Completed years and months on a reference date (a child born on 29 February has its birthday on 28 February in a
    /// non-leap year, as DateOnly.AddYears does). Null when the reference date is before the birth date.
    /// </summary>
    public static (int Years, int Months)? AgeOn(DateOnly birth, DateOnly reference)
    {
        if (reference < birth) return null;
        var months = (reference.Year - birth.Year) * 12 + reference.Month - birth.Month;
        if (birth.AddMonths(months) > reference) months--;
        return (months / 12, months % 12);
    }

    /// <summary>The reference date of a given year from a configured "MM-dd" value (null when not configured or invalid).</summary>
    public static DateOnly? ReferenceDate(string? monthDay, int year)
    {
        if (string.IsNullOrWhiteSpace(monthDay)) return null;
        var parts = monthDay.Trim().Split('-');
        if (parts.Length != 2 || !int.TryParse(parts[0], out var m) || !int.TryParse(parts[1], out var d)) return null;
        if (m is < 1 or > 12 || d < 1 || d > DateTime.DaysInMonth(year, m)) return null;
        return new DateOnly(year, m, d);
    }

    /// <summary>
    /// The reference date of an academic year: the occurrence of the configured "MM-dd" nearest to the year's first day (the
    /// earliest quarter start), so 1 October belongs to the year starting on 4 October 2026 and 31 January to the following
    /// calendar year. Null when either is missing, or the nearest date does not exist that year (29 February).
    /// </summary>
    public static DateOnly? ReferenceDateFrom(string? monthDay, DateOnly? yearStart)
    {
        if (yearStart is not { } start || ReferenceDate(monthDay, 2000) is null) return null;
        // Candidates in the year before, the year of and the year after the start (29 February only where it exists).
        var parts = monthDay!.Trim().Split('-');
        int m = int.Parse(parts[0], System.Globalization.CultureInfo.InvariantCulture), d = int.Parse(parts[1], System.Globalization.CultureInfo.InvariantCulture);
        var nearest = new[] { start.Year - 1, start.Year, start.Year + 1 }
            .Select(y => (Year: y, Day: new DateOnly(y, m, Math.Min(d, DateTime.DaysInMonth(y, m)))))
            .OrderBy(c => Math.Abs(c.Day.DayNumber - start.DayNumber)).ThenByDescending(c => c.Day).First();
        return ReferenceDate(monthDay, nearest.Year);
    }

    /// <summary>
    /// Admission conversion: enrolled ÷ applications that reached the application stage × 100. Inquiries that never became
    /// applications are excluded from the denominator (they are counted in <see cref="InquiryConversion"/>).
    /// </summary>
    public static decimal? ApplicationConversion(int enrolled, int applications) => Percent(enrolled, applications);

    /// <summary>Inquiries that became applications ÷ all inquiries and applications × 100.</summary>
    public static decimal? InquiryConversion(int applications, int inquiriesAndApplications) => Percent(applications, inquiriesAndApplications);

    /// <summary>
    /// Withdrawal rate for a period: withdrawals completed in the period ÷ (students active now + those withdrawals) × 100.
    /// The denominator approximates the students on roll during the period.
    /// </summary>
    public static decimal? WithdrawalRate(int completedInPeriod, int activeNow) => Percent(completedInPeriod, activeNow + completedInPeriod);

    /// <summary>Days from today to a date (negative = past). Null when there is no date.</summary>
    public static int? DaysUntil(DateOnly? date, DateOnly today) => date is { } d ? d.DayNumber - today.DayNumber : null;
}

/// <summary>
/// Money rules for amounts Student Affairs may show once Finance exists: decimal only (never floating point), two decimals,
/// rounded half away from zero, once, after any arithmetic. Student Affairs never stores or changes an amount.
/// </summary>
public static class MoneyRules
{
    public const int Decimals = 2;
    public static decimal Round(decimal amount) => Math.Round(amount, Decimals, MidpointRounding.AwayFromZero);
    public static string Format(decimal amount, string currency) =>
        $"{Round(amount).ToString("N2", System.Globalization.CultureInfo.InvariantCulture)} {currency}";
}

/// <summary>What Student Affairs knows about a student's finances. Student Affairs only reads this; it never records a payment or a fee.</summary>
public enum FinanceStatusKind
{
    /// <summary>No Finance module is configured (the situation today).</summary>
    NotConfigured,

    /// <summary>Finance exists but has no account for this student.</summary>
    NoFinancialRecord,

    /// <summary>Finance exists but its fee structure is not set up yet.</summary>
    PendingSetup,

    /// <summary>Finance exists; the connection to Student Affairs is not built yet.</summary>
    AwaitingIntegration,

    /// <summary>Finance answered for this student (only once a real integration exists).</summary>
    Available,
}

/// <summary>
/// A student's financial status as Finance reports it. Amounts are null unless Finance supplies them; Student Affairs never
/// computes a balance.
/// </summary>
public sealed record StudentFinanceStatus(FinanceStatusKind Kind, string Message, decimal? Balance = null, string? Currency = null, DateTime? AsOf = null)
{
    public string Label => Kind switch
    {
        FinanceStatusKind.NotConfigured => "Not configured",
        FinanceStatusKind.NoFinancialRecord => "No financial record",
        FinanceStatusKind.PendingSetup => "Pending setup",
        FinanceStatusKind.AwaitingIntegration => "Awaiting Finance integration",
        _ => "Available",
    };
}

/// <summary>
/// The contract Finance implements later. Read-only: Student Affairs may display the status (record page, withdrawal
/// clearance) but never alters payments. Withdrawal clearance stays a person's sign-off until Finance exists.
/// </summary>
public interface IStudentFinanceStatusSource
{
    Task<StudentFinanceStatus> StatusAsync(int studentId, CancellationToken ct = default);
}

/// <summary>Used until a Finance module exists: says so, with no figures.</summary>
public sealed class NotConfiguredFinanceStatusSource : IStudentFinanceStatusSource
{
    public static readonly StudentFinanceStatus Status = new(FinanceStatusKind.NotConfigured,
        "Finance is not set up in THRYD yet. Fees, payments and balances will show here once the Finance module is connected.");

    public Task<StudentFinanceStatus> StatusAsync(int studentId, CancellationToken ct = default) => Task.FromResult(Status);
}
