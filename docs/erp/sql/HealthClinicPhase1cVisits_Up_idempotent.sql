BEGIN TRANSACTION;
IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261214043448_HealthClinicPhase1cVisits'
)
BEGIN
    CREATE TABLE [ClinicVisits] (
        [Id] int NOT NULL IDENTITY,
        [RecordKey] uniqueidentifier NOT NULL,
        [Number] nvarchar(20) NOT NULL,
        [StudentId] int NOT NULL,
        [SchoolClassId] int NULL,
        [Source] tinyint NOT NULL,
        [StudentMovementId] int NULL,
        [FloorLessonExitId] int NULL,
        [Status] tinyint NOT NULL,
        [Location] tinyint NOT NULL,
        [ArrivedAt] datetime2 NOT NULL,
        [LeftAt] datetime2 NULL,
        [RecordedWithoutConsent] bit NOT NULL,
        [ComplaintCategory] nvarchar(60) NULL,
        [ComplaintText] nvarchar(max) NULL,
        [Assessment] nvarchar(max) NULL,
        [Treatment] nvarchar(max) NULL,
        [ConfidentialNote] nvarchar(max) NULL,
        [HeadInjury] bit NOT NULL,
        [Disposition] tinyint NULL,
        [ReferralTarget] tinyint NULL,
        [ReferralNote] nvarchar(max) NULL,
        [EscortStaffId] int NULL,
        [GuardianContacted] bit NOT NULL,
        [ContactedGuardianId] int NULL,
        [ContactChannel] tinyint NULL,
        [ContactOutcome] tinyint NULL,
        [ContactedAt] datetime2 NULL,
        [ContactedByStaffId] int NULL,
        [ContactedBy] nvarchar(150) NULL,
        [DismissalRequestId] int NULL,
        [PickupIssue] nvarchar(300) NULL,
        [ReturnConfirmedAt] datetime2 NULL,
        [ReturnConfirmedByStaffId] int NULL,
        [ReturnConfirmedBy] nvarchar(150) NULL,
        [AttendedByStaffId] int NULL,
        [AttendedBy] nvarchar(150) NULL,
        [VoidedAt] datetime2 NULL,
        [VoidedBy] nvarchar(150) NULL,
        [VoidReason] nvarchar(300) NULL,
        [CreatedBy] nvarchar(150) NULL,
        [UpdatedBy] nvarchar(150) NULL,
        [CreatedAt] datetime2 NOT NULL,
        [UpdatedAt] datetime2 NOT NULL,
        [RowVersion] rowversion NOT NULL,
        CONSTRAINT [PK_ClinicVisits] PRIMARY KEY ([Id]),
        CONSTRAINT [CK_ClinicVisits_AwaitingPickup] CHECK ([Status] <> 4 OR [DismissalRequestId] IS NOT NULL),
        CONSTRAINT [CK_ClinicVisits_Channel] CHECK ([ContactChannel] IS NULL OR [ContactChannel] IN (1, 2, 3, 99)),
        CONSTRAINT [CK_ClinicVisits_Closed] CHECK ([Status] <> 5 OR ([Disposition] IS NOT NULL AND [LeftAt] IS NOT NULL)),
        CONSTRAINT [CK_ClinicVisits_Disposition] CHECK ([Disposition] IS NULL OR [Disposition] BETWEEN 1 AND 5),
        CONSTRAINT [CK_ClinicVisits_LeftAfterArrival] CHECK ([LeftAt] IS NULL OR [LeftAt] >= [ArrivedAt]),
        CONSTRAINT [CK_ClinicVisits_Location] CHECK ([Location] BETWEEN 1 AND 3),
        CONSTRAINT [CK_ClinicVisits_OperationalOnly] CHECK ([RecordedWithoutConsent] = 0 OR ([ComplaintCategory] IS NULL AND [ComplaintText] IS NULL AND [Assessment] IS NULL AND [Treatment] IS NULL AND [ConfidentialNote] IS NULL AND [ReferralNote] IS NULL AND [HeadInjury] = 0)),
        CONSTRAINT [CK_ClinicVisits_Outcome] CHECK ([ContactOutcome] IS NULL OR [ContactOutcome] IN (1, 2, 3, 99)),
        CONSTRAINT [CK_ClinicVisits_Referral] CHECK ([ReferralTarget] IS NULL OR [ReferralTarget] IN (1, 2, 3, 4, 99)),
        CONSTRAINT [CK_ClinicVisits_Source] CHECK ([Source] BETWEEN 1 AND 6),
        CONSTRAINT [CK_ClinicVisits_Status] CHECK ([Status] IN (1, 2, 3, 4, 5, 9)),
        CONSTRAINT [CK_ClinicVisits_Voided] CHECK (([Status] = 9 AND [VoidedAt] IS NOT NULL AND [VoidReason] IS NOT NULL) OR ([Status] <> 9 AND [VoidedAt] IS NULL)),
        CONSTRAINT [FK_ClinicVisits_Classes_SchoolClassId] FOREIGN KEY ([SchoolClassId]) REFERENCES [Classes] ([Id]),
        CONSTRAINT [FK_ClinicVisits_DismissalRequests_DismissalRequestId] FOREIGN KEY ([DismissalRequestId]) REFERENCES [DismissalRequests] ([Id]),
        CONSTRAINT [FK_ClinicVisits_FloorLessonExits_FloorLessonExitId] FOREIGN KEY ([FloorLessonExitId]) REFERENCES [FloorLessonExits] ([Id]),
        CONSTRAINT [FK_ClinicVisits_Guardians_ContactedGuardianId] FOREIGN KEY ([ContactedGuardianId]) REFERENCES [Guardians] ([Id]),
        CONSTRAINT [FK_ClinicVisits_StudentMovements_StudentMovementId] FOREIGN KEY ([StudentMovementId]) REFERENCES [StudentMovements] ([Id]),
        CONSTRAINT [FK_ClinicVisits_Students_StudentId] FOREIGN KEY ([StudentId]) REFERENCES [Students] ([Id])
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261214043448_HealthClinicPhase1cVisits'
)
BEGIN
    CREATE TABLE [ClinicVisitEvents] (
        [Id] bigint NOT NULL IDENTITY,
        [RecordKey] uniqueidentifier NOT NULL,
        [VisitId] int NOT NULL,
        [StudentId] int NOT NULL,
        [Kind] tinyint NOT NULL,
        [Summary] nvarchar(300) NOT NULL,
        [Field] nvarchar(50) NULL,
        [BeforeValue] nvarchar(max) NULL,
        [AfterValue] nvarchar(max) NULL,
        [At] datetime2 NOT NULL,
        [By] nvarchar(150) NULL,
        [ByStaffId] int NULL,
        CONSTRAINT [PK_ClinicVisitEvents] PRIMARY KEY ([Id]),
        CONSTRAINT [CK_ClinicVisitEvents_Kind] CHECK ([Kind] BETWEEN 1 AND 14),
        CONSTRAINT [FK_ClinicVisitEvents_ClinicVisits_VisitId] FOREIGN KEY ([VisitId]) REFERENCES [ClinicVisits] ([Id])
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261214043448_HealthClinicPhase1cVisits'
)
BEGIN
    CREATE TABLE [ClinicVitalSigns] (
        [Id] int NOT NULL IDENTITY,
        [VisitId] int NOT NULL,
        [StudentId] int NOT NULL,
        [RecordedAt] datetime2 NOT NULL,
        [TemperatureC] decimal(4,1) NULL,
        [Systolic] int NULL,
        [Diastolic] int NULL,
        [Pulse] int NULL,
        [RespiratoryRate] int NULL,
        [SpO2] int NULL,
        [GlucoseMgDl] int NULL,
        [PainScore] int NULL,
        [ByStaffId] int NULL,
        [By] nvarchar(150) NULL,
        [StruckAt] datetime2 NULL,
        [StruckBy] nvarchar(150) NULL,
        [StruckReason] nvarchar(300) NULL,
        CONSTRAINT [PK_ClinicVitalSigns] PRIMARY KEY ([Id]),
        CONSTRAINT [CK_ClinicVitalSigns_AnyValue] CHECK (COALESCE([TemperatureC], [Systolic], [Diastolic], [Pulse], [RespiratoryRate], [SpO2], [GlucoseMgDl], [PainScore]) IS NOT NULL),
        CONSTRAINT [CK_ClinicVitalSigns_Diastolic] CHECK ([Diastolic] IS NULL OR [Diastolic] BETWEEN 20 AND 180),
        CONSTRAINT [CK_ClinicVitalSigns_Glucose] CHECK ([GlucoseMgDl] IS NULL OR [GlucoseMgDl] BETWEEN 10 AND 1000),
        CONSTRAINT [CK_ClinicVitalSigns_Pain] CHECK ([PainScore] IS NULL OR [PainScore] BETWEEN 0 AND 10),
        CONSTRAINT [CK_ClinicVitalSigns_Pulse] CHECK ([Pulse] IS NULL OR [Pulse] BETWEEN 20 AND 250),
        CONSTRAINT [CK_ClinicVitalSigns_Respiratory] CHECK ([RespiratoryRate] IS NULL OR [RespiratoryRate] BETWEEN 4 AND 80),
        CONSTRAINT [CK_ClinicVitalSigns_SpO2] CHECK ([SpO2] IS NULL OR [SpO2] BETWEEN 50 AND 100),
        CONSTRAINT [CK_ClinicVitalSigns_Struck] CHECK (([StruckAt] IS NULL AND [StruckReason] IS NULL) OR ([StruckAt] IS NOT NULL AND [StruckReason] IS NOT NULL)),
        CONSTRAINT [CK_ClinicVitalSigns_Systolic] CHECK ([Systolic] IS NULL OR [Systolic] BETWEEN 40 AND 260),
        CONSTRAINT [CK_ClinicVitalSigns_Temperature] CHECK ([TemperatureC] IS NULL OR [TemperatureC] BETWEEN 25.0 AND 45.0),
        CONSTRAINT [FK_ClinicVitalSigns_ClinicVisits_VisitId] FOREIGN KEY ([VisitId]) REFERENCES [ClinicVisits] ([Id])
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261214043448_HealthClinicPhase1cVisits'
)
BEGIN
    CREATE INDEX [IX_ClinicVisitEvents_At] ON [ClinicVisitEvents] ([At]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261214043448_HealthClinicPhase1cVisits'
)
BEGIN
    CREATE UNIQUE INDEX [IX_ClinicVisitEvents_RecordKey] ON [ClinicVisitEvents] ([RecordKey]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261214043448_HealthClinicPhase1cVisits'
)
BEGIN
    CREATE INDEX [IX_ClinicVisitEvents_VisitId_At] ON [ClinicVisitEvents] ([VisitId], [At]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261214043448_HealthClinicPhase1cVisits'
)
BEGIN
    CREATE INDEX [IX_ClinicVisits_ArrivedAt] ON [ClinicVisits] ([ArrivedAt]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261214043448_HealthClinicPhase1cVisits'
)
BEGIN
    CREATE INDEX [IX_ClinicVisits_ContactedGuardianId] ON [ClinicVisits] ([ContactedGuardianId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261214043448_HealthClinicPhase1cVisits'
)
BEGIN
    EXEC(N'CREATE UNIQUE INDEX [IX_ClinicVisits_DismissalRequestId] ON [ClinicVisits] ([DismissalRequestId]) WHERE [DismissalRequestId] IS NOT NULL');
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261214043448_HealthClinicPhase1cVisits'
)
BEGIN
    CREATE INDEX [IX_ClinicVisits_FloorLessonExitId] ON [ClinicVisits] ([FloorLessonExitId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261214043448_HealthClinicPhase1cVisits'
)
BEGIN
    CREATE UNIQUE INDEX [IX_ClinicVisits_Number] ON [ClinicVisits] ([Number]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261214043448_HealthClinicPhase1cVisits'
)
BEGIN
    EXEC(N'CREATE UNIQUE INDEX [IX_ClinicVisits_OneOpenPerStudent] ON [ClinicVisits] ([StudentId]) WHERE [Status] IN (1, 2, 3, 4)');
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261214043448_HealthClinicPhase1cVisits'
)
BEGIN
    EXEC(N'CREATE INDEX [IX_ClinicVisits_Open] ON [ClinicVisits] ([Status]) WHERE [Status] IN (1, 2, 3, 4)');
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261214043448_HealthClinicPhase1cVisits'
)
BEGIN
    CREATE UNIQUE INDEX [IX_ClinicVisits_RecordKey] ON [ClinicVisits] ([RecordKey]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261214043448_HealthClinicPhase1cVisits'
)
BEGIN
    CREATE INDEX [IX_ClinicVisits_SchoolClassId] ON [ClinicVisits] ([SchoolClassId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261214043448_HealthClinicPhase1cVisits'
)
BEGIN
    CREATE INDEX [IX_ClinicVisits_StudentId_ArrivedAt] ON [ClinicVisits] ([StudentId], [ArrivedAt]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261214043448_HealthClinicPhase1cVisits'
)
BEGIN
    EXEC(N'CREATE UNIQUE INDEX [IX_ClinicVisits_StudentMovementId] ON [ClinicVisits] ([StudentMovementId]) WHERE [StudentMovementId] IS NOT NULL');
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261214043448_HealthClinicPhase1cVisits'
)
BEGIN
    CREATE INDEX [IX_ClinicVitalSigns_VisitId_RecordedAt] ON [ClinicVitalSigns] ([VisitId], [RecordedAt]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261214043448_HealthClinicPhase1cVisits'
)
BEGIN
    INSERT INTO [__EFMigrationsHistory] ([MigrationId], [ProductVersion])
    VALUES (N'20261214043448_HealthClinicPhase1cVisits', N'9.0.20');
END;

COMMIT;
GO

