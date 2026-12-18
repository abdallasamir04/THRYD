BEGIN TRANSACTION;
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
    DECLARE @var sysname;
    SELECT @var = [d].[name]
    FROM [sys].[default_constraints] [d]
    INNER JOIN [sys].[columns] [c] ON [d].[parent_column_id] = [c].[column_id] AND [d].[parent_object_id] = [c].[object_id]
    WHERE ([d].[parent_object_id] = OBJECT_ID(N'[SensitiveAccessLogs]') AND [c].[name] = N'Action');
    IF @var IS NOT NULL EXEC(N'ALTER TABLE [SensitiveAccessLogs] DROP CONSTRAINT [' + @var + '];');
    ALTER TABLE [SensitiveAccessLogs] DROP COLUMN [Action];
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
    WHERE ([d].[parent_object_id] = OBJECT_ID(N'[SensitiveAccessLogs]') AND [c].[name] = N'BreakGlassSessionId');
    IF @var1 IS NOT NULL EXEC(N'ALTER TABLE [SensitiveAccessLogs] DROP CONSTRAINT [' + @var1 + '];');
    ALTER TABLE [SensitiveAccessLogs] DROP COLUMN [BreakGlassSessionId];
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
    WHERE ([d].[parent_object_id] = OBJECT_ID(N'[SensitiveAccessLogs]') AND [c].[name] = N'Reason');
    IF @var2 IS NOT NULL EXEC(N'ALTER TABLE [SensitiveAccessLogs] DROP CONSTRAINT [' + @var2 + '];');
    ALTER TABLE [SensitiveAccessLogs] DROP COLUMN [Reason];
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
    WHERE ([d].[parent_object_id] = OBJECT_ID(N'[SensitiveAccessLogs]') AND [c].[name] = N'SubjectStudentId');
    IF @var3 IS NOT NULL EXEC(N'ALTER TABLE [SensitiveAccessLogs] DROP CONSTRAINT [' + @var3 + '];');
    ALTER TABLE [SensitiveAccessLogs] DROP COLUMN [SubjectStudentId];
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
    WHERE ([d].[parent_object_id] = OBJECT_ID(N'[GuardianConsents]') AND [c].[name] = N'Scope');
    IF @var4 IS NOT NULL EXEC(N'ALTER TABLE [GuardianConsents] DROP CONSTRAINT [' + @var4 + '];');
    ALTER TABLE [GuardianConsents] DROP COLUMN [Scope];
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
    WHERE ([d].[parent_object_id] = OBJECT_ID(N'[GuardianConsents]') AND [c].[name] = N'ValidFrom');
    IF @var5 IS NOT NULL EXEC(N'ALTER TABLE [GuardianConsents] DROP CONSTRAINT [' + @var5 + '];');
    ALTER TABLE [GuardianConsents] DROP COLUMN [ValidFrom];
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
    WHERE ([d].[parent_object_id] = OBJECT_ID(N'[GuardianConsents]') AND [c].[name] = N'ValidUntil');
    IF @var6 IS NOT NULL EXEC(N'ALTER TABLE [GuardianConsents] DROP CONSTRAINT [' + @var6 + '];');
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

