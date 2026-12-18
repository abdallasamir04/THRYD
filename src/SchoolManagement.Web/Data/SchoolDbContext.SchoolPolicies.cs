using Microsoft.EntityFrameworkCore;
using SchoolManagement.Web.Entities;

namespace SchoolManagement.Web.Data;

/// <summary>
/// School Policies (School Administration). Policies are never deleted (archived instead); a category can be removed only
/// while no policy uses it (Restrict). The responsible staff member is Restrict too: nothing here deletes or cascades into staff.
/// </summary>
public partial class SchoolDbContext
{
    public DbSet<SchoolPolicy> SchoolPolicies => Set<SchoolPolicy>();
    public DbSet<SchoolPolicyCategory> SchoolPolicyCategories => Set<SchoolPolicyCategory>();
    public DbSet<SchoolPolicyAttachment> SchoolPolicyAttachments => Set<SchoolPolicyAttachment>();

    private static void ConfigureSchoolPolicies(ModelBuilder b)
    {
        b.Entity<SchoolPolicyCategory>(e =>
        {
            e.ToTable("SchoolPolicyCategories");
            e.Property(x => x.Name).HasMaxLength(SchoolPolicyCategory.NameMaxLength).IsRequired();
            e.HasIndex(x => x.Name).IsUnique();
        });

        b.Entity<SchoolPolicy>(e =>
        {
            e.ToTable("SchoolPolicies", t =>
            {
                t.HasCheckConstraint("CK_SchoolPolicies_Status", "[Status] BETWEEN 1 AND 3");
                t.HasCheckConstraint("CK_SchoolPolicies_Revision", "[Revision] >= 1");
                t.HasCheckConstraint("CK_SchoolPolicies_ReviewAfterEffective",
                    "[ReviewDate] IS NULL OR [EffectiveDate] IS NULL OR [ReviewDate] >= [EffectiveDate]");
                // A published policy always has the date it applies from.
                t.HasCheckConstraint("CK_SchoolPolicies_PublishedHasEffectiveDate", "[Status] <> 2 OR [EffectiveDate] IS NOT NULL");
            });
            e.Property(x => x.Reference).HasMaxLength(SchoolPolicy.ReferenceMaxLength).IsRequired();
            e.HasIndex(x => x.Reference).IsUnique();
            e.Property(x => x.Title).HasMaxLength(SchoolPolicy.TitleMaxLength).IsRequired();
            e.Property(x => x.Summary).HasMaxLength(SchoolPolicy.SummaryMaxLength).IsRequired();
            e.Property(x => x.Content).HasMaxLength(SchoolPolicy.ContentMaxLength).IsRequired();
            e.Property(x => x.CreatedBy).HasMaxLength(SchoolPolicy.ActorMaxLength);
            e.Property(x => x.UpdatedBy).HasMaxLength(SchoolPolicy.ActorMaxLength);
            e.Property(x => x.PublishedBy).HasMaxLength(SchoolPolicy.ActorMaxLength);
            e.Property(x => x.ArchivedBy).HasMaxLength(SchoolPolicy.ActorMaxLength);
            e.Property(x => x.Revision).HasDefaultValue(1);
            e.Property(x => x.RowVersion).IsRowVersion();
            e.HasOne(x => x.Category).WithMany().HasForeignKey(x => x.CategoryId).OnDelete(DeleteBehavior.Restrict);
            e.HasOne(x => x.ResponsibleStaff).WithMany().HasForeignKey(x => x.ResponsibleStaffId).OnDelete(DeleteBehavior.Restrict);
            e.HasIndex(x => new { x.Status, x.CategoryId });
            e.HasIndex(x => x.UpdatedAt);
        });

        b.Entity<SchoolPolicyAttachment>(e =>
        {
            e.ToTable("SchoolPolicyAttachments", t => t.HasCheckConstraint("CK_SchoolPolicyAttachments_Size", "[SizeBytes] > 0"));
            e.Property(x => x.FileName).HasMaxLength(SchoolPolicyAttachment.FileNameMaxLength).IsRequired();
            e.Property(x => x.Extension).HasMaxLength(SchoolPolicyAttachment.ExtensionMaxLength).IsRequired();
            e.Property(x => x.StoredName).HasMaxLength(SchoolPolicyAttachment.StoredNameLength).IsFixedLength().IsUnicode(false).IsRequired();
            e.HasIndex(x => x.StoredName).IsUnique();
            e.Property(x => x.Sha256).HasMaxLength(SchoolPolicyAttachment.ShaLength).IsFixedLength().IsUnicode(false).IsRequired();
            e.Property(x => x.UploadedBy).HasMaxLength(SchoolPolicyAttachment.ActorMaxLength);
            e.Property(x => x.RemovedBy).HasMaxLength(SchoolPolicyAttachment.ActorMaxLength);
            e.HasOne(x => x.Policy).WithMany(p => p.Attachments).HasForeignKey(x => x.PolicyId).OnDelete(DeleteBehavior.Restrict);
            e.HasIndex(x => new { x.PolicyId, x.RemovedAt });
        });
    }
}
