BEGIN TRANSACTION;
IF EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261214050628_HealthClinicPhase1dCare'
)
BEGIN
    EXEC(N'
    IF EXISTS (SELECT 1 FROM [MedicationAuthorizations])
       OR EXISTS (SELECT 1 FROM [StandingOrders])
       OR EXISTS (SELECT 1 FROM [MedicationAdministrations])
       OR EXISTS (SELECT 1 FROM [MedicationErrorReports])
       OR EXISTS (SELECT 1 FROM [InjuryReports])
       OR EXISTS (SELECT 1 FROM [InjuryWitnesses])
       OR EXISTS (SELECT 1 FROM [SickLeaveCertificates])
       OR EXISTS (SELECT 1 FROM [AttendanceExcuses])
        THROW 50004, N''HealthClinicPhase1dCare cannot be rolled back: Health & Clinic medication, injury, sick-leave or attendance-excuse records exist. Nothing was changed.'', 1;
    ');
END;

IF EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261214050628_HealthClinicPhase1dCare'
)
BEGIN
    DROP TABLE [AttendanceExcuses];
END;

IF EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261214050628_HealthClinicPhase1dCare'
)
BEGIN
    DROP TABLE [InjuryWitnesses];
END;

IF EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261214050628_HealthClinicPhase1dCare'
)
BEGIN
    DROP TABLE [MedicationErrorReports];
END;

IF EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261214050628_HealthClinicPhase1dCare'
)
BEGIN
    DROP TABLE [SickLeaveCertificates];
END;

IF EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261214050628_HealthClinicPhase1dCare'
)
BEGIN
    DROP TABLE [InjuryReports];
END;

IF EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261214050628_HealthClinicPhase1dCare'
)
BEGIN
    DROP TABLE [MedicationAdministrations];
END;

IF EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261214050628_HealthClinicPhase1dCare'
)
BEGIN
    DROP TABLE [MedicationAuthorizations];
END;

IF EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261214050628_HealthClinicPhase1dCare'
)
BEGIN
    DROP TABLE [StandingOrders];
END;

IF EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261214050628_HealthClinicPhase1dCare'
)
BEGIN
    DELETE FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261214050628_HealthClinicPhase1dCare';
END;

IF EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261214043448_HealthClinicPhase1cVisits'
)
BEGIN
    EXEC(N'
    IF EXISTS (SELECT 1 FROM [ClinicVisits])
       OR EXISTS (SELECT 1 FROM [ClinicVitalSigns])
       OR EXISTS (SELECT 1 FROM [ClinicVisitEvents])
        THROW 50003, N''HealthClinicPhase1cVisits cannot be rolled back: Health & Clinic visits exist. Nothing was changed.'', 1;
    ');
END;

IF EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261214043448_HealthClinicPhase1cVisits'
)
BEGIN
    DROP TABLE [ClinicVisitEvents];
END;

IF EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261214043448_HealthClinicPhase1cVisits'
)
BEGIN
    DROP TABLE [ClinicVitalSigns];
END;

IF EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261214043448_HealthClinicPhase1cVisits'
)
BEGIN
    DROP TABLE [ClinicVisits];
END;

IF EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261214043448_HealthClinicPhase1cVisits'
)
BEGIN
    DELETE FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261214043448_HealthClinicPhase1cVisits';
END;

IF EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261213221647_HealthClinicPhase1bRecords'
)
BEGIN
    EXEC(N'
    IF EXISTS (SELECT 1 FROM [StudentHealthProfiles])
       OR EXISTS (SELECT 1 FROM [HealthConditions])
       OR EXISTS (SELECT 1 FROM [HealthRecordChanges])
       OR EXISTS (SELECT 1 FROM [ClinicFiles])
       OR EXISTS (SELECT 1 FROM [StudentDocumentTypes] WHERE [IsHealthDocument] IS NOT NULL)
        THROW 50002, N''HealthClinicPhase1bRecords cannot be rolled back: Health & Clinic Phase 1b data exists (health profiles, conditions, their history, clinic files or document classifications). Nothing was changed.'', 1;
    ');
END;

IF EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261213221647_HealthClinicPhase1bRecords'
)
BEGIN
    DROP TABLE [ClinicFiles];
END;

IF EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261213221647_HealthClinicPhase1bRecords'
)
BEGIN
    DROP TABLE [HealthConditions];
END;

IF EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261213221647_HealthClinicPhase1bRecords'
)
BEGIN
    DROP TABLE [HealthRecordChanges];
END;

IF EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261213221647_HealthClinicPhase1bRecords'
)
BEGIN
    DROP TABLE [StudentHealthProfiles];
END;

IF EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261213221647_HealthClinicPhase1bRecords'
)
BEGIN
    DECLARE @var sysname;
    SELECT @var = [d].[name]
    FROM [sys].[default_constraints] [d]
    INNER JOIN [sys].[columns] [c] ON [d].[parent_column_id] = [c].[column_id] AND [d].[parent_object_id] = [c].[object_id]
    WHERE ([d].[parent_object_id] = OBJECT_ID(N'[StudentDocumentTypes]') AND [c].[name] = N'IsHealthDocument');
    IF @var IS NOT NULL EXEC(N'ALTER TABLE [StudentDocumentTypes] DROP CONSTRAINT [' + @var + '];');
    ALTER TABLE [StudentDocumentTypes] DROP COLUMN [IsHealthDocument];
END;

IF EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261213221647_HealthClinicPhase1bRecords'
)
BEGIN
    DELETE FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261213221647_HealthClinicPhase1bRecords';
END;

IF EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261213205931_HealthClinicPhase1aFoundation'
)
BEGIN
    EXEC(N'
    IF EXISTS (SELECT 1 FROM [HealthBreakGlassSessions])
       OR EXISTS (SELECT 1 FROM [SensitiveAccessLogs]
                  WHERE [Action] IS NOT NULL OR [SubjectStudentId] IS NOT NULL OR [Reason] IS NOT NULL OR [BreakGlassSessionId] IS NOT NULL)
       OR EXISTS (SELECT 1 FROM [GuardianConsents]
                  WHERE [Purpose] > 5 OR [Scope] IS NOT NULL OR [ValidFrom] IS NOT NULL OR [ValidUntil] IS NOT NULL)
        THROW 50001, N''HealthClinicPhase1aFoundation cannot be rolled back: Health & Clinic data exists (break-glass sessions, access-log detail or health consents). Nothing was changed.'', 1;
    ');
END;

IF EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261213205931_HealthClinicPhase1aFoundation'
)
BEGIN
    DROP TABLE [HealthBreakGlassSessions];
END;

IF EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261213205931_HealthClinicPhase1aFoundation'
)
BEGIN
    DROP INDEX [IX_SensitiveAccessLogs_BreakGlass] ON [SensitiveAccessLogs];
END;

IF EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261213205931_HealthClinicPhase1aFoundation'
)
BEGIN
    DROP INDEX [IX_SensitiveAccessLogs_Module_At] ON [SensitiveAccessLogs];
END;

IF EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261213205931_HealthClinicPhase1aFoundation'
)
BEGIN
    DROP INDEX [IX_SensitiveAccessLogs_Module_Subject_At] ON [SensitiveAccessLogs];
END;

IF EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261213205931_HealthClinicPhase1aFoundation'
)
BEGIN
    ALTER TABLE [SensitiveAccessLogs] DROP CONSTRAINT [CK_SensitiveAccessLogs_Action];
END;

IF EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261213205931_HealthClinicPhase1aFoundation'
)
BEGIN
    ALTER TABLE [GuardianConsents] DROP CONSTRAINT [CK_GuardianConsents_Purpose];
END;

IF EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261213205931_HealthClinicPhase1aFoundation'
)
BEGIN
    ALTER TABLE [GuardianConsents] DROP CONSTRAINT [CK_GuardianConsents_Scope];
END;

IF EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261213205931_HealthClinicPhase1aFoundation'
)
BEGIN
    ALTER TABLE [GuardianConsents] DROP CONSTRAINT [CK_GuardianConsents_ScopePurpose];
END;

IF EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261213205931_HealthClinicPhase1aFoundation'
)
BEGIN
    ALTER TABLE [GuardianConsents] DROP CONSTRAINT [CK_GuardianConsents_Validity];
END;

IF EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261213205931_HealthClinicPhase1aFoundation'
)
BEGIN
    DECLARE @var1 sysname;
    SELECT @var1 = [d].[name]
    FROM [sys].[default_constraints] [d]
    INNER JOIN [sys].[columns] [c] ON [d].[parent_column_id] = [c].[column_id] AND [d].[parent_object_id] = [c].[object_id]
    WHERE ([d].[parent_object_id] = OBJECT_ID(N'[SensitiveAccessLogs]') AND [c].[name] = N'Action');
    IF @var1 IS NOT NULL EXEC(N'ALTER TABLE [SensitiveAccessLogs] DROP CONSTRAINT [' + @var1 + '];');
    ALTER TABLE [SensitiveAccessLogs] DROP COLUMN [Action];
END;

IF EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261213205931_HealthClinicPhase1aFoundation'
)
BEGIN
    DECLARE @var2 sysname;
    SELECT @var2 = [d].[name]
    FROM [sys].[default_constraints] [d]
    INNER JOIN [sys].[columns] [c] ON [d].[parent_column_id] = [c].[column_id] AND [d].[parent_object_id] = [c].[object_id]
    WHERE ([d].[parent_object_id] = OBJECT_ID(N'[SensitiveAccessLogs]') AND [c].[name] = N'BreakGlassSessionId');
    IF @var2 IS NOT NULL EXEC(N'ALTER TABLE [SensitiveAccessLogs] DROP CONSTRAINT [' + @var2 + '];');
    ALTER TABLE [SensitiveAccessLogs] DROP COLUMN [BreakGlassSessionId];
END;

IF EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261213205931_HealthClinicPhase1aFoundation'
)
BEGIN
    DECLARE @var3 sysname;
    SELECT @var3 = [d].[name]
    FROM [sys].[default_constraints] [d]
    INNER JOIN [sys].[columns] [c] ON [d].[parent_column_id] = [c].[column_id] AND [d].[parent_object_id] = [c].[object_id]
    WHERE ([d].[parent_object_id] = OBJECT_ID(N'[SensitiveAccessLogs]') AND [c].[name] = N'Reason');
    IF @var3 IS NOT NULL EXEC(N'ALTER TABLE [SensitiveAccessLogs] DROP CONSTRAINT [' + @var3 + '];');
    ALTER TABLE [SensitiveAccessLogs] DROP COLUMN [Reason];
END;

IF EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261213205931_HealthClinicPhase1aFoundation'
)
BEGIN
    DECLARE @var4 sysname;
    SELECT @var4 = [d].[name]
    FROM [sys].[default_constraints] [d]
    INNER JOIN [sys].[columns] [c] ON [d].[parent_column_id] = [c].[column_id] AND [d].[parent_object_id] = [c].[object_id]
    WHERE ([d].[parent_object_id] = OBJECT_ID(N'[SensitiveAccessLogs]') AND [c].[name] = N'SubjectStudentId');
    IF @var4 IS NOT NULL EXEC(N'ALTER TABLE [SensitiveAccessLogs] DROP CONSTRAINT [' + @var4 + '];');
    ALTER TABLE [SensitiveAccessLogs] DROP COLUMN [SubjectStudentId];
END;

IF EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261213205931_HealthClinicPhase1aFoundation'
)
BEGIN
    DECLARE @var5 sysname;
    SELECT @var5 = [d].[name]
    FROM [sys].[default_constraints] [d]
    INNER JOIN [sys].[columns] [c] ON [d].[parent_column_id] = [c].[column_id] AND [d].[parent_object_id] = [c].[object_id]
    WHERE ([d].[parent_object_id] = OBJECT_ID(N'[GuardianConsents]') AND [c].[name] = N'Scope');
    IF @var5 IS NOT NULL EXEC(N'ALTER TABLE [GuardianConsents] DROP CONSTRAINT [' + @var5 + '];');
    ALTER TABLE [GuardianConsents] DROP COLUMN [Scope];
END;

IF EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261213205931_HealthClinicPhase1aFoundation'
)
BEGIN
    DECLARE @var6 sysname;
    SELECT @var6 = [d].[name]
    FROM [sys].[default_constraints] [d]
    INNER JOIN [sys].[columns] [c] ON [d].[parent_column_id] = [c].[column_id] AND [d].[parent_object_id] = [c].[object_id]
    WHERE ([d].[parent_object_id] = OBJECT_ID(N'[GuardianConsents]') AND [c].[name] = N'ValidFrom');
    IF @var6 IS NOT NULL EXEC(N'ALTER TABLE [GuardianConsents] DROP CONSTRAINT [' + @var6 + '];');
    ALTER TABLE [GuardianConsents] DROP COLUMN [ValidFrom];
END;

IF EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261213205931_HealthClinicPhase1aFoundation'
)
BEGIN
    DECLARE @var7 sysname;
    SELECT @var7 = [d].[name]
    FROM [sys].[default_constraints] [d]
    INNER JOIN [sys].[columns] [c] ON [d].[parent_column_id] = [c].[column_id] AND [d].[parent_object_id] = [c].[object_id]
    WHERE ([d].[parent_object_id] = OBJECT_ID(N'[GuardianConsents]') AND [c].[name] = N'ValidUntil');
    IF @var7 IS NOT NULL EXEC(N'ALTER TABLE [GuardianConsents] DROP CONSTRAINT [' + @var7 + '];');
    ALTER TABLE [GuardianConsents] DROP COLUMN [ValidUntil];
END;

IF EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261213205931_HealthClinicPhase1aFoundation'
)
BEGIN
    EXEC(N'ALTER TABLE [GuardianConsents] ADD CONSTRAINT [CK_GuardianConsents_Purpose] CHECK ([Purpose] BETWEEN 1 AND 5)');
END;

IF EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261213205931_HealthClinicPhase1aFoundation'
)
BEGIN
    DELETE FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261213205931_HealthClinicPhase1aFoundation';
END;

COMMIT;
GO

