namespace SchoolManagement.Web.Entities;

/// <summary>
/// One grade of the school structure (Pre-K, KG1, KG2, G1 … G12; see Common/ClassStages) and whether it is open for classes.
/// A grade that is not active is still a recognised grade — it shows, locked, on the Classes pages and the dashboard — but
/// no class can be created in it, or renamed into it, until the school activates it on its grade page (/classes/grades/g11).
/// Activation is never inferred from classes: an active grade may have none. G11 and G12 start inactive.
/// </summary>
public class SchoolGrade : IAuditable
{
    public const int CodeMaxLength = 10;
    public const int ActorMaxLength = 150;

    public int Id { get; set; }

    /// <summary>The grade's key: PREK, KG1, G11 (ClassGrade.Key). Unique.</summary>
    public string Code { get; set; } = "";

    public bool IsActive { get; set; }

    /// <summary>When the school activated the grade; null for grades active from the start.</summary>
    public DateTime? ActivatedAt { get; set; }

    /// <summary>Who activated it (the name shown in the app); null for grades active from the start.</summary>
    public string? ActivatedBy { get; set; }
    public int? ActivatedByStaffId { get; set; }

    public DateTime CreatedAt { get; set; }
    public DateTime UpdatedAt { get; set; }
}
