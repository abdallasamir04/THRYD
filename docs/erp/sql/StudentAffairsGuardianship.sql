BEGIN TRANSACTION;
ALTER TABLE [StudentGuardians] ADD [EducationalGuardianshipReviewOn] date NULL;

ALTER TABLE [StudentGuardians] ADD [EndedReason] nvarchar(300) NULL;

ALTER TABLE [StudentGuardians] ADD [HasEducationalGuardianship] bit NOT NULL DEFAULT CAST(0 AS bit);

ALTER TABLE [StudentGuardians] ADD [IsLegalGuardian] bit NULL;

ALTER TABLE [StudentGuardians] ADD [PickupRestrictionValidUntil] date NULL;

ALTER TABLE [StudentGuardians] ADD [RowVersion] rowversion NOT NULL;

ALTER TABLE [StudentGuardians] ADD [UpdatedBy] nvarchar(150) NULL;

ALTER TABLE [StudentDocumentTypes] ADD [IsRecommended] bit NOT NULL DEFAULT CAST(0 AS bit);

ALTER TABLE [StudentDocumentTypes] ADD [ResponsibleDepartment] nvarchar(100) NULL;

ALTER TABLE [Guardians] ADD [MergedAt] datetime2 NULL;

ALTER TABLE [Guardians] ADD [MergedBy] nvarchar(150) NULL;

ALTER TABLE [Guardians] ADD [MergedIntoGuardianId] int NULL;

ALTER TABLE [Guardians] ADD [PassportNumber] nvarchar(20) NULL;

ALTER TABLE [Guardians] ADD [RowVersion] rowversion NOT NULL;

CREATE TABLE [GuardianDuplicateProposals] (
    [Id] int NOT NULL IDENTITY,
    [GuardianAId] int NOT NULL,
    [GuardianBId] int NOT NULL,
    [Reasons] nvarchar(300) NOT NULL,
    [Score] int NOT NULL,
    [Status] tinyint NOT NULL,
    [DetectedAt] datetime2 NOT NULL,
    [DetectedBy] nvarchar(150) NULL,
    [ReviewedBy] nvarchar(150) NULL,
    [ReviewedAt] datetime2 NULL,
    [ReviewNote] nvarchar(500) NULL,
    [SurvivorGuardianId] int NULL,
    [MergeSummaryJson] nvarchar(max) NULL,
    [RowVersion] rowversion NOT NULL,
    CONSTRAINT [PK_GuardianDuplicateProposals] PRIMARY KEY ([Id]),
    CONSTRAINT [CK_GuardianDuplicateProposals_Order] CHECK ([GuardianAId] < [GuardianBId]),
    CONSTRAINT [CK_GuardianDuplicateProposals_Status] CHECK ([Status] BETWEEN 1 AND 4),
    CONSTRAINT [FK_GuardianDuplicateProposals_Guardians_GuardianAId] FOREIGN KEY ([GuardianAId]) REFERENCES [Guardians] ([Id]) ON DELETE NO ACTION,
    CONSTRAINT [FK_GuardianDuplicateProposals_Guardians_GuardianBId] FOREIGN KEY ([GuardianBId]) REFERENCES [Guardians] ([Id]) ON DELETE NO ACTION
);

CREATE TABLE [GuardianLegalEvidence] (
    [Id] int NOT NULL IDENTITY,
    [GuardianId] int NOT NULL,
    [Kind] tinyint NOT NULL,
    [Description] nvarchar(200) NULL,
    [IssuingAuthority] nvarchar(200) NULL,
    [CourtName] nvarchar(200) NULL,
    [CaseNumber] nvarchar(80) NULL,
    [IssuedOn] date NULL,
    [EffectiveFrom] date NULL,
    [ExpiresOn] date NULL,
    [Status] tinyint NOT NULL,
    [FileName] nvarchar(200) NULL,
    [Extension] nvarchar(10) NULL,
    [SizeBytes] bigint NULL,
    [StoredName] nvarchar(32) NULL,
    [Sha256] nvarchar(64) NULL,
    [UploadedAt] datetime2 NULL,
    [UploadedBy] nvarchar(150) NULL,
    [ReviewedBy] nvarchar(150) NULL,
    [ReviewedAt] datetime2 NULL,
    [ReviewNote] nvarchar(500) NULL,
    [Notes] nvarchar(500) NULL,
    [CreatedBy] nvarchar(150) NULL,
    [UpdatedBy] nvarchar(150) NULL,
    [CreatedAt] datetime2 NOT NULL,
    [UpdatedAt] datetime2 NOT NULL,
    [RowVersion] rowversion NOT NULL,
    CONSTRAINT [PK_GuardianLegalEvidence] PRIMARY KEY ([Id]),
    CONSTRAINT [CK_GuardianLegalEvidence_Dates] CHECK ([ExpiresOn] IS NULL OR [EffectiveFrom] IS NULL OR [ExpiresOn] >= [EffectiveFrom]),
    CONSTRAINT [CK_GuardianLegalEvidence_Kind] CHECK ([Kind] BETWEEN 1 AND 5),
    CONSTRAINT [CK_GuardianLegalEvidence_Status] CHECK ([Status] BETWEEN 1 AND 5),
    CONSTRAINT [FK_GuardianLegalEvidence_Guardians_GuardianId] FOREIGN KEY ([GuardianId]) REFERENCES [Guardians] ([Id]) ON DELETE NO ACTION
);

CREATE TABLE [StudentDocumentFollowUps] (
    [Id] int NOT NULL IDENTITY,
    [StudentId] int NOT NULL,
    [TypeId] int NOT NULL,
    [State] tinyint NOT NULL,
    [MissingReason] nvarchar(300) NULL,
    [ResponsibleDepartment] nvarchar(100) NULL,
    [ResponsibleStaffId] int NULL,
    [FollowUpStatus] tinyint NOT NULL,
    [DueOn] date NULL,
    [LastContactOn] date NULL,
    [Notes] nvarchar(500) NULL,
    [CreatedBy] nvarchar(150) NULL,
    [UpdatedBy] nvarchar(150) NULL,
    [CreatedAt] datetime2 NOT NULL,
    [UpdatedAt] datetime2 NOT NULL,
    [RowVersion] rowversion NOT NULL,
    CONSTRAINT [PK_StudentDocumentFollowUps] PRIMARY KEY ([Id]),
    CONSTRAINT [CK_StudentDocumentFollowUps_State] CHECK ([State] BETWEEN 1 AND 2),
    CONSTRAINT [CK_StudentDocumentFollowUps_Status] CHECK ([FollowUpStatus] BETWEEN 1 AND 4),
    CONSTRAINT [FK_StudentDocumentFollowUps_StaffMembers_ResponsibleStaffId] FOREIGN KEY ([ResponsibleStaffId]) REFERENCES [StaffMembers] ([Id]) ON DELETE NO ACTION,
    CONSTRAINT [FK_StudentDocumentFollowUps_StudentDocumentTypes_TypeId] FOREIGN KEY ([TypeId]) REFERENCES [StudentDocumentTypes] ([Id]) ON DELETE NO ACTION,
    CONSTRAINT [FK_StudentDocumentFollowUps_Students_StudentId] FOREIGN KEY ([StudentId]) REFERENCES [Students] ([Id]) ON DELETE NO ACTION
);

CREATE TABLE [GuardianLegalEvidenceStudents] (
    [EvidenceId] int NOT NULL,
    [StudentId] int NOT NULL,
    CONSTRAINT [PK_GuardianLegalEvidenceStudents] PRIMARY KEY ([EvidenceId], [StudentId]),
    CONSTRAINT [FK_GuardianLegalEvidenceStudents_GuardianLegalEvidence_EvidenceId] FOREIGN KEY ([EvidenceId]) REFERENCES [GuardianLegalEvidence] ([Id]) ON DELETE CASCADE,
    CONSTRAINT [FK_GuardianLegalEvidenceStudents_Students_StudentId] FOREIGN KEY ([StudentId]) REFERENCES [Students] ([Id]) ON DELETE NO ACTION
);

UPDATE [StudentDocumentTypes] SET [IsRecommended] = CAST(0 AS bit), [ResponsibleDepartment] = NULL
WHERE [Id] = 1;
SELECT @@ROWCOUNT;


UPDATE [StudentDocumentTypes] SET [IsRecommended] = CAST(0 AS bit), [ResponsibleDepartment] = NULL
WHERE [Id] = 2;
SELECT @@ROWCOUNT;


UPDATE [StudentDocumentTypes] SET [IsRecommended] = CAST(0 AS bit), [ResponsibleDepartment] = NULL
WHERE [Id] = 3;
SELECT @@ROWCOUNT;


UPDATE [StudentDocumentTypes] SET [IsRecommended] = CAST(0 AS bit), [ResponsibleDepartment] = NULL
WHERE [Id] = 4;
SELECT @@ROWCOUNT;


UPDATE [StudentDocumentTypes] SET [IsRecommended] = CAST(0 AS bit), [ResponsibleDepartment] = NULL
WHERE [Id] = 5;
SELECT @@ROWCOUNT;


UPDATE [StudentDocumentTypes] SET [IsRecommended] = CAST(0 AS bit), [ResponsibleDepartment] = NULL
WHERE [Id] = 6;
SELECT @@ROWCOUNT;


UPDATE [StudentDocumentTypes] SET [IsRecommended] = CAST(0 AS bit), [ResponsibleDepartment] = NULL
WHERE [Id] = 7;
SELECT @@ROWCOUNT;


UPDATE [StudentDocumentTypes] SET [IsRecommended] = CAST(0 AS bit), [ResponsibleDepartment] = NULL
WHERE [Id] = 8;
SELECT @@ROWCOUNT;


CREATE INDEX [IX_Guardians_MergedIntoGuardianId] ON [Guardians] ([MergedIntoGuardianId]);

CREATE UNIQUE INDEX [IX_GuardianDuplicateProposals_GuardianAId_GuardianBId] ON [GuardianDuplicateProposals] ([GuardianAId], [GuardianBId]) WHERE [Status] = 1;

CREATE INDEX [IX_GuardianDuplicateProposals_GuardianBId] ON [GuardianDuplicateProposals] ([GuardianBId]);

CREATE INDEX [IX_GuardianDuplicateProposals_Status] ON [GuardianDuplicateProposals] ([Status]);

CREATE INDEX [IX_GuardianLegalEvidence_ExpiresOn] ON [GuardianLegalEvidence] ([ExpiresOn]);

CREATE INDEX [IX_GuardianLegalEvidence_GuardianId_Status] ON [GuardianLegalEvidence] ([GuardianId], [Status]);

CREATE INDEX [IX_GuardianLegalEvidenceStudents_StudentId] ON [GuardianLegalEvidenceStudents] ([StudentId]);

CREATE INDEX [IX_StudentDocumentFollowUps_FollowUpStatus_DueOn] ON [StudentDocumentFollowUps] ([FollowUpStatus], [DueOn]);

CREATE INDEX [IX_StudentDocumentFollowUps_ResponsibleStaffId] ON [StudentDocumentFollowUps] ([ResponsibleStaffId]);

CREATE UNIQUE INDEX [IX_StudentDocumentFollowUps_StudentId_TypeId] ON [StudentDocumentFollowUps] ([StudentId], [TypeId]);

CREATE INDEX [IX_StudentDocumentFollowUps_TypeId] ON [StudentDocumentFollowUps] ([TypeId]);

ALTER TABLE [Guardians] ADD CONSTRAINT [FK_Guardians_Guardians_MergedIntoGuardianId] FOREIGN KEY ([MergedIntoGuardianId]) REFERENCES [Guardians] ([Id]);

INSERT INTO [__EFMigrationsHistory] ([MigrationId], [ProductVersion])
VALUES (N'20261212232433_StudentAffairsGuardianship', N'9.0.20');

COMMIT;
GO

