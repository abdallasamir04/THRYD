using Microsoft.EntityFrameworkCore;
using SchoolManagement.Web.Entities;

namespace SchoolManagement.Web.Data;

/// <summary>
/// HR: permission grants, employee documents and requests. Every reference to existing data (staff, positions, duties)
/// is Restrict: nothing in HR can delete or cascade into them. HR rows are never deleted either — grants are revoked,
/// documents replaced or removed, requests withdrawn — so the history stays.
/// </summary>
public partial class SchoolDbContext
{
    public DbSet<HrPermissionGrant> HrPermissionGrants => Set<HrPermissionGrant>();
    public DbSet<StaffDocumentType> StaffDocumentTypes => Set<StaffDocumentType>();
    public DbSet<StaffDocument> StaffDocuments => Set<StaffDocument>();
    public DbSet<StaffDocumentEvent> StaffDocumentEvents => Set<StaffDocumentEvent>();
    public DbSet<HrRequest> HrRequests => Set<HrRequest>();
    public DbSet<HrRequestEvent> HrRequestEvents => Set<HrRequestEvent>();

    private static void ConfigureHr(ModelBuilder b)
    {
        b.Entity<HrPermissionGrant>(e =>
        {
            e.ToTable("HrPermissionGrants", t =>
            {
                t.HasCheckConstraint("CK_HrPermissionGrants_Scope", "[Scope] BETWEEN 1 AND 3");
                // Exactly the field of its kind is set.
                t.HasCheckConstraint("CK_HrPermissionGrants_Grantee",
                    "([GranteeKind] = 1 AND [StaffMemberId] IS NOT NULL AND [StaffPositionId] IS NULL AND [RoleType] IS NULL)"
                    + " OR ([GranteeKind] = 2 AND [StaffPositionId] IS NOT NULL AND [StaffMemberId] IS NULL AND [RoleType] IS NULL)"
                    + " OR ([GranteeKind] = 3 AND [RoleType] IS NOT NULL AND [StaffMemberId] IS NULL AND [StaffPositionId] IS NULL)");
            });
            e.Property(x => x.GrantedBy).HasMaxLength(150);
            e.Property(x => x.RevokedBy).HasMaxLength(150);
            e.HasOne(x => x.StaffMember).WithMany().HasForeignKey(x => x.StaffMemberId).OnDelete(DeleteBehavior.Restrict);
            e.HasOne(x => x.StaffPosition).WithMany().HasForeignKey(x => x.StaffPositionId).OnDelete(DeleteBehavior.Restrict);
            e.HasIndex(x => new { x.Permission, x.RevokedAt });
        });

        b.Entity<StaffDocumentType>(e =>
        {
            e.ToTable("StaffDocumentTypes", t =>
            {
                t.HasCheckConstraint("CK_StaffDocumentTypes_Audience", "[Audience] BETWEEN 0 AND 3");
                // Only the school's nine approved categories (StaffDocumentTypeSeed): none can be added after Criminal Record.
                t.HasCheckConstraint("CK_StaffDocumentTypes_Approved", $"[Id] BETWEEN 1 AND {StaffDocumentTypeSeed.Count}");
            });
            e.Property(x => x.Name).HasMaxLength(StaffDocumentType.NameMaxLength).IsRequired();
            e.Property(x => x.Description).HasMaxLength(StaffDocumentType.DescriptionMaxLength);
            e.Property(x => x.UpdatedBy).HasMaxLength(150);
            e.Property(x => x.IsActive).HasDefaultValue(true);
            e.HasIndex(x => x.Name).IsUnique();
            e.HasData(StaffDocumentTypeSeed.All());
        });

        b.Entity<StaffDocument>(e =>
        {
            e.ToTable("StaffDocuments", t =>
            {
                t.HasCheckConstraint("CK_StaffDocuments_Status", "[Status] BETWEEN 1 AND 3");
                t.HasCheckConstraint("CK_StaffDocuments_Dates", "[ExpiryDate] IS NULL OR [IssueDate] IS NULL OR [ExpiryDate] >= [IssueDate]");
                t.HasCheckConstraint("CK_StaffDocuments_Size", "[SizeBytes] > 0");
            });
            e.Property(x => x.Title).HasMaxLength(StaffDocument.TitleMaxLength);
            e.Property(x => x.DocumentNumber).HasMaxLength(StaffDocument.NumberMaxLength);
            e.Property(x => x.Notes).HasMaxLength(StaffDocument.NotesMaxLength);
            e.Property(x => x.StatusNote).HasMaxLength(StaffDocument.NotesMaxLength);
            e.Property(x => x.StatusBy).HasMaxLength(150);
            e.Property(x => x.FileName).HasMaxLength(StaffDocument.FileNameMaxLength).IsRequired();
            e.Property(x => x.Extension).HasMaxLength(10).IsUnicode(false).IsRequired();
            e.Property(x => x.StoredName).HasMaxLength(32).IsUnicode(false).IsRequired();
            e.Property(x => x.Sha256).HasMaxLength(64).IsUnicode(false).IsRequired();
            e.Property(x => x.UploadedBy).HasMaxLength(150);
            e.Property(x => x.RemovedBy).HasMaxLength(150);
            e.Property(x => x.RemoveReason).HasMaxLength(StaffDocument.NotesMaxLength);
            e.HasOne(x => x.StaffMember).WithMany().HasForeignKey(x => x.StaffMemberId).OnDelete(DeleteBehavior.Restrict);
            e.HasOne(x => x.Type).WithMany().HasForeignKey(x => x.StaffDocumentTypeId).OnDelete(DeleteBehavior.Restrict);
            e.HasOne(x => x.ReplacedBy).WithMany().HasForeignKey(x => x.ReplacedById).OnDelete(DeleteBehavior.Restrict);
            e.HasIndex(x => x.StoredName).IsUnique();
            e.HasIndex(x => new { x.StaffMemberId, x.StaffDocumentTypeId });
            e.HasIndex(x => x.ExpiryDate).HasFilter("[ExpiryDate] IS NOT NULL AND [ReplacedById] IS NULL AND [RemovedAt] IS NULL");
        });

        b.Entity<StaffDocumentEvent>(e =>
        {
            e.ToTable("StaffDocumentEvents");
            e.Property(x => x.Note).HasMaxLength(StaffDocumentEvent.NoteMaxLength);
            e.Property(x => x.Actor).HasMaxLength(150);
            e.HasOne(x => x.Document).WithMany(d => d.Events).HasForeignKey(x => x.StaffDocumentId).OnDelete(DeleteBehavior.Restrict);
            e.HasIndex(x => new { x.StaffDocumentId, x.At });
            e.HasIndex(x => x.At);
        });

        b.Entity<HrRequest>(e =>
        {
            e.ToTable("HrRequests", t =>
            {
                t.HasCheckConstraint("CK_HrRequests_Type", "[Type] BETWEEN 1 AND 7");
                t.HasCheckConstraint("CK_HrRequests_Status", "[Status] BETWEEN 1 AND 5");
            });
            e.Property(x => x.Subject).HasMaxLength(HrRequest.SubjectMaxLength).IsRequired();
            e.Property(x => x.Details).HasMaxLength(HrRequest.DetailsMaxLength);
            e.Property(x => x.DecidedBy).HasMaxLength(150);
            e.Property(x => x.DecisionNote).HasMaxLength(HrRequest.NoteMaxLength);
            e.Property(x => x.CreatedBy).HasMaxLength(150);
            e.HasOne(x => x.StaffMember).WithMany().HasForeignKey(x => x.StaffMemberId).OnDelete(DeleteBehavior.Restrict);
            e.HasOne(x => x.DocumentType).WithMany().HasForeignKey(x => x.StaffDocumentTypeId).OnDelete(DeleteBehavior.Restrict);
            e.HasOne(x => x.DutyAssignment).WithMany().HasForeignKey(x => x.DutyAssignmentId).OnDelete(DeleteBehavior.Restrict);
            e.HasIndex(x => new { x.Status, x.LastSubmittedAt });
            e.HasIndex(x => new { x.StaffMemberId, x.Status });
        });

        b.Entity<HrRequestEvent>(e =>
        {
            e.ToTable("HrRequestEvents");
            e.Property(x => x.Note).HasMaxLength(HrRequest.NoteMaxLength);
            e.Property(x => x.Actor).HasMaxLength(150);
            e.HasOne(x => x.Request).WithMany(r => r.Events).HasForeignKey(x => x.HrRequestId).OnDelete(DeleteBehavior.Restrict);
            e.HasIndex(x => new { x.HrRequestId, x.At });
            e.HasIndex(x => x.At);
        });
    }
}

/// <summary>
/// The school's approved employee document categories: exactly these nine, in this order, Criminal Record last. No other
/// category exists or can be added (CK_StaffDocumentTypes_Approved, and StaffDocumentService refuses new ones); names and
/// order are fixed. Ids keep their meaning from the earlier list where the category is the same document (1 ID, 2 contract,
/// 4 graduation, 7 military, 8 criminal record), so documents never change category. None is marked required: the school
/// decides that on the Document categories page. Expiry is asked for only where documents of the kind carry one.
/// </summary>
public static class StaffDocumentTypeSeed
{
    private static readonly DateTime Seeded = new(2026, 12, 3, 0, 0, 0, DateTimeKind.Utc);

    /// <summary>In display order.</summary>
    public static readonly (int Id, string Name, string Description, bool Expiry)[] Approved =
    [
        (3, "Avatar", "A recent personal photo of the staff member.", false),
        (1, "ID Copy", "A copy of the national ID card or passport.", true),
        (2, "Contract", "The signed employment contract and its renewals.", false),
        (4, "Graduation Certificate", "University degree or graduation certificate.", false),
        (5, "Birth Certificate", "The staff member's birth certificate.", false),
        (7, "Military Certificate", "Military service status certificate, where applicable.", false),
        (6, "Labor Office Notice", "The labor office notice for the staff member.", false),
        (9, "Social Insurance Print", "The social insurance print (insurance record).", false),
        (8, "Criminal Record", "Criminal record (good conduct) certificate.", true),
    ];

    public static int Count => Approved.Length;

    /// <summary>The fixed display order of a category (10, 20 … 90).</summary>
    public static int OrderOf(int id) => (Array.FindIndex(Approved, a => a.Id == id) + 1) * 10;

    public static IEnumerable<StaffDocumentType> All() =>
        Approved.Select((r, i) => new StaffDocumentType
        {
            Id = r.Id,
            Name = r.Name,
            Description = r.Description,
            TracksExpiry = r.Expiry,
            Audience = StaffDocumentAudience.AllStaff,
            SortOrder = (i + 1) * 10,
            IsActive = true,
            CreatedAt = Seeded,
            UpdatedAt = Seeded,
        });
}
