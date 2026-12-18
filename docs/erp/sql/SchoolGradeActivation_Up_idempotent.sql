BEGIN TRANSACTION;
IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261217202211_SchoolGradeActivation'
)
BEGIN
    CREATE TABLE [SchoolGrades] (
        [Id] int NOT NULL IDENTITY,
        [Code] nvarchar(10) NOT NULL,
        [IsActive] bit NOT NULL,
        [ActivatedAt] datetime2 NULL,
        [ActivatedBy] nvarchar(150) NULL,
        [ActivatedByStaffId] int NULL,
        [CreatedAt] datetime2 NOT NULL,
        [UpdatedAt] datetime2 NOT NULL,
        CONSTRAINT [PK_SchoolGrades] PRIMARY KEY ([Id])
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261217202211_SchoolGradeActivation'
)
BEGIN
    IF EXISTS (SELECT * FROM [sys].[identity_columns] WHERE [name] IN (N'Id', N'ActivatedAt', N'ActivatedBy', N'ActivatedByStaffId', N'Code', N'CreatedAt', N'IsActive', N'UpdatedAt') AND [object_id] = OBJECT_ID(N'[SchoolGrades]'))
        SET IDENTITY_INSERT [SchoolGrades] ON;
    EXEC(N'INSERT INTO [SchoolGrades] ([Id], [ActivatedAt], [ActivatedBy], [ActivatedByStaffId], [Code], [CreatedAt], [IsActive], [UpdatedAt])
    VALUES (1, NULL, NULL, NULL, N''PREK'', ''2026-12-17T00:00:00.0000000Z'', CAST(1 AS bit), ''2026-12-17T00:00:00.0000000Z''),
    (2, NULL, NULL, NULL, N''KG1'', ''2026-12-17T00:00:00.0000000Z'', CAST(1 AS bit), ''2026-12-17T00:00:00.0000000Z''),
    (3, NULL, NULL, NULL, N''KG2'', ''2026-12-17T00:00:00.0000000Z'', CAST(1 AS bit), ''2026-12-17T00:00:00.0000000Z''),
    (4, NULL, NULL, NULL, N''G1'', ''2026-12-17T00:00:00.0000000Z'', CAST(1 AS bit), ''2026-12-17T00:00:00.0000000Z''),
    (5, NULL, NULL, NULL, N''G2'', ''2026-12-17T00:00:00.0000000Z'', CAST(1 AS bit), ''2026-12-17T00:00:00.0000000Z''),
    (6, NULL, NULL, NULL, N''G3'', ''2026-12-17T00:00:00.0000000Z'', CAST(1 AS bit), ''2026-12-17T00:00:00.0000000Z''),
    (7, NULL, NULL, NULL, N''G4'', ''2026-12-17T00:00:00.0000000Z'', CAST(1 AS bit), ''2026-12-17T00:00:00.0000000Z''),
    (8, NULL, NULL, NULL, N''G5'', ''2026-12-17T00:00:00.0000000Z'', CAST(1 AS bit), ''2026-12-17T00:00:00.0000000Z''),
    (9, NULL, NULL, NULL, N''G6'', ''2026-12-17T00:00:00.0000000Z'', CAST(1 AS bit), ''2026-12-17T00:00:00.0000000Z''),
    (10, NULL, NULL, NULL, N''G7'', ''2026-12-17T00:00:00.0000000Z'', CAST(1 AS bit), ''2026-12-17T00:00:00.0000000Z''),
    (11, NULL, NULL, NULL, N''G8'', ''2026-12-17T00:00:00.0000000Z'', CAST(1 AS bit), ''2026-12-17T00:00:00.0000000Z''),
    (12, NULL, NULL, NULL, N''G9'', ''2026-12-17T00:00:00.0000000Z'', CAST(1 AS bit), ''2026-12-17T00:00:00.0000000Z''),
    (13, NULL, NULL, NULL, N''G10'', ''2026-12-17T00:00:00.0000000Z'', CAST(1 AS bit), ''2026-12-17T00:00:00.0000000Z''),
    (14, NULL, NULL, NULL, N''G11'', ''2026-12-17T00:00:00.0000000Z'', CAST(0 AS bit), ''2026-12-17T00:00:00.0000000Z''),
    (15, NULL, NULL, NULL, N''G12'', ''2026-12-17T00:00:00.0000000Z'', CAST(0 AS bit), ''2026-12-17T00:00:00.0000000Z'')');
    IF EXISTS (SELECT * FROM [sys].[identity_columns] WHERE [name] IN (N'Id', N'ActivatedAt', N'ActivatedBy', N'ActivatedByStaffId', N'Code', N'CreatedAt', N'IsActive', N'UpdatedAt') AND [object_id] = OBJECT_ID(N'[SchoolGrades]'))
        SET IDENTITY_INSERT [SchoolGrades] OFF;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261217202211_SchoolGradeActivation'
)
BEGIN
    CREATE UNIQUE INDEX [IX_SchoolGrades_Code] ON [SchoolGrades] ([Code]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261217202211_SchoolGradeActivation'
)
BEGIN
    INSERT INTO [__EFMigrationsHistory] ([MigrationId], [ProductVersion])
    VALUES (N'20261217202211_SchoolGradeActivation', N'9.0.20');
END;

COMMIT;
GO

