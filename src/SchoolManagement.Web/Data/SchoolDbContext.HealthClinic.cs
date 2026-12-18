using Microsoft.EntityFrameworkCore;
using SchoolManagement.Web.Entities;

namespace SchoolManagement.Web.Data;

/// <summary>
/// Health &amp; Clinic. Phase 1a (security foundation): break-glass sessions; the access-log columns and the consent purpose,
/// scope and validity columns live with their tables in <c>SchoolDbContext.Erp.cs</c>. Phase 1b: health profiles,
/// conditions, their field history and clinic files (exactly one owner: a student or an admission application). No cascade
/// deletes; nothing is hard-deleted.
/// </summary>
public partial class SchoolDbContext
{
    public DbSet<HealthBreakGlassSession> HealthBreakGlassSessions => Set<HealthBreakGlassSession>();
    public DbSet<StudentHealthProfile> StudentHealthProfiles => Set<StudentHealthProfile>();
    public DbSet<HealthCondition> HealthConditions => Set<HealthCondition>();
    public DbSet<HealthRecordChange> HealthRecordChanges => Set<HealthRecordChange>();
    public DbSet<ClinicFile> ClinicFiles => Set<ClinicFile>();

    private static void ConfigureHealthClinic(ModelBuilder b)
    {
        b.Entity<HealthBreakGlassSession>(e =>
        {
            e.ToTable("HealthBreakGlassSessions", t =>
            {
                t.HasCheckConstraint("CK_HealthBreakGlassSessions_Reason", $"LEN([Reason]) >= {HealthBreakGlassSession.ReasonMinLength}");
                t.HasCheckConstraint("CK_HealthBreakGlassSessions_Acknowledged", "[ReasonAcknowledged] = 1");
                t.HasCheckConstraint("CK_HealthBreakGlassSessions_Expiry", "[ExpiresAt] > [StartedAt]");
                t.HasCheckConstraint("CK_HealthBreakGlassSessions_ReviewStatus", "[ReviewStatus] IN (1, 2)");
                t.HasCheckConstraint("CK_HealthBreakGlassSessions_ReviewOutcome", "[ReviewOutcome] IS NULL OR [ReviewOutcome] BETWEEN 1 AND 3");
                t.HasCheckConstraint("CK_HealthBreakGlassSessions_Reviewed",
                    "[ReviewStatus] = 1 OR ([ReviewOutcome] IS NOT NULL AND [ReviewedAt] IS NOT NULL AND [ReviewedBy] IS NOT NULL)");
            });
            e.Property(x => x.ActorUserAccountId).HasMaxLength(HealthBreakGlassSession.AccountIdMaxLength);
            e.Property(x => x.ActorAccountName).HasMaxLength(HealthBreakGlassSession.ActorMaxLength);
            e.Property(x => x.ActorDisplayName).HasMaxLength(HealthBreakGlassSession.ActorMaxLength);
            e.Property(x => x.Reason).HasMaxLength(HealthBreakGlassSession.ReasonMaxLength);
            e.Property(x => x.EndedBy).HasMaxLength(HealthBreakGlassSession.ActorMaxLength);
            e.Property(x => x.ReviewNote).HasMaxLength(HealthBreakGlassSession.NoteMaxLength);
            e.Property(x => x.ReviewedBy).HasMaxLength(HealthBreakGlassSession.ActorMaxLength);
            e.HasIndex(x => new { x.ActorUserAccountId, x.StudentId, x.EndedAt });
            e.HasIndex(x => new { x.ReviewStatus, x.StartedAt });
            e.HasIndex(x => new { x.StudentId, x.StartedAt });
        });

        // ---------------------------------------------------------------- Phase 1b
        b.Entity<StudentHealthProfile>(e =>
        {
            e.ToTable("StudentHealthProfiles", t =>
            {
                t.HasCheckConstraint("CK_StudentHealthProfiles_BloodGroup", "[BloodGroup] IS NULL OR [BloodGroup] IN (1, 2, 3, 4, 9)");
                t.HasCheckConstraint("CK_StudentHealthProfiles_Rh", "[Rh] IS NULL OR [Rh] IN (1, 2, 9)");
                t.HasCheckConstraint("CK_StudentHealthProfiles_Insurance", "[InsuranceType] IS NULL OR [InsuranceType] IN (1, 2, 3, 4, 9)");
            });
            e.HasKey(x => x.StudentId);
            e.Property(x => x.StudentId).ValueGeneratedNever();
            e.HasOne(x => x.Student).WithMany().HasForeignKey(x => x.StudentId).OnDelete(DeleteBehavior.NoAction);
            e.Property(x => x.FamilyDoctorName).HasMaxLength(StudentHealthProfile.DoctorNameMaxLength);
            e.Property(x => x.FamilyDoctorPhone).HasMaxLength(StudentHealthProfile.PhoneMaxLength);
            e.Property(x => x.InsuranceProvider).HasMaxLength(StudentHealthProfile.ProviderMaxLength);
            e.Property(x => x.InsuranceNumber).HasMaxLength(StudentHealthProfile.InsuranceNumberMaxLength);
            e.Property(x => x.DietaryNotes).HasMaxLength(StudentHealthProfile.DietaryMaxLength);
            e.Property(x => x.LastReviewedBy).HasMaxLength(StudentHealthProfile.ActorMaxLength);
            e.Property(x => x.ArchivedBy).HasMaxLength(StudentHealthProfile.ActorMaxLength);
            e.Property(x => x.CreatedBy).HasMaxLength(StudentHealthProfile.ActorMaxLength);
            e.Property(x => x.UpdatedBy).HasMaxLength(StudentHealthProfile.ActorMaxLength);
            e.Property(x => x.RowVersion).IsRowVersion();
        });

        b.Entity<HealthCondition>(e =>
        {
            e.ToTable("HealthConditions", t =>
            {
                t.HasCheckConstraint("CK_HealthConditions_Category", "[Category] IN (1, 2, 3, 4, 99)");
                t.HasCheckConstraint("CK_HealthConditions_AllergenType", "[AllergenType] IS NULL OR [AllergenType] IN (1, 2, 3, 4, 5, 99)");
                t.HasCheckConstraint("CK_HealthConditions_Severity", "[Severity] BETWEEN 1 AND 4");
                t.HasCheckConstraint("CK_HealthConditions_Source", "[Source] IN (1, 2, 3, 99)");
                t.HasCheckConstraint("CK_HealthConditions_Ended", "([Active] = 1 AND [EndedAt] IS NULL) OR ([Active] = 0 AND [EndedAt] IS NOT NULL)");
                t.HasCheckConstraint("CK_HealthConditions_ShareApproved",
                    "[ShareApprovedAt] IS NULL OR ([ShareWithStaff] = 1 AND [StaffNotice] IS NOT NULL AND [ShareApprovedBy] IS NOT NULL)");
            });
            e.HasOne(x => x.Student).WithMany().HasForeignKey(x => x.StudentId).OnDelete(DeleteBehavior.NoAction);
            e.Property(x => x.Name).HasMaxLength(HealthCondition.NameMaxLength);
            e.Property(x => x.AllergyClass).HasMaxLength(HealthCondition.AllergyClassMaxLength);
            e.Property(x => x.EpinephrineLocation).HasMaxLength(HealthCondition.EpinephrineLocationMaxLength);
            e.Property(x => x.StaffNotice).HasMaxLength(HealthCondition.StaffNoticeMaxLength);
            e.Property(x => x.StaffAction).HasMaxLength(HealthCondition.StaffActionMaxLength);
            e.Property(x => x.ShareApprovedBy).HasMaxLength(HealthCondition.ActorMaxLength);
            e.Property(x => x.EndedReason).HasMaxLength(HealthCondition.EndedReasonMaxLength);
            e.Property(x => x.EndedBy).HasMaxLength(HealthCondition.ActorMaxLength);
            e.Property(x => x.CreatedBy).HasMaxLength(HealthCondition.ActorMaxLength);
            e.Property(x => x.UpdatedBy).HasMaxLength(HealthCondition.ActorMaxLength);
            e.Property(x => x.RowVersion).IsRowVersion();
            e.HasIndex(x => x.RecordKey).IsUnique();
            e.HasIndex(x => new { x.StudentId, x.Active });
            // Staff notice lookups (lists of students): only approved, shared, active notices.
            e.HasIndex(x => new { x.StudentId, x.Severity }).HasFilter("[Active] = 1 AND [ShareWithStaff] = 1 AND [ShareApprovedAt] IS NOT NULL")
                .HasDatabaseName("IX_HealthConditions_SharedNotices");
        });

        b.Entity<HealthRecordChange>(e =>
        {
            e.ToTable("HealthRecordChanges", t => t.HasCheckConstraint("CK_HealthRecordChanges_Kind", "[Kind] BETWEEN 1 AND 5"));
            e.Property(x => x.RecordType).HasMaxLength(HealthRecordChange.RecordTypeMaxLength);
            e.Property(x => x.Field).HasMaxLength(HealthRecordChange.FieldMaxLength);
            e.Property(x => x.ChangedBy).HasMaxLength(HealthRecordChange.ActorMaxLength);
            e.HasIndex(x => x.RecordKey).IsUnique();
            e.HasIndex(x => new { x.StudentId, x.ChangedAt });
            e.HasIndex(x => new { x.RecordType, x.RecordId, x.ChangedAt });
        });

        b.Entity<ClinicFile>(e =>
        {
            e.ToTable("ClinicFiles", t =>
            {
                t.HasCheckConstraint("CK_ClinicFiles_Owner",
                    "([StudentId] IS NOT NULL AND [ApplicationId] IS NULL) OR ([StudentId] IS NULL AND [ApplicationId] IS NOT NULL)");
                t.HasCheckConstraint("CK_ClinicFiles_OwnerType", "[OwnerType] IN (1, 2, 3, 4, 5, 6, 99)");
                t.HasCheckConstraint("CK_ClinicFiles_HealthDocument", "[OwnerType] <> 6 OR [DocumentTypeId] IS NOT NULL");
                t.HasCheckConstraint("CK_ClinicFiles_StoredName", "LEN([StoredName]) = 32 AND [StoredName] NOT LIKE '%[^0-9a-f]%'");
                t.HasCheckConstraint("CK_ClinicFiles_KeyVersion", "[KeyVersion] >= 1");
                t.HasCheckConstraint("CK_ClinicFiles_Size", "[SizeBytes] > 0");
            });
            e.HasOne(x => x.Student).WithMany().HasForeignKey(x => x.StudentId).OnDelete(DeleteBehavior.NoAction);
            e.HasOne(x => x.Application).WithMany().HasForeignKey(x => x.ApplicationId).OnDelete(DeleteBehavior.NoAction);
            e.HasOne(x => x.DocumentType).WithMany().HasForeignKey(x => x.DocumentTypeId).OnDelete(DeleteBehavior.NoAction);
            e.HasOne(x => x.StudentDocument).WithMany().HasForeignKey(x => x.StudentDocumentId).OnDelete(DeleteBehavior.NoAction);
            e.Property(x => x.FileName).HasMaxLength(ClinicFile.FileNameMaxLength);
            e.Property(x => x.Extension).HasMaxLength(10);
            e.Property(x => x.StoredName).HasMaxLength(32).IsUnicode(false);
            e.Property(x => x.Sha256).HasMaxLength(64).IsUnicode(false);
            e.Property(x => x.Note).HasMaxLength(ClinicFile.NoteMaxLength);
            e.Property(x => x.UploadedBy).HasMaxLength(ClinicFile.ActorMaxLength);
            e.Property(x => x.TransferredBy).HasMaxLength(ClinicFile.ActorMaxLength);
            e.Property(x => x.RemovedBy).HasMaxLength(ClinicFile.ActorMaxLength);
            e.Property(x => x.RemovedReason).HasMaxLength(ClinicFile.NoteMaxLength);
            e.HasIndex(x => x.StoredName).IsUnique();
            e.HasIndex(x => x.StudentDocumentId).IsUnique().HasFilter("[StudentDocumentId] IS NOT NULL");
            e.HasIndex(x => new { x.OwnerType, x.OwnerId });
        });

        // ---------------------------------------------------------------- Phase 1c (SchoolDbContext.HealthClinicOperations.cs)
        ConfigureHealthClinicVisits(b);
        // ---------------------------------------------------------------- Phase 1d (SchoolDbContext.HealthClinicCare.cs)
        ConfigureHealthClinicCare(b);
        // ---------------------------------------------------------------- Phase 1f (SchoolDbContext.HealthClinicOwner.cs)
        ConfigureHealthClinicOwner(b);
        ConfigureHealthClinicDay(b);
    }
}
