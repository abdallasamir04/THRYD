using Microsoft.EntityFrameworkCore;
using SchoolManagement.Web.Entities;

namespace SchoolManagement.Web.Data;

/// <summary>
/// Health &amp; Clinic, Phase 1f (owner control): the Super Admin's own explicit clinic permissions and the medicine catalogue.
/// Workflow and feature settings live in AppSettings (no table). Nothing is hard-deleted.
/// </summary>
public partial class SchoolDbContext
{
    public DbSet<ClinicAccountGrant> ClinicAccountGrants => Set<ClinicAccountGrant>();
    public DbSet<ClinicMedicine> ClinicMedicines => Set<ClinicMedicine>();

    private static void ConfigureHealthClinicOwner(ModelBuilder b)
    {
        b.Entity<ClinicAccountGrant>(e =>
        {
            e.ToTable("ClinicAccountGrants", t =>
            {
                t.HasCheckConstraint("CK_ClinicAccountGrants_Permission", "[Permission] BETWEEN 1 AND 99");
                t.HasCheckConstraint("CK_ClinicAccountGrants_Revoked",
                    "([RevokedAt] IS NULL AND [RevokedBy] IS NULL AND [RevokedReason] IS NULL) OR ([RevokedAt] IS NOT NULL AND [RevokedBy] IS NOT NULL AND [RevokedReason] IS NOT NULL)");
            });
            e.Property(x => x.AccountId).HasMaxLength(ClinicAccountGrant.AccountIdMaxLength).IsRequired();
            e.Property(x => x.Reason).HasMaxLength(ClinicAccountGrant.ReasonMaxLength).IsRequired();
            e.Property(x => x.GrantedBy).HasMaxLength(ClinicAccountGrant.ActorMaxLength).IsRequired();
            e.Property(x => x.RevokedBy).HasMaxLength(ClinicAccountGrant.ActorMaxLength);
            e.Property(x => x.RevokedReason).HasMaxLength(ClinicAccountGrant.ReasonMaxLength);
            e.HasOne<AppUser>().WithMany().HasForeignKey(x => x.AccountId).OnDelete(DeleteBehavior.NoAction);
            // One live grant per account and permission.
            e.HasIndex(x => new { x.AccountId, x.Permission }).IsUnique().HasFilter("[RevokedAt] IS NULL")
                .HasDatabaseName("IX_ClinicAccountGrants_OneLive");
            e.HasIndex(x => x.GrantedAt);
        });

        b.Entity<ClinicMedicine>(e =>
        {
            e.ToTable("ClinicMedicines");
            e.Property(x => x.Name).HasMaxLength(ClinicMedicine.NameMaxLength).IsRequired();
            e.Property(x => x.Strength).HasMaxLength(ClinicMedicine.ShortMaxLength);
            e.Property(x => x.Form).HasMaxLength(ClinicMedicine.ShortMaxLength).IsRequired();
            e.Property(x => x.Route).HasMaxLength(ClinicMedicine.ShortMaxLength);
            e.Property(x => x.AllergyClass).HasMaxLength(ClinicMedicine.ShortMaxLength);
            e.Property(x => x.Note).HasMaxLength(ClinicMedicine.NoteMaxLength);
            e.Property(x => x.CreatedBy).HasMaxLength(ClinicMedicine.ActorMaxLength);
            e.Property(x => x.UpdatedBy).HasMaxLength(ClinicMedicine.ActorMaxLength);
            // The same product (name, strength, form) is listed once.
            e.HasIndex(x => new { x.Name, x.Strength, x.Form }).IsUnique().HasDatabaseName("IX_ClinicMedicines_Product");
        });
    }
}
