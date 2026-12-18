using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;
using SchoolManagement.Web.Entities;

namespace SchoolManagement.Web.Data;

/// <summary>
/// The application database, including ASP.NET Core Identity's sign-in tables (accounts, roles, claims, tokens): one
/// database and one transaction for accounts and the people they belong to.
/// </summary>
public partial class SchoolDbContext(DbContextOptions<SchoolDbContext> options) : IdentityDbContext<AppUser>(options)
{
    public DbSet<AccountAuditEvent> AccountAuditEvents => Set<AccountAuditEvent>();

    public DbSet<SchoolClass> Classes => Set<SchoolClass>();
    public DbSet<SchoolGrade> SchoolGrades => Set<SchoolGrade>();
    public DbSet<Student> Students => Set<Student>();
    public DbSet<StudentStatusChange> StudentStatusChanges => Set<StudentStatusChange>();
    public DbSet<StudentProfileChange> StudentProfileChanges => Set<StudentProfileChange>();
    public DbSet<CredentialExport> CredentialExports => Set<CredentialExport>();
    public DbSet<StudentTransferHistory> StudentTransfers => Set<StudentTransferHistory>();
    public DbSet<StaffMember> StaffMembers => Set<StaffMember>();
    public DbSet<Teacher> Teachers => Set<Teacher>();
    public DbSet<StaffWorkingDay> StaffWorkingDays => Set<StaffWorkingDay>();
    public DbSet<StaffAttendanceRecord> StaffAttendance => Set<StaffAttendanceRecord>();
    public DbSet<StaffAttendanceCorrection> StaffAttendanceCorrections => Set<StaffAttendanceCorrection>();
    public DbSet<Department> Departments => Set<Department>();
    public DbSet<AppSetting> Settings => Set<AppSetting>();
    public DbSet<DutyAssignment> DutyAssignments => Set<DutyAssignment>();
    public DbSet<DutyMainDuty> DutyMainDuties => Set<DutyMainDuty>();
    public DbSet<DutySection> DutySections => Set<DutySection>();
    public DbSet<DutySectionSchedule> DutySectionSchedules => Set<DutySectionSchedule>();
    public DbSet<DutyMainSchedule> DutyMainSchedules => Set<DutyMainSchedule>();
    public DbSet<DutyCoverageReport> DutyCoverageReports => Set<DutyCoverageReport>();
    public DbSet<DutyAssignmentClass> DutyAssignmentClasses => Set<DutyAssignmentClass>();
    public DbSet<DutyBackupResponse> DutyBackupResponses => Set<DutyBackupResponse>();
    public DbSet<TeacherWorkloadAssignment> WorkloadAssignments => Set<TeacherWorkloadAssignment>();
    public DbSet<WorkloadAssignmentHistory> WorkloadHistory => Set<WorkloadAssignmentHistory>();
    public DbSet<DutyAudit> DutyAudits => Set<DutyAudit>();
    public DbSet<DutyStaffAssignment> DutyStaffAssignments => Set<DutyStaffAssignment>();
    public DbSet<StaffDutyFeedback> StaffFeedback => Set<StaffDutyFeedback>();
    public DbSet<StudentArrivalRecord> StudentArrivals => Set<StudentArrivalRecord>();
    public DbSet<StudentArrivalCorrection> StudentArrivalCorrections => Set<StudentArrivalCorrection>();
    public DbSet<DepartmentHeadAssignment> DepartmentHeads => Set<DepartmentHeadAssignment>();
    public DbSet<ManagementMember> ManagementMembers => Set<ManagementMember>();
    public DbSet<ManagementCustomPosition> ManagementCustomPositions => Set<ManagementCustomPosition>();
    public DbSet<ManagementTask> ManagementTasks => Set<ManagementTask>();
    public DbSet<ManagementTaskHistory> ManagementTaskHistory => Set<ManagementTaskHistory>();
    public DbSet<TaskAttachment> TaskAttachments => Set<TaskAttachment>();
    public DbSet<DepartmentSubcategory> DepartmentSubcategories => Set<DepartmentSubcategory>();
    public DbSet<ManagementPositionAssignment> PositionAssignments => Set<ManagementPositionAssignment>();
    public DbSet<TimeSlot> TimeSlots => Set<TimeSlot>();
    public DbSet<TimetableAssignment> TimetableAssignments => Set<TimetableAssignment>();
    public DbSet<TimetableImport> TimetableImports => Set<TimetableImport>();
    public DbSet<MorningRevisionRecord> MorningRevisions => Set<MorningRevisionRecord>();
    public DbSet<PeSessionDetail> PeSessionDetails => Set<PeSessionDetail>();
    public DbSet<PeEquipmentItem> PeEquipmentItems => Set<PeEquipmentItem>();
    public DbSet<AcademicYear> AcademicYears => Set<AcademicYear>();
    public DbSet<AcademicQuarter> AcademicQuarters => Set<AcademicQuarter>();
    public DbSet<BelongingsChange> BelongingsChanges => Set<BelongingsChange>();
    public DbSet<SchoolCalendarEvent> SchoolCalendarEvents => Set<SchoolCalendarEvent>();
    public DbSet<SchoolCalendarMark> SchoolCalendarMarks => Set<SchoolCalendarMark>();
    public DbSet<BelongingsRecord> BelongingsRecords => Set<BelongingsRecord>();
    public DbSet<AcademicMaterialRecord> AcademicMaterialRecords => Set<AcademicMaterialRecord>();
    public DbSet<BelongingsNoteHistory> BelongingsNoteHistory => Set<BelongingsNoteHistory>();
    public DbSet<SchoolHoliday> SchoolHolidays => Set<SchoolHoliday>();
    public DbSet<SessionAttendanceRecord> SessionAttendance => Set<SessionAttendanceRecord>();
    public DbSet<SessionAttendanceCorrection> SessionAttendanceCorrections => Set<SessionAttendanceCorrection>();
    public DbSet<SessionCancellation> SessionCancellations => Set<SessionCancellation>();
    public DbSet<AttendanceAlert> AttendanceAlerts => Set<AttendanceAlert>();
    public DbSet<AttendanceAlertEvent> AttendanceAlertEvents => Set<AttendanceAlertEvent>();
    public DbSet<Incident> Incidents => Set<Incident>();
    public DbSet<IncidentStudent> IncidentStudents => Set<IncidentStudent>();
    public DbSet<IncidentTimelineEntry> IncidentTimeline => Set<IncidentTimelineEntry>();
    public DbSet<IncidentTimelineStudent> IncidentTimelineStudents => Set<IncidentTimelineStudent>();
    public DbSet<IncidentAction> IncidentActions => Set<IncidentAction>();
    public DbSet<IncidentHistory> IncidentHistoryEntries => Set<IncidentHistory>();
    public DbSet<SchoolActivity> Activities => Set<SchoolActivity>();
    public DbSet<SchoolActivityStaff> ActivityStaff => Set<SchoolActivityStaff>();
    public DbSet<SchoolActivityClass> ActivityClasses => Set<SchoolActivityClass>();
    public DbSet<SchoolActivitySchedule> ActivitySchedule => Set<SchoolActivitySchedule>();
    public DbSet<SchoolActivityHistory> ActivityHistory => Set<SchoolActivityHistory>();
    public DbSet<ActivitySessionCoverage> ActivitySessionCoverage => Set<ActivitySessionCoverage>();
    public DbSet<ClassTeachingAssignment> ClassTeachingAssignments => Set<ClassTeachingAssignment>();
    public DbSet<ClassTeachingHistory> ClassTeachingHistory => Set<ClassTeachingHistory>();

    /// <summary>Backstop: a new or changed timetable session may not take a teacher above 24 in any week it counts.</summary>
    public const string TimetableLimitTrigger = "TR_TimetableAssignments_MaxWeeklyPeriods";

    private static readonly DateTime SeedTime = new(2026, 11, 10, 0, 0, 0, DateTimeKind.Utc);
    private static readonly DateTime GradesSeedTime = new(2026, 12, 17, 0, 0, 0, DateTimeKind.Utc);

    /// <summary>Discriminator values of the StaffMembers table.</summary>
    public const string TeacherType = "Teacher";
    public const string ManagementType = "Management";

    /// <summary>Database-level backstop for the 24-period limit (see the DutyAndWorkload migration).</summary>
    public const string WorkloadLimitTrigger = "TR_TeacherWorkloadAssignments_MaxWeeklyPeriods";

    protected override void OnModelCreating(ModelBuilder b)
    {
        base.OnModelCreating(b); // Identity tables (AspNetUsers, AspNetRoles…)
        ConfigureAccounts(b);
        ConfigureActivities(b);
        ConfigureFloorAudit(b);
        ConfigureOrgStructure(b);
        ConfigureTeachingRoster(b);
        ConfigureFloorManagement(b);
        ConfigureFloorMonitoring(b);
        ConfigurePtc(b);
        ConfigurePtcFeedback(b);
        ConfigureHr(b);
        ConfigureStaffRecords(b);
        ConfigureErpFoundation(b);
        ConfigureStudentAffairs(b);
        ConfigureHealthClinic(b);
        ConfigureAttendanceExcuses(b);
        ConfigureSchoolPolicies(b);

        // The school's grades and whether each is open for classes (Classes → High School → Grade 11 → Activate).
        b.Entity<SchoolGrade>(e =>
        {
            e.ToTable("SchoolGrades");
            e.Property(x => x.Code).HasMaxLength(SchoolGrade.CodeMaxLength).IsRequired();
            e.Property(x => x.ActivatedBy).HasMaxLength(SchoolGrade.ActorMaxLength);
            e.HasIndex(x => x.Code).IsUnique();
            e.HasData(Common.ClassStages.Grades.Select((x, i) => new SchoolGrade
            {
                Id = i + 1, Code = x.Grade.Key,
                // Pre-K to G10 are the grades the school runs today; G11 and G12 wait for the school to activate them.
                IsActive = !(x.Grade.Code == "G" && x.Grade.Number >= 11),
                CreatedAt = GradesSeedTime, UpdatedAt = GradesSeedTime,
            }));
        });

        b.Entity<SchoolClass>(e =>
        {
            e.ToTable("Classes");
            e.Property(x => x.Name).HasMaxLength(SchoolClass.NameMaxLength).IsRequired();
            e.Property(x => x.NormalizedName).HasMaxLength(SchoolClass.NameMaxLength).IsRequired();
            e.HasIndex(x => x.NormalizedName).IsUnique();
            e.HasIndex(x => x.SortOrder);
            e.Property(x => x.Capacity).HasDefaultValue(SchoolClass.DefaultCapacity);
            e.Property(x => x.IsActive).HasDefaultValue(true);
            e.HasData(DefaultClasses.Seed());
        });

        b.Entity<Student>(e =>
        {
            e.ToTable("Students", t =>
            {
                t.HasCheckConstraint("CK_Students_HighlightColor",
                    "[HighlightColor] IS NULL OR [HighlightColor] LIKE '#[0-9A-F][0-9A-F][0-9A-F][0-9A-F][0-9A-F][0-9A-F]'");
                t.HasCheckConstraint("CK_Students_NameColor",
                    "[NameColor] IS NULL OR [NameColor] LIKE '#[0-9A-F][0-9A-F][0-9A-F][0-9A-F][0-9A-F][0-9A-F]'");
                t.HasCheckConstraint("CK_Students_DismissalMethod", "[DismissalMethod] IS NULL OR [DismissalMethod] BETWEEN 1 AND 2");
                t.HasCheckConstraint("CK_Students_Status", "[Status] BETWEEN 1 AND 5");
                // A family cannot apply before the child is born.
                t.HasCheckConstraint("CK_Students_ApplicationAfterBirth",
                    "[BirthDate] IS NULL OR [AdmissionApplicationDate] IS NULL OR [AdmissionApplicationDate] >= [BirthDate]");
            });
            e.Property(x => x.ParentContactNumber).HasMaxLength(Student.ParentContactMaxLength).IsUnicode(false);
            e.Property(x => x.FullName).HasMaxLength(Student.NameMaxLength).IsRequired();
            e.Property(x => x.NameMarker).HasMaxLength(StudentMarks.MarkerMaxLength);
            e.Property(x => x.HighlightColor).HasMaxLength(StudentMarks.ColorLength).IsUnicode(false);
            e.Property(x => x.NameColor).HasMaxLength(StudentMarks.ColorLength).IsUnicode(false);
            e.Property(x => x.Religion).HasMaxLength(StudentMarks.ReligionMaxLength);
            e.Property(x => x.SecondLanguage).HasMaxLength(StudentMarks.LanguageMaxLength);
            e.Property(x => x.NormalizedName).HasMaxLength(Student.NameMaxLength).IsRequired();
            // A student is never deleted with their class: the class delete is blocked or reassigns first.
            e.HasOne(x => x.SchoolClass).WithMany(c => c.Students)
                .HasForeignKey(x => x.SchoolClassId).OnDelete(DeleteBehavior.Restrict);
            // The same name may exist in two classes, but not twice in one class.
            e.HasIndex(x => new { x.SchoolClassId, x.NormalizedName }).IsUnique();
            e.HasIndex(x => x.NormalizedName);
            e.HasIndex(x => x.CreatedAt);
            // Official numbers are provided by the school, never generated; unique only when present.
            e.Property(x => x.StudentNumber).HasMaxLength(Student.StudentNumberMaxLength);
            e.HasIndex(x => x.StudentNumber).IsUnique().HasFilter("[StudentNumber] IS NOT NULL").HasDatabaseName("UX_Students_StudentNumber");
            // Every existing student is Active; the dated history is StudentStatusChanges.
            e.Property(x => x.Status).HasDefaultValue(StudentStatus.Active).HasSentinel((StudentStatus)0);
            e.HasIndex(x => x.Status);
        });

        b.Entity<StudentStatusChange>(e =>
        {
            e.ToTable("StudentStatusChanges", t => t.HasCheckConstraint("CK_StudentStatusChanges_Status", "[Status] BETWEEN 1 AND 5"));
            e.Property(x => x.Reason).HasMaxLength(StudentStatusChange.ReasonMaxLength);
            e.Property(x => x.ChangedBy).HasMaxLength(StudentStatusChange.ActorMaxLength);
            e.Property(x => x.ActorUserId).HasMaxLength(450);
            // History is never removed with a student (students with history cannot be deleted anyway).
            e.HasOne(x => x.Student).WithMany().HasForeignKey(x => x.StudentId).OnDelete(DeleteBehavior.Restrict);
            e.HasIndex(x => new { x.StudentId, x.EffectiveFrom, x.Id });
        });

        b.Entity<StudentProfileChange>(e =>
        {
            e.ToTable("StudentProfileChanges", t =>
            {
                t.HasCheckConstraint("CK_StudentProfileChanges_Field", "[Field] BETWEEN 1 AND 2");
                t.HasCheckConstraint("CK_StudentProfileChanges_Source", "[Source] BETWEEN 1 AND 2");
            });
            e.Property(x => x.OldValue).HasMaxLength(StudentProfileChange.ValueMaxLength);
            e.Property(x => x.NewValue).HasMaxLength(StudentProfileChange.ValueMaxLength);
            e.Property(x => x.ActorName).HasMaxLength(StudentProfileChange.ActorMaxLength);
            e.Property(x => x.ReviewedBy).HasMaxLength(StudentProfileChange.ActorMaxLength);
            e.Property(x => x.ActorUserId).HasMaxLength(450);
            e.Property(x => x.IpAddress).HasMaxLength(64);
            e.HasOne(x => x.Student).WithMany().HasForeignKey(x => x.StudentId).OnDelete(DeleteBehavior.Restrict);
            e.HasIndex(x => new { x.StudentId, x.ChangedAt });
            e.HasIndex(x => x.ReviewedAt);
        });

        b.Entity<StaffMember>(e =>
        {
            // Management Team members are never members of an academic department.
            e.ToTable("StaffMembers", t =>
            {
                t.HasCheckConstraint("CK_StaffMembers_ManagementHasNoDepartment",
                    $"[StaffType] <> '{ManagementType}' OR ([DepartmentId] IS NULL AND [Subcategory] IS NULL AND [Subject] IS NULL)");
                t.HasCheckConstraint("CK_StaffMembers_ContractDates", "[ContractEndDate] IS NULL OR [ContractStartDate] IS NULL OR [ContractEndDate] >= [ContractStartDate]");
                t.HasCheckConstraint("CK_StaffMembers_WorkHours", "[WorkStart] IS NULL OR [WorkEnd] IS NULL OR [WorkEnd] > [WorkStart]");
                t.HasCheckConstraint("CK_StaffMembers_Probation", "[ProbationLength] IS NULL OR ([ProbationLength] BETWEEN 0 AND 104 AND [ProbationUnit] IS NOT NULL)");
                t.HasCheckConstraint("CK_StaffMembers_ProbationDates", "[ProbationEndDate] IS NULL OR ([ProbationStartDate] IS NOT NULL AND [ProbationEndDate] >= [ProbationStartDate])");
                // A Management Team member holds a leadership position or a custom position, never both.
                t.HasCheckConstraint("CK_StaffMembers_OnePosition", "[Position] IS NULL OR [CustomPositionId] IS NULL");
            });
            e.HasDiscriminator<string>("StaffType").HasValue<Teacher>(TeacherType).HasValue<ManagementMember>(ManagementType);
            e.Property("StaffType").HasMaxLength(30);
            e.Property(x => x.Subject).HasMaxLength(50);
            e.Property(x => x.FullName).HasMaxLength(StaffMember.NameMaxLength).IsRequired();
            e.Property(x => x.NormalizedName).HasMaxLength(StaffMember.NameMaxLength).IsRequired();
            e.Property(x => x.JobTitle).HasMaxLength(StaffMember.JobTitleMaxLength);
            e.Property(x => x.ContactNumber).HasMaxLength(StaffMember.ContactMaxLength).IsUnicode(false);
            e.Property(x => x.NormalizedContact).HasMaxLength(StaffMember.ContactMaxLength).IsUnicode(false).HasDefaultValue("");
            e.Property(x => x.SecondaryContactNumber).HasMaxLength(StaffMember.ContactMaxLength).IsUnicode(false);
            e.Property(x => x.Subcategory).HasMaxLength(50);
            e.Property(x => x.ArchiveReason).HasMaxLength(StaffMember.ArchiveReasonMaxLength);
            e.Ignore(x => x.IsArchived);
            e.HasOne(x => x.Department).WithMany(d => d.StaffMembers).HasForeignKey(x => x.DepartmentId).OnDelete(DeleteBehavior.SetNull);
            e.HasMany(x => x.WorkingDays).WithOne(d => d.StaffMember).HasForeignKey(d => d.StaffMemberId).OnDelete(DeleteBehavior.Cascade);
            // Backstop for duplicate prevention (the service also treats a missing number as a match).
            e.HasIndex("StaffType", nameof(StaffMember.NormalizedName), nameof(StaffMember.NormalizedContact)).IsUnique();
            e.HasIndex(x => x.DepartmentId);
            e.HasIndex(x => x.JobTitle);
            e.HasIndex(x => x.CreatedAt);
        });
        b.Entity<StaffWorkingDay>(e =>
        {
            e.ToTable("StaffWorkingDays", t => t.HasCheckConstraint("CK_StaffWorkingDays_Day", "[Day] BETWEEN 0 AND 6"));
            e.HasKey(x => new { x.StaffMemberId, x.Day });
        });
        b.Entity<StaffAttendanceRecord>(e =>
        {
            e.ToTable("StaffAttendanceRecords", t =>
            {
                t.HasCheckConstraint("CK_StaffAttendance_Status", "[Status] BETWEEN 1 AND 3");
                // Present / Late carry the arrival time actually recorded; Absent never has one.
                t.HasCheckConstraint("CK_StaffAttendance_ArrivalTime", "([Status] = 3 AND [ArrivalTime] IS NULL) OR ([Status] IN (1, 2) AND [ArrivalTime] IS NOT NULL)");
            });
            e.Property(x => x.Notes).HasMaxLength(StaffAttendanceRecord.NotesMaxLength);
            e.Property(x => x.RecordedBy).HasMaxLength(150);
            e.Property(x => x.UpdatedBy).HasMaxLength(150);
            // Attendance is history: a staff member with records is not deleted with them.
            e.HasOne(x => x.StaffMember).WithMany().HasForeignKey(x => x.StaffMemberId).OnDelete(DeleteBehavior.Restrict);
            e.HasIndex(x => new { x.StaffMemberId, x.Date }).IsUnique().HasDatabaseName("UX_StaffAttendance_StaffDay");
            e.HasIndex(x => x.Date);
        });
        b.Entity<StaffAttendanceCorrection>(e =>
        {
            e.ToTable("StaffAttendanceCorrections");
            e.Property(x => x.Before).HasMaxLength(StaffAttendanceCorrection.TextMaxLength).IsRequired();
            e.Property(x => x.After).HasMaxLength(StaffAttendanceCorrection.TextMaxLength).IsRequired();
            e.Property(x => x.Reason).HasMaxLength(StaffAttendanceCorrection.ReasonMaxLength);
            e.Property(x => x.CorrectedBy).HasMaxLength(150);
            e.HasOne(x => x.Record).WithMany(r => r.Corrections).HasForeignKey(x => x.StaffAttendanceRecordId).OnDelete(DeleteBehavior.Cascade);
            e.HasIndex(x => new { x.StaffAttendanceRecordId, x.CorrectedAt });
        });

        b.Entity<Department>(e =>
        {
            e.ToTable("Departments");
            e.Property(x => x.Name).HasMaxLength(Department.NameMaxLength).IsRequired();
            e.Property(x => x.NormalizedName).HasMaxLength(Department.NameMaxLength).IsRequired();
            e.Property(x => x.Subcategories).HasMaxLength(200);
            e.Property(x => x.Description).HasMaxLength(Department.DescriptionMaxLength);
            e.Property(x => x.SubcategoryLabel).HasMaxLength(50);
            e.Property(x => x.SubjectLabel).HasMaxLength(50);
            e.HasIndex(x => x.NormalizedName).IsUnique();
            // Rows 12–15 are inserted by the StaffStructure migration only when no department with the same name exists;
            // row 12 ("Reading Club") is renamed "Library / Reading" by the StaffTimetable migration.
            e.HasData(
                new Department { Id = 1, Name = "Arabic", NormalizedName = "ARABIC", SortOrder = 1 },
                new Department { Id = 2, Name = "English", NormalizedName = "ENGLISH", SortOrder = 2 },
                new Department { Id = 3, Name = "Math", NormalizedName = "MATH", SortOrder = 3 },
                new Department { Id = 4, Name = "Science", NormalizedName = "SCIENCE", SortOrder = 4 },
                new Department { Id = 5, Name = "ASS", NormalizedName = "ASS", SortOrder = 5 },
                new Department { Id = 6, Name = "ESS", NormalizedName = "ESS", SortOrder = 6 },
                new Department { Id = 7, Name = "Religion", NormalizedName = "RELIGION", Subcategories = "Islamic,Christian", SubcategoryLabel = "Religion type", SubjectLabel = "Subject", SortOrder = 7 },
                new Department { Id = 8, Name = "PE", NormalizedName = "PE", SortOrder = 8 },
                new Department { Id = 9, Name = "Art", NormalizedName = "ART", SortOrder = 9 },
                new Department { Id = 10, Name = "ICT", NormalizedName = "ICT", Subcategories = "ICT,AI", SubcategoryLabel = "Specialisation", SortOrder = 10 },
                new Department { Id = 11, Name = "Music", NormalizedName = "MUSIC", SortOrder = 11 },
                new Department { Id = 12, Name = "Library / Reading", NormalizedName = "LIBRARY / READING", SortOrder = 12 },
                new Department { Id = 13, Name = "Second Language", NormalizedName = "SECOND LANGUAGE", Subcategories = "French,Deutsch", SubcategoryLabel = "Language", SortOrder = 13 },
                new Department { Id = 14, Name = "Drama", NormalizedName = "DRAMA", SortOrder = 14 },
                new Department { Id = 15, Name = "WSD", NormalizedName = "WSD", Description = "Wellbeing, Support & Development", Subcategories = "Wellbeing,Support,Discipline,Character Building", SubcategoryLabel = "Subdepartment", SortOrder = 15 }
            );
        });

        b.Entity<DepartmentSubcategory>(e =>
        {
            e.ToTable("DepartmentSubcategories");
            e.Property(x => x.Name).HasMaxLength(DepartmentSubcategory.NameMaxLength).IsRequired();
            e.Property(x => x.NormalizedName).HasMaxLength(DepartmentSubcategory.NameMaxLength).IsRequired();
            e.Property(x => x.IsActive).HasDefaultValue(true);
            e.HasOne(x => x.Department).WithMany(d => d.SubcategoryItems).HasForeignKey(x => x.DepartmentId).OnDelete(DeleteBehavior.Cascade);
            e.HasOne(x => x.Parent).WithMany(p => p.Children).HasForeignKey(x => x.ParentId).OnDelete(DeleteBehavior.Restrict);
            // No duplicate names at the same level of a department. No filter: SQL Server treats the NULL
            // parents of top-level rows as equal, which is exactly the rule wanted here.
            e.HasIndex(x => new { x.DepartmentId, x.ParentId, x.NormalizedName }).IsUnique().HasFilter(null).HasDatabaseName("UX_DepartmentSubcategories_Name");
            e.HasData(
                Sub(1, 7, null, "Islamic", 1), Sub(2, 7, null, "Christian", 2),
                Sub(3, 7, 1, "Religion", 1), Sub(4, 7, 1, "Quran", 2), Sub(5, 7, 2, "Christian Religion", 1),
                Sub(6, 13, null, "French", 1), Sub(7, 13, null, "Deutsch", 2),
                Sub(8, 10, null, "ICT", 1), Sub(9, 10, null, "AI", 2),
                Sub(10, 15, null, "Wellbeing", 1), Sub(11, 15, null, "Support", 2), Sub(12, 15, null, "Discipline", 3), Sub(13, 15, null, "Character Building", 4));
        });

        b.Entity<ManagementPositionAssignment>(e =>
        {
            e.ToTable("ManagementPositionAssignments", t => t.HasCheckConstraint("CK_PositionAssignments_Position", "[Position] BETWEEN 1 AND 7"));
            e.Property(x => x.EndReason).HasMaxLength(ManagementPositionAssignment.ReasonMaxLength);
            e.Property(x => x.AssignedBy).HasMaxLength(150);
            e.HasOne(x => x.Member).WithMany().HasForeignKey(x => x.ManagementMemberId).OnDelete(DeleteBehavior.Cascade);
            e.HasIndex(x => x.Position).IsUnique().HasFilter("[IsCurrent] = 1").HasDatabaseName("UX_PositionAssignments_CurrentPerPosition");
            e.HasIndex(x => x.ManagementMemberId).IsUnique().HasFilter("[IsCurrent] = 1").HasDatabaseName("UX_PositionAssignments_CurrentPerMember");
            e.HasIndex(x => new { x.Position, x.AssignedAt });
        });

        b.Entity<TimeSlot>(e =>
        {
            e.ToTable("TimeSlots", t =>
            {
                // Display order only: any number of periods (no fixed 1–10).
                t.HasCheckConstraint("CK_TimeSlots_Number", $"[Number] BETWEEN 1 AND {TimeSlot.MaxOrder}");
                t.HasCheckConstraint("CK_TimeSlots_Times", "([StartTime] IS NULL AND [EndTime] IS NULL) OR ([StartTime] IS NOT NULL AND [EndTime] IS NOT NULL AND [EndTime] > [StartTime])");
                t.HasCheckConstraint("CK_TimeSlots_DayMask", "[DayMask] BETWEEN 0 AND 127");
                t.HasCheckConstraint("CK_TimeSlots_ReplacesNeedsClass", "[ReplacesTimeSlotId] IS NULL OR [SchoolClassId] IS NOT NULL");
            });
            e.Property(x => x.Name).HasMaxLength(TimeSlot.NameMaxLength);
            e.Property(x => x.IsActive).HasDefaultValue(true);
            e.Property(x => x.DayMask).HasDefaultValue(0);
            e.Property(x => x.UpdatedBy).HasMaxLength(150);
            // A class's own periods go with the class (a class with lessons cannot be deleted anyway).
            e.HasOne(x => x.SchoolClass).WithMany().HasForeignKey(x => x.SchoolClassId).OnDelete(DeleteBehavior.Cascade);
            e.HasOne(x => x.Replaces).WithMany().HasForeignKey(x => x.ReplacesTimeSlotId).OnDelete(DeleteBehavior.NoAction);
            e.HasIndex(x => new { x.SchoolClassId, x.Number });
            // A class replaces a school-wide period at most once.
            e.HasIndex(x => new { x.SchoolClassId, x.ReplacesTimeSlotId }).IsUnique()
                .HasFilter("[ReplacesTimeSlotId] IS NOT NULL").HasDatabaseName("UX_TimeSlots_ClassReplacement");
            // The ten original periods (school-wide, every day, no times until the school enters them).
            e.HasData(Enumerable.Range(1, TimeSlot.SeededCount).Select(n => new TimeSlot { Id = n, Number = n, IsActive = true, UpdatedAt = SeedTime }));
        });

        ConfigureBelongings(b);

        b.Entity<PeSessionDetail>(e =>
        {
            e.ToTable("PeSessionDetails", t => t.HasCheckConstraint("CK_PeSessionDetails_Facility", "[Facility] IS NULL OR [Facility] BETWEEN 1 AND 3"));
            e.HasKey(x => x.TimetableAssignmentId);
            e.Property(x => x.Activity).HasMaxLength(PeSessionDetail.ActivityMaxLength);
            e.Property(x => x.Notes).HasMaxLength(PeSessionDetail.NotesMaxLength);
            e.Property(x => x.UpdatedBy).HasMaxLength(150);
            e.HasOne(x => x.Session).WithOne().HasForeignKey<PeSessionDetail>(x => x.TimetableAssignmentId).OnDelete(DeleteBehavior.Cascade);
            e.HasOne(x => x.CoTeacher).WithMany().HasForeignKey(x => x.CoTeacherId).OnDelete(DeleteBehavior.SetNull);
            e.HasIndex(x => x.CoTeacherId);
        });

        b.Entity<PeEquipmentItem>(e =>
        {
            e.ToTable("PeEquipmentItems");
            e.Property(x => x.Name).HasMaxLength(PeEquipmentItem.NameMaxLength).IsRequired();
            e.HasOne(x => x.Detail).WithMany(d => d.Equipment).HasForeignKey(x => x.TimetableAssignmentId).OnDelete(DeleteBehavior.Cascade);
            e.HasIndex(x => new { x.TimetableAssignmentId, x.SortOrder });
        });

        b.Entity<TimetableAssignment>(e =>
        {
            e.ToTable("TimetableAssignments", t =>
            {
                t.HasCheckConstraint("CK_Timetable_SchoolDay", "[Day] BETWEEN 0 AND 4");
                t.HasCheckConstraint("CK_Timetable_EndAfterStart", "[EndedOn] IS NULL OR [EndedOn] >= [StartsOn]");
                t.HasTrigger(TimetableLimitTrigger);
            });
            e.Property(x => x.Subject).HasMaxLength(TimetableAssignment.SubjectMaxLength).IsRequired();
            e.Property(x => x.Notes).HasMaxLength(TimetableAssignment.NotesMaxLength);
            e.Property(x => x.EndReason).HasMaxLength(200);
            e.Property(x => x.CreatedBy).HasMaxLength(150);
            e.Property(x => x.UpdatedBy).HasMaxLength(150);
            e.HasOne(x => x.SchoolClass).WithMany().HasForeignKey(x => x.SchoolClassId).OnDelete(DeleteBehavior.Restrict);
            e.HasOne(x => x.TimeSlot).WithMany().HasForeignKey(x => x.TimeSlotId).OnDelete(DeleteBehavior.Restrict);
            e.HasOne(x => x.Department).WithMany().HasForeignKey(x => x.DepartmentId).OnDelete(DeleteBehavior.Restrict);
            e.HasOne(x => x.Teacher).WithMany().HasForeignKey(x => x.TeacherId).IsRequired(false).OnDelete(DeleteBehavior.Restrict);
            // One current session per class slot, and a teacher in one class per slot (unassigned lessons have no teacher to clash).
            e.HasIndex(x => new { x.SchoolClassId, x.Day, x.TimeSlotId }).IsUnique().HasFilter("[EndedOn] IS NULL").HasDatabaseName("UX_Timetable_ClassSlot");
            e.HasIndex(x => new { x.TeacherId, x.Day, x.TimeSlotId }).IsUnique().HasFilter("[EndedOn] IS NULL AND [TeacherId] IS NOT NULL").HasDatabaseName("UX_Timetable_TeacherSlot");
            e.HasIndex(x => new { x.TeacherId, x.StartsOn, x.EndedOn });
        });

        b.Entity<MorningRevisionRecord>(e =>
        {
            e.ToTable("MorningRevisionRecords", t => t.HasCheckConstraint("CK_MorningRevision_ExitAfterEntry",
                "[EntryTime] IS NULL OR [ExitTime] IS NULL OR [ExitTime] > [EntryTime]"));
            e.Property(x => x.Lesson).HasMaxLength(MorningRevisionRecord.LessonMaxLength).IsRequired();
            e.Property(x => x.CreatedBy).HasMaxLength(150);
            e.Property(x => x.UpdatedBy).HasMaxLength(150);
            // A session with revision records is not deleted (they are kept as history); classes and staff are never deleted with them.
            e.HasOne(x => x.DutyAssignment).WithMany().HasForeignKey(x => x.DutyAssignmentId).OnDelete(DeleteBehavior.Restrict);
            e.HasOne(x => x.SchoolClass).WithMany().HasForeignKey(x => x.SchoolClassId).OnDelete(DeleteBehavior.Restrict);
            e.HasOne(x => x.Teacher).WithMany().HasForeignKey(x => x.TeacherId).OnDelete(DeleteBehavior.Restrict);
            e.HasIndex(x => x.DutyAssignmentId);
            e.HasIndex(x => new { x.TeacherId, x.DutyAssignmentId });
        });

        b.Entity<TimetableImport>(e =>
        {
            e.ToTable("TimetableImports");
            e.Property(x => x.FileName).HasMaxLength(TimetableImport.FileNameMaxLength).IsRequired();
            e.Property(x => x.SheetName).HasMaxLength(TimetableImport.SheetMaxLength);
            e.Property(x => x.ImportedBy).HasMaxLength(150);
            e.HasOne(x => x.SchoolClass).WithMany().HasForeignKey(x => x.SchoolClassId).OnDelete(DeleteBehavior.Restrict);
            e.HasOne(x => x.AcademicYear).WithMany().HasForeignKey(x => x.AcademicYearId).OnDelete(DeleteBehavior.Restrict);
            e.HasIndex(x => new { x.SchoolClassId, x.ImportedAt });
        });

        b.Entity<DepartmentHeadAssignment>(e =>
        {
            e.ToTable("DepartmentHeadAssignments", t => t.HasCheckConstraint("CK_DepartmentHeads_CurrentHasNoEnd", "[IsCurrent] = 0 OR [EndedAt] IS NULL"));
            e.Property(x => x.EndReason).HasMaxLength(DepartmentHeadAssignment.NoteMaxLength);
            e.Property(x => x.Note).HasMaxLength(DepartmentHeadAssignment.NoteMaxLength);
            e.Property(x => x.AssignedBy).HasMaxLength(150);
            e.HasOne(x => x.Department).WithMany(d => d.HeadAssignments).HasForeignKey(x => x.DepartmentId).OnDelete(DeleteBehavior.Cascade);
            // History belongs to the person: it goes only if the staff record itself is deleted (a current HOD cannot be deleted).
            e.HasOne(x => x.Teacher).WithMany().HasForeignKey(x => x.TeacherId).OnDelete(DeleteBehavior.Cascade);
            // Exactly one active HOD per department, and one department per active HOD.
            e.HasIndex(x => x.DepartmentId).IsUnique().HasFilter("[IsCurrent] = 1").HasDatabaseName("UX_DepartmentHead_CurrentPerDepartment");
            e.HasIndex(x => x.TeacherId).IsUnique().HasFilter("[IsCurrent] = 1").HasDatabaseName("UX_DepartmentHead_CurrentPerTeacher");
            e.HasIndex(x => new { x.DepartmentId, x.AssignedAt });
        });

        b.Entity<ManagementMember>(e =>
        {
            e.Property(x => x.Email).HasMaxLength(ManagementMember.EmailMaxLength);
            // One holder per Management Team position.
            e.HasIndex(x => x.Position).IsUnique().HasFilter("[Position] IS NOT NULL").HasDatabaseName("UX_StaffMembers_ManagementPosition");
            e.HasOne(x => x.CustomPosition).WithMany().HasForeignKey(x => x.CustomPositionId).OnDelete(DeleteBehavior.Restrict);
            e.HasIndex(x => x.CustomPositionId).IsUnique().HasFilter("[CustomPositionId] IS NOT NULL").HasDatabaseName("UX_StaffMembers_CustomPosition");
        });

        b.Entity<ManagementCustomPosition>(e =>
        {
            e.ToTable("ManagementCustomPositions");
            e.Property(x => x.Title).HasMaxLength(ManagementCustomPosition.TitleMaxLength).IsRequired();
            e.Property(x => x.NormalizedTitle).HasMaxLength(ManagementCustomPosition.TitleMaxLength).IsRequired();
            e.Property(x => x.CreatedBy).HasMaxLength(150);
            e.HasIndex(x => x.NormalizedTitle).IsUnique().HasDatabaseName("UX_ManagementCustomPositions_Title");
        });

        b.Entity<ManagementTask>(e =>
        {
            e.ToTable("ManagementTasks", t =>
            {
                t.HasCheckConstraint("CK_ManagementTasks_Status", "[Status] BETWEEN 1 AND 5");
                t.HasCheckConstraint("CK_ManagementTasks_Priority", "[Priority] BETWEEN 1 AND 4");
                t.HasCheckConstraint("CK_ManagementTasks_TimeNeedsDate", "[DueTime] IS NULL OR [DueDate] IS NOT NULL");
            });
            e.Property(x => x.Title).HasMaxLength(ManagementTask.TitleMaxLength).IsRequired();
            e.Property(x => x.Description).HasMaxLength(ManagementTask.TextMaxLength);
            e.Property(x => x.Notes).HasMaxLength(ManagementTask.TextMaxLength);
            e.Property(x => x.CreatedBy).HasMaxLength(150);
            e.Property(x => x.UpdatedBy).HasMaxLength(150);
            // A new task is To Do with Medium priority (the entity's initial values and the column defaults agree). Neither
            // enum has a member 0, so 0 means "not set" and the database default applies; any real value is always sent.
            e.Property(x => x.Status).HasDefaultValue(ManagementTaskStatus.ToDo).HasSentinel((ManagementTaskStatus)0);
            e.Property(x => x.Priority).HasDefaultValue(TaskPriority.Medium).HasSentinel((TaskPriority)0);
            // Executor, reviewer and creator are staff records (any kind). A staff member a task refers to cannot be
            // deleted: the services refuse first, and these restrict keys back that up.
            e.HasOne(x => x.AssignedTo).WithMany().HasForeignKey(x => x.AssignedToId).OnDelete(DeleteBehavior.Restrict);
            e.HasOne(x => x.Reviewer).WithMany().HasForeignKey(x => x.ReviewerId).OnDelete(DeleteBehavior.Restrict);
            e.HasOne(x => x.Creator).WithMany().HasForeignKey(x => x.CreatedById).OnDelete(DeleteBehavior.Restrict);
            e.HasIndex(x => new { x.AssignedToId, x.Status });
            e.HasIndex(x => x.ReviewerId);
            e.HasIndex(x => x.CreatedById);
            e.HasIndex(x => new { x.Status, x.DueDate });
        });

        b.Entity<ManagementTaskHistory>(e =>
        {
            e.ToTable("ManagementTaskHistory");
            e.Property(x => x.TaskTitle).HasMaxLength(ManagementTask.TitleMaxLength).IsRequired();
            e.Property(x => x.Summary).HasMaxLength(Entities.ManagementTaskHistory.SummaryMaxLength).IsRequired();
            e.Property(x => x.ChangedBy).HasMaxLength(150);
            e.HasOne(x => x.StaffMember).WithMany().HasForeignKey(x => x.StaffMemberId).OnDelete(DeleteBehavior.Cascade);
            e.HasIndex(x => new { x.StaffMemberId, x.ChangedAt });
            e.HasIndex(x => x.TaskId);
        });

        b.Entity<TaskAttachment>(e =>
        {
            e.ToTable("TaskAttachments", t => t.HasCheckConstraint("CK_TaskAttachments_Purpose", "[Purpose] = 1"));
            e.Property(x => x.FileName).HasMaxLength(TaskAttachment.FileNameMaxLength).IsRequired();
            e.Property(x => x.Extension).HasMaxLength(10).IsRequired();
            e.Property(x => x.StoredName).HasMaxLength(64).IsRequired();
            e.Property(x => x.Sha256).HasMaxLength(64).IsRequired();
            e.Property(x => x.UploadedBy).HasMaxLength(150);
            // Deleting a task removes its rows (the service deletes the files).
            e.HasOne(x => x.Task).WithMany(t => t.Attachments).HasForeignKey(x => x.TaskId).OnDelete(DeleteBehavior.Cascade);
            e.HasIndex(x => x.StagingKey).IsUnique();
            e.HasIndex(x => x.StoredName).IsUnique();
            e.HasIndex(x => new { x.TaskId, x.UploadedAt });
        });

        b.Entity<StudentTransferHistory>(e =>
        {
            e.ToTable("StudentTransferHistories");
            e.Property(x => x.TransferredBy).HasMaxLength(150);
            e.HasOne(x => x.Student).WithMany().HasForeignKey(x => x.StudentId).OnDelete(DeleteBehavior.Cascade);
            e.HasOne(x => x.FromClass).WithMany().HasForeignKey(x => x.FromClassId).OnDelete(DeleteBehavior.Restrict);
            e.HasOne(x => x.ToClass).WithMany().HasForeignKey(x => x.ToClassId).OnDelete(DeleteBehavior.Restrict);
            e.HasIndex(x => new { x.StudentId, x.TransferredAt });
        });

        b.Entity<AppSetting>(e =>
        {
            e.ToTable("AppSettings");
            e.HasKey(x => x.Key);
            e.Property(x => x.Key).HasMaxLength(AppSetting.KeyMaxLength);
            e.Property(x => x.Value).HasMaxLength(AppSetting.ValueMaxLength);
        });

        ConfigureOperations(b);
        ConfigureAuditAndArrivals(b);
    }

    private static void ConfigureAuditAndArrivals(ModelBuilder b)
    {
        b.Entity<DutyAssignment>(e =>
        {
            // DutyType is the duty's main-duty catalog id, taken from its section: there is no business default, so EF always
            // writes it. The column default (Morning) only backfilled rows that existed when the column was added, and still
            // covers rows written outside EF.
            e.Property(x => x.DutyType).HasDefaultValue(DutyType.Morning).ValueGeneratedNever();
            // A new duty is Pending (initial value and column default agree). No member is 0: 0 means "not set" → the default.
            e.Property(x => x.Status).HasDefaultValue(DutyStatus.Pending).HasSentinel((DutyStatus)0);
            e.Property(x => x.AuditNotes).HasMaxLength(DutyAssignment.NotesMaxLength);
            e.Property(x => x.IssuesEncountered).HasMaxLength(DutyAssignment.NotesMaxLength);
            e.Property(x => x.CreatedBy).HasMaxLength(150);
            e.Property(x => x.UpdatedBy).HasMaxLength(150);
            e.HasIndex(x => new { x.DutyDate, x.Status });
            e.HasIndex(x => x.DutyType);
        });

        b.Entity<DutyAudit>(e =>
        {
            e.ToTable("DutyAudits");
            e.Property(x => x.Description).HasMaxLength(DutyAssignment.DescriptionMaxLength).IsRequired();
            e.Property(x => x.Summary).HasMaxLength(DutyAudit.SummaryMaxLength).IsRequired();
            e.Property(x => x.ChangedBy).HasMaxLength(150);
            e.HasIndex(x => new { x.DutyAssignmentId, x.ChangedAt });
            e.HasIndex(x => x.DutyDate);
        });

        b.Entity<DutyStaffAssignment>(e =>
        {
            e.ToTable("DutyStaffAssignments", t => t.HasCheckConstraint("CK_DutyStaffAssignments_Role", "[Role] IN (1, 2)"));
            e.Property(x => x.EndReason).HasMaxLength(DutyStaffAssignment.EndReasonMaxLength);
            e.Property(x => x.AssignedBy).HasMaxLength(150);
            e.HasOne(x => x.DutyAssignment).WithMany(d => d.StaffAssignments).HasForeignKey(x => x.DutyAssignmentId).OnDelete(DeleteBehavior.Cascade);
            e.HasOne(x => x.StaffMember).WithMany().HasForeignKey(x => x.StaffMemberId).OnDelete(DeleteBehavior.Restrict);
            // At most one current primary and one current backup per duty session.
            e.HasIndex(x => new { x.DutyAssignmentId, x.Role }).IsUnique().HasFilter("[IsCurrent] = 1").HasDatabaseName("UX_DutyStaff_CurrentRole");
            e.HasIndex(x => new { x.StaffMemberId, x.AssignedAt });
        });

        b.Entity<StaffDutyFeedback>(e =>
        {
            e.ToTable("StaffDutyFeedback", t => t.HasCheckConstraint("CK_StaffDutyFeedback_Rating", "[Rating] BETWEEN 1 AND 5"));
            e.Property(x => x.Feedback).HasMaxLength(StaffDutyFeedback.FeedbackMaxLength).IsRequired();
            e.Property(x => x.Strengths).HasMaxLength(StaffDutyFeedback.ListMaxLength);
            e.Property(x => x.Issues).HasMaxLength(StaffDutyFeedback.ListMaxLength);
            e.Property(x => x.RecordedBy).HasMaxLength(150);
            // Evaluations are history: an assignment with evaluations cannot be removed.
            e.HasOne(x => x.DutyStaffAssignment).WithMany(a => a.Feedback).HasForeignKey(x => x.DutyStaffAssignmentId).OnDelete(DeleteBehavior.Restrict);
            e.HasOne(x => x.Evaluator).WithMany().HasForeignKey(x => x.EvaluatorStaffId).OnDelete(DeleteBehavior.Restrict);
            e.HasIndex(x => new { x.DutyStaffAssignmentId, x.CreatedAt });
        });

        b.Entity<StudentArrivalRecord>(e =>
        {
            e.ToTable("StudentArrivalRecords", t =>
            {
                t.HasCheckConstraint("CK_StudentArrivals_PresentHasTime", "[Status] <> 1 OR [ArrivalTime] IS NOT NULL");
                // Absent is never Late. An arrival after the late cutoff is Absent and keeps its real arrival time.
                t.HasCheckConstraint("CK_StudentArrivals_AbsentNotLate", "[Status] <> 2 OR [LateStatus] IS NULL");
            });
            e.Property(x => x.ArrivalLocation).HasMaxLength(StudentArrivalRecord.LocationMaxLength);
            e.Property(x => x.Notes).HasMaxLength(StudentArrivalRecord.NotesMaxLength);
            e.Property(x => x.RecordedBy).HasMaxLength(150);
            e.HasOne(x => x.Student).WithMany().HasForeignKey(x => x.StudentId).OnDelete(DeleteBehavior.Restrict);
            e.HasOne(x => x.SchoolClass).WithMany().HasForeignKey(x => x.SchoolClassId).OnDelete(DeleteBehavior.Restrict);
            e.HasOne(x => x.ReceivedBy).WithMany().HasForeignKey(x => x.ReceivedByStaffId).OnDelete(DeleteBehavior.Restrict);
            // One record per student per day; changes go through the correction workflow.
            e.HasIndex(x => new { x.StudentId, x.ArrivalDate }).IsUnique().HasDatabaseName("UX_StudentArrival_StudentDay");
            e.HasIndex(x => new { x.ArrivalDate, x.SchoolClassId });
        });

        b.Entity<StudentArrivalCorrection>(e =>
        {
            e.ToTable("StudentArrivalCorrections");
            e.Property(x => x.Before).HasMaxLength(StudentArrivalCorrection.TextMaxLength).IsRequired();
            e.Property(x => x.After).HasMaxLength(StudentArrivalCorrection.TextMaxLength).IsRequired();
            e.Property(x => x.Reason).HasMaxLength(StudentArrivalCorrection.ReasonMaxLength).IsRequired();
            e.Property(x => x.CorrectedBy).HasMaxLength(150);
            e.HasOne(x => x.Record).WithMany(r => r.Corrections).HasForeignKey(x => x.StudentArrivalRecordId).OnDelete(DeleteBehavior.Restrict);
        });
    }

    private static void ConfigureOperations(ModelBuilder b)
    {
        b.Entity<DutyAssignment>(e =>
        {
            e.ToTable("DutyAssignments", t =>
            {
                t.HasCheckConstraint("CK_DutyAssignments_Time", "[EndTime] > [StartTime]");
                t.HasCheckConstraint("CK_DutyAssignments_BackupNotPrimary", "[BackupStaffId] IS NULL OR [BackupStaffId] <> [PrimaryStaffId]");
            });
            e.Property(x => x.Description).HasMaxLength(DutyAssignment.DescriptionMaxLength).IsRequired();
            e.Property(x => x.Location).HasMaxLength(DutyAssignment.LocationMaxLength);
            e.Property(x => x.Notes).HasMaxLength(DutyAssignment.NotesMaxLength);
            e.HasOne(x => x.PrimaryStaff).WithMany().HasForeignKey(x => x.PrimaryStaffId).OnDelete(DeleteBehavior.Restrict);
            e.HasOne(x => x.BackupStaff).WithMany().HasForeignKey(x => x.BackupStaffId).OnDelete(DeleteBehavior.Restrict);
            e.HasIndex(x => new { x.DutyDate, x.Component });
            e.HasIndex(x => x.PrimaryStaffId);
            e.HasIndex(x => x.BackupStaffId);
        });

        b.Entity<DutyAssignmentClass>(e =>
        {
            e.ToTable("DutyAssignmentClasses");
            e.HasKey(x => new { x.DutyAssignmentId, x.SchoolClassId });
            e.HasOne(x => x.DutyAssignment).WithMany(d => d.Classes).HasForeignKey(x => x.DutyAssignmentId).OnDelete(DeleteBehavior.Cascade);
            // A class used by a duty cannot be deleted (ClassService explains this and offers deactivation).
            e.HasOne(x => x.SchoolClass).WithMany().HasForeignKey(x => x.SchoolClassId).OnDelete(DeleteBehavior.Restrict);
        });

        // ---- Duty schedules: Sub-Duty definitions (ids = DutyComponent codes), versioned schedules, uncovered reports.
        // Main Duties: the original three keep their DutyType numbers, names and slugs; Add Duty adds more.
        b.Entity<DutyMainDuty>(e =>
        {
            e.Property(x => x.Id).ValueGeneratedNever();
            e.Property(x => x.Name).HasMaxLength(DutyMainDuty.NameMaxLength).IsRequired();
            e.Property(x => x.Slug).HasMaxLength(DutyMainDuty.SlugMaxLength).IsRequired();
            e.Property(x => x.Summary).HasMaxLength(DutyMainDuty.SummaryMaxLength).IsRequired();
            e.Property(x => x.Icon).HasMaxLength(DutyMainDuty.IconMaxLength).IsRequired();
            e.Property(x => x.CreatedBy).HasMaxLength(150);
            e.HasIndex(x => x.Slug).IsUnique();
            e.HasIndex(x => x.Name).IsUnique();
            var seeded = new DateTime(2026, 11, 16, 0, 0, 0, DateTimeKind.Utc);
            e.HasData(
                new DutyMainDuty { Id = (int)DutyType.Morning, Name = "Morning Duty", Slug = "morning", Icon = "shield-check", SortOrder = 1, CreatedAt = seeded,
                    Summary = "Students arrival check, morning revision in the classrooms and the morning assembly line-up." },
                new DutyMainDuty { Id = (int)DutyType.Midday, Name = "Midday Duty", Slug = "midday", Icon = "sun", SortOrder = 2, CreatedAt = seeded,
                    Summary = "Break supervision by stage: Pre-K / KG1, KG2, Lower and Upper Elementary, Middle / High School." },
                new DutyMainDuty { Id = (int)DutyType.Dismissal, Name = "Dismissal Duty", Slug = "dismissal", Icon = "door", SortOrder = 3, CreatedAt = seeded,
                    Summary = "End-of-day duties: students leaving by bus and pickup at the gates." });
        });

        b.Entity<DutySection>(e =>
        {
            e.ToTable("DutySections");
            e.Property(x => x.Id).ValueGeneratedNever(); // the DutyComponent code, assigned by the service
            e.Property(x => x.Name).HasMaxLength(DutySection.NameMaxLength).IsRequired();
            e.Property(x => x.Slug).HasMaxLength(DutySection.SlugMaxLength).IsRequired();
            e.Property(x => x.Summary).HasMaxLength(DutySection.SummaryMaxLength).IsRequired();
            e.Property(x => x.Icon).HasMaxLength(DutySection.IconMaxLength).IsRequired();
            e.Property(x => x.Grades).HasMaxLength(DutySection.GradesMaxLength);
            e.Property(x => x.CreatedBy).HasMaxLength(150);
            e.HasIndex(x => x.Slug).IsUnique();
            var seeded = new DateTime(2026, 11, 16, 0, 0, 0, DateTimeKind.Utc);
            e.HasData(
                new DutySection { Id = 1, DutyType = DutyType.Morning, Slug = "students-arrival", Name = "Students Arrival Check", Summary = "Staff on duty while students arrive at school.", Icon = "users", SortOrder = 1, CreatedAt = seeded },
                new DutySection { Id = 2, DutyType = DutyType.Morning, Slug = "in-class-morning", Name = "Morning Revision", Summary = "Classroom revision before the first lesson: which teacher revised which lesson with which class, and when they entered and left.", Icon = "door", HasClasses = true, SortOrder = 2, CreatedAt = seeded },
                new DutySection { Id = 3, DutyType = DutyType.Morning, Slug = "morning-assembly", Name = "Morning Assembly (Line) / Proadcast", Summary = "Assembly line-up and proadcast duty.", Icon = "activity", DetailsPending = true, SortOrder = 3, CreatedAt = seeded },
                new DutySection { Id = 8, DutyType = DutyType.Midday, Slug = "prek-kg1", Name = "Pre-K / KG1", Summary = "Break supervision for Pre-K and KG1.", Icon = "school", Grades = "Grades Pre-K and KG1", SortOrder = 1, CreatedAt = seeded },
                new DutySection { Id = 7, DutyType = DutyType.Midday, Slug = "kg2", Name = "KG2", Summary = "Break supervision for KG2.", Icon = "school", Grades = "Grade KG2", SortOrder = 2, CreatedAt = seeded },
                new DutySection { Id = 6, DutyType = DutyType.Midday, Slug = "lower-elementary", Name = "Lower Elementary", Summary = "Break supervision for grades 1–3.", Icon = "users", Grades = "Grades 1–3", SortOrder = 3, CreatedAt = seeded },
                new DutySection { Id = 5, DutyType = DutyType.Midday, Slug = "upper-elementary", Name = "Upper Elementary", Summary = "Break supervision for grades 4–6.", Icon = "users", Grades = "Grades 4–6", SortOrder = 4, CreatedAt = seeded },
                new DutySection { Id = 4, DutyType = DutyType.Midday, Slug = "middle-high-break", Name = "Middle / High School Break", Summary = "Break supervision for grades 7–10.", Icon = "users", Grades = "Grades 7–10", SortOrder = 5, CreatedAt = seeded },
                new DutySection { Id = 9, DutyType = DutyType.Dismissal, Slug = "bus", Name = "Bus", Summary = "Staff seeing students onto the school buses. Gate and bus details go in location and notes.", Icon = "door", SortOrder = 1, CreatedAt = seeded },
                new DutySection { Id = 10, DutyType = DutyType.Dismissal, Slug = "pickup", Name = "Pickup", Summary = "Staff handing students over to parents at pickup. Gate details go in location and notes.", Icon = "user", SortOrder = 2, CreatedAt = seeded });
        });

        b.Entity<DutySectionSchedule>(e =>
        {
            e.ToTable("DutySectionSchedules", t => t.HasCheckConstraint("CK_DutySectionSchedules_Times", "[EndTime] > [StartTime]"));
            e.Property(x => x.CreatedBy).HasMaxLength(150);
            e.HasOne(x => x.Section).WithMany(s => s.Schedules).HasForeignKey(x => x.DutySectionId).OnDelete(DeleteBehavior.Restrict);
            e.HasOne(x => x.Department).WithMany().HasForeignKey(x => x.DepartmentId).OnDelete(DeleteBehavior.Restrict);
            e.HasIndex(x => new { x.DutySectionId, x.EffectiveFrom });
        });

        b.Entity<DutyMainSchedule>(e =>
        {
            e.ToTable("DutyMainSchedules", t => t.HasCheckConstraint("CK_DutyMainSchedules_Times", "[EndTime] > [StartTime]"));
            e.Property(x => x.CreatedBy).HasMaxLength(150);
            e.HasIndex(x => new { x.DutyType, x.EffectiveFrom });
        });

        b.Entity<DutyCoverageReport>(e =>
        {
            e.ToTable("DutyCoverageReports");
            e.Property(x => x.Area).HasMaxLength(DutyCoverageReport.AreaMaxLength).IsRequired();
            e.Property(x => x.Notes).HasMaxLength(DutyCoverageReport.NotesMaxLength);
            e.Property(x => x.RecordedBy).HasMaxLength(150);
            e.HasIndex(x => new { x.DutyDate, x.Component });
            e.HasIndex(x => x.DutyAssignmentId);
            e.HasIndex(x => x.SupersedesId);
        });

        b.Entity<DutyBackupResponse>(e =>
        {
            e.ToTable("DutyBackupResponses");
            e.Property(x => x.Note).HasMaxLength(DutyBackupResponse.NoteMaxLength);
            e.Property(x => x.RecordedBy).HasMaxLength(150);
            e.HasOne(x => x.DutyAssignment).WithMany(d => d.BackupResponses).HasForeignKey(x => x.DutyAssignmentId).OnDelete(DeleteBehavior.Cascade);
            e.HasOne(x => x.StaffMember).WithMany().HasForeignKey(x => x.StaffMemberId).OnDelete(DeleteBehavior.Restrict);
            e.HasIndex(x => new { x.DutyAssignmentId, x.RecordedAt });
        });

        b.Entity<TeacherWorkloadAssignment>(e =>
        {
            e.ToTable("TeacherWorkloadAssignments", t =>
            {
                t.HasCheckConstraint("CK_TeacherWorkloadAssignments_Periods", $"[Periods] BETWEEN 1 AND {TeacherWorkloadAssignment.MaxWeeklyPeriods}");
                t.HasCheckConstraint("CK_TeacherWorkloadAssignments_Category", "[Category] BETWEEN 1 AND 4");
                t.HasCheckConstraint("CK_TeacherWorkloadAssignments_ClassNeedsClass", "[Category] <> 1 OR [SchoolClassId] IS NOT NULL");
                t.HasCheckConstraint("CK_TeacherWorkloadAssignments_DutyLink", "[DutyAssignmentId] IS NULL OR [Category] = 3");
                // A period placed in a timetable slot is exactly one period on one school day.
                t.HasCheckConstraint("CK_TeacherWorkloadAssignments_Slot",
                    "([Day] IS NULL AND [TimeSlotId] IS NULL) OR ([Day] BETWEEN 0 AND 4 AND [TimeSlotId] IS NOT NULL AND [Periods] = 1)");
                t.HasTrigger(WorkloadLimitTrigger);
            });
            e.HasOne(x => x.TimeSlot).WithMany().HasForeignKey(x => x.TimeSlotId).OnDelete(DeleteBehavior.Restrict);
            e.HasIndex(x => new { x.TeacherId, x.WeekStart, x.Day, x.TimeSlotId })
                .IsUnique().HasFilter("[TimeSlotId] IS NOT NULL").HasDatabaseName("UX_Workload_TeacherSlotPerWeek");
            e.Property(x => x.Description).HasMaxLength(TeacherWorkloadAssignment.DescriptionMaxLength);
            e.HasOne(x => x.Teacher).WithMany().HasForeignKey(x => x.TeacherId).OnDelete(DeleteBehavior.Restrict);
            e.HasOne(x => x.SchoolClass).WithMany().HasForeignKey(x => x.SchoolClassId).OnDelete(DeleteBehavior.Restrict);
            e.HasOne(x => x.DutyAssignment).WithMany().HasForeignKey(x => x.DutyAssignmentId).OnDelete(DeleteBehavior.Restrict);
            e.HasIndex(x => new { x.TeacherId, x.WeekStart });
            e.HasIndex(x => new { x.WeekStart, x.Category });
            // One Class row per teacher, week and class (its periods are edited, not duplicated).
            e.HasIndex(x => new { x.TeacherId, x.WeekStart, x.SchoolClassId })
                .IsUnique().HasFilter("[Category] = 1 AND [SchoolClassId] IS NOT NULL")
                .HasDatabaseName("UX_Workload_ClassPerWeek");
            // A recorded duty is counted at most once for a teacher.
            e.HasIndex(x => new { x.TeacherId, x.DutyAssignmentId })
                .IsUnique().HasFilter("[DutyAssignmentId] IS NOT NULL")
                .HasDatabaseName("UX_Workload_DutyOnce");
        });

        b.Entity<WorkloadAssignmentHistory>(e =>
        {
            e.ToTable("WorkloadAssignmentHistory");
            e.Property(x => x.Summary).HasMaxLength(WorkloadAssignmentHistory.SummaryMaxLength).IsRequired();
            e.Property(x => x.ChangedBy).HasMaxLength(150);
            // The log belongs to the teacher: it goes only if the teacher record itself is deleted.
            e.HasOne(x => x.Teacher).WithMany().HasForeignKey(x => x.TeacherId).OnDelete(DeleteBehavior.Cascade);
            e.HasIndex(x => new { x.TeacherId, x.ChangedAt });
        });
    }

    private static void ConfigureBelongings(ModelBuilder b)
    {
        const string status = "BETWEEN 1 AND 3";
        b.Entity<AcademicYear>(e =>
        {
            e.ToTable("AcademicYears");
            e.Property(x => x.Name).HasMaxLength(AcademicYear.NameMaxLength).IsRequired();
            e.HasIndex(x => x.Name).IsUnique();
        });
        b.Entity<AcademicQuarter>(e =>
        {
            e.ToTable("AcademicQuarters", t =>
            {
                t.HasCheckConstraint("CK_AcademicQuarters_Number", "[Number] BETWEEN 1 AND 4");
                t.HasCheckConstraint("CK_AcademicQuarters_Dates", "([StartDate] IS NULL AND [EndDate] IS NULL) OR ([StartDate] IS NOT NULL AND [EndDate] IS NOT NULL AND [EndDate] >= [StartDate])");
                t.HasCheckConstraint("CK_AcademicQuarters_CalendarDates", "([CalendarStartDate] IS NULL AND [CalendarEndDate] IS NULL) OR ([CalendarStartDate] IS NOT NULL AND [CalendarEndDate] IS NOT NULL AND [CalendarEndDate] >= [CalendarStartDate])");
            });
            e.Property(x => x.Name).HasMaxLength(AcademicQuarter.NameMaxLength).IsRequired();
            e.HasOne(x => x.AcademicYear).WithMany(y => y.Quarters).HasForeignKey(x => x.AcademicYearId).OnDelete(DeleteBehavior.Cascade);
            e.HasIndex(x => new { x.AcademicYearId, x.Number }).IsUnique();
        });
        b.Entity<SchoolCalendarEvent>(e =>
        {
            e.ToTable("SchoolCalendarEvents", t =>
            {
                t.HasCheckConstraint("CK_SchoolCalendarEvents_Color", "[Color] BETWEEN 0 AND 9");
                t.HasCheckConstraint("CK_SchoolCalendarEvents_Dates", "[EndDate] IS NULL OR ([StartDate] IS NOT NULL AND [EndDate] >= [StartDate])");
            });
            e.Property(x => x.Title).HasMaxLength(SchoolCalendarEvent.TitleMaxLength).IsRequired();
            e.Property(x => x.DateLabel).HasMaxLength(SchoolCalendarEvent.DateLabelMaxLength);
            e.Property(x => x.AccentText).HasMaxLength(SchoolCalendarEvent.AccentMaxLength);
            e.Property(x => x.Notes).HasMaxLength(SchoolCalendarEvent.NotesMaxLength);
            e.Ignore(x => x.LastDate);
            e.HasOne(x => x.AcademicYear).WithMany().HasForeignKey(x => x.AcademicYearId).OnDelete(DeleteBehavior.Cascade);
            e.HasIndex(x => new { x.AcademicYearId, x.ListMonth, x.SortOrder });
            e.Property(x => x.HiddenFromStudents).HasDefaultValue(false);
        });
        b.Entity<SchoolCalendarMark>(e =>
        {
            e.ToTable("SchoolCalendarMarks", t => t.HasCheckConstraint("CK_SchoolCalendarMarks_Color", "[Color] BETWEEN 1 AND 9"));
            e.HasOne(x => x.AcademicYear).WithMany().HasForeignKey(x => x.AcademicYearId).OnDelete(DeleteBehavior.Cascade);
            e.HasIndex(x => new { x.AcademicYearId, x.Date }).IsUnique();
        });
        b.Entity<BelongingsRecord>(e =>
        {
            e.ToTable("BelongingsRecords", t =>
            {
                foreach (var c in new[] { "Jacket", "SchoolBag", "PencilCase", "WaterFlask", "LunchBox" })
                    t.HasCheckConstraint($"CK_BelongingsRecords_{c}", $"[{c}] IS NULL OR [{c}] {status}");
            });
            e.Property(x => x.Notes).HasMaxLength(BelongingsRecord.NotesMaxLength);
            e.Property(x => x.RecordedBy).HasMaxLength(150);
            e.Property(x => x.UpdatedBy).HasMaxLength(150);
            // Records are history: a student, class or quarter that has records is not deleted with them.
            e.HasOne(x => x.Student).WithMany().HasForeignKey(x => x.StudentId).OnDelete(DeleteBehavior.Restrict);
            e.HasOne(x => x.SchoolClass).WithMany().HasForeignKey(x => x.SchoolClassId).OnDelete(DeleteBehavior.Restrict);
            e.HasOne(x => x.Quarter).WithMany().HasForeignKey(x => x.AcademicQuarterId).OnDelete(DeleteBehavior.Restrict);
            e.HasIndex(x => new { x.StudentId, x.Date }).IsUnique().HasDatabaseName("UX_Belongings_StudentDay");
            e.HasIndex(x => new { x.AcademicQuarterId, x.Date });
        });
        b.Entity<AcademicMaterialRecord>(e =>
        {
            e.ToTable("AcademicMaterialRecords", t =>
            {
                t.HasCheckConstraint("CK_AcademicMaterials_Book", $"[Book] IS NULL OR [Book] {status}");
                t.HasCheckConstraint("CK_AcademicMaterials_CopyBook", $"[CopyBook] IS NULL OR [CopyBook] {status}");
                // Homework: null = delivered on time; Late keeps when it was handed in; a note only on Late / Not delivered.
                t.HasCheckConstraint("CK_AcademicMaterials_Homework", "[Homework] IS NULL OR [Homework] IN (2, 3)");
                t.HasCheckConstraint("CK_AcademicMaterials_HomeworkSubmittedAt",
                    "([Homework] = 2 AND [HomeworkSubmittedAt] IS NOT NULL) OR (([Homework] IS NULL OR [Homework] <> 2) AND [HomeworkSubmittedAt] IS NULL)");
                t.HasCheckConstraint("CK_AcademicMaterials_HomeworkNote", "[HomeworkNote] IS NULL OR [Homework] IN (2, 3)");
            });
            e.Property(x => x.Subject).HasMaxLength(TimetableAssignment.SubjectMaxLength).IsRequired();
            e.Property(x => x.PeriodName).HasMaxLength(AcademicMaterialRecord.PeriodMaxLength);
            e.Property(x => x.TeacherName).HasMaxLength(AcademicMaterialRecord.TeacherMaxLength);
            e.Property(x => x.Notes).HasMaxLength(AcademicMaterialRecord.NotesMaxLength);
            e.Property(x => x.HomeworkNote).HasMaxLength(AcademicMaterialRecord.NotesMaxLength);
            e.Property(x => x.RecordedBy).HasMaxLength(150);
            e.Property(x => x.UpdatedBy).HasMaxLength(150);
            e.HasOne(x => x.Record).WithMany(r => r.Materials).HasForeignKey(x => x.BelongingsRecordId).OnDelete(DeleteBehavior.Cascade);
            e.HasOne(x => x.Department).WithMany().HasForeignKey(x => x.DepartmentId).OnDelete(DeleteBehavior.Restrict);
            // Like Session Attendance: a lesson with records is ended in the timetable, never deleted.
            e.HasOne(x => x.Session).WithMany().HasForeignKey(x => x.TimetableAssignmentId).OnDelete(DeleteBehavior.Restrict);
            // Day-based rows (before lesson-based checks): one per student, date and subject.
            e.HasIndex(x => new { x.BelongingsRecordId, x.DepartmentId, x.Subject }).IsUnique()
                .HasFilter("[TimetableAssignmentId] IS NULL").HasDatabaseName("UX_AcademicMaterials_RecordSubject");
            // Lesson-based rows: one per student, date and lesson.
            e.HasIndex(x => new { x.BelongingsRecordId, x.TimetableAssignmentId }).IsUnique()
                .HasFilter("[TimetableAssignmentId] IS NOT NULL").HasDatabaseName("UX_AcademicMaterials_RecordLesson");
            e.HasIndex(x => x.TimetableAssignmentId);
        });
        b.Entity<BelongingsChange>(e =>
        {
            e.ToTable("BelongingsChanges");
            e.Property(x => x.Item).HasMaxLength(BelongingsChange.ItemMaxLength).IsRequired();
            e.Property(x => x.Context).HasMaxLength(BelongingsChange.ContextMaxLength);
            e.Property(x => x.Before).HasMaxLength(BelongingsChange.ValueMaxLength);
            e.Property(x => x.After).HasMaxLength(BelongingsChange.ValueMaxLength);
            e.Property(x => x.ChangedBy).HasMaxLength(150);
            e.HasOne(x => x.Record).WithMany().HasForeignKey(x => x.BelongingsRecordId).OnDelete(DeleteBehavior.Cascade);
            e.HasIndex(x => new { x.BelongingsRecordId, x.ChangedAt });
        });
        b.Entity<BelongingsNoteHistory>(e =>
        {
            e.ToTable("BelongingsNoteHistory");
            e.Property(x => x.PreviousNotes).HasMaxLength(BelongingsRecord.NotesMaxLength);
            e.Property(x => x.ChangedBy).HasMaxLength(150);
            e.HasOne(x => x.Record).WithMany().HasForeignKey(x => x.BelongingsRecordId).OnDelete(DeleteBehavior.Cascade);
            e.HasIndex(x => new { x.BelongingsRecordId, x.ChangedAt });
        });

        // ---------------------------------------------------------------- two-level attendance
        b.Entity<SchoolHoliday>(e =>
        {
            e.ToTable("SchoolHolidays", t => t.HasCheckConstraint("CK_SchoolHolidays_Range", "[EndDate] >= [StartDate]"));
            e.Property(x => x.Name).HasMaxLength(SchoolHoliday.NameMaxLength).IsRequired();
            e.Property(x => x.CreatedBy).HasMaxLength(150);
            e.HasIndex(x => new { x.StartDate, x.EndDate });
        });

        b.Entity<SessionAttendanceRecord>(e =>
        {
            e.ToTable("SessionAttendanceRecords", t =>
                t.HasCheckConstraint("CK_SessionAttendance_Status", "[Status] BETWEEN 1 AND 4"));
            e.Property(x => x.Notes).HasMaxLength(SessionAttendanceRecord.NotesMaxLength);
            e.Property(x => x.RecordedBy).HasMaxLength(150);
            e.Property(x => x.UpdatedBy).HasMaxLength(150);
            // History is kept: neither the student, the lesson nor the class can be deleted under a record.
            e.HasOne(x => x.Student).WithMany().HasForeignKey(x => x.StudentId).OnDelete(DeleteBehavior.Restrict);
            e.HasOne(x => x.Session).WithMany().HasForeignKey(x => x.TimetableAssignmentId).OnDelete(DeleteBehavior.Restrict);
            e.HasOne(x => x.SchoolClass).WithMany().HasForeignKey(x => x.SchoolClassId).OnDelete(DeleteBehavior.Restrict);
            // One record per student per lesson per date; changes are corrections of it.
            e.HasIndex(x => new { x.StudentId, x.TimetableAssignmentId, x.SessionDate }).IsUnique().HasDatabaseName("UX_SessionAttendance_StudentLessonDay");
            e.HasIndex(x => new { x.TimetableAssignmentId, x.SessionDate });
            e.HasIndex(x => new { x.SessionDate, x.SchoolClassId });
        });

        b.Entity<SessionAttendanceCorrection>(e =>
        {
            e.ToTable("SessionAttendanceCorrections");
            e.Property(x => x.Before).HasMaxLength(SessionAttendanceCorrection.TextMaxLength).IsRequired();
            e.Property(x => x.After).HasMaxLength(SessionAttendanceCorrection.TextMaxLength).IsRequired();
            e.Property(x => x.Reason).HasMaxLength(SessionAttendanceCorrection.ReasonMaxLength);
            e.Property(x => x.CorrectedBy).HasMaxLength(150);
            e.HasOne(x => x.Record).WithMany(r => r.Corrections).HasForeignKey(x => x.SessionAttendanceRecordId).OnDelete(DeleteBehavior.Restrict);
            e.HasIndex(x => new { x.SessionAttendanceRecordId, x.CorrectedAt });
        });

        b.Entity<SessionCancellation>(e =>
        {
            e.ToTable("SessionCancellations");
            e.Property(x => x.Reason).HasMaxLength(SessionCancellation.ReasonMaxLength).IsRequired();
            e.Property(x => x.CancelledBy).HasMaxLength(150);
            e.HasOne(x => x.Session).WithMany().HasForeignKey(x => x.TimetableAssignmentId).OnDelete(DeleteBehavior.Restrict);
            e.HasIndex(x => new { x.TimetableAssignmentId, x.SessionDate }).IsUnique().HasDatabaseName("UX_SessionCancellation_LessonDay");
            e.HasIndex(x => x.SessionDate);
        });

        b.Entity<AttendanceAlert>(e =>
        {
            e.ToTable("AttendanceAlerts", t =>
            {
                t.HasCheckConstraint("CK_AttendanceAlerts_Dates", "[LastDate] >= [FirstDate]");
                t.HasCheckConstraint("CK_AttendanceAlerts_SessionLink", "[Type] <> 2 OR [TimetableAssignmentId] IS NOT NULL");
            });
            e.Property(x => x.Key).HasMaxLength(AttendanceAlert.KeyMaxLength).IsRequired();
            e.Property(x => x.AbsenceDates).HasMaxLength(AttendanceAlert.DatesMaxLength);
            e.Property(x => x.Resolution).HasMaxLength(AttendanceAlert.ResolutionMaxLength);
            e.Property(x => x.ResolvedBy).HasMaxLength(150);
            // Alerts are derived from attendance records (which already block deleting a student); an alert
            // left on a student removed by other means (e.g. remove-test-data) goes with the student.
            e.HasOne(x => x.Student).WithMany().HasForeignKey(x => x.StudentId).OnDelete(DeleteBehavior.Cascade);
            e.HasOne(x => x.SchoolClass).WithMany().HasForeignKey(x => x.SchoolClassId).OnDelete(DeleteBehavior.Restrict);
            e.HasOne(x => x.Session).WithMany().HasForeignKey(x => x.TimetableAssignmentId).OnDelete(DeleteBehavior.Restrict);
            // Duplicate prevention: one alert per situation (see AttendanceAlertService keys).
            e.HasIndex(x => x.Key).IsUnique().HasDatabaseName("UX_AttendanceAlert_Key");
            e.HasIndex(x => new { x.Status, x.Type, x.LastDate });
            e.HasIndex(x => new { x.StudentId, x.Type });
        });

        b.Entity<AttendanceAlertEvent>(e =>
        {
            e.ToTable("AttendanceAlertEvents");
            e.Property(x => x.Text).HasMaxLength(AttendanceAlertEvent.TextMaxLength).IsRequired();
            e.Property(x => x.By).HasMaxLength(150);
            e.HasOne(x => x.Alert).WithMany(a => a.Events).HasForeignKey(x => x.AttendanceAlertId).OnDelete(DeleteBehavior.Cascade);
            e.HasIndex(x => new { x.AttendanceAlertId, x.At });
        });

        // ---------------------------------------------------------------- incidents (Behavioural / Discipline → Incident)
        b.Entity<Incident>(e =>
        {
            e.ToTable("Incidents", t =>
            {
                t.HasCheckConstraint("CK_Incidents_Severity", "[Severity] BETWEEN 1 AND 4");
                t.HasCheckConstraint("CK_Incidents_Status", "[Status] BETWEEN 1 AND 4");
                t.HasCheckConstraint("CK_Incidents_Approval", "[Approval] BETWEEN 1 AND 4");
            });
            e.Property(x => x.ReferenceId).HasMaxLength(Incident.ReferenceMaxLength).IsRequired();
            e.HasIndex(x => x.ReferenceId).IsUnique().HasDatabaseName("UX_Incident_Reference");
            e.Property(x => x.Category).HasMaxLength(Incident.CategoryMaxLength).IsRequired();
            e.Property(x => x.ReportingDepartment).HasMaxLength(Incident.DepartmentMaxLength).IsRequired();
            e.Property(x => x.SignOffSchool).HasMaxLength(Incident.NameMaxLength);
            e.Property(x => x.PreparedByText).HasMaxLength(Incident.NameMaxLength);
            e.Property(x => x.ApprovalNotes).HasMaxLength(Incident.NotesMaxLength);
            e.Property(x => x.ClosedBy).HasMaxLength(150);
            e.Property(x => x.CreatedBy).HasMaxLength(150);
            e.Property(x => x.UpdatedBy).HasMaxLength(150);
            // A report awaits approval until it is signed off (initial value and column default agree). No member is 0 (and
            // CK_Incidents_Approval allows 1–4): 0 means "not set" and the database default applies.
            e.Property(x => x.Approval).HasDefaultValue(IncidentApproval.Pending).HasSentinel((IncidentApproval)0);
            e.HasOne(x => x.PreparedBy).WithMany().HasForeignKey(x => x.PreparedByStaffId).OnDelete(DeleteBehavior.Restrict);
            e.HasOne(x => x.ReviewedBy).WithMany().HasForeignKey(x => x.ReviewedByStaffId).OnDelete(DeleteBehavior.Restrict);
            e.HasIndex(x => x.IncidentDate);
            e.HasIndex(x => new { x.Status, x.Severity });
        });

        b.Entity<IncidentStudent>(e =>
        {
            e.ToTable("IncidentStudents", t => t.HasCheckConstraint("CK_IncidentStudents_Role", "[Role] BETWEEN 1 AND 5"));
            e.Property(x => x.Involvement).HasMaxLength(IncidentStudent.InvolvementMaxLength).IsRequired();
            e.Property(x => x.RoleOther).HasMaxLength(IncidentStudent.RoleOtherMaxLength);
            e.HasOne(x => x.Incident).WithMany(i => i.Students).HasForeignKey(x => x.IncidentId).OnDelete(DeleteBehavior.Cascade);
            // Student records are never deleted under an incident (the student delete is refused instead).
            e.HasOne(x => x.Student).WithMany().HasForeignKey(x => x.StudentId).OnDelete(DeleteBehavior.Restrict);
            e.HasOne(x => x.SchoolClass).WithMany().HasForeignKey(x => x.SchoolClassId).OnDelete(DeleteBehavior.Restrict);
            e.HasIndex(x => new { x.IncidentId, x.StudentId }).IsUnique().HasDatabaseName("UX_IncidentStudent_Student");
            e.HasIndex(x => x.StudentId);
        });

        b.Entity<IncidentTimelineEntry>(e =>
        {
            e.ToTable("IncidentTimelineEntries");
            e.Property(x => x.TimePeriod).HasMaxLength(IncidentTimelineEntry.PeriodMaxLength).IsRequired();
            e.Property(x => x.Location).HasMaxLength(IncidentTimelineEntry.LocationMaxLength).IsRequired();
            e.Property(x => x.OthersPresent).HasMaxLength(IncidentTimelineEntry.OthersMaxLength);
            e.Property(x => x.Account).HasMaxLength(IncidentTimelineEntry.AccountMaxLength).IsRequired();
            e.HasOne(x => x.Incident).WithMany(i => i.Timeline).HasForeignKey(x => x.IncidentId).OnDelete(DeleteBehavior.Cascade);
            e.HasIndex(x => new { x.IncidentId, x.SortOrder });
        });

        b.Entity<IncidentTimelineStudent>(e =>
        {
            e.ToTable("IncidentTimelineStudents");
            e.HasKey(x => new { x.IncidentTimelineEntryId, x.IncidentStudentId });
            e.HasOne(x => x.Entry).WithMany(t => t.Present).HasForeignKey(x => x.IncidentTimelineEntryId).OnDelete(DeleteBehavior.Cascade);
            // Removing a student from the incident removes them from the events (NoAction avoids a second cascade path).
            e.HasOne(x => x.Student).WithMany().HasForeignKey(x => x.IncidentStudentId).OnDelete(DeleteBehavior.NoAction);
        });

        b.Entity<IncidentAction>(e =>
        {
            e.ToTable("IncidentActions", t => t.HasCheckConstraint("CK_IncidentActions_Status", "[Status] BETWEEN 1 AND 5"));
            e.Property(x => x.ActionItem).HasMaxLength(IncidentAction.ItemMaxLength).IsRequired();
            e.Property(x => x.Finding).HasMaxLength(IncidentAction.TextMaxLength).IsRequired();
            e.Property(x => x.Details).HasMaxLength(IncidentAction.TextMaxLength);
            e.Property(x => x.UpdatedBy).HasMaxLength(150);
            e.HasOne(x => x.Incident).WithMany(i => i.Actions).HasForeignKey(x => x.IncidentId).OnDelete(DeleteBehavior.Cascade);
            e.HasIndex(x => new { x.IncidentId, x.SortOrder });
        });

        b.Entity<IncidentHistory>(e =>
        {
            e.ToTable("IncidentHistory");
            e.Property(x => x.Action).HasMaxLength(IncidentHistory.ActionMaxLength).IsRequired();
            e.Property(x => x.Details).HasMaxLength(IncidentHistory.DetailsMaxLength);
            e.Property(x => x.By).HasMaxLength(150);
            e.HasOne(x => x.Incident).WithMany(i => i.History).HasForeignKey(x => x.IncidentId).OnDelete(DeleteBehavior.Cascade);
            e.HasIndex(x => new { x.IncidentId, x.At });
        });
    }

    private static DepartmentSubcategory Sub(int id, int departmentId, int? parentId, string name, int order) => new()
    {
        Id = id, DepartmentId = departmentId, ParentId = parentId, Name = name, NormalizedName = name.ToUpperInvariant(),
        IsActive = true, SortOrder = order, CreatedAt = SeedTime, UpdatedAt = SeedTime,
    };

    /// <summary>Duties → Activities: administrator-created activities (P.E. stays in its own module, not here).</summary>
    private static void ConfigureActivities(ModelBuilder b)
    {
        b.Entity<SchoolActivity>(e =>
        {
            e.ToTable("Activities");
            e.Property(x => x.Name).HasMaxLength(SchoolActivity.NameMaxLength).IsRequired();
            e.Property(x => x.NormalizedName).HasMaxLength(SchoolActivity.NameMaxLength).IsRequired();
            e.Property(x => x.Description).HasMaxLength(SchoolActivity.DescriptionMaxLength).IsRequired();
            e.Property(x => x.Category).HasMaxLength(SchoolActivity.CategoryMaxLength);
            e.Property(x => x.Icon).HasMaxLength(SchoolActivity.IconMaxLength).IsRequired();
            e.Property(x => x.Color).HasMaxLength(SchoolActivity.ColorMaxLength).IsRequired();
            e.Property(x => x.Location).HasMaxLength(SchoolActivity.LocationMaxLength);
            e.Property(x => x.IsActive).HasDefaultValue(true);
            e.Property(x => x.CreatedBy).HasMaxLength(150);
            e.Property(x => x.UpdatedBy).HasMaxLength(150);
            e.HasIndex(x => x.NormalizedName).IsUnique().HasDatabaseName("UX_Activities_Name");
            e.HasOne(x => x.Department).WithMany().HasForeignKey(x => x.DepartmentId).OnDelete(DeleteBehavior.Restrict);
        });
        b.Entity<SchoolActivityStaff>(e =>
        {
            e.ToTable("ActivityStaff");
            e.HasKey(x => new { x.SchoolActivityId, x.StaffMemberId });
            e.HasOne(x => x.Activity).WithMany(a => a.Staff).HasForeignKey(x => x.SchoolActivityId).OnDelete(DeleteBehavior.Cascade);
            e.HasOne(x => x.StaffMember).WithMany().HasForeignKey(x => x.StaffMemberId).OnDelete(DeleteBehavior.Restrict);
            e.HasIndex(x => x.StaffMemberId);
        });
        b.Entity<SchoolActivityClass>(e =>
        {
            e.ToTable("ActivityClasses");
            e.HasKey(x => new { x.SchoolActivityId, x.SchoolClassId });
            e.HasOne(x => x.Activity).WithMany(a => a.Classes).HasForeignKey(x => x.SchoolActivityId).OnDelete(DeleteBehavior.Cascade);
            e.HasOne(x => x.SchoolClass).WithMany().HasForeignKey(x => x.SchoolClassId).OnDelete(DeleteBehavior.Restrict);
            e.HasIndex(x => x.SchoolClassId);
        });
        b.Entity<SchoolActivitySchedule>(e =>
        {
            e.ToTable("ActivitySchedule", t =>
            {
                t.HasCheckConstraint("CK_ActivitySchedule_Times", "[EndTime] > [StartTime]");
                t.HasCheckConstraint("CK_ActivitySchedule_Day", "[Day] BETWEEN 0 AND 6");
            });
            e.Property(x => x.Location).HasMaxLength(SchoolActivity.LocationMaxLength);
            e.Property(x => x.Notes).HasMaxLength(SchoolActivitySchedule.NotesMaxLength);
            e.HasOne(x => x.Activity).WithMany(a => a.Schedule).HasForeignKey(x => x.SchoolActivityId).OnDelete(DeleteBehavior.Cascade);
            e.HasIndex(x => new { x.SchoolActivityId, x.Day, x.StartTime });
        });
        b.Entity<SchoolActivityHistory>(e =>
        {
            e.ToTable("ActivityHistory");
            e.Property(x => x.Action).HasMaxLength(80).IsRequired();
            e.Property(x => x.Details).HasMaxLength(SchoolActivityHistory.TextMaxLength);
            e.Property(x => x.By).HasMaxLength(150);
            e.HasOne(x => x.Activity).WithMany().HasForeignKey(x => x.SchoolActivityId).OnDelete(DeleteBehavior.Cascade);
            e.HasIndex(x => new { x.SchoolActivityId, x.At });
        });
        b.Entity<ActivitySessionCoverage>(e =>
        {
            e.ToTable("ActivitySessionCoverage", t =>
            {
                t.HasCheckConstraint("CK_ActivitySessionCoverage_Link",
                    "([Kind] = 1 AND [TimetableAssignmentId] IS NOT NULL AND [ActivityScheduleId] IS NULL) OR " +
                    "([Kind] = 2 AND [ActivityScheduleId] IS NOT NULL AND [TimetableAssignmentId] IS NULL)");
                t.HasCheckConstraint("CK_ActivitySessionCoverage_Status", "[Status] BETWEEN 1 AND 3");
            });
            e.Property(x => x.UpdatedBy).HasMaxLength(150);
            // Timetable rows are ended, never deleted (like SessionCancellations); a meeting removed from an activity's
            // schedule is no longer scheduled, so its coverage rows go with it.
            e.HasOne(x => x.Session).WithMany().HasForeignKey(x => x.TimetableAssignmentId).OnDelete(DeleteBehavior.Restrict);
            e.HasOne(x => x.Meeting).WithMany().HasForeignKey(x => x.ActivityScheduleId).OnDelete(DeleteBehavior.Cascade);
            e.HasIndex(x => new { x.TimetableAssignmentId, x.SessionDate }).IsUnique()
                .HasFilter("[TimetableAssignmentId] IS NOT NULL").HasDatabaseName("UX_ActivitySessionCoverage_Lesson");
            e.HasIndex(x => new { x.ActivityScheduleId, x.SessionDate }).IsUnique()
                .HasFilter("[ActivityScheduleId] IS NOT NULL").HasDatabaseName("UX_ActivitySessionCoverage_Meeting");
            e.HasIndex(x => x.SessionDate);
        });

        // KG class teaching teams. Class, staff and year are never deleted through these rows (Restrict): the class and
        // teacher delete services refuse while any assignment or history row points at them.
        b.Entity<ClassTeachingAssignment>(e =>
        {
            e.ToTable("ClassTeachingAssignments", t =>
            {
                t.HasCheckConstraint("CK_ClassTeachingAssignments_Role", "[Role] IN (1, 2)");
                t.HasCheckConstraint("CK_ClassTeachingAssignments_Ended",
                    "([IsActive] = 1 AND [EndedAt] IS NULL) OR ([IsActive] = 0 AND [EndedAt] IS NOT NULL)");
            });
            e.Property(x => x.IsActive).HasDefaultValue(true);
            e.Property(x => x.AssignedBy).HasMaxLength(150);
            e.Property(x => x.EndedBy).HasMaxLength(150);
            e.Property(x => x.EndReason).HasMaxLength(ClassTeachingAssignment.EndReasonMaxLength);
            e.HasOne(x => x.SchoolClass).WithMany().HasForeignKey(x => x.SchoolClassId).OnDelete(DeleteBehavior.Restrict);
            e.HasOne(x => x.StaffMember).WithMany().HasForeignKey(x => x.StaffMemberId).OnDelete(DeleteBehavior.Restrict);
            e.HasOne(x => x.AcademicYear).WithMany().HasForeignKey(x => x.AcademicYearId).OnDelete(DeleteBehavior.Restrict);
            // At most one active Homeroom Teacher per class and academic year.
            e.HasIndex(x => new { x.SchoolClassId, x.AcademicYearId }).IsUnique()
                .HasFilter("[IsActive] = 1 AND [Role] = 1").HasDatabaseName("UX_ClassTeaching_Homeroom");
            // At most one active Co-Teacher per class and academic year (same rule as the Homeroom Teacher).
            e.HasIndex(x => new { x.SchoolClassId, x.AcademicYearId }, "UX_ClassTeaching_CoTeacher").IsUnique()
                .HasFilter("[IsActive] = 1 AND [Role] = 2");
            // One active role per staff member in a class and year: never both roles.
            e.HasIndex(x => new { x.SchoolClassId, x.AcademicYearId, x.StaffMemberId }).IsUnique()
                .HasFilter("[IsActive] = 1").HasDatabaseName("UX_ClassTeaching_StaffOnce");
            e.HasIndex(x => new { x.StaffMemberId, x.AcademicYearId });
        });
        b.Entity<ClassTeachingHistory>(e =>
        {
            e.ToTable("ClassTeachingHistory", t =>
            {
                t.HasCheckConstraint("CK_ClassTeachingHistory_PreviousRole", "[PreviousRole] IS NULL OR [PreviousRole] IN (1, 2)");
                t.HasCheckConstraint("CK_ClassTeachingHistory_NewRole", "[NewRole] IS NULL OR [NewRole] IN (1, 2)");
            });
            e.Property(x => x.Details).HasMaxLength(Entities.ClassTeachingHistory.DetailsMaxLength);
            e.Property(x => x.By).HasMaxLength(150);
            e.HasOne(x => x.SchoolClass).WithMany().HasForeignKey(x => x.SchoolClassId).OnDelete(DeleteBehavior.Restrict);
            e.HasOne(x => x.StaffMember).WithMany().HasForeignKey(x => x.StaffMemberId).OnDelete(DeleteBehavior.Restrict);
            e.HasOne(x => x.AcademicYear).WithMany().HasForeignKey(x => x.AcademicYearId).OnDelete(DeleteBehavior.Restrict);
            e.HasIndex(x => new { x.SchoolClassId, x.At });
        });
    }

    public override int SaveChanges(bool acceptAllChangesOnSuccess)
    {
        CaptureStaffChanges();
        StampTimes();
        int saved;
        try { saved = base.SaveChanges(acceptAllChangesOnSuccess); }
        catch { _pendingIds = null; throw; }
        if (FillPendingIds()) base.SaveChanges(acceptAllChangesOnSuccess);
        return saved;
    }

    public override Task<int> SaveChangesAsync(bool acceptAllChangesOnSuccess, CancellationToken cancellationToken = default)
    {
        CaptureStaffChanges();
        StampTimes();
        return SaveAndFillAsync(acceptAllChangesOnSuccess, cancellationToken);
    }

    private async Task<int> SaveAndFillAsync(bool acceptAllChangesOnSuccess, CancellationToken cancellationToken)
    {
        int saved;
        try { saved = await base.SaveChangesAsync(acceptAllChangesOnSuccess, cancellationToken); }
        catch { _pendingIds = null; throw; }
        // The history rows of qualifications added in this save get the new ids (same transaction when one is open).
        if (FillPendingIds()) await base.SaveChangesAsync(acceptAllChangesOnSuccess, cancellationToken);
        return saved;
    }

    private void StampTimes()
    {
        var now = DateTime.UtcNow;
        foreach (var entry in ChangeTracker.Entries<IAuditable>())
        {
            if (entry.State == EntityState.Added)
            {
                entry.Entity.CreatedAt = now;
                entry.Entity.UpdatedAt = now;
            }
            else if (entry.State == EntityState.Modified)
            {
                entry.Property(x => x.CreatedAt).IsModified = false;
                entry.Entity.UpdatedAt = now;
            }
        }

        foreach (var entry in ChangeTracker.Entries<AppSetting>())
            if (entry.State is EntityState.Added or EntityState.Modified)
                entry.Entity.UpdatedAt = now;

        // PTC bookings keep BookedAt (not CreatedAt) as their creation time.
        foreach (var entry in ChangeTracker.Entries<PtcParentBooking>())
        {
            if (entry.State == EntityState.Added)
            {
                if (entry.Entity.BookedAt == default) entry.Entity.BookedAt = now;
                entry.Entity.UpdatedAt = now;
            }
            else if (entry.State == EntityState.Modified)
            {
                entry.Property(x => x.BookedAt).IsModified = false;
                entry.Entity.UpdatedAt = now;
            }
        }
    }
}
