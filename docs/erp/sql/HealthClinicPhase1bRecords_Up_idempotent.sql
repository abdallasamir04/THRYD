BEGIN TRANSACTION;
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

COMMIT;
GO

