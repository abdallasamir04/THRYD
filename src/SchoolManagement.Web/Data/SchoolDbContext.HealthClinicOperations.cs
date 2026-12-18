using Microsoft.EntityFrameworkCore;
using SchoolManagement.Web.Entities;

namespace SchoolManagement.Web.Data;

/// <summary>
/// Health &amp; Clinic operations. Phase 1c: clinic visits, vital signs and the visit timeline. Links to other modules
/// (Floor Audit movements, Floor Monitoring exits, Student Affairs dismissal requests, guardians) are foreign keys held by
/// the clinic tables with NO ACTION: the other modules' tables are not changed. One open visit per student, one visit per
/// movement and per dismissal request (unique filtered indexes). No cascade deletes; nothing is hard-deleted.
/// </summary>
public partial class SchoolDbContext
{
    public DbSet<ClinicVisit> ClinicVisits => Set<ClinicVisit>();
    public DbSet<ClinicVitalSign> ClinicVitalSigns => Set<ClinicVitalSign>();
    public DbSet<ClinicVisitEvent> ClinicVisitEvents => Set<ClinicVisitEvent>();

    /// <summary>The open statuses (EnRoute, InClinic, Observation, AwaitingPickup) as SQL, for filtered indexes.</summary>
    private const string OpenVisitSql = "[Status] IN (1, 2, 3, 4)";

    private static void ConfigureHealthClinicVisits(ModelBuilder b)
    {
        b.Entity<ClinicVisit>(e =>
        {
            e.ToTable("ClinicVisits", t =>
            {
                t.HasCheckConstraint("CK_ClinicVisits_Source", "[Source] BETWEEN 1 AND 6");
                t.HasCheckConstraint("CK_ClinicVisits_Status", "[Status] IN (1, 2, 3, 4, 5, 9)");
                t.HasCheckConstraint("CK_ClinicVisits_Location", "[Location] BETWEEN 1 AND 3");
                t.HasCheckConstraint("CK_ClinicVisits_Disposition", "[Disposition] IS NULL OR [Disposition] BETWEEN 1 AND 5");
                t.HasCheckConstraint("CK_ClinicVisits_Referral", "[ReferralTarget] IS NULL OR [ReferralTarget] IN (1, 2, 3, 4, 99)");
                t.HasCheckConstraint("CK_ClinicVisits_Channel", "[ContactChannel] IS NULL OR [ContactChannel] IN (1, 2, 3, 99)");
                t.HasCheckConstraint("CK_ClinicVisits_Outcome", "[ContactOutcome] IS NULL OR [ContactOutcome] IN (1, 2, 3, 99)");
                // A closed visit has a disposition and a time it ended; a voided one has its reason.
                t.HasCheckConstraint("CK_ClinicVisits_Closed", "[Status] <> 5 OR ([Disposition] IS NOT NULL AND [LeftAt] IS NOT NULL)");
                t.HasCheckConstraint("CK_ClinicVisits_Voided", "([Status] = 9 AND [VoidedAt] IS NOT NULL AND [VoidReason] IS NOT NULL) OR ([Status] <> 9 AND [VoidedAt] IS NULL)");
                t.HasCheckConstraint("CK_ClinicVisits_AwaitingPickup", "[Status] <> 4 OR [DismissalRequestId] IS NOT NULL");
                t.HasCheckConstraint("CK_ClinicVisits_LeftAfterArrival", "[LeftAt] IS NULL OR [LeftAt] >= [ArrivedAt]");
                // O20: a visit recorded without a clinic-records consent holds no clinical value.
                t.HasCheckConstraint("CK_ClinicVisits_OperationalOnly",
                    "[RecordedWithoutConsent] = 0 OR ([ComplaintCategory] IS NULL AND [ComplaintText] IS NULL AND [Assessment] IS NULL AND [Treatment] IS NULL " +
                    "AND [ConfidentialNote] IS NULL AND [ReferralNote] IS NULL AND [HeadInjury] = 0 AND [Reasons] IS NULL AND [ReceptionNote] IS NULL " +
                    "AND [DischargeInstructions] IS NULL AND [EmergencyReview] IS NULL)");
            });
            e.Property(x => x.Number).HasMaxLength(ClinicVisit.NumberMaxLength);
            e.Property(x => x.ComplaintCategory).HasMaxLength(ClinicVisit.ComplaintCategoryMaxLength);
            e.Property(x => x.PickupIssue).HasMaxLength(ClinicVisit.NoteMaxLength);
            e.Property(x => x.ContactedBy).HasMaxLength(ClinicVisit.ActorMaxLength);
            e.Property(x => x.ReturnConfirmedBy).HasMaxLength(ClinicVisit.ActorMaxLength);
            e.Property(x => x.AttendedBy).HasMaxLength(ClinicVisit.ActorMaxLength);
            e.Property(x => x.VoidedBy).HasMaxLength(ClinicVisit.ActorMaxLength);
            e.Property(x => x.VoidReason).HasMaxLength(ClinicVisit.NoteMaxLength);
            e.Property(x => x.CreatedBy).HasMaxLength(ClinicVisit.ActorMaxLength);
            e.Property(x => x.UpdatedBy).HasMaxLength(ClinicVisit.ActorMaxLength);
            e.Property(x => x.RowVersion).IsRowVersion();
            e.HasOne(x => x.Student).WithMany().HasForeignKey(x => x.StudentId).OnDelete(DeleteBehavior.NoAction);
            e.HasOne(x => x.SchoolClass).WithMany().HasForeignKey(x => x.SchoolClassId).OnDelete(DeleteBehavior.NoAction);
            e.HasOne(x => x.StudentMovement).WithMany().HasForeignKey(x => x.StudentMovementId).OnDelete(DeleteBehavior.NoAction);
            e.HasOne(x => x.FloorLessonExit).WithMany().HasForeignKey(x => x.FloorLessonExitId).OnDelete(DeleteBehavior.NoAction);
            e.HasOne(x => x.ContactedGuardian).WithMany().HasForeignKey(x => x.ContactedGuardianId).OnDelete(DeleteBehavior.NoAction);
            e.HasOne(x => x.DismissalRequest).WithMany().HasForeignKey(x => x.DismissalRequestId).OnDelete(DeleteBehavior.NoAction);
            e.HasIndex(x => x.Number).IsUnique();
            e.HasIndex(x => x.RecordKey).IsUnique();
            e.HasIndex(x => x.ArrivedAt);
            e.HasIndex(x => new { x.StudentId, x.ArrivedAt });
            e.HasIndex(x => x.Status).HasFilter(OpenVisitSql).HasDatabaseName("IX_ClinicVisits_Open");
            // One open visit per student; one visit per movement and per dismissal request.
            e.HasIndex(x => x.StudentId).IsUnique().HasFilter(OpenVisitSql).HasDatabaseName("IX_ClinicVisits_OneOpenPerStudent");
            e.HasIndex(x => x.StudentMovementId).IsUnique().HasFilter("[StudentMovementId] IS NOT NULL");
            e.HasIndex(x => x.DismissalRequestId).IsUnique().HasFilter("[DismissalRequestId] IS NOT NULL");
            e.HasIndex(x => x.FloorLessonExitId);
        });

        b.Entity<ClinicVitalSign>(e =>
        {
            // Physically possible values only (typing errors); never a clinical threshold or interpretation.
            e.ToTable("ClinicVitalSigns", t =>
            {
                t.HasCheckConstraint("CK_ClinicVitalSigns_Temperature", "[TemperatureC] IS NULL OR [TemperatureC] BETWEEN 25.0 AND 45.0");
                t.HasCheckConstraint("CK_ClinicVitalSigns_Systolic", "[Systolic] IS NULL OR [Systolic] BETWEEN 40 AND 260");
                t.HasCheckConstraint("CK_ClinicVitalSigns_Diastolic", "[Diastolic] IS NULL OR [Diastolic] BETWEEN 20 AND 180");
                t.HasCheckConstraint("CK_ClinicVitalSigns_Pulse", "[Pulse] IS NULL OR [Pulse] BETWEEN 20 AND 250");
                t.HasCheckConstraint("CK_ClinicVitalSigns_Respiratory", "[RespiratoryRate] IS NULL OR [RespiratoryRate] BETWEEN 4 AND 80");
                t.HasCheckConstraint("CK_ClinicVitalSigns_SpO2", "[SpO2] IS NULL OR [SpO2] BETWEEN 50 AND 100");
                t.HasCheckConstraint("CK_ClinicVitalSigns_Glucose", "[GlucoseMgDl] IS NULL OR [GlucoseMgDl] BETWEEN 10 AND 1000");
                t.HasCheckConstraint("CK_ClinicVitalSigns_Pain", "[PainScore] IS NULL OR [PainScore] BETWEEN 0 AND 10");
                t.HasCheckConstraint("CK_ClinicVitalSigns_AnyValue",
                    "COALESCE([TemperatureC], [Systolic], [Diastolic], [Pulse], [RespiratoryRate], [SpO2], [GlucoseMgDl], [PainScore], [WeightKg]) IS NOT NULL");
                t.HasCheckConstraint("CK_ClinicVitalSigns_Struck", "([StruckAt] IS NULL AND [StruckReason] IS NULL) OR ([StruckAt] IS NOT NULL AND [StruckReason] IS NOT NULL)");
            });
            e.Property(x => x.TemperatureC).HasPrecision(4, 1);
            e.Property(x => x.By).HasMaxLength(ClinicVitalSign.ActorMaxLength);
            e.Property(x => x.StruckBy).HasMaxLength(ClinicVitalSign.ActorMaxLength);
            e.Property(x => x.StruckReason).HasMaxLength(ClinicVitalSign.ReasonMaxLength);
            e.HasOne(x => x.Visit).WithMany().HasForeignKey(x => x.VisitId).OnDelete(DeleteBehavior.NoAction);
            e.HasIndex(x => new { x.VisitId, x.RecordedAt });
        });

        b.Entity<ClinicVisitEvent>(e =>
        {
            e.ToTable("ClinicVisitEvents", t => t.HasCheckConstraint("CK_ClinicVisitEvents_Kind", "[Kind] BETWEEN 1 AND 29"));
            e.Property(x => x.Summary).HasMaxLength(ClinicVisitEvent.SummaryMaxLength);
            e.Property(x => x.Field).HasMaxLength(ClinicVisitEvent.FieldMaxLength);
            e.Property(x => x.By).HasMaxLength(ClinicVisitEvent.ActorMaxLength);
            e.HasOne(x => x.Visit).WithMany().HasForeignKey(x => x.VisitId).OnDelete(DeleteBehavior.NoAction);
            e.HasIndex(x => x.RecordKey).IsUnique();
            e.HasIndex(x => new { x.VisitId, x.At });
            e.HasIndex(x => x.At);
        });
    }
}
