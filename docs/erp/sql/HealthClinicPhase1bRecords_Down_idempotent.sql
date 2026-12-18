BEGIN TRANSACTION;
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

COMMIT;
GO

