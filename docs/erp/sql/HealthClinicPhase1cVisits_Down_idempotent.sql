BEGIN TRANSACTION;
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

COMMIT;
GO

