namespace SchoolManagement.Web.Entities;

/// <summary>The review state of a break-glass session. Numbers are stored.</summary>
public enum BreakGlassReviewStatus : byte
{
    Pending = 1,
    Reviewed = 2,
}

/// <summary>What the reviewer concluded about a break-glass session. Numbers are stored.</summary>
public enum BreakGlassReviewOutcome : byte
{
    Justified = 1,
    Questioned = 2,
    ReferredToDpo = 3,
}

/// <summary>
/// An emergency ("break-glass") access to one student's health record by the Super Admin (blueprint D13, O15). The actor is
/// always the authenticated account, never a typed name: its id, name, display name and linked staff record are copied from
/// the sign-in at the start. <see cref="ActorIsIndividual"/> records whether that account was a verified individual Super
/// Admin account (none exists yet: personal Super Admin accounts are separate Accounts work), and such a session is refused
/// while real medical data is approved. Every access during the session is a <see cref="SensitiveAccessLog"/> row carrying
/// <see cref="Id"/>. Never deleted; ended, expired and reviewed sessions stay as evidence. No foreign keys: audit rows stand
/// alone and never block changes to other records.
/// </summary>
public class HealthBreakGlassSession
{
    public const int AccountIdMaxLength = 450;
    public const int ActorMaxLength = 150;
    public const int ReasonMinLength = 20;
    public const int ReasonMaxLength = 500;
    public const int NoteMaxLength = 500;

    public int Id { get; set; }

    /// <summary>The signed-in account (ASP.NET Identity user id).</summary>
    public string ActorUserAccountId { get; set; } = "";
    public string ActorAccountName { get; set; } = "";
    public string? ActorDisplayName { get; set; }
    public int? ActorStaffId { get; set; }

    /// <summary>Whether the account was a verified individual Super Admin account when the session started.</summary>
    public bool ActorIsIndividual { get; set; }

    /// <summary>The one student the session covers.</summary>
    public int StudentId { get; set; }

    public string Reason { get; set; } = "";

    /// <summary>The user confirmed that the access is logged and reviewed (an acknowledgement, not identity).</summary>
    public bool ReasonAcknowledged { get; set; }

    public DateTime StartedAt { get; set; }
    public DateTime ExpiresAt { get; set; }
    public DateTime? EndedAt { get; set; }
    public string? EndedBy { get; set; }

    /// <summary>When the in-app security notice was raised (no clinical detail in it).</summary>
    public DateTime NotificationCreatedAt { get; set; }

    public BreakGlassReviewStatus ReviewStatus { get; set; } = BreakGlassReviewStatus.Pending;
    public BreakGlassReviewOutcome? ReviewOutcome { get; set; }
    public string? ReviewNote { get; set; }
    public string? ReviewedBy { get; set; }
    public int? ReviewedByStaffId { get; set; }
    public DateTime? ReviewedAt { get; set; }

    /// <summary>Usable now: not ended and not past its expiry.</summary>
    public bool IsActiveAt(DateTime utcNow) => EndedAt is null && utcNow < ExpiresAt;
}
