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

COMMIT;
GO

