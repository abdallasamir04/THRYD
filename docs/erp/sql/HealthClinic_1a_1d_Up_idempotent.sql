BEGIN TRANSACTION;
IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261213205931_HealthClinicPhase1aFoundation'
)
BEGIN
    ALTER TABLE [GuardianConsents] DROP CONSTRAINT [CK_GuardianConsents_Purpose];
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261213205931_HealthClinicPhase1aFoundation'
)
BEGIN
    ALTER TABLE [SensitiveAccessLogs] ADD [Action] tinyint NULL;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261213205931_HealthClinicPhase1aFoundation'
)
BEGIN
    ALTER TABLE [SensitiveAccessLogs] ADD [BreakGlassSessionId] int NULL;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261213205931_HealthClinicPhase1aFoundation'
)
BEGIN
    ALTER TABLE [SensitiveAccessLogs] ADD [Reason] nvarchar(300) NULL;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261213205931_HealthClinicPhase1aFoundation'
)
BEGIN
    ALTER TABLE [SensitiveAccessLogs] ADD [SubjectStudentId] int NULL;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261213205931_HealthClinicPhase1aFoundation'
)
BEGIN
    ALTER TABLE [GuardianConsents] ADD [Scope] nvarchar(300) NULL;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261213205931_HealthClinicPhase1aFoundation'
)
BEGIN
    ALTER TABLE [GuardianConsents] ADD [ValidFrom] date NULL;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261213205931_HealthClinicPhase1aFoundation'
)
BEGIN
    ALTER TABLE [GuardianConsents] ADD [ValidUntil] date NULL;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261213205931_HealthClinicPhase1aFoundation'
)
BEGIN
    CREATE TABLE [HealthBreakGlassSessions] (
        [Id] int NOT NULL IDENTITY,
        [ActorUserAccountId] nvarchar(450) NOT NULL,
        [ActorAccountName] nvarchar(150) NOT NULL,
        [ActorDisplayName] nvarchar(150) NULL,
        [ActorStaffId] int NULL,
        [ActorIsIndividual] bit NOT NULL,
        [StudentId] int NOT NULL,
        [Reason] nvarchar(500) NOT NULL,
        [ReasonAcknowledged] bit NOT NULL,
        [StartedAt] datetime2 NOT NULL,
        [ExpiresAt] datetime2 NOT NULL,
        [EndedAt] datetime2 NULL,
        [EndedBy] nvarchar(150) NULL,
        [NotificationCreatedAt] datetime2 NOT NULL,
        [ReviewStatus] tinyint NOT NULL,
        [ReviewOutcome] tinyint NULL,
        [ReviewNote] nvarchar(500) NULL,
        [ReviewedBy] nvarchar(150) NULL,
        [ReviewedByStaffId] int NULL,
        [ReviewedAt] datetime2 NULL,
        CONSTRAINT [PK_HealthBreakGlassSessions] PRIMARY KEY ([Id]),
        CONSTRAINT [CK_HealthBreakGlassSessions_Acknowledged] CHECK ([ReasonAcknowledged] = 1),
        CONSTRAINT [CK_HealthBreakGlassSessions_Expiry] CHECK ([ExpiresAt] > [StartedAt]),
        CONSTRAINT [CK_HealthBreakGlassSessions_Reason] CHECK (LEN([Reason]) >= 20),
        CONSTRAINT [CK_HealthBreakGlassSessions_Reviewed] CHECK ([ReviewStatus] = 1 OR ([ReviewOutcome] IS NOT NULL AND [ReviewedAt] IS NOT NULL AND [ReviewedBy] IS NOT NULL)),
        CONSTRAINT [CK_HealthBreakGlassSessions_ReviewOutcome] CHECK ([ReviewOutcome] IS NULL OR [ReviewOutcome] BETWEEN 1 AND 3),
        CONSTRAINT [CK_HealthBreakGlassSessions_ReviewStatus] CHECK ([ReviewStatus] IN (1, 2))
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261213205931_HealthClinicPhase1aFoundation'
)
BEGIN
    EXEC(N'CREATE INDEX [IX_SensitiveAccessLogs_BreakGlass] ON [SensitiveAccessLogs] ([BreakGlassSessionId]) WHERE [BreakGlassSessionId] IS NOT NULL');
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261213205931_HealthClinicPhase1aFoundation'
)
BEGIN
    CREATE INDEX [IX_SensitiveAccessLogs_Module_At] ON [SensitiveAccessLogs] ([Module], [At]) INCLUDE ([Action], [Actor]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261213205931_HealthClinicPhase1aFoundation'
)
BEGIN
    CREATE INDEX [IX_SensitiveAccessLogs_Module_Subject_At] ON [SensitiveAccessLogs] ([Module], [SubjectStudentId], [At]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261213205931_HealthClinicPhase1aFoundation'
)
BEGIN
    EXEC(N'ALTER TABLE [SensitiveAccessLogs] ADD CONSTRAINT [CK_SensitiveAccessLogs_Action] CHECK ([Action] IS NULL OR [Action] BETWEEN 1 AND 6)');
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261213205931_HealthClinicPhase1aFoundation'
)
BEGIN
    EXEC(N'ALTER TABLE [GuardianConsents] ADD CONSTRAINT [CK_GuardianConsents_Purpose] CHECK ([Purpose] BETWEEN 1 AND 8)');
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261213205931_HealthClinicPhase1aFoundation'
)
BEGIN
    EXEC(N'ALTER TABLE [GuardianConsents] ADD CONSTRAINT [CK_GuardianConsents_Scope] CHECK ([Scope] IS NULL OR ([Scope] <> N'''' AND [Scope] COLLATE Latin1_General_BIN2 NOT LIKE ''%[^A-Za-z;]%'' AND [Scope] NOT LIKE '';%'' AND [Scope] NOT LIKE ''%;'' AND [Scope] NOT LIKE ''%;;%''))');
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261213205931_HealthClinicPhase1aFoundation'
)
BEGIN
    EXEC(N'ALTER TABLE [GuardianConsents] ADD CONSTRAINT [CK_GuardianConsents_ScopePurpose] CHECK ([Scope] IS NULL OR [Purpose] = 6)');
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261213205931_HealthClinicPhase1aFoundation'
)
BEGIN
    EXEC(N'ALTER TABLE [GuardianConsents] ADD CONSTRAINT [CK_GuardianConsents_Validity] CHECK ([ValidUntil] IS NULL OR [ValidFrom] IS NULL OR [ValidFrom] <= [ValidUntil])');
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261213205931_HealthClinicPhase1aFoundation'
)
BEGIN
    CREATE INDEX [IX_HealthBreakGlassSessions_ActorUserAccountId_StudentId_EndedAt] ON [HealthBreakGlassSessions] ([ActorUserAccountId], [StudentId], [EndedAt]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261213205931_HealthClinicPhase1aFoundation'
)
BEGIN
    CREATE INDEX [IX_HealthBreakGlassSessions_ReviewStatus_StartedAt] ON [HealthBreakGlassSessions] ([ReviewStatus], [StartedAt]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261213205931_HealthClinicPhase1aFoundation'
)
BEGIN
    CREATE INDEX [IX_HealthBreakGlassSessions_StudentId_StartedAt] ON [HealthBreakGlassSessions] ([StudentId], [StartedAt]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261213205931_HealthClinicPhase1aFoundation'
)
BEGIN
    INSERT INTO [__EFMigrationsHistory] ([MigrationId], [ProductVersion])
    VALUES (N'20261213205931_HealthClinicPhase1aFoundation', N'9.0.20');
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261213221647_HealthClinicPhase1bRecords'
)
BEGIN
    ALTER TABLE [StudentDocumentTypes] ADD [IsHealthDocument] bit NULL;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261213221647_HealthClinicPhase1bRecords'
)
BEGIN
    CREATE TABLE [ClinicFiles] (
        [Id] int NOT NULL IDENTITY,
        [OwnerType] tinyint NOT NULL,
        [OwnerId] int NULL,
        [StudentId] int NULL,
        [ApplicationId] int NULL,
        [DocumentTypeId] int NULL,
        [StudentDocumentId] int NULL,
        [FileName] nvarchar(200) NOT NULL,
        [Extension] nvarchar(10) NOT NULL,
        [SizeBytes] bigint NOT NULL,
        [StoredName] varchar(32) NOT NULL,
        [Sha256] varchar(64) NOT NULL,
        [KeyVersion] int NOT NULL,
        [Note] nvarchar(500) NULL,
        [UploadedAt] datetime2 NOT NULL,
        [UploadedBy] nvarchar(150) NULL,
        [UploadedByStaffId] int NULL,
        [TransferredFromApplicationId] int NULL,
        [TransferredAt] datetime2 NULL,
        [TransferredBy] nvarchar(150) NULL,
        [RemovedAt] datetime2 NULL,
        [RemovedBy] nvarchar(150) NULL,
        [RemovedReason] nvarchar(500) NULL,
        [CreatedAt] datetime2 NOT NULL,
        [UpdatedAt] datetime2 NOT NULL,
        CONSTRAINT [PK_ClinicFiles] PRIMARY KEY ([Id]),
        CONSTRAINT [CK_ClinicFiles_HealthDocument] CHECK ([OwnerType] <> 6 OR [DocumentTypeId] IS NOT NULL),
        CONSTRAINT [CK_ClinicFiles_KeyVersion] CHECK ([KeyVersion] >= 1),
        CONSTRAINT [CK_ClinicFiles_Owner] CHECK (([StudentId] IS NOT NULL AND [ApplicationId] IS NULL) OR ([StudentId] IS NULL AND [ApplicationId] IS NOT NULL)),
        CONSTRAINT [CK_ClinicFiles_OwnerType] CHECK ([OwnerType] IN (1, 2, 3, 4, 5, 6, 99)),
        CONSTRAINT [CK_ClinicFiles_Size] CHECK ([SizeBytes] > 0),
        CONSTRAINT [CK_ClinicFiles_StoredName] CHECK (LEN([StoredName]) = 32 AND [StoredName] NOT LIKE '%[^0-9a-f]%'),
        CONSTRAINT [FK_ClinicFiles_AdmissionApplications_ApplicationId] FOREIGN KEY ([ApplicationId]) REFERENCES [AdmissionApplications] ([Id]),
        CONSTRAINT [FK_ClinicFiles_StudentDocumentTypes_DocumentTypeId] FOREIGN KEY ([DocumentTypeId]) REFERENCES [StudentDocumentTypes] ([Id]),
        CONSTRAINT [FK_ClinicFiles_StudentDocuments_StudentDocumentId] FOREIGN KEY ([StudentDocumentId]) REFERENCES [StudentDocuments] ([Id]),
        CONSTRAINT [FK_ClinicFiles_Students_StudentId] FOREIGN KEY ([StudentId]) REFERENCES [Students] ([Id])
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261213221647_HealthClinicPhase1bRecords'
)
BEGIN
    CREATE TABLE [HealthConditions] (
        [Id] int NOT NULL IDENTITY,
        [RecordKey] uniqueidentifier NOT NULL,
        [StudentId] int NOT NULL,
        [Category] tinyint NOT NULL,
        [Name] nvarchar(100) NOT NULL,
        [AllergenType] tinyint NULL,
        [AllergyClass] nvarchar(50) NULL,
        [Reaction] nvarchar(max) NULL,
        [Severity] tinyint NOT NULL,
        [RequiresEpinephrine] bit NOT NULL,
        [EpinephrineLocation] nvarchar(100) NULL,
        [ClinicalDetail] nvarchar(max) NULL,
        [StaffNotice] nvarchar(120) NULL,
        [StaffAction] nvarchar(200) NULL,
        [ShareWithStaff] bit NOT NULL,
        [ShareApprovedByStaffId] int NULL,
        [ShareApprovedBy] nvarchar(150) NULL,
        [ShareApprovedAt] datetime2 NULL,
        [Active] bit NOT NULL,
        [DiagnosedOn] date NULL,
        [Source] tinyint NOT NULL,
        [EndedAt] datetime2 NULL,
        [EndedReason] nvarchar(300) NULL,
        [EndedBy] nvarchar(150) NULL,
        [CreatedBy] nvarchar(150) NULL,
        [UpdatedBy] nvarchar(150) NULL,
        [CreatedAt] datetime2 NOT NULL,
        [UpdatedAt] datetime2 NOT NULL,
        [RowVersion] rowversion NOT NULL,
        CONSTRAINT [PK_HealthConditions] PRIMARY KEY ([Id]),
        CONSTRAINT [CK_HealthConditions_AllergenType] CHECK ([AllergenType] IS NULL OR [AllergenType] IN (1, 2, 3, 4, 5, 99)),
        CONSTRAINT [CK_HealthConditions_Category] CHECK ([Category] IN (1, 2, 3, 4, 99)),
        CONSTRAINT [CK_HealthConditions_Ended] CHECK (([Active] = 1 AND [EndedAt] IS NULL) OR ([Active] = 0 AND [EndedAt] IS NOT NULL)),
        CONSTRAINT [CK_HealthConditions_Severity] CHECK ([Severity] BETWEEN 1 AND 4),
        CONSTRAINT [CK_HealthConditions_ShareApproved] CHECK ([ShareApprovedAt] IS NULL OR ([ShareWithStaff] = 1 AND [StaffNotice] IS NOT NULL AND [ShareApprovedBy] IS NOT NULL)),
        CONSTRAINT [CK_HealthConditions_Source] CHECK ([Source] IN (1, 2, 3, 99)),
        CONSTRAINT [FK_HealthConditions_Students_StudentId] FOREIGN KEY ([StudentId]) REFERENCES [Students] ([Id])
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261213221647_HealthClinicPhase1bRecords'
)
BEGIN
    CREATE TABLE [HealthRecordChanges] (
        [Id] bigint NOT NULL IDENTITY,
        [RecordKey] uniqueidentifier NOT NULL,
        [StudentId] int NOT NULL,
        [RecordType] nvarchar(30) NOT NULL,
        [RecordId] int NOT NULL,
        [Field] nvarchar(50) NOT NULL,
        [Kind] tinyint NOT NULL,
        [BeforeValue] nvarchar(max) NULL,
        [AfterValue] nvarchar(max) NULL,
        [ChangedAt] datetime2 NOT NULL,
        [ChangedBy] nvarchar(150) NULL,
        [ChangedByStaffId] int NULL,
        CONSTRAINT [PK_HealthRecordChanges] PRIMARY KEY ([Id]),
        CONSTRAINT [CK_HealthRecordChanges_Kind] CHECK ([Kind] BETWEEN 1 AND 5)
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261213221647_HealthClinicPhase1bRecords'
)
BEGIN
    CREATE TABLE [StudentHealthProfiles] (
        [StudentId] int NOT NULL,
        [BloodGroup] tinyint NULL,
        [Rh] tinyint NULL,
        [FamilyDoctorName] nvarchar(100) NULL,
        [FamilyDoctorPhone] nvarchar(30) NULL,
        [InsuranceType] tinyint NULL,
        [InsuranceProvider] nvarchar(100) NULL,
        [InsuranceNumber] nvarchar(60) NULL,
        [DietaryNotes] nvarchar(300) NULL,
        [RegularMedicationsNote] nvarchar(max) NULL,
        [HistoryNote] nvarchar(max) NULL,
        [LastReviewedAt] datetime2 NULL,
        [LastReviewedByStaffId] int NULL,
        [LastReviewedBy] nvarchar(150) NULL,
        [ArchivedAt] datetime2 NULL,
        [ArchivedBy] nvarchar(150) NULL,
        [CreatedBy] nvarchar(150) NULL,
        [UpdatedBy] nvarchar(150) NULL,
        [CreatedAt] datetime2 NOT NULL,
        [UpdatedAt] datetime2 NOT NULL,
        [RowVersion] rowversion NOT NULL,
        CONSTRAINT [PK_StudentHealthProfiles] PRIMARY KEY ([StudentId]),
        CONSTRAINT [CK_StudentHealthProfiles_BloodGroup] CHECK ([BloodGroup] IS NULL OR [BloodGroup] IN (1, 2, 3, 4, 9)),
        CONSTRAINT [CK_StudentHealthProfiles_Insurance] CHECK ([InsuranceType] IS NULL OR [InsuranceType] IN (1, 2, 3, 4, 9)),
        CONSTRAINT [CK_StudentHealthProfiles_Rh] CHECK ([Rh] IS NULL OR [Rh] IN (1, 2, 9)),
        CONSTRAINT [FK_StudentHealthProfiles_Students_StudentId] FOREIGN KEY ([StudentId]) REFERENCES [Students] ([Id])
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261213221647_HealthClinicPhase1bRecords'
)
BEGIN
    CREATE INDEX [IX_ClinicFiles_ApplicationId] ON [ClinicFiles] ([ApplicationId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261213221647_HealthClinicPhase1bRecords'
)
BEGIN
    CREATE INDEX [IX_ClinicFiles_DocumentTypeId] ON [ClinicFiles] ([DocumentTypeId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261213221647_HealthClinicPhase1bRecords'
)
BEGIN
    CREATE INDEX [IX_ClinicFiles_OwnerType_OwnerId] ON [ClinicFiles] ([OwnerType], [OwnerId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261213221647_HealthClinicPhase1bRecords'
)
BEGIN
    CREATE UNIQUE INDEX [IX_ClinicFiles_StoredName] ON [ClinicFiles] ([StoredName]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261213221647_HealthClinicPhase1bRecords'
)
BEGIN
    EXEC(N'CREATE UNIQUE INDEX [IX_ClinicFiles_StudentDocumentId] ON [ClinicFiles] ([StudentDocumentId]) WHERE [StudentDocumentId] IS NOT NULL');
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261213221647_HealthClinicPhase1bRecords'
)
BEGIN
    CREATE INDEX [IX_ClinicFiles_StudentId] ON [ClinicFiles] ([StudentId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261213221647_HealthClinicPhase1bRecords'
)
BEGIN
    CREATE UNIQUE INDEX [IX_HealthConditions_RecordKey] ON [HealthConditions] ([RecordKey]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261213221647_HealthClinicPhase1bRecords'
)
BEGIN
    EXEC(N'CREATE INDEX [IX_HealthConditions_SharedNotices] ON [HealthConditions] ([StudentId], [Severity]) WHERE [Active] = 1 AND [ShareWithStaff] = 1 AND [ShareApprovedAt] IS NOT NULL');
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261213221647_HealthClinicPhase1bRecords'
)
BEGIN
    CREATE INDEX [IX_HealthConditions_StudentId_Active] ON [HealthConditions] ([StudentId], [Active]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261213221647_HealthClinicPhase1bRecords'
)
BEGIN
    CREATE UNIQUE INDEX [IX_HealthRecordChanges_RecordKey] ON [HealthRecordChanges] ([RecordKey]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261213221647_HealthClinicPhase1bRecords'
)
BEGIN
    CREATE INDEX [IX_HealthRecordChanges_RecordType_RecordId_ChangedAt] ON [HealthRecordChanges] ([RecordType], [RecordId], [ChangedAt]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261213221647_HealthClinicPhase1bRecords'
)
BEGIN
    CREATE INDEX [IX_HealthRecordChanges_StudentId_ChangedAt] ON [HealthRecordChanges] ([StudentId], [ChangedAt]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261213221647_HealthClinicPhase1bRecords'
)
BEGIN
    INSERT INTO [__EFMigrationsHistory] ([MigrationId], [ProductVersion])
    VALUES (N'20261213221647_HealthClinicPhase1bRecords', N'9.0.20');
END;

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

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261214050628_HealthClinicPhase1dCare'
)
BEGIN
    CREATE TABLE [AttendanceExcuses] (
        [Id] int NOT NULL IDENTITY,
        [StudentId] int NOT NULL,
        [FromDate] date NOT NULL,
        [ToDate] date NOT NULL,
        [ReasonCategory] tinyint NOT NULL,
        [SupportingReferenceType] nvarchar(40) NOT NULL,
        [SupportingReferenceId] int NOT NULL,
        [SupportingReferenceNumber] nvarchar(20) NOT NULL,
        [Status] tinyint NOT NULL,
        [CreatedAt] datetime2 NOT NULL,
        [CreatedBy] nvarchar(150) NULL,
        [CreatedByStaffId] int NULL,
        [DecidedAt] datetime2 NULL,
        [DecidedBy] nvarchar(150) NULL,
        [DecidedByStaffId] int NULL,
        [DecisionNote] nvarchar(300) NULL,
        [RevokedAt] datetime2 NULL,
        [RevokedBy] nvarchar(150) NULL,
        [RevokedReason] nvarchar(300) NULL,
        [RowVersion] rowversion NOT NULL,
        CONSTRAINT [PK_AttendanceExcuses] PRIMARY KEY ([Id]),
        CONSTRAINT [CK_AttendanceExcuses_Dates] CHECK ([ToDate] >= [FromDate]),
        CONSTRAINT [CK_AttendanceExcuses_Reason] CHECK ([ReasonCategory] BETWEEN 1 AND 3),
        CONSTRAINT [CK_AttendanceExcuses_Revoked] CHECK ([Status] <> 4 OR ([RevokedAt] IS NOT NULL AND [RevokedReason] IS NOT NULL)),
        CONSTRAINT [CK_AttendanceExcuses_Status] CHECK ([Status] BETWEEN 1 AND 4),
        CONSTRAINT [FK_AttendanceExcuses_Students_StudentId] FOREIGN KEY ([StudentId]) REFERENCES [Students] ([Id])
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261214050628_HealthClinicPhase1dCare'
)
BEGIN
    CREATE TABLE [InjuryReports] (
        [Id] int NOT NULL IDENTITY,
        [RecordKey] uniqueidentifier NOT NULL,
        [Number] nvarchar(20) NOT NULL,
        [StudentId] int NOT NULL,
        [ClinicVisitId] int NULL,
        [OccurredAt] datetime2 NOT NULL,
        [FloorAreaId] int NULL,
        [LocationKind] tinyint NOT NULL,
        [LocationText] nvarchar(150) NULL,
        [Activity] nvarchar(150) NULL,
        [InjuryType] tinyint NULL,
        [Severity] tinyint NULL,
        [BodyParts] nvarchar(4000) NULL,
        [HowItHappened] nvarchar(max) NULL,
        [FirstAid] nvarchar(max) NULL,
        [HospitalReferral] bit NOT NULL,
        [HeadInjury] bit NOT NULL,
        [SupervisingStaffId] int NULL,
        [IncidentId] int NULL,
        [IncidentLinkedAt] datetime2 NULL,
        [IncidentLinkedByStaffId] int NULL,
        [IncidentLinkedBy] nvarchar(150) NULL,
        [Status] tinyint NOT NULL,
        [SubmittedAt] datetime2 NULL,
        [ReviewedByStaffId] int NULL,
        [ReviewedBy] nvarchar(150) NULL,
        [ReviewedAt] datetime2 NULL,
        [ReviewNote] nvarchar(max) NULL,
        [LastPrintedAt] datetime2 NULL,
        [CreatedBy] nvarchar(150) NULL,
        [UpdatedBy] nvarchar(150) NULL,
        [CreatedAt] datetime2 NOT NULL,
        [UpdatedAt] datetime2 NOT NULL,
        [RowVersion] rowversion NOT NULL,
        CONSTRAINT [PK_InjuryReports] PRIMARY KEY ([Id]),
        CONSTRAINT [CK_InjuryReports_Incident] CHECK (([IncidentId] IS NULL AND [IncidentLinkedAt] IS NULL) OR ([IncidentId] IS NOT NULL AND [IncidentLinkedAt] IS NOT NULL)),
        CONSTRAINT [CK_InjuryReports_Location] CHECK ([LocationKind] IN (1, 2, 3, 4, 5, 6, 7, 99)),
        CONSTRAINT [CK_InjuryReports_Severity] CHECK ([Severity] IS NULL OR [Severity] BETWEEN 1 AND 3),
        CONSTRAINT [CK_InjuryReports_Status] CHECK ([Status] BETWEEN 1 AND 4),
        CONSTRAINT [CK_InjuryReports_Type] CHECK ([InjuryType] IS NULL OR [InjuryType] IN (1, 2, 3, 4, 5, 6, 7, 8, 9, 99)),
        CONSTRAINT [FK_InjuryReports_ClinicVisits_ClinicVisitId] FOREIGN KEY ([ClinicVisitId]) REFERENCES [ClinicVisits] ([Id]),
        CONSTRAINT [FK_InjuryReports_FloorAreas_FloorAreaId] FOREIGN KEY ([FloorAreaId]) REFERENCES [FloorAreas] ([Id]),
        CONSTRAINT [FK_InjuryReports_Incidents_IncidentId] FOREIGN KEY ([IncidentId]) REFERENCES [Incidents] ([Id]),
        CONSTRAINT [FK_InjuryReports_StaffMembers_SupervisingStaffId] FOREIGN KEY ([SupervisingStaffId]) REFERENCES [StaffMembers] ([Id]),
        CONSTRAINT [FK_InjuryReports_Students_StudentId] FOREIGN KEY ([StudentId]) REFERENCES [Students] ([Id])
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261214050628_HealthClinicPhase1dCare'
)
BEGIN
    CREATE TABLE [MedicationAuthorizations] (
        [Id] int NOT NULL IDENTITY,
        [RecordKey] uniqueidentifier NOT NULL,
        [StudentId] int NOT NULL,
        [DrugName] nvarchar(100) NOT NULL,
        [Strength] nvarchar(50) NULL,
        [Form] nvarchar(50) NOT NULL,
        [Dose] nvarchar(50) NOT NULL,
        [Route] nvarchar(50) NOT NULL,
        [ScheduleTimes] nvarchar(100) NULL,
        [IsPrn] bit NOT NULL,
        [PrnIndication] nvarchar(4000) NULL,
        [MinIntervalMinutes] int NULL,
        [MaxDosesPerDay] int NULL,
        [StartDate] date NOT NULL,
        [EndDate] date NOT NULL,
        [PrescriberName] nvarchar(100) NULL,
        [PrescriptionFileId] int NULL,
        [ConsentGuardianId] int NULL,
        [ConsentOn] date NULL,
        [ConsentFileId] int NULL,
        [OriginalPackageVerified] bit NOT NULL,
        [LabelCheckedByStaffId] int NULL,
        [LabelCheckedBy] nvarchar(150) NULL,
        [LabelCheckedAt] datetime2 NULL,
        [LabelExpiry] date NULL,
        [AllergyClass] nvarchar(50) NULL,
        [SelfCarry] bit NOT NULL,
        [BackupInClinic] bit NOT NULL,
        [Storage] tinyint NULL,
        [IsControlled] bit NOT NULL,
        [Status] tinyint NOT NULL,
        [AuthorizedByStaffId] int NULL,
        [AuthorizedBy] nvarchar(150) NULL,
        [AuthorizedAt] datetime2 NULL,
        [StatusReason] nvarchar(300) NULL,
        [CreatedBy] nvarchar(150) NULL,
        [UpdatedBy] nvarchar(150) NULL,
        [CreatedAt] datetime2 NOT NULL,
        [UpdatedAt] datetime2 NOT NULL,
        [RowVersion] rowversion NOT NULL,
        CONSTRAINT [PK_MedicationAuthorizations] PRIMARY KEY ([Id]),
        CONSTRAINT [CK_MedicationAuthorizations_Active] CHECK ([Status] <> 2 OR ([PrescriberName] IS NOT NULL AND [ConsentGuardianId] IS NOT NULL AND [ConsentOn] IS NOT NULL AND [OriginalPackageVerified] = 1 AND [LabelCheckedAt] IS NOT NULL AND [AuthorizedAt] IS NOT NULL)),
        CONSTRAINT [CK_MedicationAuthorizations_Dates] CHECK ([EndDate] >= [StartDate]),
        CONSTRAINT [CK_MedicationAuthorizations_Limits] CHECK (([MinIntervalMinutes] IS NULL OR [MinIntervalMinutes] BETWEEN 1 AND 1440) AND ([MaxDosesPerDay] IS NULL OR [MaxDosesPerDay] BETWEEN 1 AND 24)),
        CONSTRAINT [CK_MedicationAuthorizations_Schedule] CHECK (([IsPrn] = 1) OR ([ScheduleTimes] IS NOT NULL)),
        CONSTRAINT [CK_MedicationAuthorizations_Status] CHECK ([Status] BETWEEN 1 AND 4),
        CONSTRAINT [CK_MedicationAuthorizations_Storage] CHECK ([Storage] IS NULL OR [Storage] BETWEEN 1 AND 4),
        CONSTRAINT [FK_MedicationAuthorizations_ClinicFiles_ConsentFileId] FOREIGN KEY ([ConsentFileId]) REFERENCES [ClinicFiles] ([Id]),
        CONSTRAINT [FK_MedicationAuthorizations_ClinicFiles_PrescriptionFileId] FOREIGN KEY ([PrescriptionFileId]) REFERENCES [ClinicFiles] ([Id]),
        CONSTRAINT [FK_MedicationAuthorizations_Guardians_ConsentGuardianId] FOREIGN KEY ([ConsentGuardianId]) REFERENCES [Guardians] ([Id]),
        CONSTRAINT [FK_MedicationAuthorizations_Students_StudentId] FOREIGN KEY ([StudentId]) REFERENCES [Students] ([Id])
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261214050628_HealthClinicPhase1dCare'
)
BEGIN
    CREATE TABLE [SickLeaveCertificates] (
        [Id] int NOT NULL IDENTITY,
        [RecordKey] uniqueidentifier NOT NULL,
        [Number] nvarchar(20) NOT NULL,
        [StudentId] int NOT NULL,
        [ClinicVisitId] int NULL,
        [FromDate] date NOT NULL,
        [ToDate] date NOT NULL,
        [IssuerType] tinyint NOT NULL,
        [IssuerName] nvarchar(150) NOT NULL,
        [CertificateNumber] nvarchar(60) NULL,
        [FileId] int NULL,
        [ReceivedAt] datetime2 NOT NULL,
        [ReceivedByStaffId] int NULL,
        [ReceivedBy] nvarchar(150) NULL,
        [ReceivedChannel] tinyint NOT NULL,
        [LateSubmission] bit NOT NULL,
        [Status] tinyint NOT NULL,
        [DecisionReason] nvarchar(300) NULL,
        [ReviewedByStaffId] int NULL,
        [ReviewedBy] nvarchar(150) NULL,
        [ReviewedAt] datetime2 NULL,
        [CreatedBy] nvarchar(150) NULL,
        [UpdatedBy] nvarchar(150) NULL,
        [CreatedAt] datetime2 NOT NULL,
        [UpdatedAt] datetime2 NOT NULL,
        [RowVersion] rowversion NOT NULL,
        CONSTRAINT [PK_SickLeaveCertificates] PRIMARY KEY ([Id]),
        CONSTRAINT [CK_SickLeaveCertificates_Channel] CHECK ([ReceivedChannel] IN (1, 2, 99)),
        CONSTRAINT [CK_SickLeaveCertificates_Dates] CHECK ([ToDate] >= [FromDate]),
        CONSTRAINT [CK_SickLeaveCertificates_Decision] CHECK ([Status] IN (1, 2) OR [DecisionReason] IS NOT NULL),
        CONSTRAINT [CK_SickLeaveCertificates_Issuer] CHECK ([IssuerType] IN (1, 2, 3, 4, 5, 99)),
        CONSTRAINT [CK_SickLeaveCertificates_Status] CHECK ([Status] BETWEEN 1 AND 4),
        CONSTRAINT [FK_SickLeaveCertificates_ClinicFiles_FileId] FOREIGN KEY ([FileId]) REFERENCES [ClinicFiles] ([Id]),
        CONSTRAINT [FK_SickLeaveCertificates_ClinicVisits_ClinicVisitId] FOREIGN KEY ([ClinicVisitId]) REFERENCES [ClinicVisits] ([Id]),
        CONSTRAINT [FK_SickLeaveCertificates_Students_StudentId] FOREIGN KEY ([StudentId]) REFERENCES [Students] ([Id])
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261214050628_HealthClinicPhase1dCare'
)
BEGIN
    CREATE TABLE [StandingOrders] (
        [Id] int NOT NULL IDENTITY,
        [DrugName] nvarchar(100) NOT NULL,
        [Strength] nvarchar(50) NULL,
        [Form] nvarchar(50) NOT NULL,
        [Dose] nvarchar(50) NOT NULL,
        [Route] nvarchar(50) NOT NULL,
        [Indication] nvarchar(300) NOT NULL,
        [MinIntervalMinutes] int NULL,
        [MaxPerDay] int NULL,
        [AllergyClass] nvarchar(50) NULL,
        [ApprovedByName] nvarchar(100) NOT NULL,
        [ApprovedByStaffId] int NULL,
        [ApprovedOn] date NOT NULL,
        [ValidFrom] date NOT NULL,
        [ValidUntil] date NOT NULL,
        [RevokedAt] datetime2 NULL,
        [RevokedBy] nvarchar(150) NULL,
        [RevokedReason] nvarchar(300) NULL,
        [CreatedBy] nvarchar(150) NULL,
        [UpdatedBy] nvarchar(150) NULL,
        [CreatedAt] datetime2 NOT NULL,
        [UpdatedAt] datetime2 NOT NULL,
        [RowVersion] rowversion NOT NULL,
        CONSTRAINT [PK_StandingOrders] PRIMARY KEY ([Id]),
        CONSTRAINT [CK_StandingOrders_Limits] CHECK (([MinIntervalMinutes] IS NULL OR [MinIntervalMinutes] BETWEEN 1 AND 1440) AND ([MaxPerDay] IS NULL OR [MaxPerDay] BETWEEN 1 AND 24)),
        CONSTRAINT [CK_StandingOrders_Revoked] CHECK (([RevokedAt] IS NULL AND [RevokedReason] IS NULL) OR ([RevokedAt] IS NOT NULL AND [RevokedReason] IS NOT NULL)),
        CONSTRAINT [CK_StandingOrders_Validity] CHECK ([ValidUntil] >= [ValidFrom])
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261214050628_HealthClinicPhase1dCare'
)
BEGIN
    CREATE TABLE [InjuryWitnesses] (
        [Id] int NOT NULL IDENTITY,
        [InjuryReportId] int NOT NULL,
        [StaffMemberId] int NULL,
        [Name] nvarchar(150) NULL,
        CONSTRAINT [PK_InjuryWitnesses] PRIMARY KEY ([Id]),
        CONSTRAINT [CK_InjuryWitnesses_Who] CHECK ([StaffMemberId] IS NOT NULL OR [Name] IS NOT NULL),
        CONSTRAINT [FK_InjuryWitnesses_InjuryReports_InjuryReportId] FOREIGN KEY ([InjuryReportId]) REFERENCES [InjuryReports] ([Id]),
        CONSTRAINT [FK_InjuryWitnesses_StaffMembers_StaffMemberId] FOREIGN KEY ([StaffMemberId]) REFERENCES [StaffMembers] ([Id])
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261214050628_HealthClinicPhase1dCare'
)
BEGIN
    CREATE TABLE [MedicationAdministrations] (
        [Id] bigint NOT NULL IDENTITY,
        [RecordKey] uniqueidentifier NOT NULL,
        [SubmissionKey] uniqueidentifier NOT NULL,
        [StudentId] int NOT NULL,
        [AuthorizationId] int NULL,
        [StandingOrderId] int NULL,
        [ClinicVisitId] int NULL,
        [ScheduledFor] datetime2 NULL,
        [GivenAt] datetime2 NOT NULL,
        [DoseGiven] nvarchar(50) NULL,
        [Outcome] tinyint NOT NULL,
        [Note] nvarchar(4000) NULL,
        [RightsConfirmed] tinyint NOT NULL,
        [LabelRechecked] bit NOT NULL,
        [PhotoShown] bit NOT NULL,
        [Overrides] tinyint NOT NULL,
        [OverrideReason] nvarchar(300) NULL,
        [OverrideByStaffId] int NULL,
        [OverrideBy] nvarchar(150) NULL,
        [GuardianNotified] bit NOT NULL,
        [CorrectsId] bigint NULL,
        [CorrectionReason] nvarchar(300) NULL,
        [ByStaffId] int NULL,
        [By] nvarchar(150) NULL,
        [CreatedAt] datetime2 NOT NULL,
        CONSTRAINT [PK_MedicationAdministrations] PRIMARY KEY ([Id]),
        CONSTRAINT [CK_MedicationAdministrations_Correction] CHECK (([CorrectsId] IS NULL AND [CorrectionReason] IS NULL) OR ([CorrectsId] IS NOT NULL AND [CorrectionReason] IS NOT NULL)),
        CONSTRAINT [CK_MedicationAdministrations_Given] CHECK ([Outcome] NOT IN (1, 8) OR [RightsConfirmed] = 31),
        CONSTRAINT [CK_MedicationAdministrations_OneBasis] CHECK (([AuthorizationId] IS NOT NULL AND [StandingOrderId] IS NULL) OR ([AuthorizationId] IS NULL AND [StandingOrderId] IS NOT NULL)),
        CONSTRAINT [CK_MedicationAdministrations_Outcome] CHECK ([Outcome] BETWEEN 1 AND 8),
        CONSTRAINT [CK_MedicationAdministrations_Override] CHECK ([Overrides] = 0 OR [OverrideReason] IS NOT NULL),
        CONSTRAINT [FK_MedicationAdministrations_ClinicVisits_ClinicVisitId] FOREIGN KEY ([ClinicVisitId]) REFERENCES [ClinicVisits] ([Id]),
        CONSTRAINT [FK_MedicationAdministrations_MedicationAdministrations_CorrectsId] FOREIGN KEY ([CorrectsId]) REFERENCES [MedicationAdministrations] ([Id]),
        CONSTRAINT [FK_MedicationAdministrations_MedicationAuthorizations_AuthorizationId] FOREIGN KEY ([AuthorizationId]) REFERENCES [MedicationAuthorizations] ([Id]),
        CONSTRAINT [FK_MedicationAdministrations_StandingOrders_StandingOrderId] FOREIGN KEY ([StandingOrderId]) REFERENCES [StandingOrders] ([Id]),
        CONSTRAINT [FK_MedicationAdministrations_Students_StudentId] FOREIGN KEY ([StudentId]) REFERENCES [Students] ([Id])
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261214050628_HealthClinicPhase1dCare'
)
BEGIN
    CREATE TABLE [MedicationErrorReports] (
        [Id] int NOT NULL IDENTITY,
        [RecordKey] uniqueidentifier NOT NULL,
        [Number] nvarchar(20) NOT NULL,
        [StudentId] int NOT NULL,
        [AuthorizationId] int NULL,
        [StandingOrderId] int NULL,
        [AdministrationId] bigint NULL,
        [ClinicVisitId] int NULL,
        [OccurredAt] datetime2 NOT NULL,
        [ReportedAt] datetime2 NOT NULL,
        [ReportedByStaffId] int NULL,
        [ReportedBy] nvarchar(150) NULL,
        [ErrorType] tinyint NOT NULL,
        [Description] nvarchar(max) NULL,
        [ImmediateResponse] nvarchar(max) NULL,
        [DoctorInformedAt] datetime2 NULL,
        [DoctorInformedBy] nvarchar(100) NULL,
        [PrincipalInformedAt] datetime2 NULL,
        [PrincipalInformedBy] nvarchar(100) NULL,
        [GuardianInformedAt] datetime2 NULL,
        [GuardianInformedBy] nvarchar(100) NULL,
        [FollowUp] nvarchar(max) NULL,
        [FollowUpDueOn] date NULL,
        [FollowUpDoneAt] datetime2 NULL,
        [Status] tinyint NOT NULL,
        [ReviewedByStaffId] int NULL,
        [ReviewedBy] nvarchar(150) NULL,
        [ReviewedAt] datetime2 NULL,
        [ReviewNote] nvarchar(max) NULL,
        [CreatedBy] nvarchar(150) NULL,
        [UpdatedBy] nvarchar(150) NULL,
        [CreatedAt] datetime2 NOT NULL,
        [UpdatedAt] datetime2 NOT NULL,
        [RowVersion] rowversion NOT NULL,
        CONSTRAINT [PK_MedicationErrorReports] PRIMARY KEY ([Id]),
        CONSTRAINT [CK_MedicationErrorReports_Reported] CHECK ([ReportedAt] >= [OccurredAt]),
        CONSTRAINT [CK_MedicationErrorReports_Status] CHECK ([Status] BETWEEN 1 AND 4),
        CONSTRAINT [CK_MedicationErrorReports_Type] CHECK ([ErrorType] IN (1, 2, 3, 4, 5, 6, 7, 99)),
        CONSTRAINT [FK_MedicationErrorReports_ClinicVisits_ClinicVisitId] FOREIGN KEY ([ClinicVisitId]) REFERENCES [ClinicVisits] ([Id]),
        CONSTRAINT [FK_MedicationErrorReports_MedicationAdministrations_AdministrationId] FOREIGN KEY ([AdministrationId]) REFERENCES [MedicationAdministrations] ([Id]),
        CONSTRAINT [FK_MedicationErrorReports_MedicationAuthorizations_AuthorizationId] FOREIGN KEY ([AuthorizationId]) REFERENCES [MedicationAuthorizations] ([Id]),
        CONSTRAINT [FK_MedicationErrorReports_StandingOrders_StandingOrderId] FOREIGN KEY ([StandingOrderId]) REFERENCES [StandingOrders] ([Id]),
        CONSTRAINT [FK_MedicationErrorReports_Students_StudentId] FOREIGN KEY ([StudentId]) REFERENCES [Students] ([Id])
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261214050628_HealthClinicPhase1dCare'
)
BEGIN
    EXEC(N'CREATE UNIQUE INDEX [IX_AttendanceExcuses_OneLivePerReference] ON [AttendanceExcuses] ([SupportingReferenceType], [SupportingReferenceId]) WHERE [Status] IN (1, 2)');
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261214050628_HealthClinicPhase1dCare'
)
BEGIN
    CREATE INDEX [IX_AttendanceExcuses_StudentId_FromDate_ToDate] ON [AttendanceExcuses] ([StudentId], [FromDate], [ToDate]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261214050628_HealthClinicPhase1dCare'
)
BEGIN
    EXEC(N'CREATE UNIQUE INDEX [IX_InjuryReports_ClinicVisitId] ON [InjuryReports] ([ClinicVisitId]) WHERE [ClinicVisitId] IS NOT NULL');
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261214050628_HealthClinicPhase1dCare'
)
BEGIN
    CREATE INDEX [IX_InjuryReports_FloorAreaId] ON [InjuryReports] ([FloorAreaId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261214050628_HealthClinicPhase1dCare'
)
BEGIN
    CREATE INDEX [IX_InjuryReports_IncidentId] ON [InjuryReports] ([IncidentId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261214050628_HealthClinicPhase1dCare'
)
BEGIN
    CREATE UNIQUE INDEX [IX_InjuryReports_Number] ON [InjuryReports] ([Number]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261214050628_HealthClinicPhase1dCare'
)
BEGIN
    CREATE INDEX [IX_InjuryReports_OccurredAt] ON [InjuryReports] ([OccurredAt]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261214050628_HealthClinicPhase1dCare'
)
BEGIN
    CREATE UNIQUE INDEX [IX_InjuryReports_RecordKey] ON [InjuryReports] ([RecordKey]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261214050628_HealthClinicPhase1dCare'
)
BEGIN
    CREATE INDEX [IX_InjuryReports_StudentId] ON [InjuryReports] ([StudentId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261214050628_HealthClinicPhase1dCare'
)
BEGIN
    CREATE INDEX [IX_InjuryReports_SupervisingStaffId] ON [InjuryReports] ([SupervisingStaffId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261214050628_HealthClinicPhase1dCare'
)
BEGIN
    CREATE INDEX [IX_InjuryWitnesses_InjuryReportId] ON [InjuryWitnesses] ([InjuryReportId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261214050628_HealthClinicPhase1dCare'
)
BEGIN
    CREATE INDEX [IX_InjuryWitnesses_StaffMemberId] ON [InjuryWitnesses] ([StaffMemberId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261214050628_HealthClinicPhase1dCare'
)
BEGIN
    CREATE INDEX [IX_MedicationAdministrations_ClinicVisitId] ON [MedicationAdministrations] ([ClinicVisitId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261214050628_HealthClinicPhase1dCare'
)
BEGIN
    EXEC(N'CREATE UNIQUE INDEX [IX_MedicationAdministrations_CorrectsId] ON [MedicationAdministrations] ([CorrectsId]) WHERE [CorrectsId] IS NOT NULL');
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261214050628_HealthClinicPhase1dCare'
)
BEGIN
    CREATE INDEX [IX_MedicationAdministrations_GivenAt] ON [MedicationAdministrations] ([GivenAt]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261214050628_HealthClinicPhase1dCare'
)
BEGIN
    EXEC(N'CREATE UNIQUE INDEX [IX_MedicationAdministrations_OnePerScheduledDose] ON [MedicationAdministrations] ([AuthorizationId], [ScheduledFor]) WHERE [AuthorizationId] IS NOT NULL AND [ScheduledFor] IS NOT NULL AND [CorrectsId] IS NULL');
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261214050628_HealthClinicPhase1dCare'
)
BEGIN
    CREATE UNIQUE INDEX [IX_MedicationAdministrations_RecordKey] ON [MedicationAdministrations] ([RecordKey]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261214050628_HealthClinicPhase1dCare'
)
BEGIN
    CREATE INDEX [IX_MedicationAdministrations_StandingOrderId] ON [MedicationAdministrations] ([StandingOrderId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261214050628_HealthClinicPhase1dCare'
)
BEGIN
    CREATE INDEX [IX_MedicationAdministrations_StudentId_GivenAt] ON [MedicationAdministrations] ([StudentId], [GivenAt]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261214050628_HealthClinicPhase1dCare'
)
BEGIN
    CREATE UNIQUE INDEX [IX_MedicationAdministrations_SubmissionKey] ON [MedicationAdministrations] ([SubmissionKey]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261214050628_HealthClinicPhase1dCare'
)
BEGIN
    CREATE INDEX [IX_MedicationAuthorizations_ConsentFileId] ON [MedicationAuthorizations] ([ConsentFileId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261214050628_HealthClinicPhase1dCare'
)
BEGIN
    CREATE INDEX [IX_MedicationAuthorizations_ConsentGuardianId] ON [MedicationAuthorizations] ([ConsentGuardianId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261214050628_HealthClinicPhase1dCare'
)
BEGIN
    CREATE INDEX [IX_MedicationAuthorizations_PrescriptionFileId] ON [MedicationAuthorizations] ([PrescriptionFileId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261214050628_HealthClinicPhase1dCare'
)
BEGIN
    CREATE UNIQUE INDEX [IX_MedicationAuthorizations_RecordKey] ON [MedicationAuthorizations] ([RecordKey]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261214050628_HealthClinicPhase1dCare'
)
BEGIN
    CREATE INDEX [IX_MedicationAuthorizations_StudentId_Status] ON [MedicationAuthorizations] ([StudentId], [Status]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261214050628_HealthClinicPhase1dCare'
)
BEGIN
    EXEC(N'CREATE UNIQUE INDEX [IX_MedicationErrorReports_AdministrationId] ON [MedicationErrorReports] ([AdministrationId]) WHERE [AdministrationId] IS NOT NULL');
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261214050628_HealthClinicPhase1dCare'
)
BEGIN
    CREATE INDEX [IX_MedicationErrorReports_AuthorizationId] ON [MedicationErrorReports] ([AuthorizationId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261214050628_HealthClinicPhase1dCare'
)
BEGIN
    CREATE INDEX [IX_MedicationErrorReports_ClinicVisitId] ON [MedicationErrorReports] ([ClinicVisitId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261214050628_HealthClinicPhase1dCare'
)
BEGIN
    CREATE UNIQUE INDEX [IX_MedicationErrorReports_Number] ON [MedicationErrorReports] ([Number]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261214050628_HealthClinicPhase1dCare'
)
BEGIN
    CREATE INDEX [IX_MedicationErrorReports_OccurredAt] ON [MedicationErrorReports] ([OccurredAt]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261214050628_HealthClinicPhase1dCare'
)
BEGIN
    CREATE UNIQUE INDEX [IX_MedicationErrorReports_RecordKey] ON [MedicationErrorReports] ([RecordKey]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261214050628_HealthClinicPhase1dCare'
)
BEGIN
    CREATE INDEX [IX_MedicationErrorReports_StandingOrderId] ON [MedicationErrorReports] ([StandingOrderId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261214050628_HealthClinicPhase1dCare'
)
BEGIN
    CREATE INDEX [IX_MedicationErrorReports_StudentId] ON [MedicationErrorReports] ([StudentId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261214050628_HealthClinicPhase1dCare'
)
BEGIN
    CREATE INDEX [IX_SickLeaveCertificates_ClinicVisitId] ON [SickLeaveCertificates] ([ClinicVisitId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261214050628_HealthClinicPhase1dCare'
)
BEGIN
    CREATE INDEX [IX_SickLeaveCertificates_FileId] ON [SickLeaveCertificates] ([FileId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261214050628_HealthClinicPhase1dCare'
)
BEGIN
    CREATE UNIQUE INDEX [IX_SickLeaveCertificates_Number] ON [SickLeaveCertificates] ([Number]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261214050628_HealthClinicPhase1dCare'
)
BEGIN
    EXEC(N'CREATE UNIQUE INDEX [IX_SickLeaveCertificates_OneLivePerNumber] ON [SickLeaveCertificates] ([StudentId], [CertificateNumber]) WHERE [CertificateNumber] IS NOT NULL AND [Status] IN (1, 2)');
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261214050628_HealthClinicPhase1dCare'
)
BEGIN
    CREATE UNIQUE INDEX [IX_SickLeaveCertificates_RecordKey] ON [SickLeaveCertificates] ([RecordKey]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261214050628_HealthClinicPhase1dCare'
)
BEGIN
    CREATE INDEX [IX_SickLeaveCertificates_StudentId_FromDate] ON [SickLeaveCertificates] ([StudentId], [FromDate]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261214050628_HealthClinicPhase1dCare'
)
BEGIN
    CREATE INDEX [IX_StandingOrders_ValidFrom_ValidUntil] ON [StandingOrders] ([ValidFrom], [ValidUntil]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261214050628_HealthClinicPhase1dCare'
)
BEGIN
    INSERT INTO [__EFMigrationsHistory] ([MigrationId], [ProductVersion])
    VALUES (N'20261214050628_HealthClinicPhase1dCare', N'9.0.20');
END;

COMMIT;
GO

