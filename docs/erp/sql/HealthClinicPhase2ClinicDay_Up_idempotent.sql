BEGIN TRANSACTION;
IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261215234022_HealthClinicPhase2ClinicDay'
)
BEGIN
    ALTER TABLE [MedicationAdministrations] DROP CONSTRAINT [CK_MedicationAdministrations_OneBasis];
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261215234022_HealthClinicPhase2ClinicDay'
)
BEGIN
    ALTER TABLE [ClinicVitalSigns] DROP CONSTRAINT [CK_ClinicVitalSigns_AnyValue];
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261215234022_HealthClinicPhase2ClinicDay'
)
BEGIN
    ALTER TABLE [ClinicVisits] DROP CONSTRAINT [CK_ClinicVisits_OperationalOnly];
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261215234022_HealthClinicPhase2ClinicDay'
)
BEGIN
    ALTER TABLE [ClinicVisitEvents] DROP CONSTRAINT [CK_ClinicVisitEvents_Kind];
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261215234022_HealthClinicPhase2ClinicDay'
)
BEGIN
    ALTER TABLE [MedicationAdministrations] ADD [ClinicOrderId] int NULL;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261215234022_HealthClinicPhase2ClinicDay'
)
BEGIN
    ALTER TABLE [MedicationAdministrations] ADD [IdentityCheck] nvarchar(100) NULL;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261215234022_HealthClinicPhase2ClinicDay'
)
BEGIN
    ALTER TABLE [ClinicVitalSigns] ADD [WeightKg] decimal(5,1) NULL;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261215234022_HealthClinicPhase2ClinicDay'
)
BEGIN
    ALTER TABLE [ClinicVisits] ADD [AssignedDoctorName] nvarchar(150) NULL;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261215234022_HealthClinicPhase2ClinicDay'
)
BEGIN
    ALTER TABLE [ClinicVisits] ADD [AssignedDoctorStaffId] int NULL;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261215234022_HealthClinicPhase2ClinicDay'
)
BEGIN
    ALTER TABLE [ClinicVisits] ADD [AssignedNurseName] nvarchar(150) NULL;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261215234022_HealthClinicPhase2ClinicDay'
)
BEGIN
    ALTER TABLE [ClinicVisits] ADD [AssignedNurseStaffId] int NULL;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261215234022_HealthClinicPhase2ClinicDay'
)
BEGIN
    ALTER TABLE [ClinicVisits] ADD [DischargeInstructions] nvarchar(max) NULL;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261215234022_HealthClinicPhase2ClinicDay'
)
BEGIN
    ALTER TABLE [ClinicVisits] ADD [DischargedAt] datetime2 NULL;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261215234022_HealthClinicPhase2ClinicDay'
)
BEGIN
    ALTER TABLE [ClinicVisits] ADD [DischargedBy] nvarchar(150) NULL;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261215234022_HealthClinicPhase2ClinicDay'
)
BEGIN
    ALTER TABLE [ClinicVisits] ADD [EmergencyBasisAt] datetime2 NULL;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261215234022_HealthClinicPhase2ClinicDay'
)
BEGIN
    ALTER TABLE [ClinicVisits] ADD [EmergencyBasisBy] nvarchar(150) NULL;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261215234022_HealthClinicPhase2ClinicDay'
)
BEGIN
    ALTER TABLE [ClinicVisits] ADD [EmergencyBasisReason] nvarchar(300) NULL;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261215234022_HealthClinicPhase2ClinicDay'
)
BEGIN
    ALTER TABLE [ClinicVisits] ADD [EmergencyClosedAt] datetime2 NULL;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261215234022_HealthClinicPhase2ClinicDay'
)
BEGIN
    ALTER TABLE [ClinicVisits] ADD [EmergencyClosedBy] nvarchar(150) NULL;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261215234022_HealthClinicPhase2ClinicDay'
)
BEGIN
    ALTER TABLE [ClinicVisits] ADD [EmergencyDeclaredAt] datetime2 NULL;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261215234022_HealthClinicPhase2ClinicDay'
)
BEGIN
    ALTER TABLE [ClinicVisits] ADD [EmergencyDeclaredBy] nvarchar(150) NULL;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261215234022_HealthClinicPhase2ClinicDay'
)
BEGIN
    ALTER TABLE [ClinicVisits] ADD [EmergencyResponsibleName] nvarchar(150) NULL;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261215234022_HealthClinicPhase2ClinicDay'
)
BEGIN
    ALTER TABLE [ClinicVisits] ADD [EmergencyResponsibleStaffId] int NULL;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261215234022_HealthClinicPhase2ClinicDay'
)
BEGIN
    ALTER TABLE [ClinicVisits] ADD [EmergencyReview] nvarchar(max) NULL;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261215234022_HealthClinicPhase2ClinicDay'
)
BEGIN
    ALTER TABLE [ClinicVisits] ADD [Escorted] bit NULL;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261215234022_HealthClinicPhase2ClinicDay'
)
BEGIN
    ALTER TABLE [ClinicVisits] ADD [Origin] nvarchar(300) NULL;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261215234022_HealthClinicPhase2ClinicDay'
)
BEGIN
    ALTER TABLE [ClinicVisits] ADD [Reasons] nvarchar(300) NULL;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261215234022_HealthClinicPhase2ClinicDay'
)
BEGIN
    ALTER TABLE [ClinicVisits] ADD [ReceptionNote] nvarchar(max) NULL;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261215234022_HealthClinicPhase2ClinicDay'
)
BEGIN
    ALTER TABLE [ClinicVisits] ADD [ReferringName] nvarchar(150) NULL;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261215234022_HealthClinicPhase2ClinicDay'
)
BEGIN
    ALTER TABLE [ClinicVisits] ADD [ReferringStaffId] int NULL;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261215234022_HealthClinicPhase2ClinicDay'
)
BEGIN
    ALTER TABLE [ClinicVisits] ADD [ReturnClassId] int NULL;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261215234022_HealthClinicPhase2ClinicDay'
)
BEGIN
    ALTER TABLE [ClinicVisits] ADD [SentBy] tinyint NULL;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261215234022_HealthClinicPhase2ClinicDay'
)
BEGIN
    ALTER TABLE [ClinicVisits] ADD [Stage] tinyint NOT NULL DEFAULT CAST(0 AS tinyint);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261215234022_HealthClinicPhase2ClinicDay'
)
BEGIN
    ALTER TABLE [ClinicVisits] ADD [StageChangedAt] datetime2 NULL;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261215234022_HealthClinicPhase2ClinicDay'
)
BEGIN
    ALTER TABLE [ClinicVisits] ADD [TeacherNotified] bit NOT NULL DEFAULT CAST(0 AS bit);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261215234022_HealthClinicPhase2ClinicDay'
)
BEGIN
    ALTER TABLE [ClinicVisits] ADD [Urgency] tinyint NOT NULL DEFAULT CAST(0 AS tinyint);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261215234022_HealthClinicPhase2ClinicDay'
)
BEGIN
    ALTER TABLE [ClinicMedicines] ADD [ActiveIngredient] nvarchar(100) NULL;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261215234022_HealthClinicPhase2ClinicDay'
)
BEGIN
    ALTER TABLE [ClinicMedicines] ADD [BrandName] nvarchar(100) NULL;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261215234022_HealthClinicPhase2ClinicDay'
)
BEGIN
    ALTER TABLE [ClinicMedicines] ADD [Category] tinyint NULL;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261215234022_HealthClinicPhase2ClinicDay'
)
BEGIN
    ALTER TABLE [ClinicMedicines] ADD [DoseUnit] nvarchar(20) NULL;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261215234022_HealthClinicPhase2ClinicDay'
)
BEGIN
    ALTER TABLE [ClinicMedicines] ADD [IsAntibiotic] bit NOT NULL DEFAULT CAST(0 AS bit);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261215234022_HealthClinicPhase2ClinicDay'
)
BEGIN
    ALTER TABLE [ClinicMedicines] ADD [MaxDailyDose] decimal(10,3) NULL;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261215234022_HealthClinicPhase2ClinicDay'
)
BEGIN
    ALTER TABLE [ClinicMedicines] ADD [MaxSingleDose] decimal(10,3) NULL;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261215234022_HealthClinicPhase2ClinicDay'
)
BEGIN
    ALTER TABLE [ClinicMedicines] ADD [MinIntervalMinutes] int NULL;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261215234022_HealthClinicPhase2ClinicDay'
)
BEGIN
    ALTER TABLE [ClinicMedicines] ADD [MinimumStock] decimal(12,3) NULL;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261215234022_HealthClinicPhase2ClinicDay'
)
BEGIN
    ALTER TABLE [ClinicMedicines] ADD [Storage] tinyint NULL;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261215234022_HealthClinicPhase2ClinicDay'
)
BEGIN
    CREATE TABLE [ClinicAttachments] (
        [Id] int NOT NULL IDENTITY,
        [RecordKey] uniqueidentifier NOT NULL,
        [VisitId] int NOT NULL,
        [StudentId] int NOT NULL,
        [InjuryReportId] int NULL,
        [FileId] int NOT NULL,
        [Category] tinyint NOT NULL,
        [Description] nvarchar(max) NULL,
        [CapturedAt] datetime2 NOT NULL,
        [UploadedByStaffId] int NULL,
        [UploadedBy] nvarchar(150) NULL,
        [EmergencyBasis] bit NOT NULL,
        [EmergencyReason] nvarchar(max) NULL,
        [RetainUntil] date NOT NULL,
        [LegalHold] bit NOT NULL,
        [RemovedAt] datetime2 NULL,
        [RemovedBy] nvarchar(150) NULL,
        [RemovedReason] nvarchar(300) NULL,
        [DestroyedAt] datetime2 NULL,
        [CreatedBy] nvarchar(150) NULL,
        [UpdatedBy] nvarchar(150) NULL,
        [CreatedAt] datetime2 NOT NULL,
        [UpdatedAt] datetime2 NOT NULL,
        CONSTRAINT [PK_ClinicAttachments] PRIMARY KEY ([Id]),
        CONSTRAINT [CK_ClinicAttachments_Category] CHECK ([Category] BETWEEN 1 AND 6),
        CONSTRAINT [CK_ClinicAttachments_Emergency] CHECK ([EmergencyBasis] = 0 OR [EmergencyReason] IS NOT NULL),
        CONSTRAINT [CK_ClinicAttachments_Removed] CHECK ([RemovedAt] IS NULL OR ([RemovedBy] IS NOT NULL AND [RemovedReason] IS NOT NULL)),
        CONSTRAINT [FK_ClinicAttachments_ClinicFiles_FileId] FOREIGN KEY ([FileId]) REFERENCES [ClinicFiles] ([Id]),
        CONSTRAINT [FK_ClinicAttachments_ClinicVisits_VisitId] FOREIGN KEY ([VisitId]) REFERENCES [ClinicVisits] ([Id]),
        CONSTRAINT [FK_ClinicAttachments_InjuryReports_InjuryReportId] FOREIGN KEY ([InjuryReportId]) REFERENCES [InjuryReports] ([Id]),
        CONSTRAINT [FK_ClinicAttachments_Students_StudentId] FOREIGN KEY ([StudentId]) REFERENCES [Students] ([Id])
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261215234022_HealthClinicPhase2ClinicDay'
)
BEGIN
    CREATE TABLE [ClinicBeds] (
        [Id] int NOT NULL IDENTITY,
        [Label] nvarchar(40) NOT NULL,
        [SortOrder] int NOT NULL,
        [Status] tinyint NOT NULL,
        [Notes] nvarchar(300) NULL,
        [LastCleanedAt] datetime2 NULL,
        [LastCleanedBy] nvarchar(150) NULL,
        [ArchivedAt] datetime2 NULL,
        [CreatedBy] nvarchar(150) NULL,
        [UpdatedBy] nvarchar(150) NULL,
        [CreatedAt] datetime2 NOT NULL,
        [UpdatedAt] datetime2 NOT NULL,
        [RowVersion] rowversion NOT NULL,
        CONSTRAINT [PK_ClinicBeds] PRIMARY KEY ([Id]),
        CONSTRAINT [CK_ClinicBeds_Status] CHECK ([Status] BETWEEN 1 AND 4)
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261215234022_HealthClinicPhase2ClinicDay'
)
BEGIN
    CREATE TABLE [ClinicEmergencyActions] (
        [Id] bigint NOT NULL IDENTITY,
        [RecordKey] uniqueidentifier NOT NULL,
        [VisitId] int NOT NULL,
        [StudentId] int NOT NULL,
        [Kind] tinyint NOT NULL,
        [At] datetime2 NOT NULL,
        [Note] nvarchar(max) NULL,
        [ByStaffId] int NULL,
        [By] nvarchar(150) NULL,
        CONSTRAINT [PK_ClinicEmergencyActions] PRIMARY KEY ([Id]),
        CONSTRAINT [CK_ClinicEmergencyActions_Kind] CHECK ([Kind] BETWEEN 1 AND 7 OR [Kind] = 99),
        CONSTRAINT [FK_ClinicEmergencyActions_ClinicVisits_VisitId] FOREIGN KEY ([VisitId]) REFERENCES [ClinicVisits] ([Id]),
        CONSTRAINT [FK_ClinicEmergencyActions_Students_StudentId] FOREIGN KEY ([StudentId]) REFERENCES [Students] ([Id])
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261215234022_HealthClinicPhase2ClinicDay'
)
BEGIN
    CREATE TABLE [ClinicFacilities] (
        [Id] int NOT NULL IDENTITY,
        [Kind] tinyint NOT NULL,
        [Name] nvarchar(120) NOT NULL,
        [Quantity] int NOT NULL,
        [Condition] tinyint NOT NULL,
        [IsEssential] bit NOT NULL,
        [LastCheckedOn] date NULL,
        [NextCheckDue] date NULL,
        [Notes] nvarchar(500) NULL,
        [ArchivedAt] datetime2 NULL,
        [ArchivedBy] nvarchar(150) NULL,
        [CreatedBy] nvarchar(150) NULL,
        [UpdatedBy] nvarchar(150) NULL,
        [CreatedAt] datetime2 NOT NULL,
        [UpdatedAt] datetime2 NOT NULL,
        [RowVersion] rowversion NOT NULL,
        CONSTRAINT [PK_ClinicFacilities] PRIMARY KEY ([Id]),
        CONSTRAINT [CK_ClinicFacilities_Condition] CHECK ([Condition] BETWEEN 1 AND 3),
        CONSTRAINT [CK_ClinicFacilities_Kind] CHECK ([Kind] BETWEEN 1 AND 16 OR [Kind] = 99),
        CONSTRAINT [CK_ClinicFacilities_Quantity] CHECK ([Quantity] BETWEEN 0 AND 10000)
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261215234022_HealthClinicPhase2ClinicDay'
)
BEGIN
    CREATE TABLE [ClinicFollowUps] (
        [Id] int NOT NULL IDENTITY,
        [RecordKey] uniqueidentifier NOT NULL,
        [StudentId] int NOT NULL,
        [VisitId] int NULL,
        [DueOn] date NOT NULL,
        [What] nvarchar(max) NULL,
        [Source] tinyint NOT NULL,
        [Status] tinyint NOT NULL,
        [DoneAt] datetime2 NULL,
        [DoneBy] nvarchar(150) NULL,
        [Outcome] nvarchar(max) NULL,
        [CreatedBy] nvarchar(150) NULL,
        [UpdatedBy] nvarchar(150) NULL,
        [CreatedAt] datetime2 NOT NULL,
        [UpdatedAt] datetime2 NOT NULL,
        [RowVersion] rowversion NOT NULL,
        CONSTRAINT [PK_ClinicFollowUps] PRIMARY KEY ([Id]),
        CONSTRAINT [CK_ClinicFollowUps_Done] CHECK ([Status] = 1 OR ([DoneAt] IS NOT NULL AND [DoneBy] IS NOT NULL)),
        CONSTRAINT [CK_ClinicFollowUps_Source] CHECK ([Source] BETWEEN 1 AND 4),
        CONSTRAINT [CK_ClinicFollowUps_Status] CHECK ([Status] BETWEEN 1 AND 3),
        CONSTRAINT [FK_ClinicFollowUps_ClinicVisits_VisitId] FOREIGN KEY ([VisitId]) REFERENCES [ClinicVisits] ([Id]),
        CONSTRAINT [FK_ClinicFollowUps_Students_StudentId] FOREIGN KEY ([StudentId]) REFERENCES [Students] ([Id])
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261215234022_HealthClinicPhase2ClinicDay'
)
BEGIN
    CREATE TABLE [ClinicGuardianCollections] (
        [Id] int NOT NULL IDENTITY,
        [VisitId] int NOT NULL,
        [StudentId] int NOT NULL,
        [Reason] nvarchar(300) NOT NULL,
        [GuardianId] int NULL,
        [ContactedAt] datetime2 NULL,
        [ExpectedArrivalAt] datetime2 NULL,
        [ArrivedAt] datetime2 NULL,
        [ArrivedPersonName] nvarchar(150) NULL,
        [CreatedBy] nvarchar(150) NULL,
        [UpdatedBy] nvarchar(150) NULL,
        [CreatedAt] datetime2 NOT NULL,
        [UpdatedAt] datetime2 NOT NULL,
        [RowVersion] rowversion NOT NULL,
        CONSTRAINT [PK_ClinicGuardianCollections] PRIMARY KEY ([Id]),
        CONSTRAINT [CK_ClinicGuardianCollections_Arrival] CHECK ([ArrivedAt] IS NULL OR [ArrivedPersonName] IS NOT NULL),
        CONSTRAINT [FK_ClinicGuardianCollections_ClinicVisits_VisitId] FOREIGN KEY ([VisitId]) REFERENCES [ClinicVisits] ([Id]),
        CONSTRAINT [FK_ClinicGuardianCollections_Guardians_GuardianId] FOREIGN KEY ([GuardianId]) REFERENCES [Guardians] ([Id]),
        CONSTRAINT [FK_ClinicGuardianCollections_Students_StudentId] FOREIGN KEY ([StudentId]) REFERENCES [Students] ([Id])
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261215234022_HealthClinicPhase2ClinicDay'
)
BEGIN
    CREATE TABLE [ClinicHospitalReferrals] (
        [Id] int NOT NULL IDENTITY,
        [RecordKey] uniqueidentifier NOT NULL,
        [VisitId] int NOT NULL,
        [StudentId] int NOT NULL,
        [Reason] nvarchar(max) NULL,
        [Destination] nvarchar(150) NOT NULL,
        [DestinationPhone] nvarchar(30) NULL,
        [ReferredAt] datetime2 NOT NULL,
        [ClinicianStaffId] int NULL,
        [ClinicianName] nvarchar(150) NOT NULL,
        [Transport] tinyint NOT NULL,
        [EscortStaffId] int NULL,
        [EscortName] nvarchar(150) NULL,
        [AmbulanceCalledAt] datetime2 NULL,
        [GuardianContactedAt] datetime2 NULL,
        [GuardianResponse] nvarchar(150) NULL,
        [EmergencyActions] nvarchar(max) NULL,
        [ClinicalSummary] nvarchar(max) NULL,
        [Status] tinyint NOT NULL,
        [DepartedAt] datetime2 NULL,
        [DepartedConfirmedBy] nvarchar(150) NULL,
        [CancelledReason] nvarchar(300) NULL,
        [CreatedBy] nvarchar(150) NULL,
        [UpdatedBy] nvarchar(150) NULL,
        [CreatedAt] datetime2 NOT NULL,
        [UpdatedAt] datetime2 NOT NULL,
        [RowVersion] rowversion NOT NULL,
        CONSTRAINT [PK_ClinicHospitalReferrals] PRIMARY KEY ([Id]),
        CONSTRAINT [CK_ClinicHospitalReferrals_Cancelled] CHECK ([Status] <> 3 OR [CancelledReason] IS NOT NULL),
        CONSTRAINT [CK_ClinicHospitalReferrals_Departed] CHECK (([Status] = 2 AND [DepartedAt] IS NOT NULL AND [DepartedConfirmedBy] IS NOT NULL) OR ([Status] <> 2 AND [DepartedAt] IS NULL)),
        CONSTRAINT [CK_ClinicHospitalReferrals_Status] CHECK ([Status] BETWEEN 1 AND 3),
        CONSTRAINT [CK_ClinicHospitalReferrals_Transport] CHECK ([Transport] IN (1, 2, 3, 99)),
        CONSTRAINT [FK_ClinicHospitalReferrals_ClinicVisits_VisitId] FOREIGN KEY ([VisitId]) REFERENCES [ClinicVisits] ([Id]),
        CONSTRAINT [FK_ClinicHospitalReferrals_Students_StudentId] FOREIGN KEY ([StudentId]) REFERENCES [Students] ([Id])
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261215234022_HealthClinicPhase2ClinicDay'
)
BEGIN
    CREATE TABLE [ClinicMedicationOrders] (
        [Id] int NOT NULL IDENTITY,
        [RecordKey] uniqueidentifier NOT NULL,
        [StudentId] int NOT NULL,
        [VisitId] int NOT NULL,
        [MedicineId] int NOT NULL,
        [DoseAmount] decimal(10,3) NOT NULL,
        [DoseUnit] nvarchar(20) NOT NULL,
        [Route] nvarchar(50) NOT NULL,
        [Frequency] nvarchar(150) NULL,
        [Duration] nvarchar(150) NULL,
        [Instructions] nvarchar(max) NULL,
        [Basis] tinyint NOT NULL,
        [StandingOrderId] int NULL,
        [AuthorizationId] int NULL,
        [PrescriptionFileId] int NULL,
        [PrescriberStaffId] int NULL,
        [PrescriberName] nvarchar(150) NOT NULL,
        [OrderedAt] datetime2 NOT NULL,
        [Status] tinyint NOT NULL,
        [AllergyOverridden] bit NOT NULL,
        [OverrideReason] nvarchar(max) NULL,
        [DuplicateAcknowledged] bit NOT NULL,
        [EndedAt] datetime2 NULL,
        [EndedBy] nvarchar(150) NULL,
        [EndedReason] nvarchar(300) NULL,
        [CreatedBy] nvarchar(150) NULL,
        [UpdatedBy] nvarchar(150) NULL,
        [CreatedAt] datetime2 NOT NULL,
        [UpdatedAt] datetime2 NOT NULL,
        [RowVersion] rowversion NOT NULL,
        CONSTRAINT [PK_ClinicMedicationOrders] PRIMARY KEY ([Id]),
        CONSTRAINT [CK_ClinicMedicationOrders_Basis] CHECK ([Basis] BETWEEN 1 AND 3),
        CONSTRAINT [CK_ClinicMedicationOrders_BasisLink] CHECK (([Basis] = 1 AND [StandingOrderId] IS NULL AND [AuthorizationId] IS NULL AND [PrescriberStaffId] IS NOT NULL) OR ([Basis] = 2 AND [StandingOrderId] IS NOT NULL AND [AuthorizationId] IS NULL) OR ([Basis] = 3 AND [AuthorizationId] IS NOT NULL AND [StandingOrderId] IS NULL)),
        CONSTRAINT [CK_ClinicMedicationOrders_Dose] CHECK ([DoseAmount] > 0),
        CONSTRAINT [CK_ClinicMedicationOrders_Ended] CHECK ([Status] = 1 OR [EndedAt] IS NOT NULL),
        CONSTRAINT [CK_ClinicMedicationOrders_Override] CHECK ([AllergyOverridden] = 0 OR [OverrideReason] IS NOT NULL),
        CONSTRAINT [CK_ClinicMedicationOrders_Status] CHECK ([Status] BETWEEN 1 AND 3),
        CONSTRAINT [FK_ClinicMedicationOrders_ClinicFiles_PrescriptionFileId] FOREIGN KEY ([PrescriptionFileId]) REFERENCES [ClinicFiles] ([Id]),
        CONSTRAINT [FK_ClinicMedicationOrders_ClinicMedicines_MedicineId] FOREIGN KEY ([MedicineId]) REFERENCES [ClinicMedicines] ([Id]),
        CONSTRAINT [FK_ClinicMedicationOrders_ClinicVisits_VisitId] FOREIGN KEY ([VisitId]) REFERENCES [ClinicVisits] ([Id]),
        CONSTRAINT [FK_ClinicMedicationOrders_MedicationAuthorizations_AuthorizationId] FOREIGN KEY ([AuthorizationId]) REFERENCES [MedicationAuthorizations] ([Id]),
        CONSTRAINT [FK_ClinicMedicationOrders_StandingOrders_StandingOrderId] FOREIGN KEY ([StandingOrderId]) REFERENCES [StandingOrders] ([Id]),
        CONSTRAINT [FK_ClinicMedicationOrders_Students_StudentId] FOREIGN KEY ([StudentId]) REFERENCES [Students] ([Id])
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261215234022_HealthClinicPhase2ClinicDay'
)
BEGIN
    CREATE TABLE [ClinicMedicineInteractions] (
        [Id] int NOT NULL IDENTITY,
        [IngredientA] nvarchar(100) NOT NULL,
        [IngredientB] nvarchar(100) NOT NULL,
        [Note] nvarchar(300) NULL,
        [IsActive] bit NOT NULL,
        [CreatedBy] nvarchar(150) NULL,
        [UpdatedBy] nvarchar(150) NULL,
        [CreatedAt] datetime2 NOT NULL,
        [UpdatedAt] datetime2 NOT NULL,
        CONSTRAINT [PK_ClinicMedicineInteractions] PRIMARY KEY ([Id]),
        CONSTRAINT [CK_ClinicMedicineInteractions_Order] CHECK ([IngredientA] < [IngredientB])
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261215234022_HealthClinicPhase2ClinicDay'
)
BEGIN
    CREATE TABLE [ClinicNotificationTemplates] (
        [Id] int NOT NULL IDENTITY,
        [Event] tinyint NOT NULL,
        [Language] varchar(2) NOT NULL,
        [Body] nvarchar(1000) NOT NULL,
        [IsActive] bit NOT NULL,
        [CreatedBy] nvarchar(150) NULL,
        [UpdatedBy] nvarchar(150) NULL,
        [CreatedAt] datetime2 NOT NULL,
        [UpdatedAt] datetime2 NOT NULL,
        CONSTRAINT [PK_ClinicNotificationTemplates] PRIMARY KEY ([Id]),
        CONSTRAINT [CK_ClinicNotificationTemplates_Event] CHECK ([Event] BETWEEN 1 AND 13),
        CONSTRAINT [CK_ClinicNotificationTemplates_Language] CHECK ([Language] IN ('ar', 'en'))
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261215234022_HealthClinicPhase2ClinicDay'
)
BEGIN
    CREATE TABLE [ClinicProfiles] (
        [Id] int NOT NULL,
        [Name] nvarchar(120) NOT NULL,
        [Code] nvarchar(20) NULL,
        [Description] nvarchar(1000) NULL,
        [RoomNote] nvarchar(150) NULL,
        [Phone] nvarchar(30) NULL,
        [WorkingDays] int NOT NULL,
        [OpensAt] time NULL,
        [ClosesAt] time NULL,
        [EmergencyContactName] nvarchar(150) NULL,
        [EmergencyContactPhone] nvarchar(30) NULL,
        [AmbulanceNumber] nvarchar(30) NULL,
        [NearestHospital] nvarchar(150) NULL,
        [NearestHospitalPhone] nvarchar(30) NULL,
        [EmergencyProcedure] nvarchar(4000) NULL,
        [WaitingPlaces] int NULL,
        [StatusOverride] tinyint NULL,
        [StatusNote] nvarchar(150) NULL,
        [ObservationIntervalMinutes] int NOT NULL,
        [WaitingAlertMinutes] int NOT NULL,
        [CreatedBy] nvarchar(150) NULL,
        [UpdatedBy] nvarchar(150) NULL,
        [CreatedAt] datetime2 NOT NULL,
        [UpdatedAt] datetime2 NOT NULL,
        [RowVersion] rowversion NOT NULL,
        CONSTRAINT [PK_ClinicProfiles] PRIMARY KEY ([Id]),
        CONSTRAINT [CK_ClinicProfiles_Days] CHECK ([WorkingDays] BETWEEN 0 AND 127),
        CONSTRAINT [CK_ClinicProfiles_Hours] CHECK ([OpensAt] IS NULL OR [ClosesAt] IS NULL OR [ClosesAt] > [OpensAt]),
        CONSTRAINT [CK_ClinicProfiles_Interval] CHECK ([ObservationIntervalMinutes] BETWEEN 1 AND 240),
        CONSTRAINT [CK_ClinicProfiles_Places] CHECK ([WaitingPlaces] IS NULL OR [WaitingPlaces] BETWEEN 0 AND 500),
        CONSTRAINT [CK_ClinicProfiles_Single] CHECK ([Id] = 1),
        CONSTRAINT [CK_ClinicProfiles_Status] CHECK ([StatusOverride] IS NULL OR [StatusOverride] BETWEEN 1 AND 3),
        CONSTRAINT [CK_ClinicProfiles_WaitAlert] CHECK ([WaitingAlertMinutes] BETWEEN 1 AND 480)
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261215234022_HealthClinicPhase2ClinicDay'
)
BEGIN
    CREATE TABLE [ClinicStaffProfiles] (
        [Id] int NOT NULL IDENTITY,
        [StaffMemberId] int NOT NULL,
        [Role] tinyint NOT NULL,
        [Qualification] nvarchar(150) NULL,
        [Specialty] nvarchar(150) NULL,
        [LicenseNumber] nvarchar(60) NULL,
        [LicenseIssuer] nvarchar(150) NULL,
        [LicenseExpiresOn] date NULL,
        [Verification] tinyint NOT NULL,
        [VerifiedAt] datetime2 NULL,
        [VerifiedBy] nvarchar(150) NULL,
        [VerifiedByStaffId] int NULL,
        [VerificationNote] nvarchar(500) NULL,
        [IsActive] bit NOT NULL,
        [StartedOn] date NULL,
        [EndedOn] date NULL,
        [CreatedBy] nvarchar(150) NULL,
        [UpdatedBy] nvarchar(150) NULL,
        [CreatedAt] datetime2 NOT NULL,
        [UpdatedAt] datetime2 NOT NULL,
        [RowVersion] rowversion NOT NULL,
        CONSTRAINT [PK_ClinicStaffProfiles] PRIMARY KEY ([Id]),
        CONSTRAINT [CK_ClinicStaffProfiles_Role] CHECK ([Role] BETWEEN 1 AND 5),
        CONSTRAINT [CK_ClinicStaffProfiles_Verification] CHECK ([Verification] BETWEEN 1 AND 3),
        CONSTRAINT [CK_ClinicStaffProfiles_Verified] CHECK ([Verification] = 1 OR ([VerifiedAt] IS NOT NULL AND [VerifiedBy] IS NOT NULL)),
        CONSTRAINT [CK_ClinicStaffProfiles_VerifiedHasLicence] CHECK ([Verification] <> 2 OR [LicenseNumber] IS NOT NULL),
        CONSTRAINT [FK_ClinicStaffProfiles_StaffMembers_StaffMemberId] FOREIGN KEY ([StaffMemberId]) REFERENCES [StaffMembers] ([Id])
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261215234022_HealthClinicPhase2ClinicDay'
)
BEGIN
    CREATE TABLE [ClinicStockBatches] (
        [Id] int NOT NULL IDENTITY,
        [MedicineId] int NOT NULL,
        [BatchNumber] nvarchar(50) NOT NULL,
        [ExpiresOn] date NOT NULL,
        [Unit] nvarchar(20) NOT NULL,
        [Supplier] nvarchar(150) NULL,
        [StorageLocation] nvarchar(150) NULL,
        [ReceivedOn] date NOT NULL,
        [ReceivedQuantity] decimal(12,3) NOT NULL,
        [Balance] decimal(12,3) NOT NULL,
        [CreatedBy] nvarchar(150) NULL,
        [UpdatedBy] nvarchar(150) NULL,
        [CreatedAt] datetime2 NOT NULL,
        [UpdatedAt] datetime2 NOT NULL,
        [RowVersion] rowversion NOT NULL,
        CONSTRAINT [PK_ClinicStockBatches] PRIMARY KEY ([Id]),
        CONSTRAINT [CK_ClinicStockBatches_Balance] CHECK ([Balance] >= 0),
        CONSTRAINT [CK_ClinicStockBatches_Received] CHECK ([ReceivedQuantity] > 0),
        CONSTRAINT [FK_ClinicStockBatches_ClinicMedicines_MedicineId] FOREIGN KEY ([MedicineId]) REFERENCES [ClinicMedicines] ([Id])
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261215234022_HealthClinicPhase2ClinicDay'
)
BEGIN
    CREATE TABLE [ClinicVisitStepLogs] (
        [Id] bigint NOT NULL IDENTITY,
        [VisitId] int NOT NULL,
        [StudentId] int NOT NULL,
        [Kind] tinyint NOT NULL,
        [FromValue] int NULL,
        [ToValue] int NULL,
        [Reason] nvarchar(300) NULL,
        [At] datetime2 NOT NULL,
        [ByStaffId] int NULL,
        [By] nvarchar(150) NULL,
        CONSTRAINT [PK_ClinicVisitStepLogs] PRIMARY KEY ([Id]),
        CONSTRAINT [CK_ClinicVisitStepLogs_Kind] CHECK ([Kind] BETWEEN 1 AND 4),
        CONSTRAINT [FK_ClinicVisitStepLogs_ClinicVisits_VisitId] FOREIGN KEY ([VisitId]) REFERENCES [ClinicVisits] ([Id]),
        CONSTRAINT [FK_ClinicVisitStepLogs_Students_StudentId] FOREIGN KEY ([StudentId]) REFERENCES [Students] ([Id])
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261215234022_HealthClinicPhase2ClinicDay'
)
BEGIN
    CREATE TABLE [DoctorConsultations] (
        [Id] int NOT NULL IDENTITY,
        [RecordKey] uniqueidentifier NOT NULL,
        [VisitId] int NOT NULL,
        [StudentId] int NOT NULL,
        [DoctorStaffId] int NULL,
        [DoctorName] nvarchar(150) NULL,
        [Status] tinyint NOT NULL,
        [StartedAt] datetime2 NOT NULL,
        [FinalizedAt] datetime2 NULL,
        [Revision] int NOT NULL,
        [Observations] nvarchar(max) NULL,
        [Findings] nvarchar(max) NULL,
        [PreliminaryAssessment] nvarchar(max) NULL,
        [Diagnosis] nvarchar(max) NULL,
        [Plan] nvarchar(max) NULL,
        [Recommendations] nvarchar(max) NULL,
        [FollowUp] nvarchar(max) NULL,
        [FollowUpOn] date NULL,
        [Referral] tinyint NULL,
        [CanReturnToClass] bit NULL,
        [GuardianCollectionRequired] bit NULL,
        [CreatedBy] nvarchar(150) NULL,
        [UpdatedBy] nvarchar(150) NULL,
        [CreatedAt] datetime2 NOT NULL,
        [UpdatedAt] datetime2 NOT NULL,
        [RowVersion] rowversion NOT NULL,
        CONSTRAINT [PK_DoctorConsultations] PRIMARY KEY ([Id]),
        CONSTRAINT [CK_DoctorConsultations_Final] CHECK (([Status] = 1 AND [FinalizedAt] IS NULL AND [Revision] = 0) OR ([Status] = 2 AND [FinalizedAt] IS NOT NULL AND [Revision] >= 1)),
        CONSTRAINT [CK_DoctorConsultations_Referral] CHECK ([Referral] IS NULL OR [Referral] IN (1, 2, 3, 4, 99)),
        CONSTRAINT [CK_DoctorConsultations_Status] CHECK ([Status] BETWEEN 1 AND 2),
        CONSTRAINT [FK_DoctorConsultations_ClinicVisits_VisitId] FOREIGN KEY ([VisitId]) REFERENCES [ClinicVisits] ([Id]),
        CONSTRAINT [FK_DoctorConsultations_Students_StudentId] FOREIGN KEY ([StudentId]) REFERENCES [Students] ([Id])
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261215234022_HealthClinicPhase2ClinicDay'
)
BEGIN
    CREATE TABLE [GuardianNotifications] (
        [Id] int NOT NULL IDENTITY,
        [RecordKey] uniqueidentifier NOT NULL,
        [StudentId] int NOT NULL,
        [VisitId] int NULL,
        [GuardianId] int NOT NULL,
        [Event] tinyint NOT NULL,
        [Language] varchar(2) NOT NULL,
        [Channel] tinyint NULL,
        [Recipient] nvarchar(150) NULL,
        [Body] nvarchar(max) NOT NULL,
        [RequiresResponse] bit NOT NULL,
        [Status] tinyint NOT NULL,
        [Attempts] int NOT NULL,
        [LastAttemptAt] datetime2 NULL,
        [NextAttemptAt] datetime2 NULL,
        [ProviderMessageId] nvarchar(100) NULL,
        [LastError] nvarchar(300) NULL,
        [DeliveredAt] datetime2 NULL,
        [ManualContactAt] datetime2 NULL,
        [ManualContactBy] nvarchar(150) NULL,
        [ManualChannel] tinyint NULL,
        [ManualOutcome] tinyint NULL,
        [GuardianResponded] bit NULL,
        [ResponseNote] nvarchar(max) NULL,
        [CreatedBy] nvarchar(150) NULL,
        [UpdatedBy] nvarchar(150) NULL,
        [CreatedAt] datetime2 NOT NULL,
        [UpdatedAt] datetime2 NOT NULL,
        [RowVersion] rowversion NOT NULL,
        CONSTRAINT [PK_GuardianNotifications] PRIMARY KEY ([Id]),
        CONSTRAINT [CK_GuardianNotifications_Attempts] CHECK ([Attempts] BETWEEN 0 AND 20),
        CONSTRAINT [CK_GuardianNotifications_Channel] CHECK ([Channel] IS NULL OR [Channel] BETWEEN 1 AND 4),
        CONSTRAINT [CK_GuardianNotifications_Delivered] CHECK (([Status] = 4 AND [DeliveredAt] IS NOT NULL) OR ([Status] <> 4 AND [DeliveredAt] IS NULL)),
        CONSTRAINT [CK_GuardianNotifications_Event] CHECK ([Event] BETWEEN 1 AND 13),
        CONSTRAINT [CK_GuardianNotifications_Language] CHECK ([Language] IN ('ar', 'en')),
        CONSTRAINT [CK_GuardianNotifications_Manual] CHECK ([ManualContactAt] IS NULL OR ([ManualContactBy] IS NOT NULL AND [ManualOutcome] IS NOT NULL)),
        CONSTRAINT [CK_GuardianNotifications_Status] CHECK ([Status] BETWEEN 1 AND 6),
        CONSTRAINT [FK_GuardianNotifications_ClinicVisits_VisitId] FOREIGN KEY ([VisitId]) REFERENCES [ClinicVisits] ([Id]),
        CONSTRAINT [FK_GuardianNotifications_Guardians_GuardianId] FOREIGN KEY ([GuardianId]) REFERENCES [Guardians] ([Id]),
        CONSTRAINT [FK_GuardianNotifications_Students_StudentId] FOREIGN KEY ([StudentId]) REFERENCES [Students] ([Id])
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261215234022_HealthClinicPhase2ClinicDay'
)
BEGIN
    CREATE TABLE [NurseAssessments] (
        [Id] int NOT NULL IDENTITY,
        [RecordKey] uniqueidentifier NOT NULL,
        [VisitId] int NOT NULL,
        [StudentId] int NOT NULL,
        [AssessedAt] datetime2 NOT NULL,
        [MainComplaint] nvarchar(max) NULL,
        [Symptoms] nvarchar(max) NULL,
        [Onset] nvarchar(max) NULL,
        [Avpu] tinyint NULL,
        [VisibleInjury] bit NOT NULL,
        [InjuryDescription] nvarchar(max) NULL,
        [Observations] nvarchar(max) NULL,
        [Urgency] tinyint NOT NULL,
        [Decision] tinyint NOT NULL,
        [VitalSignId] int NULL,
        [OutOfRangeConfirmed] bit NOT NULL,
        [ByStaffId] int NULL,
        [By] nvarchar(150) NULL,
        CONSTRAINT [PK_NurseAssessments] PRIMARY KEY ([Id]),
        CONSTRAINT [CK_NurseAssessments_Avpu] CHECK ([Avpu] IS NULL OR [Avpu] BETWEEN 1 AND 4),
        CONSTRAINT [CK_NurseAssessments_Decision] CHECK ([Decision] BETWEEN 1 AND 6),
        CONSTRAINT [CK_NurseAssessments_Urgency] CHECK ([Urgency] BETWEEN 1 AND 4),
        CONSTRAINT [FK_NurseAssessments_ClinicVisits_VisitId] FOREIGN KEY ([VisitId]) REFERENCES [ClinicVisits] ([Id]),
        CONSTRAINT [FK_NurseAssessments_ClinicVitalSigns_VitalSignId] FOREIGN KEY ([VitalSignId]) REFERENCES [ClinicVitalSigns] ([Id]),
        CONSTRAINT [FK_NurseAssessments_Students_StudentId] FOREIGN KEY ([StudentId]) REFERENCES [Students] ([Id])
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261215234022_HealthClinicPhase2ClinicDay'
)
BEGIN
    CREATE TABLE [ClinicObservationSessions] (
        [Id] int NOT NULL IDENTITY,
        [RecordKey] uniqueidentifier NOT NULL,
        [VisitId] int NOT NULL,
        [StudentId] int NOT NULL,
        [BedId] int NOT NULL,
        [StartedAt] datetime2 NOT NULL,
        [EndedAt] datetime2 NULL,
        [ResponsibleStaffId] int NULL,
        [ResponsibleName] nvarchar(150) NOT NULL,
        [IntervalMinutes] int NOT NULL,
        [Decision] tinyint NULL,
        [EndNote] nvarchar(max) NULL,
        [CreatedBy] nvarchar(150) NULL,
        [UpdatedBy] nvarchar(150) NULL,
        [CreatedAt] datetime2 NOT NULL,
        [UpdatedAt] datetime2 NOT NULL,
        [RowVersion] rowversion NOT NULL,
        CONSTRAINT [PK_ClinicObservationSessions] PRIMARY KEY ([Id]),
        CONSTRAINT [CK_ClinicObservationSessions_Decision] CHECK ([Decision] IS NULL OR [Decision] BETWEEN 1 AND 5),
        CONSTRAINT [CK_ClinicObservationSessions_Ended] CHECK (([EndedAt] IS NULL AND [Decision] IS NULL) OR ([EndedAt] IS NOT NULL AND [Decision] IS NOT NULL AND [EndedAt] >= [StartedAt])),
        CONSTRAINT [CK_ClinicObservationSessions_Interval] CHECK ([IntervalMinutes] BETWEEN 1 AND 240),
        CONSTRAINT [FK_ClinicObservationSessions_ClinicBeds_BedId] FOREIGN KEY ([BedId]) REFERENCES [ClinicBeds] ([Id]),
        CONSTRAINT [FK_ClinicObservationSessions_ClinicVisits_VisitId] FOREIGN KEY ([VisitId]) REFERENCES [ClinicVisits] ([Id]),
        CONSTRAINT [FK_ClinicObservationSessions_Students_StudentId] FOREIGN KEY ([StudentId]) REFERENCES [Students] ([Id])
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261215234022_HealthClinicPhase2ClinicDay'
)
BEGIN
    CREATE TABLE [ClinicAdverseReactions] (
        [Id] int NOT NULL IDENTITY,
        [RecordKey] uniqueidentifier NOT NULL,
        [StudentId] int NOT NULL,
        [VisitId] int NULL,
        [AdministrationId] bigint NULL,
        [OrderId] int NULL,
        [ObservedAt] datetime2 NOT NULL,
        [Severity] tinyint NOT NULL,
        [Description] nvarchar(max) NULL,
        [ActionTaken] nvarchar(max) NULL,
        [DoctorInformedAt] datetime2 NULL,
        [DoctorInformedBy] nvarchar(150) NULL,
        [FollowUpId] int NULL,
        [ByStaffId] int NULL,
        [By] nvarchar(150) NULL,
        [CreatedBy] nvarchar(150) NULL,
        [UpdatedBy] nvarchar(150) NULL,
        [CreatedAt] datetime2 NOT NULL,
        [UpdatedAt] datetime2 NOT NULL,
        CONSTRAINT [PK_ClinicAdverseReactions] PRIMARY KEY ([Id]),
        CONSTRAINT [CK_ClinicAdverseReactions_Severity] CHECK ([Severity] BETWEEN 1 AND 3),
        CONSTRAINT [FK_ClinicAdverseReactions_ClinicFollowUps_FollowUpId] FOREIGN KEY ([FollowUpId]) REFERENCES [ClinicFollowUps] ([Id]),
        CONSTRAINT [FK_ClinicAdverseReactions_ClinicMedicationOrders_OrderId] FOREIGN KEY ([OrderId]) REFERENCES [ClinicMedicationOrders] ([Id]),
        CONSTRAINT [FK_ClinicAdverseReactions_ClinicVisits_VisitId] FOREIGN KEY ([VisitId]) REFERENCES [ClinicVisits] ([Id]),
        CONSTRAINT [FK_ClinicAdverseReactions_MedicationAdministrations_AdministrationId] FOREIGN KEY ([AdministrationId]) REFERENCES [MedicationAdministrations] ([Id]),
        CONSTRAINT [FK_ClinicAdverseReactions_Students_StudentId] FOREIGN KEY ([StudentId]) REFERENCES [Students] ([Id])
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261215234022_HealthClinicPhase2ClinicDay'
)
BEGIN
    CREATE TABLE [ClinicDutyShifts] (
        [Id] int NOT NULL IDENTITY,
        [StaffProfileId] int NOT NULL,
        [Date] date NOT NULL,
        [StartsAt] time NOT NULL,
        [EndsAt] time NOT NULL,
        [Status] tinyint NOT NULL,
        [Unplanned] bit NOT NULL,
        [AbsenceReason] nvarchar(300) NULL,
        [ReplacesShiftId] int NULL,
        [CheckedInAt] datetime2 NULL,
        [CheckedInBy] nvarchar(150) NULL,
        [CheckedOutAt] datetime2 NULL,
        [CheckedOutBy] nvarchar(150) NULL,
        [Note] nvarchar(300) NULL,
        [CreatedBy] nvarchar(150) NULL,
        [UpdatedBy] nvarchar(150) NULL,
        [CreatedAt] datetime2 NOT NULL,
        [UpdatedAt] datetime2 NOT NULL,
        [RowVersion] rowversion NOT NULL,
        CONSTRAINT [PK_ClinicDutyShifts] PRIMARY KEY ([Id]),
        CONSTRAINT [CK_ClinicDutyShifts_Absent] CHECK ([Status] <> 2 OR ([AbsenceReason] IS NOT NULL AND [CheckedInAt] IS NULL)),
        CONSTRAINT [CK_ClinicDutyShifts_NotSelf] CHECK ([ReplacesShiftId] IS NULL OR [ReplacesShiftId] <> [Id]),
        CONSTRAINT [CK_ClinicDutyShifts_Out] CHECK ([CheckedOutAt] IS NULL OR ([CheckedInAt] IS NOT NULL AND [CheckedOutAt] >= [CheckedInAt])),
        CONSTRAINT [CK_ClinicDutyShifts_Status] CHECK ([Status] BETWEEN 1 AND 3),
        CONSTRAINT [CK_ClinicDutyShifts_Times] CHECK ([EndsAt] > [StartsAt]),
        CONSTRAINT [FK_ClinicDutyShifts_ClinicDutyShifts_ReplacesShiftId] FOREIGN KEY ([ReplacesShiftId]) REFERENCES [ClinicDutyShifts] ([Id]),
        CONSTRAINT [FK_ClinicDutyShifts_ClinicStaffProfiles_StaffProfileId] FOREIGN KEY ([StaffProfileId]) REFERENCES [ClinicStaffProfiles] ([Id])
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261215234022_HealthClinicPhase2ClinicDay'
)
BEGIN
    CREATE TABLE [ClinicStockTransactions] (
        [Id] bigint NOT NULL IDENTITY,
        [BatchId] int NOT NULL,
        [MedicineId] int NOT NULL,
        [Kind] tinyint NOT NULL,
        [Quantity] decimal(12,3) NOT NULL,
        [BalanceAfter] decimal(12,3) NOT NULL,
        [Reason] nvarchar(300) NULL,
        [AdministrationId] bigint NULL,
        [ReversesId] bigint NULL,
        [At] datetime2 NOT NULL,
        [ByStaffId] int NULL,
        [By] nvarchar(150) NULL,
        CONSTRAINT [PK_ClinicStockTransactions] PRIMARY KEY ([Id]),
        CONSTRAINT [CK_ClinicStockTransactions_BalanceAfter] CHECK ([BalanceAfter] >= 0),
        CONSTRAINT [CK_ClinicStockTransactions_Kind] CHECK ([Kind] BETWEEN 1 AND 7),
        CONSTRAINT [CK_ClinicStockTransactions_NonZero] CHECK ([Quantity] <> 0),
        CONSTRAINT [CK_ClinicStockTransactions_Reason] CHECK ([Kind] IN (1, 2) OR [Reason] IS NOT NULL),
        CONSTRAINT [CK_ClinicStockTransactions_Reversal] CHECK (([Kind] = 6 AND [ReversesId] IS NOT NULL) OR ([Kind] <> 6 AND [ReversesId] IS NULL)),
        CONSTRAINT [CK_ClinicStockTransactions_Sign] CHECK (([Kind] = 1 AND [Quantity] > 0) OR ([Kind] IN (2, 4, 5) AND [Quantity] < 0) OR [Kind] IN (3, 6, 7)),
        CONSTRAINT [FK_ClinicStockTransactions_ClinicMedicines_MedicineId] FOREIGN KEY ([MedicineId]) REFERENCES [ClinicMedicines] ([Id]),
        CONSTRAINT [FK_ClinicStockTransactions_ClinicStockBatches_BatchId] FOREIGN KEY ([BatchId]) REFERENCES [ClinicStockBatches] ([Id]),
        CONSTRAINT [FK_ClinicStockTransactions_ClinicStockTransactions_ReversesId] FOREIGN KEY ([ReversesId]) REFERENCES [ClinicStockTransactions] ([Id]),
        CONSTRAINT [FK_ClinicStockTransactions_MedicationAdministrations_AdministrationId] FOREIGN KEY ([AdministrationId]) REFERENCES [MedicationAdministrations] ([Id])
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261215234022_HealthClinicPhase2ClinicDay'
)
BEGIN
    CREATE TABLE [ConsultationRevisions] (
        [Id] bigint NOT NULL IDENTITY,
        [RecordKey] uniqueidentifier NOT NULL,
        [ConsultationId] int NOT NULL,
        [Revision] int NOT NULL,
        [Snapshot] nvarchar(max) NOT NULL,
        [ChangedFields] nvarchar(300) NULL,
        [Reason] nvarchar(max) NULL,
        [At] datetime2 NOT NULL,
        [ByStaffId] int NULL,
        [By] nvarchar(150) NULL,
        CONSTRAINT [PK_ConsultationRevisions] PRIMARY KEY ([Id]),
        CONSTRAINT [CK_ConsultationRevisions_Reason] CHECK ([Revision] = 1 OR [Reason] IS NOT NULL),
        CONSTRAINT [FK_ConsultationRevisions_DoctorConsultations_ConsultationId] FOREIGN KEY ([ConsultationId]) REFERENCES [DoctorConsultations] ([Id])
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261215234022_HealthClinicPhase2ClinicDay'
)
BEGIN
    CREATE TABLE [NotificationDeliveryAttempts] (
        [Id] bigint NOT NULL IDENTITY,
        [NotificationId] int NOT NULL,
        [Attempt] int NOT NULL,
        [Channel] tinyint NULL,
        [Result] tinyint NOT NULL,
        [Detail] nvarchar(300) NULL,
        [ProviderMessageId] nvarchar(100) NULL,
        [At] datetime2 NOT NULL,
        CONSTRAINT [PK_NotificationDeliveryAttempts] PRIMARY KEY ([Id]),
        CONSTRAINT [CK_NotificationDeliveryAttempts_Result] CHECK ([Result] BETWEEN 1 AND 4),
        CONSTRAINT [FK_NotificationDeliveryAttempts_GuardianNotifications_NotificationId] FOREIGN KEY ([NotificationId]) REFERENCES [GuardianNotifications] ([Id])
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261215234022_HealthClinicPhase2ClinicDay'
)
BEGIN
    CREATE TABLE [ClinicObservationReadings] (
        [Id] bigint NOT NULL IDENTITY,
        [RecordKey] uniqueidentifier NOT NULL,
        [SessionId] int NOT NULL,
        [VisitId] int NOT NULL,
        [StudentId] int NOT NULL,
        [At] datetime2 NOT NULL,
        [VitalSignId] int NULL,
        [Trend] tinyint NOT NULL,
        [Note] nvarchar(max) NULL,
        [ByStaffId] int NULL,
        [By] nvarchar(150) NULL,
        CONSTRAINT [PK_ClinicObservationReadings] PRIMARY KEY ([Id]),
        CONSTRAINT [CK_ClinicObservationReadings_Trend] CHECK ([Trend] BETWEEN 1 AND 3),
        CONSTRAINT [FK_ClinicObservationReadings_ClinicObservationSessions_SessionId] FOREIGN KEY ([SessionId]) REFERENCES [ClinicObservationSessions] ([Id]),
        CONSTRAINT [FK_ClinicObservationReadings_ClinicVisits_VisitId] FOREIGN KEY ([VisitId]) REFERENCES [ClinicVisits] ([Id]),
        CONSTRAINT [FK_ClinicObservationReadings_ClinicVitalSigns_VitalSignId] FOREIGN KEY ([VitalSignId]) REFERENCES [ClinicVitalSigns] ([Id])
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261215234022_HealthClinicPhase2ClinicDay'
)
BEGIN
    EXEC(N'UPDATE [ClinicVisits] SET [Urgency] = 1 WHERE [Urgency] = 0;
    UPDATE [ClinicVisits] SET [Stage] = CASE [Status] WHEN 3 THEN 6 WHEN 4 THEN 7 WHEN 5 THEN 10 WHEN 9 THEN 10 ELSE 1 END WHERE [Stage] = 0;
    UPDATE [ClinicVisits] SET [DischargedAt] = [LeftAt] WHERE [Status] = 5 AND [DischargedAt] IS NULL AND [LeftAt] IS NOT NULL;')
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261215234022_HealthClinicPhase2ClinicDay'
)
BEGIN
    EXEC(N'CREATE INDEX [IX_MedicationAdministrations_ClinicOrderId_GivenAt] ON [MedicationAdministrations] ([ClinicOrderId], [GivenAt]) WHERE [ClinicOrderId] IS NOT NULL');
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261215234022_HealthClinicPhase2ClinicDay'
)
BEGIN
    EXEC(N'ALTER TABLE [MedicationAdministrations] ADD CONSTRAINT [CK_MedicationAdministrations_OneBasis] CHECK (([AuthorizationId] IS NOT NULL AND [StandingOrderId] IS NULL) OR ([AuthorizationId] IS NULL AND [StandingOrderId] IS NOT NULL) OR ([AuthorizationId] IS NULL AND [StandingOrderId] IS NULL AND [ClinicOrderId] IS NOT NULL))');
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261215234022_HealthClinicPhase2ClinicDay'
)
BEGIN
    EXEC(N'ALTER TABLE [ClinicVitalSigns] ADD CONSTRAINT [CK_ClinicVitalSigns_AnyValue] CHECK (COALESCE([TemperatureC], [Systolic], [Diastolic], [Pulse], [RespiratoryRate], [SpO2], [GlucoseMgDl], [PainScore], [WeightKg]) IS NOT NULL)');
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261215234022_HealthClinicPhase2ClinicDay'
)
BEGIN
    EXEC(N'ALTER TABLE [ClinicVitalSigns] ADD CONSTRAINT [CK_ClinicVitalSigns_Weight] CHECK ([WeightKg] IS NULL OR [WeightKg] BETWEEN 2.0 AND 250.0)');
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261215234022_HealthClinicPhase2ClinicDay'
)
BEGIN
    EXEC(N'CREATE INDEX [IX_ClinicVisits_Queue] ON [ClinicVisits] ([Stage], [Urgency]) WHERE [Status] IN (1, 2, 3, 4)');
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261215234022_HealthClinicPhase2ClinicDay'
)
BEGIN
    CREATE INDEX [IX_ClinicVisits_ReturnClassId] ON [ClinicVisits] ([ReturnClassId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261215234022_HealthClinicPhase2ClinicDay'
)
BEGIN
    EXEC(N'ALTER TABLE [ClinicVisits] ADD CONSTRAINT [CK_ClinicVisits_EmergencyBasis] CHECK ([EmergencyBasisAt] IS NULL OR ([EmergencyBasisBy] IS NOT NULL AND [EmergencyBasisReason] IS NOT NULL))');
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261215234022_HealthClinicPhase2ClinicDay'
)
BEGIN
    EXEC(N'ALTER TABLE [ClinicVisits] ADD CONSTRAINT [CK_ClinicVisits_EmergencyClosed] CHECK ([EmergencyClosedAt] IS NULL OR [EmergencyDeclaredAt] IS NOT NULL)');
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261215234022_HealthClinicPhase2ClinicDay'
)
BEGIN
    EXEC(N'ALTER TABLE [ClinicVisits] ADD CONSTRAINT [CK_ClinicVisits_OperationalOnly] CHECK ([RecordedWithoutConsent] = 0 OR ([ComplaintCategory] IS NULL AND [ComplaintText] IS NULL AND [Assessment] IS NULL AND [Treatment] IS NULL AND [ConfidentialNote] IS NULL AND [ReferralNote] IS NULL AND [HeadInjury] = 0 AND [Reasons] IS NULL AND [ReceptionNote] IS NULL AND [DischargeInstructions] IS NULL AND [EmergencyReview] IS NULL))');
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261215234022_HealthClinicPhase2ClinicDay'
)
BEGIN
    EXEC(N'ALTER TABLE [ClinicVisits] ADD CONSTRAINT [CK_ClinicVisits_SentBy] CHECK ([SentBy] IS NULL OR [SentBy] IN (1, 2, 3, 99))');
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261215234022_HealthClinicPhase2ClinicDay'
)
BEGIN
    EXEC(N'ALTER TABLE [ClinicVisits] ADD CONSTRAINT [CK_ClinicVisits_Stage] CHECK ([Stage] BETWEEN 1 AND 10)');
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261215234022_HealthClinicPhase2ClinicDay'
)
BEGIN
    EXEC(N'ALTER TABLE [ClinicVisits] ADD CONSTRAINT [CK_ClinicVisits_Urgency] CHECK ([Urgency] BETWEEN 1 AND 4)');
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261215234022_HealthClinicPhase2ClinicDay'
)
BEGIN
    EXEC(N'ALTER TABLE [ClinicVisitEvents] ADD CONSTRAINT [CK_ClinicVisitEvents_Kind] CHECK ([Kind] BETWEEN 1 AND 29)');
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261215234022_HealthClinicPhase2ClinicDay'
)
BEGIN
    CREATE INDEX [IX_ClinicMedicines_ActiveIngredient] ON [ClinicMedicines] ([ActiveIngredient]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261215234022_HealthClinicPhase2ClinicDay'
)
BEGIN
    EXEC(N'ALTER TABLE [ClinicMedicines] ADD CONSTRAINT [CK_ClinicMedicines_Category] CHECK ([Category] IS NULL OR [Category] BETWEEN 1 AND 9 OR [Category] = 99)');
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261215234022_HealthClinicPhase2ClinicDay'
)
BEGIN
    EXEC(N'ALTER TABLE [ClinicMedicines] ADD CONSTRAINT [CK_ClinicMedicines_Interval] CHECK ([MinIntervalMinutes] IS NULL OR [MinIntervalMinutes] BETWEEN 1 AND 10080)');
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261215234022_HealthClinicPhase2ClinicDay'
)
BEGIN
    EXEC(N'ALTER TABLE [ClinicMedicines] ADD CONSTRAINT [CK_ClinicMedicines_Limits] CHECK (([MaxSingleDose] IS NULL OR [MaxSingleDose] > 0) AND ([MaxDailyDose] IS NULL OR [MaxDailyDose] > 0))');
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261215234022_HealthClinicPhase2ClinicDay'
)
BEGIN
    EXEC(N'ALTER TABLE [ClinicMedicines] ADD CONSTRAINT [CK_ClinicMedicines_LimitUnit] CHECK (([MaxSingleDose] IS NULL AND [MaxDailyDose] IS NULL) OR [DoseUnit] IS NOT NULL)');
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261215234022_HealthClinicPhase2ClinicDay'
)
BEGIN
    EXEC(N'ALTER TABLE [ClinicMedicines] ADD CONSTRAINT [CK_ClinicMedicines_MinStock] CHECK ([MinimumStock] IS NULL OR [MinimumStock] >= 0)');
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261215234022_HealthClinicPhase2ClinicDay'
)
BEGIN
    CREATE INDEX [IX_ClinicAdverseReactions_AdministrationId] ON [ClinicAdverseReactions] ([AdministrationId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261215234022_HealthClinicPhase2ClinicDay'
)
BEGIN
    CREATE INDEX [IX_ClinicAdverseReactions_FollowUpId] ON [ClinicAdverseReactions] ([FollowUpId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261215234022_HealthClinicPhase2ClinicDay'
)
BEGIN
    CREATE INDEX [IX_ClinicAdverseReactions_OrderId] ON [ClinicAdverseReactions] ([OrderId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261215234022_HealthClinicPhase2ClinicDay'
)
BEGIN
    CREATE UNIQUE INDEX [IX_ClinicAdverseReactions_RecordKey] ON [ClinicAdverseReactions] ([RecordKey]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261215234022_HealthClinicPhase2ClinicDay'
)
BEGIN
    CREATE INDEX [IX_ClinicAdverseReactions_StudentId_ObservedAt] ON [ClinicAdverseReactions] ([StudentId], [ObservedAt]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261215234022_HealthClinicPhase2ClinicDay'
)
BEGIN
    CREATE INDEX [IX_ClinicAdverseReactions_VisitId] ON [ClinicAdverseReactions] ([VisitId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261215234022_HealthClinicPhase2ClinicDay'
)
BEGIN
    CREATE UNIQUE INDEX [IX_ClinicAttachments_FileId] ON [ClinicAttachments] ([FileId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261215234022_HealthClinicPhase2ClinicDay'
)
BEGIN
    CREATE INDEX [IX_ClinicAttachments_InjuryReportId] ON [ClinicAttachments] ([InjuryReportId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261215234022_HealthClinicPhase2ClinicDay'
)
BEGIN
    CREATE UNIQUE INDEX [IX_ClinicAttachments_RecordKey] ON [ClinicAttachments] ([RecordKey]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261215234022_HealthClinicPhase2ClinicDay'
)
BEGIN
    CREATE INDEX [IX_ClinicAttachments_RetainUntil] ON [ClinicAttachments] ([RetainUntil]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261215234022_HealthClinicPhase2ClinicDay'
)
BEGIN
    CREATE INDEX [IX_ClinicAttachments_StudentId] ON [ClinicAttachments] ([StudentId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261215234022_HealthClinicPhase2ClinicDay'
)
BEGIN
    CREATE INDEX [IX_ClinicAttachments_VisitId_CapturedAt] ON [ClinicAttachments] ([VisitId], [CapturedAt]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261215234022_HealthClinicPhase2ClinicDay'
)
BEGIN
    EXEC(N'CREATE UNIQUE INDEX [IX_ClinicBeds_LiveLabel] ON [ClinicBeds] ([Label]) WHERE [ArchivedAt] IS NULL');
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261215234022_HealthClinicPhase2ClinicDay'
)
BEGIN
    CREATE INDEX [IX_ClinicDutyShifts_Date_StaffProfileId] ON [ClinicDutyShifts] ([Date], [StaffProfileId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261215234022_HealthClinicPhase2ClinicDay'
)
BEGIN
    EXEC(N'CREATE UNIQUE INDEX [IX_ClinicDutyShifts_OneOpenCheckIn] ON [ClinicDutyShifts] ([StaffProfileId]) WHERE [CheckedInAt] IS NOT NULL AND [CheckedOutAt] IS NULL');
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261215234022_HealthClinicPhase2ClinicDay'
)
BEGIN
    EXEC(N'CREATE UNIQUE INDEX [IX_ClinicDutyShifts_OneReplacement] ON [ClinicDutyShifts] ([ReplacesShiftId]) WHERE [ReplacesShiftId] IS NOT NULL AND [Status] <> 3');
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261215234022_HealthClinicPhase2ClinicDay'
)
BEGIN
    CREATE UNIQUE INDEX [IX_ClinicEmergencyActions_RecordKey] ON [ClinicEmergencyActions] ([RecordKey]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261215234022_HealthClinicPhase2ClinicDay'
)
BEGIN
    CREATE INDEX [IX_ClinicEmergencyActions_StudentId] ON [ClinicEmergencyActions] ([StudentId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261215234022_HealthClinicPhase2ClinicDay'
)
BEGIN
    CREATE INDEX [IX_ClinicEmergencyActions_VisitId_At] ON [ClinicEmergencyActions] ([VisitId], [At]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261215234022_HealthClinicPhase2ClinicDay'
)
BEGIN
    EXEC(N'CREATE UNIQUE INDEX [IX_ClinicFacilities_LiveName] ON [ClinicFacilities] ([Name]) WHERE [ArchivedAt] IS NULL');
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261215234022_HealthClinicPhase2ClinicDay'
)
BEGIN
    CREATE UNIQUE INDEX [IX_ClinicFollowUps_RecordKey] ON [ClinicFollowUps] ([RecordKey]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261215234022_HealthClinicPhase2ClinicDay'
)
BEGIN
    CREATE INDEX [IX_ClinicFollowUps_Status_DueOn] ON [ClinicFollowUps] ([Status], [DueOn]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261215234022_HealthClinicPhase2ClinicDay'
)
BEGIN
    CREATE INDEX [IX_ClinicFollowUps_StudentId_DueOn] ON [ClinicFollowUps] ([StudentId], [DueOn]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261215234022_HealthClinicPhase2ClinicDay'
)
BEGIN
    CREATE INDEX [IX_ClinicFollowUps_VisitId] ON [ClinicFollowUps] ([VisitId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261215234022_HealthClinicPhase2ClinicDay'
)
BEGIN
    CREATE INDEX [IX_ClinicGuardianCollections_GuardianId] ON [ClinicGuardianCollections] ([GuardianId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261215234022_HealthClinicPhase2ClinicDay'
)
BEGIN
    CREATE INDEX [IX_ClinicGuardianCollections_StudentId] ON [ClinicGuardianCollections] ([StudentId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261215234022_HealthClinicPhase2ClinicDay'
)
BEGIN
    CREATE UNIQUE INDEX [IX_ClinicGuardianCollections_VisitId] ON [ClinicGuardianCollections] ([VisitId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261215234022_HealthClinicPhase2ClinicDay'
)
BEGIN
    EXEC(N'CREATE UNIQUE INDEX [IX_ClinicHospitalReferrals_OneLivePerVisit] ON [ClinicHospitalReferrals] ([VisitId]) WHERE [Status] <> 3');
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261215234022_HealthClinicPhase2ClinicDay'
)
BEGIN
    CREATE UNIQUE INDEX [IX_ClinicHospitalReferrals_RecordKey] ON [ClinicHospitalReferrals] ([RecordKey]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261215234022_HealthClinicPhase2ClinicDay'
)
BEGIN
    CREATE INDEX [IX_ClinicHospitalReferrals_ReferredAt] ON [ClinicHospitalReferrals] ([ReferredAt]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261215234022_HealthClinicPhase2ClinicDay'
)
BEGIN
    CREATE INDEX [IX_ClinicHospitalReferrals_StudentId] ON [ClinicHospitalReferrals] ([StudentId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261215234022_HealthClinicPhase2ClinicDay'
)
BEGIN
    CREATE INDEX [IX_ClinicMedicationOrders_AuthorizationId] ON [ClinicMedicationOrders] ([AuthorizationId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261215234022_HealthClinicPhase2ClinicDay'
)
BEGIN
    CREATE INDEX [IX_ClinicMedicationOrders_MedicineId] ON [ClinicMedicationOrders] ([MedicineId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261215234022_HealthClinicPhase2ClinicDay'
)
BEGIN
    CREATE INDEX [IX_ClinicMedicationOrders_PrescriptionFileId] ON [ClinicMedicationOrders] ([PrescriptionFileId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261215234022_HealthClinicPhase2ClinicDay'
)
BEGIN
    CREATE UNIQUE INDEX [IX_ClinicMedicationOrders_RecordKey] ON [ClinicMedicationOrders] ([RecordKey]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261215234022_HealthClinicPhase2ClinicDay'
)
BEGIN
    CREATE INDEX [IX_ClinicMedicationOrders_StandingOrderId] ON [ClinicMedicationOrders] ([StandingOrderId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261215234022_HealthClinicPhase2ClinicDay'
)
BEGIN
    CREATE INDEX [IX_ClinicMedicationOrders_StudentId_OrderedAt] ON [ClinicMedicationOrders] ([StudentId], [OrderedAt]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261215234022_HealthClinicPhase2ClinicDay'
)
BEGIN
    CREATE INDEX [IX_ClinicMedicationOrders_VisitId_Status] ON [ClinicMedicationOrders] ([VisitId], [Status]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261215234022_HealthClinicPhase2ClinicDay'
)
BEGIN
    CREATE UNIQUE INDEX [IX_ClinicMedicineInteractions_IngredientA_IngredientB] ON [ClinicMedicineInteractions] ([IngredientA], [IngredientB]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261215234022_HealthClinicPhase2ClinicDay'
)
BEGIN
    CREATE UNIQUE INDEX [IX_ClinicNotificationTemplates_Event_Language] ON [ClinicNotificationTemplates] ([Event], [Language]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261215234022_HealthClinicPhase2ClinicDay'
)
BEGIN
    CREATE UNIQUE INDEX [IX_ClinicObservationReadings_RecordKey] ON [ClinicObservationReadings] ([RecordKey]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261215234022_HealthClinicPhase2ClinicDay'
)
BEGIN
    CREATE INDEX [IX_ClinicObservationReadings_SessionId_At] ON [ClinicObservationReadings] ([SessionId], [At]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261215234022_HealthClinicPhase2ClinicDay'
)
BEGIN
    CREATE INDEX [IX_ClinicObservationReadings_VisitId] ON [ClinicObservationReadings] ([VisitId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261215234022_HealthClinicPhase2ClinicDay'
)
BEGIN
    CREATE INDEX [IX_ClinicObservationReadings_VitalSignId] ON [ClinicObservationReadings] ([VitalSignId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261215234022_HealthClinicPhase2ClinicDay'
)
BEGIN
    EXEC(N'CREATE UNIQUE INDEX [IX_ClinicObservationSessions_OneOpenPerBed] ON [ClinicObservationSessions] ([BedId]) WHERE [EndedAt] IS NULL');
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261215234022_HealthClinicPhase2ClinicDay'
)
BEGIN
    EXEC(N'CREATE UNIQUE INDEX [IX_ClinicObservationSessions_OneOpenPerVisit] ON [ClinicObservationSessions] ([VisitId]) WHERE [EndedAt] IS NULL');
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261215234022_HealthClinicPhase2ClinicDay'
)
BEGIN
    CREATE UNIQUE INDEX [IX_ClinicObservationSessions_RecordKey] ON [ClinicObservationSessions] ([RecordKey]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261215234022_HealthClinicPhase2ClinicDay'
)
BEGIN
    CREATE INDEX [IX_ClinicObservationSessions_StartedAt] ON [ClinicObservationSessions] ([StartedAt]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261215234022_HealthClinicPhase2ClinicDay'
)
BEGIN
    CREATE INDEX [IX_ClinicObservationSessions_StudentId] ON [ClinicObservationSessions] ([StudentId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261215234022_HealthClinicPhase2ClinicDay'
)
BEGIN
    CREATE UNIQUE INDEX [IX_ClinicStaffProfiles_StaffMemberId] ON [ClinicStaffProfiles] ([StaffMemberId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261215234022_HealthClinicPhase2ClinicDay'
)
BEGIN
    CREATE UNIQUE INDEX [IX_ClinicStockBatches_MedicineId_BatchNumber] ON [ClinicStockBatches] ([MedicineId], [BatchNumber]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261215234022_HealthClinicPhase2ClinicDay'
)
BEGIN
    CREATE INDEX [IX_ClinicStockBatches_MedicineId_ExpiresOn] ON [ClinicStockBatches] ([MedicineId], [ExpiresOn]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261215234022_HealthClinicPhase2ClinicDay'
)
BEGIN
    CREATE INDEX [IX_ClinicStockTransactions_BatchId_At] ON [ClinicStockTransactions] ([BatchId], [At]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261215234022_HealthClinicPhase2ClinicDay'
)
BEGIN
    CREATE INDEX [IX_ClinicStockTransactions_MedicineId_At] ON [ClinicStockTransactions] ([MedicineId], [At]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261215234022_HealthClinicPhase2ClinicDay'
)
BEGIN
    EXEC(N'CREATE UNIQUE INDEX [IX_ClinicStockTransactions_OneIssuePerDose] ON [ClinicStockTransactions] ([AdministrationId]) WHERE [AdministrationId] IS NOT NULL AND [Kind] = 2');
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261215234022_HealthClinicPhase2ClinicDay'
)
BEGIN
    EXEC(N'CREATE UNIQUE INDEX [IX_ClinicStockTransactions_ReversesId] ON [ClinicStockTransactions] ([ReversesId]) WHERE [ReversesId] IS NOT NULL');
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261215234022_HealthClinicPhase2ClinicDay'
)
BEGIN
    CREATE INDEX [IX_ClinicVisitStepLogs_At] ON [ClinicVisitStepLogs] ([At]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261215234022_HealthClinicPhase2ClinicDay'
)
BEGIN
    CREATE INDEX [IX_ClinicVisitStepLogs_StudentId] ON [ClinicVisitStepLogs] ([StudentId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261215234022_HealthClinicPhase2ClinicDay'
)
BEGIN
    CREATE INDEX [IX_ClinicVisitStepLogs_VisitId_At] ON [ClinicVisitStepLogs] ([VisitId], [At]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261215234022_HealthClinicPhase2ClinicDay'
)
BEGIN
    CREATE UNIQUE INDEX [IX_ConsultationRevisions_ConsultationId_Revision] ON [ConsultationRevisions] ([ConsultationId], [Revision]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261215234022_HealthClinicPhase2ClinicDay'
)
BEGIN
    CREATE UNIQUE INDEX [IX_ConsultationRevisions_RecordKey] ON [ConsultationRevisions] ([RecordKey]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261215234022_HealthClinicPhase2ClinicDay'
)
BEGIN
    CREATE UNIQUE INDEX [IX_DoctorConsultations_RecordKey] ON [DoctorConsultations] ([RecordKey]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261215234022_HealthClinicPhase2ClinicDay'
)
BEGIN
    CREATE INDEX [IX_DoctorConsultations_StudentId_StartedAt] ON [DoctorConsultations] ([StudentId], [StartedAt]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261215234022_HealthClinicPhase2ClinicDay'
)
BEGIN
    CREATE UNIQUE INDEX [IX_DoctorConsultations_VisitId] ON [DoctorConsultations] ([VisitId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261215234022_HealthClinicPhase2ClinicDay'
)
BEGIN
    CREATE INDEX [IX_GuardianNotifications_CreatedAt] ON [GuardianNotifications] ([CreatedAt]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261215234022_HealthClinicPhase2ClinicDay'
)
BEGIN
    CREATE INDEX [IX_GuardianNotifications_GuardianId] ON [GuardianNotifications] ([GuardianId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261215234022_HealthClinicPhase2ClinicDay'
)
BEGIN
    CREATE UNIQUE INDEX [IX_GuardianNotifications_RecordKey] ON [GuardianNotifications] ([RecordKey]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261215234022_HealthClinicPhase2ClinicDay'
)
BEGIN
    CREATE INDEX [IX_GuardianNotifications_Status_NextAttemptAt] ON [GuardianNotifications] ([Status], [NextAttemptAt]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261215234022_HealthClinicPhase2ClinicDay'
)
BEGIN
    CREATE INDEX [IX_GuardianNotifications_StudentId] ON [GuardianNotifications] ([StudentId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261215234022_HealthClinicPhase2ClinicDay'
)
BEGIN
    CREATE INDEX [IX_GuardianNotifications_VisitId_Event] ON [GuardianNotifications] ([VisitId], [Event]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261215234022_HealthClinicPhase2ClinicDay'
)
BEGIN
    CREATE INDEX [IX_NotificationDeliveryAttempts_NotificationId_At] ON [NotificationDeliveryAttempts] ([NotificationId], [At]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261215234022_HealthClinicPhase2ClinicDay'
)
BEGIN
    CREATE UNIQUE INDEX [IX_NurseAssessments_RecordKey] ON [NurseAssessments] ([RecordKey]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261215234022_HealthClinicPhase2ClinicDay'
)
BEGIN
    CREATE INDEX [IX_NurseAssessments_StudentId_AssessedAt] ON [NurseAssessments] ([StudentId], [AssessedAt]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261215234022_HealthClinicPhase2ClinicDay'
)
BEGIN
    CREATE INDEX [IX_NurseAssessments_VisitId_AssessedAt] ON [NurseAssessments] ([VisitId], [AssessedAt]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261215234022_HealthClinicPhase2ClinicDay'
)
BEGIN
    CREATE INDEX [IX_NurseAssessments_VitalSignId] ON [NurseAssessments] ([VitalSignId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261215234022_HealthClinicPhase2ClinicDay'
)
BEGIN
    ALTER TABLE [ClinicVisits] ADD CONSTRAINT [FK_ClinicVisits_Classes_ReturnClassId] FOREIGN KEY ([ReturnClassId]) REFERENCES [Classes] ([Id]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261215234022_HealthClinicPhase2ClinicDay'
)
BEGIN
    ALTER TABLE [MedicationAdministrations] ADD CONSTRAINT [FK_MedicationAdministrations_ClinicMedicationOrders_ClinicOrderId] FOREIGN KEY ([ClinicOrderId]) REFERENCES [ClinicMedicationOrders] ([Id]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261215234022_HealthClinicPhase2ClinicDay'
)
BEGIN
    INSERT INTO [__EFMigrationsHistory] ([MigrationId], [ProductVersion])
    VALUES (N'20261215234022_HealthClinicPhase2ClinicDay', N'9.0.20');
END;

COMMIT;
GO

