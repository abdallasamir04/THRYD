using Microsoft.EntityFrameworkCore;
using SchoolManagement.Web.Entities;

namespace SchoolManagement.Web.Data;

/// <summary>
/// Health &amp; Clinic, Phase 2 (the clinic day): one clinic, facilities and beds, clinic staff and duty, the visit queue, nurse
/// assessments, doctor consultations and revisions, visit orders, stock, observation, collection and referral, emergencies,
/// guardian notifications, medical photographs and follow-ups. No cascade delete anywhere (clinical history is never removed
/// with a parent); append-only tables have no update path in the services.
/// </summary>
public partial class SchoolDbContext
{
    public DbSet<ClinicProfile> ClinicProfiles => Set<ClinicProfile>();
    public DbSet<ClinicFacility> ClinicFacilities => Set<ClinicFacility>();
    public DbSet<ClinicBed> ClinicBeds => Set<ClinicBed>();
    public DbSet<ClinicStaffProfile> ClinicStaffProfiles => Set<ClinicStaffProfile>();
    public DbSet<ClinicDutyShift> ClinicDutyShifts => Set<ClinicDutyShift>();
    public DbSet<ClinicVisitStepLog> ClinicVisitStepLogs => Set<ClinicVisitStepLog>();
    public DbSet<NurseAssessment> NurseAssessments => Set<NurseAssessment>();
    public DbSet<DoctorConsultation> DoctorConsultations => Set<DoctorConsultation>();
    public DbSet<ConsultationRevision> ConsultationRevisions => Set<ConsultationRevision>();
    public DbSet<ClinicMedicationOrder> ClinicMedicationOrders => Set<ClinicMedicationOrder>();
    public DbSet<ClinicMedicineInteraction> ClinicMedicineInteractions => Set<ClinicMedicineInteraction>();
    public DbSet<ClinicAdverseReaction> ClinicAdverseReactions => Set<ClinicAdverseReaction>();
    public DbSet<ClinicStockBatch> ClinicStockBatches => Set<ClinicStockBatch>();
    public DbSet<ClinicStockTransaction> ClinicStockTransactions => Set<ClinicStockTransaction>();
    public DbSet<ClinicObservationSession> ClinicObservationSessions => Set<ClinicObservationSession>();
    public DbSet<ClinicObservationReading> ClinicObservationReadings => Set<ClinicObservationReading>();
    public DbSet<ClinicGuardianCollection> ClinicGuardianCollections => Set<ClinicGuardianCollection>();
    public DbSet<ClinicHospitalReferral> ClinicHospitalReferrals => Set<ClinicHospitalReferral>();
    public DbSet<ClinicEmergencyAction> ClinicEmergencyActions => Set<ClinicEmergencyAction>();
    public DbSet<ClinicNotificationTemplate> ClinicNotificationTemplates => Set<ClinicNotificationTemplate>();
    public DbSet<GuardianNotification> GuardianNotifications => Set<GuardianNotification>();
    public DbSet<NotificationDeliveryAttempt> NotificationDeliveryAttempts => Set<NotificationDeliveryAttempt>();
    public DbSet<ClinicAttachment> ClinicAttachments => Set<ClinicAttachment>();
    public DbSet<ClinicFollowUp> ClinicFollowUps => Set<ClinicFollowUp>();

    private const int Actor = 150;

    private static void ConfigureHealthClinicDay(ModelBuilder b)
    {
        // ---------------------------------------------------------------- the one clinic
        b.Entity<ClinicProfile>(e =>
        {
            e.ToTable("ClinicProfiles", t =>
            {
                t.HasCheckConstraint("CK_ClinicProfiles_Single", "[Id] = 1");
                t.HasCheckConstraint("CK_ClinicProfiles_Days", "[WorkingDays] BETWEEN 0 AND 127");
                t.HasCheckConstraint("CK_ClinicProfiles_Status", "[StatusOverride] IS NULL OR [StatusOverride] BETWEEN 1 AND 3");
                t.HasCheckConstraint("CK_ClinicProfiles_Hours", "[OpensAt] IS NULL OR [ClosesAt] IS NULL OR [ClosesAt] > [OpensAt]");
                t.HasCheckConstraint("CK_ClinicProfiles_Interval", "[ObservationIntervalMinutes] BETWEEN 1 AND 240");
                t.HasCheckConstraint("CK_ClinicProfiles_WaitAlert", "[WaitingAlertMinutes] BETWEEN 1 AND 480");
                t.HasCheckConstraint("CK_ClinicProfiles_Places", "[WaitingPlaces] IS NULL OR [WaitingPlaces] BETWEEN 0 AND 500");
            });
            e.Property(x => x.Id).ValueGeneratedNever();
            e.Property(x => x.Name).HasMaxLength(ClinicProfile.NameMaxLength).IsRequired();
            e.Property(x => x.Code).HasMaxLength(ClinicProfile.CodeMaxLength);
            e.Property(x => x.Description).HasMaxLength(ClinicProfile.TextMaxLength);
            e.Property(x => x.RoomNote).HasMaxLength(ClinicProfile.ShortMaxLength);
            e.Property(x => x.Phone).HasMaxLength(ClinicProfile.PhoneMaxLength);
            e.Property(x => x.EmergencyContactName).HasMaxLength(ClinicProfile.ShortMaxLength);
            e.Property(x => x.EmergencyContactPhone).HasMaxLength(ClinicProfile.PhoneMaxLength);
            e.Property(x => x.AmbulanceNumber).HasMaxLength(ClinicProfile.PhoneMaxLength);
            e.Property(x => x.NearestHospital).HasMaxLength(ClinicProfile.ShortMaxLength);
            e.Property(x => x.NearestHospitalPhone).HasMaxLength(ClinicProfile.PhoneMaxLength);
            e.Property(x => x.EmergencyProcedure).HasMaxLength(4000);
            e.Property(x => x.StatusNote).HasMaxLength(ClinicProfile.ShortMaxLength);
            e.Property(x => x.CreatedBy).HasMaxLength(Actor);
            e.Property(x => x.UpdatedBy).HasMaxLength(Actor);
            e.Property(x => x.RowVersion).IsRowVersion();
        });

        b.Entity<ClinicFacility>(e =>
        {
            e.ToTable("ClinicFacilities", t =>
            {
                t.HasCheckConstraint("CK_ClinicFacilities_Kind", "[Kind] BETWEEN 1 AND 16 OR [Kind] = 99");
                t.HasCheckConstraint("CK_ClinicFacilities_Condition", "[Condition] BETWEEN 1 AND 3");
                t.HasCheckConstraint("CK_ClinicFacilities_Quantity", "[Quantity] BETWEEN 0 AND 10000");
            });
            e.Property(x => x.Name).HasMaxLength(ClinicFacility.NameMaxLength).IsRequired();
            e.Property(x => x.Notes).HasMaxLength(ClinicFacility.NoteMaxLength);
            e.Property(x => x.ArchivedBy).HasMaxLength(Actor);
            e.Property(x => x.CreatedBy).HasMaxLength(Actor);
            e.Property(x => x.UpdatedBy).HasMaxLength(Actor);
            e.Property(x => x.RowVersion).IsRowVersion();
            e.HasIndex(x => x.Name).IsUnique().HasFilter("[ArchivedAt] IS NULL").HasDatabaseName("IX_ClinicFacilities_LiveName");
        });

        b.Entity<ClinicBed>(e =>
        {
            e.ToTable("ClinicBeds", t => t.HasCheckConstraint("CK_ClinicBeds_Status", "[Status] BETWEEN 1 AND 4"));
            e.Property(x => x.Label).HasMaxLength(ClinicBed.LabelMaxLength).IsRequired();
            e.Property(x => x.Notes).HasMaxLength(ClinicBed.NoteMaxLength);
            e.Property(x => x.LastCleanedBy).HasMaxLength(Actor);
            e.Property(x => x.CreatedBy).HasMaxLength(Actor);
            e.Property(x => x.UpdatedBy).HasMaxLength(Actor);
            e.Property(x => x.RowVersion).IsRowVersion();
            e.HasIndex(x => x.Label).IsUnique().HasFilter("[ArchivedAt] IS NULL").HasDatabaseName("IX_ClinicBeds_LiveLabel");
        });

        // ---------------------------------------------------------------- staff and duty
        b.Entity<ClinicStaffProfile>(e =>
        {
            e.ToTable("ClinicStaffProfiles", t =>
            {
                t.HasCheckConstraint("CK_ClinicStaffProfiles_Role", "[Role] BETWEEN 1 AND 5");
                t.HasCheckConstraint("CK_ClinicStaffProfiles_Verification", "[Verification] BETWEEN 1 AND 3");
                // Verified or rejected only with who and when.
                t.HasCheckConstraint("CK_ClinicStaffProfiles_Verified", "[Verification] = 1 OR ([VerifiedAt] IS NOT NULL AND [VerifiedBy] IS NOT NULL)");
                t.HasCheckConstraint("CK_ClinicStaffProfiles_VerifiedHasLicence", "[Verification] <> 2 OR [LicenseNumber] IS NOT NULL");
            });
            e.Property(x => x.Qualification).HasMaxLength(ClinicStaffProfile.TextMaxLength);
            e.Property(x => x.Specialty).HasMaxLength(ClinicStaffProfile.TextMaxLength);
            e.Property(x => x.LicenseNumber).HasMaxLength(60);
            e.Property(x => x.LicenseIssuer).HasMaxLength(ClinicStaffProfile.TextMaxLength);
            e.Property(x => x.VerifiedBy).HasMaxLength(Actor);
            e.Property(x => x.VerificationNote).HasMaxLength(ClinicStaffProfile.NoteMaxLength);
            e.Property(x => x.CreatedBy).HasMaxLength(Actor);
            e.Property(x => x.UpdatedBy).HasMaxLength(Actor);
            e.Property(x => x.RowVersion).IsRowVersion();
            e.HasOne(x => x.StaffMember).WithMany().HasForeignKey(x => x.StaffMemberId).OnDelete(DeleteBehavior.NoAction);
            e.HasIndex(x => x.StaffMemberId).IsUnique();
        });

        b.Entity<ClinicDutyShift>(e =>
        {
            e.ToTable("ClinicDutyShifts", t =>
            {
                t.HasCheckConstraint("CK_ClinicDutyShifts_Status", "[Status] BETWEEN 1 AND 3");
                t.HasCheckConstraint("CK_ClinicDutyShifts_Times", "[EndsAt] > [StartsAt]");
                t.HasCheckConstraint("CK_ClinicDutyShifts_Out", "[CheckedOutAt] IS NULL OR ([CheckedInAt] IS NOT NULL AND [CheckedOutAt] >= [CheckedInAt])");
                t.HasCheckConstraint("CK_ClinicDutyShifts_Absent", "[Status] <> 2 OR ([AbsenceReason] IS NOT NULL AND [CheckedInAt] IS NULL)");
                t.HasCheckConstraint("CK_ClinicDutyShifts_NotSelf", "[ReplacesShiftId] IS NULL OR [ReplacesShiftId] <> [Id]");
            });
            e.Property(x => x.AbsenceReason).HasMaxLength(ClinicDutyShift.NoteMaxLength);
            e.Property(x => x.Note).HasMaxLength(ClinicDutyShift.NoteMaxLength);
            e.Property(x => x.CheckedInBy).HasMaxLength(Actor);
            e.Property(x => x.CheckedOutBy).HasMaxLength(Actor);
            e.Property(x => x.CreatedBy).HasMaxLength(Actor);
            e.Property(x => x.UpdatedBy).HasMaxLength(Actor);
            e.Property(x => x.RowVersion).IsRowVersion();
            e.HasOne(x => x.StaffProfile).WithMany().HasForeignKey(x => x.StaffProfileId).OnDelete(DeleteBehavior.NoAction);
            e.HasOne(x => x.ReplacesShift).WithMany().HasForeignKey(x => x.ReplacesShiftId).OnDelete(DeleteBehavior.NoAction);
            e.HasIndex(x => new { x.Date, x.StaffProfileId });
            // A person is checked in to at most one shift at a time.
            e.HasIndex(x => x.StaffProfileId).IsUnique().HasFilter("[CheckedInAt] IS NOT NULL AND [CheckedOutAt] IS NULL")
                .HasDatabaseName("IX_ClinicDutyShifts_OneOpenCheckIn");
            e.HasIndex(x => x.ReplacesShiftId).IsUnique().HasFilter("[ReplacesShiftId] IS NOT NULL AND [Status] <> 3")
                .HasDatabaseName("IX_ClinicDutyShifts_OneReplacement");
        });

        // ---------------------------------------------------------------- queue
        b.Entity<ClinicVisitStepLog>(e =>
        {
            e.ToTable("ClinicVisitStepLogs", t => t.HasCheckConstraint("CK_ClinicVisitStepLogs_Kind", "[Kind] BETWEEN 1 AND 4"));
            e.Property(x => x.Reason).HasMaxLength(ClinicVisitStepLog.ReasonMaxLength);
            e.Property(x => x.By).HasMaxLength(Actor);
            e.HasOne(x => x.Visit).WithMany().HasForeignKey(x => x.VisitId).OnDelete(DeleteBehavior.NoAction);
            e.HasOne<Student>().WithMany().HasForeignKey(x => x.StudentId).OnDelete(DeleteBehavior.NoAction);
            e.HasIndex(x => new { x.VisitId, x.At });
            e.HasIndex(x => x.At);
        });

        // ---------------------------------------------------------------- assessment and consultation
        b.Entity<NurseAssessment>(e =>
        {
            e.ToTable("NurseAssessments", t =>
            {
                t.HasCheckConstraint("CK_NurseAssessments_Avpu", "[Avpu] IS NULL OR [Avpu] BETWEEN 1 AND 4");
                t.HasCheckConstraint("CK_NurseAssessments_Urgency", "[Urgency] BETWEEN 1 AND 4");
                t.HasCheckConstraint("CK_NurseAssessments_Decision", "[Decision] BETWEEN 1 AND 6");
            });
            e.Property(x => x.By).HasMaxLength(Actor);
            e.HasOne(x => x.Visit).WithMany().HasForeignKey(x => x.VisitId).OnDelete(DeleteBehavior.NoAction);
            e.HasOne(x => x.VitalSign).WithMany().HasForeignKey(x => x.VitalSignId).OnDelete(DeleteBehavior.NoAction);
            e.HasOne<Student>().WithMany().HasForeignKey(x => x.StudentId).OnDelete(DeleteBehavior.NoAction);
            e.HasIndex(x => x.RecordKey).IsUnique();
            e.HasIndex(x => new { x.VisitId, x.AssessedAt });
            e.HasIndex(x => new { x.StudentId, x.AssessedAt });
        });

        b.Entity<DoctorConsultation>(e =>
        {
            e.ToTable("DoctorConsultations", t =>
            {
                t.HasCheckConstraint("CK_DoctorConsultations_Status", "[Status] BETWEEN 1 AND 2");
                t.HasCheckConstraint("CK_DoctorConsultations_Final", "([Status] = 1 AND [FinalizedAt] IS NULL AND [Revision] = 0) OR ([Status] = 2 AND [FinalizedAt] IS NOT NULL AND [Revision] >= 1)");
                t.HasCheckConstraint("CK_DoctorConsultations_Referral", "[Referral] IS NULL OR [Referral] IN (1, 2, 3, 4, 99)");
            });
            e.Property(x => x.DoctorName).HasMaxLength(Actor);
            e.Property(x => x.CreatedBy).HasMaxLength(Actor);
            e.Property(x => x.UpdatedBy).HasMaxLength(Actor);
            e.Property(x => x.RowVersion).IsRowVersion();
            e.HasOne(x => x.Visit).WithMany().HasForeignKey(x => x.VisitId).OnDelete(DeleteBehavior.NoAction);
            e.HasOne<Student>().WithMany().HasForeignKey(x => x.StudentId).OnDelete(DeleteBehavior.NoAction);
            e.HasIndex(x => x.RecordKey).IsUnique();
            e.HasIndex(x => x.VisitId).IsUnique();
            e.HasIndex(x => new { x.StudentId, x.StartedAt });
        });

        b.Entity<ConsultationRevision>(e =>
        {
            e.ToTable("ConsultationRevisions", t => t.HasCheckConstraint("CK_ConsultationRevisions_Reason", "[Revision] = 1 OR [Reason] IS NOT NULL"));
            e.Property(x => x.Snapshot).IsRequired();
            e.Property(x => x.ChangedFields).HasMaxLength(ConsultationRevision.FieldsMaxLength);
            e.Property(x => x.By).HasMaxLength(Actor);
            e.HasOne(x => x.Consultation).WithMany().HasForeignKey(x => x.ConsultationId).OnDelete(DeleteBehavior.NoAction);
            e.HasIndex(x => x.RecordKey).IsUnique();
            e.HasIndex(x => new { x.ConsultationId, x.Revision }).IsUnique();
        });

        // ---------------------------------------------------------------- orders, reactions, interactions
        b.Entity<ClinicMedicationOrder>(e =>
        {
            e.ToTable("ClinicMedicationOrders", t =>
            {
                t.HasCheckConstraint("CK_ClinicMedicationOrders_Basis", "[Basis] BETWEEN 1 AND 3");
                t.HasCheckConstraint("CK_ClinicMedicationOrders_Status", "[Status] BETWEEN 1 AND 3");
                t.HasCheckConstraint("CK_ClinicMedicationOrders_Dose", "[DoseAmount] > 0");
                // The basis names exactly what authorizes it.
                t.HasCheckConstraint("CK_ClinicMedicationOrders_BasisLink",
                    "([Basis] = 1 AND [StandingOrderId] IS NULL AND [AuthorizationId] IS NULL AND [PrescriberStaffId] IS NOT NULL) " +
                    "OR ([Basis] = 2 AND [StandingOrderId] IS NOT NULL AND [AuthorizationId] IS NULL) " +
                    "OR ([Basis] = 3 AND [AuthorizationId] IS NOT NULL AND [StandingOrderId] IS NULL)");
                t.HasCheckConstraint("CK_ClinicMedicationOrders_Override", "[AllergyOverridden] = 0 OR [OverrideReason] IS NOT NULL");
                t.HasCheckConstraint("CK_ClinicMedicationOrders_Ended", "[Status] = 1 OR [EndedAt] IS NOT NULL");
            });
            e.Property(x => x.DoseAmount).HasPrecision(10, 3);
            e.Property(x => x.DoseUnit).HasMaxLength(ClinicMedicationOrder.UnitMaxLength).IsRequired();
            e.Property(x => x.Route).HasMaxLength(ClinicMedicine.ShortMaxLength).IsRequired();
            e.Property(x => x.Frequency).HasMaxLength(ClinicMedicationOrder.TextMaxLength);
            e.Property(x => x.Duration).HasMaxLength(ClinicMedicationOrder.TextMaxLength);
            e.Property(x => x.PrescriberName).HasMaxLength(Actor).IsRequired();
            e.Property(x => x.EndedBy).HasMaxLength(Actor);
            e.Property(x => x.EndedReason).HasMaxLength(ClinicMedicationOrder.ReasonMaxLength);
            e.Property(x => x.CreatedBy).HasMaxLength(Actor);
            e.Property(x => x.UpdatedBy).HasMaxLength(Actor);
            e.Property(x => x.RowVersion).IsRowVersion();
            e.HasOne(x => x.Student).WithMany().HasForeignKey(x => x.StudentId).OnDelete(DeleteBehavior.NoAction);
            e.HasOne(x => x.Visit).WithMany().HasForeignKey(x => x.VisitId).OnDelete(DeleteBehavior.NoAction);
            e.HasOne(x => x.Medicine).WithMany().HasForeignKey(x => x.MedicineId).OnDelete(DeleteBehavior.NoAction);
            e.HasOne(x => x.StandingOrder).WithMany().HasForeignKey(x => x.StandingOrderId).OnDelete(DeleteBehavior.NoAction);
            e.HasOne(x => x.Authorization).WithMany().HasForeignKey(x => x.AuthorizationId).OnDelete(DeleteBehavior.NoAction);
            e.HasOne(x => x.PrescriptionFile).WithMany().HasForeignKey(x => x.PrescriptionFileId).OnDelete(DeleteBehavior.NoAction);
            e.HasIndex(x => x.RecordKey).IsUnique();
            e.HasIndex(x => new { x.VisitId, x.Status });
            e.HasIndex(x => new { x.StudentId, x.OrderedAt });
        });

        b.Entity<ClinicMedicineInteraction>(e =>
        {
            e.ToTable("ClinicMedicineInteractions", t => t.HasCheckConstraint("CK_ClinicMedicineInteractions_Order", "[IngredientA] < [IngredientB]"));
            e.Property(x => x.IngredientA).HasMaxLength(ClinicMedicineInteraction.IngredientMaxLength).IsRequired();
            e.Property(x => x.IngredientB).HasMaxLength(ClinicMedicineInteraction.IngredientMaxLength).IsRequired();
            e.Property(x => x.Note).HasMaxLength(ClinicMedicineInteraction.NoteMaxLength);
            e.Property(x => x.CreatedBy).HasMaxLength(Actor);
            e.Property(x => x.UpdatedBy).HasMaxLength(Actor);
            e.HasIndex(x => new { x.IngredientA, x.IngredientB }).IsUnique();
        });

        b.Entity<ClinicAdverseReaction>(e =>
        {
            e.ToTable("ClinicAdverseReactions", t => t.HasCheckConstraint("CK_ClinicAdverseReactions_Severity", "[Severity] BETWEEN 1 AND 3"));
            e.Property(x => x.DoctorInformedBy).HasMaxLength(Actor);
            e.Property(x => x.By).HasMaxLength(Actor);
            e.Property(x => x.CreatedBy).HasMaxLength(Actor);
            e.Property(x => x.UpdatedBy).HasMaxLength(Actor);
            e.HasOne(x => x.Visit).WithMany().HasForeignKey(x => x.VisitId).OnDelete(DeleteBehavior.NoAction);
            e.HasOne(x => x.Administration).WithMany().HasForeignKey(x => x.AdministrationId).OnDelete(DeleteBehavior.NoAction);
            e.HasOne<Student>().WithMany().HasForeignKey(x => x.StudentId).OnDelete(DeleteBehavior.NoAction);
            e.HasOne<ClinicMedicationOrder>().WithMany().HasForeignKey(x => x.OrderId).OnDelete(DeleteBehavior.NoAction);
            e.HasOne<ClinicFollowUp>().WithMany().HasForeignKey(x => x.FollowUpId).OnDelete(DeleteBehavior.NoAction);
            e.HasIndex(x => x.RecordKey).IsUnique();
            e.HasIndex(x => new { x.StudentId, x.ObservedAt });
        });

        // ---------------------------------------------------------------- stock
        b.Entity<ClinicStockBatch>(e =>
        {
            e.ToTable("ClinicStockBatches", t =>
            {
                t.HasCheckConstraint("CK_ClinicStockBatches_Balance", "[Balance] >= 0");
                t.HasCheckConstraint("CK_ClinicStockBatches_Received", "[ReceivedQuantity] > 0");
            });
            e.Property(x => x.BatchNumber).HasMaxLength(ClinicStockBatch.BatchMaxLength).IsRequired();
            e.Property(x => x.Unit).HasMaxLength(ClinicMedicationOrder.UnitMaxLength).IsRequired();
            e.Property(x => x.Supplier).HasMaxLength(ClinicStockBatch.TextMaxLength);
            e.Property(x => x.StorageLocation).HasMaxLength(ClinicStockBatch.TextMaxLength);
            e.Property(x => x.ReceivedQuantity).HasPrecision(12, 3);
            e.Property(x => x.Balance).HasPrecision(12, 3);
            e.Property(x => x.CreatedBy).HasMaxLength(Actor);
            e.Property(x => x.UpdatedBy).HasMaxLength(Actor);
            e.Property(x => x.RowVersion).IsRowVersion();
            e.HasOne(x => x.Medicine).WithMany().HasForeignKey(x => x.MedicineId).OnDelete(DeleteBehavior.NoAction);
            e.HasIndex(x => new { x.MedicineId, x.BatchNumber }).IsUnique();
            e.HasIndex(x => new { x.MedicineId, x.ExpiresOn });
        });

        b.Entity<ClinicStockTransaction>(e =>
        {
            e.ToTable("ClinicStockTransactions", t =>
            {
                t.HasCheckConstraint("CK_ClinicStockTransactions_Kind", "[Kind] BETWEEN 1 AND 7");
                t.HasCheckConstraint("CK_ClinicStockTransactions_NonZero", "[Quantity] <> 0");
                t.HasCheckConstraint("CK_ClinicStockTransactions_BalanceAfter", "[BalanceAfter] >= 0");
                t.HasCheckConstraint("CK_ClinicStockTransactions_Sign",
                    "([Kind] = 1 AND [Quantity] > 0) OR ([Kind] IN (2, 4, 5) AND [Quantity] < 0) OR [Kind] IN (3, 6, 7)");
                t.HasCheckConstraint("CK_ClinicStockTransactions_Reversal", "([Kind] = 6 AND [ReversesId] IS NOT NULL) OR ([Kind] <> 6 AND [ReversesId] IS NULL)");
                t.HasCheckConstraint("CK_ClinicStockTransactions_Reason", "[Kind] IN (1, 2) OR [Reason] IS NOT NULL");
            });
            e.Property(x => x.Quantity).HasPrecision(12, 3);
            e.Property(x => x.BalanceAfter).HasPrecision(12, 3);
            e.Property(x => x.Reason).HasMaxLength(ClinicStockTransaction.ReasonMaxLength);
            e.Property(x => x.By).HasMaxLength(Actor);
            e.HasOne(x => x.Batch).WithMany().HasForeignKey(x => x.BatchId).OnDelete(DeleteBehavior.NoAction);
            e.HasOne<ClinicMedicine>().WithMany().HasForeignKey(x => x.MedicineId).OnDelete(DeleteBehavior.NoAction);
            e.HasOne<MedicationAdministration>().WithMany().HasForeignKey(x => x.AdministrationId).OnDelete(DeleteBehavior.NoAction);
            e.HasOne<ClinicStockTransaction>().WithMany().HasForeignKey(x => x.ReversesId).OnDelete(DeleteBehavior.NoAction);
            e.HasIndex(x => new { x.BatchId, x.At });
            e.HasIndex(x => new { x.MedicineId, x.At });
            // One issue per dose (no double deduction), one reversal per transaction.
            e.HasIndex(x => x.AdministrationId).IsUnique().HasFilter("[AdministrationId] IS NOT NULL AND [Kind] = 2")
                .HasDatabaseName("IX_ClinicStockTransactions_OneIssuePerDose");
            e.HasIndex(x => x.ReversesId).IsUnique().HasFilter("[ReversesId] IS NOT NULL");
        });

        // ---------------------------------------------------------------- observation
        b.Entity<ClinicObservationSession>(e =>
        {
            e.ToTable("ClinicObservationSessions", t =>
            {
                t.HasCheckConstraint("CK_ClinicObservationSessions_Interval", "[IntervalMinutes] BETWEEN 1 AND 240");
                t.HasCheckConstraint("CK_ClinicObservationSessions_Decision", "[Decision] IS NULL OR [Decision] BETWEEN 1 AND 5");
                t.HasCheckConstraint("CK_ClinicObservationSessions_Ended", "([EndedAt] IS NULL AND [Decision] IS NULL) OR ([EndedAt] IS NOT NULL AND [Decision] IS NOT NULL AND [EndedAt] >= [StartedAt])");
            });
            e.Property(x => x.ResponsibleName).HasMaxLength(Actor).IsRequired();
            e.Property(x => x.CreatedBy).HasMaxLength(Actor);
            e.Property(x => x.UpdatedBy).HasMaxLength(Actor);
            e.Property(x => x.RowVersion).IsRowVersion();
            e.HasOne(x => x.Visit).WithMany().HasForeignKey(x => x.VisitId).OnDelete(DeleteBehavior.NoAction);
            e.HasOne(x => x.Bed).WithMany().HasForeignKey(x => x.BedId).OnDelete(DeleteBehavior.NoAction);
            e.HasOne<Student>().WithMany().HasForeignKey(x => x.StudentId).OnDelete(DeleteBehavior.NoAction);
            e.HasIndex(x => x.RecordKey).IsUnique();
            // One student per bed and one bed per visit at a time.
            e.HasIndex(x => x.BedId).IsUnique().HasFilter("[EndedAt] IS NULL").HasDatabaseName("IX_ClinicObservationSessions_OneOpenPerBed");
            e.HasIndex(x => x.VisitId).IsUnique().HasFilter("[EndedAt] IS NULL").HasDatabaseName("IX_ClinicObservationSessions_OneOpenPerVisit");
            e.HasIndex(x => x.StartedAt);
        });

        b.Entity<ClinicObservationReading>(e =>
        {
            e.ToTable("ClinicObservationReadings", t => t.HasCheckConstraint("CK_ClinicObservationReadings_Trend", "[Trend] BETWEEN 1 AND 3"));
            e.Property(x => x.By).HasMaxLength(Actor);
            e.HasOne(x => x.Session).WithMany().HasForeignKey(x => x.SessionId).OnDelete(DeleteBehavior.NoAction);
            e.HasOne<ClinicVisit>().WithMany().HasForeignKey(x => x.VisitId).OnDelete(DeleteBehavior.NoAction);
            e.HasOne<ClinicVitalSign>().WithMany().HasForeignKey(x => x.VitalSignId).OnDelete(DeleteBehavior.NoAction);
            e.HasIndex(x => x.RecordKey).IsUnique();
            e.HasIndex(x => new { x.SessionId, x.At });
        });

        // ---------------------------------------------------------------- discharge
        b.Entity<ClinicGuardianCollection>(e =>
        {
            e.ToTable("ClinicGuardianCollections", t => t.HasCheckConstraint("CK_ClinicGuardianCollections_Arrival", "[ArrivedAt] IS NULL OR [ArrivedPersonName] IS NOT NULL"));
            e.Property(x => x.Reason).HasMaxLength(ClinicGuardianCollection.TextMaxLength).IsRequired();
            e.Property(x => x.ArrivedPersonName).HasMaxLength(Actor);
            e.Property(x => x.CreatedBy).HasMaxLength(Actor);
            e.Property(x => x.UpdatedBy).HasMaxLength(Actor);
            e.Property(x => x.RowVersion).IsRowVersion();
            e.HasOne(x => x.Visit).WithMany().HasForeignKey(x => x.VisitId).OnDelete(DeleteBehavior.NoAction);
            e.HasOne(x => x.Guardian).WithMany().HasForeignKey(x => x.GuardianId).OnDelete(DeleteBehavior.NoAction);
            e.HasOne<Student>().WithMany().HasForeignKey(x => x.StudentId).OnDelete(DeleteBehavior.NoAction);
            e.HasIndex(x => x.VisitId).IsUnique();
        });

        b.Entity<ClinicHospitalReferral>(e =>
        {
            e.ToTable("ClinicHospitalReferrals", t =>
            {
                t.HasCheckConstraint("CK_ClinicHospitalReferrals_Transport", "[Transport] IN (1, 2, 3, 99)");
                t.HasCheckConstraint("CK_ClinicHospitalReferrals_Status", "[Status] BETWEEN 1 AND 3");
                // A departure is a confirmed fact, never implied by the recommendation.
                t.HasCheckConstraint("CK_ClinicHospitalReferrals_Departed", "([Status] = 2 AND [DepartedAt] IS NOT NULL AND [DepartedConfirmedBy] IS NOT NULL) OR ([Status] <> 2 AND [DepartedAt] IS NULL)");
                t.HasCheckConstraint("CK_ClinicHospitalReferrals_Cancelled", "[Status] <> 3 OR [CancelledReason] IS NOT NULL");
            });
            e.Property(x => x.Destination).HasMaxLength(ClinicHospitalReferral.ShortMaxLength).IsRequired();
            e.Property(x => x.DestinationPhone).HasMaxLength(ClinicHospitalReferral.PhoneMaxLength);
            e.Property(x => x.ClinicianName).HasMaxLength(Actor).IsRequired();
            e.Property(x => x.EscortName).HasMaxLength(Actor);
            e.Property(x => x.GuardianResponse).HasMaxLength(ClinicHospitalReferral.ShortMaxLength);
            e.Property(x => x.DepartedConfirmedBy).HasMaxLength(Actor);
            e.Property(x => x.CancelledReason).HasMaxLength(300);
            e.Property(x => x.CreatedBy).HasMaxLength(Actor);
            e.Property(x => x.UpdatedBy).HasMaxLength(Actor);
            e.Property(x => x.RowVersion).IsRowVersion();
            e.HasOne(x => x.Visit).WithMany().HasForeignKey(x => x.VisitId).OnDelete(DeleteBehavior.NoAction);
            e.HasOne<Student>().WithMany().HasForeignKey(x => x.StudentId).OnDelete(DeleteBehavior.NoAction);
            e.HasIndex(x => x.RecordKey).IsUnique();
            e.HasIndex(x => x.VisitId).IsUnique().HasFilter("[Status] <> 3").HasDatabaseName("IX_ClinicHospitalReferrals_OneLivePerVisit");
            e.HasIndex(x => x.ReferredAt);
        });

        b.Entity<ClinicEmergencyAction>(e =>
        {
            e.ToTable("ClinicEmergencyActions", t => t.HasCheckConstraint("CK_ClinicEmergencyActions_Kind", "[Kind] BETWEEN 1 AND 7 OR [Kind] = 99"));
            e.Property(x => x.By).HasMaxLength(Actor);
            e.HasOne(x => x.Visit).WithMany().HasForeignKey(x => x.VisitId).OnDelete(DeleteBehavior.NoAction);
            e.HasOne<Student>().WithMany().HasForeignKey(x => x.StudentId).OnDelete(DeleteBehavior.NoAction);
            e.HasIndex(x => x.RecordKey).IsUnique();
            e.HasIndex(x => new { x.VisitId, x.At });
        });

        // ---------------------------------------------------------------- notifications
        b.Entity<ClinicNotificationTemplate>(e =>
        {
            e.ToTable("ClinicNotificationTemplates", t =>
            {
                t.HasCheckConstraint("CK_ClinicNotificationTemplates_Event", "[Event] BETWEEN 1 AND 13");
                t.HasCheckConstraint("CK_ClinicNotificationTemplates_Language", "[Language] IN ('ar', 'en')");
            });
            e.Property(x => x.Language).HasMaxLength(2).IsUnicode(false).IsRequired();
            e.Property(x => x.Body).HasMaxLength(ClinicNotificationTemplate.BodyMaxLength).IsRequired();
            e.Property(x => x.CreatedBy).HasMaxLength(Actor);
            e.Property(x => x.UpdatedBy).HasMaxLength(Actor);
            e.HasIndex(x => new { x.Event, x.Language }).IsUnique();
        });

        b.Entity<GuardianNotification>(e =>
        {
            e.ToTable("GuardianNotifications", t =>
            {
                t.HasCheckConstraint("CK_GuardianNotifications_Event", "[Event] BETWEEN 1 AND 13");
                t.HasCheckConstraint("CK_GuardianNotifications_Status", "[Status] BETWEEN 1 AND 6");
                t.HasCheckConstraint("CK_GuardianNotifications_Channel", "[Channel] IS NULL OR [Channel] BETWEEN 1 AND 4");
                t.HasCheckConstraint("CK_GuardianNotifications_Language", "[Language] IN ('ar', 'en')");
                // "Delivered" only with the provider's confirmation time.
                t.HasCheckConstraint("CK_GuardianNotifications_Delivered", "([Status] = 4 AND [DeliveredAt] IS NOT NULL) OR ([Status] <> 4 AND [DeliveredAt] IS NULL)");
                t.HasCheckConstraint("CK_GuardianNotifications_Attempts", "[Attempts] BETWEEN 0 AND 20");
                t.HasCheckConstraint("CK_GuardianNotifications_Manual", "[ManualContactAt] IS NULL OR ([ManualContactBy] IS NOT NULL AND [ManualOutcome] IS NOT NULL)");
            });
            e.Property(x => x.Language).HasMaxLength(2).IsUnicode(false).IsRequired();
            e.Property(x => x.Recipient).HasMaxLength(GuardianNotification.RecipientMaxLength);
            e.Property(x => x.Body).IsRequired();
            e.Property(x => x.ProviderMessageId).HasMaxLength(GuardianNotification.ProviderIdMaxLength);
            e.Property(x => x.LastError).HasMaxLength(GuardianNotification.ErrorMaxLength);
            e.Property(x => x.ManualContactBy).HasMaxLength(Actor);
            e.Property(x => x.CreatedBy).HasMaxLength(Actor);
            e.Property(x => x.UpdatedBy).HasMaxLength(Actor);
            e.Property(x => x.RowVersion).IsRowVersion();
            e.HasOne(x => x.Student).WithMany().HasForeignKey(x => x.StudentId).OnDelete(DeleteBehavior.NoAction);
            e.HasOne(x => x.Visit).WithMany().HasForeignKey(x => x.VisitId).OnDelete(DeleteBehavior.NoAction);
            e.HasOne(x => x.Guardian).WithMany().HasForeignKey(x => x.GuardianId).OnDelete(DeleteBehavior.NoAction);
            e.HasIndex(x => x.RecordKey).IsUnique();
            e.HasIndex(x => new { x.Status, x.NextAttemptAt });
            e.HasIndex(x => new { x.VisitId, x.Event });
            e.HasIndex(x => x.CreatedAt);
        });

        b.Entity<NotificationDeliveryAttempt>(e =>
        {
            e.ToTable("NotificationDeliveryAttempts", t => t.HasCheckConstraint("CK_NotificationDeliveryAttempts_Result", "[Result] BETWEEN 1 AND 4"));
            e.Property(x => x.Detail).HasMaxLength(NotificationDeliveryAttempt.DetailMaxLength);
            e.Property(x => x.ProviderMessageId).HasMaxLength(GuardianNotification.ProviderIdMaxLength);
            e.HasOne(x => x.Notification).WithMany().HasForeignKey(x => x.NotificationId).OnDelete(DeleteBehavior.NoAction);
            e.HasIndex(x => new { x.NotificationId, x.At });
        });

        // ---------------------------------------------------------------- photographs and follow-ups
        b.Entity<ClinicAttachment>(e =>
        {
            e.ToTable("ClinicAttachments", t =>
            {
                t.HasCheckConstraint("CK_ClinicAttachments_Category", "[Category] BETWEEN 1 AND 6");
                t.HasCheckConstraint("CK_ClinicAttachments_Emergency", "[EmergencyBasis] = 0 OR [EmergencyReason] IS NOT NULL");
                t.HasCheckConstraint("CK_ClinicAttachments_Removed", "[RemovedAt] IS NULL OR ([RemovedBy] IS NOT NULL AND [RemovedReason] IS NOT NULL)");
            });
            e.Property(x => x.UploadedBy).HasMaxLength(Actor);
            e.Property(x => x.RemovedBy).HasMaxLength(Actor);
            e.Property(x => x.RemovedReason).HasMaxLength(300);
            e.Property(x => x.CreatedBy).HasMaxLength(Actor);
            e.Property(x => x.UpdatedBy).HasMaxLength(Actor);
            e.HasOne(x => x.Visit).WithMany().HasForeignKey(x => x.VisitId).OnDelete(DeleteBehavior.NoAction);
            e.HasOne(x => x.File).WithMany().HasForeignKey(x => x.FileId).OnDelete(DeleteBehavior.NoAction);
            e.HasOne<Student>().WithMany().HasForeignKey(x => x.StudentId).OnDelete(DeleteBehavior.NoAction);
            e.HasOne<InjuryReport>().WithMany().HasForeignKey(x => x.InjuryReportId).OnDelete(DeleteBehavior.NoAction);
            e.HasIndex(x => x.RecordKey).IsUnique();
            e.HasIndex(x => x.FileId).IsUnique();
            e.HasIndex(x => new { x.VisitId, x.CapturedAt });
            e.HasIndex(x => x.RetainUntil);
        });

        b.Entity<ClinicFollowUp>(e =>
        {
            e.ToTable("ClinicFollowUps", t =>
            {
                t.HasCheckConstraint("CK_ClinicFollowUps_Status", "[Status] BETWEEN 1 AND 3");
                t.HasCheckConstraint("CK_ClinicFollowUps_Source", "[Source] BETWEEN 1 AND 4");
                t.HasCheckConstraint("CK_ClinicFollowUps_Done", "[Status] = 1 OR ([DoneAt] IS NOT NULL AND [DoneBy] IS NOT NULL)");
            });
            e.Property(x => x.DoneBy).HasMaxLength(Actor);
            e.Property(x => x.CreatedBy).HasMaxLength(Actor);
            e.Property(x => x.UpdatedBy).HasMaxLength(Actor);
            e.Property(x => x.RowVersion).IsRowVersion();
            e.HasOne(x => x.Student).WithMany().HasForeignKey(x => x.StudentId).OnDelete(DeleteBehavior.NoAction);
            e.HasOne(x => x.Visit).WithMany().HasForeignKey(x => x.VisitId).OnDelete(DeleteBehavior.NoAction);
            e.HasIndex(x => x.RecordKey).IsUnique();
            e.HasIndex(x => new { x.Status, x.DueOn });
            e.HasIndex(x => new { x.StudentId, x.DueOn });
        });

        // ---------------------------------------------------------------- additions to Phase 1 tables
        b.Entity<ClinicVisit>(e =>
        {
            e.ToTable("ClinicVisits", t =>
            {
                t.HasCheckConstraint("CK_ClinicVisits_Stage", "[Stage] BETWEEN 1 AND 10");
                t.HasCheckConstraint("CK_ClinicVisits_Urgency", "[Urgency] BETWEEN 1 AND 4");
                t.HasCheckConstraint("CK_ClinicVisits_SentBy", "[SentBy] IS NULL OR [SentBy] IN (1, 2, 3, 99)");
                // The emergency basis needs who, when and why; a closed emergency was declared first.
                t.HasCheckConstraint("CK_ClinicVisits_EmergencyBasis", "[EmergencyBasisAt] IS NULL OR ([EmergencyBasisBy] IS NOT NULL AND [EmergencyBasisReason] IS NOT NULL)");
                t.HasCheckConstraint("CK_ClinicVisits_EmergencyClosed", "[EmergencyClosedAt] IS NULL OR [EmergencyDeclaredAt] IS NOT NULL");
            });
            e.Property(x => x.AssignedNurseName).HasMaxLength(ClinicVisit.ActorMaxLength);
            e.Property(x => x.AssignedDoctorName).HasMaxLength(ClinicVisit.ActorMaxLength);
            e.Property(x => x.ReferringName).HasMaxLength(ClinicVisit.NameMaxLength);
            e.Property(x => x.Origin).HasMaxLength(ClinicVisit.NoteMaxLength);
            e.Property(x => x.Reasons).HasMaxLength(ClinicVisit.NoteMaxLength);
            e.Property(x => x.EmergencyBasisBy).HasMaxLength(ClinicVisit.ActorMaxLength);
            e.Property(x => x.EmergencyBasisReason).HasMaxLength(ClinicVisit.NoteMaxLength);
            e.Property(x => x.EmergencyDeclaredBy).HasMaxLength(ClinicVisit.ActorMaxLength);
            e.Property(x => x.EmergencyResponsibleName).HasMaxLength(ClinicVisit.ActorMaxLength);
            e.Property(x => x.EmergencyClosedBy).HasMaxLength(ClinicVisit.ActorMaxLength);
            e.Property(x => x.DischargedBy).HasMaxLength(ClinicVisit.ActorMaxLength);
            e.HasOne<SchoolClass>().WithMany().HasForeignKey(x => x.ReturnClassId).OnDelete(DeleteBehavior.NoAction);
            e.HasIndex(x => new { x.Stage, x.Urgency }).HasFilter(OpenVisitSql).HasDatabaseName("IX_ClinicVisits_Queue");
        });

        b.Entity<ClinicVitalSign>(e =>
        {
            e.ToTable("ClinicVitalSigns", t => t.HasCheckConstraint("CK_ClinicVitalSigns_Weight", "[WeightKg] IS NULL OR [WeightKg] BETWEEN 2.0 AND 250.0"));
            e.Property(x => x.WeightKg).HasPrecision(5, 1);
        });

        b.Entity<ClinicMedicine>(e =>
        {
            e.ToTable("ClinicMedicines", t =>
            {
                t.HasCheckConstraint("CK_ClinicMedicines_Category", "[Category] IS NULL OR [Category] BETWEEN 1 AND 9 OR [Category] = 99");
                t.HasCheckConstraint("CK_ClinicMedicines_Limits", "([MaxSingleDose] IS NULL OR [MaxSingleDose] > 0) AND ([MaxDailyDose] IS NULL OR [MaxDailyDose] > 0)");
                t.HasCheckConstraint("CK_ClinicMedicines_LimitUnit", "([MaxSingleDose] IS NULL AND [MaxDailyDose] IS NULL) OR [DoseUnit] IS NOT NULL");
                t.HasCheckConstraint("CK_ClinicMedicines_Interval", "[MinIntervalMinutes] IS NULL OR [MinIntervalMinutes] BETWEEN 1 AND 10080");
                t.HasCheckConstraint("CK_ClinicMedicines_MinStock", "[MinimumStock] IS NULL OR [MinimumStock] >= 0");
            });
            e.Property(x => x.BrandName).HasMaxLength(ClinicMedicine.NameMaxLength);
            e.Property(x => x.ActiveIngredient).HasMaxLength(ClinicMedicine.NameMaxLength);
            e.Property(x => x.DoseUnit).HasMaxLength(ClinicMedicationOrder.UnitMaxLength);
            e.Property(x => x.MaxSingleDose).HasPrecision(10, 3);
            e.Property(x => x.MaxDailyDose).HasPrecision(10, 3);
            e.Property(x => x.MinimumStock).HasPrecision(12, 3);
            e.HasIndex(x => x.ActiveIngredient);
        });

        b.Entity<MedicationAdministration>(e =>
        {
            e.Property(x => x.IdentityCheck).HasMaxLength(MedicationAdministration.DoseMaxLength * 2);
            e.HasOne(x => x.ClinicOrder).WithMany().HasForeignKey(x => x.ClinicOrderId).OnDelete(DeleteBehavior.NoAction);
            e.HasIndex(x => new { x.ClinicOrderId, x.GivenAt }).HasFilter("[ClinicOrderId] IS NOT NULL");
        });
    }
}
