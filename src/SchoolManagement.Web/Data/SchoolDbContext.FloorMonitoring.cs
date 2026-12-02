using Microsoft.EntityFrameworkCore;
using SchoolManagement.Web.Entities;

namespace SchoolManagement.Web.Data;

/// <summary>Floor Monitoring Workflow: monitored lessons, their three checks and student exits. History: nothing cascades or is deleted.</summary>
public partial class SchoolDbContext
{
    public DbSet<FloorLessonSession> FloorLessonSessions => Set<FloorLessonSession>();
    public DbSet<FloorLessonCheck> FloorLessonChecks => Set<FloorLessonCheck>();
    public DbSet<FloorLessonExit> FloorLessonExits => Set<FloorLessonExit>();
    public DbSet<FloorLessonChange> FloorLessonChanges => Set<FloorLessonChange>();

    private static void ConfigureFloorMonitoring(ModelBuilder b)
    {
        b.Entity<FloorLessonSession>(e =>
        {
            e.ToTable("FloorLessonSessions");
            e.Property(x => x.FloorName).HasMaxLength(SchoolFloor.NameMaxLength).IsRequired();
            e.Property(x => x.ClassName).HasMaxLength(FloorLessonSession.NameMaxLength).IsRequired();
            e.Property(x => x.SessionLabel).HasMaxLength(FloorLessonSession.LabelMaxLength).IsRequired();
            e.Property(x => x.Subject).HasMaxLength(FloorLessonSession.NameMaxLength).IsRequired();
            e.Property(x => x.TeacherName).HasMaxLength(FloorLessonSession.NameMaxLength);
            e.Property(x => x.SupervisorName).HasMaxLength(FloorLessonSession.NameMaxLength);
            e.HasOne(x => x.Floor).WithMany().HasForeignKey(x => x.FloorId).OnDelete(DeleteBehavior.Restrict);
            e.HasOne(x => x.SchoolClass).WithMany().HasForeignKey(x => x.SchoolClassId).OnDelete(DeleteBehavior.Restrict);
            e.HasOne(x => x.TimeSlot).WithMany().HasForeignKey(x => x.TimeSlotId).OnDelete(DeleteBehavior.Restrict);
            e.HasOne(x => x.Supervisor).WithMany().HasForeignKey(x => x.SupervisorStaffId).OnDelete(DeleteBehavior.Restrict);
            // One monitored lesson per class, date and period.
            e.HasIndex(x => new { x.SchoolClassId, x.Date, x.PeriodNumber }).IsUnique();
            e.HasIndex(x => x.TimeSlotId);
            e.HasIndex(x => new { x.FloorId, x.Date });
        });

        b.Entity<FloorLessonCheck>(e =>
        {
            e.ToTable("FloorLessonChecks", t =>
            {
                t.HasCheckConstraint("CK_FloorLessonChecks_Number", "[CheckNumber] BETWEEN 1 AND 3");
                t.HasCheckConstraint("CK_FloorLessonChecks_LateHasTime", "[TeacherArrivedAt] IS NULL OR [TeacherArrival] = 2");
                t.HasCheckConstraint("CK_FloorLessonChecks_VoidHasReason", "[VoidedAt] IS NULL OR [VoidReason] IS NOT NULL");
            });
            foreach (var p in new[] { nameof(FloorLessonCheck.ReadinessIssue), nameof(FloorLessonCheck.AssistanceDetails), nameof(FloorLessonCheck.ProgressNotes),
                         nameof(FloorLessonCheck.CleanlinessIssue), nameof(FloorLessonCheck.ProblemDetails), nameof(FloorLessonCheck.Notes) })
                e.Property(p).HasMaxLength(FloorLessonCheck.TextMaxLength);
            e.Property(x => x.SubmittedBy).HasMaxLength(FloorLessonCheck.PersonMaxLength);
            e.HasOne(x => x.Session).WithMany(s => s.Checks).HasForeignKey(x => x.SessionId).OnDelete(DeleteBehavior.Restrict);
            e.HasOne(x => x.SubmittedByStaff).WithMany().HasForeignKey(x => x.SubmittedByStaffId).OnDelete(DeleteBehavior.Restrict);
            Corrections(e);
            // Each check once per monitored lesson (a cancelled one does not count: it can be recorded again).
            e.HasIndex(x => new { x.SessionId, x.CheckNumber }).IsUnique().HasFilter("[VoidedAt] IS NULL");
        });

        b.Entity<FloorLessonExit>(e =>
        {
            e.ToTable("FloorLessonExits", t =>
            {
                t.HasCheckConstraint("CK_FloorLessonExits_Count", $"[StudentCount] BETWEEN 1 AND {FloorLessonExit.MaxStudents}");
                t.HasCheckConstraint("CK_FloorLessonExits_VoidHasReason", "[VoidedAt] IS NULL OR [VoidReason] IS NOT NULL");
            });
            Corrections(e);
            e.Property(x => x.DestinationName).HasMaxLength(FloorLessonExit.DestinationMaxLength).IsRequired();
            e.Property(x => x.Notes).HasMaxLength(FloorLessonExit.NotesMaxLength);
            e.Property(x => x.RecordedBy).HasMaxLength(FloorLessonCheck.PersonMaxLength);
            e.HasOne(x => x.Session).WithMany(s => s.Exits).HasForeignKey(x => x.SessionId).OnDelete(DeleteBehavior.Restrict);
            e.HasOne(x => x.RecordedByStaff).WithMany().HasForeignKey(x => x.RecordedByStaffId).OnDelete(DeleteBehavior.Restrict);
            e.HasIndex(x => new { x.SessionId, x.ExitTime });
        });

        b.Entity<FloorLessonChange>(e =>
        {
            e.ToTable("FloorLessonChanges", t =>
            {
                t.HasCheckConstraint("CK_FloorLessonChanges_OneRecord", "([CheckId] IS NULL AND [ExitId] IS NOT NULL) OR ([CheckId] IS NOT NULL AND [ExitId] IS NULL)");
                t.HasCheckConstraint("CK_FloorLessonChanges_Action", "[Action] IN (1, 2)");
            });
            e.Property(x => x.By).HasMaxLength(FloorLessonCheck.PersonMaxLength);
            e.Property(x => x.Reason).HasMaxLength(FloorLessonChange.ReasonMaxLength);
            e.Property(x => x.Before).IsRequired();
            e.HasOne(x => x.Session).WithMany().HasForeignKey(x => x.SessionId).OnDelete(DeleteBehavior.Restrict);
            e.HasOne(x => x.Check).WithMany().HasForeignKey(x => x.CheckId).OnDelete(DeleteBehavior.Restrict);
            e.HasOne(x => x.Exit).WithMany().HasForeignKey(x => x.ExitId).OnDelete(DeleteBehavior.Restrict);
            e.HasOne(x => x.ByStaff).WithMany().HasForeignKey(x => x.ByStaffId).OnDelete(DeleteBehavior.Restrict);
            e.HasIndex(x => new { x.SessionId, x.At });
        });
    }

    /// <summary>Who edited or cancelled a check / exit (staff links never cascade).</summary>
    private static void Corrections<T>(Microsoft.EntityFrameworkCore.Metadata.Builders.EntityTypeBuilder<T> e) where T : class
    {
        e.Property<string?>("UpdatedBy").HasMaxLength(FloorLessonCheck.PersonMaxLength);
        e.Property<string?>("VoidedBy").HasMaxLength(FloorLessonCheck.PersonMaxLength);
        e.Property<string?>("VoidReason").HasMaxLength(FloorLessonChange.ReasonMaxLength);
        e.Ignore("IsVoided");
        e.HasOne(typeof(StaffMember), "UpdatedByStaff").WithMany().HasForeignKey("UpdatedByStaffId").OnDelete(DeleteBehavior.Restrict);
        e.HasOne(typeof(StaffMember), "VoidedByStaff").WithMany().HasForeignKey("VoidedByStaffId").OnDelete(DeleteBehavior.Restrict);
    }
}
