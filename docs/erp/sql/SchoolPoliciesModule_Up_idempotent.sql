BEGIN TRANSACTION;
IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261217045129_SchoolPoliciesModule'
)
BEGIN
    CREATE TABLE [SchoolPolicyCategories] (
        [Id] int NOT NULL IDENTITY,
        [Name] nvarchar(80) NOT NULL,
        [CreatedAt] datetime2 NOT NULL,
        [UpdatedAt] datetime2 NOT NULL,
        CONSTRAINT [PK_SchoolPolicyCategories] PRIMARY KEY ([Id])
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261217045129_SchoolPoliciesModule'
)
BEGIN
    CREATE TABLE [SchoolPolicies] (
        [Id] int NOT NULL IDENTITY,
        [Reference] nvarchar(20) NOT NULL,
        [Title] nvarchar(200) NOT NULL,
        [CategoryId] int NOT NULL,
        [Summary] nvarchar(1000) NOT NULL,
        [Content] nvarchar(max) NOT NULL,
        [EffectiveDate] date NULL,
        [ReviewDate] date NULL,
        [Status] tinyint NOT NULL,
        [ResponsibleStaffId] int NULL,
        [Revision] int NOT NULL DEFAULT 1,
        [CreatedBy] nvarchar(150) NULL,
        [UpdatedBy] nvarchar(150) NULL,
        [PublishedAt] datetime2 NULL,
        [PublishedBy] nvarchar(150) NULL,
        [ArchivedAt] datetime2 NULL,
        [ArchivedBy] nvarchar(150) NULL,
        [RowVersion] rowversion NOT NULL,
        [CreatedAt] datetime2 NOT NULL,
        [UpdatedAt] datetime2 NOT NULL,
        CONSTRAINT [PK_SchoolPolicies] PRIMARY KEY ([Id]),
        CONSTRAINT [CK_SchoolPolicies_PublishedHasEffectiveDate] CHECK ([Status] <> 2 OR [EffectiveDate] IS NOT NULL),
        CONSTRAINT [CK_SchoolPolicies_ReviewAfterEffective] CHECK ([ReviewDate] IS NULL OR [EffectiveDate] IS NULL OR [ReviewDate] >= [EffectiveDate]),
        CONSTRAINT [CK_SchoolPolicies_Revision] CHECK ([Revision] >= 1),
        CONSTRAINT [CK_SchoolPolicies_Status] CHECK ([Status] BETWEEN 1 AND 3),
        CONSTRAINT [FK_SchoolPolicies_SchoolPolicyCategories_CategoryId] FOREIGN KEY ([CategoryId]) REFERENCES [SchoolPolicyCategories] ([Id]) ON DELETE NO ACTION,
        CONSTRAINT [FK_SchoolPolicies_StaffMembers_ResponsibleStaffId] FOREIGN KEY ([ResponsibleStaffId]) REFERENCES [StaffMembers] ([Id]) ON DELETE NO ACTION
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261217045129_SchoolPoliciesModule'
)
BEGIN
    CREATE TABLE [SchoolPolicyAttachments] (
        [Id] int NOT NULL IDENTITY,
        [PolicyId] int NOT NULL,
        [FileName] nvarchar(200) NOT NULL,
        [Extension] nvarchar(10) NOT NULL,
        [SizeBytes] bigint NOT NULL,
        [StoredName] char(32) NOT NULL,
        [Sha256] char(64) NOT NULL,
        [UploadedAt] datetime2 NOT NULL,
        [UploadedBy] nvarchar(150) NULL,
        [RemovedAt] datetime2 NULL,
        [RemovedBy] nvarchar(150) NULL,
        CONSTRAINT [PK_SchoolPolicyAttachments] PRIMARY KEY ([Id]),
        CONSTRAINT [CK_SchoolPolicyAttachments_Size] CHECK ([SizeBytes] > 0),
        CONSTRAINT [FK_SchoolPolicyAttachments_SchoolPolicies_PolicyId] FOREIGN KEY ([PolicyId]) REFERENCES [SchoolPolicies] ([Id]) ON DELETE NO ACTION
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261217045129_SchoolPoliciesModule'
)
BEGIN
    CREATE INDEX [IX_SchoolPolicies_CategoryId] ON [SchoolPolicies] ([CategoryId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261217045129_SchoolPoliciesModule'
)
BEGIN
    CREATE UNIQUE INDEX [IX_SchoolPolicies_Reference] ON [SchoolPolicies] ([Reference]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261217045129_SchoolPoliciesModule'
)
BEGIN
    CREATE INDEX [IX_SchoolPolicies_ResponsibleStaffId] ON [SchoolPolicies] ([ResponsibleStaffId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261217045129_SchoolPoliciesModule'
)
BEGIN
    CREATE INDEX [IX_SchoolPolicies_Status_CategoryId] ON [SchoolPolicies] ([Status], [CategoryId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261217045129_SchoolPoliciesModule'
)
BEGIN
    CREATE INDEX [IX_SchoolPolicies_UpdatedAt] ON [SchoolPolicies] ([UpdatedAt]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261217045129_SchoolPoliciesModule'
)
BEGIN
    CREATE INDEX [IX_SchoolPolicyAttachments_PolicyId_RemovedAt] ON [SchoolPolicyAttachments] ([PolicyId], [RemovedAt]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261217045129_SchoolPoliciesModule'
)
BEGIN
    CREATE UNIQUE INDEX [IX_SchoolPolicyAttachments_StoredName] ON [SchoolPolicyAttachments] ([StoredName]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261217045129_SchoolPoliciesModule'
)
BEGIN
    CREATE UNIQUE INDEX [IX_SchoolPolicyCategories_Name] ON [SchoolPolicyCategories] ([Name]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261217045129_SchoolPoliciesModule'
)
BEGIN
    INSERT INTO [__EFMigrationsHistory] ([MigrationId], [ProductVersion])
    VALUES (N'20261217045129_SchoolPoliciesModule', N'9.0.20');
END;

COMMIT;
GO

