BEGIN TRANSACTION;
IF EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261215234022_HealthClinicPhase2ClinicDay'
)
BEGIN
    EXEC(N'
    IF (
       EXISTS (SELECT 1 FROM [ClinicAttachments])
       OR EXISTS (SELECT 1 FROM [ClinicBeds])
       OR EXISTS (SELECT 1 FROM [ClinicEmergencyActions])
       OR EXISTS (SELECT 1 FROM [ClinicFacilities])
       OR EXISTS (SELECT 1 FROM [ClinicFollowUps])
       OR EXISTS (SELECT 1 FROM [ClinicGuardianCollections])
       OR EXISTS (SELECT 1 FROM [ClinicHospitalReferrals])
       OR EXISTS (SELECT 1 FROM [ClinicMedicationOrders])
       OR EXISTS (SELECT 1 FROM [ClinicMedicineInteractions])
       OR EXISTS (SELECT 1 FROM [ClinicNotificationTemplates])
       OR EXISTS (SELECT 1 FROM [ClinicProfiles])
       OR EXISTS (SELECT 1 FROM [ClinicStaffProfiles])
       OR EXISTS (SELECT 1 FROM [ClinicStockBatches])
       OR EXISTS (SELECT 1 FROM [ClinicVisitStepLogs])
       OR EXISTS (SELECT 1 FROM [DoctorConsultations])
       OR EXISTS (SELECT 1 FROM [GuardianNotifications])
       OR EXISTS (SELECT 1 FROM [NurseAssessments])
       OR EXISTS (SELECT 1 FROM [ClinicObservationSessions])
       OR EXISTS (SELECT 1 FROM [ClinicAdverseReactions])
       OR EXISTS (SELECT 1 FROM [ClinicDutyShifts])
       OR EXISTS (SELECT 1 FROM [ClinicStockTransactions])
       OR EXISTS (SELECT 1 FROM [ConsultationRevisions])
       OR EXISTS (SELECT 1 FROM [NotificationDeliveryAttempts])
       OR EXISTS (SELECT 1 FROM [ClinicObservationReadings])
       OR EXISTS (SELECT 1 FROM [MedicationAdministrations] WHERE [ClinicOrderId] IS NOT NULL OR [IdentityCheck] IS NOT NULL)
       OR EXISTS (SELECT 1 FROM [ClinicVitalSigns] WHERE [WeightKg] IS NOT NULL)
       OR EXISTS (SELECT 1 FROM [ClinicMedicines] WHERE [ActiveIngredient] IS NOT NULL OR [BrandName] IS NOT NULL OR [MaxSingleDose] IS NOT NULL OR [MaxDailyDose] IS NOT NULL OR [MinIntervalMinutes] IS NOT NULL OR [IsAntibiotic] = 1)
       OR EXISTS (SELECT 1 FROM [ClinicVisits] WHERE [Reasons] IS NOT NULL OR [StageChangedAt] IS NOT NULL OR [DischargedBy] IS NOT NULL OR [EmergencyDeclaredAt] IS NOT NULL OR [AssignedNurseStaffId] IS NOT NULL OR [AssignedDoctorStaffId] IS NOT NULL))
        THROW 50006, N''HealthClinicPhase2ClinicDay cannot be rolled back: clinic-day records or configuration exist. Nothing was changed.'', 1;
    ');
END;

IF EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261215234022_HealthClinicPhase2ClinicDay'
)
BEGIN
    ALTER TABLE [ClinicVisits] DROP CONSTRAINT [FK_ClinicVisits_Classes_ReturnClassId];
END;

IF EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261215234022_HealthClinicPhase2ClinicDay'
)
BEGIN
    ALTER TABLE [MedicationAdministrations] DROP CONSTRAINT [FK_MedicationAdministrations_ClinicMedicationOrders_ClinicOrderId];
END;

IF EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261215234022_HealthClinicPhase2ClinicDay'
)
BEGIN
    DROP TABLE [ClinicAdverseReactions];
END;

IF EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261215234022_HealthClinicPhase2ClinicDay'
)
BEGIN
    DROP TABLE [ClinicAttachments];
END;

IF EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261215234022_HealthClinicPhase2ClinicDay'
)
BEGIN
    DROP TABLE [ClinicDutyShifts];
END;

IF EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261215234022_HealthClinicPhase2ClinicDay'
)
BEGIN
    DROP TABLE [ClinicEmergencyActions];
END;

IF EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261215234022_HealthClinicPhase2ClinicDay'
)
BEGIN
    DROP TABLE [ClinicFacilities];
END;

IF EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261215234022_HealthClinicPhase2ClinicDay'
)
BEGIN
    DROP TABLE [ClinicGuardianCollections];
END;

IF EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261215234022_HealthClinicPhase2ClinicDay'
)
BEGIN
    DROP TABLE [ClinicHospitalReferrals];
END;

IF EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261215234022_HealthClinicPhase2ClinicDay'
)
BEGIN
    DROP TABLE [ClinicMedicineInteractions];
END;

IF EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261215234022_HealthClinicPhase2ClinicDay'
)
BEGIN
    DROP TABLE [ClinicNotificationTemplates];
END;

IF EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261215234022_HealthClinicPhase2ClinicDay'
)
BEGIN
    DROP TABLE [ClinicObservationReadings];
END;

IF EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261215234022_HealthClinicPhase2ClinicDay'
)
BEGIN
    DROP TABLE [ClinicProfiles];
END;

IF EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261215234022_HealthClinicPhase2ClinicDay'
)
BEGIN
    DROP TABLE [ClinicStockTransactions];
END;

IF EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261215234022_HealthClinicPhase2ClinicDay'
)
BEGIN
    DROP TABLE [ClinicVisitStepLogs];
END;

IF EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261215234022_HealthClinicPhase2ClinicDay'
)
BEGIN
    DROP TABLE [ConsultationRevisions];
END;

IF EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261215234022_HealthClinicPhase2ClinicDay'
)
BEGIN
    DROP TABLE [NotificationDeliveryAttempts];
END;

IF EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261215234022_HealthClinicPhase2ClinicDay'
)
BEGIN
    DROP TABLE [NurseAssessments];
END;

IF EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261215234022_HealthClinicPhase2ClinicDay'
)
BEGIN
    DROP TABLE [ClinicFollowUps];
END;

IF EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261215234022_HealthClinicPhase2ClinicDay'
)
BEGIN
    DROP TABLE [ClinicMedicationOrders];
END;

IF EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261215234022_HealthClinicPhase2ClinicDay'
)
BEGIN
    DROP TABLE [ClinicStaffProfiles];
END;

IF EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261215234022_HealthClinicPhase2ClinicDay'
)
BEGIN
    DROP TABLE [ClinicObservationSessions];
END;

IF EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261215234022_HealthClinicPhase2ClinicDay'
)
BEGIN
    DROP TABLE [ClinicStockBatches];
END;

IF EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261215234022_HealthClinicPhase2ClinicDay'
)
BEGIN
    DROP TABLE [DoctorConsultations];
END;

IF EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261215234022_HealthClinicPhase2ClinicDay'
)
BEGIN
    DROP TABLE [GuardianNotifications];
END;

IF EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261215234022_HealthClinicPhase2ClinicDay'
)
BEGIN
    DROP TABLE [ClinicBeds];
END;

IF EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261215234022_HealthClinicPhase2ClinicDay'
)
BEGIN
    DROP INDEX [IX_MedicationAdministrations_ClinicOrderId_GivenAt] ON [MedicationAdministrations];
END;

IF EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261215234022_HealthClinicPhase2ClinicDay'
)
BEGIN
    ALTER TABLE [MedicationAdministrations] DROP CONSTRAINT [CK_MedicationAdministrations_OneBasis];
END;

IF EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261215234022_HealthClinicPhase2ClinicDay'
)
BEGIN
    ALTER TABLE [ClinicVitalSigns] DROP CONSTRAINT [CK_ClinicVitalSigns_AnyValue];
END;

IF EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261215234022_HealthClinicPhase2ClinicDay'
)
BEGIN
    ALTER TABLE [ClinicVitalSigns] DROP CONSTRAINT [CK_ClinicVitalSigns_Weight];
END;

IF EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261215234022_HealthClinicPhase2ClinicDay'
)
BEGIN
    DROP INDEX [IX_ClinicVisits_Queue] ON [ClinicVisits];
END;

IF EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261215234022_HealthClinicPhase2ClinicDay'
)
BEGIN
    DROP INDEX [IX_ClinicVisits_ReturnClassId] ON [ClinicVisits];
END;

IF EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261215234022_HealthClinicPhase2ClinicDay'
)
BEGIN
    ALTER TABLE [ClinicVisits] DROP CONSTRAINT [CK_ClinicVisits_EmergencyBasis];
END;

IF EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261215234022_HealthClinicPhase2ClinicDay'
)
BEGIN
    ALTER TABLE [ClinicVisits] DROP CONSTRAINT [CK_ClinicVisits_EmergencyClosed];
END;

IF EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261215234022_HealthClinicPhase2ClinicDay'
)
BEGIN
    ALTER TABLE [ClinicVisits] DROP CONSTRAINT [CK_ClinicVisits_OperationalOnly];
END;

IF EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261215234022_HealthClinicPhase2ClinicDay'
)
BEGIN
    ALTER TABLE [ClinicVisits] DROP CONSTRAINT [CK_ClinicVisits_SentBy];
END;

IF EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261215234022_HealthClinicPhase2ClinicDay'
)
BEGIN
    ALTER TABLE [ClinicVisits] DROP CONSTRAINT [CK_ClinicVisits_Stage];
END;

IF EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261215234022_HealthClinicPhase2ClinicDay'
)
BEGIN
    ALTER TABLE [ClinicVisits] DROP CONSTRAINT [CK_ClinicVisits_Urgency];
END;

IF EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261215234022_HealthClinicPhase2ClinicDay'
)
BEGIN
    ALTER TABLE [ClinicVisitEvents] DROP CONSTRAINT [CK_ClinicVisitEvents_Kind];
END;

IF EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261215234022_HealthClinicPhase2ClinicDay'
)
BEGIN
    DROP INDEX [IX_ClinicMedicines_ActiveIngredient] ON [ClinicMedicines];
END;

IF EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261215234022_HealthClinicPhase2ClinicDay'
)
BEGIN
    ALTER TABLE [ClinicMedicines] DROP CONSTRAINT [CK_ClinicMedicines_Category];
END;

IF EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261215234022_HealthClinicPhase2ClinicDay'
)
BEGIN
    ALTER TABLE [ClinicMedicines] DROP CONSTRAINT [CK_ClinicMedicines_Interval];
END;

IF EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261215234022_HealthClinicPhase2ClinicDay'
)
BEGIN
    ALTER TABLE [ClinicMedicines] DROP CONSTRAINT [CK_ClinicMedicines_Limits];
END;

IF EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261215234022_HealthClinicPhase2ClinicDay'
)
BEGIN
    ALTER TABLE [ClinicMedicines] DROP CONSTRAINT [CK_ClinicMedicines_LimitUnit];
END;

IF EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261215234022_HealthClinicPhase2ClinicDay'
)
BEGIN
    ALTER TABLE [ClinicMedicines] DROP CONSTRAINT [CK_ClinicMedicines_MinStock];
END;

IF EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261215234022_HealthClinicPhase2ClinicDay'
)
BEGIN
    DECLARE @var sysname;
    SELECT @var = [d].[name]
    FROM [sys].[default_constraints] [d]
    INNER JOIN [sys].[columns] [c] ON [d].[parent_column_id] = [c].[column_id] AND [d].[parent_object_id] = [c].[object_id]
    WHERE ([d].[parent_object_id] = OBJECT_ID(N'[MedicationAdministrations]') AND [c].[name] = N'ClinicOrderId');
    IF @var IS NOT NULL EXEC(N'ALTER TABLE [MedicationAdministrations] DROP CONSTRAINT [' + @var + '];');
    ALTER TABLE [MedicationAdministrations] DROP COLUMN [ClinicOrderId];
END;

IF EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261215234022_HealthClinicPhase2ClinicDay'
)
BEGIN
    DECLARE @var1 sysname;
    SELECT @var1 = [d].[name]
    FROM [sys].[default_constraints] [d]
    INNER JOIN [sys].[columns] [c] ON [d].[parent_column_id] = [c].[column_id] AND [d].[parent_object_id] = [c].[object_id]
    WHERE ([d].[parent_object_id] = OBJECT_ID(N'[MedicationAdministrations]') AND [c].[name] = N'IdentityCheck');
    IF @var1 IS NOT NULL EXEC(N'ALTER TABLE [MedicationAdministrations] DROP CONSTRAINT [' + @var1 + '];');
    ALTER TABLE [MedicationAdministrations] DROP COLUMN [IdentityCheck];
END;

IF EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261215234022_HealthClinicPhase2ClinicDay'
)
BEGIN
    DECLARE @var2 sysname;
    SELECT @var2 = [d].[name]
    FROM [sys].[default_constraints] [d]
    INNER JOIN [sys].[columns] [c] ON [d].[parent_column_id] = [c].[column_id] AND [d].[parent_object_id] = [c].[object_id]
    WHERE ([d].[parent_object_id] = OBJECT_ID(N'[ClinicVitalSigns]') AND [c].[name] = N'WeightKg');
    IF @var2 IS NOT NULL EXEC(N'ALTER TABLE [ClinicVitalSigns] DROP CONSTRAINT [' + @var2 + '];');
    ALTER TABLE [ClinicVitalSigns] DROP COLUMN [WeightKg];
END;

IF EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261215234022_HealthClinicPhase2ClinicDay'
)
BEGIN
    DECLARE @var3 sysname;
    SELECT @var3 = [d].[name]
    FROM [sys].[default_constraints] [d]
    INNER JOIN [sys].[columns] [c] ON [d].[parent_column_id] = [c].[column_id] AND [d].[parent_object_id] = [c].[object_id]
    WHERE ([d].[parent_object_id] = OBJECT_ID(N'[ClinicVisits]') AND [c].[name] = N'AssignedDoctorName');
    IF @var3 IS NOT NULL EXEC(N'ALTER TABLE [ClinicVisits] DROP CONSTRAINT [' + @var3 + '];');
    ALTER TABLE [ClinicVisits] DROP COLUMN [AssignedDoctorName];
END;

IF EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261215234022_HealthClinicPhase2ClinicDay'
)
BEGIN
    DECLARE @var4 sysname;
    SELECT @var4 = [d].[name]
    FROM [sys].[default_constraints] [d]
    INNER JOIN [sys].[columns] [c] ON [d].[parent_column_id] = [c].[column_id] AND [d].[parent_object_id] = [c].[object_id]
    WHERE ([d].[parent_object_id] = OBJECT_ID(N'[ClinicVisits]') AND [c].[name] = N'AssignedDoctorStaffId');
    IF @var4 IS NOT NULL EXEC(N'ALTER TABLE [ClinicVisits] DROP CONSTRAINT [' + @var4 + '];');
    ALTER TABLE [ClinicVisits] DROP COLUMN [AssignedDoctorStaffId];
END;

IF EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261215234022_HealthClinicPhase2ClinicDay'
)
BEGIN
    DECLARE @var5 sysname;
    SELECT @var5 = [d].[name]
    FROM [sys].[default_constraints] [d]
    INNER JOIN [sys].[columns] [c] ON [d].[parent_column_id] = [c].[column_id] AND [d].[parent_object_id] = [c].[object_id]
    WHERE ([d].[parent_object_id] = OBJECT_ID(N'[ClinicVisits]') AND [c].[name] = N'AssignedNurseName');
    IF @var5 IS NOT NULL EXEC(N'ALTER TABLE [ClinicVisits] DROP CONSTRAINT [' + @var5 + '];');
    ALTER TABLE [ClinicVisits] DROP COLUMN [AssignedNurseName];
END;

IF EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261215234022_HealthClinicPhase2ClinicDay'
)
BEGIN
    DECLARE @var6 sysname;
    SELECT @var6 = [d].[name]
    FROM [sys].[default_constraints] [d]
    INNER JOIN [sys].[columns] [c] ON [d].[parent_column_id] = [c].[column_id] AND [d].[parent_object_id] = [c].[object_id]
    WHERE ([d].[parent_object_id] = OBJECT_ID(N'[ClinicVisits]') AND [c].[name] = N'AssignedNurseStaffId');
    IF @var6 IS NOT NULL EXEC(N'ALTER TABLE [ClinicVisits] DROP CONSTRAINT [' + @var6 + '];');
    ALTER TABLE [ClinicVisits] DROP COLUMN [AssignedNurseStaffId];
END;

IF EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261215234022_HealthClinicPhase2ClinicDay'
)
BEGIN
    DECLARE @var7 sysname;
    SELECT @var7 = [d].[name]
    FROM [sys].[default_constraints] [d]
    INNER JOIN [sys].[columns] [c] ON [d].[parent_column_id] = [c].[column_id] AND [d].[parent_object_id] = [c].[object_id]
    WHERE ([d].[parent_object_id] = OBJECT_ID(N'[ClinicVisits]') AND [c].[name] = N'DischargeInstructions');
    IF @var7 IS NOT NULL EXEC(N'ALTER TABLE [ClinicVisits] DROP CONSTRAINT [' + @var7 + '];');
    ALTER TABLE [ClinicVisits] DROP COLUMN [DischargeInstructions];
END;

IF EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261215234022_HealthClinicPhase2ClinicDay'
)
BEGIN
    DECLARE @var8 sysname;
    SELECT @var8 = [d].[name]
    FROM [sys].[default_constraints] [d]
    INNER JOIN [sys].[columns] [c] ON [d].[parent_column_id] = [c].[column_id] AND [d].[parent_object_id] = [c].[object_id]
    WHERE ([d].[parent_object_id] = OBJECT_ID(N'[ClinicVisits]') AND [c].[name] = N'DischargedAt');
    IF @var8 IS NOT NULL EXEC(N'ALTER TABLE [ClinicVisits] DROP CONSTRAINT [' + @var8 + '];');
    ALTER TABLE [ClinicVisits] DROP COLUMN [DischargedAt];
END;

IF EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261215234022_HealthClinicPhase2ClinicDay'
)
BEGIN
    DECLARE @var9 sysname;
    SELECT @var9 = [d].[name]
    FROM [sys].[default_constraints] [d]
    INNER JOIN [sys].[columns] [c] ON [d].[parent_column_id] = [c].[column_id] AND [d].[parent_object_id] = [c].[object_id]
    WHERE ([d].[parent_object_id] = OBJECT_ID(N'[ClinicVisits]') AND [c].[name] = N'DischargedBy');
    IF @var9 IS NOT NULL EXEC(N'ALTER TABLE [ClinicVisits] DROP CONSTRAINT [' + @var9 + '];');
    ALTER TABLE [ClinicVisits] DROP COLUMN [DischargedBy];
END;

IF EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261215234022_HealthClinicPhase2ClinicDay'
)
BEGIN
    DECLARE @var10 sysname;
    SELECT @var10 = [d].[name]
    FROM [sys].[default_constraints] [d]
    INNER JOIN [sys].[columns] [c] ON [d].[parent_column_id] = [c].[column_id] AND [d].[parent_object_id] = [c].[object_id]
    WHERE ([d].[parent_object_id] = OBJECT_ID(N'[ClinicVisits]') AND [c].[name] = N'EmergencyBasisAt');
    IF @var10 IS NOT NULL EXEC(N'ALTER TABLE [ClinicVisits] DROP CONSTRAINT [' + @var10 + '];');
    ALTER TABLE [ClinicVisits] DROP COLUMN [EmergencyBasisAt];
END;

IF EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261215234022_HealthClinicPhase2ClinicDay'
)
BEGIN
    DECLARE @var11 sysname;
    SELECT @var11 = [d].[name]
    FROM [sys].[default_constraints] [d]
    INNER JOIN [sys].[columns] [c] ON [d].[parent_column_id] = [c].[column_id] AND [d].[parent_object_id] = [c].[object_id]
    WHERE ([d].[parent_object_id] = OBJECT_ID(N'[ClinicVisits]') AND [c].[name] = N'EmergencyBasisBy');
    IF @var11 IS NOT NULL EXEC(N'ALTER TABLE [ClinicVisits] DROP CONSTRAINT [' + @var11 + '];');
    ALTER TABLE [ClinicVisits] DROP COLUMN [EmergencyBasisBy];
END;

IF EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261215234022_HealthClinicPhase2ClinicDay'
)
BEGIN
    DECLARE @var12 sysname;
    SELECT @var12 = [d].[name]
    FROM [sys].[default_constraints] [d]
    INNER JOIN [sys].[columns] [c] ON [d].[parent_column_id] = [c].[column_id] AND [d].[parent_object_id] = [c].[object_id]
    WHERE ([d].[parent_object_id] = OBJECT_ID(N'[ClinicVisits]') AND [c].[name] = N'EmergencyBasisReason');
    IF @var12 IS NOT NULL EXEC(N'ALTER TABLE [ClinicVisits] DROP CONSTRAINT [' + @var12 + '];');
    ALTER TABLE [ClinicVisits] DROP COLUMN [EmergencyBasisReason];
END;

IF EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261215234022_HealthClinicPhase2ClinicDay'
)
BEGIN
    DECLARE @var13 sysname;
    SELECT @var13 = [d].[name]
    FROM [sys].[default_constraints] [d]
    INNER JOIN [sys].[columns] [c] ON [d].[parent_column_id] = [c].[column_id] AND [d].[parent_object_id] = [c].[object_id]
    WHERE ([d].[parent_object_id] = OBJECT_ID(N'[ClinicVisits]') AND [c].[name] = N'EmergencyClosedAt');
    IF @var13 IS NOT NULL EXEC(N'ALTER TABLE [ClinicVisits] DROP CONSTRAINT [' + @var13 + '];');
    ALTER TABLE [ClinicVisits] DROP COLUMN [EmergencyClosedAt];
END;

IF EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261215234022_HealthClinicPhase2ClinicDay'
)
BEGIN
    DECLARE @var14 sysname;
    SELECT @var14 = [d].[name]
    FROM [sys].[default_constraints] [d]
    INNER JOIN [sys].[columns] [c] ON [d].[parent_column_id] = [c].[column_id] AND [d].[parent_object_id] = [c].[object_id]
    WHERE ([d].[parent_object_id] = OBJECT_ID(N'[ClinicVisits]') AND [c].[name] = N'EmergencyClosedBy');
    IF @var14 IS NOT NULL EXEC(N'ALTER TABLE [ClinicVisits] DROP CONSTRAINT [' + @var14 + '];');
    ALTER TABLE [ClinicVisits] DROP COLUMN [EmergencyClosedBy];
END;

IF EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261215234022_HealthClinicPhase2ClinicDay'
)
BEGIN
    DECLARE @var15 sysname;
    SELECT @var15 = [d].[name]
    FROM [sys].[default_constraints] [d]
    INNER JOIN [sys].[columns] [c] ON [d].[parent_column_id] = [c].[column_id] AND [d].[parent_object_id] = [c].[object_id]
    WHERE ([d].[parent_object_id] = OBJECT_ID(N'[ClinicVisits]') AND [c].[name] = N'EmergencyDeclaredAt');
    IF @var15 IS NOT NULL EXEC(N'ALTER TABLE [ClinicVisits] DROP CONSTRAINT [' + @var15 + '];');
    ALTER TABLE [ClinicVisits] DROP COLUMN [EmergencyDeclaredAt];
END;

IF EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261215234022_HealthClinicPhase2ClinicDay'
)
BEGIN
    DECLARE @var16 sysname;
    SELECT @var16 = [d].[name]
    FROM [sys].[default_constraints] [d]
    INNER JOIN [sys].[columns] [c] ON [d].[parent_column_id] = [c].[column_id] AND [d].[parent_object_id] = [c].[object_id]
    WHERE ([d].[parent_object_id] = OBJECT_ID(N'[ClinicVisits]') AND [c].[name] = N'EmergencyDeclaredBy');
    IF @var16 IS NOT NULL EXEC(N'ALTER TABLE [ClinicVisits] DROP CONSTRAINT [' + @var16 + '];');
    ALTER TABLE [ClinicVisits] DROP COLUMN [EmergencyDeclaredBy];
END;

IF EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261215234022_HealthClinicPhase2ClinicDay'
)
BEGIN
    DECLARE @var17 sysname;
    SELECT @var17 = [d].[name]
    FROM [sys].[default_constraints] [d]
    INNER JOIN [sys].[columns] [c] ON [d].[parent_column_id] = [c].[column_id] AND [d].[parent_object_id] = [c].[object_id]
    WHERE ([d].[parent_object_id] = OBJECT_ID(N'[ClinicVisits]') AND [c].[name] = N'EmergencyResponsibleName');
    IF @var17 IS NOT NULL EXEC(N'ALTER TABLE [ClinicVisits] DROP CONSTRAINT [' + @var17 + '];');
    ALTER TABLE [ClinicVisits] DROP COLUMN [EmergencyResponsibleName];
END;

IF EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261215234022_HealthClinicPhase2ClinicDay'
)
BEGIN
    DECLARE @var18 sysname;
    SELECT @var18 = [d].[name]
    FROM [sys].[default_constraints] [d]
    INNER JOIN [sys].[columns] [c] ON [d].[parent_column_id] = [c].[column_id] AND [d].[parent_object_id] = [c].[object_id]
    WHERE ([d].[parent_object_id] = OBJECT_ID(N'[ClinicVisits]') AND [c].[name] = N'EmergencyResponsibleStaffId');
    IF @var18 IS NOT NULL EXEC(N'ALTER TABLE [ClinicVisits] DROP CONSTRAINT [' + @var18 + '];');
    ALTER TABLE [ClinicVisits] DROP COLUMN [EmergencyResponsibleStaffId];
END;

IF EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261215234022_HealthClinicPhase2ClinicDay'
)
BEGIN
    DECLARE @var19 sysname;
    SELECT @var19 = [d].[name]
    FROM [sys].[default_constraints] [d]
    INNER JOIN [sys].[columns] [c] ON [d].[parent_column_id] = [c].[column_id] AND [d].[parent_object_id] = [c].[object_id]
    WHERE ([d].[parent_object_id] = OBJECT_ID(N'[ClinicVisits]') AND [c].[name] = N'EmergencyReview');
    IF @var19 IS NOT NULL EXEC(N'ALTER TABLE [ClinicVisits] DROP CONSTRAINT [' + @var19 + '];');
    ALTER TABLE [ClinicVisits] DROP COLUMN [EmergencyReview];
END;

IF EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261215234022_HealthClinicPhase2ClinicDay'
)
BEGIN
    DECLARE @var20 sysname;
    SELECT @var20 = [d].[name]
    FROM [sys].[default_constraints] [d]
    INNER JOIN [sys].[columns] [c] ON [d].[parent_column_id] = [c].[column_id] AND [d].[parent_object_id] = [c].[object_id]
    WHERE ([d].[parent_object_id] = OBJECT_ID(N'[ClinicVisits]') AND [c].[name] = N'Escorted');
    IF @var20 IS NOT NULL EXEC(N'ALTER TABLE [ClinicVisits] DROP CONSTRAINT [' + @var20 + '];');
    ALTER TABLE [ClinicVisits] DROP COLUMN [Escorted];
END;

IF EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261215234022_HealthClinicPhase2ClinicDay'
)
BEGIN
    DECLARE @var21 sysname;
    SELECT @var21 = [d].[name]
    FROM [sys].[default_constraints] [d]
    INNER JOIN [sys].[columns] [c] ON [d].[parent_column_id] = [c].[column_id] AND [d].[parent_object_id] = [c].[object_id]
    WHERE ([d].[parent_object_id] = OBJECT_ID(N'[ClinicVisits]') AND [c].[name] = N'Origin');
    IF @var21 IS NOT NULL EXEC(N'ALTER TABLE [ClinicVisits] DROP CONSTRAINT [' + @var21 + '];');
    ALTER TABLE [ClinicVisits] DROP COLUMN [Origin];
END;

IF EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261215234022_HealthClinicPhase2ClinicDay'
)
BEGIN
    DECLARE @var22 sysname;
    SELECT @var22 = [d].[name]
    FROM [sys].[default_constraints] [d]
    INNER JOIN [sys].[columns] [c] ON [d].[parent_column_id] = [c].[column_id] AND [d].[parent_object_id] = [c].[object_id]
    WHERE ([d].[parent_object_id] = OBJECT_ID(N'[ClinicVisits]') AND [c].[name] = N'Reasons');
    IF @var22 IS NOT NULL EXEC(N'ALTER TABLE [ClinicVisits] DROP CONSTRAINT [' + @var22 + '];');
    ALTER TABLE [ClinicVisits] DROP COLUMN [Reasons];
END;

IF EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261215234022_HealthClinicPhase2ClinicDay'
)
BEGIN
    DECLARE @var23 sysname;
    SELECT @var23 = [d].[name]
    FROM [sys].[default_constraints] [d]
    INNER JOIN [sys].[columns] [c] ON [d].[parent_column_id] = [c].[column_id] AND [d].[parent_object_id] = [c].[object_id]
    WHERE ([d].[parent_object_id] = OBJECT_ID(N'[ClinicVisits]') AND [c].[name] = N'ReceptionNote');
    IF @var23 IS NOT NULL EXEC(N'ALTER TABLE [ClinicVisits] DROP CONSTRAINT [' + @var23 + '];');
    ALTER TABLE [ClinicVisits] DROP COLUMN [ReceptionNote];
END;

IF EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261215234022_HealthClinicPhase2ClinicDay'
)
BEGIN
    DECLARE @var24 sysname;
    SELECT @var24 = [d].[name]
    FROM [sys].[default_constraints] [d]
    INNER JOIN [sys].[columns] [c] ON [d].[parent_column_id] = [c].[column_id] AND [d].[parent_object_id] = [c].[object_id]
    WHERE ([d].[parent_object_id] = OBJECT_ID(N'[ClinicVisits]') AND [c].[name] = N'ReferringName');
    IF @var24 IS NOT NULL EXEC(N'ALTER TABLE [ClinicVisits] DROP CONSTRAINT [' + @var24 + '];');
    ALTER TABLE [ClinicVisits] DROP COLUMN [ReferringName];
END;

IF EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261215234022_HealthClinicPhase2ClinicDay'
)
BEGIN
    DECLARE @var25 sysname;
    SELECT @var25 = [d].[name]
    FROM [sys].[default_constraints] [d]
    INNER JOIN [sys].[columns] [c] ON [d].[parent_column_id] = [c].[column_id] AND [d].[parent_object_id] = [c].[object_id]
    WHERE ([d].[parent_object_id] = OBJECT_ID(N'[ClinicVisits]') AND [c].[name] = N'ReferringStaffId');
    IF @var25 IS NOT NULL EXEC(N'ALTER TABLE [ClinicVisits] DROP CONSTRAINT [' + @var25 + '];');
    ALTER TABLE [ClinicVisits] DROP COLUMN [ReferringStaffId];
END;

IF EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261215234022_HealthClinicPhase2ClinicDay'
)
BEGIN
    DECLARE @var26 sysname;
    SELECT @var26 = [d].[name]
    FROM [sys].[default_constraints] [d]
    INNER JOIN [sys].[columns] [c] ON [d].[parent_column_id] = [c].[column_id] AND [d].[parent_object_id] = [c].[object_id]
    WHERE ([d].[parent_object_id] = OBJECT_ID(N'[ClinicVisits]') AND [c].[name] = N'ReturnClassId');
    IF @var26 IS NOT NULL EXEC(N'ALTER TABLE [ClinicVisits] DROP CONSTRAINT [' + @var26 + '];');
    ALTER TABLE [ClinicVisits] DROP COLUMN [ReturnClassId];
END;

IF EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261215234022_HealthClinicPhase2ClinicDay'
)
BEGIN
    DECLARE @var27 sysname;
    SELECT @var27 = [d].[name]
    FROM [sys].[default_constraints] [d]
    INNER JOIN [sys].[columns] [c] ON [d].[parent_column_id] = [c].[column_id] AND [d].[parent_object_id] = [c].[object_id]
    WHERE ([d].[parent_object_id] = OBJECT_ID(N'[ClinicVisits]') AND [c].[name] = N'SentBy');
    IF @var27 IS NOT NULL EXEC(N'ALTER TABLE [ClinicVisits] DROP CONSTRAINT [' + @var27 + '];');
    ALTER TABLE [ClinicVisits] DROP COLUMN [SentBy];
END;

IF EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261215234022_HealthClinicPhase2ClinicDay'
)
BEGIN
    DECLARE @var28 sysname;
    SELECT @var28 = [d].[name]
    FROM [sys].[default_constraints] [d]
    INNER JOIN [sys].[columns] [c] ON [d].[parent_column_id] = [c].[column_id] AND [d].[parent_object_id] = [c].[object_id]
    WHERE ([d].[parent_object_id] = OBJECT_ID(N'[ClinicVisits]') AND [c].[name] = N'Stage');
    IF @var28 IS NOT NULL EXEC(N'ALTER TABLE [ClinicVisits] DROP CONSTRAINT [' + @var28 + '];');
    ALTER TABLE [ClinicVisits] DROP COLUMN [Stage];
END;

IF EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261215234022_HealthClinicPhase2ClinicDay'
)
BEGIN
    DECLARE @var29 sysname;
    SELECT @var29 = [d].[name]
    FROM [sys].[default_constraints] [d]
    INNER JOIN [sys].[columns] [c] ON [d].[parent_column_id] = [c].[column_id] AND [d].[parent_object_id] = [c].[object_id]
    WHERE ([d].[parent_object_id] = OBJECT_ID(N'[ClinicVisits]') AND [c].[name] = N'StageChangedAt');
    IF @var29 IS NOT NULL EXEC(N'ALTER TABLE [ClinicVisits] DROP CONSTRAINT [' + @var29 + '];');
    ALTER TABLE [ClinicVisits] DROP COLUMN [StageChangedAt];
END;

IF EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261215234022_HealthClinicPhase2ClinicDay'
)
BEGIN
    DECLARE @var30 sysname;
    SELECT @var30 = [d].[name]
    FROM [sys].[default_constraints] [d]
    INNER JOIN [sys].[columns] [c] ON [d].[parent_column_id] = [c].[column_id] AND [d].[parent_object_id] = [c].[object_id]
    WHERE ([d].[parent_object_id] = OBJECT_ID(N'[ClinicVisits]') AND [c].[name] = N'TeacherNotified');
    IF @var30 IS NOT NULL EXEC(N'ALTER TABLE [ClinicVisits] DROP CONSTRAINT [' + @var30 + '];');
    ALTER TABLE [ClinicVisits] DROP COLUMN [TeacherNotified];
END;

IF EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261215234022_HealthClinicPhase2ClinicDay'
)
BEGIN
    DECLARE @var31 sysname;
    SELECT @var31 = [d].[name]
    FROM [sys].[default_constraints] [d]
    INNER JOIN [sys].[columns] [c] ON [d].[parent_column_id] = [c].[column_id] AND [d].[parent_object_id] = [c].[object_id]
    WHERE ([d].[parent_object_id] = OBJECT_ID(N'[ClinicVisits]') AND [c].[name] = N'Urgency');
    IF @var31 IS NOT NULL EXEC(N'ALTER TABLE [ClinicVisits] DROP CONSTRAINT [' + @var31 + '];');
    ALTER TABLE [ClinicVisits] DROP COLUMN [Urgency];
END;

IF EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261215234022_HealthClinicPhase2ClinicDay'
)
BEGIN
    DECLARE @var32 sysname;
    SELECT @var32 = [d].[name]
    FROM [sys].[default_constraints] [d]
    INNER JOIN [sys].[columns] [c] ON [d].[parent_column_id] = [c].[column_id] AND [d].[parent_object_id] = [c].[object_id]
    WHERE ([d].[parent_object_id] = OBJECT_ID(N'[ClinicMedicines]') AND [c].[name] = N'ActiveIngredient');
    IF @var32 IS NOT NULL EXEC(N'ALTER TABLE [ClinicMedicines] DROP CONSTRAINT [' + @var32 + '];');
    ALTER TABLE [ClinicMedicines] DROP COLUMN [ActiveIngredient];
END;

IF EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261215234022_HealthClinicPhase2ClinicDay'
)
BEGIN
    DECLARE @var33 sysname;
    SELECT @var33 = [d].[name]
    FROM [sys].[default_constraints] [d]
    INNER JOIN [sys].[columns] [c] ON [d].[parent_column_id] = [c].[column_id] AND [d].[parent_object_id] = [c].[object_id]
    WHERE ([d].[parent_object_id] = OBJECT_ID(N'[ClinicMedicines]') AND [c].[name] = N'BrandName');
    IF @var33 IS NOT NULL EXEC(N'ALTER TABLE [ClinicMedicines] DROP CONSTRAINT [' + @var33 + '];');
    ALTER TABLE [ClinicMedicines] DROP COLUMN [BrandName];
END;

IF EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261215234022_HealthClinicPhase2ClinicDay'
)
BEGIN
    DECLARE @var34 sysname;
    SELECT @var34 = [d].[name]
    FROM [sys].[default_constraints] [d]
    INNER JOIN [sys].[columns] [c] ON [d].[parent_column_id] = [c].[column_id] AND [d].[parent_object_id] = [c].[object_id]
    WHERE ([d].[parent_object_id] = OBJECT_ID(N'[ClinicMedicines]') AND [c].[name] = N'Category');
    IF @var34 IS NOT NULL EXEC(N'ALTER TABLE [ClinicMedicines] DROP CONSTRAINT [' + @var34 + '];');
    ALTER TABLE [ClinicMedicines] DROP COLUMN [Category];
END;

IF EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261215234022_HealthClinicPhase2ClinicDay'
)
BEGIN
    DECLARE @var35 sysname;
    SELECT @var35 = [d].[name]
    FROM [sys].[default_constraints] [d]
    INNER JOIN [sys].[columns] [c] ON [d].[parent_column_id] = [c].[column_id] AND [d].[parent_object_id] = [c].[object_id]
    WHERE ([d].[parent_object_id] = OBJECT_ID(N'[ClinicMedicines]') AND [c].[name] = N'DoseUnit');
    IF @var35 IS NOT NULL EXEC(N'ALTER TABLE [ClinicMedicines] DROP CONSTRAINT [' + @var35 + '];');
    ALTER TABLE [ClinicMedicines] DROP COLUMN [DoseUnit];
END;

IF EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261215234022_HealthClinicPhase2ClinicDay'
)
BEGIN
    DECLARE @var36 sysname;
    SELECT @var36 = [d].[name]
    FROM [sys].[default_constraints] [d]
    INNER JOIN [sys].[columns] [c] ON [d].[parent_column_id] = [c].[column_id] AND [d].[parent_object_id] = [c].[object_id]
    WHERE ([d].[parent_object_id] = OBJECT_ID(N'[ClinicMedicines]') AND [c].[name] = N'IsAntibiotic');
    IF @var36 IS NOT NULL EXEC(N'ALTER TABLE [ClinicMedicines] DROP CONSTRAINT [' + @var36 + '];');
    ALTER TABLE [ClinicMedicines] DROP COLUMN [IsAntibiotic];
END;

IF EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261215234022_HealthClinicPhase2ClinicDay'
)
BEGIN
    DECLARE @var37 sysname;
    SELECT @var37 = [d].[name]
    FROM [sys].[default_constraints] [d]
    INNER JOIN [sys].[columns] [c] ON [d].[parent_column_id] = [c].[column_id] AND [d].[parent_object_id] = [c].[object_id]
    WHERE ([d].[parent_object_id] = OBJECT_ID(N'[ClinicMedicines]') AND [c].[name] = N'MaxDailyDose');
    IF @var37 IS NOT NULL EXEC(N'ALTER TABLE [ClinicMedicines] DROP CONSTRAINT [' + @var37 + '];');
    ALTER TABLE [ClinicMedicines] DROP COLUMN [MaxDailyDose];
END;

IF EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261215234022_HealthClinicPhase2ClinicDay'
)
BEGIN
    DECLARE @var38 sysname;
    SELECT @var38 = [d].[name]
    FROM [sys].[default_constraints] [d]
    INNER JOIN [sys].[columns] [c] ON [d].[parent_column_id] = [c].[column_id] AND [d].[parent_object_id] = [c].[object_id]
    WHERE ([d].[parent_object_id] = OBJECT_ID(N'[ClinicMedicines]') AND [c].[name] = N'MaxSingleDose');
    IF @var38 IS NOT NULL EXEC(N'ALTER TABLE [ClinicMedicines] DROP CONSTRAINT [' + @var38 + '];');
    ALTER TABLE [ClinicMedicines] DROP COLUMN [MaxSingleDose];
END;

IF EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261215234022_HealthClinicPhase2ClinicDay'
)
BEGIN
    DECLARE @var39 sysname;
    SELECT @var39 = [d].[name]
    FROM [sys].[default_constraints] [d]
    INNER JOIN [sys].[columns] [c] ON [d].[parent_column_id] = [c].[column_id] AND [d].[parent_object_id] = [c].[object_id]
    WHERE ([d].[parent_object_id] = OBJECT_ID(N'[ClinicMedicines]') AND [c].[name] = N'MinIntervalMinutes');
    IF @var39 IS NOT NULL EXEC(N'ALTER TABLE [ClinicMedicines] DROP CONSTRAINT [' + @var39 + '];');
    ALTER TABLE [ClinicMedicines] DROP COLUMN [MinIntervalMinutes];
END;

IF EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261215234022_HealthClinicPhase2ClinicDay'
)
BEGIN
    DECLARE @var40 sysname;
    SELECT @var40 = [d].[name]
    FROM [sys].[default_constraints] [d]
    INNER JOIN [sys].[columns] [c] ON [d].[parent_column_id] = [c].[column_id] AND [d].[parent_object_id] = [c].[object_id]
    WHERE ([d].[parent_object_id] = OBJECT_ID(N'[ClinicMedicines]') AND [c].[name] = N'MinimumStock');
    IF @var40 IS NOT NULL EXEC(N'ALTER TABLE [ClinicMedicines] DROP CONSTRAINT [' + @var40 + '];');
    ALTER TABLE [ClinicMedicines] DROP COLUMN [MinimumStock];
END;

IF EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261215234022_HealthClinicPhase2ClinicDay'
)
BEGIN
    DECLARE @var41 sysname;
    SELECT @var41 = [d].[name]
    FROM [sys].[default_constraints] [d]
    INNER JOIN [sys].[columns] [c] ON [d].[parent_column_id] = [c].[column_id] AND [d].[parent_object_id] = [c].[object_id]
    WHERE ([d].[parent_object_id] = OBJECT_ID(N'[ClinicMedicines]') AND [c].[name] = N'Storage');
    IF @var41 IS NOT NULL EXEC(N'ALTER TABLE [ClinicMedicines] DROP CONSTRAINT [' + @var41 + '];');
    ALTER TABLE [ClinicMedicines] DROP COLUMN [Storage];
END;

IF EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261215234022_HealthClinicPhase2ClinicDay'
)
BEGIN
    EXEC(N'ALTER TABLE [MedicationAdministrations] ADD CONSTRAINT [CK_MedicationAdministrations_OneBasis] CHECK (([AuthorizationId] IS NOT NULL AND [StandingOrderId] IS NULL) OR ([AuthorizationId] IS NULL AND [StandingOrderId] IS NOT NULL))');
END;

IF EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261215234022_HealthClinicPhase2ClinicDay'
)
BEGIN
    EXEC(N'ALTER TABLE [ClinicVitalSigns] ADD CONSTRAINT [CK_ClinicVitalSigns_AnyValue] CHECK (COALESCE([TemperatureC], [Systolic], [Diastolic], [Pulse], [RespiratoryRate], [SpO2], [GlucoseMgDl], [PainScore]) IS NOT NULL)');
END;

IF EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261215234022_HealthClinicPhase2ClinicDay'
)
BEGIN
    EXEC(N'ALTER TABLE [ClinicVisits] ADD CONSTRAINT [CK_ClinicVisits_OperationalOnly] CHECK ([RecordedWithoutConsent] = 0 OR ([ComplaintCategory] IS NULL AND [ComplaintText] IS NULL AND [Assessment] IS NULL AND [Treatment] IS NULL AND [ConfidentialNote] IS NULL AND [ReferralNote] IS NULL AND [HeadInjury] = 0))');
END;

IF EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261215234022_HealthClinicPhase2ClinicDay'
)
BEGIN
    EXEC(N'ALTER TABLE [ClinicVisitEvents] ADD CONSTRAINT [CK_ClinicVisitEvents_Kind] CHECK ([Kind] BETWEEN 1 AND 14)');
END;

IF EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261215234022_HealthClinicPhase2ClinicDay'
)
BEGIN
    DELETE FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261215234022_HealthClinicPhase2ClinicDay';
END;

COMMIT;
GO

