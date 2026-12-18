BEGIN TRANSACTION;
IF EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261215151043_HealthClinicPhase1fOwnerControl'
)
BEGIN
    EXEC(N'
    IF EXISTS (SELECT 1 FROM [ClinicAccountGrants])
       OR EXISTS (SELECT 1 FROM [ClinicMedicines])
       OR EXISTS (SELECT 1 FROM [MedicationAdministrations] WHERE [WitnessStaffId] IS NOT NULL OR [ControlledStoreChecked] = 1)
        THROW 50005, N''HealthClinicPhase1fOwnerControl cannot be rolled back: Super Admin clinical grants, catalogue medicines or controlled-dose records exist. Nothing was changed.'', 1;
    ');
END;

IF EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261215151043_HealthClinicPhase1fOwnerControl'
)
BEGIN
    ALTER TABLE [MedicationAdministrations] DROP CONSTRAINT [FK_MedicationAdministrations_StaffMembers_WitnessStaffId];
END;

IF EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261215151043_HealthClinicPhase1fOwnerControl'
)
BEGIN
    ALTER TABLE [MedicationAuthorizations] DROP CONSTRAINT [FK_MedicationAuthorizations_ClinicMedicines_MedicineId];
END;

IF EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261215151043_HealthClinicPhase1fOwnerControl'
)
BEGIN
    ALTER TABLE [StandingOrders] DROP CONSTRAINT [FK_StandingOrders_ClinicMedicines_MedicineId];
END;

IF EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261215151043_HealthClinicPhase1fOwnerControl'
)
BEGIN
    DROP TABLE [ClinicAccountGrants];
END;

IF EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261215151043_HealthClinicPhase1fOwnerControl'
)
BEGIN
    DROP TABLE [ClinicMedicines];
END;

IF EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261215151043_HealthClinicPhase1fOwnerControl'
)
BEGIN
    DROP INDEX [IX_StandingOrders_MedicineId] ON [StandingOrders];
END;

IF EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261215151043_HealthClinicPhase1fOwnerControl'
)
BEGIN
    DROP INDEX [IX_MedicationAuthorizations_MedicineId] ON [MedicationAuthorizations];
END;

IF EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261215151043_HealthClinicPhase1fOwnerControl'
)
BEGIN
    DROP INDEX [IX_MedicationAdministrations_WitnessStaffId] ON [MedicationAdministrations];
END;

IF EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261215151043_HealthClinicPhase1fOwnerControl'
)
BEGIN
    ALTER TABLE [MedicationAdministrations] DROP CONSTRAINT [CK_MedicationAdministrations_Witness];
END;

IF EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261215151043_HealthClinicPhase1fOwnerControl'
)
BEGIN
    DECLARE @var sysname;
    SELECT @var = [d].[name]
    FROM [sys].[default_constraints] [d]
    INNER JOIN [sys].[columns] [c] ON [d].[parent_column_id] = [c].[column_id] AND [d].[parent_object_id] = [c].[object_id]
    WHERE ([d].[parent_object_id] = OBJECT_ID(N'[StandingOrders]') AND [c].[name] = N'MedicineId');
    IF @var IS NOT NULL EXEC(N'ALTER TABLE [StandingOrders] DROP CONSTRAINT [' + @var + '];');
    ALTER TABLE [StandingOrders] DROP COLUMN [MedicineId];
END;

IF EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261215151043_HealthClinicPhase1fOwnerControl'
)
BEGIN
    DECLARE @var1 sysname;
    SELECT @var1 = [d].[name]
    FROM [sys].[default_constraints] [d]
    INNER JOIN [sys].[columns] [c] ON [d].[parent_column_id] = [c].[column_id] AND [d].[parent_object_id] = [c].[object_id]
    WHERE ([d].[parent_object_id] = OBJECT_ID(N'[MedicationAuthorizations]') AND [c].[name] = N'MedicineId');
    IF @var1 IS NOT NULL EXEC(N'ALTER TABLE [MedicationAuthorizations] DROP CONSTRAINT [' + @var1 + '];');
    ALTER TABLE [MedicationAuthorizations] DROP COLUMN [MedicineId];
END;

IF EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261215151043_HealthClinicPhase1fOwnerControl'
)
BEGIN
    DECLARE @var2 sysname;
    SELECT @var2 = [d].[name]
    FROM [sys].[default_constraints] [d]
    INNER JOIN [sys].[columns] [c] ON [d].[parent_column_id] = [c].[column_id] AND [d].[parent_object_id] = [c].[object_id]
    WHERE ([d].[parent_object_id] = OBJECT_ID(N'[MedicationAdministrations]') AND [c].[name] = N'ControlledStoreChecked');
    IF @var2 IS NOT NULL EXEC(N'ALTER TABLE [MedicationAdministrations] DROP CONSTRAINT [' + @var2 + '];');
    ALTER TABLE [MedicationAdministrations] DROP COLUMN [ControlledStoreChecked];
END;

IF EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261215151043_HealthClinicPhase1fOwnerControl'
)
BEGIN
    DECLARE @var3 sysname;
    SELECT @var3 = [d].[name]
    FROM [sys].[default_constraints] [d]
    INNER JOIN [sys].[columns] [c] ON [d].[parent_column_id] = [c].[column_id] AND [d].[parent_object_id] = [c].[object_id]
    WHERE ([d].[parent_object_id] = OBJECT_ID(N'[MedicationAdministrations]') AND [c].[name] = N'WitnessName');
    IF @var3 IS NOT NULL EXEC(N'ALTER TABLE [MedicationAdministrations] DROP CONSTRAINT [' + @var3 + '];');
    ALTER TABLE [MedicationAdministrations] DROP COLUMN [WitnessName];
END;

IF EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261215151043_HealthClinicPhase1fOwnerControl'
)
BEGIN
    DECLARE @var4 sysname;
    SELECT @var4 = [d].[name]
    FROM [sys].[default_constraints] [d]
    INNER JOIN [sys].[columns] [c] ON [d].[parent_column_id] = [c].[column_id] AND [d].[parent_object_id] = [c].[object_id]
    WHERE ([d].[parent_object_id] = OBJECT_ID(N'[MedicationAdministrations]') AND [c].[name] = N'WitnessStaffId');
    IF @var4 IS NOT NULL EXEC(N'ALTER TABLE [MedicationAdministrations] DROP CONSTRAINT [' + @var4 + '];');
    ALTER TABLE [MedicationAdministrations] DROP COLUMN [WitnessStaffId];
END;

IF EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261215151043_HealthClinicPhase1fOwnerControl'
)
BEGIN
    DELETE FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261215151043_HealthClinicPhase1fOwnerControl';
END;

COMMIT;
GO

