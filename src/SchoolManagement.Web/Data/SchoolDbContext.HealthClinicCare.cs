using Microsoft.EntityFrameworkCore;
using SchoolManagement.Web.Entities;

namespace SchoolManagement.Web.Data;

/// <summary>
/// Health &amp; Clinic, Phase 1d: medication orders, standing orders, the medication administration record (append-only),
/// medication error reports, injury reports and sick-leave certificates. No stock or quantity column exists anywhere (D10,
/// O14). Foreign keys to other modules (students, guardians, staff, floor areas, incidents) are NO ACTION and held by the clinic
/// tables only. Nothing is hard-deleted.
/// </summary>
public partial class SchoolDbContext
{
    public DbSet<MedicationAuthorization> MedicationAuthorizations => Set<MedicationAuthorization>();
    public DbSet<StandingOrder> StandingOrders => Set<StandingOrder>();
    public DbSet<MedicationAdministration> MedicationAdministrations => Set<MedicationAdministration>();
    public DbSet<MedicationErrorReport> MedicationErrorReports => Set<MedicationErrorReport>();
    public DbSet<InjuryReport> InjuryReports => Set<InjuryReport>();
    public DbSet<InjuryWitness> InjuryWitnesses => Set<InjuryWitness>();
    public DbSet<SickLeaveCertificate> SickLeaveCertificates => Set<SickLeaveCertificate>();

    private static void ConfigureHealthClinicCare(ModelBuilder b)
    {
        b.Entity<MedicationAuthorization>(e =>
        {
            e.ToTable("MedicationAuthorizations", t =>
            {
                t.HasCheckConstraint("CK_MedicationAuthorizations_Status", "[Status] BETWEEN 1 AND 4");
                t.HasCheckConstraint("CK_MedicationAuthorizations_Storage", "[Storage] IS NULL OR [Storage] BETWEEN 1 AND 4");
                t.HasCheckConstraint("CK_MedicationAuthorizations_Dates", "[EndDate] >= [StartDate]");
                t.HasCheckConstraint("CK_MedicationAuthorizations_Schedule", "([IsPrn] = 1) OR ([ScheduleTimes] IS NOT NULL)");
                t.HasCheckConstraint("CK_MedicationAuthorizations_Limits",
                    "([MinIntervalMinutes] IS NULL OR [MinIntervalMinutes] BETWEEN 1 AND 1440) AND ([MaxDosesPerDay] IS NULL OR [MaxDosesPerDay] BETWEEN 1 AND 24)");
                // Active only with the prescriber, the guardian's consent and the first label check recorded.
                t.HasCheckConstraint("CK_MedicationAuthorizations_Active",
                    "[Status] <> 2 OR ([PrescriberName] IS NOT NULL AND [ConsentGuardianId] IS NOT NULL AND [ConsentOn] IS NOT NULL AND [OriginalPackageVerified] = 1 AND [LabelCheckedAt] IS NOT NULL AND [AuthorizedAt] IS NOT NULL)");
            });
            e.Property(x => x.DrugName).HasMaxLength(MedicationAuthorization.DrugMaxLength).IsRequired();
            e.Property(x => x.Strength).HasMaxLength(MedicationAuthorization.ShortMaxLength);
            e.Property(x => x.Form).HasMaxLength(MedicationAuthorization.ShortMaxLength).IsRequired();
            e.Property(x => x.Dose).HasMaxLength(MedicationAuthorization.ShortMaxLength).IsRequired();
            e.Property(x => x.Route).HasMaxLength(MedicationAuthorization.ShortMaxLength).IsRequired();
            e.Property(x => x.ScheduleTimes).HasMaxLength(MedicationAuthorization.ScheduleMaxLength);
            e.Property(x => x.PrnIndication).HasMaxLength(4000);
            e.Property(x => x.PrescriberName).HasMaxLength(MedicationAuthorization.NameMaxLength);
            e.Property(x => x.LabelCheckedBy).HasMaxLength(MedicationAuthorization.ActorMaxLength);
            e.Property(x => x.AllergyClass).HasMaxLength(MedicationAuthorization.ShortMaxLength);
            e.Property(x => x.AuthorizedBy).HasMaxLength(MedicationAuthorization.ActorMaxLength);
            e.Property(x => x.StatusReason).HasMaxLength(MedicationAuthorization.ReasonMaxLength);
            e.Property(x => x.CreatedBy).HasMaxLength(MedicationAuthorization.ActorMaxLength);
            e.Property(x => x.UpdatedBy).HasMaxLength(MedicationAuthorization.ActorMaxLength);
            e.Property(x => x.RowVersion).IsRowVersion();
            e.HasIndex(x => x.RecordKey).IsUnique();
            e.HasIndex(x => new { x.StudentId, x.Status });
            e.HasOne(x => x.Student).WithMany().HasForeignKey(x => x.StudentId).OnDelete(DeleteBehavior.NoAction);
            e.HasOne(x => x.ConsentGuardian).WithMany().HasForeignKey(x => x.ConsentGuardianId).OnDelete(DeleteBehavior.NoAction);
            e.HasOne(x => x.PrescriptionFile).WithMany().HasForeignKey(x => x.PrescriptionFileId).OnDelete(DeleteBehavior.NoAction);
            e.HasOne(x => x.ConsentFile).WithMany().HasForeignKey(x => x.ConsentFileId).OnDelete(DeleteBehavior.NoAction);
            e.HasOne(x => x.Medicine).WithMany().HasForeignKey(x => x.MedicineId).OnDelete(DeleteBehavior.NoAction);
        });

        b.Entity<StandingOrder>(e =>
        {
            e.ToTable("StandingOrders", t =>
            {
                t.HasCheckConstraint("CK_StandingOrders_Validity", "[ValidUntil] >= [ValidFrom]");
                t.HasCheckConstraint("CK_StandingOrders_Limits",
                    "([MinIntervalMinutes] IS NULL OR [MinIntervalMinutes] BETWEEN 1 AND 1440) AND ([MaxPerDay] IS NULL OR [MaxPerDay] BETWEEN 1 AND 24)");
                t.HasCheckConstraint("CK_StandingOrders_Revoked", "([RevokedAt] IS NULL AND [RevokedReason] IS NULL) OR ([RevokedAt] IS NOT NULL AND [RevokedReason] IS NOT NULL)");
            });
            e.Property(x => x.DrugName).HasMaxLength(StandingOrder.DrugMaxLength).IsRequired();
            e.Property(x => x.Strength).HasMaxLength(StandingOrder.ShortMaxLength);
            e.Property(x => x.Form).HasMaxLength(StandingOrder.ShortMaxLength).IsRequired();
            e.Property(x => x.Dose).HasMaxLength(StandingOrder.ShortMaxLength).IsRequired();
            e.Property(x => x.Route).HasMaxLength(StandingOrder.ShortMaxLength).IsRequired();
            e.Property(x => x.Indication).HasMaxLength(StandingOrder.IndicationMaxLength).IsRequired();
            e.Property(x => x.AllergyClass).HasMaxLength(StandingOrder.ShortMaxLength);
            e.Property(x => x.ApprovedByName).HasMaxLength(StandingOrder.NameMaxLength).IsRequired();
            e.Property(x => x.RevokedBy).HasMaxLength(StandingOrder.ActorMaxLength);
            e.Property(x => x.RevokedReason).HasMaxLength(StandingOrder.ReasonMaxLength);
            e.Property(x => x.CreatedBy).HasMaxLength(StandingOrder.ActorMaxLength);
            e.Property(x => x.UpdatedBy).HasMaxLength(StandingOrder.ActorMaxLength);
            e.Property(x => x.RowVersion).IsRowVersion();
            e.HasIndex(x => new { x.ValidFrom, x.ValidUntil });
            e.HasOne(x => x.Medicine).WithMany().HasForeignKey(x => x.MedicineId).OnDelete(DeleteBehavior.NoAction);
        });

        b.Entity<MedicationAdministration>(e =>
        {
            e.ToTable("MedicationAdministrations", t =>
            {
                t.HasCheckConstraint("CK_MedicationAdministrations_Outcome", "[Outcome] BETWEEN 1 AND 8");
                // Exactly one basis: an order, a standing order or (Phase 2) a visit's doctor prescription (no free-text medicine).
                t.HasCheckConstraint("CK_MedicationAdministrations_OneBasis",
                    "([AuthorizationId] IS NOT NULL AND [StandingOrderId] IS NULL) OR ([AuthorizationId] IS NULL AND [StandingOrderId] IS NOT NULL) " +
                    // Phase 2: a visit's doctor prescription is its own basis.
                    "OR ([AuthorizationId] IS NULL AND [StandingOrderId] IS NULL AND [ClinicOrderId] IS NOT NULL)");
                t.HasCheckConstraint("CK_MedicationAdministrations_Override", "[Overrides] = 0 OR [OverrideReason] IS NOT NULL");
                t.HasCheckConstraint("CK_MedicationAdministrations_Correction", "([CorrectsId] IS NULL AND [CorrectionReason] IS NULL) OR ([CorrectsId] IS NOT NULL AND [CorrectionReason] IS NOT NULL)");
                t.HasCheckConstraint("CK_MedicationAdministrations_Given", "[Outcome] NOT IN (1, 8) OR [RightsConfirmed] = 31");
                // Phase 1f: a witness is someone other than the giver.
                t.HasCheckConstraint("CK_MedicationAdministrations_Witness", "[WitnessStaffId] IS NULL OR [ByStaffId] IS NULL OR [WitnessStaffId] <> [ByStaffId]");
            });
            e.Property(x => x.DoseGiven).HasMaxLength(MedicationAdministration.DoseMaxLength);
            e.Property(x => x.Note).HasMaxLength(4000);
            e.Property(x => x.OverrideReason).HasMaxLength(MedicationAdministration.ReasonMaxLength);
            e.Property(x => x.OverrideBy).HasMaxLength(MedicationAdministration.ActorMaxLength);
            e.Property(x => x.CorrectionReason).HasMaxLength(MedicationAdministration.ReasonMaxLength);
            e.Property(x => x.By).HasMaxLength(MedicationAdministration.ActorMaxLength);
            e.Property(x => x.WitnessName).HasMaxLength(MedicationAdministration.ActorMaxLength);
            e.HasOne<StaffMember>().WithMany().HasForeignKey(x => x.WitnessStaffId).OnDelete(DeleteBehavior.NoAction);
            e.HasIndex(x => x.RecordKey).IsUnique();
            e.HasIndex(x => x.SubmissionKey).IsUnique();
            e.HasIndex(x => new { x.StudentId, x.GivenAt });
            e.HasIndex(x => x.GivenAt);
            // One record per scheduled dose (corrections are separate rows), and a row is corrected at most once.
            e.HasIndex(x => new { x.AuthorizationId, x.ScheduledFor }).IsUnique()
                .HasFilter("[AuthorizationId] IS NOT NULL AND [ScheduledFor] IS NOT NULL AND [CorrectsId] IS NULL").HasDatabaseName("IX_MedicationAdministrations_OnePerScheduledDose");
            e.HasIndex(x => x.CorrectsId).IsUnique().HasFilter("[CorrectsId] IS NOT NULL");
            e.HasOne(x => x.Student).WithMany().HasForeignKey(x => x.StudentId).OnDelete(DeleteBehavior.NoAction);
            e.HasOne(x => x.Authorization).WithMany().HasForeignKey(x => x.AuthorizationId).OnDelete(DeleteBehavior.NoAction);
            e.HasOne(x => x.StandingOrder).WithMany().HasForeignKey(x => x.StandingOrderId).OnDelete(DeleteBehavior.NoAction);
            e.HasOne(x => x.ClinicVisit).WithMany().HasForeignKey(x => x.ClinicVisitId).OnDelete(DeleteBehavior.NoAction);
            e.HasOne(x => x.Corrects).WithMany().HasForeignKey(x => x.CorrectsId).OnDelete(DeleteBehavior.NoAction);
        });

        b.Entity<MedicationErrorReport>(e =>
        {
            e.ToTable("MedicationErrorReports", t =>
            {
                t.HasCheckConstraint("CK_MedicationErrorReports_Type", "[ErrorType] IN (1, 2, 3, 4, 5, 6, 7, 99)");
                t.HasCheckConstraint("CK_MedicationErrorReports_Status", "[Status] BETWEEN 1 AND 4");
                t.HasCheckConstraint("CK_MedicationErrorReports_Reported", "[ReportedAt] >= [OccurredAt]");
            });
            e.Property(x => x.Number).HasMaxLength(MedicationErrorReport.NumberMaxLength).IsRequired();
            e.Property(x => x.ReportedBy).HasMaxLength(MedicationErrorReport.ActorMaxLength);
            e.Property(x => x.Description).HasMaxLength(8000);
            e.Property(x => x.ImmediateResponse).HasMaxLength(8000);
            e.Property(x => x.FollowUp).HasMaxLength(8000);
            e.Property(x => x.ReviewNote).HasMaxLength(8000);
            e.Property(x => x.DoctorInformedBy).HasMaxLength(MedicationErrorReport.NameMaxLength);
            e.Property(x => x.PrincipalInformedBy).HasMaxLength(MedicationErrorReport.NameMaxLength);
            e.Property(x => x.GuardianInformedBy).HasMaxLength(MedicationErrorReport.NameMaxLength);
            e.Property(x => x.ReviewedBy).HasMaxLength(MedicationErrorReport.ActorMaxLength);
            e.Property(x => x.CreatedBy).HasMaxLength(MedicationErrorReport.ActorMaxLength);
            e.Property(x => x.UpdatedBy).HasMaxLength(MedicationErrorReport.ActorMaxLength);
            e.Property(x => x.RowVersion).IsRowVersion();
            e.HasIndex(x => x.Number).IsUnique();
            e.HasIndex(x => x.RecordKey).IsUnique();
            e.HasIndex(x => x.OccurredAt);
            e.HasIndex(x => x.AdministrationId).IsUnique().HasFilter("[AdministrationId] IS NOT NULL");
            e.HasOne(x => x.Student).WithMany().HasForeignKey(x => x.StudentId).OnDelete(DeleteBehavior.NoAction);
            e.HasOne(x => x.Authorization).WithMany().HasForeignKey(x => x.AuthorizationId).OnDelete(DeleteBehavior.NoAction);
            e.HasOne(x => x.StandingOrder).WithMany().HasForeignKey(x => x.StandingOrderId).OnDelete(DeleteBehavior.NoAction);
            e.HasOne(x => x.Administration).WithMany().HasForeignKey(x => x.AdministrationId).OnDelete(DeleteBehavior.NoAction);
            e.HasOne(x => x.ClinicVisit).WithMany().HasForeignKey(x => x.ClinicVisitId).OnDelete(DeleteBehavior.NoAction);
        });

        b.Entity<InjuryReport>(e =>
        {
            e.ToTable("InjuryReports", t =>
            {
                t.HasCheckConstraint("CK_InjuryReports_Location", "[LocationKind] IN (1, 2, 3, 4, 5, 6, 7, 99)");
                t.HasCheckConstraint("CK_InjuryReports_Type", "[InjuryType] IS NULL OR [InjuryType] IN (1, 2, 3, 4, 5, 6, 7, 8, 9, 99)");
                t.HasCheckConstraint("CK_InjuryReports_Severity", "[Severity] IS NULL OR [Severity] BETWEEN 1 AND 3");
                t.HasCheckConstraint("CK_InjuryReports_Status", "[Status] BETWEEN 1 AND 4");
                t.HasCheckConstraint("CK_InjuryReports_Incident", "([IncidentId] IS NULL AND [IncidentLinkedAt] IS NULL) OR ([IncidentId] IS NOT NULL AND [IncidentLinkedAt] IS NOT NULL)");
            });
            e.Property(x => x.Number).HasMaxLength(InjuryReport.NumberMaxLength).IsRequired();
            e.Property(x => x.LocationText).HasMaxLength(InjuryReport.ShortMaxLength);
            e.Property(x => x.Activity).HasMaxLength(InjuryReport.ShortMaxLength);
            e.Property(x => x.BodyParts).HasMaxLength(4000);
            e.Property(x => x.HowItHappened).HasMaxLength(8000);
            e.Property(x => x.FirstAid).HasMaxLength(8000);
            e.Property(x => x.ReviewNote).HasMaxLength(8000);
            e.Property(x => x.IncidentLinkedBy).HasMaxLength(InjuryReport.ActorMaxLength);
            e.Property(x => x.ReviewedBy).HasMaxLength(InjuryReport.ActorMaxLength);
            e.Property(x => x.CreatedBy).HasMaxLength(InjuryReport.ActorMaxLength);
            e.Property(x => x.UpdatedBy).HasMaxLength(InjuryReport.ActorMaxLength);
            e.Property(x => x.RowVersion).IsRowVersion();
            e.HasIndex(x => x.Number).IsUnique();
            e.HasIndex(x => x.RecordKey).IsUnique();
            e.HasIndex(x => x.OccurredAt);
            e.HasIndex(x => x.ClinicVisitId).IsUnique().HasFilter("[ClinicVisitId] IS NOT NULL");
            e.HasIndex(x => x.IncidentId);
            e.HasOne(x => x.Student).WithMany().HasForeignKey(x => x.StudentId).OnDelete(DeleteBehavior.NoAction);
            e.HasOne(x => x.ClinicVisit).WithMany().HasForeignKey(x => x.ClinicVisitId).OnDelete(DeleteBehavior.NoAction);
            e.HasOne(x => x.FloorArea).WithMany().HasForeignKey(x => x.FloorAreaId).OnDelete(DeleteBehavior.NoAction);
            e.HasOne(x => x.SupervisingStaff).WithMany().HasForeignKey(x => x.SupervisingStaffId).OnDelete(DeleteBehavior.NoAction);
            e.HasOne(x => x.Incident).WithMany().HasForeignKey(x => x.IncidentId).OnDelete(DeleteBehavior.NoAction);
            e.HasMany(x => x.Witnesses).WithOne(x => x.InjuryReport).HasForeignKey(x => x.InjuryReportId).OnDelete(DeleteBehavior.NoAction);
        });

        b.Entity<InjuryWitness>(e =>
        {
            e.ToTable("InjuryWitnesses", t => t.HasCheckConstraint("CK_InjuryWitnesses_Who", "[StaffMemberId] IS NOT NULL OR [Name] IS NOT NULL"));
            e.Property(x => x.Name).HasMaxLength(InjuryWitness.NameMaxLength);
            e.HasOne(x => x.StaffMember).WithMany().HasForeignKey(x => x.StaffMemberId).OnDelete(DeleteBehavior.NoAction);
        });

        b.Entity<SickLeaveCertificate>(e =>
        {
            e.ToTable("SickLeaveCertificates", t =>
            {
                t.HasCheckConstraint("CK_SickLeaveCertificates_Dates", "[ToDate] >= [FromDate]");
                t.HasCheckConstraint("CK_SickLeaveCertificates_Issuer", "[IssuerType] IN (1, 2, 3, 4, 5, 99)");
                t.HasCheckConstraint("CK_SickLeaveCertificates_Channel", "[ReceivedChannel] IN (1, 2, 99)");
                t.HasCheckConstraint("CK_SickLeaveCertificates_Status", "[Status] BETWEEN 1 AND 4");
                t.HasCheckConstraint("CK_SickLeaveCertificates_Decision", "[Status] IN (1, 2) OR [DecisionReason] IS NOT NULL");
            });
            e.Property(x => x.Number).HasMaxLength(SickLeaveCertificate.NumberMaxLength).IsRequired();
            e.Property(x => x.IssuerName).HasMaxLength(SickLeaveCertificate.IssuerMaxLength).IsRequired();
            e.Property(x => x.CertificateNumber).HasMaxLength(SickLeaveCertificate.CertificateNumberMaxLength);
            e.Property(x => x.ReceivedBy).HasMaxLength(SickLeaveCertificate.ActorMaxLength);
            e.Property(x => x.DecisionReason).HasMaxLength(SickLeaveCertificate.ReasonMaxLength);
            e.Property(x => x.ReviewedBy).HasMaxLength(SickLeaveCertificate.ActorMaxLength);
            e.Property(x => x.CreatedBy).HasMaxLength(SickLeaveCertificate.ActorMaxLength);
            e.Property(x => x.UpdatedBy).HasMaxLength(SickLeaveCertificate.ActorMaxLength);
            e.Property(x => x.RowVersion).IsRowVersion();
            e.HasIndex(x => x.Number).IsUnique();
            e.HasIndex(x => x.RecordKey).IsUnique();
            e.HasIndex(x => new { x.StudentId, x.FromDate });
            // The same certificate (issuer's number) cannot be recorded twice for a student while it is live.
            e.HasIndex(x => new { x.StudentId, x.CertificateNumber }).IsUnique()
                .HasFilter("[CertificateNumber] IS NOT NULL AND [Status] IN (1, 2)").HasDatabaseName("IX_SickLeaveCertificates_OneLivePerNumber");
            e.HasOne(x => x.Student).WithMany().HasForeignKey(x => x.StudentId).OnDelete(DeleteBehavior.NoAction);
            e.HasOne(x => x.ClinicVisit).WithMany().HasForeignKey(x => x.ClinicVisitId).OnDelete(DeleteBehavior.NoAction);
            e.HasOne(x => x.File).WithMany().HasForeignKey(x => x.FileId).OnDelete(DeleteBehavior.NoAction);
        });
    }
}
