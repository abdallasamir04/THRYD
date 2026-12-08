using Microsoft.EntityFrameworkCore;
using SchoolManagement.Web.Entities;

namespace SchoolManagement.Web.Data;

/// <summary>Sign-in accounts: one account per staff record (unique, nothing cascades to people) and the account audit trail.</summary>
public partial class SchoolDbContext
{
    private static void ConfigureAccounts(ModelBuilder b)
    {
        b.Entity<AppUser>(e =>
        {
            e.Property(x => x.DisplayName).HasMaxLength(AppUser.DisplayNameMaxLength).IsRequired();
            e.Property(x => x.CreatedBy).HasMaxLength(150);
            e.HasOne(x => x.StaffMember).WithMany().HasForeignKey(x => x.StaffMemberId).OnDelete(DeleteBehavior.Restrict);
            // One account per person (the Super Admin account has no person).
            e.HasIndex(x => x.StaffMemberId).IsUnique().HasFilter("[StaffMemberId] IS NOT NULL").HasDatabaseName("UX_AspNetUsers_StaffMember");
            // One account per e-mail address (Identity's NormalizedEmail index is not unique by default).
            e.HasIndex(x => x.NormalizedEmail).IsUnique().HasFilter("[NormalizedEmail] IS NOT NULL").HasDatabaseName("UX_AspNetUsers_NormalizedEmail");
            // One account per student; an account is a staff account or a student account, never both.
            e.HasOne(x => x.Student).WithMany().HasForeignKey(x => x.StudentId).OnDelete(DeleteBehavior.Restrict);
            e.HasIndex(x => x.StudentId).IsUnique().HasFilter("[StudentId] IS NOT NULL").HasDatabaseName("UX_AspNetUsers_Student");
            e.ToTable("AspNetUsers", t => t.HasCheckConstraint("CK_AspNetUsers_OnePerson", "[StaffMemberId] IS NULL OR [StudentId] IS NULL"));
        });

        b.Entity<CredentialExport>(e =>
        {
            e.ToTable("CredentialExports", t =>
            {
                t.HasCheckConstraint("CK_CredentialExports_Kind", "[Kind] BETWEEN 1 AND 4");
                t.HasCheckConstraint("CK_CredentialExports_Status", "[Status] BETWEEN 1 AND 4");
            });
            e.HasKey(x => x.Id);
            e.Property(x => x.Id).HasMaxLength(CredentialExport.IdLength).IsUnicode(false).ValueGeneratedNever();
            e.Property(x => x.FileName).HasMaxLength(CredentialExport.FileNameMaxLength).IsRequired();
            e.Property(x => x.CreatedByUserId).HasMaxLength(450).IsRequired();
            e.Property(x => x.DeletedByUserId).HasMaxLength(450);
            e.Property(x => x.CreatedByName).HasMaxLength(AppUser.DisplayNameMaxLength);
            e.Property(x => x.DeletedByName).HasMaxLength(AppUser.DisplayNameMaxLength);
            e.HasIndex(x => new { x.Status, x.CreatedAt });
        });

        b.Entity<AccountAuditEvent>(e =>
        {
            e.ToTable("AccountAuditEvents", t => t.HasCheckConstraint("CK_AccountAuditEvents_Action", "[Action] BETWEEN 1 AND 17"));
            foreach (var p in new[] { nameof(AccountAuditEvent.ActorName), nameof(AccountAuditEvent.TargetName), nameof(AccountAuditEvent.OldValue),
                         nameof(AccountAuditEvent.NewValue), nameof(AccountAuditEvent.Detail) })
                e.Property<string?>(p).HasMaxLength(AccountAuditEvent.TextMaxLength);
            e.Property(x => x.ActorUserId).HasMaxLength(450);
            e.Property(x => x.TargetUserId).HasMaxLength(450);
            e.Property(x => x.IpAddress).HasMaxLength(64);
            e.HasIndex(x => x.At);
            e.HasIndex(x => x.TargetUserId);
            e.HasIndex(x => x.TargetStaffMemberId);
            e.HasIndex(x => x.TargetStudentId);
        });
    }
}
