using Microsoft.EntityFrameworkCore;
using SchoolManagement.Web.Entities;

namespace SchoolManagement.Web.Data;

/// <summary>
/// The administration modules' shared foundation (module grants, serial numbers, activity timeline, sensitive-access log)
/// and Student Affairs. Every reference to existing data (students, classes, staff, positions, academic years) is Restrict:
/// nothing here can delete or cascade into them, and these rows are never deleted either.
/// </summary>
public partial class SchoolDbContext
{
    public DbSet<ModuleAccessGrant> ModuleAccessGrants => Set<ModuleAccessGrant>();
    public DbSet<SerialCounter> SerialCounters => Set<SerialCounter>();
    public DbSet<ModuleActivity> ModuleActivities => Set<ModuleActivity>();
    public DbSet<SensitiveAccessLog> SensitiveAccessLogs => Set<SensitiveAccessLog>();

    public DbSet<StudentRegistration> StudentRegistrations => Set<StudentRegistration>();
    public DbSet<Guardian> Guardians => Set<Guardian>();
    public DbSet<StudentGuardian> StudentGuardians => Set<StudentGuardian>();
    public DbSet<AdmissionPeriod> AdmissionPeriods => Set<AdmissionPeriod>();
    public DbSet<AdmissionApplication> AdmissionApplications => Set<AdmissionApplication>();
    public DbSet<StudentDocumentType> StudentDocumentTypes => Set<StudentDocumentType>();
    public DbSet<StudentDocument> StudentDocuments => Set<StudentDocument>();
    public DbSet<ClearanceDepartment> ClearanceDepartments => Set<ClearanceDepartment>();
    public DbSet<StudentWithdrawal> StudentWithdrawals => Set<StudentWithdrawal>();
    public DbSet<WithdrawalClearance> WithdrawalClearances => Set<WithdrawalClearance>();
    public DbSet<DismissalRequest> DismissalRequests => Set<DismissalRequest>();
    public DbSet<IssuedCertificate> IssuedCertificates => Set<IssuedCertificate>();
    public DbSet<GuardianLegalEvidence> LegalEvidence => Set<GuardianLegalEvidence>();
    public DbSet<GuardianLegalEvidenceStudent> GuardianLegalEvidenceStudents => Set<GuardianLegalEvidenceStudent>();
    public DbSet<GuardianDuplicateProposal> GuardianDuplicateProposals => Set<GuardianDuplicateProposal>();
    public DbSet<StudentDocumentFollowUp> StudentDocumentFollowUps => Set<StudentDocumentFollowUp>();
    public DbSet<AdmissionAgeRule> AdmissionAgeRules => Set<AdmissionAgeRule>();
    public DbSet<GuardianConsent> GuardianConsents => Set<GuardianConsent>();
    public DbSet<EnrollmentRegisterEntry> EnrollmentRegister => Set<EnrollmentRegisterEntry>();

    /// <summary>Fixed timestamp of the seeded lookup rows (seed data must not change between migrations).</summary>
    private static readonly DateTime ErpSeedTime = new(2026, 12, 11, 0, 0, 0, DateTimeKind.Utc);

    private static void ConfigureErpFoundation(ModelBuilder b)
    {
        b.Entity<ModuleAccessGrant>(e =>
        {
            e.ToTable("ModuleAccessGrants", t =>
            {
                t.HasCheckConstraint("CK_ModuleAccessGrants_Module", "[Module] BETWEEN 1 AND 5");
                t.HasCheckConstraint("CK_ModuleAccessGrants_Scope",
                    "([Scope] = 1 AND [ScopeValue] IS NULL) OR ([Scope] IN (2, 3) AND [ScopeValue] IS NOT NULL)");
                t.HasCheckConstraint("CK_ModuleAccessGrants_Grantee",
                    "([GranteeKind] = 1 AND [StaffMemberId] IS NOT NULL AND [StaffPositionId] IS NULL AND [RoleType] IS NULL)"
                    + " OR ([GranteeKind] = 2 AND [StaffPositionId] IS NOT NULL AND [StaffMemberId] IS NULL AND [RoleType] IS NULL)"
                    + " OR ([GranteeKind] = 3 AND [RoleType] IS NOT NULL AND [StaffMemberId] IS NULL AND [StaffPositionId] IS NULL)");
            });
            e.Property(x => x.ScopeValue).HasMaxLength(ModuleAccessGrant.ScopeValueMaxLength);
            e.Property(x => x.TemplateKey).HasMaxLength(ModuleAccessGrant.TemplateMaxLength);
            e.Property(x => x.GrantedBy).HasMaxLength(ModuleAccessGrant.ActorMaxLength);
            e.Property(x => x.RevokedBy).HasMaxLength(ModuleAccessGrant.ActorMaxLength);
            e.HasOne(x => x.StaffMember).WithMany().HasForeignKey(x => x.StaffMemberId).OnDelete(DeleteBehavior.Restrict);
            e.HasOne(x => x.StaffPosition).WithMany().HasForeignKey(x => x.StaffPositionId).OnDelete(DeleteBehavior.Restrict);
            e.HasIndex(x => new { x.Module, x.RevokedAt });
        });

        b.Entity<SerialCounter>(e =>
        {
            e.ToTable("SerialCounters");
            e.HasKey(x => new { x.SeriesKey, x.Year });
            e.Property(x => x.SeriesKey).HasMaxLength(SerialCounter.SeriesMaxLength);
        });

        b.Entity<ModuleActivity>(e =>
        {
            e.ToTable("ModuleActivities");
            e.Property(x => x.RecordType).HasMaxLength(ModuleActivity.RecordTypeMaxLength);
            e.Property(x => x.Action).HasMaxLength(ModuleActivity.ActionMaxLength);
            e.Property(x => x.Summary).HasMaxLength(ModuleActivity.SummaryMaxLength);
            e.Property(x => x.Actor).HasMaxLength(ModuleActivity.ActorMaxLength);
            e.HasIndex(x => new { x.Module, x.RecordType, x.RecordId, x.At });
            e.HasIndex(x => new { x.Module, x.At });
        });

        b.Entity<SensitiveAccessLog>(e =>
        {
            // Action 1–6 (SensitiveAccessAction); empty on rows of callers that record views only. SubjectStudentId and
            // BreakGlassSessionId have no foreign keys: a log row never depends on, or blocks changes to, another record.
            e.ToTable("SensitiveAccessLogs", t => t.HasCheckConstraint("CK_SensitiveAccessLogs_Action", "[Action] IS NULL OR [Action] BETWEEN 1 AND 6"));
            e.Property(x => x.RecordType).HasMaxLength(SensitiveAccessLog.RecordTypeMaxLength);
            e.Property(x => x.Section).HasMaxLength(SensitiveAccessLog.SectionMaxLength);
            e.Property(x => x.Actor).HasMaxLength(SensitiveAccessLog.ActorMaxLength);
            e.Property(x => x.IpAddress).HasMaxLength(SensitiveAccessLog.IpMaxLength);
            e.Property(x => x.Reason).HasMaxLength(SensitiveAccessLog.ReasonMaxLength);
            e.HasIndex(x => new { x.Module, x.RecordType, x.RecordId, x.At });
            // Health & Clinic access log: by student, by break-glass session, and the module's newest rows.
            e.HasIndex(x => new { x.Module, x.SubjectStudentId, x.At }).HasDatabaseName("IX_SensitiveAccessLogs_Module_Subject_At");
            e.HasIndex(x => x.BreakGlassSessionId).HasFilter("[BreakGlassSessionId] IS NOT NULL").HasDatabaseName("IX_SensitiveAccessLogs_BreakGlass");
            e.HasIndex(x => new { x.Module, x.At }).IncludeProperties(x => new { x.Action, x.Actor }).HasDatabaseName("IX_SensitiveAccessLogs_Module_At");
        });
    }

    private static void ConfigureStudentAffairs(ModelBuilder b)
    {
        b.Entity<StudentRegistration>(e =>
        {
            e.ToTable("StudentRegistrations", t => t.HasCheckConstraint("CK_StudentRegistrations_Gender", "[Gender] IS NULL OR [Gender] IN (1, 2)"));
            e.HasKey(x => x.StudentId);
            e.HasOne(x => x.Student).WithOne().HasForeignKey<StudentRegistration>(x => x.StudentId).OnDelete(DeleteBehavior.Restrict);
            e.Property(x => x.FullNameAr).HasMaxLength(StudentRegistration.NameArMaxLength);
            e.Property(x => x.NationalId).HasMaxLength(StudentRegistration.NationalIdMaxLength);
            e.Property(x => x.PassportNumber).HasMaxLength(StudentRegistration.PassportMaxLength);
            e.Property(x => x.Nationality).HasMaxLength(StudentRegistration.NationalityMaxLength);
            e.Property(x => x.PlaceOfBirth).HasMaxLength(StudentRegistration.PlaceMaxLength);
            e.Property(x => x.PreviousSchool).HasMaxLength(StudentRegistration.SchoolMaxLength);
            e.Property(x => x.Notes).HasMaxLength(StudentRegistration.NotesMaxLength);
            e.Property(x => x.UpdatedBy).HasMaxLength(150);
            e.HasIndex(x => x.NationalId).IsUnique().HasFilter("[NationalId] IS NOT NULL");
        });

        b.Entity<Guardian>(e =>
        {
            e.ToTable("Guardians");
            e.Property(x => x.FullName).HasMaxLength(Guardian.NameMaxLength);
            e.Property(x => x.FullNameAr).HasMaxLength(Guardian.NameMaxLength);
            e.Property(x => x.Phone).HasMaxLength(Guardian.PhoneMaxLength);
            e.Property(x => x.NormalizedPhone).HasMaxLength(Guardian.PhoneMaxLength);
            e.Property(x => x.Phone2).HasMaxLength(Guardian.PhoneMaxLength);
            e.Property(x => x.Email).HasMaxLength(Guardian.EmailMaxLength);
            e.Property(x => x.NationalId).HasMaxLength(Guardian.NationalIdMaxLength);
            e.Property(x => x.Occupation).HasMaxLength(Guardian.OccupationMaxLength);
            e.Property(x => x.Address).HasMaxLength(Guardian.AddressMaxLength);
            e.Property(x => x.Notes).HasMaxLength(Guardian.NotesMaxLength);
            e.Property(x => x.PassportNumber).HasMaxLength(Guardian.PassportMaxLength);
            e.Property(x => x.MergedBy).HasMaxLength(150);
            e.Property(x => x.CreatedBy).HasMaxLength(150);
            e.Property(x => x.UpdatedBy).HasMaxLength(150);
            e.Property(x => x.RowVersion).IsRowVersion();
            e.HasOne(x => x.MergedIntoGuardian).WithMany().HasForeignKey(x => x.MergedIntoGuardianId).OnDelete(DeleteBehavior.NoAction);
            e.HasIndex(x => x.NormalizedPhone);
            e.HasIndex(x => x.FullName);
        });

        b.Entity<StudentGuardian>(e =>
        {
            e.ToTable("StudentGuardians", t =>
            {
                t.HasCheckConstraint("CK_StudentGuardians_Relationship", "[Relationship] BETWEEN 1 AND 7");
                t.HasCheckConstraint("CK_StudentGuardians_EducationalBasis",
                    "[EducationalGuardianshipBasis] IS NULL OR ([EducationalGuardianshipBasis] = 1 AND [EducationalGuardianshipEvidenceId] IS NOT NULL)"
                    + " OR ([EducationalGuardianshipBasis] = 2 AND [EducationalGuardianshipNote] IS NOT NULL)");
            });
            e.Property(x => x.EducationalGuardianshipDecidedBy).HasMaxLength(150);
            e.Property(x => x.EducationalGuardianshipNote).HasMaxLength(StudentGuardian.RestrictionMaxLength);
            e.HasOne(x => x.EducationalGuardianshipEvidence).WithMany().HasForeignKey(x => x.EducationalGuardianshipEvidenceId).OnDelete(DeleteBehavior.Restrict);
            e.HasOne(x => x.Student).WithMany().HasForeignKey(x => x.StudentId).OnDelete(DeleteBehavior.Restrict);
            e.HasOne(x => x.Guardian).WithMany(g => g.Students).HasForeignKey(x => x.GuardianId).OnDelete(DeleteBehavior.Restrict);
            e.Property(x => x.RelationshipOther).HasMaxLength(StudentGuardian.RelationshipOtherMaxLength);
            e.Property(x => x.PickupRestrictionNote).HasMaxLength(StudentGuardian.RestrictionMaxLength);
            e.Property(x => x.EndedBy).HasMaxLength(150);
            e.Property(x => x.EndedReason).HasMaxLength(StudentGuardian.EndedReasonMaxLength);
            e.Property(x => x.CreatedBy).HasMaxLength(150);
            e.Property(x => x.UpdatedBy).HasMaxLength(150);
            e.Property(x => x.RowVersion).IsRowVersion();
            // One current link per student and guardian; one current primary guardian per student.
            e.HasIndex(x => new { x.StudentId, x.GuardianId }).IsUnique().HasFilter("[EndedAt] IS NULL");
            e.HasIndex(x => x.StudentId).IsUnique().HasFilter("[IsPrimary] = 1 AND [EndedAt] IS NULL").HasDatabaseName("IX_StudentGuardians_OnePrimary");
        });

        b.Entity<AdmissionPeriod>(e =>
        {
            e.ToTable("AdmissionPeriods", t => t.HasCheckConstraint("CK_AdmissionPeriods_Dates", "[ClosesOn] >= [OpensOn]"));
            e.Property(x => x.Name).HasMaxLength(AdmissionPeriod.NameMaxLength);
            e.Property(x => x.Notes).HasMaxLength(AdmissionPeriod.NotesMaxLength);
            e.HasOne(x => x.AcademicYear).WithMany().HasForeignKey(x => x.AcademicYearId).OnDelete(DeleteBehavior.Restrict);
        });

        b.Entity<AdmissionApplication>(e =>
        {
            e.ToTable("AdmissionApplications", t =>
            {
                t.HasCheckConstraint("CK_AdmissionApplications_Status", "[Status] BETWEEN 1 AND 12");
                t.HasCheckConstraint("CK_AdmissionApplications_Enrolled", "[Status] <> 8 OR [StudentId] IS NOT NULL");
                t.HasCheckConstraint("CK_AdmissionApplications_AgeOverride", "[AgeOverrideAt] IS NULL OR [AgeOverrideReason] IS NOT NULL");
            });
            e.Property(x => x.AgeOverrideBy).HasMaxLength(150);
            e.Property(x => x.AgeOverrideReason).HasMaxLength(AdmissionApplication.NoteMaxLength);
            e.Property(x => x.AgeOverrideOutcome).HasMaxLength(300);
            e.Property(x => x.Number).HasMaxLength(AdmissionApplication.NumberMaxLength);
            e.Property(x => x.TargetGrade).HasMaxLength(AdmissionApplication.GradeMaxLength);
            e.Property(x => x.ApplicantName).HasMaxLength(AdmissionApplication.NameMaxLength);
            e.Property(x => x.ApplicantNameAr).HasMaxLength(AdmissionApplication.NameMaxLength);
            e.Property(x => x.Nationality).HasMaxLength(StudentRegistration.NationalityMaxLength);
            e.Property(x => x.NationalId).HasMaxLength(StudentRegistration.NationalIdMaxLength);
            e.Property(x => x.PreviousSchool).HasMaxLength(StudentRegistration.SchoolMaxLength);
            e.Property(x => x.PreviousGrade).HasMaxLength(AdmissionApplication.GradeMaxLength * 3);
            e.Property(x => x.Guardian1Name).HasMaxLength(Guardian.NameMaxLength);
            e.Property(x => x.Guardian1Phone).HasMaxLength(Guardian.PhoneMaxLength);
            e.Property(x => x.Guardian1NormalizedPhone).HasMaxLength(Guardian.PhoneMaxLength);
            e.Property(x => x.Guardian1Email).HasMaxLength(Guardian.EmailMaxLength);
            e.Property(x => x.Guardian2Name).HasMaxLength(Guardian.NameMaxLength);
            e.Property(x => x.Guardian2Phone).HasMaxLength(Guardian.PhoneMaxLength);
            e.Property(x => x.Guardian2Email).HasMaxLength(Guardian.EmailMaxLength);
            e.Property(x => x.AssessmentResult).HasMaxLength(AdmissionApplication.ShortMaxLength);
            e.Property(x => x.AssessmentNotes).HasMaxLength(AdmissionApplication.NoteMaxLength);
            e.Property(x => x.DecidedBy).HasMaxLength(150);
            e.Property(x => x.DecisionNote).HasMaxLength(AdmissionApplication.NoteMaxLength);
            e.Property(x => x.Notes).HasMaxLength(AdmissionApplication.NoteMaxLength);
            e.Property(x => x.CreatedBy).HasMaxLength(150);
            e.Property(x => x.RowVersion).IsRowVersion();
            e.HasOne(x => x.AcademicYear).WithMany().HasForeignKey(x => x.AcademicYearId).OnDelete(DeleteBehavior.Restrict);
            e.HasOne(x => x.AdmissionPeriod).WithMany().HasForeignKey(x => x.AdmissionPeriodId).OnDelete(DeleteBehavior.Restrict);
            e.HasOne(x => x.Assessor).WithMany().HasForeignKey(x => x.AssessorStaffId).OnDelete(DeleteBehavior.Restrict);
            e.HasOne(x => x.PlacedClass).WithMany().HasForeignKey(x => x.PlacedClassId).OnDelete(DeleteBehavior.Restrict);
            e.HasOne(x => x.Student).WithMany().HasForeignKey(x => x.StudentId).OnDelete(DeleteBehavior.Restrict);
            e.HasIndex(x => x.Number).IsUnique();
            e.HasIndex(x => x.StudentId).IsUnique().HasFilter("[StudentId] IS NOT NULL");
            e.HasIndex(x => new { x.AcademicYearId, x.Status });
            e.HasIndex(x => x.Guardian1NormalizedPhone);
        });

        b.Entity<StudentDocumentType>(e =>
        {
            e.ToTable("StudentDocumentTypes", t => t.HasCheckConstraint("CK_StudentDocumentTypes_Applicability", "[Applicability] BETWEEN 1 AND 4"));
            e.Property(x => x.Applicability).HasDefaultValue(DocumentApplicability.Always).HasSentinel((DocumentApplicability)0);
            e.Property(x => x.ApplicabilityNote).HasMaxLength(StudentDocumentType.DescriptionMaxLength);
            e.Property(x => x.Name).HasMaxLength(StudentDocumentType.NameMaxLength);
            e.Property(x => x.Description).HasMaxLength(StudentDocumentType.DescriptionMaxLength);
            e.Property(x => x.ResponsibleDepartment).HasMaxLength(StudentDocumentType.DepartmentMaxLength);
            // Starting types only: none is marked required (the school decides which are).
            e.HasData(
                // The checklist asks whether the birth certificate is computer-issued (شهادة ميلاد مميكنة; research §5).
                WithComputerIssued(DocType(1, "Birth certificate", "Official birth certificate (شهادة الميلاد).", false, 10)),
                DocType(2, "National ID or passport copy", "The student's national ID card or passport.", true, 20),
                DocType(3, "Personal photos", "Recent passport-size photos.", false, 30),
                DocType(4, "Previous school certificate", "Result or certificate from the previous school.", false, 40),
                DocType(5, "Transfer file from previous school", "Transfer card or file (بطاقة نقل) for a student joining from another school.", false, 50),
                DocType(6, "Vaccination record", "Vaccination card or record.", false, 60),
                DocType(7, "Guardian ID copy", "The guardian's national ID or passport.", true, 70),
                DocType(8, "Medical report", "A medical report, when the family provides one.", false, 80));
        });

        b.Entity<StudentDocument>(e =>
        {
            e.ToTable("StudentDocuments", t =>
            {
                t.HasCheckConstraint("CK_StudentDocuments_Owner", "([StudentId] IS NOT NULL AND [ApplicationId] IS NULL) OR ([StudentId] IS NULL AND [ApplicationId] IS NOT NULL)");
                t.HasCheckConstraint("CK_StudentDocuments_Status", "[Status] BETWEEN 1 AND 4");
            });
            e.Property(x => x.DocumentNumber).HasMaxLength(StudentDocument.NumberMaxLength);
            e.Property(x => x.Note).HasMaxLength(StudentDocument.NoteMaxLength);
            e.Property(x => x.StatusNote).HasMaxLength(StudentDocument.NoteMaxLength);
            e.Property(x => x.StatusBy).HasMaxLength(150);
            e.Property(x => x.FileName).HasMaxLength(StudentDocument.FileNameMaxLength);
            e.Property(x => x.Extension).HasMaxLength(10);
            e.Property(x => x.StoredName).HasMaxLength(32);
            e.Property(x => x.Sha256).HasMaxLength(64);
            e.Property(x => x.UploadedBy).HasMaxLength(150);
            e.Property(x => x.RemovedBy).HasMaxLength(150);
            e.Property(x => x.RemovedReason).HasMaxLength(StudentDocument.NoteMaxLength);
            e.HasOne(x => x.Student).WithMany().HasForeignKey(x => x.StudentId).OnDelete(DeleteBehavior.Restrict);
            e.HasOne(x => x.Application).WithMany().HasForeignKey(x => x.ApplicationId).OnDelete(DeleteBehavior.Restrict);
            e.HasOne(x => x.Type).WithMany().HasForeignKey(x => x.TypeId).OnDelete(DeleteBehavior.Restrict);
            e.HasIndex(x => new { x.StudentId, x.TypeId });
            e.HasIndex(x => new { x.ApplicationId, x.TypeId });
        });

        b.Entity<ClearanceDepartment>(e =>
        {
            e.ToTable("ClearanceDepartments");
            e.Property(x => x.Name).HasMaxLength(ClearanceDepartment.NameMaxLength);
            e.Property(x => x.Description).HasMaxLength(ClearanceDepartment.DescriptionMaxLength);
            // Starting checklist only: none blocks approval until the school says so; Library starts inactive.
            e.HasData(
                Clearance(1, "Finance", "Fees and other amounts owed.", 10, true),
                Clearance(2, "Books & Inventory", "School books, devices and other items issued to the student.", 20, true),
                Clearance(3, "Clinic", "Medication or medical items held by the clinic.", 30, true),
                Clearance(4, "Student Affairs", "Student file, documents and certificates.", 40, true),
                Clearance(5, "Library", "Borrowed library books.", 50, false));
        });

        b.Entity<StudentWithdrawal>(e =>
        {
            e.ToTable("StudentWithdrawals", t =>
            {
                t.HasCheckConstraint("CK_StudentWithdrawals_Status", "[Status] BETWEEN 1 AND 6");
                t.HasCheckConstraint("CK_StudentWithdrawals_AuthorityOverride", "[AuthorityOverrideAt] IS NULL OR [AuthorityOverrideReason] IS NOT NULL");
            });
            e.Property(x => x.AuthorityOverrideReason).HasMaxLength(StudentWithdrawal.NoteMaxLength);
            e.Property(x => x.AuthorityOverrideBy).HasMaxLength(150);
            e.Property(x => x.Number).HasMaxLength(StudentWithdrawal.NumberMaxLength);
            e.Property(x => x.Reason).HasMaxLength(StudentWithdrawal.ReasonMaxLength);
            e.Property(x => x.DestinationSchool).HasMaxLength(StudentWithdrawal.SchoolMaxLength);
            e.Property(x => x.RequestedByName).HasMaxLength(StudentWithdrawal.NameMaxLength);
            e.Property(x => x.DecidedBy).HasMaxLength(150);
            e.Property(x => x.DecisionNote).HasMaxLength(StudentWithdrawal.NoteMaxLength);
            e.Property(x => x.CompletedBy).HasMaxLength(150);
            e.Property(x => x.Notes).HasMaxLength(StudentWithdrawal.NoteMaxLength);
            e.Property(x => x.CreatedBy).HasMaxLength(150);
            e.Property(x => x.RowVersion).IsRowVersion();
            e.HasOne(x => x.Student).WithMany().HasForeignKey(x => x.StudentId).OnDelete(DeleteBehavior.Restrict);
            e.HasOne(x => x.RequestedByGuardian).WithMany().HasForeignKey(x => x.RequestedByGuardianId).OnDelete(DeleteBehavior.Restrict);
            e.HasIndex(x => x.Number).IsUnique();
            // One open withdrawal per student.
            e.HasIndex(x => x.StudentId).IsUnique().HasFilter("[Status] IN (1, 2, 3)").HasDatabaseName("IX_StudentWithdrawals_OneOpen");
        });

        b.Entity<WithdrawalClearance>(e =>
        {
            e.ToTable("WithdrawalClearances", t => t.HasCheckConstraint("CK_WithdrawalClearances_Status", "[Status] BETWEEN 1 AND 4"));
            e.Property(x => x.DepartmentName).HasMaxLength(ClearanceDepartment.NameMaxLength);
            e.Property(x => x.Note).HasMaxLength(WithdrawalClearance.NoteMaxLength);
            e.Property(x => x.DecidedBy).HasMaxLength(150);
            e.HasOne(x => x.Withdrawal).WithMany(w => w.Clearances).HasForeignKey(x => x.WithdrawalId).OnDelete(DeleteBehavior.Restrict);
            e.HasOne(x => x.Department).WithMany().HasForeignKey(x => x.DepartmentId).OnDelete(DeleteBehavior.Restrict);
            e.HasIndex(x => new { x.WithdrawalId, x.DepartmentId }).IsUnique();
        });

        b.Entity<DismissalRequest>(e =>
        {
            e.ToTable("DismissalRequests", t =>
            {
                t.HasCheckConstraint("CK_DismissalRequests_Status", "[Status] BETWEEN 1 AND 5");
                // Released means someone was recorded as collecting the student.
                t.HasCheckConstraint("CK_DismissalRequests_Release", "[Status] <> 4 OR ([ReleasedAt] IS NOT NULL AND [ReleasedToName] IS NOT NULL)");
            });
            e.Property(x => x.Number).HasMaxLength(DismissalRequest.NumberMaxLength);
            e.Property(x => x.Reason).HasMaxLength(DismissalRequest.ReasonMaxLength);
            e.Property(x => x.RequestedByName).HasMaxLength(DismissalRequest.NameMaxLength);
            e.Property(x => x.PickupName).HasMaxLength(DismissalRequest.NameMaxLength);
            e.Property(x => x.PickupRelation).HasMaxLength(DismissalRequest.RelationMaxLength);
            e.Property(x => x.PickupPhone).HasMaxLength(DismissalRequest.PhoneMaxLength);
            e.Property(x => x.PickupIdNumber).HasMaxLength(DismissalRequest.IdNumberMaxLength);
            e.Property(x => x.DecidedBy).HasMaxLength(150);
            e.Property(x => x.DecisionNote).HasMaxLength(DismissalRequest.NoteMaxLength);
            e.Property(x => x.ReleasedBy).HasMaxLength(150);
            e.Property(x => x.ReleasedToName).HasMaxLength(DismissalRequest.NameMaxLength);
            e.Property(x => x.ReleasedToRelation).HasMaxLength(DismissalRequest.RelationMaxLength);
            e.Property(x => x.VerificationMethod).HasMaxLength(100);
            e.Property(x => x.ReleasedToIdNumber).HasMaxLength(DismissalRequest.IdNumberMaxLength);
            e.Property(x => x.ReleaseNote).HasMaxLength(DismissalRequest.NoteMaxLength);
            e.Property(x => x.CreatedBy).HasMaxLength(150);
            e.Property(x => x.RowVersion).IsRowVersion();
            e.HasOne(x => x.Student).WithMany().HasForeignKey(x => x.StudentId).OnDelete(DeleteBehavior.Restrict);
            e.HasOne(x => x.SchoolClass).WithMany().HasForeignKey(x => x.SchoolClassId).OnDelete(DeleteBehavior.Restrict);
            e.HasOne(x => x.RequestedByGuardian).WithMany().HasForeignKey(x => x.RequestedByGuardianId).OnDelete(DeleteBehavior.Restrict);
            e.HasOne(x => x.PickupGuardian).WithMany().HasForeignKey(x => x.PickupGuardianId).OnDelete(DeleteBehavior.Restrict);
            e.HasIndex(x => x.Number).IsUnique();
            e.HasIndex(x => new { x.Date, x.Status });
            e.HasIndex(x => new { x.StudentId, x.Date });
        });

        b.Entity<IssuedCertificate>(e =>
        {
            e.ToTable("IssuedCertificates");
            e.Property(x => x.SerialNumber).HasMaxLength(IssuedCertificate.SerialMaxLength);
            e.Property(x => x.AddressedTo).HasMaxLength(IssuedCertificate.TextMaxLength);
            e.Property(x => x.Purpose).HasMaxLength(IssuedCertificate.TextMaxLength);
            e.Property(x => x.IssuedBy).HasMaxLength(IssuedCertificate.ActorMaxLength);
            e.Property(x => x.VoidedBy).HasMaxLength(IssuedCertificate.ActorMaxLength);
            e.Property(x => x.VoidReason).HasMaxLength(IssuedCertificate.TextMaxLength);
            e.HasOne(x => x.Student).WithMany().HasForeignKey(x => x.StudentId).OnDelete(DeleteBehavior.Restrict);
            e.HasIndex(x => x.SerialNumber).IsUnique();
            e.HasIndex(x => x.StudentId);
        });

        b.Entity<GuardianLegalEvidence>(e =>
        {
            e.ToTable("GuardianLegalEvidence", t =>
            {
                t.HasCheckConstraint("CK_GuardianLegalEvidence_Kind", "[Kind] BETWEEN 1 AND 5");
                t.HasCheckConstraint("CK_GuardianLegalEvidence_Status", "[Status] BETWEEN 1 AND 5");
                t.HasCheckConstraint("CK_GuardianLegalEvidence_Dates", "[ExpiresOn] IS NULL OR [EffectiveFrom] IS NULL OR [ExpiresOn] >= [EffectiveFrom]");
            });
            e.HasOne(x => x.Guardian).WithMany().HasForeignKey(x => x.GuardianId).OnDelete(DeleteBehavior.Restrict);
            e.Property(x => x.Description).HasMaxLength(GuardianLegalEvidence.TextMaxLength);
            e.Property(x => x.IssuingAuthority).HasMaxLength(GuardianLegalEvidence.TextMaxLength);
            e.Property(x => x.CourtName).HasMaxLength(GuardianLegalEvidence.TextMaxLength);
            e.Property(x => x.CaseNumber).HasMaxLength(GuardianLegalEvidence.ReferenceMaxLength);
            e.Property(x => x.FileName).HasMaxLength(GuardianLegalEvidence.FileNameMaxLength);
            e.Property(x => x.Extension).HasMaxLength(10);
            e.Property(x => x.StoredName).HasMaxLength(32);
            e.Property(x => x.Sha256).HasMaxLength(64);
            e.Property(x => x.UploadedBy).HasMaxLength(150);
            e.Property(x => x.ReviewedBy).HasMaxLength(150);
            e.Property(x => x.ReviewNote).HasMaxLength(GuardianLegalEvidence.NoteMaxLength);
            e.Property(x => x.Notes).HasMaxLength(GuardianLegalEvidence.NoteMaxLength);
            e.Property(x => x.CreatedBy).HasMaxLength(150);
            e.Property(x => x.UpdatedBy).HasMaxLength(150);
            e.Property(x => x.RowVersion).IsRowVersion();
            e.HasIndex(x => new { x.GuardianId, x.Status });
            e.HasIndex(x => x.ExpiresOn);
        });

        b.Entity<GuardianLegalEvidenceStudent>(e =>
        {
            e.ToTable("GuardianLegalEvidenceStudents");
            e.HasKey(x => new { x.EvidenceId, x.StudentId });
            e.HasOne(x => x.Evidence).WithMany(x => x.Students).HasForeignKey(x => x.EvidenceId).OnDelete(DeleteBehavior.Cascade);
            e.HasOne(x => x.Student).WithMany().HasForeignKey(x => x.StudentId).OnDelete(DeleteBehavior.Restrict);
            e.HasIndex(x => x.StudentId);
        });

        b.Entity<GuardianDuplicateProposal>(e =>
        {
            e.ToTable("GuardianDuplicateProposals", t =>
            {
                t.HasCheckConstraint("CK_GuardianDuplicateProposals_Order", "[GuardianAId] < [GuardianBId]");
                t.HasCheckConstraint("CK_GuardianDuplicateProposals_Status", "[Status] BETWEEN 1 AND 4");
            });
            e.HasOne(x => x.GuardianA).WithMany().HasForeignKey(x => x.GuardianAId).OnDelete(DeleteBehavior.Restrict);
            e.HasOne(x => x.GuardianB).WithMany().HasForeignKey(x => x.GuardianBId).OnDelete(DeleteBehavior.Restrict);
            e.Property(x => x.Reasons).HasMaxLength(GuardianDuplicateProposal.ReasonsMaxLength);
            e.Property(x => x.DetectedBy).HasMaxLength(150);
            e.Property(x => x.ReviewedBy).HasMaxLength(150);
            e.Property(x => x.ReviewNote).HasMaxLength(GuardianDuplicateProposal.NoteMaxLength);
            e.Property(x => x.RowVersion).IsRowVersion();
            // One open proposal per pair; reviewed ones stay as history.
            e.HasIndex(x => new { x.GuardianAId, x.GuardianBId }).IsUnique().HasFilter("[Status] = 1");
            e.HasIndex(x => x.Status);
        });

        b.Entity<StudentDocumentFollowUp>(e =>
        {
            e.ToTable("StudentDocumentFollowUps", t =>
            {
                t.HasCheckConstraint("CK_StudentDocumentFollowUps_State", "[State] BETWEEN 1 AND 2");
                t.HasCheckConstraint("CK_StudentDocumentFollowUps_Status", "[FollowUpStatus] BETWEEN 1 AND 4");
            });
            e.HasOne(x => x.Student).WithMany().HasForeignKey(x => x.StudentId).OnDelete(DeleteBehavior.Restrict);
            e.HasOne(x => x.Type).WithMany().HasForeignKey(x => x.TypeId).OnDelete(DeleteBehavior.Restrict);
            e.HasOne(x => x.ResponsibleStaff).WithMany().HasForeignKey(x => x.ResponsibleStaffId).OnDelete(DeleteBehavior.Restrict);
            e.Property(x => x.MissingReason).HasMaxLength(StudentDocumentFollowUp.ReasonMaxLength);
            e.Property(x => x.ResponsibleDepartment).HasMaxLength(StudentDocumentType.DepartmentMaxLength);
            e.Property(x => x.Notes).HasMaxLength(StudentDocumentFollowUp.NotesMaxLength);
            e.Property(x => x.CreatedBy).HasMaxLength(150);
            e.Property(x => x.UpdatedBy).HasMaxLength(150);
            e.Property(x => x.RowVersion).IsRowVersion();
            e.HasIndex(x => new { x.StudentId, x.TypeId }).IsUnique();
            e.HasIndex(x => new { x.FollowUpStatus, x.DueOn });
        });

        b.Entity<AdmissionAgeRule>(e =>
        {
            e.ToTable("AdmissionAgeRules", t =>
            {
                t.HasCheckConstraint("CK_AdmissionAgeRules_Range", "([MinAgeMonths] IS NOT NULL OR [MaxAgeMonths] IS NOT NULL)"
                    + " AND ([MinAgeMonths] IS NULL OR [MinAgeMonths] >= 0) AND ([MaxAgeMonths] IS NULL OR [MaxAgeMonths] >= 0)"
                    + " AND ([MinAgeMonths] IS NULL OR [MaxAgeMonths] IS NULL OR [MaxAgeMonths] >= [MinAgeMonths])");
            });
            e.Property(x => x.Grade).HasMaxLength(AdmissionAgeRule.GradeMaxLength);
            e.Property(x => x.Source).HasMaxLength(AdmissionAgeRule.SourceMaxLength);
            e.Property(x => x.Notes).HasMaxLength(AdmissionAgeRule.NotesMaxLength);
            e.Property(x => x.UpdatedBy).HasMaxLength(150);
            e.Property(x => x.RowVersion).IsRowVersion();
            e.HasIndex(x => x.Grade).IsUnique();
        });

        b.Entity<GuardianConsent>(e =>
        {
            e.ToTable("GuardianConsents", t =>
            {
                // 1–5 Student Affairs, 6–8 Health & Clinic (ConsentPurposeOwnership; 8 is reserved and refused by the services).
                t.HasCheckConstraint("CK_GuardianConsents_Purpose", "[Purpose] BETWEEN 1 AND 8");
                t.HasCheckConstraint("CK_GuardianConsents_Status", "[Status] BETWEEN 1 AND 4");
                t.HasCheckConstraint("CK_GuardianConsents_Method", "[Method] IS NULL OR [Method] BETWEEN 1 AND 4");
                t.HasCheckConstraint("CK_GuardianConsents_Revoked", "[Status] <> 4 OR ([RevokedAt] IS NOT NULL AND [RevocationReason] IS NOT NULL)");
                t.HasCheckConstraint("CK_GuardianConsents_Answered", "[Status] = 1 OR [AnsweredOn] IS NOT NULL");
                // Scope: canonical ConsentScopes codes (ASCII letters only, compared in a binary collation so accented or other
                // letters do not pass; ";"-separated, never empty, no empty part), only on Health data processing.
                t.HasCheckConstraint("CK_GuardianConsents_Scope",
                    "[Scope] IS NULL OR ([Scope] <> N'' AND [Scope] COLLATE Latin1_General_BIN2 NOT LIKE '%[^A-Za-z;]%' AND [Scope] NOT LIKE ';%' AND [Scope] NOT LIKE '%;' AND [Scope] NOT LIKE '%;;%')");
                t.HasCheckConstraint("CK_GuardianConsents_ScopePurpose", "[Scope] IS NULL OR [Purpose] = 6");
                t.HasCheckConstraint("CK_GuardianConsents_Validity", "[ValidUntil] IS NULL OR [ValidFrom] IS NULL OR [ValidFrom] <= [ValidUntil]");
            });
            e.Property(x => x.Scope).HasMaxLength(GuardianConsent.ScopeMaxLength);
            e.HasOne(x => x.Student).WithMany().HasForeignKey(x => x.StudentId).OnDelete(DeleteBehavior.Restrict);
            e.HasOne(x => x.Guardian).WithMany().HasForeignKey(x => x.GuardianId).OnDelete(DeleteBehavior.Restrict);
            e.Property(x => x.WordingVersion).HasMaxLength(GuardianConsent.WordingVersionMaxLength);
            e.Property(x => x.WordingText).HasMaxLength(GuardianConsent.WordingTextMaxLength);
            e.Property(x => x.Notes).HasMaxLength(GuardianConsent.NoteMaxLength);
            e.Property(x => x.FileName).HasMaxLength(GuardianConsent.FileNameMaxLength);
            e.Property(x => x.Extension).HasMaxLength(10);
            e.Property(x => x.StoredName).HasMaxLength(32);
            e.Property(x => x.Sha256).HasMaxLength(64);
            e.Property(x => x.RecordedBy).HasMaxLength(150);
            e.Property(x => x.RevokedBy).HasMaxLength(150);
            e.Property(x => x.RevocationReason).HasMaxLength(GuardianConsent.NoteMaxLength);
            e.Property(x => x.RowVersion).IsRowVersion();
            // One current answer per student and purpose; superseded answers stay as history.
            e.HasIndex(x => new { x.StudentId, x.Purpose }).IsUnique().HasFilter("[SupersededAt] IS NULL").HasDatabaseName("IX_GuardianConsents_OneCurrent");
            e.HasIndex(x => new { x.Purpose, x.Status });
            e.HasIndex(x => x.GuardianId);
        });

        b.Entity<EnrollmentRegisterEntry>(e =>
        {
            e.ToTable("EnrollmentRegister", t =>
            {
                t.HasCheckConstraint("CK_EnrollmentRegister_Number", "[RegisterNumber] > 0");
                t.HasCheckConstraint("CK_EnrollmentRegister_Source", "[Source] BETWEEN 1 AND 2");
            });
            e.HasOne(x => x.Student).WithMany().HasForeignKey(x => x.StudentId).OnDelete(DeleteBehavior.Restrict);
            e.HasOne(x => x.AcademicYear).WithMany().HasForeignKey(x => x.AcademicYearId).OnDelete(DeleteBehavior.Restrict);
            e.HasOne(x => x.Withdrawal).WithMany().HasForeignKey(x => x.WithdrawalId).OnDelete(DeleteBehavior.Restrict);
            e.Property(x => x.GradeAtEntry).HasMaxLength(EnrollmentRegisterEntry.GradeMaxLength);
            e.Property(x => x.ClassAtEntry).HasMaxLength(EnrollmentRegisterEntry.ClassMaxLength);
            e.Property(x => x.LeavingReason).HasMaxLength(EnrollmentRegisterEntry.ReasonMaxLength);
            e.Property(x => x.Notes).HasMaxLength(EnrollmentRegisterEntry.NotesMaxLength);
            e.Property(x => x.AssignedBy).HasMaxLength(150);
            e.Property(x => x.UpdatedBy).HasMaxLength(150);
            e.Property(x => x.RowVersion).IsRowVersion();
            // A number is given once, to one student, and a student has one number.
            e.HasIndex(x => x.RegisterNumber).IsUnique();
            e.HasIndex(x => x.StudentId).IsUnique();
            e.HasIndex(x => x.AcademicYearId);
        });
    }

    private static StudentDocumentType DocType(int id, string name, string description, bool expiry, int order) => new()
    {
        Id = id, Name = name, Description = description, TracksExpiry = expiry, SortOrder = order, IsActive = true,
        CreatedAt = ErpSeedTime, UpdatedAt = ErpSeedTime,
    };

    private static StudentDocumentType WithComputerIssued(StudentDocumentType t)
    {
        t.RecordsComputerIssued = true;
        return t;
    }

    private static ClearanceDepartment Clearance(int id, string name, string description, int order, bool active) => new()
    {
        Id = id, Name = name, Description = description, BlocksApproval = false, SortOrder = order, IsActive = active,
        CreatedAt = ErpSeedTime, UpdatedAt = ErpSeedTime,
    };
}
