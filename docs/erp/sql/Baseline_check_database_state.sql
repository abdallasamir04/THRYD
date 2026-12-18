-- READ-ONLY: reports where a THRYD database stands relative to the Baseline migration (20261218040517_Baseline) and
-- which step it needs before the new build runs on it. Changes nothing. Run it first on any database whose state is not
-- known (for example the hosted MonsterASP database), in sqlcmd or the host's SQL query tool.
SET NOCOUNT ON;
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
DECLARE @tables int = (SELECT COUNT(*) FROM sys.tables WHERE is_ms_shipped = 0);
IF OBJECT_ID(N'dbo.__EFMigrationsHistory') IS NULL
BEGIN
    SELECT DB_NAME() AS [Database], @tables AS UserTables, 0 AS HistoryRows,
        CASE WHEN @tables = 0 THEN N'C. EMPTY: the new build creates it from the Baseline (dotnet ef database update, or one start with Database:MigrateOnStartup=true).'
             ELSE N'X. STOP: tables but no EF history. Not a THRYD database built by migrations; do not adopt.' END AS Verdict;
    RETURN;
END;
DECLARE @h TABLE (MigrationId nvarchar(150) PRIMARY KEY);
INSERT @h EXEC (N'SELECT MigrationId FROM dbo.__EFMigrationsHistory');
DECLARE @rows int = (SELECT COUNT(*) FROM @h);
DECLARE @hasBaseline bit = CASE WHEN EXISTS (SELECT 1 FROM @h WHERE MigrationId = @baseline) THEN 1 ELSE 0 END;
DECLARE @oldPresent int = (SELECT COUNT(*) FROM @h h JOIN @old o ON o.MigrationId = h.MigrationId);
DECLARE @other int = (SELECT COUNT(*) FROM @h h WHERE h.MigrationId <> @baseline AND NOT EXISTS (SELECT 1 FROM @old o WHERE o.MigrationId = h.MigrationId));
SELECT DB_NAME() AS [Database], @tables AS UserTables, @rows AS HistoryRows, @oldPresent AS OldMigrationsPresent,
    @hasBaseline AS BaselineRecorded, @other AS UnknownRows, (SELECT MAX(MigrationId) FROM @h WHERE MigrationId <> @baseline) AS LastOldMigration,
    CASE
        WHEN @other > 0 THEN N'X. STOP: unknown migration rows. Do not adopt; investigate.'
        WHEN @hasBaseline = 1 AND @oldPresent IN (0, 66) THEN N'B. ALREADY AT THE BASELINE: nothing to do.'
        WHEN @hasBaseline = 1 THEN N'X. STOP: Baseline recorded but the old history is partial. Investigate.'
        WHEN @oldPresent = 66 THEN N'A. READY TO ADOPT: run Baseline_adopt_existing_database.sql (after a verified backup).'
        WHEN @rows = 0 AND @tables <= 1 THEN N'C. EMPTY: the new build creates it from the Baseline.'
        ELSE N'D. BEHIND: ' + CAST(66 - @oldPresent AS nvarchar(5)) + N' old migration(s) missing (listed below). Apply them with the pre-Baseline build first (docs/erp/MIGRATION_BASELINE_2026-12-18.md section 4), then adopt.'
    END AS Verdict;
IF @hasBaseline = 0 SELECT o.MigrationId AS MissingOldMigration FROM @old o WHERE NOT EXISTS (SELECT 1 FROM @h h WHERE h.MigrationId = o.MigrationId) ORDER BY o.MigrationId;
