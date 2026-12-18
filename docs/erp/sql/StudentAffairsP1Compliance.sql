BEGIN TRANSACTION;
IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261213143831_StudentAffairsP1Compliance'
)
BEGIN
    ALTER TABLE [StudentWithdrawals] ADD [AuthorityOverrideAt] datetime2 NULL;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261213143831_StudentAffairsP1Compliance'
)
BEGIN
    ALTER TABLE [StudentWithdrawals] ADD [AuthorityOverrideBy] nvarchar(150) NULL;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261213143831_StudentAffairsP1Compliance'
)
BEGIN
    ALTER TABLE [StudentWithdrawals] ADD [AuthorityOverrideReason] nvarchar(1000) NULL;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261213143831_StudentAffairsP1Compliance'
)
BEGIN
    ALTER TABLE [StudentWithdrawals] ADD [RequesterAuthority] tinyint NULL;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261213143831_StudentAffairsP1Compliance'
)
BEGIN
    ALTER TABLE [StudentGuardians] ADD [EducationalGuardianshipBasis] tinyint NULL;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261213143831_StudentAffairsP1Compliance'
)
BEGIN
    ALTER TABLE [StudentGuardians] ADD [EducationalGuardianshipDecidedAt] datetime2 NULL;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261213143831_StudentAffairsP1Compliance'
)
BEGIN
    ALTER TABLE [StudentGuardians] ADD [EducationalGuardianshipDecidedBy] nvarchar(150) NULL;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261213143831_StudentAffairsP1Compliance'
)
BEGIN
    ALTER TABLE [StudentGuardians] ADD [EducationalGuardianshipEvidenceId] int NULL;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261213143831_StudentAffairsP1Compliance'
)
BEGIN
    ALTER TABLE [StudentGuardians] ADD [EducationalGuardianshipNote] nvarchar(300) NULL;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261213143831_StudentAffairsP1Compliance'
)
BEGIN
    ALTER TABLE [StudentDocumentTypes] ADD [Applicability] tinyint NOT NULL DEFAULT CAST(1 AS tinyint);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261213143831_StudentAffairsP1Compliance'
)
BEGIN
    ALTER TABLE [StudentDocumentTypes] ADD [ApplicabilityNote] nvarchar(300) NULL;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261213143831_StudentAffairsP1Compliance'
)
BEGIN
    ALTER TABLE [StudentDocumentTypes] ADD [RecordsComputerIssued] bit NOT NULL DEFAULT CAST(0 AS bit);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261213143831_StudentAffairsP1Compliance'
)
BEGIN
    ALTER TABLE [StudentDocuments] ADD [IsComputerIssued] bit NULL;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261213143831_StudentAffairsP1Compliance'
)
BEGIN
    ALTER TABLE [AdmissionApplications] ADD [AgeOverrideAt] datetime2 NULL;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261213143831_StudentAffairsP1Compliance'
)
BEGIN
    ALTER TABLE [AdmissionApplications] ADD [AgeOverrideBy] nvarchar(150) NULL;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261213143831_StudentAffairsP1Compliance'
)
BEGIN
    ALTER TABLE [AdmissionApplications] ADD [AgeOverrideByStaffId] int NULL;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261213143831_StudentAffairsP1Compliance'
)
BEGIN
    ALTER TABLE [AdmissionApplications] ADD [AgeOverrideOutcome] nvarchar(300) NULL;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261213143831_StudentAffairsP1Compliance'
)
BEGIN
    ALTER TABLE [AdmissionApplications] ADD [AgeOverrideReason] nvarchar(2000) NULL;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261213143831_StudentAffairsP1Compliance'
)
BEGIN
    CREATE TABLE [AdmissionAgeRules] (
        [Id] int NOT NULL IDENTITY,
        [Grade] nvarchar(10) NOT NULL,
        [MinAgeMonths] int NULL,
        [MaxAgeMonths] int NULL,
        [Source] nvarchar(200) NULL,
        [Notes] nvarchar(500) NULL,
        [IsActive] bit NOT NULL,
        [UpdatedBy] nvarchar(150) NULL,
        [CreatedAt] datetime2 NOT NULL,
        [UpdatedAt] datetime2 NOT NULL,
        [RowVersion] rowversion NOT NULL,
        CONSTRAINT [PK_AdmissionAgeRules] PRIMARY KEY ([Id]),
        CONSTRAINT [CK_AdmissionAgeRules_Range] CHECK (([MinAgeMonths] IS NOT NULL OR [MaxAgeMonths] IS NOT NULL) AND ([MinAgeMonths] IS NULL OR [MinAgeMonths] >= 0) AND ([MaxAgeMonths] IS NULL OR [MaxAgeMonths] >= 0) AND ([MinAgeMonths] IS NULL OR [MaxAgeMonths] IS NULL OR [MaxAgeMonths] >= [MinAgeMonths]))
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261213143831_StudentAffairsP1Compliance'
)
BEGIN
    CREATE TABLE [EnrollmentRegister] (
        [Id] int NOT NULL IDENTITY,
        [RegisterNumber] int NOT NULL,
        [StudentId] int NOT NULL,
        [Source] tinyint NOT NULL,
        [EnrolledOn] date NULL,
        [AcademicYearId] int NULL,
        [GradeAtEntry] nvarchar(10) NULL,
        [ClassAtEntry] nvarchar(50) NULL,
        [LeftOn] date NULL,
        [LeavingReason] nvarchar(300) NULL,
        [WithdrawalId] int NULL,
        [Notes] nvarchar(500) NULL,
        [AssignedAt] datetime2 NOT NULL,
        [AssignedBy] nvarchar(150) NULL,
        [AssignedByStaffId] int NULL,
        [UpdatedBy] nvarchar(150) NULL,
        [CreatedAt] datetime2 NOT NULL,
        [UpdatedAt] datetime2 NOT NULL,
        [RowVersion] rowversion NOT NULL,
        CONSTRAINT [PK_EnrollmentRegister] PRIMARY KEY ([Id]),
        CONSTRAINT [CK_EnrollmentRegister_Number] CHECK ([RegisterNumber] > 0),
        CONSTRAINT [CK_EnrollmentRegister_Source] CHECK ([Source] BETWEEN 1 AND 2),
        CONSTRAINT [FK_EnrollmentRegister_AcademicYears_AcademicYearId] FOREIGN KEY ([AcademicYearId]) REFERENCES [AcademicYears] ([Id]) ON DELETE NO ACTION,
        CONSTRAINT [FK_EnrollmentRegister_StudentWithdrawals_WithdrawalId] FOREIGN KEY ([WithdrawalId]) REFERENCES [StudentWithdrawals] ([Id]) ON DELETE NO ACTION,
        CONSTRAINT [FK_EnrollmentRegister_Students_StudentId] FOREIGN KEY ([StudentId]) REFERENCES [Students] ([Id]) ON DELETE NO ACTION
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261213143831_StudentAffairsP1Compliance'
)
BEGIN
    CREATE TABLE [GuardianConsents] (
        [Id] int NOT NULL IDENTITY,
        [StudentId] int NOT NULL,
        [GuardianId] int NOT NULL,
        [Purpose] tinyint NOT NULL,
        [Status] tinyint NOT NULL,
        [WordingVersion] nvarchar(50) NOT NULL,
        [WordingText] nvarchar(2000) NULL,
        [AnsweredOn] date NULL,
        [Method] tinyint NULL,
        [Notes] nvarchar(500) NULL,
        [FileName] nvarchar(200) NULL,
        [Extension] nvarchar(10) NULL,
        [SizeBytes] bigint NULL,
        [StoredName] nvarchar(32) NULL,
        [Sha256] nvarchar(64) NULL,
        [RecordedBy] nvarchar(150) NULL,
        [RecordedByStaffId] int NULL,
        [RevokedOn] date NULL,
        [RevokedAt] datetime2 NULL,
        [RevokedBy] nvarchar(150) NULL,
        [RevocationReason] nvarchar(500) NULL,
        [SupersededAt] datetime2 NULL,
        [SupersededById] int NULL,
        [CreatedAt] datetime2 NOT NULL,
        [UpdatedAt] datetime2 NOT NULL,
        [RowVersion] rowversion NOT NULL,
        CONSTRAINT [PK_GuardianConsents] PRIMARY KEY ([Id]),
        CONSTRAINT [CK_GuardianConsents_Answered] CHECK ([Status] = 1 OR [AnsweredOn] IS NOT NULL),
        CONSTRAINT [CK_GuardianConsents_Method] CHECK ([Method] IS NULL OR [Method] BETWEEN 1 AND 4),
        CONSTRAINT [CK_GuardianConsents_Purpose] CHECK ([Purpose] BETWEEN 1 AND 5),
        CONSTRAINT [CK_GuardianConsents_Revoked] CHECK ([Status] <> 4 OR ([RevokedAt] IS NOT NULL AND [RevocationReason] IS NOT NULL)),
        CONSTRAINT [CK_GuardianConsents_Status] CHECK ([Status] BETWEEN 1 AND 4),
        CONSTRAINT [FK_GuardianConsents_Guardians_GuardianId] FOREIGN KEY ([GuardianId]) REFERENCES [Guardians] ([Id]) ON DELETE NO ACTION,
        CONSTRAINT [FK_GuardianConsents_Students_StudentId] FOREIGN KEY ([StudentId]) REFERENCES [Students] ([Id]) ON DELETE NO ACTION
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261213143831_StudentAffairsP1Compliance'
)
BEGIN
    EXEC(N'UPDATE [StudentDocumentTypes] SET [Applicability] = CAST(1 AS tinyint), [ApplicabilityNote] = NULL, [RecordsComputerIssued] = CAST(1 AS bit)
    WHERE [Id] = 1;
    SELECT @@ROWCOUNT');
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261213143831_StudentAffairsP1Compliance'
)
BEGIN
    EXEC(N'UPDATE [StudentDocumentTypes] SET [Applicability] = CAST(1 AS tinyint), [ApplicabilityNote] = NULL, [RecordsComputerIssued] = CAST(0 AS bit)
    WHERE [Id] = 2;
    SELECT @@ROWCOUNT');
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261213143831_StudentAffairsP1Compliance'
)
BEGIN
    EXEC(N'UPDATE [StudentDocumentTypes] SET [Applicability] = CAST(1 AS tinyint), [ApplicabilityNote] = NULL, [RecordsComputerIssued] = CAST(0 AS bit)
    WHERE [Id] = 3;
    SELECT @@ROWCOUNT');
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261213143831_StudentAffairsP1Compliance'
)
BEGIN
    EXEC(N'UPDATE [StudentDocumentTypes] SET [Applicability] = CAST(1 AS tinyint), [ApplicabilityNote] = NULL, [RecordsComputerIssued] = CAST(0 AS bit)
    WHERE [Id] = 4;
    SELECT @@ROWCOUNT');
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261213143831_StudentAffairsP1Compliance'
)
BEGIN
    EXEC(N'UPDATE [StudentDocumentTypes] SET [Applicability] = CAST(1 AS tinyint), [ApplicabilityNote] = NULL, [RecordsComputerIssued] = CAST(0 AS bit)
    WHERE [Id] = 5;
    SELECT @@ROWCOUNT');
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261213143831_StudentAffairsP1Compliance'
)
BEGIN
    EXEC(N'UPDATE [StudentDocumentTypes] SET [Applicability] = CAST(1 AS tinyint), [ApplicabilityNote] = NULL, [RecordsComputerIssued] = CAST(0 AS bit)
    WHERE [Id] = 6;
    SELECT @@ROWCOUNT');
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261213143831_StudentAffairsP1Compliance'
)
BEGIN
    EXEC(N'UPDATE [StudentDocumentTypes] SET [Applicability] = CAST(1 AS tinyint), [ApplicabilityNote] = NULL, [RecordsComputerIssued] = CAST(0 AS bit)
    WHERE [Id] = 7;
    SELECT @@ROWCOUNT');
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261213143831_StudentAffairsP1Compliance'
)
BEGIN
    EXEC(N'UPDATE [StudentDocumentTypes] SET [Applicability] = CAST(1 AS tinyint), [ApplicabilityNote] = NULL, [RecordsComputerIssued] = CAST(0 AS bit)
    WHERE [Id] = 8;
    SELECT @@ROWCOUNT');
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261213143831_StudentAffairsP1Compliance'
)
BEGIN
    EXEC(N'ALTER TABLE [StudentWithdrawals] ADD CONSTRAINT [CK_StudentWithdrawals_AuthorityOverride] CHECK ([AuthorityOverrideAt] IS NULL OR [AuthorityOverrideReason] IS NOT NULL)');
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261213143831_StudentAffairsP1Compliance'
)
BEGIN
    CREATE INDEX [IX_StudentGuardians_EducationalGuardianshipEvidenceId] ON [StudentGuardians] ([EducationalGuardianshipEvidenceId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261213143831_StudentAffairsP1Compliance'
)
BEGIN
    EXEC(N'ALTER TABLE [StudentGuardians] ADD CONSTRAINT [CK_StudentGuardians_EducationalBasis] CHECK ([EducationalGuardianshipBasis] IS NULL OR ([EducationalGuardianshipBasis] = 1 AND [EducationalGuardianshipEvidenceId] IS NOT NULL) OR ([EducationalGuardianshipBasis] = 2 AND [EducationalGuardianshipNote] IS NOT NULL))');
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261213143831_StudentAffairsP1Compliance'
)
BEGIN
    EXEC(N'ALTER TABLE [StudentDocumentTypes] ADD CONSTRAINT [CK_StudentDocumentTypes_Applicability] CHECK ([Applicability] BETWEEN 1 AND 4)');
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261213143831_StudentAffairsP1Compliance'
)
BEGIN
    EXEC(N'ALTER TABLE [AdmissionApplications] ADD CONSTRAINT [CK_AdmissionApplications_AgeOverride] CHECK ([AgeOverrideAt] IS NULL OR [AgeOverrideReason] IS NOT NULL)');
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261213143831_StudentAffairsP1Compliance'
)
BEGIN
    CREATE UNIQUE INDEX [IX_AdmissionAgeRules_Grade] ON [AdmissionAgeRules] ([Grade]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261213143831_StudentAffairsP1Compliance'
)
BEGIN
    CREATE INDEX [IX_EnrollmentRegister_AcademicYearId] ON [EnrollmentRegister] ([AcademicYearId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261213143831_StudentAffairsP1Compliance'
)
BEGIN
    CREATE UNIQUE INDEX [IX_EnrollmentRegister_RegisterNumber] ON [EnrollmentRegister] ([RegisterNumber]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261213143831_StudentAffairsP1Compliance'
)
BEGIN
    CREATE UNIQUE INDEX [IX_EnrollmentRegister_StudentId] ON [EnrollmentRegister] ([StudentId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261213143831_StudentAffairsP1Compliance'
)
BEGIN
    CREATE INDEX [IX_EnrollmentRegister_WithdrawalId] ON [EnrollmentRegister] ([WithdrawalId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261213143831_StudentAffairsP1Compliance'
)
BEGIN
    CREATE INDEX [IX_GuardianConsents_GuardianId] ON [GuardianConsents] ([GuardianId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261213143831_StudentAffairsP1Compliance'
)
BEGIN
    EXEC(N'CREATE UNIQUE INDEX [IX_GuardianConsents_OneCurrent] ON [GuardianConsents] ([StudentId], [Purpose]) WHERE [SupersededAt] IS NULL');
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261213143831_StudentAffairsP1Compliance'
)
BEGIN
    CREATE INDEX [IX_GuardianConsents_Purpose_Status] ON [GuardianConsents] ([Purpose], [Status]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261213143831_StudentAffairsP1Compliance'
)
BEGIN
    ALTER TABLE [StudentGuardians] ADD CONSTRAINT [FK_StudentGuardians_GuardianLegalEvidence_EducationalGuardianshipEvidenceId] FOREIGN KEY ([EducationalGuardianshipEvidenceId]) REFERENCES [GuardianLegalEvidence] ([Id]) ON DELETE NO ACTION;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261213143831_StudentAffairsP1Compliance'
)
BEGIN
    EXEC(N'IF NOT EXISTS (SELECT 1 FROM [StudentDocumentTypes] WHERE [Name] = N''Proof of residence (utility bill)'')
        INSERT INTO [StudentDocumentTypes] ([Name], [Description], [IsRequired], [RequiredForAdmission], [IsRecommended], [ResponsibleDepartment], [TracksExpiry], [SortOrder], [IsActive], [Applicability], [ApplicabilityNote], [RecordsComputerIssued], [CreatedAt], [UpdatedAt])
        VALUES (N''Proof of residence (utility bill)'', N''A recent utility bill (electricity, water or gas) showing the family''''s address (إيصال مرافق).'', 0, 0, 0, NULL, 0, 90, 1, 1, NULL, 0, SYSUTCDATETIME(), SYSUTCDATETIME());');
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261213143831_StudentAffairsP1Compliance'
)
BEGIN
    EXEC(N'IF NOT EXISTS (SELECT 1 FROM [StudentDocumentTypes] WHERE [Name] = N''Health insurance card'')
        INSERT INTO [StudentDocumentTypes] ([Name], [Description], [IsRequired], [RequiredForAdmission], [IsRecommended], [ResponsibleDepartment], [TracksExpiry], [SortOrder], [IsActive], [Applicability], [ApplicabilityNote], [RecordsComputerIssued], [CreatedAt], [UpdatedAt])
        VALUES (N''Health insurance card'', N''The student''''s health insurance card (كارت التأمين الصحي), when the school asks for it.'', 0, 0, 0, NULL, 0, 100, 1, 1, NULL, 0, SYSUTCDATETIME(), SYSUTCDATETIME());');
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261213143831_StudentAffairsP1Compliance'
)
BEGIN
    EXEC(N'IF NOT EXISTS (SELECT 1 FROM [StudentDocumentTypes] WHERE [Name] = N''Educational guardianship order'')
        INSERT INTO [StudentDocumentTypes] ([Name], [Description], [IsRequired], [RequiredForAdmission], [IsRecommended], [ResponsibleDepartment], [TracksExpiry], [SortOrder], [IsActive], [Applicability], [ApplicabilityNote], [RecordsComputerIssued], [CreatedAt], [UpdatedAt])
        VALUES (N''Educational guardianship order'', N''Court or official decision giving educational guardianship (قرار الولاية التعليمية), when the educational guardian is not the father.'', 0, 0, 0, NULL, 0, 110, 1, 3, NULL, 0, SYSUTCDATETIME(), SYSUTCDATETIME());');
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261213143831_StudentAffairsP1Compliance'
)
BEGIN
    EXEC(N'IF NOT EXISTS (SELECT 1 FROM [StudentDocumentTypes] WHERE [Name] = N''Equivalency or placement decision'')
        INSERT INTO [StudentDocumentTypes] ([Name], [Description], [IsRequired], [RequiredForAdmission], [IsRecommended], [ResponsibleDepartment], [TracksExpiry], [SortOrder], [IsActive], [Applicability], [ApplicabilityNote], [RecordsComputerIssued], [CreatedAt], [UpdatedAt])
        VALUES (N''Equivalency or placement decision'', N''Equivalency (معادلة) or placement decision for a student coming from another education system.'', 0, 0, 0, NULL, 0, 120, 1, 4, N''Students from a foreign or international system.'', 0, SYSUTCDATETIME(), SYSUTCDATETIME());');
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261213143831_StudentAffairsP1Compliance'
)
BEGIN
    EXEC(N'IF NOT EXISTS (SELECT 1 FROM [StudentDocumentTypes] WHERE [Name] = N''Inclusion committee decision'')
        INSERT INTO [StudentDocumentTypes] ([Name], [Description], [IsRequired], [RequiredForAdmission], [IsRecommended], [ResponsibleDepartment], [TracksExpiry], [SortOrder], [IsActive], [Applicability], [ApplicabilityNote], [RecordsComputerIssued], [CreatedAt], [UpdatedAt])
        VALUES (N''Inclusion committee decision'', N''Decision of the inclusion (دمج) committee for a student with additional needs.'', 0, 0, 0, NULL, 0, 130, 1, 4, N''Students considered for inclusion.'', 0, SYSUTCDATETIME(), SYSUTCDATETIME());');
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261213143831_StudentAffairsP1Compliance'
)
BEGIN
    EXEC(N'IF NOT EXISTS (SELECT 1 FROM [StudentDocumentTypes] WHERE [Name] = N''Previous school financial clearance'')
        INSERT INTO [StudentDocumentTypes] ([Name], [Description], [IsRequired], [RequiredForAdmission], [IsRecommended], [ResponsibleDepartment], [TracksExpiry], [SortOrder], [IsActive], [Applicability], [ApplicabilityNote], [RecordsComputerIssued], [CreatedAt], [UpdatedAt])
        VALUES (N''Previous school financial clearance'', N''Clearance (إخلاء طرف مالي) from the previous school, for a student joining from another school.'', 0, 0, 0, NULL, 0, 140, 1, 2, NULL, 0, SYSUTCDATETIME(), SYSUTCDATETIME());');
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261213143831_StudentAffairsP1Compliance'
)
BEGIN
    INSERT INTO [__EFMigrationsHistory] ([MigrationId], [ProductVersion])
    VALUES (N'20261213143831_StudentAffairsP1Compliance', N'9.0.20');
END;

COMMIT;
GO

