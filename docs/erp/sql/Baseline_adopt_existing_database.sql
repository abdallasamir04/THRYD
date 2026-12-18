-- Adopt the Baseline migration (20261218040517_Baseline) on an EXISTING THRYD database built by the 66 migrations it
-- replaced (20261110105130_InitialCreate … 20261217202211_SchoolGradeActivation).
--
-- What it does: adds ONE row to __EFMigrationsHistory, so EF Core treats the Baseline as applied. It creates, alters or
-- drops no table and changes no other data. The 66 old history rows are kept as history (EF Core ignores history rows
-- of migrations that are no longer in the code).
-- What it refuses (THROW, nothing changed): a database that does not have all 66 old migrations, or that has any other
-- migration row (newer or unknown), so a database at another state is never marked as being at the Baseline.
-- Idempotent: a second run changes nothing. Run with: sqlcmd -S . -E -d <database> -b -I -i <this file>
-- Live (SchoolManagementDb): only with the owner's approval, after a verified backup.
SET NOCOUNT ON;
SET XACT_ABORT ON;
DECLARE @baseline nvarchar(150) = N'20261218040517_Baseline';
DECLARE @old TABLE (MigrationId nvarchar(150) PRIMARY KEY);
INSERT @old (MigrationId) VALUES
 (N'20261110105130_InitialCreate'),
 (N'20261110111219_DutyAndWorkload'),
 (N'20261110114105_DutyAuditFeedbackArrivals'),
 (N'20261110123724_StaffDepartmentsAndClassCapacity'),
 (N'20261110153657_StaffStructureAndManagementTeam'),
 (N'20261110165808_StaffTimetable'),
 (N'20261110220917_PeSessions'),
 (N'20261110230109_Belongings'),
 (N'20261113092240_TwoLevelAttendance'),
 (N'20261113110013_IncidentReports'),
 (N'20261115160906_DynamicPeriods'),
 (N'20261115172408_ArrivalLateCutoff'),
 (N'20261115180314_Activities'),
 (N'20261115192736_ActivitySessionCoverage'),
 (N'20261115194757_KgClassTeachingTeams'),
 (N'20261115212439_TaskAssignmentsAndAttachments'),
 (N'20261116061524_IncidentDraftsAndPreparedByText'),
 (N'20261116143351_DutySchedulesAndCoverageReports'),
 (N'20261116150843_KgOneCoTeacher'),
 (N'20261116222733_SchoolCalendarEvents'),
 (N'20261116224232_RemoveSchoolCalendarArabicText'),
 (N'20261117074557_BelongingsDailyAndLessonChecks'),
 (N'20261117124228_StaffAttendanceAndEmployment'),
 (N'20261117200139_ProbationDatesAndCustomPositions'),
 (N'20261118051431_ClassCapacityDefault20'),
 (N'20261119110150_ClassCapacityDefault22'),
 (N'20261119114442_TimetableImports'),
 (N'20261119120918_StudentNameListMarks'),
 (N'20261119130728_MorningRevisionRecords'),
 (N'20261119141652_StudentRelLanguageNameColor'),
 (N'20261119180604_FloorAuditAndStudentMovement'),
 (N'20261124002916_DutyMainDuties'),
 (N'20261124012124_OrganizationalStructure'),
 (N'20261124044958_StudentProfileDetails'),
 (N'20261124054435_TeachingStaffRoster'),
 (N'20261124060535_FloorManagement'),
 (N'20261124141903_OfficialStaffReconciliation'),
 (N'20261126124900_PtcFoundation'),
 (N'20261126131917_PtcEventDates'),
 (N'20261126134639_PtcParentPortal'),
 (N'20261126141513_PtcScheduleChanges'),
 (N'20261126143504_PtcInterviewEvents'),
 (N'20261126153709_AccountsAndSignIn'),
 (N'20261126162953_PtcClassCoverage'),
 (N'20261126192413_PtcFeedbackReports'),
 (N'20261128103312_UnassignedTimetableTeacher'),
 (N'20261202111937_StudentListNumber'),
 (N'20261202173024_FloorMonitoringWorkflow'),
 (N'20261203040642_AcademicHomework'),
 (N'20261203185507_HrPermissionsDocumentsRequests'),
 (N'20261203200858_HrApprovedDocumentCategories'),
 (N'20261204122526_HrNineDocumentCategories'),
 (N'20261206181137_StudentPortalFoundation'),
 (N'20261207092741_StaffProfileRecords'),
 (N'20261208091913_StaffRecordsWorkspace'),
 (N'20261211213936_StudentAffairsFoundation'),
 (N'20261212232433_StudentAffairsGuardianship'),
 (N'20261213143831_StudentAffairsP1Compliance'),
 (N'20261213205931_HealthClinicPhase1aFoundation'),
 (N'20261213221647_HealthClinicPhase1bRecords'),
 (N'20261214043448_HealthClinicPhase1cVisits'),
 (N'20261214050628_HealthClinicPhase1dCare'),
 (N'20261215151043_HealthClinicPhase1fOwnerControl'),
 (N'20261215234022_HealthClinicPhase2ClinicDay'),
 (N'20261217045129_SchoolPoliciesModule'),
 (N'20261217202211_SchoolGradeActivation')
;
IF (SELECT COUNT(*) FROM @old) <> 66 THROW 50010, N'Adoption script error: the list of old migrations is not 66 rows. Nothing was changed.', 1;
BEGIN TRANSACTION;
IF EXISTS (SELECT 1 FROM __EFMigrationsHistory WITH (UPDLOCK, HOLDLOCK) WHERE MigrationId = @baseline)
BEGIN
    COMMIT;
    PRINT N'Already adopted: ' + @baseline + N' is recorded. Nothing was changed.';
    RETURN;
END;
DECLARE @missing int = (SELECT COUNT(*) FROM @old o WHERE NOT EXISTS (SELECT 1 FROM __EFMigrationsHistory h WHERE h.MigrationId = o.MigrationId));
DECLARE @other int = (SELECT COUNT(*) FROM __EFMigrationsHistory h WHERE NOT EXISTS (SELECT 1 FROM @old o WHERE o.MigrationId = h.MigrationId));
IF @missing > 0 OR @other > 0
BEGIN
    ROLLBACK;
    DECLARE @msg nvarchar(400) = CONCAT(N'Not adopted: this database is not exactly at the 66 migrations the Baseline replaces (missing ', @missing,
        N', other ', @other, N'). Nothing was changed.');
    THROW 50011, @msg, 1;
END;
INSERT INTO __EFMigrationsHistory (MigrationId, ProductVersion) VALUES (@baseline, N'9.0.20');
COMMIT;
PRINT N'Adopted: ' + @baseline + N' recorded after the 66 old migrations. No table was changed.';
