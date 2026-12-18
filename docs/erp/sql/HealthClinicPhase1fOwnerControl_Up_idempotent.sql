BEGIN TRANSACTION;
IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261215151043_HealthClinicPhase1fOwnerControl'
)
BEGIN
    ALTER TABLE [StandingOrders] ADD [MedicineId] int NULL;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261215151043_HealthClinicPhase1fOwnerControl'
)
BEGIN
    ALTER TABLE [MedicationAuthorizations] ADD [MedicineId] int NULL;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261215151043_HealthClinicPhase1fOwnerControl'
)
BEGIN
    ALTER TABLE [MedicationAdministrations] ADD [ControlledStoreChecked] bit NOT NULL DEFAULT CAST(0 AS bit);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261215151043_HealthClinicPhase1fOwnerControl'
)
BEGIN
    ALTER TABLE [MedicationAdministrations] ADD [WitnessName] nvarchar(150) NULL;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261215151043_HealthClinicPhase1fOwnerControl'
)
BEGIN
    ALTER TABLE [MedicationAdministrations] ADD [WitnessStaffId] int NULL;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261215151043_HealthClinicPhase1fOwnerControl'
)
BEGIN
    CREATE TABLE [ClinicAccountGrants] (
        [Id] int NOT NULL IDENTITY,
        [AccountId] nvarchar(450) NOT NULL,
        [Permission] int NOT NULL,
        [Reason] nvarchar(300) NOT NULL,
        [GrantedAt] datetime2 NOT NULL,
        [GrantedBy] nvarchar(150) NOT NULL,
        [RevokedAt] datetime2 NULL,
        [RevokedBy] nvarchar(150) NULL,
        [RevokedReason] nvarchar(300) NULL,
        CONSTRAINT [PK_ClinicAccountGrants] PRIMARY KEY ([Id]),
        CONSTRAINT [CK_ClinicAccountGrants_Permission] CHECK ([Permission] BETWEEN 1 AND 99),
        CONSTRAINT [CK_ClinicAccountGrants_Revoked] CHECK (([RevokedAt] IS NULL AND [RevokedBy] IS NULL AND [RevokedReason] IS NULL) OR ([RevokedAt] IS NOT NULL AND [RevokedBy] IS NOT NULL AND [RevokedReason] IS NOT NULL)),
        CONSTRAINT [FK_ClinicAccountGrants_AspNetUsers_AccountId] FOREIGN KEY ([AccountId]) REFERENCES [AspNetUsers] ([Id])
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261215151043_HealthClinicPhase1fOwnerControl'
)
BEGIN
    CREATE TABLE [ClinicMedicines] (
        [Id] int NOT NULL IDENTITY,
        [Name] nvarchar(100) NOT NULL,
        [Strength] nvarchar(50) NULL,
        [Form] nvarchar(50) NOT NULL,
        [Route] nvarchar(50) NULL,
        [AllergyClass] nvarchar(50) NULL,
        [IsControlled] bit NOT NULL,
        [IsActive] bit NOT NULL,
        [Note] nvarchar(300) NULL,
        [CreatedBy] nvarchar(150) NULL,
        [UpdatedBy] nvarchar(150) NULL,
        [CreatedAt] datetime2 NOT NULL,
        [UpdatedAt] datetime2 NOT NULL,
        CONSTRAINT [PK_ClinicMedicines] PRIMARY KEY ([Id])
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261215151043_HealthClinicPhase1fOwnerControl'
)
BEGIN
    CREATE INDEX [IX_StandingOrders_MedicineId] ON [StandingOrders] ([MedicineId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261215151043_HealthClinicPhase1fOwnerControl'
)
BEGIN
    CREATE INDEX [IX_MedicationAuthorizations_MedicineId] ON [MedicationAuthorizations] ([MedicineId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261215151043_HealthClinicPhase1fOwnerControl'
)
BEGIN
    CREATE INDEX [IX_MedicationAdministrations_WitnessStaffId] ON [MedicationAdministrations] ([WitnessStaffId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261215151043_HealthClinicPhase1fOwnerControl'
)
BEGIN
    EXEC(N'ALTER TABLE [MedicationAdministrations] ADD CONSTRAINT [CK_MedicationAdministrations_Witness] CHECK ([WitnessStaffId] IS NULL OR [ByStaffId] IS NULL OR [WitnessStaffId] <> [ByStaffId])');
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261215151043_HealthClinicPhase1fOwnerControl'
)
BEGIN
    CREATE INDEX [IX_ClinicAccountGrants_GrantedAt] ON [ClinicAccountGrants] ([GrantedAt]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261215151043_HealthClinicPhase1fOwnerControl'
)
BEGIN
    EXEC(N'CREATE UNIQUE INDEX [IX_ClinicAccountGrants_OneLive] ON [ClinicAccountGrants] ([AccountId], [Permission]) WHERE [RevokedAt] IS NULL');
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261215151043_HealthClinicPhase1fOwnerControl'
)
BEGIN
    EXEC(N'CREATE UNIQUE INDEX [IX_ClinicMedicines_Product] ON [ClinicMedicines] ([Name], [Strength], [Form]) WHERE [Strength] IS NOT NULL');
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261215151043_HealthClinicPhase1fOwnerControl'
)
BEGIN
    ALTER TABLE [MedicationAdministrations] ADD CONSTRAINT [FK_MedicationAdministrations_StaffMembers_WitnessStaffId] FOREIGN KEY ([WitnessStaffId]) REFERENCES [StaffMembers] ([Id]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261215151043_HealthClinicPhase1fOwnerControl'
)
BEGIN
    ALTER TABLE [MedicationAuthorizations] ADD CONSTRAINT [FK_MedicationAuthorizations_ClinicMedicines_MedicineId] FOREIGN KEY ([MedicineId]) REFERENCES [ClinicMedicines] ([Id]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261215151043_HealthClinicPhase1fOwnerControl'
)
BEGIN
    ALTER TABLE [StandingOrders] ADD CONSTRAINT [FK_StandingOrders_ClinicMedicines_MedicineId] FOREIGN KEY ([MedicineId]) REFERENCES [ClinicMedicines] ([Id]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261215151043_HealthClinicPhase1fOwnerControl'
)
BEGIN
    INSERT INTO [__EFMigrationsHistory] ([MigrationId], [ProductVersion])
    VALUES (N'20261215151043_HealthClinicPhase1fOwnerControl', N'9.0.20');
END;

COMMIT;
GO

