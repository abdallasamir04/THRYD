using Microsoft.EntityFrameworkCore;
using SchoolManagement.Web.Entities;

namespace SchoolManagement.Web.Data;

/// <summary>
/// Attendance excuses (owned by Attendance; blueprint D3). A reference to the supporting record (type, id, number), never a
/// file. At most one live (Pending or Approved) excuse per supporting record. Arrival and lesson records are not touched.
/// </summary>
public partial class SchoolDbContext
{
    public DbSet<AttendanceExcuse> AttendanceExcuses => Set<AttendanceExcuse>();

    private static void ConfigureAttendanceExcuses(ModelBuilder b)
    {
        b.Entity<AttendanceExcuse>(e =>
        {
            e.ToTable("AttendanceExcuses", t =>
            {
                t.HasCheckConstraint("CK_AttendanceExcuses_Dates", "[ToDate] >= [FromDate]");
                t.HasCheckConstraint("CK_AttendanceExcuses_Reason", "[ReasonCategory] BETWEEN 1 AND 3");
                t.HasCheckConstraint("CK_AttendanceExcuses_Status", "[Status] BETWEEN 1 AND 4");
                t.HasCheckConstraint("CK_AttendanceExcuses_Revoked", "[Status] <> 4 OR ([RevokedAt] IS NOT NULL AND [RevokedReason] IS NOT NULL)");
            });
            e.Property(x => x.SupportingReferenceType).HasMaxLength(AttendanceExcuse.ReferenceTypeMaxLength).IsRequired();
            e.Property(x => x.SupportingReferenceNumber).HasMaxLength(AttendanceExcuse.ReferenceNumberMaxLength).IsRequired();
            e.Property(x => x.CreatedBy).HasMaxLength(AttendanceExcuse.ActorMaxLength);
            e.Property(x => x.DecidedBy).HasMaxLength(AttendanceExcuse.ActorMaxLength);
            e.Property(x => x.DecisionNote).HasMaxLength(AttendanceExcuse.NoteMaxLength);
            e.Property(x => x.RevokedBy).HasMaxLength(AttendanceExcuse.ActorMaxLength);
            e.Property(x => x.RevokedReason).HasMaxLength(AttendanceExcuse.NoteMaxLength);
            e.Property(x => x.RowVersion).IsRowVersion();
            e.HasIndex(x => new { x.StudentId, x.FromDate, x.ToDate });
            e.HasIndex(x => new { x.SupportingReferenceType, x.SupportingReferenceId }).IsUnique()
                .HasFilter("[Status] IN (1, 2)").HasDatabaseName("IX_AttendanceExcuses_OneLivePerReference");
            e.HasOne(x => x.Student).WithMany().HasForeignKey(x => x.StudentId).OnDelete(DeleteBehavior.NoAction);
        });
    }
}
