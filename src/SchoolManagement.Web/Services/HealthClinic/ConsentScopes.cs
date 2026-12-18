using SchoolManagement.Web.Entities;

namespace SchoolManagement.Web.Services.HealthClinic;

/// <summary>
/// The uses a Health data processing consent (purpose 6) can cover, stored in <see cref="GuardianConsent.Scope"/> (blueprint
/// O4, option A). Exactly these codes exist (a fourth, medical photographs, since Phase 2); free text is never a scope. Stored form: distinct codes, ordinal-sorted,
/// joined by ";" (for example "ClinicRecords;EmergencyCard"); null when none. A null scope grants nothing, and a stored code
/// that is not one of these grants nothing either.
/// </summary>
public static class ConsentScopes
{
    /// <summary>The clinic may keep and use the student's health records.</summary>
    public const string ClinicRecords = "ClinicRecords";

    /// <summary>A short safety notice may be shared with the student's teachers and supervising staff.</summary>
    public const string StaffSafetyNotices = "StaffSafetyNotices";

    /// <summary>An emergency card may be printed and carried (trips, activities).</summary>
    public const string EmergencyCard = "EmergencyCard";

    /// <summary>
    /// Phase 2: the clinic may take medical photographs (wounds, injuries) for the student's care. Outside an emergency a photograph
    /// is taken only under this scope; it is never shown in notifications, the ordinary profile or general exports.
    /// </summary>
    public const string MedicalPhotographs = "MedicalPhotographs";

    public const char Separator = ';';

    /// <summary>Every code, in canonical (ordinal) order.</summary>
    public static readonly IReadOnlyList<string> All = new[] { ClinicRecords, EmergencyCard, MedicalPhotographs, StaffSafetyNotices }.Order(StringComparer.Ordinal).ToArray();

    private static readonly HashSet<string> Known = new(All, StringComparer.Ordinal);

    /// <summary>The purpose whose consents carry scope codes.</summary>
    public const ConsentPurpose ScopedPurpose = ConsentPurpose.HealthDataProcessing;

    public static bool IsKnown(string? code) => code is not null && Known.Contains(code);

    /// <summary>
    /// Checks codes chosen on a form and returns their canonical stored form. Unknown codes (any spelling or case other than
    /// the three constants), duplicates and empty values are refused; no codes gives null.
    /// </summary>
    public static ScopeValidation Validate(IEnumerable<string?>? codes)
    {
        var list = (codes ?? []).ToList();
        if (list.Count == 0) return new(true, null, null);
        if (list.Any(string.IsNullOrWhiteSpace)) return new(false, null, "A scope cannot be empty.");
        var unknown = list.Where(c => !IsKnown(c)).ToList();
        if (unknown.Count > 0) return new(false, null, "Choose scopes from the list only.");
        if (list.Distinct(StringComparer.Ordinal).Count() != list.Count) return new(false, null, "Each scope can be chosen once.");
        return new(true, Serialize(list!), null);
    }

    /// <summary>The canonical stored form of known codes: distinct, ordinal-sorted, ";"-joined; null for none. Throws on unknown codes.</summary>
    public static string? Serialize(IEnumerable<string> codes)
    {
        var distinct = codes.Distinct(StringComparer.Ordinal).ToList();
        if (distinct.Any(c => !IsKnown(c))) throw new ArgumentException("Unknown consent scope code.", nameof(codes));
        return distinct.Count == 0 ? null : string.Join(Separator, distinct.Order(StringComparer.Ordinal));
    }

    /// <summary>
    /// Reads a stored scope. Only known codes are returned in <see cref="ParsedScope.Codes"/>; anything else is reported in
    /// <see cref="ParsedScope.Unknown"/> and grants nothing. A null or empty value grants nothing.
    /// </summary>
    public static ParsedScope Parse(string? stored)
    {
        if (string.IsNullOrEmpty(stored)) return ParsedScope.Empty;
        var parts = stored.Split(Separator);
        var codes = parts.Where(IsKnown).Distinct(StringComparer.Ordinal).Order(StringComparer.Ordinal).ToList();
        var unknown = parts.Where(p => !IsKnown(p)).ToList();
        return new ParsedScope(codes, unknown);
    }

    /// <summary>Whether a stored scope explicitly covers <paramref name="code"/> (a known code). Null, empty or unknown: false.</summary>
    public static bool Covers(string? stored, string code) => IsKnown(code) && Parse(stored).Codes.Contains(code, StringComparer.Ordinal);

    public static string Label(string code) => code switch
    {
        ClinicRecords => "Clinic records",
        StaffSafetyNotices => "Staff safety notices",
        EmergencyCard => "Emergency card",
        MedicalPhotographs => "Medical photographs",
        _ => "Not recorded",
    };
}

public sealed record ScopeValidation(bool Valid, string? Canonical, string? Error);

public sealed record ParsedScope(IReadOnlyList<string> Codes, IReadOnlyList<string> Unknown)
{
    public static readonly ParsedScope Empty = new([], []);
    public bool HasUnknown => Unknown.Count > 0;
}

/// <summary>
/// Which module owns each consent purpose: 1–5 Student Affairs, 6–8 Health &amp; Clinic. Each module records, lists and revokes
/// only its own purposes; Student Affairs never shows or changes a health consent. <see cref="ConsentPurpose.Vaccination"/>
/// is reserved: no screen may record it yet.
/// </summary>
public static class ConsentPurposeOwnership
{
    public static ErpModule? OwnerOf(ConsentPurpose purpose) => purpose switch
    {
        ConsentPurpose.PersonalData or ConsentPurpose.Photography or ConsentPurpose.TripsActivities
            or ConsentPurpose.EmergencyMedical or ConsentPurpose.ElectronicCommunication => ErpModule.StudentAffairs,
        ConsentPurpose.HealthDataProcessing or ConsentPurpose.StandingMedication or ConsentPurpose.Vaccination => ErpModule.HealthClinic,
        _ => null,
    };

    public static bool Owns(ErpModule module, ConsentPurpose purpose) => OwnerOf(purpose) == module;

    /// <summary>Purposes a module may record now (reserved purposes excluded).</summary>
    public static bool Recordable(ErpModule module, ConsentPurpose purpose) => Owns(module, purpose) && purpose != ConsentPurpose.Vaccination;

    public static IReadOnlyList<ConsentPurpose> Of(ErpModule module) => Enum.GetValues<ConsentPurpose>().Where(p => Owns(module, p)).ToArray();

    /// <summary>Student Affairs purposes 1–5, in their stored order.</summary>
    public static readonly IReadOnlyList<ConsentPurpose> StudentAffairs = Of(ErpModule.StudentAffairs);

    /// <summary>Health &amp; Clinic purposes 6–8.</summary>
    public static readonly IReadOnlyList<ConsentPurpose> HealthClinic = Of(ErpModule.HealthClinic);
}
