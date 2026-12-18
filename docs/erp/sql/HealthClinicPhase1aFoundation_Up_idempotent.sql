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

COMMIT;
GO

