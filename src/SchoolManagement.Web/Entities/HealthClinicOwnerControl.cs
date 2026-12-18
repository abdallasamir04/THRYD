namespace SchoolManagement.Web.Entities;

// Health & Clinic, Phase 1f (owner control, 15 Dec 2026): the Super Admin's own explicit clinical permissions and the school's
// medicine catalogue. Numbers of enums are stored: never reuse one.

/// <summary>
/// An explicit clinic permission that a Super Admin account gave itself on Health &amp; Clinic → Permissions, with a reason and its
/// password re-entered (owner directive of 15 Dec 2026). The Super Admin role alone still opens no clinical record: only these
/// rows do, one permission each. Revoked, never deleted, so the history stays reviewable on the access log page. While real
/// medical data is approved, a grant counts only for an individual Super Admin account (gate G15), because access to real health
/// records must be attributable to one person.
/// </summary>
public class ClinicAccountGrant
{
    public const int AccountIdMaxLength = 450;
    public const int ReasonMaxLength = 300;
    public const int ActorMaxLength = 150;

    public int Id { get; set; }

    /// <summary>The Super Admin account (AspNetUsers.Id) that holds the permission.</summary>
    public string AccountId { get; set; } = "";

    /// <summary>The clinic permission number (<c>ClinicPermission</c>).</summary>
    public int Permission { get; set; }

    public string Reason { get; set; } = "";
    public DateTime GrantedAt { get; set; }
    public string GrantedBy { get; set; } = "";
    public DateTime? RevokedAt { get; set; }
    public string? RevokedBy { get; set; }
    public string? RevokedReason { get; set; }
}

/// <summary>
/// One medicine on the school's approved list (the clinic's catalogue). It names the product only: no dose, protocol or stock
/// (stock belongs to Inventory &amp; Assets, D10). A student's order or a standing order can be chosen from it, which copies its
/// name, strength, form, route and allergy class, and always copies its controlled status. With the "catalogue only" setting, every
/// new order must come from it. Deactivated, never deleted.
/// </summary>
/// <summary>A catalogue category. Numbers are stored.</summary>
public enum MedicineCategory : byte
{
    PainRelief = 1,
    FeverRelief = 2,
    Antibiotic = 3,
    Allergy = 4,
    CoughAndCold = 5,
    Gastrointestinal = 6,
    Topical = 7,
    FirstAidSupply = 8,
    Emergency = 9,
    Other = 99,
}

public class ClinicMedicine : IAuditable
{
    public const int NameMaxLength = 100;
    public const int ShortMaxLength = 50;
    public const int NoteMaxLength = 300;
    public const int ActorMaxLength = 150;

    public int Id { get; set; }
    public string Name { get; set; } = "";
    public string? Strength { get; set; }
    public string Form { get; set; } = "";
    public string? Route { get; set; }
    public string? AllergyClass { get; set; }
    public bool IsControlled { get; set; }
    public bool IsActive { get; set; } = true;
    public string? Note { get; set; }

    // ---- Phase 2: what the school's doctor records about the product. THRYD never fills a dose limit itself: empty means "not set".
    public string? BrandName { get; set; }
    public string? ActiveIngredient { get; set; }
    public MedicineCategory? Category { get; set; }
    public MedicationStorage? Storage { get; set; }
    public bool IsAntibiotic { get; set; }

    /// <summary>The unit the dose limits are in (mg, ml, tablet…).</summary>
    public string? DoseUnit { get; set; }
    public decimal? MaxSingleDose { get; set; }
    public decimal? MaxDailyDose { get; set; }
    public int? MinIntervalMinutes { get; set; }

    /// <summary>Low-stock alert below this balance (in the batches' unit).</summary>
    public decimal? MinimumStock { get; set; }
    public string? CreatedBy { get; set; }
    public string? UpdatedBy { get; set; }
    public DateTime CreatedAt { get; set; }
    public DateTime UpdatedAt { get; set; }
}
