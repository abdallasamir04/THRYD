IF OBJECT_ID(N'[__EFMigrationsHistory]') IS NULL
BEGIN
    CREATE TABLE [__EFMigrationsHistory] (
        [MigrationId] nvarchar(150) NOT NULL,
        [ProductVersion] nvarchar(32) NOT NULL,
        CONSTRAINT [PK___EFMigrationsHistory] PRIMARY KEY ([MigrationId])
    );
END;
GO

BEGIN TRANSACTION;
IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261218040517_Baseline'
)
BEGIN
    CREATE TABLE [AcademicYears] (
        [Id] int NOT NULL IDENTITY,
        [Name] nvarchar(50) NOT NULL,
        [CreatedAt] datetime2 NOT NULL,
        [UpdatedAt] datetime2 NOT NULL,
        CONSTRAINT [PK_AcademicYears] PRIMARY KEY ([Id])
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261218040517_Baseline'
)
BEGIN
    CREATE TABLE [AccountAuditEvents] (
        [Id] int NOT NULL IDENTITY,
        [At] datetime2 NOT NULL,
        [Action] int NOT NULL,
        [ActorUserId] nvarchar(450) NULL,
        [ActorName] nvarchar(300) NULL,
        [TargetUserId] nvarchar(450) NULL,
        [TargetStaffMemberId] int NULL,
        [TargetStudentId] int NULL,
        [TargetName] nvarchar(300) NULL,
        [OldValue] nvarchar(300) NULL,
        [NewValue] nvarchar(300) NULL,
        [Detail] nvarchar(300) NULL,
        [IpAddress] nvarchar(64) NULL,
        CONSTRAINT [PK_AccountAuditEvents] PRIMARY KEY ([Id]),
        CONSTRAINT [CK_AccountAuditEvents_Action] CHECK ([Action] BETWEEN 1 AND 17)
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261218040517_Baseline'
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
    WHERE [MigrationId] = N'20261218040517_Baseline'
)
BEGIN
    CREATE TABLE [AppSettings] (
        [Key] nvarchar(100) NOT NULL,
        [Value] nvarchar(500) NULL,
        [UpdatedAt] datetime2 NOT NULL,
        CONSTRAINT [PK_AppSettings] PRIMARY KEY ([Key])
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261218040517_Baseline'
)
BEGIN
    CREATE TABLE [AspNetRoles] (
        [Id] nvarchar(450) NOT NULL,
        [Name] nvarchar(256) NULL,
        [NormalizedName] nvarchar(256) NULL,
        [ConcurrencyStamp] nvarchar(max) NULL,
        CONSTRAINT [PK_AspNetRoles] PRIMARY KEY ([Id])
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261218040517_Baseline'
)
BEGIN
    CREATE TABLE [Classes] (
        [Id] int NOT NULL IDENTITY,
        [Name] nvarchar(50) NOT NULL,
        [NormalizedName] nvarchar(50) NOT NULL,
        [SortOrder] int NOT NULL,
        [Capacity] int NOT NULL DEFAULT 22,
        [IsActive] bit NOT NULL DEFAULT CAST(1 AS bit),
        [CreatedAt] datetime2 NOT NULL,
        [UpdatedAt] datetime2 NOT NULL,
        CONSTRAINT [PK_Classes] PRIMARY KEY ([Id])
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261218040517_Baseline'
)
BEGIN
    CREATE TABLE [ClearanceDepartments] (
        [Id] int NOT NULL IDENTITY,
        [Name] nvarchar(100) NOT NULL,
        [Description] nvarchar(300) NULL,
        [BlocksApproval] bit NOT NULL,
        [SortOrder] int NOT NULL,
        [IsActive] bit NOT NULL,
        [CreatedAt] datetime2 NOT NULL,
        [UpdatedAt] datetime2 NOT NULL,
        CONSTRAINT [PK_ClearanceDepartments] PRIMARY KEY ([Id])
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261218040517_Baseline'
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
    WHERE [MigrationId] = N'20261218040517_Baseline'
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
    WHERE [MigrationId] = N'20261218040517_Baseline'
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
    WHERE [MigrationId] = N'20261218040517_Baseline'
)
BEGIN
    CREATE TABLE [ClinicMedicines] (
        [Id] int NOT NULL IDENTITY,
        [Name] nvarchar(100) NOT NULL,
        [Strength] nvarchar(50) NULL,
        [Form] nvarchar(50) NOT NULL,
        [Route] nvarchar(50) NULL,
        [AllergyClass] nvarchar(50) NULL,
        [IsControlled] bit NOT NULL,
        [IsActive] bit NOT NULL,
        [Note] nvarchar(300) NULL,
        [BrandName] nvarchar(100) NULL,
        [ActiveIngredient] nvarchar(100) NULL,
        [Category] tinyint NULL,
        [Storage] tinyint NULL,
        [IsAntibiotic] bit NOT NULL,
        [DoseUnit] nvarchar(20) NULL,
        [MaxSingleDose] decimal(10,3) NULL,
        [MaxDailyDose] decimal(10,3) NULL,
        [MinIntervalMinutes] int NULL,
        [MinimumStock] decimal(12,3) NULL,
        [CreatedBy] nvarchar(150) NULL,
        [UpdatedBy] nvarchar(150) NULL,
        [CreatedAt] datetime2 NOT NULL,
        [UpdatedAt] datetime2 NOT NULL,
        CONSTRAINT [PK_ClinicMedicines] PRIMARY KEY ([Id]),
        CONSTRAINT [CK_ClinicMedicines_Category] CHECK ([Category] IS NULL OR [Category] BETWEEN 1 AND 9 OR [Category] = 99),
        CONSTRAINT [CK_ClinicMedicines_Interval] CHECK ([MinIntervalMinutes] IS NULL OR [MinIntervalMinutes] BETWEEN 1 AND 10080),
        CONSTRAINT [CK_ClinicMedicines_Limits] CHECK (([MaxSingleDose] IS NULL OR [MaxSingleDose] > 0) AND ([MaxDailyDose] IS NULL OR [MaxDailyDose] > 0)),
        CONSTRAINT [CK_ClinicMedicines_LimitUnit] CHECK (([MaxSingleDose] IS NULL AND [MaxDailyDose] IS NULL) OR [DoseUnit] IS NOT NULL),
        CONSTRAINT [CK_ClinicMedicines_MinStock] CHECK ([MinimumStock] IS NULL OR [MinimumStock] >= 0)
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261218040517_Baseline'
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
    WHERE [MigrationId] = N'20261218040517_Baseline'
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
    WHERE [MigrationId] = N'20261218040517_Baseline'
)
BEGIN
    CREATE TABLE [CredentialExports] (
        [Id] varchar(32) NOT NULL,
        [Kind] tinyint NOT NULL,
        [Status] tinyint NOT NULL,
        [FileName] nvarchar(120) NOT NULL,
        [CreatedByUserId] nvarchar(450) NOT NULL,
        [CreatedByName] nvarchar(150) NULL,
        [CreatedAt] datetime2 NOT NULL,
        [CredentialCount] int NOT NULL,
        [DownloadCount] int NOT NULL,
        [LastDownloadedAt] datetime2 NULL,
        [DeletedAt] datetime2 NULL,
        [DeletedByUserId] nvarchar(450) NULL,
        [DeletedByName] nvarchar(150) NULL,
        CONSTRAINT [PK_CredentialExports] PRIMARY KEY ([Id]),
        CONSTRAINT [CK_CredentialExports_Kind] CHECK ([Kind] BETWEEN 1 AND 4),
        CONSTRAINT [CK_CredentialExports_Status] CHECK ([Status] BETWEEN 1 AND 4)
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261218040517_Baseline'
)
BEGIN
    CREATE TABLE [Departments] (
        [Id] int NOT NULL IDENTITY,
        [Name] nvarchar(100) NOT NULL,
        [NormalizedName] nvarchar(100) NOT NULL,
        [Description] nvarchar(500) NULL,
        [Subcategories] nvarchar(200) NULL,
        [SubcategoryLabel] nvarchar(50) NULL,
        [SubjectLabel] nvarchar(50) NULL,
        [SortOrder] int NOT NULL,
        CONSTRAINT [PK_Departments] PRIMARY KEY ([Id])
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261218040517_Baseline'
)
BEGIN
    CREATE TABLE [DutyAudits] (
        [Id] bigint NOT NULL IDENTITY,
        [DutyAssignmentId] int NOT NULL,
        [DutyType] int NOT NULL,
        [Component] int NOT NULL,
        [DutyDate] date NOT NULL,
        [Description] nvarchar(300) NOT NULL,
        [Action] int NOT NULL,
        [StatusAfter] int NOT NULL,
        [Summary] nvarchar(500) NOT NULL,
        [ChangedAt] datetime2 NOT NULL,
        [ChangedBy] nvarchar(150) NULL,
        CONSTRAINT [PK_DutyAudits] PRIMARY KEY ([Id])
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261218040517_Baseline'
)
BEGIN
    CREATE TABLE [DutyCoverageReports] (
        [Id] int NOT NULL IDENTITY,
        [DutyDate] date NOT NULL,
        [Component] int NOT NULL,
        [DutyAssignmentId] int NULL,
        [Area] nvarchar(150) NOT NULL,
        [Reason] int NOT NULL,
        [Notes] nvarchar(1000) NULL,
        [SupersedesId] int NULL,
        [Withdrawn] bit NOT NULL,
        [RecordedAt] datetime2 NOT NULL,
        [RecordedBy] nvarchar(150) NULL,
        CONSTRAINT [PK_DutyCoverageReports] PRIMARY KEY ([Id])
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261218040517_Baseline'
)
BEGIN
    CREATE TABLE [DutyMainDuties] (
        [Id] int NOT NULL,
        [Name] nvarchar(100) NOT NULL,
        [Slug] nvarchar(60) NOT NULL,
        [Summary] nvarchar(300) NOT NULL,
        [Icon] nvarchar(40) NOT NULL,
        [SortOrder] int NOT NULL,
        [CreatedAt] datetime2 NOT NULL,
        [CreatedBy] nvarchar(150) NULL,
        CONSTRAINT [PK_DutyMainDuties] PRIMARY KEY ([Id])
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261218040517_Baseline'
)
BEGIN
    CREATE TABLE [DutyMainSchedules] (
        [Id] int NOT NULL IDENTITY,
        [DutyType] int NOT NULL,
        [EffectiveFrom] date NOT NULL,
        [StartTime] time NOT NULL,
        [EndTime] time NOT NULL,
        [DayMask] int NOT NULL,
        [CreatedAt] datetime2 NOT NULL,
        [CreatedBy] nvarchar(150) NULL,
        CONSTRAINT [PK_DutyMainSchedules] PRIMARY KEY ([Id]),
        CONSTRAINT [CK_DutyMainSchedules_Times] CHECK ([EndTime] > [StartTime])
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261218040517_Baseline'
)
BEGIN
    CREATE TABLE [DutySections] (
        [Id] int NOT NULL,
        [DutyType] int NOT NULL,
        [Name] nvarchar(100) NOT NULL,
        [Slug] nvarchar(60) NOT NULL,
        [Summary] nvarchar(300) NOT NULL,
        [Icon] nvarchar(40) NOT NULL,
        [HasClasses] bit NOT NULL,
        [DetailsPending] bit NOT NULL,
        [Grades] nvarchar(80) NULL,
        [SortOrder] int NOT NULL,
        [RetiredOn] date NULL,
        [CreatedAt] datetime2 NOT NULL,
        [CreatedBy] nvarchar(150) NULL,
        CONSTRAINT [PK_DutySections] PRIMARY KEY ([Id])
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261218040517_Baseline'
)
BEGIN
    CREATE TABLE [FloorAuditItems] (
        [Id] int NOT NULL IDENTITY,
        [Name] nvarchar(100) NOT NULL,
        [NormalizedName] nvarchar(100) NOT NULL,
        [Description] nvarchar(300) NULL,
        [AppliesTo] int NOT NULL,
        [ResponseType] int NOT NULL,
        [IsRequired] bit NOT NULL,
        [IsActive] bit NOT NULL,
        [IsDefault] bit NOT NULL,
        [SortOrder] int NOT NULL,
        [CreatedBy] nvarchar(150) NULL,
        [UpdatedBy] nvarchar(150) NULL,
        [CreatedAt] datetime2 NOT NULL,
        [UpdatedAt] datetime2 NOT NULL,
        CONSTRAINT [PK_FloorAuditItems] PRIMARY KEY ([Id])
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261218040517_Baseline'
)
BEGIN
    CREATE TABLE [FloorAuditLog] (
        [Id] int NOT NULL IDENTITY,
        [Entity] nvarchar(40) NOT NULL,
        [EntityId] int NULL,
        [FloorId] int NULL,
        [Action] nvarchar(40) NOT NULL,
        [Text] nvarchar(2000) NOT NULL,
        [At] datetime2 NOT NULL,
        [ByStaffId] int NULL,
        [By] nvarchar(150) NULL,
        CONSTRAINT [PK_FloorAuditLog] PRIMARY KEY ([Id])
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261218040517_Baseline'
)
BEGIN
    CREATE TABLE [Guardians] (
        [Id] int NOT NULL IDENTITY,
        [FullName] nvarchar(150) NOT NULL,
        [FullNameAr] nvarchar(150) NULL,
        [Phone] nvarchar(30) NOT NULL,
        [NormalizedPhone] nvarchar(30) NOT NULL,
        [Phone2] nvarchar(30) NULL,
        [Email] nvarchar(150) NULL,
        [NationalId] nvarchar(20) NULL,
        [PassportNumber] nvarchar(20) NULL,
        [Occupation] nvarchar(100) NULL,
        [Address] nvarchar(300) NULL,
        [Notes] nvarchar(500) NULL,
        [ArchivedAt] datetime2 NULL,
        [MergedIntoGuardianId] int NULL,
        [MergedAt] datetime2 NULL,
        [MergedBy] nvarchar(150) NULL,
        [CreatedBy] nvarchar(150) NULL,
        [UpdatedBy] nvarchar(150) NULL,
        [CreatedAt] datetime2 NOT NULL,
        [UpdatedAt] datetime2 NOT NULL,
        [RowVersion] rowversion NOT NULL,
        CONSTRAINT [PK_Guardians] PRIMARY KEY ([Id]),
        CONSTRAINT [FK_Guardians_Guardians_MergedIntoGuardianId] FOREIGN KEY ([MergedIntoGuardianId]) REFERENCES [Guardians] ([Id])
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261218040517_Baseline'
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
    WHERE [MigrationId] = N'20261218040517_Baseline'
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
    WHERE [MigrationId] = N'20261218040517_Baseline'
)
BEGIN
    CREATE TABLE [ManagementCustomPositions] (
        [Id] int NOT NULL IDENTITY,
        [Title] nvarchar(100) NOT NULL,
        [NormalizedTitle] nvarchar(100) NOT NULL,
        [CreatedAt] datetime2 NOT NULL,
        [CreatedBy] nvarchar(150) NULL,
        CONSTRAINT [PK_ManagementCustomPositions] PRIMARY KEY ([Id])
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261218040517_Baseline'
)
BEGIN
    CREATE TABLE [ModuleActivities] (
        [Id] bigint NOT NULL IDENTITY,
        [Module] tinyint NOT NULL,
        [RecordType] nvarchar(50) NOT NULL,
        [RecordId] int NOT NULL,
        [Action] nvarchar(60) NOT NULL,
        [Summary] nvarchar(500) NULL,
        [Actor] nvarchar(150) NULL,
        [ActorStaffId] int NULL,
        [At] datetime2 NOT NULL,
        CONSTRAINT [PK_ModuleActivities] PRIMARY KEY ([Id])
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261218040517_Baseline'
)
BEGIN
    CREATE TABLE [OrgTiers] (
        [Id] int NOT NULL IDENTITY,
        [SourceKey] varchar(60) NULL,
        [Name] nvarchar(120) NOT NULL,
        [NormalizedName] nvarchar(120) NOT NULL,
        [Description] nvarchar(500) NULL,
        [Section] int NOT NULL,
        [SortOrder] int NOT NULL,
        [IsActive] bit NOT NULL,
        [CreatedAt] datetime2 NOT NULL,
        [UpdatedAt] datetime2 NOT NULL,
        CONSTRAINT [PK_OrgTiers] PRIMARY KEY ([Id]),
        CONSTRAINT [CK_OrgTiers_Section] CHECK ([Section] BETWEEN 1 AND 3)
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261218040517_Baseline'
)
BEGIN
    CREATE TABLE [SchoolFloors] (
        [Id] int NOT NULL IDENTITY,
        [Name] nvarchar(50) NOT NULL,
        [NormalizedName] nvarchar(50) NOT NULL,
        [SortOrder] int NOT NULL,
        [GradeRange] nvarchar(60) NULL,
        [IsActive] bit NOT NULL,
        [CreatedBy] nvarchar(150) NULL,
        [UpdatedBy] nvarchar(150) NULL,
        [CreatedAt] datetime2 NOT NULL,
        [UpdatedAt] datetime2 NOT NULL,
        CONSTRAINT [PK_SchoolFloors] PRIMARY KEY ([Id])
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261218040517_Baseline'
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
    WHERE [MigrationId] = N'20261218040517_Baseline'
)
BEGIN
    CREATE TABLE [SchoolHolidays] (
        [Id] int NOT NULL IDENTITY,
        [Name] nvarchar(100) NOT NULL,
        [StartDate] date NOT NULL,
        [EndDate] date NOT NULL,
        [CreatedBy] nvarchar(150) NULL,
        [CreatedAt] datetime2 NOT NULL,
        [UpdatedAt] datetime2 NOT NULL,
        CONSTRAINT [PK_SchoolHolidays] PRIMARY KEY ([Id]),
        CONSTRAINT [CK_SchoolHolidays_Range] CHECK ([EndDate] >= [StartDate])
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261218040517_Baseline'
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
    WHERE [MigrationId] = N'20261218040517_Baseline'
)
BEGIN
    CREATE TABLE [SensitiveAccessLogs] (
        [Id] bigint NOT NULL IDENTITY,
        [Module] tinyint NOT NULL,
        [RecordType] nvarchar(50) NOT NULL,
        [RecordId] int NOT NULL,
        [Section] nvarchar(60) NOT NULL,
        [Actor] nvarchar(150) NULL,
        [ActorStaffId] int NULL,
        [IpAddress] nvarchar(45) NULL,
        [At] datetime2 NOT NULL,
        [Action] tinyint NULL,
        [SubjectStudentId] int NULL,
        [Reason] nvarchar(300) NULL,
        [BreakGlassSessionId] int NULL,
        CONSTRAINT [PK_SensitiveAccessLogs] PRIMARY KEY ([Id]),
        CONSTRAINT [CK_SensitiveAccessLogs_Action] CHECK ([Action] IS NULL OR [Action] BETWEEN 1 AND 6)
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261218040517_Baseline'
)
BEGIN
    CREATE TABLE [SerialCounters] (
        [SeriesKey] nvarchar(20) NOT NULL,
        [Year] int NOT NULL,
        [NextValue] int NOT NULL,
        CONSTRAINT [PK_SerialCounters] PRIMARY KEY ([SeriesKey], [Year])
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261218040517_Baseline'
)
BEGIN
    CREATE TABLE [StaffDocumentTypes] (
        [Id] int NOT NULL IDENTITY,
        [Name] nvarchar(100) NOT NULL,
        [Description] nvarchar(300) NULL,
        [IsRequired] bit NOT NULL,
        [Audience] int NOT NULL,
        [TracksExpiry] bit NOT NULL,
        [SortOrder] int NOT NULL,
        [IsActive] bit NOT NULL DEFAULT CAST(1 AS bit),
        [UpdatedBy] nvarchar(150) NULL,
        [CreatedAt] datetime2 NOT NULL,
        [UpdatedAt] datetime2 NOT NULL,
        CONSTRAINT [PK_StaffDocumentTypes] PRIMARY KEY ([Id]),
        CONSTRAINT [CK_StaffDocumentTypes_Approved] CHECK ([Id] BETWEEN 1 AND 9),
        CONSTRAINT [CK_StaffDocumentTypes_Audience] CHECK ([Audience] BETWEEN 0 AND 3)
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261218040517_Baseline'
)
BEGIN
    CREATE TABLE [StudentDocumentTypes] (
        [Id] int NOT NULL IDENTITY,
        [Name] nvarchar(100) NOT NULL,
        [Description] nvarchar(300) NULL,
        [IsRequired] bit NOT NULL,
        [RequiredForAdmission] bit NOT NULL,
        [IsRecommended] bit NOT NULL,
        [ResponsibleDepartment] nvarchar(100) NULL,
        [TracksExpiry] bit NOT NULL,
        [SortOrder] int NOT NULL,
        [IsActive] bit NOT NULL,
        [Applicability] tinyint NOT NULL DEFAULT CAST(1 AS tinyint),
        [ApplicabilityNote] nvarchar(300) NULL,
        [RecordsComputerIssued] bit NOT NULL,
        [IsHealthDocument] bit NULL,
        [CreatedAt] datetime2 NOT NULL,
        [UpdatedAt] datetime2 NOT NULL,
        CONSTRAINT [PK_StudentDocumentTypes] PRIMARY KEY ([Id]),
        CONSTRAINT [CK_StudentDocumentTypes_Applicability] CHECK ([Applicability] BETWEEN 1 AND 4)
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261218040517_Baseline'
)
BEGIN
    CREATE TABLE [AcademicQuarters] (
        [Id] int NOT NULL IDENTITY,
        [AcademicYearId] int NOT NULL,
        [Number] int NOT NULL,
        [Name] nvarchar(50) NOT NULL,
        [StartDate] date NULL,
        [EndDate] date NULL,
        [CalendarStartDate] date NULL,
        [CalendarEndDate] date NULL,
        CONSTRAINT [PK_AcademicQuarters] PRIMARY KEY ([Id]),
        CONSTRAINT [CK_AcademicQuarters_CalendarDates] CHECK (([CalendarStartDate] IS NULL AND [CalendarEndDate] IS NULL) OR ([CalendarStartDate] IS NOT NULL AND [CalendarEndDate] IS NOT NULL AND [CalendarEndDate] >= [CalendarStartDate])),
        CONSTRAINT [CK_AcademicQuarters_Dates] CHECK (([StartDate] IS NULL AND [EndDate] IS NULL) OR ([StartDate] IS NOT NULL AND [EndDate] IS NOT NULL AND [EndDate] >= [StartDate])),
        CONSTRAINT [CK_AcademicQuarters_Number] CHECK ([Number] BETWEEN 1 AND 4),
        CONSTRAINT [FK_AcademicQuarters_AcademicYears_AcademicYearId] FOREIGN KEY ([AcademicYearId]) REFERENCES [AcademicYears] ([Id]) ON DELETE CASCADE
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261218040517_Baseline'
)
BEGIN
    CREATE TABLE [AdmissionPeriods] (
        [Id] int NOT NULL IDENTITY,
        [AcademicYearId] int NOT NULL,
        [Name] nvarchar(100) NOT NULL,
        [OpensOn] date NOT NULL,
        [ClosesOn] date NOT NULL,
        [IsActive] bit NOT NULL,
        [Notes] nvarchar(500) NULL,
        [CreatedAt] datetime2 NOT NULL,
        [UpdatedAt] datetime2 NOT NULL,
        CONSTRAINT [PK_AdmissionPeriods] PRIMARY KEY ([Id]),
        CONSTRAINT [CK_AdmissionPeriods_Dates] CHECK ([ClosesOn] >= [OpensOn]),
        CONSTRAINT [FK_AdmissionPeriods_AcademicYears_AcademicYearId] FOREIGN KEY ([AcademicYearId]) REFERENCES [AcademicYears] ([Id]) ON DELETE NO ACTION
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261218040517_Baseline'
)
BEGIN
    CREATE TABLE [PtcEvents] (
        [Id] int NOT NULL IDENTITY,
        [Title] nvarchar(200) NOT NULL,
        [Description] nvarchar(1000) NULL,
        [AcademicYearId] int NOT NULL,
        [StartDate] date NOT NULL,
        [EndDate] date NOT NULL,
        [Status] int NOT NULL,
        [PublicToken] varchar(32) NULL,
        [CreatedBy] nvarchar(150) NULL,
        [UpdatedBy] nvarchar(150) NULL,
        [CreatedAt] datetime2 NOT NULL,
        [UpdatedAt] datetime2 NOT NULL,
        CONSTRAINT [PK_PtcEvents] PRIMARY KEY ([Id]),
        CONSTRAINT [CK_PtcEvents_Dates] CHECK ([EndDate] >= [StartDate]),
        CONSTRAINT [CK_PtcEvents_Status] CHECK ([Status] BETWEEN 1 AND 4),
        CONSTRAINT [FK_PtcEvents_AcademicYears_AcademicYearId] FOREIGN KEY ([AcademicYearId]) REFERENCES [AcademicYears] ([Id]) ON DELETE NO ACTION
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261218040517_Baseline'
)
BEGIN
    CREATE TABLE [SchoolCalendarEvents] (
        [Id] int NOT NULL IDENTITY,
        [AcademicYearId] int NOT NULL,
        [Title] nvarchar(300) NOT NULL,
        [StartDate] date NULL,
        [EndDate] date NULL,
        [DateLabel] nvarchar(30) NULL,
        [ListMonth] date NOT NULL,
        [Color] int NOT NULL,
        [AccentText] nvarchar(100) NULL,
        [NeedsConfirmation] bit NOT NULL,
        [Notes] nvarchar(1000) NULL,
        [SortOrder] int NOT NULL,
        [IsHidden] bit NOT NULL,
        [HiddenFromStudents] bit NOT NULL DEFAULT CAST(0 AS bit),
        [CreatedAt] datetime2 NOT NULL,
        [UpdatedAt] datetime2 NOT NULL,
        CONSTRAINT [PK_SchoolCalendarEvents] PRIMARY KEY ([Id]),
        CONSTRAINT [CK_SchoolCalendarEvents_Color] CHECK ([Color] BETWEEN 0 AND 9),
        CONSTRAINT [CK_SchoolCalendarEvents_Dates] CHECK ([EndDate] IS NULL OR ([StartDate] IS NOT NULL AND [EndDate] >= [StartDate])),
        CONSTRAINT [FK_SchoolCalendarEvents_AcademicYears_AcademicYearId] FOREIGN KEY ([AcademicYearId]) REFERENCES [AcademicYears] ([Id]) ON DELETE CASCADE
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261218040517_Baseline'
)
BEGIN
    CREATE TABLE [SchoolCalendarMarks] (
        [Id] int NOT NULL IDENTITY,
        [AcademicYearId] int NOT NULL,
        [Date] date NOT NULL,
        [Color] int NOT NULL,
        CONSTRAINT [PK_SchoolCalendarMarks] PRIMARY KEY ([Id]),
        CONSTRAINT [CK_SchoolCalendarMarks_Color] CHECK ([Color] BETWEEN 1 AND 9),
        CONSTRAINT [FK_SchoolCalendarMarks_AcademicYears_AcademicYearId] FOREIGN KEY ([AcademicYearId]) REFERENCES [AcademicYears] ([Id]) ON DELETE CASCADE
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261218040517_Baseline'
)
BEGIN
    CREATE TABLE [AspNetRoleClaims] (
        [Id] int NOT NULL IDENTITY,
        [RoleId] nvarchar(450) NOT NULL,
        [ClaimType] nvarchar(max) NULL,
        [ClaimValue] nvarchar(max) NULL,
        CONSTRAINT [PK_AspNetRoleClaims] PRIMARY KEY ([Id]),
        CONSTRAINT [FK_AspNetRoleClaims_AspNetRoles_RoleId] FOREIGN KEY ([RoleId]) REFERENCES [AspNetRoles] ([Id]) ON DELETE CASCADE
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261218040517_Baseline'
)
BEGIN
    CREATE TABLE [Students] (
        [Id] int NOT NULL IDENTITY,
        [FullName] nvarchar(150) NOT NULL,
        [NormalizedName] nvarchar(150) NOT NULL,
        [SchoolClassId] int NOT NULL,
        [NameMarker] nvarchar(8) NULL,
        [HighlightColor] varchar(7) NULL,
        [NameColor] varchar(7) NULL,
        [ListNumber] int NULL,
        [Religion] nvarchar(10) NULL,
        [SecondLanguage] nvarchar(20) NULL,
        [BirthDate] date NULL,
        [AdmissionApplicationDate] date NULL,
        [DismissalMethod] int NULL,
        [ParentContactNumber] varchar(30) NULL,
        [StudentNumber] nvarchar(30) NULL,
        [Status] tinyint NOT NULL DEFAULT CAST(1 AS tinyint),
        [CreatedAt] datetime2 NOT NULL,
        [UpdatedAt] datetime2 NOT NULL,
        CONSTRAINT [PK_Students] PRIMARY KEY ([Id]),
        CONSTRAINT [CK_Students_ApplicationAfterBirth] CHECK ([BirthDate] IS NULL OR [AdmissionApplicationDate] IS NULL OR [AdmissionApplicationDate] >= [BirthDate]),
        CONSTRAINT [CK_Students_DismissalMethod] CHECK ([DismissalMethod] IS NULL OR [DismissalMethod] BETWEEN 1 AND 2),
        CONSTRAINT [CK_Students_HighlightColor] CHECK ([HighlightColor] IS NULL OR [HighlightColor] LIKE '#[0-9A-F][0-9A-F][0-9A-F][0-9A-F][0-9A-F][0-9A-F]'),
        CONSTRAINT [CK_Students_NameColor] CHECK ([NameColor] IS NULL OR [NameColor] LIKE '#[0-9A-F][0-9A-F][0-9A-F][0-9A-F][0-9A-F][0-9A-F]'),
        CONSTRAINT [CK_Students_Status] CHECK ([Status] BETWEEN 1 AND 5),
        CONSTRAINT [FK_Students_Classes_SchoolClassId] FOREIGN KEY ([SchoolClassId]) REFERENCES [Classes] ([Id]) ON DELETE NO ACTION
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261218040517_Baseline'
)
BEGIN
    CREATE TABLE [TimeSlots] (
        [Id] int NOT NULL IDENTITY,
        [Number] int NOT NULL,
        [Name] nvarchar(50) NULL,
        [StartTime] time NULL,
        [EndTime] time NULL,
        [IsActive] bit NOT NULL DEFAULT CAST(1 AS bit),
        [SchoolClassId] int NULL,
        [ReplacesTimeSlotId] int NULL,
        [DayMask] int NOT NULL DEFAULT 0,
        [ArchivedAt] datetime2 NULL,
        [UpdatedBy] nvarchar(150) NULL,
        [UpdatedAt] datetime2 NOT NULL,
        CONSTRAINT [PK_TimeSlots] PRIMARY KEY ([Id]),
        CONSTRAINT [CK_TimeSlots_DayMask] CHECK ([DayMask] BETWEEN 0 AND 127),
        CONSTRAINT [CK_TimeSlots_Number] CHECK ([Number] BETWEEN 1 AND 999),
        CONSTRAINT [CK_TimeSlots_ReplacesNeedsClass] CHECK ([ReplacesTimeSlotId] IS NULL OR [SchoolClassId] IS NOT NULL),
        CONSTRAINT [CK_TimeSlots_Times] CHECK (([StartTime] IS NULL AND [EndTime] IS NULL) OR ([StartTime] IS NOT NULL AND [EndTime] IS NOT NULL AND [EndTime] > [StartTime])),
        CONSTRAINT [FK_TimeSlots_Classes_SchoolClassId] FOREIGN KEY ([SchoolClassId]) REFERENCES [Classes] ([Id]) ON DELETE CASCADE,
        CONSTRAINT [FK_TimeSlots_TimeSlots_ReplacesTimeSlotId] FOREIGN KEY ([ReplacesTimeSlotId]) REFERENCES [TimeSlots] ([Id])
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261218040517_Baseline'
)
BEGIN
    CREATE TABLE [TimetableImports] (
        [Id] int NOT NULL IDENTITY,
        [SchoolClassId] int NOT NULL,
        [AcademicYearId] int NULL,
        [FileName] nvarchar(260) NOT NULL,
        [SheetName] nvarchar(100) NULL,
        [Days] int NOT NULL,
        [Periods] int NOT NULL,
        [SubjectAssignments] int NOT NULL,
        [TeacherAssignments] int NOT NULL,
        [UnassignedTeachers] int NOT NULL,
        [Breaks] int NOT NULL,
        [Warnings] int NOT NULL,
        [ReplacedLessons] int NOT NULL,
        [Details] nvarchar(max) NULL,
        [ImportedBy] nvarchar(150) NULL,
        [ImportedAt] datetime2 NOT NULL,
        CONSTRAINT [PK_TimetableImports] PRIMARY KEY ([Id]),
        CONSTRAINT [FK_TimetableImports_AcademicYears_AcademicYearId] FOREIGN KEY ([AcademicYearId]) REFERENCES [AcademicYears] ([Id]) ON DELETE NO ACTION,
        CONSTRAINT [FK_TimetableImports_Classes_SchoolClassId] FOREIGN KEY ([SchoolClassId]) REFERENCES [Classes] ([Id]) ON DELETE NO ACTION
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261218040517_Baseline'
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
    WHERE [MigrationId] = N'20261218040517_Baseline'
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
        [MedicineId] int NULL,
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
        CONSTRAINT [CK_StandingOrders_Validity] CHECK ([ValidUntil] >= [ValidFrom]),
        CONSTRAINT [FK_StandingOrders_ClinicMedicines_MedicineId] FOREIGN KEY ([MedicineId]) REFERENCES [ClinicMedicines] ([Id])
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261218040517_Baseline'
)
BEGIN
    CREATE TABLE [Activities] (
        [Id] int NOT NULL IDENTITY,
        [Name] nvarchar(100) NOT NULL,
        [NormalizedName] nvarchar(100) NOT NULL,
        [Description] nvarchar(300) NOT NULL,
        [Category] nvarchar(60) NULL,
        [Icon] nvarchar(40) NOT NULL,
        [Color] nvarchar(20) NOT NULL,
        [DepartmentId] int NULL,
        [Location] nvarchar(120) NULL,
        [IsActive] bit NOT NULL DEFAULT CAST(1 AS bit),
        [CreatedBy] nvarchar(150) NULL,
        [UpdatedBy] nvarchar(150) NULL,
        [CreatedAt] datetime2 NOT NULL,
        [UpdatedAt] datetime2 NOT NULL,
        CONSTRAINT [PK_Activities] PRIMARY KEY ([Id]),
        CONSTRAINT [FK_Activities_Departments_DepartmentId] FOREIGN KEY ([DepartmentId]) REFERENCES [Departments] ([Id]) ON DELETE NO ACTION
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261218040517_Baseline'
)
BEGIN
    CREATE TABLE [DepartmentSubcategories] (
        [Id] int NOT NULL IDENTITY,
        [DepartmentId] int NOT NULL,
        [ParentId] int NULL,
        [Name] nvarchar(50) NOT NULL,
        [NormalizedName] nvarchar(50) NOT NULL,
        [IsActive] bit NOT NULL DEFAULT CAST(1 AS bit),
        [SortOrder] int NOT NULL,
        [CreatedAt] datetime2 NOT NULL,
        [UpdatedAt] datetime2 NOT NULL,
        CONSTRAINT [PK_DepartmentSubcategories] PRIMARY KEY ([Id]),
        CONSTRAINT [FK_DepartmentSubcategories_DepartmentSubcategories_ParentId] FOREIGN KEY ([ParentId]) REFERENCES [DepartmentSubcategories] ([Id]) ON DELETE NO ACTION,
        CONSTRAINT [FK_DepartmentSubcategories_Departments_DepartmentId] FOREIGN KEY ([DepartmentId]) REFERENCES [Departments] ([Id]) ON DELETE CASCADE
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261218040517_Baseline'
)
BEGIN
    CREATE TABLE [DutySectionSchedules] (
        [Id] int NOT NULL IDENTITY,
        [DutySectionId] int NOT NULL,
        [EffectiveFrom] date NOT NULL,
        [StartTime] time NOT NULL,
        [EndTime] time NOT NULL,
        [DayMask] int NOT NULL,
        [IsRequired] bit NOT NULL,
        [DepartmentId] int NULL,
        [CreatedAt] datetime2 NOT NULL,
        [CreatedBy] nvarchar(150) NULL,
        CONSTRAINT [PK_DutySectionSchedules] PRIMARY KEY ([Id]),
        CONSTRAINT [CK_DutySectionSchedules_Times] CHECK ([EndTime] > [StartTime]),
        CONSTRAINT [FK_DutySectionSchedules_Departments_DepartmentId] FOREIGN KEY ([DepartmentId]) REFERENCES [Departments] ([Id]) ON DELETE NO ACTION,
        CONSTRAINT [FK_DutySectionSchedules_DutySections_DutySectionId] FOREIGN KEY ([DutySectionId]) REFERENCES [DutySections] ([Id]) ON DELETE NO ACTION
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261218040517_Baseline'
)
BEGIN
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
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261218040517_Baseline'
)
BEGIN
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
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261218040517_Baseline'
)
BEGIN
    CREATE TABLE [StaffMembers] (
        [Id] int NOT NULL IDENTITY,
        [FullName] nvarchar(150) NOT NULL,
        [NormalizedName] nvarchar(150) NOT NULL,
        [JobTitle] nvarchar(100) NULL,
        [ContactNumber] varchar(30) NULL,
        [NormalizedContact] varchar(30) NOT NULL DEFAULT '',
        [SecondaryContactNumber] varchar(30) NULL,
        [DateOfBirth] date NULL,
        [ContractStatus] nvarchar(100) NULL,
        [DepartmentId] int NULL,
        [Subcategory] nvarchar(50) NULL,
        [Subject] nvarchar(50) NULL,
        [ContractStartDate] date NULL,
        [ContractEndDate] date NULL,
        [ProbationLength] int NULL,
        [ProbationUnit] int NULL,
        [ProbationStartDate] date NULL,
        [ProbationEndDate] date NULL,
        [EmploymentType] int NULL,
        [WorkingHoursType] int NULL,
        [WorkStart] time NULL,
        [WorkEnd] time NULL,
        [ArchivedAt] datetime2 NULL,
        [ArchiveReason] nvarchar(300) NULL,
        [CreatedAt] datetime2 NOT NULL,
        [UpdatedAt] datetime2 NOT NULL,
        [StaffType] nvarchar(30) NOT NULL,
        [Position] int NULL,
        [CustomPositionId] int NULL,
        [Email] nvarchar(150) NULL,
        [AppointedOn] date NULL,
        CONSTRAINT [PK_StaffMembers] PRIMARY KEY ([Id]),
        CONSTRAINT [CK_StaffMembers_ContractDates] CHECK ([ContractEndDate] IS NULL OR [ContractStartDate] IS NULL OR [ContractEndDate] >= [ContractStartDate]),
        CONSTRAINT [CK_StaffMembers_ManagementHasNoDepartment] CHECK ([StaffType] <> 'Management' OR ([DepartmentId] IS NULL AND [Subcategory] IS NULL AND [Subject] IS NULL)),
        CONSTRAINT [CK_StaffMembers_OnePosition] CHECK ([Position] IS NULL OR [CustomPositionId] IS NULL),
        CONSTRAINT [CK_StaffMembers_Probation] CHECK ([ProbationLength] IS NULL OR ([ProbationLength] BETWEEN 0 AND 104 AND [ProbationUnit] IS NOT NULL)),
        CONSTRAINT [CK_StaffMembers_ProbationDates] CHECK ([ProbationEndDate] IS NULL OR ([ProbationStartDate] IS NOT NULL AND [ProbationEndDate] >= [ProbationStartDate])),
        CONSTRAINT [CK_StaffMembers_WorkHours] CHECK ([WorkStart] IS NULL OR [WorkEnd] IS NULL OR [WorkEnd] > [WorkStart]),
        CONSTRAINT [FK_StaffMembers_Departments_DepartmentId] FOREIGN KEY ([DepartmentId]) REFERENCES [Departments] ([Id]) ON DELETE SET NULL,
        CONSTRAINT [FK_StaffMembers_ManagementCustomPositions_CustomPositionId] FOREIGN KEY ([CustomPositionId]) REFERENCES [ManagementCustomPositions] ([Id]) ON DELETE NO ACTION
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261218040517_Baseline'
)
BEGIN
    CREATE TABLE [OrgUnits] (
        [Id] int NOT NULL IDENTITY,
        [SourceKey] varchar(60) NULL,
        [Name] nvarchar(150) NOT NULL,
        [NormalizedName] nvarchar(150) NOT NULL,
        [Description] nvarchar(500) NULL,
        [OrgTierId] int NOT NULL,
        [ParentUnitId] int NULL,
        [SortOrder] int NOT NULL,
        [IsActive] bit NOT NULL,
        [CreatedAt] datetime2 NOT NULL,
        [UpdatedAt] datetime2 NOT NULL,
        CONSTRAINT [PK_OrgUnits] PRIMARY KEY ([Id]),
        CONSTRAINT [FK_OrgUnits_OrgTiers_OrgTierId] FOREIGN KEY ([OrgTierId]) REFERENCES [OrgTiers] ([Id]) ON DELETE NO ACTION,
        CONSTRAINT [FK_OrgUnits_OrgUnits_ParentUnitId] FOREIGN KEY ([ParentUnitId]) REFERENCES [OrgUnits] ([Id]) ON DELETE NO ACTION
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261218040517_Baseline'
)
BEGIN
    CREATE TABLE [FloorAreas] (
        [Id] int NOT NULL IDENTITY,
        [FloorId] int NOT NULL,
        [Kind] int NOT NULL,
        [SchoolClassId] int NULL,
        [Name] nvarchar(100) NULL,
        [NormalizedName] nvarchar(100) NULL,
        [FacilityType] int NULL,
        [Description] nvarchar(300) NULL,
        [IsActive] bit NOT NULL,
        [SortOrder] int NOT NULL,
        [CreatedBy] nvarchar(150) NULL,
        [UpdatedBy] nvarchar(150) NULL,
        [CreatedAt] datetime2 NOT NULL,
        [UpdatedAt] datetime2 NOT NULL,
        CONSTRAINT [PK_FloorAreas] PRIMARY KEY ([Id]),
        CONSTRAINT [CK_FloorAreas_Kind] CHECK (([Kind] = 1 AND [SchoolClassId] IS NOT NULL AND [Name] IS NULL) OR ([Kind] = 2 AND [SchoolClassId] IS NULL AND [Name] IS NOT NULL)),
        CONSTRAINT [FK_FloorAreas_Classes_SchoolClassId] FOREIGN KEY ([SchoolClassId]) REFERENCES [Classes] ([Id]) ON DELETE NO ACTION,
        CONSTRAINT [FK_FloorAreas_SchoolFloors_FloorId] FOREIGN KEY ([FloorId]) REFERENCES [SchoolFloors] ([Id]) ON DELETE NO ACTION
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261218040517_Baseline'
)
BEGIN
    CREATE TABLE [PtcClassSchedules] (
        [Id] int NOT NULL IDENTITY,
        [PtcEventId] int NOT NULL,
        [SchoolClassId] int NOT NULL,
        [EventDate] date NOT NULL,
        [StartTime] time NOT NULL,
        [EndTime] time NOT NULL,
        [Status] int NOT NULL,
        [Notes] nvarchar(500) NULL,
        [CreatedAt] datetime2 NOT NULL,
        [UpdatedAt] datetime2 NOT NULL,
        CONSTRAINT [PK_PtcClassSchedules] PRIMARY KEY ([Id]),
        CONSTRAINT [CK_PtcClassSchedules_EndAfterStart] CHECK ([EndTime] > [StartTime]),
        CONSTRAINT [CK_PtcClassSchedules_Status] CHECK ([Status] BETWEEN 1 AND 3),
        CONSTRAINT [FK_PtcClassSchedules_Classes_SchoolClassId] FOREIGN KEY ([SchoolClassId]) REFERENCES [Classes] ([Id]) ON DELETE NO ACTION,
        CONSTRAINT [FK_PtcClassSchedules_PtcEvents_PtcEventId] FOREIGN KEY ([PtcEventId]) REFERENCES [PtcEvents] ([Id]) ON DELETE NO ACTION
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261218040517_Baseline'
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
    WHERE [MigrationId] = N'20261218040517_Baseline'
)
BEGIN
    CREATE TABLE [BelongingsRecords] (
        [Id] int NOT NULL IDENTITY,
        [StudentId] int NOT NULL,
        [SchoolClassId] int NOT NULL,
        [AcademicQuarterId] int NOT NULL,
        [Date] date NOT NULL,
        [Jacket] int NULL,
        [SchoolBag] int NULL,
        [PencilCase] int NULL,
        [WaterFlask] int NULL,
        [LunchBox] int NULL,
        [Notes] nvarchar(2000) NULL,
        [RecordedBy] nvarchar(150) NULL,
        [UpdatedBy] nvarchar(150) NULL,
        [CreatedAt] datetime2 NOT NULL,
        [UpdatedAt] datetime2 NOT NULL,
        CONSTRAINT [PK_BelongingsRecords] PRIMARY KEY ([Id]),
        CONSTRAINT [CK_BelongingsRecords_Jacket] CHECK ([Jacket] IS NULL OR [Jacket] BETWEEN 1 AND 3),
        CONSTRAINT [CK_BelongingsRecords_LunchBox] CHECK ([LunchBox] IS NULL OR [LunchBox] BETWEEN 1 AND 3),
        CONSTRAINT [CK_BelongingsRecords_PencilCase] CHECK ([PencilCase] IS NULL OR [PencilCase] BETWEEN 1 AND 3),
        CONSTRAINT [CK_BelongingsRecords_SchoolBag] CHECK ([SchoolBag] IS NULL OR [SchoolBag] BETWEEN 1 AND 3),
        CONSTRAINT [CK_BelongingsRecords_WaterFlask] CHECK ([WaterFlask] IS NULL OR [WaterFlask] BETWEEN 1 AND 3),
        CONSTRAINT [FK_BelongingsRecords_AcademicQuarters_AcademicQuarterId] FOREIGN KEY ([AcademicQuarterId]) REFERENCES [AcademicQuarters] ([Id]) ON DELETE NO ACTION,
        CONSTRAINT [FK_BelongingsRecords_Classes_SchoolClassId] FOREIGN KEY ([SchoolClassId]) REFERENCES [Classes] ([Id]) ON DELETE NO ACTION,
        CONSTRAINT [FK_BelongingsRecords_Students_StudentId] FOREIGN KEY ([StudentId]) REFERENCES [Students] ([Id]) ON DELETE NO ACTION
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261218040517_Baseline'
)
BEGIN
    CREATE TABLE [DismissalRequests] (
        [Id] int NOT NULL IDENTITY,
        [Number] nvarchar(20) NOT NULL,
        [StudentId] int NOT NULL,
        [SchoolClassId] int NOT NULL,
        [Kind] tinyint NOT NULL,
        [Date] date NOT NULL,
        [ValidUntil] date NULL,
        [RequestedTime] time NULL,
        [Reason] nvarchar(500) NOT NULL,
        [Channel] tinyint NOT NULL,
        [RequestedByGuardianId] int NULL,
        [RequestedByName] nvarchar(150) NULL,
        [PickupGuardianId] int NULL,
        [PickupName] nvarchar(150) NULL,
        [PickupRelation] nvarchar(60) NULL,
        [PickupPhone] nvarchar(30) NULL,
        [PickupIdNumber] nvarchar(30) NULL,
        [Status] tinyint NOT NULL,
        [DecidedAt] datetime2 NULL,
        [DecidedBy] nvarchar(150) NULL,
        [DecidedByStaffId] int NULL,
        [DecisionNote] nvarchar(300) NULL,
        [ReleasedAt] datetime2 NULL,
        [ReleasedBy] nvarchar(150) NULL,
        [ReleasedByStaffId] int NULL,
        [ReleasedToName] nvarchar(150) NULL,
        [ReleasedToRelation] nvarchar(60) NULL,
        [ReleasedToGuardianId] int NULL,
        [IdentityVerified] bit NOT NULL,
        [VerificationMethod] nvarchar(100) NULL,
        [ReleasedToIdNumber] nvarchar(30) NULL,
        [ReleaseNote] nvarchar(300) NULL,
        [CreatedBy] nvarchar(150) NULL,
        [CreatedAt] datetime2 NOT NULL,
        [UpdatedAt] datetime2 NOT NULL,
        [RowVersion] rowversion NOT NULL,
        CONSTRAINT [PK_DismissalRequests] PRIMARY KEY ([Id]),
        CONSTRAINT [CK_DismissalRequests_Release] CHECK ([Status] <> 4 OR ([ReleasedAt] IS NOT NULL AND [ReleasedToName] IS NOT NULL)),
        CONSTRAINT [CK_DismissalRequests_Status] CHECK ([Status] BETWEEN 1 AND 5),
        CONSTRAINT [FK_DismissalRequests_Classes_SchoolClassId] FOREIGN KEY ([SchoolClassId]) REFERENCES [Classes] ([Id]) ON DELETE NO ACTION,
        CONSTRAINT [FK_DismissalRequests_Guardians_PickupGuardianId] FOREIGN KEY ([PickupGuardianId]) REFERENCES [Guardians] ([Id]) ON DELETE NO ACTION,
        CONSTRAINT [FK_DismissalRequests_Guardians_RequestedByGuardianId] FOREIGN KEY ([RequestedByGuardianId]) REFERENCES [Guardians] ([Id]) ON DELETE NO ACTION,
        CONSTRAINT [FK_DismissalRequests_Students_StudentId] FOREIGN KEY ([StudentId]) REFERENCES [Students] ([Id]) ON DELETE NO ACTION
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261218040517_Baseline'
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
        [ValidFrom] date NULL,
        [ValidUntil] date NULL,
        [Scope] nvarchar(300) NULL,
        [CreatedAt] datetime2 NOT NULL,
        [UpdatedAt] datetime2 NOT NULL,
        [RowVersion] rowversion NOT NULL,
        CONSTRAINT [PK_GuardianConsents] PRIMARY KEY ([Id]),
        CONSTRAINT [CK_GuardianConsents_Answered] CHECK ([Status] = 1 OR [AnsweredOn] IS NOT NULL),
        CONSTRAINT [CK_GuardianConsents_Method] CHECK ([Method] IS NULL OR [Method] BETWEEN 1 AND 4),
        CONSTRAINT [CK_GuardianConsents_Purpose] CHECK ([Purpose] BETWEEN 1 AND 8),
        CONSTRAINT [CK_GuardianConsents_Revoked] CHECK ([Status] <> 4 OR ([RevokedAt] IS NOT NULL AND [RevocationReason] IS NOT NULL)),
        CONSTRAINT [CK_GuardianConsents_Scope] CHECK ([Scope] IS NULL OR ([Scope] <> N'' AND [Scope] COLLATE Latin1_General_BIN2 NOT LIKE '%[^A-Za-z;]%' AND [Scope] NOT LIKE ';%' AND [Scope] NOT LIKE '%;' AND [Scope] NOT LIKE '%;;%')),
        CONSTRAINT [CK_GuardianConsents_ScopePurpose] CHECK ([Scope] IS NULL OR [Purpose] = 6),
        CONSTRAINT [CK_GuardianConsents_Status] CHECK ([Status] BETWEEN 1 AND 4),
        CONSTRAINT [CK_GuardianConsents_Validity] CHECK ([ValidUntil] IS NULL OR [ValidFrom] IS NULL OR [ValidFrom] <= [ValidUntil]),
        CONSTRAINT [FK_GuardianConsents_Guardians_GuardianId] FOREIGN KEY ([GuardianId]) REFERENCES [Guardians] ([Id]) ON DELETE NO ACTION,
        CONSTRAINT [FK_GuardianConsents_Students_StudentId] FOREIGN KEY ([StudentId]) REFERENCES [Students] ([Id]) ON DELETE NO ACTION
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261218040517_Baseline'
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
    WHERE [MigrationId] = N'20261218040517_Baseline'
)
BEGIN
    CREATE TABLE [IssuedCertificates] (
        [Id] int NOT NULL IDENTITY,
        [SerialNumber] nvarchar(30) NOT NULL,
        [Type] tinyint NOT NULL,
        [StudentId] int NOT NULL,
        [AddressedTo] nvarchar(200) NULL,
        [Purpose] nvarchar(200) NULL,
        [SnapshotJson] nvarchar(max) NOT NULL,
        [IssuedAt] datetime2 NOT NULL,
        [IssuedBy] nvarchar(150) NULL,
        [IssuedByStaffId] int NULL,
        [ReprintCount] int NOT NULL,
        [VoidedAt] datetime2 NULL,
        [VoidedBy] nvarchar(150) NULL,
        [VoidReason] nvarchar(200) NULL,
        CONSTRAINT [PK_IssuedCertificates] PRIMARY KEY ([Id]),
        CONSTRAINT [FK_IssuedCertificates_Students_StudentId] FOREIGN KEY ([StudentId]) REFERENCES [Students] ([Id]) ON DELETE NO ACTION
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261218040517_Baseline'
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
    WHERE [MigrationId] = N'20261218040517_Baseline'
)
BEGIN
    CREATE TABLE [StudentProfileChanges] (
        [Id] int NOT NULL IDENTITY,
        [StudentId] int NOT NULL,
        [Field] tinyint NOT NULL,
        [OldValue] nvarchar(300) NULL,
        [NewValue] nvarchar(300) NULL,
        [Source] tinyint NOT NULL,
        [ChangedAt] datetime2 NOT NULL,
        [ActorUserId] nvarchar(450) NULL,
        [ActorName] nvarchar(150) NULL,
        [IpAddress] nvarchar(64) NULL,
        [ReviewedAt] datetime2 NULL,
        [ReviewedBy] nvarchar(150) NULL,
        CONSTRAINT [PK_StudentProfileChanges] PRIMARY KEY ([Id]),
        CONSTRAINT [CK_StudentProfileChanges_Field] CHECK ([Field] BETWEEN 1 AND 2),
        CONSTRAINT [CK_StudentProfileChanges_Source] CHECK ([Source] BETWEEN 1 AND 2),
        CONSTRAINT [FK_StudentProfileChanges_Students_StudentId] FOREIGN KEY ([StudentId]) REFERENCES [Students] ([Id]) ON DELETE NO ACTION
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261218040517_Baseline'
)
BEGIN
    CREATE TABLE [StudentRegistrations] (
        [StudentId] int NOT NULL,
        [FullNameAr] nvarchar(150) NULL,
        [NationalId] nvarchar(20) NULL,
        [PassportNumber] nvarchar(30) NULL,
        [Nationality] nvarchar(60) NULL,
        [Gender] tinyint NULL,
        [PlaceOfBirth] nvarchar(100) NULL,
        [PreviousSchool] nvarchar(150) NULL,
        [AdmissionDate] date NULL,
        [Notes] nvarchar(500) NULL,
        [UpdatedBy] nvarchar(150) NULL,
        [CreatedAt] datetime2 NOT NULL,
        [UpdatedAt] datetime2 NOT NULL,
        CONSTRAINT [PK_StudentRegistrations] PRIMARY KEY ([StudentId]),
        CONSTRAINT [CK_StudentRegistrations_Gender] CHECK ([Gender] IS NULL OR [Gender] IN (1, 2)),
        CONSTRAINT [FK_StudentRegistrations_Students_StudentId] FOREIGN KEY ([StudentId]) REFERENCES [Students] ([Id]) ON DELETE NO ACTION
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261218040517_Baseline'
)
BEGIN
    CREATE TABLE [StudentStatusChanges] (
        [Id] int NOT NULL IDENTITY,
        [StudentId] int NOT NULL,
        [Status] tinyint NOT NULL,
        [EffectiveFrom] date NOT NULL,
        [Reason] nvarchar(300) NULL,
        [ChangedAt] datetime2 NOT NULL,
        [ChangedBy] nvarchar(150) NULL,
        [ActorUserId] nvarchar(450) NULL,
        CONSTRAINT [PK_StudentStatusChanges] PRIMARY KEY ([Id]),
        CONSTRAINT [CK_StudentStatusChanges_Status] CHECK ([Status] BETWEEN 1 AND 5),
        CONSTRAINT [FK_StudentStatusChanges_Students_StudentId] FOREIGN KEY ([StudentId]) REFERENCES [Students] ([Id]) ON DELETE NO ACTION
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261218040517_Baseline'
)
BEGIN
    CREATE TABLE [StudentTransferHistories] (
        [Id] int NOT NULL IDENTITY,
        [StudentId] int NOT NULL,
        [FromClassId] int NOT NULL,
        [ToClassId] int NOT NULL,
        [TransferredAt] datetime2 NOT NULL,
        [TransferredBy] nvarchar(150) NULL,
        CONSTRAINT [PK_StudentTransferHistories] PRIMARY KEY ([Id]),
        CONSTRAINT [FK_StudentTransferHistories_Classes_FromClassId] FOREIGN KEY ([FromClassId]) REFERENCES [Classes] ([Id]) ON DELETE NO ACTION,
        CONSTRAINT [FK_StudentTransferHistories_Classes_ToClassId] FOREIGN KEY ([ToClassId]) REFERENCES [Classes] ([Id]) ON DELETE NO ACTION,
        CONSTRAINT [FK_StudentTransferHistories_Students_StudentId] FOREIGN KEY ([StudentId]) REFERENCES [Students] ([Id]) ON DELETE CASCADE
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261218040517_Baseline'
)
BEGIN
    CREATE TABLE [StudentWithdrawals] (
        [Id] int NOT NULL IDENTITY,
        [Number] nvarchar(20) NOT NULL,
        [StudentId] int NOT NULL,
        [Type] tinyint NOT NULL,
        [Reason] nvarchar(1000) NOT NULL,
        [DestinationSchool] nvarchar(150) NULL,
        [RequestedByGuardianId] int NULL,
        [RequestedByName] nvarchar(150) NULL,
        [RequestedOn] date NOT NULL,
        [EffectiveDate] date NOT NULL,
        [Status] tinyint NOT NULL,
        [DecidedAt] datetime2 NULL,
        [DecidedBy] nvarchar(150) NULL,
        [DecisionNote] nvarchar(1000) NULL,
        [CompletedAt] datetime2 NULL,
        [CompletedBy] nvarchar(150) NULL,
        [Notes] nvarchar(1000) NULL,
        [CreatedBy] nvarchar(150) NULL,
        [CreatedAt] datetime2 NOT NULL,
        [UpdatedAt] datetime2 NOT NULL,
        [RowVersion] rowversion NOT NULL,
        [RequesterAuthority] tinyint NULL,
        [AuthorityOverrideReason] nvarchar(1000) NULL,
        [AuthorityOverrideBy] nvarchar(150) NULL,
        [AuthorityOverrideAt] datetime2 NULL,
        CONSTRAINT [PK_StudentWithdrawals] PRIMARY KEY ([Id]),
        CONSTRAINT [CK_StudentWithdrawals_AuthorityOverride] CHECK ([AuthorityOverrideAt] IS NULL OR [AuthorityOverrideReason] IS NOT NULL),
        CONSTRAINT [CK_StudentWithdrawals_Status] CHECK ([Status] BETWEEN 1 AND 6),
        CONSTRAINT [FK_StudentWithdrawals_Guardians_RequestedByGuardianId] FOREIGN KEY ([RequestedByGuardianId]) REFERENCES [Guardians] ([Id]) ON DELETE NO ACTION,
        CONSTRAINT [FK_StudentWithdrawals_Students_StudentId] FOREIGN KEY ([StudentId]) REFERENCES [Students] ([Id]) ON DELETE NO ACTION
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261218040517_Baseline'
)
BEGIN
    CREATE TABLE [ActivityClasses] (
        [SchoolActivityId] int NOT NULL,
        [SchoolClassId] int NOT NULL,
        CONSTRAINT [PK_ActivityClasses] PRIMARY KEY ([SchoolActivityId], [SchoolClassId]),
        CONSTRAINT [FK_ActivityClasses_Activities_SchoolActivityId] FOREIGN KEY ([SchoolActivityId]) REFERENCES [Activities] ([Id]) ON DELETE CASCADE,
        CONSTRAINT [FK_ActivityClasses_Classes_SchoolClassId] FOREIGN KEY ([SchoolClassId]) REFERENCES [Classes] ([Id]) ON DELETE NO ACTION
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261218040517_Baseline'
)
BEGIN
    CREATE TABLE [ActivityHistory] (
        [Id] int NOT NULL IDENTITY,
        [SchoolActivityId] int NOT NULL,
        [Action] nvarchar(80) NOT NULL,
        [Details] nvarchar(500) NULL,
        [At] datetime2 NOT NULL,
        [By] nvarchar(150) NULL,
        CONSTRAINT [PK_ActivityHistory] PRIMARY KEY ([Id]),
        CONSTRAINT [FK_ActivityHistory_Activities_SchoolActivityId] FOREIGN KEY ([SchoolActivityId]) REFERENCES [Activities] ([Id]) ON DELETE CASCADE
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261218040517_Baseline'
)
BEGIN
    CREATE TABLE [ActivitySchedule] (
        [Id] int NOT NULL IDENTITY,
        [SchoolActivityId] int NOT NULL,
        [Day] int NOT NULL,
        [StartTime] time NOT NULL,
        [EndTime] time NOT NULL,
        [Location] nvarchar(120) NULL,
        [Notes] nvarchar(200) NULL,
        CONSTRAINT [PK_ActivitySchedule] PRIMARY KEY ([Id]),
        CONSTRAINT [CK_ActivitySchedule_Day] CHECK ([Day] BETWEEN 0 AND 6),
        CONSTRAINT [CK_ActivitySchedule_Times] CHECK ([EndTime] > [StartTime]),
        CONSTRAINT [FK_ActivitySchedule_Activities_SchoolActivityId] FOREIGN KEY ([SchoolActivityId]) REFERENCES [Activities] ([Id]) ON DELETE CASCADE
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261218040517_Baseline'
)
BEGIN
    CREATE TABLE [GuardianLegalEvidenceStudents] (
        [EvidenceId] int NOT NULL,
        [StudentId] int NOT NULL,
        CONSTRAINT [PK_GuardianLegalEvidenceStudents] PRIMARY KEY ([EvidenceId], [StudentId]),
        CONSTRAINT [FK_GuardianLegalEvidenceStudents_GuardianLegalEvidence_EvidenceId] FOREIGN KEY ([EvidenceId]) REFERENCES [GuardianLegalEvidence] ([Id]) ON DELETE CASCADE,
        CONSTRAINT [FK_GuardianLegalEvidenceStudents_Students_StudentId] FOREIGN KEY ([StudentId]) REFERENCES [Students] ([Id]) ON DELETE NO ACTION
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261218040517_Baseline'
)
BEGIN
    CREATE TABLE [StudentGuardians] (
        [Id] int NOT NULL IDENTITY,
        [StudentId] int NOT NULL,
        [GuardianId] int NOT NULL,
        [Relationship] tinyint NOT NULL,
        [RelationshipOther] nvarchar(50) NULL,
        [IsPrimary] bit NOT NULL,
        [HasLegalCustody] bit NOT NULL,
        [CanPickUp] bit NOT NULL,
        [PickupRestricted] bit NOT NULL,
        [PickupRestrictionNote] nvarchar(300) NULL,
        [IsEmergencyContact] bit NOT NULL,
        [EmergencyOrder] int NULL,
        [LivesWithStudent] bit NOT NULL,
        [EndedAt] datetime2 NULL,
        [EndedBy] nvarchar(150) NULL,
        [EndedReason] nvarchar(300) NULL,
        [IsLegalGuardian] bit NULL,
        [HasEducationalGuardianship] bit NOT NULL,
        [EducationalGuardianshipReviewOn] date NULL,
        [PickupRestrictionValidUntil] date NULL,
        [EducationalGuardianshipBasis] tinyint NULL,
        [EducationalGuardianshipEvidenceId] int NULL,
        [EducationalGuardianshipDecidedBy] nvarchar(150) NULL,
        [EducationalGuardianshipDecidedAt] datetime2 NULL,
        [EducationalGuardianshipNote] nvarchar(300) NULL,
        [CreatedBy] nvarchar(150) NULL,
        [UpdatedBy] nvarchar(150) NULL,
        [CreatedAt] datetime2 NOT NULL,
        [UpdatedAt] datetime2 NOT NULL,
        [RowVersion] rowversion NOT NULL,
        CONSTRAINT [PK_StudentGuardians] PRIMARY KEY ([Id]),
        CONSTRAINT [CK_StudentGuardians_EducationalBasis] CHECK ([EducationalGuardianshipBasis] IS NULL OR ([EducationalGuardianshipBasis] = 1 AND [EducationalGuardianshipEvidenceId] IS NOT NULL) OR ([EducationalGuardianshipBasis] = 2 AND [EducationalGuardianshipNote] IS NOT NULL)),
        CONSTRAINT [CK_StudentGuardians_Relationship] CHECK ([Relationship] BETWEEN 1 AND 7),
        CONSTRAINT [FK_StudentGuardians_GuardianLegalEvidence_EducationalGuardianshipEvidenceId] FOREIGN KEY ([EducationalGuardianshipEvidenceId]) REFERENCES [GuardianLegalEvidence] ([Id]) ON DELETE NO ACTION,
        CONSTRAINT [FK_StudentGuardians_Guardians_GuardianId] FOREIGN KEY ([GuardianId]) REFERENCES [Guardians] ([Id]) ON DELETE NO ACTION,
        CONSTRAINT [FK_StudentGuardians_Students_StudentId] FOREIGN KEY ([StudentId]) REFERENCES [Students] ([Id]) ON DELETE NO ACTION
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261218040517_Baseline'
)
BEGIN
    CREATE TABLE [ActivityStaff] (
        [SchoolActivityId] int NOT NULL,
        [StaffMemberId] int NOT NULL,
        CONSTRAINT [PK_ActivityStaff] PRIMARY KEY ([SchoolActivityId], [StaffMemberId]),
        CONSTRAINT [FK_ActivityStaff_Activities_SchoolActivityId] FOREIGN KEY ([SchoolActivityId]) REFERENCES [Activities] ([Id]) ON DELETE CASCADE,
        CONSTRAINT [FK_ActivityStaff_StaffMembers_StaffMemberId] FOREIGN KEY ([StaffMemberId]) REFERENCES [StaffMembers] ([Id]) ON DELETE NO ACTION
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261218040517_Baseline'
)
BEGIN
    CREATE TABLE [AdmissionApplications] (
        [Id] int NOT NULL IDENTITY,
        [Number] nvarchar(20) NOT NULL,
        [AcademicYearId] int NOT NULL,
        [AdmissionPeriodId] int NULL,
        [TargetGrade] nvarchar(10) NOT NULL,
        [Status] tinyint NOT NULL,
        [Source] tinyint NOT NULL,
        [ApplicantName] nvarchar(150) NOT NULL,
        [ApplicantNameAr] nvarchar(150) NULL,
        [BirthDate] date NULL,
        [Gender] tinyint NULL,
        [Nationality] nvarchar(60) NULL,
        [NationalId] nvarchar(20) NULL,
        [PreviousSchool] nvarchar(150) NULL,
        [PreviousGrade] nvarchar(30) NULL,
        [Guardian1Name] nvarchar(150) NOT NULL,
        [Guardian1Relationship] tinyint NOT NULL,
        [Guardian1Phone] nvarchar(30) NOT NULL,
        [Guardian1NormalizedPhone] nvarchar(30) NOT NULL,
        [Guardian1Email] nvarchar(150) NULL,
        [Guardian2Name] nvarchar(150) NULL,
        [Guardian2Relationship] tinyint NULL,
        [Guardian2Phone] nvarchar(30) NULL,
        [Guardian2Email] nvarchar(150) NULL,
        [InquiryDate] date NOT NULL,
        [AppliedOn] date NULL,
        [AssessmentAt] datetime2 NULL,
        [AssessorStaffId] int NULL,
        [AssessmentResult] nvarchar(100) NULL,
        [AssessmentNotes] nvarchar(2000) NULL,
        [DecisionAt] datetime2 NULL,
        [DecidedBy] nvarchar(150) NULL,
        [DecisionNote] nvarchar(2000) NULL,
        [WaitlistRank] int NULL,
        [OfferExpiresOn] date NULL,
        [PlacedClassId] int NULL,
        [StudentId] int NULL,
        [EnrolledAt] datetime2 NULL,
        [Notes] nvarchar(2000) NULL,
        [CreatedBy] nvarchar(150) NULL,
        [CreatedAt] datetime2 NOT NULL,
        [UpdatedAt] datetime2 NOT NULL,
        [RowVersion] rowversion NOT NULL,
        [AgeOverrideAt] datetime2 NULL,
        [AgeOverrideBy] nvarchar(150) NULL,
        [AgeOverrideByStaffId] int NULL,
        [AgeOverrideReason] nvarchar(2000) NULL,
        [AgeOverrideOutcome] nvarchar(300) NULL,
        CONSTRAINT [PK_AdmissionApplications] PRIMARY KEY ([Id]),
        CONSTRAINT [CK_AdmissionApplications_AgeOverride] CHECK ([AgeOverrideAt] IS NULL OR [AgeOverrideReason] IS NOT NULL),
        CONSTRAINT [CK_AdmissionApplications_Enrolled] CHECK ([Status] <> 8 OR [StudentId] IS NOT NULL),
        CONSTRAINT [CK_AdmissionApplications_Status] CHECK ([Status] BETWEEN 1 AND 12),
        CONSTRAINT [FK_AdmissionApplications_AcademicYears_AcademicYearId] FOREIGN KEY ([AcademicYearId]) REFERENCES [AcademicYears] ([Id]) ON DELETE NO ACTION,
        CONSTRAINT [FK_AdmissionApplications_AdmissionPeriods_AdmissionPeriodId] FOREIGN KEY ([AdmissionPeriodId]) REFERENCES [AdmissionPeriods] ([Id]) ON DELETE NO ACTION,
        CONSTRAINT [FK_AdmissionApplications_Classes_PlacedClassId] FOREIGN KEY ([PlacedClassId]) REFERENCES [Classes] ([Id]) ON DELETE NO ACTION,
        CONSTRAINT [FK_AdmissionApplications_StaffMembers_AssessorStaffId] FOREIGN KEY ([AssessorStaffId]) REFERENCES [StaffMembers] ([Id]) ON DELETE NO ACTION,
        CONSTRAINT [FK_AdmissionApplications_Students_StudentId] FOREIGN KEY ([StudentId]) REFERENCES [Students] ([Id]) ON DELETE NO ACTION
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261218040517_Baseline'
)
BEGIN
    CREATE TABLE [AspNetUsers] (
        [Id] nvarchar(450) NOT NULL,
        [StaffMemberId] int NULL,
        [StudentId] int NULL,
        [DisplayName] nvarchar(150) NOT NULL,
        [IsDisabled] bit NOT NULL,
        [CreatedAt] datetime2 NOT NULL,
        [CreatedBy] nvarchar(150) NULL,
        [LastLoginAt] datetime2 NULL,
        [UserName] nvarchar(256) NULL,
        [NormalizedUserName] nvarchar(256) NULL,
        [Email] nvarchar(256) NULL,
        [NormalizedEmail] nvarchar(256) NULL,
        [EmailConfirmed] bit NOT NULL,
        [PasswordHash] nvarchar(max) NULL,
        [SecurityStamp] nvarchar(max) NULL,
        [ConcurrencyStamp] nvarchar(max) NULL,
        [PhoneNumber] nvarchar(max) NULL,
        [PhoneNumberConfirmed] bit NOT NULL,
        [TwoFactorEnabled] bit NOT NULL,
        [LockoutEnd] datetimeoffset NULL,
        [LockoutEnabled] bit NOT NULL,
        [AccessFailedCount] int NOT NULL,
        CONSTRAINT [PK_AspNetUsers] PRIMARY KEY ([Id]),
        CONSTRAINT [CK_AspNetUsers_OnePerson] CHECK ([StaffMemberId] IS NULL OR [StudentId] IS NULL),
        CONSTRAINT [FK_AspNetUsers_StaffMembers_StaffMemberId] FOREIGN KEY ([StaffMemberId]) REFERENCES [StaffMembers] ([Id]) ON DELETE NO ACTION,
        CONSTRAINT [FK_AspNetUsers_Students_StudentId] FOREIGN KEY ([StudentId]) REFERENCES [Students] ([Id]) ON DELETE NO ACTION
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261218040517_Baseline'
)
BEGIN
    CREATE TABLE [ClassTeachingAssignments] (
        [Id] int NOT NULL IDENTITY,
        [SchoolClassId] int NOT NULL,
        [StaffMemberId] int NOT NULL,
        [AcademicYearId] int NOT NULL,
        [Role] int NOT NULL,
        [IsActive] bit NOT NULL DEFAULT CAST(1 AS bit),
        [AssignedAt] datetime2 NOT NULL,
        [AssignedBy] nvarchar(150) NULL,
        [EndedAt] datetime2 NULL,
        [EndedBy] nvarchar(150) NULL,
        [EndReason] nvarchar(200) NULL,
        [CreatedAt] datetime2 NOT NULL,
        [UpdatedAt] datetime2 NOT NULL,
        CONSTRAINT [PK_ClassTeachingAssignments] PRIMARY KEY ([Id]),
        CONSTRAINT [CK_ClassTeachingAssignments_Ended] CHECK (([IsActive] = 1 AND [EndedAt] IS NULL) OR ([IsActive] = 0 AND [EndedAt] IS NOT NULL)),
        CONSTRAINT [CK_ClassTeachingAssignments_Role] CHECK ([Role] IN (1, 2)),
        CONSTRAINT [FK_ClassTeachingAssignments_AcademicYears_AcademicYearId] FOREIGN KEY ([AcademicYearId]) REFERENCES [AcademicYears] ([Id]) ON DELETE NO ACTION,
        CONSTRAINT [FK_ClassTeachingAssignments_Classes_SchoolClassId] FOREIGN KEY ([SchoolClassId]) REFERENCES [Classes] ([Id]) ON DELETE NO ACTION,
        CONSTRAINT [FK_ClassTeachingAssignments_StaffMembers_StaffMemberId] FOREIGN KEY ([StaffMemberId]) REFERENCES [StaffMembers] ([Id]) ON DELETE NO ACTION
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261218040517_Baseline'
)
BEGIN
    CREATE TABLE [ClassTeachingHistory] (
        [Id] int NOT NULL IDENTITY,
        [SchoolClassId] int NOT NULL,
        [AcademicYearId] int NOT NULL,
        [StaffMemberId] int NOT NULL,
        [Operation] int NOT NULL,
        [PreviousRole] int NULL,
        [NewRole] int NULL,
        [Details] nvarchar(300) NULL,
        [At] datetime2 NOT NULL,
        [By] nvarchar(150) NULL,
        CONSTRAINT [PK_ClassTeachingHistory] PRIMARY KEY ([Id]),
        CONSTRAINT [CK_ClassTeachingHistory_NewRole] CHECK ([NewRole] IS NULL OR [NewRole] IN (1, 2)),
        CONSTRAINT [CK_ClassTeachingHistory_PreviousRole] CHECK ([PreviousRole] IS NULL OR [PreviousRole] IN (1, 2)),
        CONSTRAINT [FK_ClassTeachingHistory_AcademicYears_AcademicYearId] FOREIGN KEY ([AcademicYearId]) REFERENCES [AcademicYears] ([Id]) ON DELETE NO ACTION,
        CONSTRAINT [FK_ClassTeachingHistory_Classes_SchoolClassId] FOREIGN KEY ([SchoolClassId]) REFERENCES [Classes] ([Id]) ON DELETE NO ACTION,
        CONSTRAINT [FK_ClassTeachingHistory_StaffMembers_StaffMemberId] FOREIGN KEY ([StaffMemberId]) REFERENCES [StaffMembers] ([Id]) ON DELETE NO ACTION
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261218040517_Baseline'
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
    WHERE [MigrationId] = N'20261218040517_Baseline'
)
BEGIN
    CREATE TABLE [DepartmentHeadAssignments] (
        [Id] int NOT NULL IDENTITY,
        [DepartmentId] int NOT NULL,
        [TeacherId] int NOT NULL,
        [IsCurrent] bit NOT NULL,
        [StartDate] date NOT NULL,
        [EndDate] date NULL,
        [AssignedAt] datetime2 NOT NULL,
        [EndedAt] datetime2 NULL,
        [EndReason] nvarchar(300) NULL,
        [Note] nvarchar(300) NULL,
        [AssignedBy] nvarchar(150) NULL,
        CONSTRAINT [PK_DepartmentHeadAssignments] PRIMARY KEY ([Id]),
        CONSTRAINT [CK_DepartmentHeads_CurrentHasNoEnd] CHECK ([IsCurrent] = 0 OR [EndedAt] IS NULL),
        CONSTRAINT [FK_DepartmentHeadAssignments_Departments_DepartmentId] FOREIGN KEY ([DepartmentId]) REFERENCES [Departments] ([Id]) ON DELETE CASCADE,
        CONSTRAINT [FK_DepartmentHeadAssignments_StaffMembers_TeacherId] FOREIGN KEY ([TeacherId]) REFERENCES [StaffMembers] ([Id]) ON DELETE CASCADE
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261218040517_Baseline'
)
BEGIN
    CREATE TABLE [DutyAssignments] (
        [Id] int NOT NULL IDENTITY,
        [Component] int NOT NULL,
        [DutyDate] date NOT NULL,
        [Description] nvarchar(300) NOT NULL,
        [StartTime] time NOT NULL,
        [EndTime] time NOT NULL,
        [Location] nvarchar(120) NULL,
        [PrimaryStaffId] int NOT NULL,
        [PrimaryAttendance] int NOT NULL,
        [BackupStaffId] int NULL,
        [BackupStatus] int NOT NULL,
        [BackupAttendance] int NOT NULL,
        [Notes] nvarchar(2000) NULL,
        [CreatedAt] datetime2 NOT NULL,
        [UpdatedAt] datetime2 NOT NULL,
        [DutyType] int NOT NULL DEFAULT 1,
        [Status] int NOT NULL DEFAULT 1,
        [AuditNotes] nvarchar(2000) NULL,
        [IssuesEncountered] nvarchar(2000) NULL,
        [FollowUpRequired] bit NOT NULL,
        [CreatedBy] nvarchar(150) NULL,
        [UpdatedBy] nvarchar(150) NULL,
        CONSTRAINT [PK_DutyAssignments] PRIMARY KEY ([Id]),
        CONSTRAINT [CK_DutyAssignments_BackupNotPrimary] CHECK ([BackupStaffId] IS NULL OR [BackupStaffId] <> [PrimaryStaffId]),
        CONSTRAINT [CK_DutyAssignments_Time] CHECK ([EndTime] > [StartTime]),
        CONSTRAINT [FK_DutyAssignments_StaffMembers_BackupStaffId] FOREIGN KEY ([BackupStaffId]) REFERENCES [StaffMembers] ([Id]) ON DELETE NO ACTION,
        CONSTRAINT [FK_DutyAssignments_StaffMembers_PrimaryStaffId] FOREIGN KEY ([PrimaryStaffId]) REFERENCES [StaffMembers] ([Id]) ON DELETE NO ACTION
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261218040517_Baseline'
)
BEGIN
    CREATE TABLE [FloorAuditAccess] (
        [Id] int NOT NULL IDENTITY,
        [StaffMemberId] int NOT NULL,
        [Role] int NOT NULL,
        [FloorId] int NULL,
        [CanRecordMovements] bit NOT NULL,
        [GrantedAt] datetime2 NOT NULL,
        [GrantedBy] nvarchar(150) NULL,
        [EndedAt] datetime2 NULL,
        [EndedBy] nvarchar(150) NULL,
        CONSTRAINT [PK_FloorAuditAccess] PRIMARY KEY ([Id]),
        CONSTRAINT [FK_FloorAuditAccess_SchoolFloors_FloorId] FOREIGN KEY ([FloorId]) REFERENCES [SchoolFloors] ([Id]) ON DELETE NO ACTION,
        CONSTRAINT [FK_FloorAuditAccess_StaffMembers_StaffMemberId] FOREIGN KEY ([StaffMemberId]) REFERENCES [StaffMembers] ([Id]) ON DELETE NO ACTION
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261218040517_Baseline'
)
BEGIN
    CREATE TABLE [FloorLessonSessions] (
        [Id] int NOT NULL IDENTITY,
        [FloorId] int NOT NULL,
        [FloorName] nvarchar(50) NOT NULL,
        [SchoolClassId] int NOT NULL,
        [ClassName] nvarchar(150) NOT NULL,
        [Date] date NOT NULL,
        [TimeSlotId] int NOT NULL,
        [PeriodNumber] int NOT NULL,
        [SessionLabel] nvarchar(100) NOT NULL,
        [Start] time NOT NULL,
        [End] time NULL,
        [TimetableAssignmentId] int NULL,
        [Subject] nvarchar(150) NOT NULL,
        [TeacherName] nvarchar(150) NULL,
        [SupervisorStaffId] int NULL,
        [SupervisorName] nvarchar(150) NULL,
        [CreatedAt] datetime2 NOT NULL,
        [UpdatedAt] datetime2 NOT NULL,
        CONSTRAINT [PK_FloorLessonSessions] PRIMARY KEY ([Id]),
        CONSTRAINT [FK_FloorLessonSessions_Classes_SchoolClassId] FOREIGN KEY ([SchoolClassId]) REFERENCES [Classes] ([Id]) ON DELETE NO ACTION,
        CONSTRAINT [FK_FloorLessonSessions_SchoolFloors_FloorId] FOREIGN KEY ([FloorId]) REFERENCES [SchoolFloors] ([Id]) ON DELETE NO ACTION,
        CONSTRAINT [FK_FloorLessonSessions_StaffMembers_SupervisorStaffId] FOREIGN KEY ([SupervisorStaffId]) REFERENCES [StaffMembers] ([Id]) ON DELETE NO ACTION,
        CONSTRAINT [FK_FloorLessonSessions_TimeSlots_TimeSlotId] FOREIGN KEY ([TimeSlotId]) REFERENCES [TimeSlots] ([Id]) ON DELETE NO ACTION
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261218040517_Baseline'
)
BEGIN
    CREATE TABLE [FloorReports] (
        [Id] int NOT NULL IDENTITY,
        [FloorId] int NOT NULL,
        [Title] nvarchar(150) NOT NULL,
        [Description] nvarchar(2000) NOT NULL,
        [Category] int NOT NULL,
        [RelatedStaffId] int NULL,
        [OccurredAt] datetime2 NOT NULL,
        [Recipient] int NOT NULL,
        [RecipientStaffId] int NULL,
        [Status] int NOT NULL,
        [CreatedByStaffId] int NULL,
        [CreatedBy] nvarchar(150) NULL,
        [CreatedAt] datetime2 NOT NULL,
        [UpdatedAt] datetime2 NOT NULL,
        CONSTRAINT [PK_FloorReports] PRIMARY KEY ([Id]),
        CONSTRAINT [CK_FloorReports_Category] CHECK ([Category] BETWEEN 1 AND 5),
        CONSTRAINT [CK_FloorReports_NotToRelated] CHECK ([RelatedStaffId] IS NULL OR [RecipientStaffId] IS NULL OR [RelatedStaffId] <> [RecipientStaffId]),
        CONSTRAINT [CK_FloorReports_Recipient] CHECK ([Recipient] BETWEEN 1 AND 3),
        CONSTRAINT [CK_FloorReports_Status] CHECK ([Status] BETWEEN 1 AND 5),
        CONSTRAINT [FK_FloorReports_SchoolFloors_FloorId] FOREIGN KEY ([FloorId]) REFERENCES [SchoolFloors] ([Id]) ON DELETE NO ACTION,
        CONSTRAINT [FK_FloorReports_StaffMembers_CreatedByStaffId] FOREIGN KEY ([CreatedByStaffId]) REFERENCES [StaffMembers] ([Id]),
        CONSTRAINT [FK_FloorReports_StaffMembers_RecipientStaffId] FOREIGN KEY ([RecipientStaffId]) REFERENCES [StaffMembers] ([Id]),
        CONSTRAINT [FK_FloorReports_StaffMembers_RelatedStaffId] FOREIGN KEY ([RelatedStaffId]) REFERENCES [StaffMembers] ([Id])
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261218040517_Baseline'
)
BEGIN
    CREATE TABLE [FloorStaffAssignments] (
        [Id] int NOT NULL IDENTITY,
        [SourceKey] varchar(120) NULL,
        [FloorId] int NOT NULL,
        [StaffMemberId] int NOT NULL,
        [Role] int NOT NULL,
        [Coverage] nvarchar(60) NULL,
        [IsCurrent] bit NOT NULL,
        [StartDate] date NOT NULL,
        [EndDate] date NULL,
        [EndReason] nvarchar(300) NULL,
        [Note] nvarchar(300) NULL,
        [AssignedBy] nvarchar(150) NULL,
        [CreatedAt] datetime2 NOT NULL,
        [UpdatedAt] datetime2 NOT NULL,
        CONSTRAINT [PK_FloorStaffAssignments] PRIMARY KEY ([Id]),
        CONSTRAINT [CK_FloorStaff_CurrentHasNoEnd] CHECK ([IsCurrent] = 0 OR [EndDate] IS NULL),
        CONSTRAINT [CK_FloorStaff_Role] CHECK ([Role] BETWEEN 1 AND 5),
        CONSTRAINT [FK_FloorStaffAssignments_SchoolFloors_FloorId] FOREIGN KEY ([FloorId]) REFERENCES [SchoolFloors] ([Id]) ON DELETE NO ACTION,
        CONSTRAINT [FK_FloorStaffAssignments_StaffMembers_StaffMemberId] FOREIGN KEY ([StaffMemberId]) REFERENCES [StaffMembers] ([Id]) ON DELETE NO ACTION
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261218040517_Baseline'
)
BEGIN
    CREATE TABLE [FloorTickets] (
        [Id] int NOT NULL IDENTITY,
        [Number] varchar(20) NOT NULL,
        [StudentId] int NOT NULL,
        [FloorId] int NOT NULL,
        [SchoolClassId] int NOT NULL,
        [Category] int NOT NULL,
        [Priority] int NOT NULL,
        [Status] int NOT NULL,
        [Description] nvarchar(2000) NOT NULL,
        [AssignedSocialWorkerId] int NULL,
        [ResolutionNotes] nvarchar(2000) NULL,
        [CreatedByStaffId] int NULL,
        [CreatedBy] nvarchar(150) NULL,
        [CreatedAt] datetime2 NOT NULL,
        [UpdatedAt] datetime2 NOT NULL,
        CONSTRAINT [PK_FloorTickets] PRIMARY KEY ([Id]),
        CONSTRAINT [CK_FloorTickets_Category] CHECK ([Category] BETWEEN 1 AND 4),
        CONSTRAINT [CK_FloorTickets_Status] CHECK ([Status] BETWEEN 1 AND 6),
        CONSTRAINT [FK_FloorTickets_Classes_SchoolClassId] FOREIGN KEY ([SchoolClassId]) REFERENCES [Classes] ([Id]) ON DELETE NO ACTION,
        CONSTRAINT [FK_FloorTickets_SchoolFloors_FloorId] FOREIGN KEY ([FloorId]) REFERENCES [SchoolFloors] ([Id]) ON DELETE NO ACTION,
        CONSTRAINT [FK_FloorTickets_StaffMembers_AssignedSocialWorkerId] FOREIGN KEY ([AssignedSocialWorkerId]) REFERENCES [StaffMembers] ([Id]),
        CONSTRAINT [FK_FloorTickets_StaffMembers_CreatedByStaffId] FOREIGN KEY ([CreatedByStaffId]) REFERENCES [StaffMembers] ([Id]),
        CONSTRAINT [FK_FloorTickets_Students_StudentId] FOREIGN KEY ([StudentId]) REFERENCES [Students] ([Id]) ON DELETE NO ACTION
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261218040517_Baseline'
)
BEGIN
    CREATE TABLE [Incidents] (
        [Id] int NOT NULL IDENTITY,
        [ReferenceId] nvarchar(20) NOT NULL,
        [Category] nvarchar(150) NOT NULL,
        [IncidentDate] date NOT NULL,
        [ReportingDepartment] nvarchar(150) NOT NULL,
        [Severity] int NOT NULL,
        [Status] int NOT NULL,
        [IsDraft] bit NOT NULL,
        [PreparedByStaffId] int NULL,
        [PreparedByText] nvarchar(150) NULL,
        [SignOffSchool] nvarchar(150) NULL,
        [ReportDate] date NULL,
        [ReviewedByStaffId] int NULL,
        [Approval] int NOT NULL DEFAULT 1,
        [ApprovalNotes] nvarchar(2000) NULL,
        [IsClosed] bit NOT NULL,
        [ClosedAt] datetime2 NULL,
        [ClosedBy] nvarchar(150) NULL,
        [CreatedBy] nvarchar(150) NULL,
        [UpdatedBy] nvarchar(150) NULL,
        [CreatedAt] datetime2 NOT NULL,
        [UpdatedAt] datetime2 NOT NULL,
        CONSTRAINT [PK_Incidents] PRIMARY KEY ([Id]),
        CONSTRAINT [CK_Incidents_Approval] CHECK ([Approval] BETWEEN 1 AND 4),
        CONSTRAINT [CK_Incidents_Severity] CHECK ([Severity] BETWEEN 1 AND 4),
        CONSTRAINT [CK_Incidents_Status] CHECK ([Status] BETWEEN 1 AND 4),
        CONSTRAINT [FK_Incidents_StaffMembers_PreparedByStaffId] FOREIGN KEY ([PreparedByStaffId]) REFERENCES [StaffMembers] ([Id]) ON DELETE NO ACTION,
        CONSTRAINT [FK_Incidents_StaffMembers_ReviewedByStaffId] FOREIGN KEY ([ReviewedByStaffId]) REFERENCES [StaffMembers] ([Id]) ON DELETE NO ACTION
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261218040517_Baseline'
)
BEGIN
    CREATE TABLE [ManagementPositionAssignments] (
        [Id] int NOT NULL IDENTITY,
        [ManagementMemberId] int NOT NULL,
        [Position] int NOT NULL,
        [IsCurrent] bit NOT NULL,
        [StartDate] date NOT NULL,
        [EndDate] date NULL,
        [AssignedAt] datetime2 NOT NULL,
        [EndedAt] datetime2 NULL,
        [EndReason] nvarchar(200) NULL,
        [AssignedBy] nvarchar(150) NULL,
        CONSTRAINT [PK_ManagementPositionAssignments] PRIMARY KEY ([Id]),
        CONSTRAINT [CK_PositionAssignments_Position] CHECK ([Position] BETWEEN 1 AND 7),
        CONSTRAINT [FK_ManagementPositionAssignments_StaffMembers_ManagementMemberId] FOREIGN KEY ([ManagementMemberId]) REFERENCES [StaffMembers] ([Id]) ON DELETE CASCADE
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261218040517_Baseline'
)
BEGIN
    CREATE TABLE [ManagementTaskHistory] (
        [Id] bigint NOT NULL IDENTITY,
        [TaskId] int NOT NULL,
        [StaffMemberId] int NOT NULL,
        [TaskTitle] nvarchar(200) NOT NULL,
        [Action] int NOT NULL,
        [StatusAfter] int NOT NULL,
        [Summary] nvarchar(500) NOT NULL,
        [ChangedAt] datetime2 NOT NULL,
        [ChangedBy] nvarchar(150) NULL,
        CONSTRAINT [PK_ManagementTaskHistory] PRIMARY KEY ([Id]),
        CONSTRAINT [FK_ManagementTaskHistory_StaffMembers_StaffMemberId] FOREIGN KEY ([StaffMemberId]) REFERENCES [StaffMembers] ([Id]) ON DELETE CASCADE
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261218040517_Baseline'
)
BEGIN
    CREATE TABLE [ManagementTasks] (
        [Id] int NOT NULL IDENTITY,
        [Title] nvarchar(200) NOT NULL,
        [Description] nvarchar(2000) NULL,
        [Notes] nvarchar(2000) NULL,
        [AssignedToId] int NOT NULL,
        [ReviewerId] int NULL,
        [CreatedById] int NULL,
        [Status] int NOT NULL DEFAULT 1,
        [Priority] int NOT NULL DEFAULT 2,
        [DueDate] date NULL,
        [DueTime] time NULL,
        [CompletedAt] datetime2 NULL,
        [CreatedBy] nvarchar(150) NULL,
        [UpdatedBy] nvarchar(150) NULL,
        [CreatedAt] datetime2 NOT NULL,
        [UpdatedAt] datetime2 NOT NULL,
        CONSTRAINT [PK_ManagementTasks] PRIMARY KEY ([Id]),
        CONSTRAINT [CK_ManagementTasks_Priority] CHECK ([Priority] BETWEEN 1 AND 4),
        CONSTRAINT [CK_ManagementTasks_Status] CHECK ([Status] BETWEEN 1 AND 5),
        CONSTRAINT [CK_ManagementTasks_TimeNeedsDate] CHECK ([DueTime] IS NULL OR [DueDate] IS NOT NULL),
        CONSTRAINT [FK_ManagementTasks_StaffMembers_AssignedToId] FOREIGN KEY ([AssignedToId]) REFERENCES [StaffMembers] ([Id]) ON DELETE NO ACTION,
        CONSTRAINT [FK_ManagementTasks_StaffMembers_CreatedById] FOREIGN KEY ([CreatedById]) REFERENCES [StaffMembers] ([Id]) ON DELETE NO ACTION,
        CONSTRAINT [FK_ManagementTasks_StaffMembers_ReviewerId] FOREIGN KEY ([ReviewerId]) REFERENCES [StaffMembers] ([Id]) ON DELETE NO ACTION
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261218040517_Baseline'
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
    WHERE [MigrationId] = N'20261218040517_Baseline'
)
BEGIN
    CREATE TABLE [StaffAttendanceRecords] (
        [Id] int NOT NULL IDENTITY,
        [StaffMemberId] int NOT NULL,
        [Date] date NOT NULL,
        [Status] int NOT NULL,
        [ArrivalTime] time NULL,
        [Notes] nvarchar(300) NULL,
        [RecordedBy] nvarchar(150) NULL,
        [UpdatedBy] nvarchar(150) NULL,
        [CreatedAt] datetime2 NOT NULL,
        [UpdatedAt] datetime2 NOT NULL,
        CONSTRAINT [PK_StaffAttendanceRecords] PRIMARY KEY ([Id]),
        CONSTRAINT [CK_StaffAttendance_ArrivalTime] CHECK (([Status] = 3 AND [ArrivalTime] IS NULL) OR ([Status] IN (1, 2) AND [ArrivalTime] IS NOT NULL)),
        CONSTRAINT [CK_StaffAttendance_Status] CHECK ([Status] BETWEEN 1 AND 3),
        CONSTRAINT [FK_StaffAttendanceRecords_StaffMembers_StaffMemberId] FOREIGN KEY ([StaffMemberId]) REFERENCES [StaffMembers] ([Id]) ON DELETE NO ACTION
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261218040517_Baseline'
)
BEGIN
    CREATE TABLE [StaffChangeLogs] (
        [Id] bigint NOT NULL IDENTITY,
        [StaffMemberId] int NOT NULL,
        [Field] nvarchar(100) NOT NULL,
        [OldValue] nvarchar(1000) NULL,
        [NewValue] nvarchar(1000) NULL,
        [ChangedAt] datetime2 NOT NULL,
        [ChangedBy] nvarchar(150) NULL,
        [Source] nvarchar(300) NULL,
        [Entity] varchar(30) NULL,
        [EntityId] int NULL,
        [Reason] nvarchar(300) NULL,
        CONSTRAINT [PK_StaffChangeLogs] PRIMARY KEY ([Id]),
        CONSTRAINT [FK_StaffChangeLogs_StaffMembers_StaffMemberId] FOREIGN KEY ([StaffMemberId]) REFERENCES [StaffMembers] ([Id]) ON DELETE CASCADE
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261218040517_Baseline'
)
BEGIN
    CREATE TABLE [StaffDataQualityFlags] (
        [Id] int NOT NULL IDENTITY,
        [SourceKey] varchar(60) NULL,
        [StaffMemberId] int NOT NULL,
        [Kind] int NOT NULL,
        [Message] nvarchar(500) NOT NULL,
        [IsResolved] bit NOT NULL,
        [CreatedAt] datetime2 NOT NULL,
        [ResolvedAt] datetime2 NULL,
        [ResolvedBy] nvarchar(150) NULL,
        CONSTRAINT [PK_StaffDataQualityFlags] PRIMARY KEY ([Id]),
        CONSTRAINT [CK_StaffDataQualityFlags_Kind] CHECK ([Kind] BETWEEN 1 AND 3),
        CONSTRAINT [FK_StaffDataQualityFlags_StaffMembers_StaffMemberId] FOREIGN KEY ([StaffMemberId]) REFERENCES [StaffMembers] ([Id]) ON DELETE NO ACTION
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261218040517_Baseline'
)
BEGIN
    CREATE TABLE [StaffDocuments] (
        [Id] int NOT NULL IDENTITY,
        [StaffMemberId] int NOT NULL,
        [StaffDocumentTypeId] int NOT NULL,
        [Title] nvarchar(150) NULL,
        [DocumentNumber] nvarchar(60) NULL,
        [IssueDate] date NULL,
        [ExpiryDate] date NULL,
        [Notes] nvarchar(500) NULL,
        [Status] int NOT NULL,
        [StatusNote] nvarchar(500) NULL,
        [StatusAt] datetime2 NULL,
        [StatusBy] nvarchar(150) NULL,
        [FileName] nvarchar(200) NOT NULL,
        [Extension] varchar(10) NOT NULL,
        [SizeBytes] bigint NOT NULL,
        [StoredName] varchar(32) NOT NULL,
        [Sha256] varchar(64) NOT NULL,
        [UploadedAt] datetime2 NOT NULL,
        [UploadedBy] nvarchar(150) NULL,
        [ReplacedById] int NULL,
        [RemovedAt] datetime2 NULL,
        [RemovedBy] nvarchar(150) NULL,
        [RemoveReason] nvarchar(500) NULL,
        [CreatedAt] datetime2 NOT NULL,
        [UpdatedAt] datetime2 NOT NULL,
        CONSTRAINT [PK_StaffDocuments] PRIMARY KEY ([Id]),
        CONSTRAINT [CK_StaffDocuments_Dates] CHECK ([ExpiryDate] IS NULL OR [IssueDate] IS NULL OR [ExpiryDate] >= [IssueDate]),
        CONSTRAINT [CK_StaffDocuments_Size] CHECK ([SizeBytes] > 0),
        CONSTRAINT [CK_StaffDocuments_Status] CHECK ([Status] BETWEEN 1 AND 3),
        CONSTRAINT [FK_StaffDocuments_StaffDocumentTypes_StaffDocumentTypeId] FOREIGN KEY ([StaffDocumentTypeId]) REFERENCES [StaffDocumentTypes] ([Id]) ON DELETE NO ACTION,
        CONSTRAINT [FK_StaffDocuments_StaffDocuments_ReplacedById] FOREIGN KEY ([ReplacedById]) REFERENCES [StaffDocuments] ([Id]) ON DELETE NO ACTION,
        CONSTRAINT [FK_StaffDocuments_StaffMembers_StaffMemberId] FOREIGN KEY ([StaffMemberId]) REFERENCES [StaffMembers] ([Id]) ON DELETE NO ACTION
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261218040517_Baseline'
)
BEGIN
    CREATE TABLE [StaffNotes] (
        [Id] int NOT NULL IDENTITY,
        [StaffMemberId] int NOT NULL,
        [Category] int NOT NULL,
        [Text] nvarchar(2000) NOT NULL,
        [Source] nvarchar(300) NULL,
        [CreatedAt] datetime2 NOT NULL,
        [CreatedBy] nvarchar(150) NULL,
        [RemovedAt] datetime2 NULL,
        [RemovedBy] nvarchar(150) NULL,
        [Translation] nvarchar(2000) NULL,
        [TranslatedBy] nvarchar(150) NULL,
        [ReplacedById] int NULL,
        CONSTRAINT [PK_StaffNotes] PRIMARY KEY ([Id]),
        CONSTRAINT [CK_StaffNotes_Category] CHECK ([Category] BETWEEN 1 AND 3),
        CONSTRAINT [FK_StaffNotes_StaffMembers_StaffMemberId] FOREIGN KEY ([StaffMemberId]) REFERENCES [StaffMembers] ([Id]) ON DELETE CASCADE,
        CONSTRAINT [FK_StaffNotes_StaffNotes_ReplacedById] FOREIGN KEY ([ReplacedById]) REFERENCES [StaffNotes] ([Id])
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261218040517_Baseline'
)
BEGIN
    CREATE TABLE [StaffSourceValues] (
        [Id] int NOT NULL IDENTITY,
        [StaffMemberId] int NULL,
        [Workbook] nvarchar(200) NOT NULL,
        [Worksheet] nvarchar(100) NOT NULL,
        [RowNumber] int NOT NULL,
        [Column] varchar(5) NOT NULL,
        [Header] nvarchar(200) NULL,
        [Value] nvarchar(2000) NOT NULL,
        [SourceName] nvarchar(200) NOT NULL,
        [Field] int NOT NULL,
        [Status] int NOT NULL,
        [Note] nvarchar(500) NULL,
        [MatchEvidence] nvarchar(300) NULL,
        [ImportBatch] nvarchar(60) NOT NULL,
        [ImportedAt] datetime2 NOT NULL,
        [ReviewedAt] datetime2 NULL,
        [ReviewedBy] nvarchar(150) NULL,
        [Resolution] nvarchar(500) NULL,
        CONSTRAINT [PK_StaffSourceValues] PRIMARY KEY ([Id]),
        CONSTRAINT [CK_StaffSourceValues_Field] CHECK ([Field] BETWEEN 0 AND 11),
        CONSTRAINT [CK_StaffSourceValues_Status] CHECK ([Status] BETWEEN 1 AND 7),
        CONSTRAINT [FK_StaffSourceValues_StaffMembers_StaffMemberId] FOREIGN KEY ([StaffMemberId]) REFERENCES [StaffMembers] ([Id]) ON DELETE SET NULL
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261218040517_Baseline'
)
BEGIN
    CREATE TABLE [StaffWorkingDays] (
        [StaffMemberId] int NOT NULL,
        [Day] int NOT NULL,
        CONSTRAINT [PK_StaffWorkingDays] PRIMARY KEY ([StaffMemberId], [Day]),
        CONSTRAINT [CK_StaffWorkingDays_Day] CHECK ([Day] BETWEEN 0 AND 6),
        CONSTRAINT [FK_StaffWorkingDays_StaffMembers_StaffMemberId] FOREIGN KEY ([StaffMemberId]) REFERENCES [StaffMembers] ([Id]) ON DELETE CASCADE
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261218040517_Baseline'
)
BEGIN
    CREATE TABLE [StudentArrivalRecords] (
        [Id] int NOT NULL IDENTITY,
        [StudentId] int NOT NULL,
        [SchoolClassId] int NOT NULL,
        [ArrivalDate] date NOT NULL,
        [Status] int NOT NULL,
        [ArrivalTime] time NULL,
        [Method] int NULL,
        [ArrivalLocation] nvarchar(120) NULL,
        [LateStatus] int NULL,
        [DeadlineUsed] time NULL,
        [CutoffUsed] time NULL,
        [ReceivedByStaffId] int NULL,
        [ReceivingConfirmed] bit NOT NULL,
        [Notes] nvarchar(500) NULL,
        [RecordedBy] nvarchar(150) NULL,
        [CreatedAt] datetime2 NOT NULL,
        [UpdatedAt] datetime2 NOT NULL,
        CONSTRAINT [PK_StudentArrivalRecords] PRIMARY KEY ([Id]),
        CONSTRAINT [CK_StudentArrivals_AbsentNotLate] CHECK ([Status] <> 2 OR [LateStatus] IS NULL),
        CONSTRAINT [CK_StudentArrivals_PresentHasTime] CHECK ([Status] <> 1 OR [ArrivalTime] IS NOT NULL),
        CONSTRAINT [FK_StudentArrivalRecords_Classes_SchoolClassId] FOREIGN KEY ([SchoolClassId]) REFERENCES [Classes] ([Id]) ON DELETE NO ACTION,
        CONSTRAINT [FK_StudentArrivalRecords_StaffMembers_ReceivedByStaffId] FOREIGN KEY ([ReceivedByStaffId]) REFERENCES [StaffMembers] ([Id]) ON DELETE NO ACTION,
        CONSTRAINT [FK_StudentArrivalRecords_Students_StudentId] FOREIGN KEY ([StudentId]) REFERENCES [Students] ([Id]) ON DELETE NO ACTION
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261218040517_Baseline'
)
BEGIN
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
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261218040517_Baseline'
)
BEGIN
    CREATE TABLE [TeachingRosterEntries] (
        [Id] int NOT NULL IDENTITY,
        [SourceKey] varchar(60) NOT NULL,
        [SourceName] nvarchar(100) NOT NULL,
        [AcademicYear] nvarchar(20) NOT NULL,
        [RowNumber] int NOT NULL,
        [IsBlank] bit NOT NULL,
        [StaffName] nvarchar(100) NULL,
        [Subject] nvarchar(100) NULL,
        [GradeLevels] nvarchar(100) NULL,
        [NumberOfClasses] int NULL,
        [ص] int NULL,
        [م] int NULL,
        [بريك] int NULL,
        [Role] int NULL,
        [StaffMemberId] int NULL,
        [MatchNote] nvarchar(300) NULL,
        [CreatedAt] datetime2 NOT NULL,
        CONSTRAINT [PK_TeachingRosterEntries] PRIMARY KEY ([Id]),
        CONSTRAINT [CK_TeachingRoster_Blank] CHECK ([IsBlank] = 0 OR ([StaffName] IS NULL AND [StaffMemberId] IS NULL)),
        CONSTRAINT [CK_TeachingRoster_Role] CHECK ([Role] IS NULL OR [Role] BETWEEN 1 AND 2),
        CONSTRAINT [FK_TeachingRosterEntries_StaffMembers_StaffMemberId] FOREIGN KEY ([StaffMemberId]) REFERENCES [StaffMembers] ([Id]) ON DELETE NO ACTION
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261218040517_Baseline'
)
BEGIN
    CREATE TABLE [TimetableAssignments] (
        [Id] int NOT NULL IDENTITY,
        [SchoolClassId] int NOT NULL,
        [Day] int NOT NULL,
        [TimeSlotId] int NOT NULL,
        [DepartmentId] int NOT NULL,
        [Subject] nvarchar(100) NOT NULL,
        [TeacherId] int NULL,
        [Notes] nvarchar(300) NULL,
        [StartsOn] date NOT NULL,
        [EndedOn] date NULL,
        [EndReason] nvarchar(200) NULL,
        [CreatedBy] nvarchar(150) NULL,
        [UpdatedBy] nvarchar(150) NULL,
        [CreatedAt] datetime2 NOT NULL,
        [UpdatedAt] datetime2 NOT NULL,
        CONSTRAINT [PK_TimetableAssignments] PRIMARY KEY ([Id]),
        CONSTRAINT [CK_Timetable_EndAfterStart] CHECK ([EndedOn] IS NULL OR [EndedOn] >= [StartsOn]),
        CONSTRAINT [CK_Timetable_SchoolDay] CHECK ([Day] BETWEEN 0 AND 4),
        CONSTRAINT [FK_TimetableAssignments_Classes_SchoolClassId] FOREIGN KEY ([SchoolClassId]) REFERENCES [Classes] ([Id]) ON DELETE NO ACTION,
        CONSTRAINT [FK_TimetableAssignments_Departments_DepartmentId] FOREIGN KEY ([DepartmentId]) REFERENCES [Departments] ([Id]) ON DELETE NO ACTION,
        CONSTRAINT [FK_TimetableAssignments_StaffMembers_TeacherId] FOREIGN KEY ([TeacherId]) REFERENCES [StaffMembers] ([Id]) ON DELETE NO ACTION,
        CONSTRAINT [FK_TimetableAssignments_TimeSlots_TimeSlotId] FOREIGN KEY ([TimeSlotId]) REFERENCES [TimeSlots] ([Id]) ON DELETE NO ACTION
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261218040517_Baseline'
)
BEGIN
    CREATE TABLE [WorkloadAssignmentHistory] (
        [Id] bigint NOT NULL IDENTITY,
        [AssignmentId] int NOT NULL,
        [TeacherId] int NOT NULL,
        [WeekStart] date NOT NULL,
        [Change] int NOT NULL,
        [Category] int NOT NULL,
        [PeriodsBefore] int NULL,
        [PeriodsAfter] int NULL,
        [WeekTotalAfter] int NOT NULL,
        [Summary] nvarchar(400) NOT NULL,
        [ChangedAt] datetime2 NOT NULL,
        [ChangedBy] nvarchar(150) NULL,
        CONSTRAINT [PK_WorkloadAssignmentHistory] PRIMARY KEY ([Id]),
        CONSTRAINT [FK_WorkloadAssignmentHistory_StaffMembers_TeacherId] FOREIGN KEY ([TeacherId]) REFERENCES [StaffMembers] ([Id]) ON DELETE CASCADE
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261218040517_Baseline'
)
BEGIN
    CREATE TABLE [OrgUnitDepartments] (
        [OrgUnitId] int NOT NULL,
        [DepartmentId] int NOT NULL,
        [DepartmentSubcategoryId] int NULL,
        CONSTRAINT [PK_OrgUnitDepartments] PRIMARY KEY ([OrgUnitId], [DepartmentId]),
        CONSTRAINT [FK_OrgUnitDepartments_DepartmentSubcategories_DepartmentSubcategoryId] FOREIGN KEY ([DepartmentSubcategoryId]) REFERENCES [DepartmentSubcategories] ([Id]) ON DELETE NO ACTION,
        CONSTRAINT [FK_OrgUnitDepartments_Departments_DepartmentId] FOREIGN KEY ([DepartmentId]) REFERENCES [Departments] ([Id]) ON DELETE NO ACTION,
        CONSTRAINT [FK_OrgUnitDepartments_OrgUnits_OrgUnitId] FOREIGN KEY ([OrgUnitId]) REFERENCES [OrgUnits] ([Id]) ON DELETE CASCADE
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261218040517_Baseline'
)
BEGIN
    CREATE TABLE [StaffPositions] (
        [Id] int NOT NULL IDENTITY,
        [SourceKey] varchar(60) NULL,
        [Title] nvarchar(150) NOT NULL,
        [NormalizedTitle] nvarchar(150) NOT NULL,
        [Description] nvarchar(500) NULL,
        [OrgUnitId] int NOT NULL,
        [RoleType] int NOT NULL,
        [GradeRange] nvarchar(60) NULL,
        [IsActive] bit NOT NULL,
        [SortOrder] int NOT NULL,
        [CreatedAt] datetime2 NOT NULL,
        [UpdatedAt] datetime2 NOT NULL,
        CONSTRAINT [PK_StaffPositions] PRIMARY KEY ([Id]),
        CONSTRAINT [CK_StaffPositions_RoleType] CHECK ([RoleType] BETWEEN 1 AND 12),
        CONSTRAINT [FK_StaffPositions_OrgUnits_OrgUnitId] FOREIGN KEY ([OrgUnitId]) REFERENCES [OrgUnits] ([Id]) ON DELETE NO ACTION
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261218040517_Baseline'
)
BEGIN
    CREATE TABLE [FloorAreaInspections] (
        [Id] int NOT NULL IDENTITY,
        [FloorAreaId] int NOT NULL,
        [FloorId] int NOT NULL,
        [AreaName] nvarchar(150) NOT NULL,
        [AreaKind] int NOT NULL,
        [SchoolClassId] int NULL,
        [AcademicYearId] int NULL,
        [Date] date NOT NULL,
        [TimeSlotId] int NOT NULL,
        [SessionLabel] nvarchar(100) NOT NULL,
        [SessionStart] time NOT NULL,
        [Round] int NOT NULL,
        [ScheduledTime] time NOT NULL,
        [Status] int NOT NULL,
        [StartedAt] datetime2 NOT NULL,
        [CompletedAt] datetime2 NULL,
        [InspectorStaffId] int NULL,
        [InspectorName] nvarchar(150) NULL,
        [CompletedBy] nvarchar(150) NULL,
        [Observations] nvarchar(2000) NULL,
        [IssueCount] int NOT NULL,
        [IssueSummary] nvarchar(2000) NULL,
        [UpdatedBy] nvarchar(150) NULL,
        [CreatedAt] datetime2 NOT NULL,
        [UpdatedAt] datetime2 NOT NULL,
        CONSTRAINT [PK_FloorAreaInspections] PRIMARY KEY ([Id]),
        CONSTRAINT [CK_FloorAreaInspections_Completed] CHECK (([Status] = 2 AND [CompletedAt] IS NOT NULL) OR ([Status] = 1 AND [CompletedAt] IS NULL)),
        CONSTRAINT [CK_FloorAreaInspections_Round] CHECK ([Round] BETWEEN 1 AND 3),
        CONSTRAINT [FK_FloorAreaInspections_AcademicYears_AcademicYearId] FOREIGN KEY ([AcademicYearId]) REFERENCES [AcademicYears] ([Id]) ON DELETE NO ACTION,
        CONSTRAINT [FK_FloorAreaInspections_FloorAreas_FloorAreaId] FOREIGN KEY ([FloorAreaId]) REFERENCES [FloorAreas] ([Id]) ON DELETE NO ACTION,
        CONSTRAINT [FK_FloorAreaInspections_SchoolFloors_FloorId] FOREIGN KEY ([FloorId]) REFERENCES [SchoolFloors] ([Id]) ON DELETE NO ACTION,
        CONSTRAINT [FK_FloorAreaInspections_StaffMembers_InspectorStaffId] FOREIGN KEY ([InspectorStaffId]) REFERENCES [StaffMembers] ([Id]) ON DELETE NO ACTION,
        CONSTRAINT [FK_FloorAreaInspections_TimeSlots_TimeSlotId] FOREIGN KEY ([TimeSlotId]) REFERENCES [TimeSlots] ([Id]) ON DELETE NO ACTION
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261218040517_Baseline'
)
BEGIN
    CREATE TABLE [StudentMovements] (
        [Id] int NOT NULL IDENTITY,
        [StudentId] int NOT NULL,
        [Date] date NOT NULL,
        [FromClassId] int NOT NULL,
        [FromAreaId] int NULL,
        [FromFloorId] int NULL,
        [ToAreaId] int NULL,
        [ToFloorId] int NULL,
        [ToName] nvarchar(150) NOT NULL,
        [IsCustomDestination] bit NOT NULL,
        [ExitAt] datetime2 NOT NULL,
        [ReturnAt] datetime2 NULL,
        [Notes] nvarchar(500) NULL,
        [RecordedByStaffId] int NULL,
        [RecordedBy] nvarchar(150) NULL,
        [ReturnedByStaffId] int NULL,
        [ReturnedBy] nvarchar(150) NULL,
        [VoidedAt] datetime2 NULL,
        [VoidedBy] nvarchar(150) NULL,
        [VoidReason] nvarchar(500) NULL,
        [CreatedAt] datetime2 NOT NULL,
        [UpdatedAt] datetime2 NOT NULL,
        CONSTRAINT [PK_StudentMovements] PRIMARY KEY ([Id]),
        CONSTRAINT [CK_StudentMovements_ReturnAfterExit] CHECK ([ReturnAt] IS NULL OR [ReturnAt] > [ExitAt]),
        CONSTRAINT [FK_StudentMovements_Classes_FromClassId] FOREIGN KEY ([FromClassId]) REFERENCES [Classes] ([Id]) ON DELETE NO ACTION,
        CONSTRAINT [FK_StudentMovements_FloorAreas_FromAreaId] FOREIGN KEY ([FromAreaId]) REFERENCES [FloorAreas] ([Id]) ON DELETE NO ACTION,
        CONSTRAINT [FK_StudentMovements_FloorAreas_ToAreaId] FOREIGN KEY ([ToAreaId]) REFERENCES [FloorAreas] ([Id]) ON DELETE NO ACTION,
        CONSTRAINT [FK_StudentMovements_SchoolFloors_FromFloorId] FOREIGN KEY ([FromFloorId]) REFERENCES [SchoolFloors] ([Id]) ON DELETE NO ACTION,
        CONSTRAINT [FK_StudentMovements_SchoolFloors_ToFloorId] FOREIGN KEY ([ToFloorId]) REFERENCES [SchoolFloors] ([Id]) ON DELETE NO ACTION,
        CONSTRAINT [FK_StudentMovements_Students_StudentId] FOREIGN KEY ([StudentId]) REFERENCES [Students] ([Id]) ON DELETE NO ACTION
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261218040517_Baseline'
)
BEGIN
    CREATE TABLE [PtcClassTeachers] (
        [Id] int NOT NULL IDENTITY,
        [PtcClassScheduleId] int NOT NULL,
        [StaffMemberId] int NOT NULL,
        [DepartmentId] int NOT NULL,
        [SubjectName] nvarchar(100) NOT NULL,
        [Status] int NOT NULL,
        [AssignedBy] nvarchar(150) NULL,
        [RemovedAt] datetime2 NULL,
        [RemovedBy] nvarchar(150) NULL,
        [CreatedAt] datetime2 NOT NULL,
        [UpdatedAt] datetime2 NOT NULL,
        CONSTRAINT [PK_PtcClassTeachers] PRIMARY KEY ([Id]),
        CONSTRAINT [CK_PtcClassTeachers_Removed] CHECK (([Status] = 2 AND [RemovedAt] IS NOT NULL) OR ([Status] <> 2 AND [RemovedAt] IS NULL)),
        CONSTRAINT [CK_PtcClassTeachers_Status] CHECK ([Status] BETWEEN 1 AND 2),
        CONSTRAINT [FK_PtcClassTeachers_Departments_DepartmentId] FOREIGN KEY ([DepartmentId]) REFERENCES [Departments] ([Id]) ON DELETE NO ACTION,
        CONSTRAINT [FK_PtcClassTeachers_PtcClassSchedules_PtcClassScheduleId] FOREIGN KEY ([PtcClassScheduleId]) REFERENCES [PtcClassSchedules] ([Id]) ON DELETE NO ACTION,
        CONSTRAINT [FK_PtcClassTeachers_StaffMembers_StaffMemberId] FOREIGN KEY ([StaffMemberId]) REFERENCES [StaffMembers] ([Id]) ON DELETE NO ACTION
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261218040517_Baseline'
)
BEGIN
    CREATE TABLE [PtcRounds] (
        [Id] int NOT NULL IDENTITY,
        [PtcClassScheduleId] int NOT NULL,
        [RoundNumber] int NOT NULL,
        [StartTime] time NOT NULL,
        [EndTime] time NOT NULL,
        [Capacity] int NOT NULL,
        [MeetingDurationMinutes] int NOT NULL,
        [TransitionDurationMinutes] int NOT NULL,
        [Status] int NOT NULL,
        [CreatedAt] datetime2 NOT NULL,
        [UpdatedAt] datetime2 NOT NULL,
        CONSTRAINT [PK_PtcRounds] PRIMARY KEY ([Id]),
        CONSTRAINT [CK_PtcRounds_Capacity] CHECK ([Capacity] >= 1),
        CONSTRAINT [CK_PtcRounds_Durations] CHECK ([MeetingDurationMinutes] >= 1 AND [TransitionDurationMinutes] >= 0),
        CONSTRAINT [CK_PtcRounds_EndAfterStart] CHECK ([EndTime] > [StartTime]),
        CONSTRAINT [CK_PtcRounds_Number] CHECK ([RoundNumber] >= 1),
        CONSTRAINT [CK_PtcRounds_Status] CHECK ([Status] BETWEEN 1 AND 3),
        CONSTRAINT [FK_PtcRounds_PtcClassSchedules_PtcClassScheduleId] FOREIGN KEY ([PtcClassScheduleId]) REFERENCES [PtcClassSchedules] ([Id]) ON DELETE NO ACTION
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261218040517_Baseline'
)
BEGIN
    CREATE TABLE [BelongingsChanges] (
        [Id] bigint NOT NULL IDENTITY,
        [BelongingsRecordId] int NOT NULL,
        [AcademicMaterialRecordId] int NULL,
        [Item] nvarchar(40) NOT NULL,
        [Context] nvarchar(200) NULL,
        [Before] nvarchar(300) NULL,
        [After] nvarchar(300) NULL,
        [ChangedAt] datetime2 NOT NULL,
        [ChangedBy] nvarchar(150) NULL,
        CONSTRAINT [PK_BelongingsChanges] PRIMARY KEY ([Id]),
        CONSTRAINT [FK_BelongingsChanges_BelongingsRecords_BelongingsRecordId] FOREIGN KEY ([BelongingsRecordId]) REFERENCES [BelongingsRecords] ([Id]) ON DELETE CASCADE
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261218040517_Baseline'
)
BEGIN
    CREATE TABLE [BelongingsNoteHistory] (
        [Id] bigint NOT NULL IDENTITY,
        [BelongingsRecordId] int NOT NULL,
        [PreviousNotes] nvarchar(2000) NULL,
        [ChangedAt] datetime2 NOT NULL,
        [ChangedBy] nvarchar(150) NULL,
        CONSTRAINT [PK_BelongingsNoteHistory] PRIMARY KEY ([Id]),
        CONSTRAINT [FK_BelongingsNoteHistory_BelongingsRecords_BelongingsRecordId] FOREIGN KEY ([BelongingsRecordId]) REFERENCES [BelongingsRecords] ([Id]) ON DELETE CASCADE
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261218040517_Baseline'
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
    WHERE [MigrationId] = N'20261218040517_Baseline'
)
BEGIN
    CREATE TABLE [WithdrawalClearances] (
        [Id] int NOT NULL IDENTITY,
        [WithdrawalId] int NOT NULL,
        [DepartmentId] int NOT NULL,
        [DepartmentName] nvarchar(100) NOT NULL,
        [BlocksApproval] bit NOT NULL,
        [Status] tinyint NOT NULL,
        [Note] nvarchar(500) NULL,
        [DecidedBy] nvarchar(150) NULL,
        [DecidedByStaffId] int NULL,
        [DecidedAt] datetime2 NULL,
        CONSTRAINT [PK_WithdrawalClearances] PRIMARY KEY ([Id]),
        CONSTRAINT [CK_WithdrawalClearances_Status] CHECK ([Status] BETWEEN 1 AND 4),
        CONSTRAINT [FK_WithdrawalClearances_ClearanceDepartments_DepartmentId] FOREIGN KEY ([DepartmentId]) REFERENCES [ClearanceDepartments] ([Id]) ON DELETE NO ACTION,
        CONSTRAINT [FK_WithdrawalClearances_StudentWithdrawals_WithdrawalId] FOREIGN KEY ([WithdrawalId]) REFERENCES [StudentWithdrawals] ([Id]) ON DELETE NO ACTION
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261218040517_Baseline'
)
BEGIN
    CREATE TABLE [StudentDocuments] (
        [Id] int NOT NULL IDENTITY,
        [StudentId] int NULL,
        [ApplicationId] int NULL,
        [TypeId] int NOT NULL,
        [Status] tinyint NOT NULL,
        [OriginalSeen] bit NOT NULL,
        [IsComputerIssued] bit NULL,
        [DocumentNumber] nvarchar(60) NULL,
        [ExpiryDate] date NULL,
        [Note] nvarchar(500) NULL,
        [StatusNote] nvarchar(500) NULL,
        [StatusAt] datetime2 NULL,
        [StatusBy] nvarchar(150) NULL,
        [FileName] nvarchar(200) NULL,
        [Extension] nvarchar(10) NULL,
        [SizeBytes] bigint NULL,
        [StoredName] nvarchar(32) NULL,
        [Sha256] nvarchar(64) NULL,
        [UploadedAt] datetime2 NULL,
        [UploadedBy] nvarchar(150) NULL,
        [RemovedAt] datetime2 NULL,
        [RemovedBy] nvarchar(150) NULL,
        [RemovedReason] nvarchar(500) NULL,
        [CreatedAt] datetime2 NOT NULL,
        [UpdatedAt] datetime2 NOT NULL,
        CONSTRAINT [PK_StudentDocuments] PRIMARY KEY ([Id]),
        CONSTRAINT [CK_StudentDocuments_Owner] CHECK (([StudentId] IS NOT NULL AND [ApplicationId] IS NULL) OR ([StudentId] IS NULL AND [ApplicationId] IS NOT NULL)),
        CONSTRAINT [CK_StudentDocuments_Status] CHECK ([Status] BETWEEN 1 AND 4),
        CONSTRAINT [FK_StudentDocuments_AdmissionApplications_ApplicationId] FOREIGN KEY ([ApplicationId]) REFERENCES [AdmissionApplications] ([Id]) ON DELETE NO ACTION,
        CONSTRAINT [FK_StudentDocuments_StudentDocumentTypes_TypeId] FOREIGN KEY ([TypeId]) REFERENCES [StudentDocumentTypes] ([Id]) ON DELETE NO ACTION,
        CONSTRAINT [FK_StudentDocuments_Students_StudentId] FOREIGN KEY ([StudentId]) REFERENCES [Students] ([Id]) ON DELETE NO ACTION
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261218040517_Baseline'
)
BEGIN
    CREATE TABLE [AspNetUserClaims] (
        [Id] int NOT NULL IDENTITY,
        [UserId] nvarchar(450) NOT NULL,
        [ClaimType] nvarchar(max) NULL,
        [ClaimValue] nvarchar(max) NULL,
        CONSTRAINT [PK_AspNetUserClaims] PRIMARY KEY ([Id]),
        CONSTRAINT [FK_AspNetUserClaims_AspNetUsers_UserId] FOREIGN KEY ([UserId]) REFERENCES [AspNetUsers] ([Id]) ON DELETE CASCADE
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261218040517_Baseline'
)
BEGIN
    CREATE TABLE [AspNetUserLogins] (
        [LoginProvider] nvarchar(450) NOT NULL,
        [ProviderKey] nvarchar(450) NOT NULL,
        [ProviderDisplayName] nvarchar(max) NULL,
        [UserId] nvarchar(450) NOT NULL,
        CONSTRAINT [PK_AspNetUserLogins] PRIMARY KEY ([LoginProvider], [ProviderKey]),
        CONSTRAINT [FK_AspNetUserLogins_AspNetUsers_UserId] FOREIGN KEY ([UserId]) REFERENCES [AspNetUsers] ([Id]) ON DELETE CASCADE
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261218040517_Baseline'
)
BEGIN
    CREATE TABLE [AspNetUserRoles] (
        [UserId] nvarchar(450) NOT NULL,
        [RoleId] nvarchar(450) NOT NULL,
        CONSTRAINT [PK_AspNetUserRoles] PRIMARY KEY ([UserId], [RoleId]),
        CONSTRAINT [FK_AspNetUserRoles_AspNetRoles_RoleId] FOREIGN KEY ([RoleId]) REFERENCES [AspNetRoles] ([Id]) ON DELETE CASCADE,
        CONSTRAINT [FK_AspNetUserRoles_AspNetUsers_UserId] FOREIGN KEY ([UserId]) REFERENCES [AspNetUsers] ([Id]) ON DELETE CASCADE
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261218040517_Baseline'
)
BEGIN
    CREATE TABLE [AspNetUserTokens] (
        [UserId] nvarchar(450) NOT NULL,
        [LoginProvider] nvarchar(450) NOT NULL,
        [Name] nvarchar(450) NOT NULL,
        [Value] nvarchar(max) NULL,
        CONSTRAINT [PK_AspNetUserTokens] PRIMARY KEY ([UserId], [LoginProvider], [Name]),
        CONSTRAINT [FK_AspNetUserTokens_AspNetUsers_UserId] FOREIGN KEY ([UserId]) REFERENCES [AspNetUsers] ([Id]) ON DELETE CASCADE
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261218040517_Baseline'
)
BEGIN
    CREATE TABLE [ClinicAccountGrants] (
        [Id] int NOT NULL IDENTITY,
        [AccountId] nvarchar(450) NOT NULL,
        [Permission] int NOT NULL,
        [Reason] nvarchar(300) NOT NULL,
        [GrantedAt] datetime2 NOT NULL,
        [GrantedBy] nvarchar(150) NOT NULL,
        [RevokedAt] datetime2 NULL,
        [RevokedBy] nvarchar(150) NULL,
        [RevokedReason] nvarchar(300) NULL,
        CONSTRAINT [PK_ClinicAccountGrants] PRIMARY KEY ([Id]),
        CONSTRAINT [CK_ClinicAccountGrants_Permission] CHECK ([Permission] BETWEEN 1 AND 99),
        CONSTRAINT [CK_ClinicAccountGrants_Revoked] CHECK (([RevokedAt] IS NULL AND [RevokedBy] IS NULL AND [RevokedReason] IS NULL) OR ([RevokedAt] IS NOT NULL AND [RevokedBy] IS NOT NULL AND [RevokedReason] IS NOT NULL)),
        CONSTRAINT [FK_ClinicAccountGrants_AspNetUsers_AccountId] FOREIGN KEY ([AccountId]) REFERENCES [AspNetUsers] ([Id])
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261218040517_Baseline'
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
    WHERE [MigrationId] = N'20261218040517_Baseline'
)
BEGIN
    CREATE TABLE [DutyAssignmentClasses] (
        [DutyAssignmentId] int NOT NULL,
        [SchoolClassId] int NOT NULL,
        CONSTRAINT [PK_DutyAssignmentClasses] PRIMARY KEY ([DutyAssignmentId], [SchoolClassId]),
        CONSTRAINT [FK_DutyAssignmentClasses_Classes_SchoolClassId] FOREIGN KEY ([SchoolClassId]) REFERENCES [Classes] ([Id]) ON DELETE NO ACTION,
        CONSTRAINT [FK_DutyAssignmentClasses_DutyAssignments_DutyAssignmentId] FOREIGN KEY ([DutyAssignmentId]) REFERENCES [DutyAssignments] ([Id]) ON DELETE CASCADE
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261218040517_Baseline'
)
BEGIN
    CREATE TABLE [DutyBackupResponses] (
        [Id] int NOT NULL IDENTITY,
        [DutyAssignmentId] int NOT NULL,
        [StaffMemberId] int NOT NULL,
        [Response] int NOT NULL,
        [Note] nvarchar(500) NULL,
        [RecordedAt] datetime2 NOT NULL,
        [RecordedBy] nvarchar(150) NULL,
        CONSTRAINT [PK_DutyBackupResponses] PRIMARY KEY ([Id]),
        CONSTRAINT [FK_DutyBackupResponses_DutyAssignments_DutyAssignmentId] FOREIGN KEY ([DutyAssignmentId]) REFERENCES [DutyAssignments] ([Id]) ON DELETE CASCADE,
        CONSTRAINT [FK_DutyBackupResponses_StaffMembers_StaffMemberId] FOREIGN KEY ([StaffMemberId]) REFERENCES [StaffMembers] ([Id]) ON DELETE NO ACTION
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261218040517_Baseline'
)
BEGIN
    CREATE TABLE [DutyStaffAssignments] (
        [Id] int NOT NULL IDENTITY,
        [DutyAssignmentId] int NOT NULL,
        [StaffMemberId] int NOT NULL,
        [Role] int NOT NULL,
        [Attendance] int NOT NULL,
        [BackupStatus] int NOT NULL,
        [IsCurrent] bit NOT NULL,
        [AssignedAt] datetime2 NOT NULL,
        [EndedAt] datetime2 NULL,
        [EndReason] nvarchar(200) NULL,
        [AssignedBy] nvarchar(150) NULL,
        CONSTRAINT [PK_DutyStaffAssignments] PRIMARY KEY ([Id]),
        CONSTRAINT [CK_DutyStaffAssignments_Role] CHECK ([Role] IN (1, 2)),
        CONSTRAINT [FK_DutyStaffAssignments_DutyAssignments_DutyAssignmentId] FOREIGN KEY ([DutyAssignmentId]) REFERENCES [DutyAssignments] ([Id]) ON DELETE CASCADE,
        CONSTRAINT [FK_DutyStaffAssignments_StaffMembers_StaffMemberId] FOREIGN KEY ([StaffMemberId]) REFERENCES [StaffMembers] ([Id]) ON DELETE NO ACTION
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261218040517_Baseline'
)
BEGIN
    CREATE TABLE [HrRequests] (
        [Id] int NOT NULL IDENTITY,
        [StaffMemberId] int NOT NULL,
        [Type] int NOT NULL,
        [Subject] nvarchar(150) NOT NULL,
        [Details] nvarchar(2000) NULL,
        [StaffDocumentTypeId] int NULL,
        [DutyAssignmentId] int NULL,
        [Status] int NOT NULL,
        [SubmittedAt] datetime2 NOT NULL,
        [LastSubmittedAt] datetime2 NOT NULL,
        [DecidedAt] datetime2 NULL,
        [DecidedBy] nvarchar(150) NULL,
        [DecidedByStaffId] int NULL,
        [DecisionNote] nvarchar(1000) NULL,
        [CreatedBy] nvarchar(150) NULL,
        [CreatedAt] datetime2 NOT NULL,
        [UpdatedAt] datetime2 NOT NULL,
        CONSTRAINT [PK_HrRequests] PRIMARY KEY ([Id]),
        CONSTRAINT [CK_HrRequests_Status] CHECK ([Status] BETWEEN 1 AND 5),
        CONSTRAINT [CK_HrRequests_Type] CHECK ([Type] BETWEEN 1 AND 7),
        CONSTRAINT [FK_HrRequests_DutyAssignments_DutyAssignmentId] FOREIGN KEY ([DutyAssignmentId]) REFERENCES [DutyAssignments] ([Id]) ON DELETE NO ACTION,
        CONSTRAINT [FK_HrRequests_StaffDocumentTypes_StaffDocumentTypeId] FOREIGN KEY ([StaffDocumentTypeId]) REFERENCES [StaffDocumentTypes] ([Id]) ON DELETE NO ACTION,
        CONSTRAINT [FK_HrRequests_StaffMembers_StaffMemberId] FOREIGN KEY ([StaffMemberId]) REFERENCES [StaffMembers] ([Id]) ON DELETE NO ACTION
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261218040517_Baseline'
)
BEGIN
    CREATE TABLE [MorningRevisionRecords] (
        [Id] int NOT NULL IDENTITY,
        [DutyAssignmentId] int NOT NULL,
        [SchoolClassId] int NOT NULL,
        [TeacherId] int NOT NULL,
        [Lesson] nvarchar(200) NOT NULL,
        [EntryTime] time NULL,
        [ExitTime] time NULL,
        [CreatedBy] nvarchar(150) NULL,
        [UpdatedBy] nvarchar(150) NULL,
        [CreatedAt] datetime2 NOT NULL,
        [UpdatedAt] datetime2 NOT NULL,
        CONSTRAINT [PK_MorningRevisionRecords] PRIMARY KEY ([Id]),
        CONSTRAINT [CK_MorningRevision_ExitAfterEntry] CHECK ([EntryTime] IS NULL OR [ExitTime] IS NULL OR [ExitTime] > [EntryTime]),
        CONSTRAINT [FK_MorningRevisionRecords_Classes_SchoolClassId] FOREIGN KEY ([SchoolClassId]) REFERENCES [Classes] ([Id]) ON DELETE NO ACTION,
        CONSTRAINT [FK_MorningRevisionRecords_DutyAssignments_DutyAssignmentId] FOREIGN KEY ([DutyAssignmentId]) REFERENCES [DutyAssignments] ([Id]) ON DELETE NO ACTION,
        CONSTRAINT [FK_MorningRevisionRecords_StaffMembers_TeacherId] FOREIGN KEY ([TeacherId]) REFERENCES [StaffMembers] ([Id]) ON DELETE NO ACTION
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261218040517_Baseline'
)
BEGIN
    CREATE TABLE [TeacherWorkloadAssignments] (
        [Id] int NOT NULL IDENTITY,
        [TeacherId] int NOT NULL,
        [WeekStart] date NOT NULL,
        [Category] int NOT NULL,
        [Periods] int NOT NULL,
        [SchoolClassId] int NULL,
        [DutyAssignmentId] int NULL,
        [Description] nvarchar(200) NULL,
        [Day] int NULL,
        [TimeSlotId] int NULL,
        [CreatedAt] datetime2 NOT NULL,
        [UpdatedAt] datetime2 NOT NULL,
        CONSTRAINT [PK_TeacherWorkloadAssignments] PRIMARY KEY ([Id]),
        CONSTRAINT [CK_TeacherWorkloadAssignments_Category] CHECK ([Category] BETWEEN 1 AND 4),
        CONSTRAINT [CK_TeacherWorkloadAssignments_ClassNeedsClass] CHECK ([Category] <> 1 OR [SchoolClassId] IS NOT NULL),
        CONSTRAINT [CK_TeacherWorkloadAssignments_DutyLink] CHECK ([DutyAssignmentId] IS NULL OR [Category] = 3),
        CONSTRAINT [CK_TeacherWorkloadAssignments_Periods] CHECK ([Periods] BETWEEN 1 AND 24),
        CONSTRAINT [CK_TeacherWorkloadAssignments_Slot] CHECK (([Day] IS NULL AND [TimeSlotId] IS NULL) OR ([Day] BETWEEN 0 AND 4 AND [TimeSlotId] IS NOT NULL AND [Periods] = 1)),
        CONSTRAINT [FK_TeacherWorkloadAssignments_Classes_SchoolClassId] FOREIGN KEY ([SchoolClassId]) REFERENCES [Classes] ([Id]) ON DELETE NO ACTION,
        CONSTRAINT [FK_TeacherWorkloadAssignments_DutyAssignments_DutyAssignmentId] FOREIGN KEY ([DutyAssignmentId]) REFERENCES [DutyAssignments] ([Id]) ON DELETE NO ACTION,
        CONSTRAINT [FK_TeacherWorkloadAssignments_StaffMembers_TeacherId] FOREIGN KEY ([TeacherId]) REFERENCES [StaffMembers] ([Id]) ON DELETE NO ACTION,
        CONSTRAINT [FK_TeacherWorkloadAssignments_TimeSlots_TimeSlotId] FOREIGN KEY ([TimeSlotId]) REFERENCES [TimeSlots] ([Id]) ON DELETE NO ACTION
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261218040517_Baseline'
)
BEGIN
    CREATE TABLE [FloorLessonChecks] (
        [Id] int NOT NULL IDENTITY,
        [SessionId] int NOT NULL,
        [CheckNumber] int NOT NULL,
        [ScheduledTime] time NOT NULL,
        [SubmittedAt] datetime2 NOT NULL,
        [SubmittedByStaffId] int NULL,
        [SubmittedBy] nvarchar(150) NULL,
        [TeacherArrival] int NULL,
        [TeacherArrivedAt] time NULL,
        [MaterialsReady] bit NULL,
        [AttendanceTaken] int NULL,
        [ClassroomReady] bit NULL,
        [ReadinessIssue] nvarchar(1000) NULL,
        [NeedsAssistance] bit NULL,
        [AssistanceDetails] nvarchar(1000) NULL,
        [ClassroomStable] bit NULL,
        [TeachingProperly] bit NULL,
        [LessonProgressing] bit NULL,
        [ProgressNotes] nvarchar(1000) NULL,
        [ClassroomClean] bit NULL,
        [CleanlinessIssue] nvarchar(1000) NULL,
        [EverythingInOrder] bit NULL,
        [ProblemsOccurred] bit NULL,
        [ProblemDetails] nvarchar(1000) NULL,
        [TeacherPresent] bit NULL,
        [Notes] nvarchar(1000) NULL,
        [IssueCount] int NOT NULL,
        [UpdatedAt] datetime2 NULL,
        [UpdatedByStaffId] int NULL,
        [UpdatedBy] nvarchar(150) NULL,
        [EditCount] int NOT NULL,
        [VoidedAt] datetime2 NULL,
        [VoidedByStaffId] int NULL,
        [VoidedBy] nvarchar(150) NULL,
        [VoidReason] nvarchar(500) NULL,
        CONSTRAINT [PK_FloorLessonChecks] PRIMARY KEY ([Id]),
        CONSTRAINT [CK_FloorLessonChecks_LateHasTime] CHECK ([TeacherArrivedAt] IS NULL OR [TeacherArrival] = 2),
        CONSTRAINT [CK_FloorLessonChecks_Number] CHECK ([CheckNumber] BETWEEN 1 AND 3),
        CONSTRAINT [CK_FloorLessonChecks_VoidHasReason] CHECK ([VoidedAt] IS NULL OR [VoidReason] IS NOT NULL),
        CONSTRAINT [FK_FloorLessonChecks_FloorLessonSessions_SessionId] FOREIGN KEY ([SessionId]) REFERENCES [FloorLessonSessions] ([Id]) ON DELETE NO ACTION,
        CONSTRAINT [FK_FloorLessonChecks_StaffMembers_SubmittedByStaffId] FOREIGN KEY ([SubmittedByStaffId]) REFERENCES [StaffMembers] ([Id]) ON DELETE NO ACTION,
        CONSTRAINT [FK_FloorLessonChecks_StaffMembers_UpdatedByStaffId] FOREIGN KEY ([UpdatedByStaffId]) REFERENCES [StaffMembers] ([Id]) ON DELETE NO ACTION,
        CONSTRAINT [FK_FloorLessonChecks_StaffMembers_VoidedByStaffId] FOREIGN KEY ([VoidedByStaffId]) REFERENCES [StaffMembers] ([Id]) ON DELETE NO ACTION
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261218040517_Baseline'
)
BEGIN
    CREATE TABLE [FloorLessonExits] (
        [Id] int NOT NULL IDENTITY,
        [SessionId] int NOT NULL,
        [StudentCount] int NOT NULL,
        [Destination] int NOT NULL,
        [DestinationName] nvarchar(100) NOT NULL,
        [ExitTime] time NOT NULL,
        [Notes] nvarchar(500) NULL,
        [RecordedByStaffId] int NULL,
        [RecordedBy] nvarchar(150) NULL,
        [CreatedAt] datetime2 NOT NULL,
        [UpdatedAt] datetime2 NULL,
        [UpdatedByStaffId] int NULL,
        [UpdatedBy] nvarchar(150) NULL,
        [EditCount] int NOT NULL,
        [VoidedAt] datetime2 NULL,
        [VoidedByStaffId] int NULL,
        [VoidedBy] nvarchar(150) NULL,
        [VoidReason] nvarchar(500) NULL,
        CONSTRAINT [PK_FloorLessonExits] PRIMARY KEY ([Id]),
        CONSTRAINT [CK_FloorLessonExits_Count] CHECK ([StudentCount] BETWEEN 1 AND 60),
        CONSTRAINT [CK_FloorLessonExits_VoidHasReason] CHECK ([VoidedAt] IS NULL OR [VoidReason] IS NOT NULL),
        CONSTRAINT [FK_FloorLessonExits_FloorLessonSessions_SessionId] FOREIGN KEY ([SessionId]) REFERENCES [FloorLessonSessions] ([Id]) ON DELETE NO ACTION,
        CONSTRAINT [FK_FloorLessonExits_StaffMembers_RecordedByStaffId] FOREIGN KEY ([RecordedByStaffId]) REFERENCES [StaffMembers] ([Id]) ON DELETE NO ACTION,
        CONSTRAINT [FK_FloorLessonExits_StaffMembers_UpdatedByStaffId] FOREIGN KEY ([UpdatedByStaffId]) REFERENCES [StaffMembers] ([Id]) ON DELETE NO ACTION,
        CONSTRAINT [FK_FloorLessonExits_StaffMembers_VoidedByStaffId] FOREIGN KEY ([VoidedByStaffId]) REFERENCES [StaffMembers] ([Id]) ON DELETE NO ACTION
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261218040517_Baseline'
)
BEGIN
    CREATE TABLE [FloorReportEvents] (
        [Id] bigint NOT NULL IDENTITY,
        [FloorReportId] int NOT NULL,
        [Action] int NOT NULL,
        [StatusAfter] int NOT NULL,
        [RecipientAfter] int NULL,
        [RecipientStaffIdAfter] int NULL,
        [Note] nvarchar(1000) NULL,
        [ByStaffId] int NULL,
        [By] nvarchar(150) NULL,
        [At] datetime2 NOT NULL,
        CONSTRAINT [PK_FloorReportEvents] PRIMARY KEY ([Id]),
        CONSTRAINT [FK_FloorReportEvents_FloorReports_FloorReportId] FOREIGN KEY ([FloorReportId]) REFERENCES [FloorReports] ([Id]) ON DELETE NO ACTION
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261218040517_Baseline'
)
BEGIN
    CREATE TABLE [FloorStaffClasses] (
        [FloorStaffAssignmentId] int NOT NULL,
        [SchoolClassId] int NOT NULL,
        CONSTRAINT [PK_FloorStaffClasses] PRIMARY KEY ([FloorStaffAssignmentId], [SchoolClassId]),
        CONSTRAINT [FK_FloorStaffClasses_Classes_SchoolClassId] FOREIGN KEY ([SchoolClassId]) REFERENCES [Classes] ([Id]) ON DELETE NO ACTION,
        CONSTRAINT [FK_FloorStaffClasses_FloorStaffAssignments_FloorStaffAssignmentId] FOREIGN KEY ([FloorStaffAssignmentId]) REFERENCES [FloorStaffAssignments] ([Id]) ON DELETE CASCADE
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261218040517_Baseline'
)
BEGIN
    CREATE TABLE [FloorTicketEvents] (
        [Id] bigint NOT NULL IDENTITY,
        [FloorTicketId] int NOT NULL,
        [Action] int NOT NULL,
        [StatusAfter] int NOT NULL,
        [AssignedAfterId] int NULL,
        [Note] nvarchar(1000) NULL,
        [ByStaffId] int NULL,
        [By] nvarchar(150) NULL,
        [At] datetime2 NOT NULL,
        CONSTRAINT [PK_FloorTicketEvents] PRIMARY KEY ([Id]),
        CONSTRAINT [FK_FloorTicketEvents_FloorTickets_FloorTicketId] FOREIGN KEY ([FloorTicketId]) REFERENCES [FloorTickets] ([Id]) ON DELETE NO ACTION
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261218040517_Baseline'
)
BEGIN
    CREATE TABLE [IncidentActions] (
        [Id] int NOT NULL IDENTITY,
        [IncidentId] int NOT NULL,
        [SortOrder] int NOT NULL,
        [ActionItem] nvarchar(200) NOT NULL,
        [Finding] nvarchar(4000) NOT NULL,
        [Details] nvarchar(4000) NULL,
        [Status] int NOT NULL,
        [UpdatedAt] datetime2 NOT NULL,
        [UpdatedBy] nvarchar(150) NULL,
        CONSTRAINT [PK_IncidentActions] PRIMARY KEY ([Id]),
        CONSTRAINT [CK_IncidentActions_Status] CHECK ([Status] BETWEEN 1 AND 5),
        CONSTRAINT [FK_IncidentActions_Incidents_IncidentId] FOREIGN KEY ([IncidentId]) REFERENCES [Incidents] ([Id]) ON DELETE CASCADE
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261218040517_Baseline'
)
BEGIN
    CREATE TABLE [IncidentHistory] (
        [Id] bigint NOT NULL IDENTITY,
        [IncidentId] int NOT NULL,
        [Action] nvarchar(100) NOT NULL,
        [Details] nvarchar(2000) NULL,
        [At] datetime2 NOT NULL,
        [By] nvarchar(150) NULL,
        CONSTRAINT [PK_IncidentHistory] PRIMARY KEY ([Id]),
        CONSTRAINT [FK_IncidentHistory_Incidents_IncidentId] FOREIGN KEY ([IncidentId]) REFERENCES [Incidents] ([Id]) ON DELETE CASCADE
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261218040517_Baseline'
)
BEGIN
    CREATE TABLE [IncidentStudents] (
        [Id] int NOT NULL IDENTITY,
        [IncidentId] int NOT NULL,
        [StudentId] int NOT NULL,
        [SchoolClassId] int NOT NULL,
        [Role] int NOT NULL,
        [RoleOther] nvarchar(100) NULL,
        [Involvement] nvarchar(4000) NOT NULL,
        [SortOrder] int NOT NULL,
        CONSTRAINT [PK_IncidentStudents] PRIMARY KEY ([Id]),
        CONSTRAINT [CK_IncidentStudents_Role] CHECK ([Role] BETWEEN 1 AND 5),
        CONSTRAINT [FK_IncidentStudents_Classes_SchoolClassId] FOREIGN KEY ([SchoolClassId]) REFERENCES [Classes] ([Id]) ON DELETE NO ACTION,
        CONSTRAINT [FK_IncidentStudents_Incidents_IncidentId] FOREIGN KEY ([IncidentId]) REFERENCES [Incidents] ([Id]) ON DELETE CASCADE,
        CONSTRAINT [FK_IncidentStudents_Students_StudentId] FOREIGN KEY ([StudentId]) REFERENCES [Students] ([Id]) ON DELETE NO ACTION
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261218040517_Baseline'
)
BEGIN
    CREATE TABLE [IncidentTimelineEntries] (
        [Id] int NOT NULL IDENTITY,
        [IncidentId] int NOT NULL,
        [SortOrder] int NOT NULL,
        [TimePeriod] nvarchar(150) NOT NULL,
        [Time] time NULL,
        [Location] nvarchar(150) NOT NULL,
        [OthersPresent] nvarchar(300) NULL,
        [Account] nvarchar(4000) NOT NULL,
        CONSTRAINT [PK_IncidentTimelineEntries] PRIMARY KEY ([Id]),
        CONSTRAINT [FK_IncidentTimelineEntries_Incidents_IncidentId] FOREIGN KEY ([IncidentId]) REFERENCES [Incidents] ([Id]) ON DELETE CASCADE
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261218040517_Baseline'
)
BEGIN
    CREATE TABLE [TaskAttachments] (
        [Id] int NOT NULL IDENTITY,
        [TaskId] int NULL,
        [Purpose] int NOT NULL,
        [StagingKey] uniqueidentifier NOT NULL,
        [FileName] nvarchar(200) NOT NULL,
        [Extension] nvarchar(10) NOT NULL,
        [SizeBytes] bigint NOT NULL,
        [StoredName] nvarchar(64) NOT NULL,
        [Sha256] nvarchar(64) NOT NULL,
        [UploadedAt] datetime2 NOT NULL,
        [UploadedBy] nvarchar(150) NULL,
        CONSTRAINT [PK_TaskAttachments] PRIMARY KEY ([Id]),
        CONSTRAINT [CK_TaskAttachments_Purpose] CHECK ([Purpose] = 1),
        CONSTRAINT [FK_TaskAttachments_ManagementTasks_TaskId] FOREIGN KEY ([TaskId]) REFERENCES [ManagementTasks] ([Id]) ON DELETE CASCADE
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261218040517_Baseline'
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
    WHERE [MigrationId] = N'20261218040517_Baseline'
)
BEGIN
    CREATE TABLE [StaffAttendanceCorrections] (
        [Id] bigint NOT NULL IDENTITY,
        [StaffAttendanceRecordId] int NOT NULL,
        [Before] nvarchar(100) NOT NULL,
        [After] nvarchar(100) NOT NULL,
        [Reason] nvarchar(300) NULL,
        [CorrectedAt] datetime2 NOT NULL,
        [CorrectedBy] nvarchar(150) NULL,
        CONSTRAINT [PK_StaffAttendanceCorrections] PRIMARY KEY ([Id]),
        CONSTRAINT [FK_StaffAttendanceCorrections_StaffAttendanceRecords_StaffAttendanceRecordId] FOREIGN KEY ([StaffAttendanceRecordId]) REFERENCES [StaffAttendanceRecords] ([Id]) ON DELETE CASCADE
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261218040517_Baseline'
)
BEGIN
    CREATE TABLE [StaffDocumentEvents] (
        [Id] bigint NOT NULL IDENTITY,
        [StaffDocumentId] int NOT NULL,
        [Action] int NOT NULL,
        [Note] nvarchar(500) NULL,
        [Actor] nvarchar(150) NULL,
        [ActorStaffId] int NULL,
        [At] datetime2 NOT NULL,
        CONSTRAINT [PK_StaffDocumentEvents] PRIMARY KEY ([Id]),
        CONSTRAINT [FK_StaffDocumentEvents_StaffDocuments_StaffDocumentId] FOREIGN KEY ([StaffDocumentId]) REFERENCES [StaffDocuments] ([Id]) ON DELETE NO ACTION
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261218040517_Baseline'
)
BEGIN
    CREATE TABLE [StaffQualifications] (
        [Id] int NOT NULL IDENTITY,
        [StaffMemberId] int NOT NULL,
        [Title] nvarchar(200) NOT NULL,
        [DegreeType] nvarchar(100) NULL,
        [Faculty] nvarchar(200) NULL,
        [Specialization] nvarchar(200) NULL,
        [Institution] nvarchar(200) NULL,
        [GraduationYear] int NULL,
        [Grade] nvarchar(50) NULL,
        [Notes] nvarchar(500) NULL,
        [OriginalText] nvarchar(500) NULL,
        [Source] nvarchar(300) NULL,
        [ArabicText] nvarchar(500) NULL,
        [VerificationStatus] int NOT NULL DEFAULT 2,
        [VerificationNote] nvarchar(500) NULL,
        [SupportingDocumentId] int NULL,
        [DocumentReference] nvarchar(300) NULL,
        [VerifiedAt] datetime2 NULL,
        [VerifiedBy] nvarchar(150) NULL,
        [SourceValueId] int NULL,
        [SortOrder] int NOT NULL,
        [CreatedBy] nvarchar(150) NULL,
        [UpdatedBy] nvarchar(150) NULL,
        [CreatedAt] datetime2 NOT NULL,
        [UpdatedAt] datetime2 NOT NULL,
        CONSTRAINT [PK_StaffQualifications] PRIMARY KEY ([Id]),
        CONSTRAINT [CK_StaffQualifications_Status] CHECK ([VerificationStatus] BETWEEN 1 AND 4),
        CONSTRAINT [CK_StaffQualifications_Year] CHECK ([GraduationYear] IS NULL OR [GraduationYear] BETWEEN 1940 AND 2100),
        CONSTRAINT [FK_StaffQualifications_StaffDocuments_SupportingDocumentId] FOREIGN KEY ([SupportingDocumentId]) REFERENCES [StaffDocuments] ([Id]),
        CONSTRAINT [FK_StaffQualifications_StaffMembers_StaffMemberId] FOREIGN KEY ([StaffMemberId]) REFERENCES [StaffMembers] ([Id]) ON DELETE CASCADE,
        CONSTRAINT [FK_StaffQualifications_StaffSourceValues_SourceValueId] FOREIGN KEY ([SourceValueId]) REFERENCES [StaffSourceValues] ([Id])
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261218040517_Baseline'
)
BEGIN
    CREATE TABLE [StudentArrivalCorrections] (
        [Id] int NOT NULL IDENTITY,
        [StudentArrivalRecordId] int NOT NULL,
        [Before] nvarchar(600) NOT NULL,
        [After] nvarchar(600) NOT NULL,
        [Reason] nvarchar(500) NOT NULL,
        [CorrectedAt] datetime2 NOT NULL,
        [CorrectedBy] nvarchar(150) NULL,
        CONSTRAINT [PK_StudentArrivalCorrections] PRIMARY KEY ([Id]),
        CONSTRAINT [FK_StudentArrivalCorrections_StudentArrivalRecords_StudentArrivalRecordId] FOREIGN KEY ([StudentArrivalRecordId]) REFERENCES [StudentArrivalRecords] ([Id]) ON DELETE NO ACTION
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261218040517_Baseline'
)
BEGIN
    CREATE TABLE [TeachingRosterDepartments] (
        [TeachingRosterEntryId] int NOT NULL,
        [DepartmentId] int NOT NULL,
        [DepartmentSubcategoryId] int NULL,
        [SourcePart] nvarchar(100) NOT NULL,
        CONSTRAINT [PK_TeachingRosterDepartments] PRIMARY KEY ([TeachingRosterEntryId], [DepartmentId]),
        CONSTRAINT [FK_TeachingRosterDepartments_DepartmentSubcategories_DepartmentSubcategoryId] FOREIGN KEY ([DepartmentSubcategoryId]) REFERENCES [DepartmentSubcategories] ([Id]) ON DELETE NO ACTION,
        CONSTRAINT [FK_TeachingRosterDepartments_Departments_DepartmentId] FOREIGN KEY ([DepartmentId]) REFERENCES [Departments] ([Id]) ON DELETE NO ACTION,
        CONSTRAINT [FK_TeachingRosterDepartments_TeachingRosterEntries_TeachingRosterEntryId] FOREIGN KEY ([TeachingRosterEntryId]) REFERENCES [TeachingRosterEntries] ([Id]) ON DELETE CASCADE
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261218040517_Baseline'
)
BEGIN
    CREATE TABLE [TeachingRosterReviewItems] (
        [Id] int NOT NULL IDENTITY,
        [SourceKey] varchar(120) NOT NULL,
        [TeachingRosterEntryId] int NOT NULL,
        [Kind] int NOT NULL,
        [Field] nvarchar(50) NULL,
        [SourceValue] nvarchar(200) NULL,
        [ObservedValue] nvarchar(200) NULL,
        [Note] nvarchar(500) NOT NULL,
        [IsResolved] bit NOT NULL,
        [CreatedAt] datetime2 NOT NULL,
        [ResolvedAt] datetime2 NULL,
        [Resolution] nvarchar(300) NULL,
        CONSTRAINT [PK_TeachingRosterReviewItems] PRIMARY KEY ([Id]),
        CONSTRAINT [CK_TeachingRosterReview_Kind] CHECK ([Kind] BETWEEN 1 AND 7),
        CONSTRAINT [FK_TeachingRosterReviewItems_TeachingRosterEntries_TeachingRosterEntryId] FOREIGN KEY ([TeachingRosterEntryId]) REFERENCES [TeachingRosterEntries] ([Id]) ON DELETE NO ACTION
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261218040517_Baseline'
)
BEGIN
    CREATE TABLE [AcademicMaterialRecords] (
        [Id] int NOT NULL IDENTITY,
        [BelongingsRecordId] int NOT NULL,
        [DepartmentId] int NOT NULL,
        [Subject] nvarchar(100) NOT NULL,
        [Book] int NULL,
        [CopyBook] int NULL,
        [Homework] int NULL,
        [HomeworkSubmittedAt] datetime2 NULL,
        [HomeworkNote] nvarchar(300) NULL,
        [TimetableAssignmentId] int NULL,
        [PeriodNumber] int NULL,
        [PeriodName] nvarchar(50) NULL,
        [LessonStart] time NULL,
        [LessonEnd] time NULL,
        [TeacherId] int NULL,
        [TeacherName] nvarchar(150) NULL,
        [Notes] nvarchar(300) NULL,
        [RecordedBy] nvarchar(150) NULL,
        [UpdatedBy] nvarchar(150) NULL,
        [CreatedAt] datetime2 NOT NULL,
        [UpdatedAt] datetime2 NOT NULL,
        CONSTRAINT [PK_AcademicMaterialRecords] PRIMARY KEY ([Id]),
        CONSTRAINT [CK_AcademicMaterials_Book] CHECK ([Book] IS NULL OR [Book] BETWEEN 1 AND 3),
        CONSTRAINT [CK_AcademicMaterials_CopyBook] CHECK ([CopyBook] IS NULL OR [CopyBook] BETWEEN 1 AND 3),
        CONSTRAINT [CK_AcademicMaterials_Homework] CHECK ([Homework] IS NULL OR [Homework] IN (2, 3)),
        CONSTRAINT [CK_AcademicMaterials_HomeworkNote] CHECK ([HomeworkNote] IS NULL OR [Homework] IN (2, 3)),
        CONSTRAINT [CK_AcademicMaterials_HomeworkSubmittedAt] CHECK (([Homework] = 2 AND [HomeworkSubmittedAt] IS NOT NULL) OR (([Homework] IS NULL OR [Homework] <> 2) AND [HomeworkSubmittedAt] IS NULL)),
        CONSTRAINT [FK_AcademicMaterialRecords_BelongingsRecords_BelongingsRecordId] FOREIGN KEY ([BelongingsRecordId]) REFERENCES [BelongingsRecords] ([Id]) ON DELETE CASCADE,
        CONSTRAINT [FK_AcademicMaterialRecords_Departments_DepartmentId] FOREIGN KEY ([DepartmentId]) REFERENCES [Departments] ([Id]) ON DELETE NO ACTION,
        CONSTRAINT [FK_AcademicMaterialRecords_TimetableAssignments_TimetableAssignmentId] FOREIGN KEY ([TimetableAssignmentId]) REFERENCES [TimetableAssignments] ([Id]) ON DELETE NO ACTION
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261218040517_Baseline'
)
BEGIN
    CREATE TABLE [ActivitySessionCoverage] (
        [Id] int NOT NULL IDENTITY,
        [Kind] int NOT NULL,
        [TimetableAssignmentId] int NULL,
        [ActivityScheduleId] int NULL,
        [SessionDate] date NOT NULL,
        [Status] int NOT NULL,
        [UpdatedBy] nvarchar(150) NULL,
        [CreatedAt] datetime2 NOT NULL,
        [UpdatedAt] datetime2 NOT NULL,
        CONSTRAINT [PK_ActivitySessionCoverage] PRIMARY KEY ([Id]),
        CONSTRAINT [CK_ActivitySessionCoverage_Link] CHECK (([Kind] = 1 AND [TimetableAssignmentId] IS NOT NULL AND [ActivityScheduleId] IS NULL) OR ([Kind] = 2 AND [ActivityScheduleId] IS NOT NULL AND [TimetableAssignmentId] IS NULL)),
        CONSTRAINT [CK_ActivitySessionCoverage_Status] CHECK ([Status] BETWEEN 1 AND 3),
        CONSTRAINT [FK_ActivitySessionCoverage_ActivitySchedule_ActivityScheduleId] FOREIGN KEY ([ActivityScheduleId]) REFERENCES [ActivitySchedule] ([Id]) ON DELETE CASCADE,
        CONSTRAINT [FK_ActivitySessionCoverage_TimetableAssignments_TimetableAssignmentId] FOREIGN KEY ([TimetableAssignmentId]) REFERENCES [TimetableAssignments] ([Id]) ON DELETE NO ACTION
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261218040517_Baseline'
)
BEGIN
    CREATE TABLE [AttendanceAlerts] (
        [Id] int NOT NULL IDENTITY,
        [Type] int NOT NULL,
        [Key] nvarchar(100) NOT NULL,
        [StudentId] int NOT NULL,
        [SchoolClassId] int NOT NULL,
        [FirstDate] date NOT NULL,
        [LastDate] date NOT NULL,
        [DayCount] int NOT NULL,
        [AbsenceDates] nvarchar(2000) NULL,
        [TimetableAssignmentId] int NULL,
        [Status] int NOT NULL,
        [ResolvedAt] datetime2 NULL,
        [ResolvedBy] nvarchar(150) NULL,
        [Resolution] nvarchar(1000) NULL,
        [CreatedAt] datetime2 NOT NULL,
        [UpdatedAt] datetime2 NOT NULL,
        CONSTRAINT [PK_AttendanceAlerts] PRIMARY KEY ([Id]),
        CONSTRAINT [CK_AttendanceAlerts_Dates] CHECK ([LastDate] >= [FirstDate]),
        CONSTRAINT [CK_AttendanceAlerts_SessionLink] CHECK ([Type] <> 2 OR [TimetableAssignmentId] IS NOT NULL),
        CONSTRAINT [FK_AttendanceAlerts_Classes_SchoolClassId] FOREIGN KEY ([SchoolClassId]) REFERENCES [Classes] ([Id]) ON DELETE NO ACTION,
        CONSTRAINT [FK_AttendanceAlerts_Students_StudentId] FOREIGN KEY ([StudentId]) REFERENCES [Students] ([Id]) ON DELETE CASCADE,
        CONSTRAINT [FK_AttendanceAlerts_TimetableAssignments_TimetableAssignmentId] FOREIGN KEY ([TimetableAssignmentId]) REFERENCES [TimetableAssignments] ([Id]) ON DELETE NO ACTION
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261218040517_Baseline'
)
BEGIN
    CREATE TABLE [PeSessionDetails] (
        [TimetableAssignmentId] int NOT NULL,
        [CoTeacherId] int NULL,
        [Facility] int NULL,
        [Activity] nvarchar(300) NULL,
        [Notes] nvarchar(2000) NULL,
        [UpdatedBy] nvarchar(150) NULL,
        [CreatedAt] datetime2 NOT NULL,
        [UpdatedAt] datetime2 NOT NULL,
        CONSTRAINT [PK_PeSessionDetails] PRIMARY KEY ([TimetableAssignmentId]),
        CONSTRAINT [CK_PeSessionDetails_Facility] CHECK ([Facility] IS NULL OR [Facility] BETWEEN 1 AND 3),
        CONSTRAINT [FK_PeSessionDetails_StaffMembers_CoTeacherId] FOREIGN KEY ([CoTeacherId]) REFERENCES [StaffMembers] ([Id]) ON DELETE SET NULL,
        CONSTRAINT [FK_PeSessionDetails_TimetableAssignments_TimetableAssignmentId] FOREIGN KEY ([TimetableAssignmentId]) REFERENCES [TimetableAssignments] ([Id]) ON DELETE CASCADE
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261218040517_Baseline'
)
BEGIN
    CREATE TABLE [PtcSubstituteAssignments] (
        [Id] int NOT NULL IDENTITY,
        [PtcClassScheduleId] int NOT NULL,
        [OriginalTeacherStaffMemberId] int NOT NULL,
        [SubstituteTeacherStaffMemberId] int NOT NULL,
        [StartTime] time NOT NULL,
        [EndTime] time NOT NULL,
        [Reason] nvarchar(300) NULL,
        [TimetableAssignmentId] int NULL,
        [Notes] nvarchar(500) NULL,
        [Status] int NOT NULL,
        [AssignedBy] nvarchar(150) NULL,
        [CancelledAt] datetime2 NULL,
        [CancelledBy] nvarchar(150) NULL,
        [CreatedAt] datetime2 NOT NULL,
        [UpdatedAt] datetime2 NOT NULL,
        CONSTRAINT [PK_PtcSubstituteAssignments] PRIMARY KEY ([Id]),
        CONSTRAINT [CK_PtcSubstitutes_Cancelled] CHECK (([Status] = 2 AND [CancelledAt] IS NOT NULL) OR ([Status] <> 2 AND [CancelledAt] IS NULL)),
        CONSTRAINT [CK_PtcSubstitutes_EndAfterStart] CHECK ([EndTime] > [StartTime]),
        CONSTRAINT [CK_PtcSubstitutes_NotSelf] CHECK ([OriginalTeacherStaffMemberId] <> [SubstituteTeacherStaffMemberId]),
        CONSTRAINT [CK_PtcSubstitutes_Status] CHECK ([Status] BETWEEN 1 AND 2),
        CONSTRAINT [FK_PtcSubstituteAssignments_PtcClassSchedules_PtcClassScheduleId] FOREIGN KEY ([PtcClassScheduleId]) REFERENCES [PtcClassSchedules] ([Id]) ON DELETE NO ACTION,
        CONSTRAINT [FK_PtcSubstituteAssignments_StaffMembers_OriginalTeacherStaffMemberId] FOREIGN KEY ([OriginalTeacherStaffMemberId]) REFERENCES [StaffMembers] ([Id]) ON DELETE NO ACTION,
        CONSTRAINT [FK_PtcSubstituteAssignments_StaffMembers_SubstituteTeacherStaffMemberId] FOREIGN KEY ([SubstituteTeacherStaffMemberId]) REFERENCES [StaffMembers] ([Id]) ON DELETE NO ACTION,
        CONSTRAINT [FK_PtcSubstituteAssignments_TimetableAssignments_TimetableAssignmentId] FOREIGN KEY ([TimetableAssignmentId]) REFERENCES [TimetableAssignments] ([Id]) ON DELETE SET NULL
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261218040517_Baseline'
)
BEGIN
    CREATE TABLE [SessionAttendanceRecords] (
        [Id] int NOT NULL IDENTITY,
        [StudentId] int NOT NULL,
        [TimetableAssignmentId] int NOT NULL,
        [SessionDate] date NOT NULL,
        [SchoolClassId] int NOT NULL,
        [Status] int NOT NULL,
        [Notes] nvarchar(300) NULL,
        [RecordedBy] nvarchar(150) NULL,
        [UpdatedBy] nvarchar(150) NULL,
        [CreatedAt] datetime2 NOT NULL,
        [UpdatedAt] datetime2 NOT NULL,
        CONSTRAINT [PK_SessionAttendanceRecords] PRIMARY KEY ([Id]),
        CONSTRAINT [CK_SessionAttendance_Status] CHECK ([Status] BETWEEN 1 AND 4),
        CONSTRAINT [FK_SessionAttendanceRecords_Classes_SchoolClassId] FOREIGN KEY ([SchoolClassId]) REFERENCES [Classes] ([Id]) ON DELETE NO ACTION,
        CONSTRAINT [FK_SessionAttendanceRecords_Students_StudentId] FOREIGN KEY ([StudentId]) REFERENCES [Students] ([Id]) ON DELETE NO ACTION,
        CONSTRAINT [FK_SessionAttendanceRecords_TimetableAssignments_TimetableAssignmentId] FOREIGN KEY ([TimetableAssignmentId]) REFERENCES [TimetableAssignments] ([Id]) ON DELETE NO ACTION
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261218040517_Baseline'
)
BEGIN
    CREATE TABLE [SessionCancellations] (
        [Id] int NOT NULL IDENTITY,
        [TimetableAssignmentId] int NOT NULL,
        [SessionDate] date NOT NULL,
        [Reason] nvarchar(300) NOT NULL,
        [CancelledBy] nvarchar(150) NULL,
        [CancelledAt] datetime2 NOT NULL,
        CONSTRAINT [PK_SessionCancellations] PRIMARY KEY ([Id]),
        CONSTRAINT [FK_SessionCancellations_TimetableAssignments_TimetableAssignmentId] FOREIGN KEY ([TimetableAssignmentId]) REFERENCES [TimetableAssignments] ([Id]) ON DELETE NO ACTION
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261218040517_Baseline'
)
BEGIN
    CREATE TABLE [HrPermissionGrants] (
        [Id] int NOT NULL IDENTITY,
        [Permission] int NOT NULL,
        [GranteeKind] int NOT NULL,
        [StaffMemberId] int NULL,
        [StaffPositionId] int NULL,
        [RoleType] int NULL,
        [Scope] int NOT NULL,
        [GrantedBy] nvarchar(150) NULL,
        [RevokedAt] datetime2 NULL,
        [RevokedBy] nvarchar(150) NULL,
        [CreatedAt] datetime2 NOT NULL,
        [UpdatedAt] datetime2 NOT NULL,
        CONSTRAINT [PK_HrPermissionGrants] PRIMARY KEY ([Id]),
        CONSTRAINT [CK_HrPermissionGrants_Grantee] CHECK (([GranteeKind] = 1 AND [StaffMemberId] IS NOT NULL AND [StaffPositionId] IS NULL AND [RoleType] IS NULL) OR ([GranteeKind] = 2 AND [StaffPositionId] IS NOT NULL AND [StaffMemberId] IS NULL AND [RoleType] IS NULL) OR ([GranteeKind] = 3 AND [RoleType] IS NOT NULL AND [StaffMemberId] IS NULL AND [StaffPositionId] IS NULL)),
        CONSTRAINT [CK_HrPermissionGrants_Scope] CHECK ([Scope] BETWEEN 1 AND 3),
        CONSTRAINT [FK_HrPermissionGrants_StaffMembers_StaffMemberId] FOREIGN KEY ([StaffMemberId]) REFERENCES [StaffMembers] ([Id]) ON DELETE NO ACTION,
        CONSTRAINT [FK_HrPermissionGrants_StaffPositions_StaffPositionId] FOREIGN KEY ([StaffPositionId]) REFERENCES [StaffPositions] ([Id]) ON DELETE NO ACTION
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261218040517_Baseline'
)
BEGIN
    CREATE TABLE [ModuleAccessGrants] (
        [Id] int NOT NULL IDENTITY,
        [Module] tinyint NOT NULL,
        [Permission] int NOT NULL,
        [GranteeKind] int NOT NULL,
        [StaffMemberId] int NULL,
        [StaffPositionId] int NULL,
        [RoleType] int NULL,
        [Scope] tinyint NOT NULL,
        [ScopeValue] nvarchar(40) NULL,
        [TemplateKey] nvarchar(50) NULL,
        [GrantedBy] nvarchar(150) NULL,
        [RevokedAt] datetime2 NULL,
        [RevokedBy] nvarchar(150) NULL,
        [CreatedAt] datetime2 NOT NULL,
        [UpdatedAt] datetime2 NOT NULL,
        CONSTRAINT [PK_ModuleAccessGrants] PRIMARY KEY ([Id]),
        CONSTRAINT [CK_ModuleAccessGrants_Grantee] CHECK (([GranteeKind] = 1 AND [StaffMemberId] IS NOT NULL AND [StaffPositionId] IS NULL AND [RoleType] IS NULL) OR ([GranteeKind] = 2 AND [StaffPositionId] IS NOT NULL AND [StaffMemberId] IS NULL AND [RoleType] IS NULL) OR ([GranteeKind] = 3 AND [RoleType] IS NOT NULL AND [StaffMemberId] IS NULL AND [StaffPositionId] IS NULL)),
        CONSTRAINT [CK_ModuleAccessGrants_Module] CHECK ([Module] BETWEEN 1 AND 5),
        CONSTRAINT [CK_ModuleAccessGrants_Scope] CHECK (([Scope] = 1 AND [ScopeValue] IS NULL) OR ([Scope] IN (2, 3) AND [ScopeValue] IS NOT NULL)),
        CONSTRAINT [FK_ModuleAccessGrants_StaffMembers_StaffMemberId] FOREIGN KEY ([StaffMemberId]) REFERENCES [StaffMembers] ([Id]) ON DELETE NO ACTION,
        CONSTRAINT [FK_ModuleAccessGrants_StaffPositions_StaffPositionId] FOREIGN KEY ([StaffPositionId]) REFERENCES [StaffPositions] ([Id]) ON DELETE NO ACTION
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261218040517_Baseline'
)
BEGIN
    CREATE TABLE [StaffPositionAssignments] (
        [Id] int NOT NULL IDENTITY,
        [SourceKey] varchar(60) NULL,
        [StaffMemberId] int NOT NULL,
        [StaffPositionId] int NOT NULL,
        [GradeRange] nvarchar(60) NULL,
        [Scope] nvarchar(100) NULL,
        [ReportsToStaffMemberId] int NULL,
        [IsPrimary] bit NOT NULL,
        [IsCurrent] bit NOT NULL,
        [StartDate] date NOT NULL,
        [EndDate] date NULL,
        [EndReason] nvarchar(200) NULL,
        [Notes] nvarchar(500) NULL,
        [AssignedBy] nvarchar(150) NULL,
        [CreatedAt] datetime2 NOT NULL,
        [UpdatedAt] datetime2 NOT NULL,
        CONSTRAINT [PK_StaffPositionAssignments] PRIMARY KEY ([Id]),
        CONSTRAINT [CK_StaffPositionAssignments_CurrentHasNoEnd] CHECK ([IsCurrent] = 0 OR [EndDate] IS NULL),
        CONSTRAINT [CK_StaffPositionAssignments_Dates] CHECK ([EndDate] IS NULL OR [EndDate] >= [StartDate]),
        CONSTRAINT [CK_StaffPositionAssignments_NotOwnManager] CHECK ([ReportsToStaffMemberId] IS NULL OR [ReportsToStaffMemberId] <> [StaffMemberId]),
        CONSTRAINT [CK_StaffPositionAssignments_PrimaryIsCurrent] CHECK ([IsPrimary] = 0 OR [IsCurrent] = 1),
        CONSTRAINT [FK_StaffPositionAssignments_StaffMembers_ReportsToStaffMemberId] FOREIGN KEY ([ReportsToStaffMemberId]) REFERENCES [StaffMembers] ([Id]),
        CONSTRAINT [FK_StaffPositionAssignments_StaffMembers_StaffMemberId] FOREIGN KEY ([StaffMemberId]) REFERENCES [StaffMembers] ([Id]) ON DELETE NO ACTION,
        CONSTRAINT [FK_StaffPositionAssignments_StaffPositions_StaffPositionId] FOREIGN KEY ([StaffPositionId]) REFERENCES [StaffPositions] ([Id]) ON DELETE NO ACTION
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261218040517_Baseline'
)
BEGIN
    CREATE TABLE [FloorInspectionAttachments] (
        [Id] int NOT NULL IDENTITY,
        [InspectionId] int NOT NULL,
        [StoredName] char(32) NOT NULL,
        [FileName] nvarchar(200) NOT NULL,
        [Extension] varchar(10) NOT NULL,
        [SizeBytes] bigint NOT NULL,
        [UploadedAt] datetime2 NOT NULL,
        [UploadedBy] nvarchar(150) NULL,
        CONSTRAINT [PK_FloorInspectionAttachments] PRIMARY KEY ([Id]),
        CONSTRAINT [FK_FloorInspectionAttachments_FloorAreaInspections_InspectionId] FOREIGN KEY ([InspectionId]) REFERENCES [FloorAreaInspections] ([Id]) ON DELETE NO ACTION
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261218040517_Baseline'
)
BEGIN
    CREATE TABLE [FloorInspectionResponses] (
        [Id] int NOT NULL IDENTITY,
        [InspectionId] int NOT NULL,
        [ItemId] int NULL,
        [ItemName] nvarchar(100) NOT NULL,
        [ItemDescription] nvarchar(300) NULL,
        [ResponseType] int NOT NULL,
        [IsRequired] bit NOT NULL,
        [SortOrder] int NOT NULL,
        [Value] nvarchar(1000) NULL,
        [IsIssue] bit NOT NULL,
        CONSTRAINT [PK_FloorInspectionResponses] PRIMARY KEY ([Id]),
        CONSTRAINT [FK_FloorInspectionResponses_FloorAreaInspections_InspectionId] FOREIGN KEY ([InspectionId]) REFERENCES [FloorAreaInspections] ([Id]) ON DELETE CASCADE,
        CONSTRAINT [FK_FloorInspectionResponses_FloorAuditItems_ItemId] FOREIGN KEY ([ItemId]) REFERENCES [FloorAuditItems] ([Id]) ON DELETE NO ACTION
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261218040517_Baseline'
)
BEGIN
    CREATE TABLE [PtcParentBookings] (
        [Id] int NOT NULL IDENTITY,
        [PtcRoundId] int NOT NULL,
        [PtcClassScheduleId] int NOT NULL,
        [StudentId] int NOT NULL,
        [ParentContact] varchar(15) NOT NULL,
        [BookingReference] varchar(12) NOT NULL,
        [SlotNumber] int NOT NULL,
        [Status] int NOT NULL,
        [Notes] nvarchar(500) NULL,
        [BookedAt] datetime2 NOT NULL,
        [BookedBy] nvarchar(150) NULL,
        [UpdatedAt] datetime2 NOT NULL,
        [CancelledAt] datetime2 NULL,
        [CancelledBy] nvarchar(150) NULL,
        CONSTRAINT [PK_PtcParentBookings] PRIMARY KEY ([Id]),
        CONSTRAINT [CK_PtcParentBookings_Cancelled] CHECK (([Status] = 2 AND [CancelledAt] IS NOT NULL) OR ([Status] <> 2 AND [CancelledAt] IS NULL)),
        CONSTRAINT [CK_PtcParentBookings_Slot] CHECK ([SlotNumber] >= 1),
        CONSTRAINT [CK_PtcParentBookings_Status] CHECK ([Status] BETWEEN 1 AND 2),
        CONSTRAINT [FK_PtcParentBookings_PtcClassSchedules_PtcClassScheduleId] FOREIGN KEY ([PtcClassScheduleId]) REFERENCES [PtcClassSchedules] ([Id]) ON DELETE NO ACTION,
        CONSTRAINT [FK_PtcParentBookings_PtcRounds_PtcRoundId] FOREIGN KEY ([PtcRoundId]) REFERENCES [PtcRounds] ([Id]) ON DELETE NO ACTION,
        CONSTRAINT [FK_PtcParentBookings_Students_StudentId] FOREIGN KEY ([StudentId]) REFERENCES [Students] ([Id]) ON DELETE NO ACTION
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261218040517_Baseline'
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
    WHERE [MigrationId] = N'20261218040517_Baseline'
)
BEGIN
    CREATE TABLE [StaffDutyFeedback] (
        [Id] int NOT NULL IDENTITY,
        [DutyStaffAssignmentId] int NOT NULL,
        [Rating] int NOT NULL,
        [Feedback] nvarchar(2000) NOT NULL,
        [Strengths] nvarchar(1000) NULL,
        [Issues] nvarchar(1000) NULL,
        [FollowUpRequired] bit NOT NULL,
        [EvaluatorStaffId] int NOT NULL,
        [EvaluationDate] date NOT NULL,
        [CreatedAt] datetime2 NOT NULL,
        [RecordedBy] nvarchar(150) NULL,
        CONSTRAINT [PK_StaffDutyFeedback] PRIMARY KEY ([Id]),
        CONSTRAINT [CK_StaffDutyFeedback_Rating] CHECK ([Rating] BETWEEN 1 AND 5),
        CONSTRAINT [FK_StaffDutyFeedback_DutyStaffAssignments_DutyStaffAssignmentId] FOREIGN KEY ([DutyStaffAssignmentId]) REFERENCES [DutyStaffAssignments] ([Id]) ON DELETE NO ACTION,
        CONSTRAINT [FK_StaffDutyFeedback_StaffMembers_EvaluatorStaffId] FOREIGN KEY ([EvaluatorStaffId]) REFERENCES [StaffMembers] ([Id]) ON DELETE NO ACTION
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261218040517_Baseline'
)
BEGIN
    CREATE TABLE [HrRequestEvents] (
        [Id] bigint NOT NULL IDENTITY,
        [HrRequestId] int NOT NULL,
        [Action] int NOT NULL,
        [FromStatus] int NULL,
        [ToStatus] int NOT NULL,
        [Note] nvarchar(1000) NULL,
        [Actor] nvarchar(150) NULL,
        [ActorStaffId] int NULL,
        [At] datetime2 NOT NULL,
        CONSTRAINT [PK_HrRequestEvents] PRIMARY KEY ([Id]),
        CONSTRAINT [FK_HrRequestEvents_HrRequests_HrRequestId] FOREIGN KEY ([HrRequestId]) REFERENCES [HrRequests] ([Id]) ON DELETE NO ACTION
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261218040517_Baseline'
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
        [Stage] tinyint NOT NULL,
        [StageChangedAt] datetime2 NULL,
        [Urgency] tinyint NOT NULL,
        [AssignedNurseStaffId] int NULL,
        [AssignedNurseName] nvarchar(150) NULL,
        [AssignedDoctorStaffId] int NULL,
        [AssignedDoctorName] nvarchar(150) NULL,
        [SentBy] tinyint NULL,
        [ReferringStaffId] int NULL,
        [ReferringName] nvarchar(150) NULL,
        [Escorted] bit NULL,
        [Origin] nvarchar(300) NULL,
        [Reasons] nvarchar(300) NULL,
        [ReceptionNote] nvarchar(max) NULL,
        [EmergencyBasisAt] datetime2 NULL,
        [EmergencyBasisBy] nvarchar(150) NULL,
        [EmergencyBasisReason] nvarchar(300) NULL,
        [EmergencyDeclaredAt] datetime2 NULL,
        [EmergencyDeclaredBy] nvarchar(150) NULL,
        [EmergencyResponsibleStaffId] int NULL,
        [EmergencyResponsibleName] nvarchar(150) NULL,
        [EmergencyClosedAt] datetime2 NULL,
        [EmergencyClosedBy] nvarchar(150) NULL,
        [EmergencyReview] nvarchar(max) NULL,
        [ReturnClassId] int NULL,
        [DischargeInstructions] nvarchar(max) NULL,
        [TeacherNotified] bit NOT NULL,
        [DischargedAt] datetime2 NULL,
        [DischargedBy] nvarchar(150) NULL,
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
        CONSTRAINT [CK_ClinicVisits_EmergencyBasis] CHECK ([EmergencyBasisAt] IS NULL OR ([EmergencyBasisBy] IS NOT NULL AND [EmergencyBasisReason] IS NOT NULL)),
        CONSTRAINT [CK_ClinicVisits_EmergencyClosed] CHECK ([EmergencyClosedAt] IS NULL OR [EmergencyDeclaredAt] IS NOT NULL),
        CONSTRAINT [CK_ClinicVisits_LeftAfterArrival] CHECK ([LeftAt] IS NULL OR [LeftAt] >= [ArrivedAt]),
        CONSTRAINT [CK_ClinicVisits_Location] CHECK ([Location] BETWEEN 1 AND 3),
        CONSTRAINT [CK_ClinicVisits_OperationalOnly] CHECK ([RecordedWithoutConsent] = 0 OR ([ComplaintCategory] IS NULL AND [ComplaintText] IS NULL AND [Assessment] IS NULL AND [Treatment] IS NULL AND [ConfidentialNote] IS NULL AND [ReferralNote] IS NULL AND [HeadInjury] = 0 AND [Reasons] IS NULL AND [ReceptionNote] IS NULL AND [DischargeInstructions] IS NULL AND [EmergencyReview] IS NULL)),
        CONSTRAINT [CK_ClinicVisits_Outcome] CHECK ([ContactOutcome] IS NULL OR [ContactOutcome] IN (1, 2, 3, 99)),
        CONSTRAINT [CK_ClinicVisits_Referral] CHECK ([ReferralTarget] IS NULL OR [ReferralTarget] IN (1, 2, 3, 4, 99)),
        CONSTRAINT [CK_ClinicVisits_SentBy] CHECK ([SentBy] IS NULL OR [SentBy] IN (1, 2, 3, 99)),
        CONSTRAINT [CK_ClinicVisits_Source] CHECK ([Source] BETWEEN 1 AND 6),
        CONSTRAINT [CK_ClinicVisits_Stage] CHECK ([Stage] BETWEEN 1 AND 10),
        CONSTRAINT [CK_ClinicVisits_Status] CHECK ([Status] IN (1, 2, 3, 4, 5, 9)),
        CONSTRAINT [CK_ClinicVisits_Urgency] CHECK ([Urgency] BETWEEN 1 AND 4),
        CONSTRAINT [CK_ClinicVisits_Voided] CHECK (([Status] = 9 AND [VoidedAt] IS NOT NULL AND [VoidReason] IS NOT NULL) OR ([Status] <> 9 AND [VoidedAt] IS NULL)),
        CONSTRAINT [FK_ClinicVisits_Classes_ReturnClassId] FOREIGN KEY ([ReturnClassId]) REFERENCES [Classes] ([Id]),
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
    WHERE [MigrationId] = N'20261218040517_Baseline'
)
BEGIN
    CREATE TABLE [FloorLessonChanges] (
        [Id] int NOT NULL IDENTITY,
        [SessionId] int NOT NULL,
        [CheckId] int NULL,
        [ExitId] int NULL,
        [Action] int NOT NULL,
        [At] datetime2 NOT NULL,
        [ByStaffId] int NULL,
        [By] nvarchar(150) NULL,
        [Reason] nvarchar(500) NULL,
        [Before] nvarchar(max) NOT NULL,
        [After] nvarchar(max) NULL,
        CONSTRAINT [PK_FloorLessonChanges] PRIMARY KEY ([Id]),
        CONSTRAINT [CK_FloorLessonChanges_Action] CHECK ([Action] IN (1, 2)),
        CONSTRAINT [CK_FloorLessonChanges_OneRecord] CHECK (([CheckId] IS NULL AND [ExitId] IS NOT NULL) OR ([CheckId] IS NOT NULL AND [ExitId] IS NULL)),
        CONSTRAINT [FK_FloorLessonChanges_FloorLessonChecks_CheckId] FOREIGN KEY ([CheckId]) REFERENCES [FloorLessonChecks] ([Id]) ON DELETE NO ACTION,
        CONSTRAINT [FK_FloorLessonChanges_FloorLessonExits_ExitId] FOREIGN KEY ([ExitId]) REFERENCES [FloorLessonExits] ([Id]) ON DELETE NO ACTION,
        CONSTRAINT [FK_FloorLessonChanges_FloorLessonSessions_SessionId] FOREIGN KEY ([SessionId]) REFERENCES [FloorLessonSessions] ([Id]) ON DELETE NO ACTION,
        CONSTRAINT [FK_FloorLessonChanges_StaffMembers_ByStaffId] FOREIGN KEY ([ByStaffId]) REFERENCES [StaffMembers] ([Id]) ON DELETE NO ACTION
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261218040517_Baseline'
)
BEGIN
    CREATE TABLE [IncidentTimelineStudents] (
        [IncidentTimelineEntryId] int NOT NULL,
        [IncidentStudentId] int NOT NULL,
        CONSTRAINT [PK_IncidentTimelineStudents] PRIMARY KEY ([IncidentTimelineEntryId], [IncidentStudentId]),
        CONSTRAINT [FK_IncidentTimelineStudents_IncidentStudents_IncidentStudentId] FOREIGN KEY ([IncidentStudentId]) REFERENCES [IncidentStudents] ([Id]),
        CONSTRAINT [FK_IncidentTimelineStudents_IncidentTimelineEntries_IncidentTimelineEntryId] FOREIGN KEY ([IncidentTimelineEntryId]) REFERENCES [IncidentTimelineEntries] ([Id]) ON DELETE CASCADE
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261218040517_Baseline'
)
BEGIN
    CREATE TABLE [AttendanceAlertEvents] (
        [Id] int NOT NULL IDENTITY,
        [AttendanceAlertId] int NOT NULL,
        [Kind] int NOT NULL,
        [Text] nvarchar(1000) NOT NULL,
        [At] datetime2 NOT NULL,
        [By] nvarchar(150) NULL,
        CONSTRAINT [PK_AttendanceAlertEvents] PRIMARY KEY ([Id]),
        CONSTRAINT [FK_AttendanceAlertEvents_AttendanceAlerts_AttendanceAlertId] FOREIGN KEY ([AttendanceAlertId]) REFERENCES [AttendanceAlerts] ([Id]) ON DELETE CASCADE
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261218040517_Baseline'
)
BEGIN
    CREATE TABLE [PeEquipmentItems] (
        [Id] int NOT NULL IDENTITY,
        [TimetableAssignmentId] int NOT NULL,
        [Name] nvarchar(100) NOT NULL,
        [IsChecked] bit NOT NULL,
        [SortOrder] int NOT NULL,
        CONSTRAINT [PK_PeEquipmentItems] PRIMARY KEY ([Id]),
        CONSTRAINT [FK_PeEquipmentItems_PeSessionDetails_TimetableAssignmentId] FOREIGN KEY ([TimetableAssignmentId]) REFERENCES [PeSessionDetails] ([TimetableAssignmentId]) ON DELETE CASCADE
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261218040517_Baseline'
)
BEGIN
    CREATE TABLE [PtcSubstituteChanges] (
        [Id] int NOT NULL IDENTITY,
        [PtcEventId] int NOT NULL,
        [PtcClassScheduleId] int NOT NULL,
        [PtcSubstituteAssignmentId] int NOT NULL,
        [Kind] int NOT NULL,
        [OriginalTeacherStaffMemberId] int NOT NULL,
        [OldSubstituteStaffMemberId] int NULL,
        [NewSubstituteStaffMemberId] int NULL,
        [Lesson] nvarchar(300) NULL,
        [Reason] nvarchar(500) NULL,
        [Notes] nvarchar(500) NULL,
        [ChangedBy] nvarchar(150) NULL,
        [ChangedAt] datetime2 NOT NULL,
        CONSTRAINT [PK_PtcSubstituteChanges] PRIMARY KEY ([Id]),
        CONSTRAINT [CK_PtcSubstituteChanges_Kind] CHECK ([Kind] BETWEEN 1 AND 4),
        CONSTRAINT [FK_PtcSubstituteChanges_PtcClassSchedules_PtcClassScheduleId] FOREIGN KEY ([PtcClassScheduleId]) REFERENCES [PtcClassSchedules] ([Id]) ON DELETE NO ACTION,
        CONSTRAINT [FK_PtcSubstituteChanges_PtcEvents_PtcEventId] FOREIGN KEY ([PtcEventId]) REFERENCES [PtcEvents] ([Id]) ON DELETE NO ACTION,
        CONSTRAINT [FK_PtcSubstituteChanges_PtcSubstituteAssignments_PtcSubstituteAssignmentId] FOREIGN KEY ([PtcSubstituteAssignmentId]) REFERENCES [PtcSubstituteAssignments] ([Id]) ON DELETE NO ACTION,
        CONSTRAINT [FK_PtcSubstituteChanges_StaffMembers_NewSubstituteStaffMemberId] FOREIGN KEY ([NewSubstituteStaffMemberId]) REFERENCES [StaffMembers] ([Id]) ON DELETE NO ACTION,
        CONSTRAINT [FK_PtcSubstituteChanges_StaffMembers_OldSubstituteStaffMemberId] FOREIGN KEY ([OldSubstituteStaffMemberId]) REFERENCES [StaffMembers] ([Id]) ON DELETE NO ACTION,
        CONSTRAINT [FK_PtcSubstituteChanges_StaffMembers_OriginalTeacherStaffMemberId] FOREIGN KEY ([OriginalTeacherStaffMemberId]) REFERENCES [StaffMembers] ([Id]) ON DELETE NO ACTION
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261218040517_Baseline'
)
BEGIN
    CREATE TABLE [SessionAttendanceCorrections] (
        [Id] int NOT NULL IDENTITY,
        [SessionAttendanceRecordId] int NOT NULL,
        [Before] nvarchar(400) NOT NULL,
        [After] nvarchar(400) NOT NULL,
        [Reason] nvarchar(500) NULL,
        [CorrectedAt] datetime2 NOT NULL,
        [CorrectedBy] nvarchar(150) NULL,
        CONSTRAINT [PK_SessionAttendanceCorrections] PRIMARY KEY ([Id]),
        CONSTRAINT [FK_SessionAttendanceCorrections_SessionAttendanceRecords_SessionAttendanceRecordId] FOREIGN KEY ([SessionAttendanceRecordId]) REFERENCES [SessionAttendanceRecords] ([Id]) ON DELETE NO ACTION
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261218040517_Baseline'
)
BEGIN
    CREATE TABLE [PtcBookingSubjects] (
        [Id] int NOT NULL IDENTITY,
        [PtcParentBookingId] int NOT NULL,
        [DepartmentId] int NOT NULL,
        [SubjectName] nvarchar(100) NOT NULL,
        [AssignedTeacherStaffMemberId] int NOT NULL,
        [SourceTimetableAssignmentId] int NULL,
        [SourcePtcClassTeacherId] int NULL,
        [Status] int NOT NULL,
        [CreatedAt] datetime2 NOT NULL,
        [UpdatedAt] datetime2 NOT NULL,
        CONSTRAINT [PK_PtcBookingSubjects] PRIMARY KEY ([Id]),
        CONSTRAINT [CK_PtcBookingSubjects_Source] CHECK (([SourceTimetableAssignmentId] IS NOT NULL AND [SourcePtcClassTeacherId] IS NULL) OR ([SourceTimetableAssignmentId] IS NULL AND [SourcePtcClassTeacherId] IS NOT NULL)),
        CONSTRAINT [CK_PtcBookingSubjects_Status] CHECK ([Status] BETWEEN 1 AND 2),
        CONSTRAINT [FK_PtcBookingSubjects_Departments_DepartmentId] FOREIGN KEY ([DepartmentId]) REFERENCES [Departments] ([Id]) ON DELETE NO ACTION,
        CONSTRAINT [FK_PtcBookingSubjects_PtcClassTeachers_SourcePtcClassTeacherId] FOREIGN KEY ([SourcePtcClassTeacherId]) REFERENCES [PtcClassTeachers] ([Id]) ON DELETE NO ACTION,
        CONSTRAINT [FK_PtcBookingSubjects_PtcParentBookings_PtcParentBookingId] FOREIGN KEY ([PtcParentBookingId]) REFERENCES [PtcParentBookings] ([Id]) ON DELETE NO ACTION,
        CONSTRAINT [FK_PtcBookingSubjects_StaffMembers_AssignedTeacherStaffMemberId] FOREIGN KEY ([AssignedTeacherStaffMemberId]) REFERENCES [StaffMembers] ([Id]) ON DELETE NO ACTION,
        CONSTRAINT [FK_PtcBookingSubjects_TimetableAssignments_SourceTimetableAssignmentId] FOREIGN KEY ([SourceTimetableAssignmentId]) REFERENCES [TimetableAssignments] ([Id]) ON DELETE NO ACTION
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261218040517_Baseline'
)
BEGIN
    CREATE TABLE [PtcFeedback] (
        [Id] int NOT NULL IDENTITY,
        [Reference] varchar(11) NOT NULL,
        [PtcEventId] int NOT NULL,
        [PtcClassScheduleId] int NOT NULL,
        [PtcParentBookingId] int NOT NULL,
        [OverallRating] int NULL,
        [CommunicationRating] int NULL,
        [OrganizationRating] int NULL,
        [MeetingHelpful] int NULL,
        [Comments] nvarchar(2000) NULL,
        [ConcernCategory] int NULL,
        [ConcernText] nvarchar(2000) NULL,
        [SubmittedAt] datetime2 NOT NULL,
        [ReviewStatus] int NOT NULL,
        [ReviewedAt] datetime2 NULL,
        [ReviewedBy] nvarchar(150) NULL,
        [ConcernStatus] int NULL,
        [AssignedStaffMemberId] int NULL,
        [AssignedBy] nvarchar(150) NULL,
        [AssignedAt] datetime2 NULL,
        [ResolutionNotes] nvarchar(2000) NULL,
        [ResolvedAt] datetime2 NULL,
        [ResolvedBy] nvarchar(150) NULL,
        [UpdatedAt] datetime2 NOT NULL,
        [Version] rowversion NOT NULL,
        CONSTRAINT [PK_PtcFeedback] PRIMARY KEY ([Id]),
        CONSTRAINT [CK_PtcFeedback_Category] CHECK ([ConcernCategory] IS NULL OR [ConcernCategory] BETWEEN 1 AND 6),
        CONSTRAINT [CK_PtcFeedback_Communication] CHECK ([CommunicationRating] IS NULL OR [CommunicationRating] BETWEEN 1 AND 4),
        CONSTRAINT [CK_PtcFeedback_Concern] CHECK (([ConcernText] IS NULL AND [ConcernStatus] IS NULL) OR ([ConcernText] IS NOT NULL AND [ConcernStatus] IS NOT NULL)),
        CONSTRAINT [CK_PtcFeedback_ConcernStatus] CHECK ([ConcernStatus] IS NULL OR [ConcernStatus] BETWEEN 1 AND 5),
        CONSTRAINT [CK_PtcFeedback_Helpful] CHECK ([MeetingHelpful] IS NULL OR [MeetingHelpful] BETWEEN 1 AND 3),
        CONSTRAINT [CK_PtcFeedback_Organization] CHECK ([OrganizationRating] IS NULL OR [OrganizationRating] BETWEEN 1 AND 4),
        CONSTRAINT [CK_PtcFeedback_Overall] CHECK ([OverallRating] IS NULL OR [OverallRating] BETWEEN 1 AND 4),
        CONSTRAINT [CK_PtcFeedback_Review] CHECK ([ReviewStatus] BETWEEN 1 AND 2),
        CONSTRAINT [FK_PtcFeedback_PtcClassSchedules_PtcClassScheduleId] FOREIGN KEY ([PtcClassScheduleId]) REFERENCES [PtcClassSchedules] ([Id]) ON DELETE NO ACTION,
        CONSTRAINT [FK_PtcFeedback_PtcEvents_PtcEventId] FOREIGN KEY ([PtcEventId]) REFERENCES [PtcEvents] ([Id]) ON DELETE NO ACTION,
        CONSTRAINT [FK_PtcFeedback_PtcParentBookings_PtcParentBookingId] FOREIGN KEY ([PtcParentBookingId]) REFERENCES [PtcParentBookings] ([Id]) ON DELETE NO ACTION,
        CONSTRAINT [FK_PtcFeedback_StaffMembers_AssignedStaffMemberId] FOREIGN KEY ([AssignedStaffMemberId]) REFERENCES [StaffMembers] ([Id]) ON DELETE NO ACTION
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261218040517_Baseline'
)
BEGIN
    CREATE TABLE [PtcInterviewEvents] (
        [Id] int NOT NULL IDENTITY,
        [PtcParentBookingId] int NOT NULL,
        [TeacherStaffMemberId] int NOT NULL,
        [Kind] int NOT NULL,
        [OldStatus] int NULL,
        [NewStatus] int NOT NULL,
        [OldActualStart] datetime2 NULL,
        [OldActualEnd] datetime2 NULL,
        [NewActualStart] datetime2 NULL,
        [NewActualEnd] datetime2 NULL,
        [Reason] nvarchar(500) NULL,
        [By] nvarchar(150) NULL,
        [ByStaffId] int NULL,
        [At] datetime2 NOT NULL,
        CONSTRAINT [PK_PtcInterviewEvents] PRIMARY KEY ([Id]),
        CONSTRAINT [CK_PtcInterviewEvents_Kind] CHECK ([Kind] BETWEEN 1 AND 3),
        CONSTRAINT [CK_PtcInterviewEvents_Reason] CHECK ([Kind] <> 3 OR [Reason] IS NOT NULL),
        CONSTRAINT [CK_PtcInterviewEvents_Times] CHECK ([NewActualStart] IS NULL OR [NewActualEnd] IS NULL OR [NewActualEnd] >= [NewActualStart]),
        CONSTRAINT [FK_PtcInterviewEvents_PtcParentBookings_PtcParentBookingId] FOREIGN KEY ([PtcParentBookingId]) REFERENCES [PtcParentBookings] ([Id]) ON DELETE NO ACTION,
        CONSTRAINT [FK_PtcInterviewEvents_StaffMembers_TeacherStaffMemberId] FOREIGN KEY ([TeacherStaffMemberId]) REFERENCES [StaffMembers] ([Id]) ON DELETE NO ACTION
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261218040517_Baseline'
)
BEGIN
    CREATE TABLE [PtcScheduleChanges] (
        [Id] int NOT NULL IDENTITY,
        [PtcEventId] int NOT NULL,
        [PtcClassScheduleId] int NOT NULL,
        [PtcRoundId] int NOT NULL,
        [PtcParentBookingId] int NULL,
        [Kind] int NOT NULL,
        [Date] date NOT NULL,
        [OldSlot] int NULL,
        [NewSlot] int NULL,
        [OldStart] time NOT NULL,
        [OldEnd] time NOT NULL,
        [NewStart] time NOT NULL,
        [NewEnd] time NOT NULL,
        [Teachers] nvarchar(500) NULL,
        [Reason] nvarchar(500) NOT NULL,
        [ChangedBy] nvarchar(150) NULL,
        [ChangedAt] datetime2 NOT NULL,
        CONSTRAINT [PK_PtcScheduleChanges] PRIMARY KEY ([Id]),
        CONSTRAINT [CK_PtcScheduleChanges_Kind] CHECK ([Kind] BETWEEN 1 AND 2),
        CONSTRAINT [FK_PtcScheduleChanges_PtcClassSchedules_PtcClassScheduleId] FOREIGN KEY ([PtcClassScheduleId]) REFERENCES [PtcClassSchedules] ([Id]) ON DELETE NO ACTION,
        CONSTRAINT [FK_PtcScheduleChanges_PtcEvents_PtcEventId] FOREIGN KEY ([PtcEventId]) REFERENCES [PtcEvents] ([Id]) ON DELETE NO ACTION,
        CONSTRAINT [FK_PtcScheduleChanges_PtcParentBookings_PtcParentBookingId] FOREIGN KEY ([PtcParentBookingId]) REFERENCES [PtcParentBookings] ([Id]) ON DELETE NO ACTION,
        CONSTRAINT [FK_PtcScheduleChanges_PtcRounds_PtcRoundId] FOREIGN KEY ([PtcRoundId]) REFERENCES [PtcRounds] ([Id]) ON DELETE NO ACTION
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261218040517_Baseline'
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
        [MedicineId] int NULL,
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
        CONSTRAINT [FK_MedicationAuthorizations_ClinicMedicines_MedicineId] FOREIGN KEY ([MedicineId]) REFERENCES [ClinicMedicines] ([Id]),
        CONSTRAINT [FK_MedicationAuthorizations_Guardians_ConsentGuardianId] FOREIGN KEY ([ConsentGuardianId]) REFERENCES [Guardians] ([Id]),
        CONSTRAINT [FK_MedicationAuthorizations_Students_StudentId] FOREIGN KEY ([StudentId]) REFERENCES [Students] ([Id])
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261218040517_Baseline'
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
    WHERE [MigrationId] = N'20261218040517_Baseline'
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
    WHERE [MigrationId] = N'20261218040517_Baseline'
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
    WHERE [MigrationId] = N'20261218040517_Baseline'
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
    WHERE [MigrationId] = N'20261218040517_Baseline'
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
    WHERE [MigrationId] = N'20261218040517_Baseline'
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
        CONSTRAINT [CK_ClinicVisitEvents_Kind] CHECK ([Kind] BETWEEN 1 AND 29),
        CONSTRAINT [FK_ClinicVisitEvents_ClinicVisits_VisitId] FOREIGN KEY ([VisitId]) REFERENCES [ClinicVisits] ([Id])
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261218040517_Baseline'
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
    WHERE [MigrationId] = N'20261218040517_Baseline'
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
        [WeightKg] decimal(5,1) NULL,
        [ByStaffId] int NULL,
        [By] nvarchar(150) NULL,
        [StruckAt] datetime2 NULL,
        [StruckBy] nvarchar(150) NULL,
        [StruckReason] nvarchar(300) NULL,
        CONSTRAINT [PK_ClinicVitalSigns] PRIMARY KEY ([Id]),
        CONSTRAINT [CK_ClinicVitalSigns_AnyValue] CHECK (COALESCE([TemperatureC], [Systolic], [Diastolic], [Pulse], [RespiratoryRate], [SpO2], [GlucoseMgDl], [PainScore], [WeightKg]) IS NOT NULL),
        CONSTRAINT [CK_ClinicVitalSigns_Diastolic] CHECK ([Diastolic] IS NULL OR [Diastolic] BETWEEN 20 AND 180),
        CONSTRAINT [CK_ClinicVitalSigns_Glucose] CHECK ([GlucoseMgDl] IS NULL OR [GlucoseMgDl] BETWEEN 10 AND 1000),
        CONSTRAINT [CK_ClinicVitalSigns_Pain] CHECK ([PainScore] IS NULL OR [PainScore] BETWEEN 0 AND 10),
        CONSTRAINT [CK_ClinicVitalSigns_Pulse] CHECK ([Pulse] IS NULL OR [Pulse] BETWEEN 20 AND 250),
        CONSTRAINT [CK_ClinicVitalSigns_Respiratory] CHECK ([RespiratoryRate] IS NULL OR [RespiratoryRate] BETWEEN 4 AND 80),
        CONSTRAINT [CK_ClinicVitalSigns_SpO2] CHECK ([SpO2] IS NULL OR [SpO2] BETWEEN 50 AND 100),
        CONSTRAINT [CK_ClinicVitalSigns_Struck] CHECK (([StruckAt] IS NULL AND [StruckReason] IS NULL) OR ([StruckAt] IS NOT NULL AND [StruckReason] IS NOT NULL)),
        CONSTRAINT [CK_ClinicVitalSigns_Systolic] CHECK ([Systolic] IS NULL OR [Systolic] BETWEEN 40 AND 260),
        CONSTRAINT [CK_ClinicVitalSigns_Temperature] CHECK ([TemperatureC] IS NULL OR [TemperatureC] BETWEEN 25.0 AND 45.0),
        CONSTRAINT [CK_ClinicVitalSigns_Weight] CHECK ([WeightKg] IS NULL OR [WeightKg] BETWEEN 2.0 AND 250.0),
        CONSTRAINT [FK_ClinicVitalSigns_ClinicVisits_VisitId] FOREIGN KEY ([VisitId]) REFERENCES [ClinicVisits] ([Id])
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261218040517_Baseline'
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
    WHERE [MigrationId] = N'20261218040517_Baseline'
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
    WHERE [MigrationId] = N'20261218040517_Baseline'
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
    WHERE [MigrationId] = N'20261218040517_Baseline'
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
    WHERE [MigrationId] = N'20261218040517_Baseline'
)
BEGIN
    CREATE TABLE [PtcTeacherInterviews] (
        [Id] int NOT NULL IDENTITY,
        [PtcParentBookingId] int NOT NULL,
        [PtcBookingSubjectId] int NOT NULL,
        [TeacherStaffMemberId] int NOT NULL,
        [Date] date NOT NULL,
        [ScheduledStart] time NOT NULL,
        [ScheduledEnd] time NOT NULL,
        [ActualStart] datetime2 NULL,
        [ActualEnd] datetime2 NULL,
        [Status] int NOT NULL,
        [CreatedAt] datetime2 NOT NULL,
        [UpdatedAt] datetime2 NOT NULL,
        CONSTRAINT [PK_PtcTeacherInterviews] PRIMARY KEY ([Id]),
        CONSTRAINT [CK_PtcTeacherInterviews_Actual] CHECK ([ActualStart] IS NULL OR [ActualEnd] IS NULL OR [ActualEnd] >= [ActualStart]),
        CONSTRAINT [CK_PtcTeacherInterviews_Scheduled] CHECK ([ScheduledEnd] > [ScheduledStart]),
        CONSTRAINT [CK_PtcTeacherInterviews_Status] CHECK ([Status] BETWEEN 1 AND 5),
        CONSTRAINT [FK_PtcTeacherInterviews_PtcBookingSubjects_PtcBookingSubjectId] FOREIGN KEY ([PtcBookingSubjectId]) REFERENCES [PtcBookingSubjects] ([Id]) ON DELETE NO ACTION,
        CONSTRAINT [FK_PtcTeacherInterviews_PtcParentBookings_PtcParentBookingId] FOREIGN KEY ([PtcParentBookingId]) REFERENCES [PtcParentBookings] ([Id]) ON DELETE NO ACTION,
        CONSTRAINT [FK_PtcTeacherInterviews_StaffMembers_TeacherStaffMemberId] FOREIGN KEY ([TeacherStaffMemberId]) REFERENCES [StaffMembers] ([Id]) ON DELETE NO ACTION
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261218040517_Baseline'
)
BEGIN
    CREATE TABLE [PtcFeedbackHistory] (
        [Id] int NOT NULL IDENTITY,
        [PtcFeedbackId] int NOT NULL,
        [Kind] int NOT NULL,
        [OldValue] nvarchar(200) NULL,
        [NewValue] nvarchar(200) NULL,
        [Note] nvarchar(2000) NULL,
        [By] nvarchar(150) NULL,
        [At] datetime2 NOT NULL,
        CONSTRAINT [PK_PtcFeedbackHistory] PRIMARY KEY ([Id]),
        CONSTRAINT [CK_PtcFeedbackHistory_Kind] CHECK ([Kind] BETWEEN 1 AND 7),
        CONSTRAINT [FK_PtcFeedbackHistory_PtcFeedback_PtcFeedbackId] FOREIGN KEY ([PtcFeedbackId]) REFERENCES [PtcFeedback] ([Id]) ON DELETE NO ACTION
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261218040517_Baseline'
)
BEGIN
    CREATE TABLE [PtcTeacherFeedback] (
        [Id] int NOT NULL IDENTITY,
        [PtcFeedbackId] int NOT NULL,
        [TeacherStaffMemberId] int NOT NULL,
        [CommunicationRating] int NULL,
        [MeetingHelpful] int NULL,
        [Comment] nvarchar(1000) NULL,
        CONSTRAINT [PK_PtcTeacherFeedback] PRIMARY KEY ([Id]),
        CONSTRAINT [CK_PtcTeacherFeedback_Communication] CHECK ([CommunicationRating] IS NULL OR [CommunicationRating] BETWEEN 1 AND 4),
        CONSTRAINT [CK_PtcTeacherFeedback_Helpful] CHECK ([MeetingHelpful] IS NULL OR [MeetingHelpful] BETWEEN 1 AND 3),
        CONSTRAINT [FK_PtcTeacherFeedback_PtcFeedback_PtcFeedbackId] FOREIGN KEY ([PtcFeedbackId]) REFERENCES [PtcFeedback] ([Id]) ON DELETE NO ACTION,
        CONSTRAINT [FK_PtcTeacherFeedback_StaffMembers_TeacherStaffMemberId] FOREIGN KEY ([TeacherStaffMemberId]) REFERENCES [StaffMembers] ([Id]) ON DELETE NO ACTION
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261218040517_Baseline'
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
    WHERE [MigrationId] = N'20261218040517_Baseline'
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
    WHERE [MigrationId] = N'20261218040517_Baseline'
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
    WHERE [MigrationId] = N'20261218040517_Baseline'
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
    WHERE [MigrationId] = N'20261218040517_Baseline'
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
    WHERE [MigrationId] = N'20261218040517_Baseline'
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
    WHERE [MigrationId] = N'20261218040517_Baseline'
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
    WHERE [MigrationId] = N'20261218040517_Baseline'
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
        [ClinicOrderId] int NULL,
        [IdentityCheck] nvarchar(100) NULL,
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
        [ControlledStoreChecked] bit NOT NULL,
        [WitnessStaffId] int NULL,
        [WitnessName] nvarchar(150) NULL,
        [CorrectsId] bigint NULL,
        [CorrectionReason] nvarchar(300) NULL,
        [ByStaffId] int NULL,
        [By] nvarchar(150) NULL,
        [CreatedAt] datetime2 NOT NULL,
        CONSTRAINT [PK_MedicationAdministrations] PRIMARY KEY ([Id]),
        CONSTRAINT [CK_MedicationAdministrations_Correction] CHECK (([CorrectsId] IS NULL AND [CorrectionReason] IS NULL) OR ([CorrectsId] IS NOT NULL AND [CorrectionReason] IS NOT NULL)),
        CONSTRAINT [CK_MedicationAdministrations_Given] CHECK ([Outcome] NOT IN (1, 8) OR [RightsConfirmed] = 31),
        CONSTRAINT [CK_MedicationAdministrations_OneBasis] CHECK (([AuthorizationId] IS NOT NULL AND [StandingOrderId] IS NULL) OR ([AuthorizationId] IS NULL AND [StandingOrderId] IS NOT NULL) OR ([AuthorizationId] IS NULL AND [StandingOrderId] IS NULL AND [ClinicOrderId] IS NOT NULL)),
        CONSTRAINT [CK_MedicationAdministrations_Outcome] CHECK ([Outcome] BETWEEN 1 AND 8),
        CONSTRAINT [CK_MedicationAdministrations_Override] CHECK ([Overrides] = 0 OR [OverrideReason] IS NOT NULL),
        CONSTRAINT [CK_MedicationAdministrations_Witness] CHECK ([WitnessStaffId] IS NULL OR [ByStaffId] IS NULL OR [WitnessStaffId] <> [ByStaffId]),
        CONSTRAINT [FK_MedicationAdministrations_ClinicMedicationOrders_ClinicOrderId] FOREIGN KEY ([ClinicOrderId]) REFERENCES [ClinicMedicationOrders] ([Id]),
        CONSTRAINT [FK_MedicationAdministrations_ClinicVisits_ClinicVisitId] FOREIGN KEY ([ClinicVisitId]) REFERENCES [ClinicVisits] ([Id]),
        CONSTRAINT [FK_MedicationAdministrations_MedicationAdministrations_CorrectsId] FOREIGN KEY ([CorrectsId]) REFERENCES [MedicationAdministrations] ([Id]),
        CONSTRAINT [FK_MedicationAdministrations_MedicationAuthorizations_AuthorizationId] FOREIGN KEY ([AuthorizationId]) REFERENCES [MedicationAuthorizations] ([Id]),
        CONSTRAINT [FK_MedicationAdministrations_StaffMembers_WitnessStaffId] FOREIGN KEY ([WitnessStaffId]) REFERENCES [StaffMembers] ([Id]),
        CONSTRAINT [FK_MedicationAdministrations_StandingOrders_StandingOrderId] FOREIGN KEY ([StandingOrderId]) REFERENCES [StandingOrders] ([Id]),
        CONSTRAINT [FK_MedicationAdministrations_Students_StudentId] FOREIGN KEY ([StudentId]) REFERENCES [Students] ([Id])
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261218040517_Baseline'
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
    WHERE [MigrationId] = N'20261218040517_Baseline'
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
    WHERE [MigrationId] = N'20261218040517_Baseline'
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
    WHERE [MigrationId] = N'20261218040517_Baseline'
)
BEGIN
    IF EXISTS (SELECT * FROM [sys].[identity_columns] WHERE [name] IN (N'Id', N'Capacity', N'CreatedAt', N'IsActive', N'Name', N'NormalizedName', N'SortOrder', N'UpdatedAt') AND [object_id] = OBJECT_ID(N'[Classes]'))
        SET IDENTITY_INSERT [Classes] ON;
    EXEC(N'INSERT INTO [Classes] ([Id], [Capacity], [CreatedAt], [IsActive], [Name], [NormalizedName], [SortOrder], [UpdatedAt])
    VALUES (1, 22, ''2026-11-10T00:00:00.0000000Z'', CAST(1 AS bit), N''PreK'', N''PREK'', 10, ''2026-11-10T00:00:00.0000000Z''),
    (2, 22, ''2026-11-10T00:00:00.0000000Z'', CAST(1 AS bit), N''KG1A'', N''KG1A'', 20, ''2026-11-10T00:00:00.0000000Z''),
    (3, 22, ''2026-11-10T00:00:00.0000000Z'', CAST(1 AS bit), N''KG1B'', N''KG1B'', 30, ''2026-11-10T00:00:00.0000000Z''),
    (4, 22, ''2026-11-10T00:00:00.0000000Z'', CAST(1 AS bit), N''KG2A'', N''KG2A'', 40, ''2026-11-10T00:00:00.0000000Z''),
    (5, 22, ''2026-11-10T00:00:00.0000000Z'', CAST(1 AS bit), N''KG2B'', N''KG2B'', 50, ''2026-11-10T00:00:00.0000000Z''),
    (6, 22, ''2026-11-10T00:00:00.0000000Z'', CAST(1 AS bit), N''G1A'', N''G1A'', 60, ''2026-11-10T00:00:00.0000000Z''),
    (7, 22, ''2026-11-10T00:00:00.0000000Z'', CAST(1 AS bit), N''G1B'', N''G1B'', 70, ''2026-11-10T00:00:00.0000000Z''),
    (8, 22, ''2026-11-10T00:00:00.0000000Z'', CAST(1 AS bit), N''G2A'', N''G2A'', 80, ''2026-11-10T00:00:00.0000000Z''),
    (9, 22, ''2026-11-10T00:00:00.0000000Z'', CAST(1 AS bit), N''G2B'', N''G2B'', 90, ''2026-11-10T00:00:00.0000000Z''),
    (10, 22, ''2026-11-10T00:00:00.0000000Z'', CAST(1 AS bit), N''G3A'', N''G3A'', 100, ''2026-11-10T00:00:00.0000000Z''),
    (11, 22, ''2026-11-10T00:00:00.0000000Z'', CAST(1 AS bit), N''G3B'', N''G3B'', 110, ''2026-11-10T00:00:00.0000000Z''),
    (12, 22, ''2026-11-10T00:00:00.0000000Z'', CAST(1 AS bit), N''G4A'', N''G4A'', 120, ''2026-11-10T00:00:00.0000000Z''),
    (13, 22, ''2026-11-10T00:00:00.0000000Z'', CAST(1 AS bit), N''G4B'', N''G4B'', 130, ''2026-11-10T00:00:00.0000000Z''),
    (14, 22, ''2026-11-10T00:00:00.0000000Z'', CAST(1 AS bit), N''G5A'', N''G5A'', 140, ''2026-11-10T00:00:00.0000000Z''),
    (15, 22, ''2026-11-10T00:00:00.0000000Z'', CAST(1 AS bit), N''G5B'', N''G5B'', 150, ''2026-11-10T00:00:00.0000000Z''),
    (16, 22, ''2026-11-10T00:00:00.0000000Z'', CAST(1 AS bit), N''G6A'', N''G6A'', 160, ''2026-11-10T00:00:00.0000000Z''),
    (17, 22, ''2026-11-10T00:00:00.0000000Z'', CAST(1 AS bit), N''G6B'', N''G6B'', 170, ''2026-11-10T00:00:00.0000000Z''),
    (18, 22, ''2026-11-10T00:00:00.0000000Z'', CAST(1 AS bit), N''G7A'', N''G7A'', 180, ''2026-11-10T00:00:00.0000000Z''),
    (19, 22, ''2026-11-10T00:00:00.0000000Z'', CAST(1 AS bit), N''G7B'', N''G7B'', 190, ''2026-11-10T00:00:00.0000000Z''),
    (20, 22, ''2026-11-10T00:00:00.0000000Z'', CAST(1 AS bit), N''G8A'', N''G8A'', 200, ''2026-11-10T00:00:00.0000000Z''),
    (21, 22, ''2026-11-10T00:00:00.0000000Z'', CAST(1 AS bit), N''G8B'', N''G8B'', 210, ''2026-11-10T00:00:00.0000000Z''),
    (22, 22, ''2026-11-10T00:00:00.0000000Z'', CAST(1 AS bit), N''G9A'', N''G9A'', 220, ''2026-11-10T00:00:00.0000000Z''),
    (23, 22, ''2026-11-10T00:00:00.0000000Z'', CAST(1 AS bit), N''G9B'', N''G9B'', 230, ''2026-11-10T00:00:00.0000000Z''),
    (24, 22, ''2026-11-10T00:00:00.0000000Z'', CAST(1 AS bit), N''G10A'', N''G10A'', 240, ''2026-11-10T00:00:00.0000000Z''),
    (25, 22, ''2026-11-10T00:00:00.0000000Z'', CAST(1 AS bit), N''G10B'', N''G10B'', 250, ''2026-11-10T00:00:00.0000000Z'')');
    IF EXISTS (SELECT * FROM [sys].[identity_columns] WHERE [name] IN (N'Id', N'Capacity', N'CreatedAt', N'IsActive', N'Name', N'NormalizedName', N'SortOrder', N'UpdatedAt') AND [object_id] = OBJECT_ID(N'[Classes]'))
        SET IDENTITY_INSERT [Classes] OFF;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261218040517_Baseline'
)
BEGIN
    IF EXISTS (SELECT * FROM [sys].[identity_columns] WHERE [name] IN (N'Id', N'BlocksApproval', N'CreatedAt', N'Description', N'IsActive', N'Name', N'SortOrder', N'UpdatedAt') AND [object_id] = OBJECT_ID(N'[ClearanceDepartments]'))
        SET IDENTITY_INSERT [ClearanceDepartments] ON;
    EXEC(N'INSERT INTO [ClearanceDepartments] ([Id], [BlocksApproval], [CreatedAt], [Description], [IsActive], [Name], [SortOrder], [UpdatedAt])
    VALUES (1, CAST(0 AS bit), ''2026-12-11T00:00:00.0000000Z'', N''Fees and other amounts owed.'', CAST(1 AS bit), N''Finance'', 10, ''2026-12-11T00:00:00.0000000Z''),
    (2, CAST(0 AS bit), ''2026-12-11T00:00:00.0000000Z'', N''School books, devices and other items issued to the student.'', CAST(1 AS bit), N''Books & Inventory'', 20, ''2026-12-11T00:00:00.0000000Z''),
    (3, CAST(0 AS bit), ''2026-12-11T00:00:00.0000000Z'', N''Medication or medical items held by the clinic.'', CAST(1 AS bit), N''Clinic'', 30, ''2026-12-11T00:00:00.0000000Z''),
    (4, CAST(0 AS bit), ''2026-12-11T00:00:00.0000000Z'', N''Student file, documents and certificates.'', CAST(1 AS bit), N''Student Affairs'', 40, ''2026-12-11T00:00:00.0000000Z''),
    (5, CAST(0 AS bit), ''2026-12-11T00:00:00.0000000Z'', N''Borrowed library books.'', CAST(0 AS bit), N''Library'', 50, ''2026-12-11T00:00:00.0000000Z'')');
    IF EXISTS (SELECT * FROM [sys].[identity_columns] WHERE [name] IN (N'Id', N'BlocksApproval', N'CreatedAt', N'Description', N'IsActive', N'Name', N'SortOrder', N'UpdatedAt') AND [object_id] = OBJECT_ID(N'[ClearanceDepartments]'))
        SET IDENTITY_INSERT [ClearanceDepartments] OFF;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261218040517_Baseline'
)
BEGIN
    IF EXISTS (SELECT * FROM [sys].[identity_columns] WHERE [name] IN (N'Id', N'Description', N'Name', N'NormalizedName', N'SortOrder', N'Subcategories', N'SubcategoryLabel', N'SubjectLabel') AND [object_id] = OBJECT_ID(N'[Departments]'))
        SET IDENTITY_INSERT [Departments] ON;
    EXEC(N'INSERT INTO [Departments] ([Id], [Description], [Name], [NormalizedName], [SortOrder], [Subcategories], [SubcategoryLabel], [SubjectLabel])
    VALUES (1, NULL, N''Arabic'', N''ARABIC'', 1, NULL, NULL, NULL),
    (2, NULL, N''English'', N''ENGLISH'', 2, NULL, NULL, NULL),
    (3, NULL, N''Math'', N''MATH'', 3, NULL, NULL, NULL),
    (4, NULL, N''Science'', N''SCIENCE'', 4, NULL, NULL, NULL),
    (5, NULL, N''ASS'', N''ASS'', 5, NULL, NULL, NULL),
    (6, NULL, N''ESS'', N''ESS'', 6, NULL, NULL, NULL),
    (7, NULL, N''Religion'', N''RELIGION'', 7, N''Islamic,Christian'', N''Religion type'', N''Subject''),
    (8, NULL, N''PE'', N''PE'', 8, NULL, NULL, NULL),
    (9, NULL, N''Art'', N''ART'', 9, NULL, NULL, NULL),
    (10, NULL, N''ICT'', N''ICT'', 10, N''ICT,AI'', N''Specialisation'', NULL),
    (11, NULL, N''Music'', N''MUSIC'', 11, NULL, NULL, NULL),
    (12, NULL, N''Library / Reading'', N''LIBRARY / READING'', 12, NULL, NULL, NULL),
    (13, NULL, N''Second Language'', N''SECOND LANGUAGE'', 13, N''French,Deutsch'', N''Language'', NULL),
    (14, NULL, N''Drama'', N''DRAMA'', 14, NULL, NULL, NULL),
    (15, N''Wellbeing, Support & Development'', N''WSD'', N''WSD'', 15, N''Wellbeing,Support,Discipline,Character Building'', N''Subdepartment'', NULL)');
    IF EXISTS (SELECT * FROM [sys].[identity_columns] WHERE [name] IN (N'Id', N'Description', N'Name', N'NormalizedName', N'SortOrder', N'Subcategories', N'SubcategoryLabel', N'SubjectLabel') AND [object_id] = OBJECT_ID(N'[Departments]'))
        SET IDENTITY_INSERT [Departments] OFF;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261218040517_Baseline'
)
BEGIN
    IF EXISTS (SELECT * FROM [sys].[identity_columns] WHERE [name] IN (N'Id', N'CreatedAt', N'CreatedBy', N'Icon', N'Name', N'Slug', N'SortOrder', N'Summary') AND [object_id] = OBJECT_ID(N'[DutyMainDuties]'))
        SET IDENTITY_INSERT [DutyMainDuties] ON;
    EXEC(N'INSERT INTO [DutyMainDuties] ([Id], [CreatedAt], [CreatedBy], [Icon], [Name], [Slug], [SortOrder], [Summary])
    VALUES (1, ''2026-11-16T00:00:00.0000000Z'', NULL, N''shield-check'', N''Morning Duty'', N''morning'', 1, N''Students arrival check, morning revision in the classrooms and the morning assembly line-up.''),
    (2, ''2026-11-16T00:00:00.0000000Z'', NULL, N''sun'', N''Midday Duty'', N''midday'', 2, N''Break supervision by stage: Pre-K / KG1, KG2, Lower and Upper Elementary, Middle / High School.''),
    (3, ''2026-11-16T00:00:00.0000000Z'', NULL, N''door'', N''Dismissal Duty'', N''dismissal'', 3, N''End-of-day duties: students leaving by bus and pickup at the gates.'')');
    IF EXISTS (SELECT * FROM [sys].[identity_columns] WHERE [name] IN (N'Id', N'CreatedAt', N'CreatedBy', N'Icon', N'Name', N'Slug', N'SortOrder', N'Summary') AND [object_id] = OBJECT_ID(N'[DutyMainDuties]'))
        SET IDENTITY_INSERT [DutyMainDuties] OFF;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261218040517_Baseline'
)
BEGIN
    IF EXISTS (SELECT * FROM [sys].[identity_columns] WHERE [name] IN (N'Id', N'CreatedAt', N'CreatedBy', N'DetailsPending', N'DutyType', N'Grades', N'HasClasses', N'Icon', N'Name', N'RetiredOn', N'Slug', N'SortOrder', N'Summary') AND [object_id] = OBJECT_ID(N'[DutySections]'))
        SET IDENTITY_INSERT [DutySections] ON;
    EXEC(N'INSERT INTO [DutySections] ([Id], [CreatedAt], [CreatedBy], [DetailsPending], [DutyType], [Grades], [HasClasses], [Icon], [Name], [RetiredOn], [Slug], [SortOrder], [Summary])
    VALUES (1, ''2026-11-16T00:00:00.0000000Z'', NULL, CAST(0 AS bit), 1, NULL, CAST(0 AS bit), N''users'', N''Students Arrival Check'', NULL, N''students-arrival'', 1, N''Staff on duty while students arrive at school.''),
    (2, ''2026-11-16T00:00:00.0000000Z'', NULL, CAST(0 AS bit), 1, NULL, CAST(1 AS bit), N''door'', N''Morning Revision'', NULL, N''in-class-morning'', 2, N''Classroom revision before the first lesson: which teacher revised which lesson with which class, and when they entered and left.''),
    (3, ''2026-11-16T00:00:00.0000000Z'', NULL, CAST(1 AS bit), 1, NULL, CAST(0 AS bit), N''activity'', N''Morning Assembly (Line) / Proadcast'', NULL, N''morning-assembly'', 3, N''Assembly line-up and proadcast duty.''),
    (4, ''2026-11-16T00:00:00.0000000Z'', NULL, CAST(0 AS bit), 2, N''Grades 7–10'', CAST(0 AS bit), N''users'', N''Middle / High School Break'', NULL, N''middle-high-break'', 5, N''Break supervision for grades 7–10.''),
    (5, ''2026-11-16T00:00:00.0000000Z'', NULL, CAST(0 AS bit), 2, N''Grades 4–6'', CAST(0 AS bit), N''users'', N''Upper Elementary'', NULL, N''upper-elementary'', 4, N''Break supervision for grades 4–6.''),
    (6, ''2026-11-16T00:00:00.0000000Z'', NULL, CAST(0 AS bit), 2, N''Grades 1–3'', CAST(0 AS bit), N''users'', N''Lower Elementary'', NULL, N''lower-elementary'', 3, N''Break supervision for grades 1–3.''),
    (7, ''2026-11-16T00:00:00.0000000Z'', NULL, CAST(0 AS bit), 2, N''Grade KG2'', CAST(0 AS bit), N''school'', N''KG2'', NULL, N''kg2'', 2, N''Break supervision for KG2.''),
    (8, ''2026-11-16T00:00:00.0000000Z'', NULL, CAST(0 AS bit), 2, N''Grades Pre-K and KG1'', CAST(0 AS bit), N''school'', N''Pre-K / KG1'', NULL, N''prek-kg1'', 1, N''Break supervision for Pre-K and KG1.''),
    (9, ''2026-11-16T00:00:00.0000000Z'', NULL, CAST(0 AS bit), 3, NULL, CAST(0 AS bit), N''door'', N''Bus'', NULL, N''bus'', 1, N''Staff seeing students onto the school buses. Gate and bus details go in location and notes.''),
    (10, ''2026-11-16T00:00:00.0000000Z'', NULL, CAST(0 AS bit), 3, NULL, CAST(0 AS bit), N''user'', N''Pickup'', NULL, N''pickup'', 2, N''Staff handing students over to parents at pickup. Gate details go in location and notes.'')');
    IF EXISTS (SELECT * FROM [sys].[identity_columns] WHERE [name] IN (N'Id', N'CreatedAt', N'CreatedBy', N'DetailsPending', N'DutyType', N'Grades', N'HasClasses', N'Icon', N'Name', N'RetiredOn', N'Slug', N'SortOrder', N'Summary') AND [object_id] = OBJECT_ID(N'[DutySections]'))
        SET IDENTITY_INSERT [DutySections] OFF;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261218040517_Baseline'
)
BEGIN
    IF EXISTS (SELECT * FROM [sys].[identity_columns] WHERE [name] IN (N'Id', N'AppliesTo', N'CreatedAt', N'CreatedBy', N'Description', N'IsActive', N'IsDefault', N'IsRequired', N'Name', N'NormalizedName', N'ResponseType', N'SortOrder', N'UpdatedAt', N'UpdatedBy') AND [object_id] = OBJECT_ID(N'[FloorAuditItems]'))
        SET IDENTITY_INSERT [FloorAuditItems] ON;
    EXEC(N'INSERT INTO [FloorAuditItems] ([Id], [AppliesTo], [CreatedAt], [CreatedBy], [Description], [IsActive], [IsDefault], [IsRequired], [Name], [NormalizedName], [ResponseType], [SortOrder], [UpdatedAt], [UpdatedBy])
    VALUES (1, 1, ''2026-11-10T00:00:00.0000000Z'', NULL, N''Students in the classroom at the time of the inspection.'', CAST(1 AS bit), CAST(1 AS bit), CAST(1 AS bit), N''Student Count'', N''STUDENT COUNT'', 5, 10, ''2026-11-10T00:00:00.0000000Z'', NULL),
    (2, 1, ''2026-11-10T00:00:00.0000000Z'', NULL, N''A teacher or staff member is with the class.'', CAST(1 AS bit), CAST(1 AS bit), CAST(1 AS bit), N''Teacher / Staff Presence'', N''TEACHER / STAFF PRESENCE'', 4, 20, ''2026-11-10T00:00:00.0000000Z'', NULL),
    (3, 1, ''2026-11-10T00:00:00.0000000Z'', NULL, NULL, CAST(1 AS bit), CAST(1 AS bit), CAST(1 AS bit), N''Classroom Cleanliness'', N''CLASSROOM CLEANLINESS'', 3, 30, ''2026-11-10T00:00:00.0000000Z'', NULL),
    (4, 1, ''2026-11-10T00:00:00.0000000Z'', NULL, N''No hazard to students (furniture, windows, cables, behaviour).'', CAST(1 AS bit), CAST(1 AS bit), CAST(1 AS bit), N''Student Safety'', N''STUDENT SAFETY'', 1, 40, ''2026-11-10T00:00:00.0000000Z'', NULL),
    (5, 1, ''2026-11-10T00:00:00.0000000Z'', NULL, N''Lights, air conditioning, doors, windows and furniture.'', CAST(1 AS bit), CAST(1 AS bit), CAST(1 AS bit), N''Classroom Condition'', N''CLASSROOM CONDITION'', 3, 50, ''2026-11-10T00:00:00.0000000Z'', NULL),
    (6, 1, ''2026-11-10T00:00:00.0000000Z'', NULL, NULL, CAST(1 AS bit), CAST(1 AS bit), CAST(1 AS bit), N''Classroom Organization'', N''CLASSROOM ORGANIZATION'', 3, 60, ''2026-11-10T00:00:00.0000000Z'', NULL),
    (7, 1, ''2026-11-10T00:00:00.0000000Z'', NULL, N''Board, screen and the materials needed for the lesson.'', CAST(1 AS bit), CAST(1 AS bit), CAST(1 AS bit), N''Equipment and Learning Materials'', N''EQUIPMENT AND LEARNING MATERIALS'', 3, 70, ''2026-11-10T00:00:00.0000000Z'', NULL),
    (8, 1, ''2026-11-10T00:00:00.0000000Z'', NULL, N''Anything written here is recorded as an issue.'', CAST(1 AS bit), CAST(1 AS bit), CAST(0 AS bit), N''Any Issues or Incidents'', N''ANY ISSUES OR INCIDENTS'', 7, 80, ''2026-11-10T00:00:00.0000000Z'', NULL),
    (9, 2, ''2026-11-10T00:00:00.0000000Z'', NULL, NULL, CAST(1 AS bit), CAST(1 AS bit), CAST(1 AS bit), N''Cleanliness'', N''CLEANLINESS'', 3, 90, ''2026-11-10T00:00:00.0000000Z'', NULL),
    (10, 2, ''2026-11-10T00:00:00.0000000Z'', NULL, N''No hazard (wet floor, broken fittings, blocked exits).'', CAST(1 AS bit), CAST(1 AS bit), CAST(1 AS bit), N''Safety'', N''SAFETY'', 1, 100, ''2026-11-10T00:00:00.0000000Z'', NULL),
    (11, 2, ''2026-11-10T00:00:00.0000000Z'', NULL, N''The facility is open and can be used.'', CAST(1 AS bit), CAST(1 AS bit), CAST(1 AS bit), N''Accessibility'', N''ACCESSIBILITY'', 2, 110, ''2026-11-10T00:00:00.0000000Z'', NULL),
    (12, 2, ''2026-11-10T00:00:00.0000000Z'', NULL, NULL, CAST(1 AS bit), CAST(1 AS bit), CAST(1 AS bit), N''Facility Condition'', N''FACILITY CONDITION'', 3, 120, ''2026-11-10T00:00:00.0000000Z'', NULL),
    (13, 2, ''2026-11-10T00:00:00.0000000Z'', NULL, NULL, CAST(1 AS bit), CAST(1 AS bit), CAST(1 AS bit), N''Equipment Condition'', N''EQUIPMENT CONDITION'', 3, 130, ''2026-11-10T00:00:00.0000000Z'', NULL),
    (14, 2, ''2026-11-10T00:00:00.0000000Z'', NULL, N''Describe any maintenance needed; anything written here is recorded as an issue.'', CAST(1 AS bit), CAST(1 AS bit), CAST(0 AS bit), N''Maintenance Issues'', N''MAINTENANCE ISSUES'', 7, 140, ''2026-11-10T00:00:00.0000000Z'', NULL),
    (15, 2, ''2026-11-10T00:00:00.0000000Z'', NULL, NULL, CAST(1 AS bit), CAST(1 AS bit), CAST(0 AS bit), N''Any Other Observations'', N''ANY OTHER OBSERVATIONS'', 6, 150, ''2026-11-10T00:00:00.0000000Z'', NULL)');
    IF EXISTS (SELECT * FROM [sys].[identity_columns] WHERE [name] IN (N'Id', N'AppliesTo', N'CreatedAt', N'CreatedBy', N'Description', N'IsActive', N'IsDefault', N'IsRequired', N'Name', N'NormalizedName', N'ResponseType', N'SortOrder', N'UpdatedAt', N'UpdatedBy') AND [object_id] = OBJECT_ID(N'[FloorAuditItems]'))
        SET IDENTITY_INSERT [FloorAuditItems] OFF;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261218040517_Baseline'
)
BEGIN
    IF EXISTS (SELECT * FROM [sys].[identity_columns] WHERE [name] IN (N'Id', N'CreatedAt', N'CreatedBy', N'GradeRange', N'IsActive', N'Name', N'NormalizedName', N'SortOrder', N'UpdatedAt', N'UpdatedBy') AND [object_id] = OBJECT_ID(N'[SchoolFloors]'))
        SET IDENTITY_INSERT [SchoolFloors] ON;
    EXEC(N'INSERT INTO [SchoolFloors] ([Id], [CreatedAt], [CreatedBy], [GradeRange], [IsActive], [Name], [NormalizedName], [SortOrder], [UpdatedAt], [UpdatedBy])
    VALUES (1, ''2026-11-10T00:00:00.0000000Z'', NULL, NULL, CAST(1 AS bit), N''Ground Floor'', N''GROUND FLOOR'', 0, ''2026-11-10T00:00:00.0000000Z'', NULL),
    (2, ''2026-11-10T00:00:00.0000000Z'', NULL, NULL, CAST(1 AS bit), N''1st Floor'', N''1ST FLOOR'', 1, ''2026-11-10T00:00:00.0000000Z'', NULL),
    (3, ''2026-11-10T00:00:00.0000000Z'', NULL, NULL, CAST(1 AS bit), N''2nd Floor'', N''2ND FLOOR'', 2, ''2026-11-10T00:00:00.0000000Z'', NULL),
    (4, ''2026-11-10T00:00:00.0000000Z'', NULL, NULL, CAST(1 AS bit), N''3rd Floor'', N''3RD FLOOR'', 3, ''2026-11-10T00:00:00.0000000Z'', NULL)');
    IF EXISTS (SELECT * FROM [sys].[identity_columns] WHERE [name] IN (N'Id', N'CreatedAt', N'CreatedBy', N'GradeRange', N'IsActive', N'Name', N'NormalizedName', N'SortOrder', N'UpdatedAt', N'UpdatedBy') AND [object_id] = OBJECT_ID(N'[SchoolFloors]'))
        SET IDENTITY_INSERT [SchoolFloors] OFF;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261218040517_Baseline'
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
    WHERE [MigrationId] = N'20261218040517_Baseline'
)
BEGIN
    IF EXISTS (SELECT * FROM [sys].[identity_columns] WHERE [name] IN (N'Id', N'Audience', N'CreatedAt', N'Description', N'IsActive', N'IsRequired', N'Name', N'SortOrder', N'TracksExpiry', N'UpdatedAt', N'UpdatedBy') AND [object_id] = OBJECT_ID(N'[StaffDocumentTypes]'))
        SET IDENTITY_INSERT [StaffDocumentTypes] ON;
    EXEC(N'INSERT INTO [StaffDocumentTypes] ([Id], [Audience], [CreatedAt], [Description], [IsActive], [IsRequired], [Name], [SortOrder], [TracksExpiry], [UpdatedAt], [UpdatedBy])
    VALUES (1, 0, ''2026-12-03T00:00:00.0000000Z'', N''A copy of the national ID card or passport.'', CAST(1 AS bit), CAST(0 AS bit), N''ID Copy'', 20, CAST(1 AS bit), ''2026-12-03T00:00:00.0000000Z'', NULL),
    (2, 0, ''2026-12-03T00:00:00.0000000Z'', N''The signed employment contract and its renewals.'', CAST(1 AS bit), CAST(0 AS bit), N''Contract'', 30, CAST(0 AS bit), ''2026-12-03T00:00:00.0000000Z'', NULL),
    (3, 0, ''2026-12-03T00:00:00.0000000Z'', N''A recent personal photo of the staff member.'', CAST(1 AS bit), CAST(0 AS bit), N''Avatar'', 10, CAST(0 AS bit), ''2026-12-03T00:00:00.0000000Z'', NULL),
    (4, 0, ''2026-12-03T00:00:00.0000000Z'', N''University degree or graduation certificate.'', CAST(1 AS bit), CAST(0 AS bit), N''Graduation Certificate'', 40, CAST(0 AS bit), ''2026-12-03T00:00:00.0000000Z'', NULL),
    (5, 0, ''2026-12-03T00:00:00.0000000Z'', N''The staff member''''s birth certificate.'', CAST(1 AS bit), CAST(0 AS bit), N''Birth Certificate'', 50, CAST(0 AS bit), ''2026-12-03T00:00:00.0000000Z'', NULL),
    (6, 0, ''2026-12-03T00:00:00.0000000Z'', N''The labor office notice for the staff member.'', CAST(1 AS bit), CAST(0 AS bit), N''Labor Office Notice'', 70, CAST(0 AS bit), ''2026-12-03T00:00:00.0000000Z'', NULL),
    (7, 0, ''2026-12-03T00:00:00.0000000Z'', N''Military service status certificate, where applicable.'', CAST(1 AS bit), CAST(0 AS bit), N''Military Certificate'', 60, CAST(0 AS bit), ''2026-12-03T00:00:00.0000000Z'', NULL),
    (8, 0, ''2026-12-03T00:00:00.0000000Z'', N''Criminal record (good conduct) certificate.'', CAST(1 AS bit), CAST(0 AS bit), N''Criminal Record'', 90, CAST(1 AS bit), ''2026-12-03T00:00:00.0000000Z'', NULL),
    (9, 0, ''2026-12-03T00:00:00.0000000Z'', N''The social insurance print (insurance record).'', CAST(1 AS bit), CAST(0 AS bit), N''Social Insurance Print'', 80, CAST(0 AS bit), ''2026-12-03T00:00:00.0000000Z'', NULL)');
    IF EXISTS (SELECT * FROM [sys].[identity_columns] WHERE [name] IN (N'Id', N'Audience', N'CreatedAt', N'Description', N'IsActive', N'IsRequired', N'Name', N'SortOrder', N'TracksExpiry', N'UpdatedAt', N'UpdatedBy') AND [object_id] = OBJECT_ID(N'[StaffDocumentTypes]'))
        SET IDENTITY_INSERT [StaffDocumentTypes] OFF;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261218040517_Baseline'
)
BEGIN
    IF EXISTS (SELECT * FROM [sys].[identity_columns] WHERE [name] IN (N'Id', N'Applicability', N'ApplicabilityNote', N'CreatedAt', N'Description', N'IsActive', N'IsHealthDocument', N'IsRecommended', N'IsRequired', N'Name', N'RecordsComputerIssued', N'RequiredForAdmission', N'ResponsibleDepartment', N'SortOrder', N'TracksExpiry', N'UpdatedAt') AND [object_id] = OBJECT_ID(N'[StudentDocumentTypes]'))
        SET IDENTITY_INSERT [StudentDocumentTypes] ON;
    EXEC(N'INSERT INTO [StudentDocumentTypes] ([Id], [Applicability], [ApplicabilityNote], [CreatedAt], [Description], [IsActive], [IsHealthDocument], [IsRecommended], [IsRequired], [Name], [RecordsComputerIssued], [RequiredForAdmission], [ResponsibleDepartment], [SortOrder], [TracksExpiry], [UpdatedAt])
    VALUES (1, CAST(1 AS tinyint), NULL, ''2026-12-11T00:00:00.0000000Z'', N''Official birth certificate (شهادة الميلاد).'', CAST(1 AS bit), NULL, CAST(0 AS bit), CAST(0 AS bit), N''Birth certificate'', CAST(1 AS bit), CAST(0 AS bit), NULL, 10, CAST(0 AS bit), ''2026-12-11T00:00:00.0000000Z''),
    (2, CAST(1 AS tinyint), NULL, ''2026-12-11T00:00:00.0000000Z'', N''The student''''s national ID card or passport.'', CAST(1 AS bit), NULL, CAST(0 AS bit), CAST(0 AS bit), N''National ID or passport copy'', CAST(0 AS bit), CAST(0 AS bit), NULL, 20, CAST(1 AS bit), ''2026-12-11T00:00:00.0000000Z''),
    (3, CAST(1 AS tinyint), NULL, ''2026-12-11T00:00:00.0000000Z'', N''Recent passport-size photos.'', CAST(1 AS bit), NULL, CAST(0 AS bit), CAST(0 AS bit), N''Personal photos'', CAST(0 AS bit), CAST(0 AS bit), NULL, 30, CAST(0 AS bit), ''2026-12-11T00:00:00.0000000Z''),
    (4, CAST(1 AS tinyint), NULL, ''2026-12-11T00:00:00.0000000Z'', N''Result or certificate from the previous school.'', CAST(1 AS bit), NULL, CAST(0 AS bit), CAST(0 AS bit), N''Previous school certificate'', CAST(0 AS bit), CAST(0 AS bit), NULL, 40, CAST(0 AS bit), ''2026-12-11T00:00:00.0000000Z''),
    (5, CAST(1 AS tinyint), NULL, ''2026-12-11T00:00:00.0000000Z'', N''Transfer card or file (بطاقة نقل) for a student joining from another school.'', CAST(1 AS bit), NULL, CAST(0 AS bit), CAST(0 AS bit), N''Transfer file from previous school'', CAST(0 AS bit), CAST(0 AS bit), NULL, 50, CAST(0 AS bit), ''2026-12-11T00:00:00.0000000Z''),
    (6, CAST(1 AS tinyint), NULL, ''2026-12-11T00:00:00.0000000Z'', N''Vaccination card or record.'', CAST(1 AS bit), NULL, CAST(0 AS bit), CAST(0 AS bit), N''Vaccination record'', CAST(0 AS bit), CAST(0 AS bit), NULL, 60, CAST(0 AS bit), ''2026-12-11T00:00:00.0000000Z''),
    (7, CAST(1 AS tinyint), NULL, ''2026-12-11T00:00:00.0000000Z'', N''The guardian''''s national ID or passport.'', CAST(1 AS bit), NULL, CAST(0 AS bit), CAST(0 AS bit), N''Guardian ID copy'', CAST(0 AS bit), CAST(0 AS bit), NULL, 70, CAST(1 AS bit), ''2026-12-11T00:00:00.0000000Z''),
    (8, CAST(1 AS tinyint), NULL, ''2026-12-11T00:00:00.0000000Z'', N''A medical report, when the family provides one.'', CAST(1 AS bit), NULL, CAST(0 AS bit), CAST(0 AS bit), N''Medical report'', CAST(0 AS bit), CAST(0 AS bit), NULL, 80, CAST(0 AS bit), ''2026-12-11T00:00:00.0000000Z'')');
    IF EXISTS (SELECT * FROM [sys].[identity_columns] WHERE [name] IN (N'Id', N'Applicability', N'ApplicabilityNote', N'CreatedAt', N'Description', N'IsActive', N'IsHealthDocument', N'IsRecommended', N'IsRequired', N'Name', N'RecordsComputerIssued', N'RequiredForAdmission', N'ResponsibleDepartment', N'SortOrder', N'TracksExpiry', N'UpdatedAt') AND [object_id] = OBJECT_ID(N'[StudentDocumentTypes]'))
        SET IDENTITY_INSERT [StudentDocumentTypes] OFF;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261218040517_Baseline'
)
BEGIN
    IF EXISTS (SELECT * FROM [sys].[identity_columns] WHERE [name] IN (N'Id', N'ArchivedAt', N'EndTime', N'IsActive', N'Name', N'Number', N'ReplacesTimeSlotId', N'SchoolClassId', N'StartTime', N'UpdatedAt', N'UpdatedBy') AND [object_id] = OBJECT_ID(N'[TimeSlots]'))
        SET IDENTITY_INSERT [TimeSlots] ON;
    EXEC(N'INSERT INTO [TimeSlots] ([Id], [ArchivedAt], [EndTime], [IsActive], [Name], [Number], [ReplacesTimeSlotId], [SchoolClassId], [StartTime], [UpdatedAt], [UpdatedBy])
    VALUES (1, NULL, NULL, CAST(1 AS bit), NULL, 1, NULL, NULL, NULL, ''2026-11-10T00:00:00.0000000Z'', NULL),
    (2, NULL, NULL, CAST(1 AS bit), NULL, 2, NULL, NULL, NULL, ''2026-11-10T00:00:00.0000000Z'', NULL),
    (3, NULL, NULL, CAST(1 AS bit), NULL, 3, NULL, NULL, NULL, ''2026-11-10T00:00:00.0000000Z'', NULL),
    (4, NULL, NULL, CAST(1 AS bit), NULL, 4, NULL, NULL, NULL, ''2026-11-10T00:00:00.0000000Z'', NULL),
    (5, NULL, NULL, CAST(1 AS bit), NULL, 5, NULL, NULL, NULL, ''2026-11-10T00:00:00.0000000Z'', NULL),
    (6, NULL, NULL, CAST(1 AS bit), NULL, 6, NULL, NULL, NULL, ''2026-11-10T00:00:00.0000000Z'', NULL),
    (7, NULL, NULL, CAST(1 AS bit), NULL, 7, NULL, NULL, NULL, ''2026-11-10T00:00:00.0000000Z'', NULL),
    (8, NULL, NULL, CAST(1 AS bit), NULL, 8, NULL, NULL, NULL, ''2026-11-10T00:00:00.0000000Z'', NULL),
    (9, NULL, NULL, CAST(1 AS bit), NULL, 9, NULL, NULL, NULL, ''2026-11-10T00:00:00.0000000Z'', NULL),
    (10, NULL, NULL, CAST(1 AS bit), NULL, 10, NULL, NULL, NULL, ''2026-11-10T00:00:00.0000000Z'', NULL)');
    IF EXISTS (SELECT * FROM [sys].[identity_columns] WHERE [name] IN (N'Id', N'ArchivedAt', N'EndTime', N'IsActive', N'Name', N'Number', N'ReplacesTimeSlotId', N'SchoolClassId', N'StartTime', N'UpdatedAt', N'UpdatedBy') AND [object_id] = OBJECT_ID(N'[TimeSlots]'))
        SET IDENTITY_INSERT [TimeSlots] OFF;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261218040517_Baseline'
)
BEGIN
    IF EXISTS (SELECT * FROM [sys].[identity_columns] WHERE [name] IN (N'Id', N'CreatedAt', N'DepartmentId', N'IsActive', N'Name', N'NormalizedName', N'ParentId', N'SortOrder', N'UpdatedAt') AND [object_id] = OBJECT_ID(N'[DepartmentSubcategories]'))
        SET IDENTITY_INSERT [DepartmentSubcategories] ON;
    EXEC(N'INSERT INTO [DepartmentSubcategories] ([Id], [CreatedAt], [DepartmentId], [IsActive], [Name], [NormalizedName], [ParentId], [SortOrder], [UpdatedAt])
    VALUES (1, ''2026-11-10T00:00:00.0000000Z'', 7, CAST(1 AS bit), N''Islamic'', N''ISLAMIC'', NULL, 1, ''2026-11-10T00:00:00.0000000Z''),
    (2, ''2026-11-10T00:00:00.0000000Z'', 7, CAST(1 AS bit), N''Christian'', N''CHRISTIAN'', NULL, 2, ''2026-11-10T00:00:00.0000000Z''),
    (6, ''2026-11-10T00:00:00.0000000Z'', 13, CAST(1 AS bit), N''French'', N''FRENCH'', NULL, 1, ''2026-11-10T00:00:00.0000000Z''),
    (7, ''2026-11-10T00:00:00.0000000Z'', 13, CAST(1 AS bit), N''Deutsch'', N''DEUTSCH'', NULL, 2, ''2026-11-10T00:00:00.0000000Z''),
    (8, ''2026-11-10T00:00:00.0000000Z'', 10, CAST(1 AS bit), N''ICT'', N''ICT'', NULL, 1, ''2026-11-10T00:00:00.0000000Z''),
    (9, ''2026-11-10T00:00:00.0000000Z'', 10, CAST(1 AS bit), N''AI'', N''AI'', NULL, 2, ''2026-11-10T00:00:00.0000000Z''),
    (10, ''2026-11-10T00:00:00.0000000Z'', 15, CAST(1 AS bit), N''Wellbeing'', N''WELLBEING'', NULL, 1, ''2026-11-10T00:00:00.0000000Z''),
    (11, ''2026-11-10T00:00:00.0000000Z'', 15, CAST(1 AS bit), N''Support'', N''SUPPORT'', NULL, 2, ''2026-11-10T00:00:00.0000000Z''),
    (12, ''2026-11-10T00:00:00.0000000Z'', 15, CAST(1 AS bit), N''Discipline'', N''DISCIPLINE'', NULL, 3, ''2026-11-10T00:00:00.0000000Z''),
    (13, ''2026-11-10T00:00:00.0000000Z'', 15, CAST(1 AS bit), N''Character Building'', N''CHARACTER BUILDING'', NULL, 4, ''2026-11-10T00:00:00.0000000Z''),
    (3, ''2026-11-10T00:00:00.0000000Z'', 7, CAST(1 AS bit), N''Religion'', N''RELIGION'', 1, 1, ''2026-11-10T00:00:00.0000000Z''),
    (4, ''2026-11-10T00:00:00.0000000Z'', 7, CAST(1 AS bit), N''Quran'', N''QURAN'', 1, 2, ''2026-11-10T00:00:00.0000000Z''),
    (5, ''2026-11-10T00:00:00.0000000Z'', 7, CAST(1 AS bit), N''Christian Religion'', N''CHRISTIAN RELIGION'', 2, 1, ''2026-11-10T00:00:00.0000000Z'')');
    IF EXISTS (SELECT * FROM [sys].[identity_columns] WHERE [name] IN (N'Id', N'CreatedAt', N'DepartmentId', N'IsActive', N'Name', N'NormalizedName', N'ParentId', N'SortOrder', N'UpdatedAt') AND [object_id] = OBJECT_ID(N'[DepartmentSubcategories]'))
        SET IDENTITY_INSERT [DepartmentSubcategories] OFF;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261218040517_Baseline'
)
BEGIN
    CREATE INDEX [IX_AcademicMaterialRecords_DepartmentId] ON [AcademicMaterialRecords] ([DepartmentId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261218040517_Baseline'
)
BEGIN
    CREATE INDEX [IX_AcademicMaterialRecords_TimetableAssignmentId] ON [AcademicMaterialRecords] ([TimetableAssignmentId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261218040517_Baseline'
)
BEGIN
    EXEC(N'CREATE UNIQUE INDEX [UX_AcademicMaterials_RecordLesson] ON [AcademicMaterialRecords] ([BelongingsRecordId], [TimetableAssignmentId]) WHERE [TimetableAssignmentId] IS NOT NULL');
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261218040517_Baseline'
)
BEGIN
    EXEC(N'CREATE UNIQUE INDEX [UX_AcademicMaterials_RecordSubject] ON [AcademicMaterialRecords] ([BelongingsRecordId], [DepartmentId], [Subject]) WHERE [TimetableAssignmentId] IS NULL');
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261218040517_Baseline'
)
BEGIN
    CREATE UNIQUE INDEX [IX_AcademicQuarters_AcademicYearId_Number] ON [AcademicQuarters] ([AcademicYearId], [Number]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261218040517_Baseline'
)
BEGIN
    CREATE UNIQUE INDEX [IX_AcademicYears_Name] ON [AcademicYears] ([Name]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261218040517_Baseline'
)
BEGIN
    CREATE INDEX [IX_AccountAuditEvents_At] ON [AccountAuditEvents] ([At]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261218040517_Baseline'
)
BEGIN
    CREATE INDEX [IX_AccountAuditEvents_TargetStaffMemberId] ON [AccountAuditEvents] ([TargetStaffMemberId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261218040517_Baseline'
)
BEGIN
    CREATE INDEX [IX_AccountAuditEvents_TargetStudentId] ON [AccountAuditEvents] ([TargetStudentId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261218040517_Baseline'
)
BEGIN
    CREATE INDEX [IX_AccountAuditEvents_TargetUserId] ON [AccountAuditEvents] ([TargetUserId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261218040517_Baseline'
)
BEGIN
    CREATE INDEX [IX_Activities_DepartmentId] ON [Activities] ([DepartmentId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261218040517_Baseline'
)
BEGIN
    CREATE UNIQUE INDEX [UX_Activities_Name] ON [Activities] ([NormalizedName]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261218040517_Baseline'
)
BEGIN
    CREATE INDEX [IX_ActivityClasses_SchoolClassId] ON [ActivityClasses] ([SchoolClassId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261218040517_Baseline'
)
BEGIN
    CREATE INDEX [IX_ActivityHistory_SchoolActivityId_At] ON [ActivityHistory] ([SchoolActivityId], [At]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261218040517_Baseline'
)
BEGIN
    CREATE INDEX [IX_ActivitySchedule_SchoolActivityId_Day_StartTime] ON [ActivitySchedule] ([SchoolActivityId], [Day], [StartTime]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261218040517_Baseline'
)
BEGIN
    CREATE INDEX [IX_ActivitySessionCoverage_SessionDate] ON [ActivitySessionCoverage] ([SessionDate]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261218040517_Baseline'
)
BEGIN
    EXEC(N'CREATE UNIQUE INDEX [UX_ActivitySessionCoverage_Lesson] ON [ActivitySessionCoverage] ([TimetableAssignmentId], [SessionDate]) WHERE [TimetableAssignmentId] IS NOT NULL');
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261218040517_Baseline'
)
BEGIN
    EXEC(N'CREATE UNIQUE INDEX [UX_ActivitySessionCoverage_Meeting] ON [ActivitySessionCoverage] ([ActivityScheduleId], [SessionDate]) WHERE [ActivityScheduleId] IS NOT NULL');
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261218040517_Baseline'
)
BEGIN
    CREATE INDEX [IX_ActivityStaff_StaffMemberId] ON [ActivityStaff] ([StaffMemberId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261218040517_Baseline'
)
BEGIN
    CREATE UNIQUE INDEX [IX_AdmissionAgeRules_Grade] ON [AdmissionAgeRules] ([Grade]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261218040517_Baseline'
)
BEGIN
    CREATE INDEX [IX_AdmissionApplications_AcademicYearId_Status] ON [AdmissionApplications] ([AcademicYearId], [Status]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261218040517_Baseline'
)
BEGIN
    CREATE INDEX [IX_AdmissionApplications_AdmissionPeriodId] ON [AdmissionApplications] ([AdmissionPeriodId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261218040517_Baseline'
)
BEGIN
    CREATE INDEX [IX_AdmissionApplications_AssessorStaffId] ON [AdmissionApplications] ([AssessorStaffId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261218040517_Baseline'
)
BEGIN
    CREATE INDEX [IX_AdmissionApplications_Guardian1NormalizedPhone] ON [AdmissionApplications] ([Guardian1NormalizedPhone]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261218040517_Baseline'
)
BEGIN
    CREATE UNIQUE INDEX [IX_AdmissionApplications_Number] ON [AdmissionApplications] ([Number]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261218040517_Baseline'
)
BEGIN
    CREATE INDEX [IX_AdmissionApplications_PlacedClassId] ON [AdmissionApplications] ([PlacedClassId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261218040517_Baseline'
)
BEGIN
    EXEC(N'CREATE UNIQUE INDEX [IX_AdmissionApplications_StudentId] ON [AdmissionApplications] ([StudentId]) WHERE [StudentId] IS NOT NULL');
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261218040517_Baseline'
)
BEGIN
    CREATE INDEX [IX_AdmissionPeriods_AcademicYearId] ON [AdmissionPeriods] ([AcademicYearId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261218040517_Baseline'
)
BEGIN
    CREATE INDEX [IX_AspNetRoleClaims_RoleId] ON [AspNetRoleClaims] ([RoleId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261218040517_Baseline'
)
BEGIN
    EXEC(N'CREATE UNIQUE INDEX [RoleNameIndex] ON [AspNetRoles] ([NormalizedName]) WHERE [NormalizedName] IS NOT NULL');
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261218040517_Baseline'
)
BEGIN
    CREATE INDEX [IX_AspNetUserClaims_UserId] ON [AspNetUserClaims] ([UserId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261218040517_Baseline'
)
BEGIN
    CREATE INDEX [IX_AspNetUserLogins_UserId] ON [AspNetUserLogins] ([UserId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261218040517_Baseline'
)
BEGIN
    CREATE INDEX [IX_AspNetUserRoles_RoleId] ON [AspNetUserRoles] ([RoleId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261218040517_Baseline'
)
BEGIN
    EXEC(N'CREATE UNIQUE INDEX [UserNameIndex] ON [AspNetUsers] ([NormalizedUserName]) WHERE [NormalizedUserName] IS NOT NULL');
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261218040517_Baseline'
)
BEGIN
    EXEC(N'CREATE UNIQUE INDEX [UX_AspNetUsers_NormalizedEmail] ON [AspNetUsers] ([NormalizedEmail]) WHERE [NormalizedEmail] IS NOT NULL');
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261218040517_Baseline'
)
BEGIN
    EXEC(N'CREATE UNIQUE INDEX [UX_AspNetUsers_StaffMember] ON [AspNetUsers] ([StaffMemberId]) WHERE [StaffMemberId] IS NOT NULL');
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261218040517_Baseline'
)
BEGIN
    EXEC(N'CREATE UNIQUE INDEX [UX_AspNetUsers_Student] ON [AspNetUsers] ([StudentId]) WHERE [StudentId] IS NOT NULL');
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261218040517_Baseline'
)
BEGIN
    CREATE INDEX [IX_AttendanceAlertEvents_AttendanceAlertId_At] ON [AttendanceAlertEvents] ([AttendanceAlertId], [At]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261218040517_Baseline'
)
BEGIN
    CREATE INDEX [IX_AttendanceAlerts_SchoolClassId] ON [AttendanceAlerts] ([SchoolClassId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261218040517_Baseline'
)
BEGIN
    CREATE INDEX [IX_AttendanceAlerts_Status_Type_LastDate] ON [AttendanceAlerts] ([Status], [Type], [LastDate]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261218040517_Baseline'
)
BEGIN
    CREATE INDEX [IX_AttendanceAlerts_StudentId_Type] ON [AttendanceAlerts] ([StudentId], [Type]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261218040517_Baseline'
)
BEGIN
    CREATE INDEX [IX_AttendanceAlerts_TimetableAssignmentId] ON [AttendanceAlerts] ([TimetableAssignmentId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261218040517_Baseline'
)
BEGIN
    CREATE UNIQUE INDEX [UX_AttendanceAlert_Key] ON [AttendanceAlerts] ([Key]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261218040517_Baseline'
)
BEGIN
    EXEC(N'CREATE UNIQUE INDEX [IX_AttendanceExcuses_OneLivePerReference] ON [AttendanceExcuses] ([SupportingReferenceType], [SupportingReferenceId]) WHERE [Status] IN (1, 2)');
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261218040517_Baseline'
)
BEGIN
    CREATE INDEX [IX_AttendanceExcuses_StudentId_FromDate_ToDate] ON [AttendanceExcuses] ([StudentId], [FromDate], [ToDate]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261218040517_Baseline'
)
BEGIN
    CREATE INDEX [IX_BelongingsChanges_BelongingsRecordId_ChangedAt] ON [BelongingsChanges] ([BelongingsRecordId], [ChangedAt]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261218040517_Baseline'
)
BEGIN
    CREATE INDEX [IX_BelongingsNoteHistory_BelongingsRecordId_ChangedAt] ON [BelongingsNoteHistory] ([BelongingsRecordId], [ChangedAt]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261218040517_Baseline'
)
BEGIN
    CREATE INDEX [IX_BelongingsRecords_AcademicQuarterId_Date] ON [BelongingsRecords] ([AcademicQuarterId], [Date]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261218040517_Baseline'
)
BEGIN
    CREATE INDEX [IX_BelongingsRecords_SchoolClassId] ON [BelongingsRecords] ([SchoolClassId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261218040517_Baseline'
)
BEGIN
    CREATE UNIQUE INDEX [UX_Belongings_StudentDay] ON [BelongingsRecords] ([StudentId], [Date]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261218040517_Baseline'
)
BEGIN
    CREATE UNIQUE INDEX [IX_Classes_NormalizedName] ON [Classes] ([NormalizedName]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261218040517_Baseline'
)
BEGIN
    CREATE INDEX [IX_Classes_SortOrder] ON [Classes] ([SortOrder]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261218040517_Baseline'
)
BEGIN
    CREATE INDEX [IX_ClassTeachingAssignments_AcademicYearId] ON [ClassTeachingAssignments] ([AcademicYearId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261218040517_Baseline'
)
BEGIN
    CREATE INDEX [IX_ClassTeachingAssignments_StaffMemberId_AcademicYearId] ON [ClassTeachingAssignments] ([StaffMemberId], [AcademicYearId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261218040517_Baseline'
)
BEGIN
    EXEC(N'CREATE UNIQUE INDEX [UX_ClassTeaching_CoTeacher] ON [ClassTeachingAssignments] ([SchoolClassId], [AcademicYearId]) WHERE [IsActive] = 1 AND [Role] = 2');
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261218040517_Baseline'
)
BEGIN
    EXEC(N'CREATE UNIQUE INDEX [UX_ClassTeaching_Homeroom] ON [ClassTeachingAssignments] ([SchoolClassId], [AcademicYearId]) WHERE [IsActive] = 1 AND [Role] = 1');
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261218040517_Baseline'
)
BEGIN
    EXEC(N'CREATE UNIQUE INDEX [UX_ClassTeaching_StaffOnce] ON [ClassTeachingAssignments] ([SchoolClassId], [AcademicYearId], [StaffMemberId]) WHERE [IsActive] = 1');
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261218040517_Baseline'
)
BEGIN
    CREATE INDEX [IX_ClassTeachingHistory_AcademicYearId] ON [ClassTeachingHistory] ([AcademicYearId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261218040517_Baseline'
)
BEGIN
    CREATE INDEX [IX_ClassTeachingHistory_SchoolClassId_At] ON [ClassTeachingHistory] ([SchoolClassId], [At]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261218040517_Baseline'
)
BEGIN
    CREATE INDEX [IX_ClassTeachingHistory_StaffMemberId] ON [ClassTeachingHistory] ([StaffMemberId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261218040517_Baseline'
)
BEGIN
    CREATE INDEX [IX_ClinicAccountGrants_GrantedAt] ON [ClinicAccountGrants] ([GrantedAt]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261218040517_Baseline'
)
BEGIN
    EXEC(N'CREATE UNIQUE INDEX [IX_ClinicAccountGrants_OneLive] ON [ClinicAccountGrants] ([AccountId], [Permission]) WHERE [RevokedAt] IS NULL');
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261218040517_Baseline'
)
BEGIN
    CREATE INDEX [IX_ClinicAdverseReactions_AdministrationId] ON [ClinicAdverseReactions] ([AdministrationId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261218040517_Baseline'
)
BEGIN
    CREATE INDEX [IX_ClinicAdverseReactions_FollowUpId] ON [ClinicAdverseReactions] ([FollowUpId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261218040517_Baseline'
)
BEGIN
    CREATE INDEX [IX_ClinicAdverseReactions_OrderId] ON [ClinicAdverseReactions] ([OrderId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261218040517_Baseline'
)
BEGIN
    CREATE UNIQUE INDEX [IX_ClinicAdverseReactions_RecordKey] ON [ClinicAdverseReactions] ([RecordKey]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261218040517_Baseline'
)
BEGIN
    CREATE INDEX [IX_ClinicAdverseReactions_StudentId_ObservedAt] ON [ClinicAdverseReactions] ([StudentId], [ObservedAt]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261218040517_Baseline'
)
BEGIN
    CREATE INDEX [IX_ClinicAdverseReactions_VisitId] ON [ClinicAdverseReactions] ([VisitId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261218040517_Baseline'
)
BEGIN
    CREATE UNIQUE INDEX [IX_ClinicAttachments_FileId] ON [ClinicAttachments] ([FileId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261218040517_Baseline'
)
BEGIN
    CREATE INDEX [IX_ClinicAttachments_InjuryReportId] ON [ClinicAttachments] ([InjuryReportId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261218040517_Baseline'
)
BEGIN
    CREATE UNIQUE INDEX [IX_ClinicAttachments_RecordKey] ON [ClinicAttachments] ([RecordKey]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261218040517_Baseline'
)
BEGIN
    CREATE INDEX [IX_ClinicAttachments_RetainUntil] ON [ClinicAttachments] ([RetainUntil]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261218040517_Baseline'
)
BEGIN
    CREATE INDEX [IX_ClinicAttachments_StudentId] ON [ClinicAttachments] ([StudentId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261218040517_Baseline'
)
BEGIN
    CREATE INDEX [IX_ClinicAttachments_VisitId_CapturedAt] ON [ClinicAttachments] ([VisitId], [CapturedAt]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261218040517_Baseline'
)
BEGIN
    EXEC(N'CREATE UNIQUE INDEX [IX_ClinicBeds_LiveLabel] ON [ClinicBeds] ([Label]) WHERE [ArchivedAt] IS NULL');
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261218040517_Baseline'
)
BEGIN
    CREATE INDEX [IX_ClinicDutyShifts_Date_StaffProfileId] ON [ClinicDutyShifts] ([Date], [StaffProfileId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261218040517_Baseline'
)
BEGIN
    EXEC(N'CREATE UNIQUE INDEX [IX_ClinicDutyShifts_OneOpenCheckIn] ON [ClinicDutyShifts] ([StaffProfileId]) WHERE [CheckedInAt] IS NOT NULL AND [CheckedOutAt] IS NULL');
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261218040517_Baseline'
)
BEGIN
    EXEC(N'CREATE UNIQUE INDEX [IX_ClinicDutyShifts_OneReplacement] ON [ClinicDutyShifts] ([ReplacesShiftId]) WHERE [ReplacesShiftId] IS NOT NULL AND [Status] <> 3');
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261218040517_Baseline'
)
BEGIN
    CREATE UNIQUE INDEX [IX_ClinicEmergencyActions_RecordKey] ON [ClinicEmergencyActions] ([RecordKey]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261218040517_Baseline'
)
BEGIN
    CREATE INDEX [IX_ClinicEmergencyActions_StudentId] ON [ClinicEmergencyActions] ([StudentId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261218040517_Baseline'
)
BEGIN
    CREATE INDEX [IX_ClinicEmergencyActions_VisitId_At] ON [ClinicEmergencyActions] ([VisitId], [At]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261218040517_Baseline'
)
BEGIN
    EXEC(N'CREATE UNIQUE INDEX [IX_ClinicFacilities_LiveName] ON [ClinicFacilities] ([Name]) WHERE [ArchivedAt] IS NULL');
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261218040517_Baseline'
)
BEGIN
    CREATE INDEX [IX_ClinicFiles_ApplicationId] ON [ClinicFiles] ([ApplicationId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261218040517_Baseline'
)
BEGIN
    CREATE INDEX [IX_ClinicFiles_DocumentTypeId] ON [ClinicFiles] ([DocumentTypeId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261218040517_Baseline'
)
BEGIN
    CREATE INDEX [IX_ClinicFiles_OwnerType_OwnerId] ON [ClinicFiles] ([OwnerType], [OwnerId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261218040517_Baseline'
)
BEGIN
    CREATE UNIQUE INDEX [IX_ClinicFiles_StoredName] ON [ClinicFiles] ([StoredName]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261218040517_Baseline'
)
BEGIN
    EXEC(N'CREATE UNIQUE INDEX [IX_ClinicFiles_StudentDocumentId] ON [ClinicFiles] ([StudentDocumentId]) WHERE [StudentDocumentId] IS NOT NULL');
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261218040517_Baseline'
)
BEGIN
    CREATE INDEX [IX_ClinicFiles_StudentId] ON [ClinicFiles] ([StudentId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261218040517_Baseline'
)
BEGIN
    CREATE UNIQUE INDEX [IX_ClinicFollowUps_RecordKey] ON [ClinicFollowUps] ([RecordKey]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261218040517_Baseline'
)
BEGIN
    CREATE INDEX [IX_ClinicFollowUps_Status_DueOn] ON [ClinicFollowUps] ([Status], [DueOn]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261218040517_Baseline'
)
BEGIN
    CREATE INDEX [IX_ClinicFollowUps_StudentId_DueOn] ON [ClinicFollowUps] ([StudentId], [DueOn]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261218040517_Baseline'
)
BEGIN
    CREATE INDEX [IX_ClinicFollowUps_VisitId] ON [ClinicFollowUps] ([VisitId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261218040517_Baseline'
)
BEGIN
    CREATE INDEX [IX_ClinicGuardianCollections_GuardianId] ON [ClinicGuardianCollections] ([GuardianId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261218040517_Baseline'
)
BEGIN
    CREATE INDEX [IX_ClinicGuardianCollections_StudentId] ON [ClinicGuardianCollections] ([StudentId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261218040517_Baseline'
)
BEGIN
    CREATE UNIQUE INDEX [IX_ClinicGuardianCollections_VisitId] ON [ClinicGuardianCollections] ([VisitId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261218040517_Baseline'
)
BEGIN
    EXEC(N'CREATE UNIQUE INDEX [IX_ClinicHospitalReferrals_OneLivePerVisit] ON [ClinicHospitalReferrals] ([VisitId]) WHERE [Status] <> 3');
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261218040517_Baseline'
)
BEGIN
    CREATE UNIQUE INDEX [IX_ClinicHospitalReferrals_RecordKey] ON [ClinicHospitalReferrals] ([RecordKey]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261218040517_Baseline'
)
BEGIN
    CREATE INDEX [IX_ClinicHospitalReferrals_ReferredAt] ON [ClinicHospitalReferrals] ([ReferredAt]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261218040517_Baseline'
)
BEGIN
    CREATE INDEX [IX_ClinicHospitalReferrals_StudentId] ON [ClinicHospitalReferrals] ([StudentId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261218040517_Baseline'
)
BEGIN
    CREATE INDEX [IX_ClinicMedicationOrders_AuthorizationId] ON [ClinicMedicationOrders] ([AuthorizationId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261218040517_Baseline'
)
BEGIN
    CREATE INDEX [IX_ClinicMedicationOrders_MedicineId] ON [ClinicMedicationOrders] ([MedicineId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261218040517_Baseline'
)
BEGIN
    CREATE INDEX [IX_ClinicMedicationOrders_PrescriptionFileId] ON [ClinicMedicationOrders] ([PrescriptionFileId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261218040517_Baseline'
)
BEGIN
    CREATE UNIQUE INDEX [IX_ClinicMedicationOrders_RecordKey] ON [ClinicMedicationOrders] ([RecordKey]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261218040517_Baseline'
)
BEGIN
    CREATE INDEX [IX_ClinicMedicationOrders_StandingOrderId] ON [ClinicMedicationOrders] ([StandingOrderId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261218040517_Baseline'
)
BEGIN
    CREATE INDEX [IX_ClinicMedicationOrders_StudentId_OrderedAt] ON [ClinicMedicationOrders] ([StudentId], [OrderedAt]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261218040517_Baseline'
)
BEGIN
    CREATE INDEX [IX_ClinicMedicationOrders_VisitId_Status] ON [ClinicMedicationOrders] ([VisitId], [Status]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261218040517_Baseline'
)
BEGIN
    CREATE UNIQUE INDEX [IX_ClinicMedicineInteractions_IngredientA_IngredientB] ON [ClinicMedicineInteractions] ([IngredientA], [IngredientB]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261218040517_Baseline'
)
BEGIN
    CREATE INDEX [IX_ClinicMedicines_ActiveIngredient] ON [ClinicMedicines] ([ActiveIngredient]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261218040517_Baseline'
)
BEGIN
    EXEC(N'CREATE UNIQUE INDEX [IX_ClinicMedicines_Product] ON [ClinicMedicines] ([Name], [Strength], [Form]) WHERE [Strength] IS NOT NULL');
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261218040517_Baseline'
)
BEGIN
    CREATE UNIQUE INDEX [IX_ClinicNotificationTemplates_Event_Language] ON [ClinicNotificationTemplates] ([Event], [Language]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261218040517_Baseline'
)
BEGIN
    CREATE UNIQUE INDEX [IX_ClinicObservationReadings_RecordKey] ON [ClinicObservationReadings] ([RecordKey]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261218040517_Baseline'
)
BEGIN
    CREATE INDEX [IX_ClinicObservationReadings_SessionId_At] ON [ClinicObservationReadings] ([SessionId], [At]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261218040517_Baseline'
)
BEGIN
    CREATE INDEX [IX_ClinicObservationReadings_VisitId] ON [ClinicObservationReadings] ([VisitId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261218040517_Baseline'
)
BEGIN
    CREATE INDEX [IX_ClinicObservationReadings_VitalSignId] ON [ClinicObservationReadings] ([VitalSignId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261218040517_Baseline'
)
BEGIN
    EXEC(N'CREATE UNIQUE INDEX [IX_ClinicObservationSessions_OneOpenPerBed] ON [ClinicObservationSessions] ([BedId]) WHERE [EndedAt] IS NULL');
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261218040517_Baseline'
)
BEGIN
    EXEC(N'CREATE UNIQUE INDEX [IX_ClinicObservationSessions_OneOpenPerVisit] ON [ClinicObservationSessions] ([VisitId]) WHERE [EndedAt] IS NULL');
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261218040517_Baseline'
)
BEGIN
    CREATE UNIQUE INDEX [IX_ClinicObservationSessions_RecordKey] ON [ClinicObservationSessions] ([RecordKey]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261218040517_Baseline'
)
BEGIN
    CREATE INDEX [IX_ClinicObservationSessions_StartedAt] ON [ClinicObservationSessions] ([StartedAt]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261218040517_Baseline'
)
BEGIN
    CREATE INDEX [IX_ClinicObservationSessions_StudentId] ON [ClinicObservationSessions] ([StudentId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261218040517_Baseline'
)
BEGIN
    CREATE UNIQUE INDEX [IX_ClinicStaffProfiles_StaffMemberId] ON [ClinicStaffProfiles] ([StaffMemberId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261218040517_Baseline'
)
BEGIN
    CREATE UNIQUE INDEX [IX_ClinicStockBatches_MedicineId_BatchNumber] ON [ClinicStockBatches] ([MedicineId], [BatchNumber]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261218040517_Baseline'
)
BEGIN
    CREATE INDEX [IX_ClinicStockBatches_MedicineId_ExpiresOn] ON [ClinicStockBatches] ([MedicineId], [ExpiresOn]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261218040517_Baseline'
)
BEGIN
    CREATE INDEX [IX_ClinicStockTransactions_BatchId_At] ON [ClinicStockTransactions] ([BatchId], [At]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261218040517_Baseline'
)
BEGIN
    CREATE INDEX [IX_ClinicStockTransactions_MedicineId_At] ON [ClinicStockTransactions] ([MedicineId], [At]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261218040517_Baseline'
)
BEGIN
    EXEC(N'CREATE UNIQUE INDEX [IX_ClinicStockTransactions_OneIssuePerDose] ON [ClinicStockTransactions] ([AdministrationId]) WHERE [AdministrationId] IS NOT NULL AND [Kind] = 2');
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261218040517_Baseline'
)
BEGIN
    EXEC(N'CREATE UNIQUE INDEX [IX_ClinicStockTransactions_ReversesId] ON [ClinicStockTransactions] ([ReversesId]) WHERE [ReversesId] IS NOT NULL');
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261218040517_Baseline'
)
BEGIN
    CREATE INDEX [IX_ClinicVisitEvents_At] ON [ClinicVisitEvents] ([At]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261218040517_Baseline'
)
BEGIN
    CREATE UNIQUE INDEX [IX_ClinicVisitEvents_RecordKey] ON [ClinicVisitEvents] ([RecordKey]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261218040517_Baseline'
)
BEGIN
    CREATE INDEX [IX_ClinicVisitEvents_VisitId_At] ON [ClinicVisitEvents] ([VisitId], [At]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261218040517_Baseline'
)
BEGIN
    CREATE INDEX [IX_ClinicVisits_ArrivedAt] ON [ClinicVisits] ([ArrivedAt]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261218040517_Baseline'
)
BEGIN
    CREATE INDEX [IX_ClinicVisits_ContactedGuardianId] ON [ClinicVisits] ([ContactedGuardianId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261218040517_Baseline'
)
BEGIN
    EXEC(N'CREATE UNIQUE INDEX [IX_ClinicVisits_DismissalRequestId] ON [ClinicVisits] ([DismissalRequestId]) WHERE [DismissalRequestId] IS NOT NULL');
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261218040517_Baseline'
)
BEGIN
    CREATE INDEX [IX_ClinicVisits_FloorLessonExitId] ON [ClinicVisits] ([FloorLessonExitId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261218040517_Baseline'
)
BEGIN
    CREATE UNIQUE INDEX [IX_ClinicVisits_Number] ON [ClinicVisits] ([Number]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261218040517_Baseline'
)
BEGIN
    EXEC(N'CREATE UNIQUE INDEX [IX_ClinicVisits_OneOpenPerStudent] ON [ClinicVisits] ([StudentId]) WHERE [Status] IN (1, 2, 3, 4)');
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261218040517_Baseline'
)
BEGIN
    EXEC(N'CREATE INDEX [IX_ClinicVisits_Open] ON [ClinicVisits] ([Status]) WHERE [Status] IN (1, 2, 3, 4)');
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261218040517_Baseline'
)
BEGIN
    EXEC(N'CREATE INDEX [IX_ClinicVisits_Queue] ON [ClinicVisits] ([Stage], [Urgency]) WHERE [Status] IN (1, 2, 3, 4)');
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261218040517_Baseline'
)
BEGIN
    CREATE UNIQUE INDEX [IX_ClinicVisits_RecordKey] ON [ClinicVisits] ([RecordKey]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261218040517_Baseline'
)
BEGIN
    CREATE INDEX [IX_ClinicVisits_ReturnClassId] ON [ClinicVisits] ([ReturnClassId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261218040517_Baseline'
)
BEGIN
    CREATE INDEX [IX_ClinicVisits_SchoolClassId] ON [ClinicVisits] ([SchoolClassId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261218040517_Baseline'
)
BEGIN
    CREATE INDEX [IX_ClinicVisits_StudentId_ArrivedAt] ON [ClinicVisits] ([StudentId], [ArrivedAt]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261218040517_Baseline'
)
BEGIN
    EXEC(N'CREATE UNIQUE INDEX [IX_ClinicVisits_StudentMovementId] ON [ClinicVisits] ([StudentMovementId]) WHERE [StudentMovementId] IS NOT NULL');
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261218040517_Baseline'
)
BEGIN
    CREATE INDEX [IX_ClinicVisitStepLogs_At] ON [ClinicVisitStepLogs] ([At]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261218040517_Baseline'
)
BEGIN
    CREATE INDEX [IX_ClinicVisitStepLogs_StudentId] ON [ClinicVisitStepLogs] ([StudentId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261218040517_Baseline'
)
BEGIN
    CREATE INDEX [IX_ClinicVisitStepLogs_VisitId_At] ON [ClinicVisitStepLogs] ([VisitId], [At]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261218040517_Baseline'
)
BEGIN
    CREATE INDEX [IX_ClinicVitalSigns_VisitId_RecordedAt] ON [ClinicVitalSigns] ([VisitId], [RecordedAt]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261218040517_Baseline'
)
BEGIN
    CREATE UNIQUE INDEX [IX_ConsultationRevisions_ConsultationId_Revision] ON [ConsultationRevisions] ([ConsultationId], [Revision]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261218040517_Baseline'
)
BEGIN
    CREATE UNIQUE INDEX [IX_ConsultationRevisions_RecordKey] ON [ConsultationRevisions] ([RecordKey]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261218040517_Baseline'
)
BEGIN
    CREATE INDEX [IX_CredentialExports_Status_CreatedAt] ON [CredentialExports] ([Status], [CreatedAt]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261218040517_Baseline'
)
BEGIN
    CREATE INDEX [IX_DepartmentHeadAssignments_DepartmentId_AssignedAt] ON [DepartmentHeadAssignments] ([DepartmentId], [AssignedAt]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261218040517_Baseline'
)
BEGIN
    EXEC(N'CREATE UNIQUE INDEX [UX_DepartmentHead_CurrentPerDepartment] ON [DepartmentHeadAssignments] ([DepartmentId]) WHERE [IsCurrent] = 1');
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261218040517_Baseline'
)
BEGIN
    EXEC(N'CREATE UNIQUE INDEX [UX_DepartmentHead_CurrentPerTeacher] ON [DepartmentHeadAssignments] ([TeacherId]) WHERE [IsCurrent] = 1');
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261218040517_Baseline'
)
BEGIN
    CREATE UNIQUE INDEX [IX_Departments_NormalizedName] ON [Departments] ([NormalizedName]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261218040517_Baseline'
)
BEGIN
    CREATE INDEX [IX_DepartmentSubcategories_ParentId] ON [DepartmentSubcategories] ([ParentId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261218040517_Baseline'
)
BEGIN
    CREATE UNIQUE INDEX [UX_DepartmentSubcategories_Name] ON [DepartmentSubcategories] ([DepartmentId], [ParentId], [NormalizedName]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261218040517_Baseline'
)
BEGIN
    CREATE INDEX [IX_DismissalRequests_Date_Status] ON [DismissalRequests] ([Date], [Status]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261218040517_Baseline'
)
BEGIN
    CREATE UNIQUE INDEX [IX_DismissalRequests_Number] ON [DismissalRequests] ([Number]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261218040517_Baseline'
)
BEGIN
    CREATE INDEX [IX_DismissalRequests_PickupGuardianId] ON [DismissalRequests] ([PickupGuardianId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261218040517_Baseline'
)
BEGIN
    CREATE INDEX [IX_DismissalRequests_RequestedByGuardianId] ON [DismissalRequests] ([RequestedByGuardianId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261218040517_Baseline'
)
BEGIN
    CREATE INDEX [IX_DismissalRequests_SchoolClassId] ON [DismissalRequests] ([SchoolClassId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261218040517_Baseline'
)
BEGIN
    CREATE INDEX [IX_DismissalRequests_StudentId_Date] ON [DismissalRequests] ([StudentId], [Date]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261218040517_Baseline'
)
BEGIN
    CREATE UNIQUE INDEX [IX_DoctorConsultations_RecordKey] ON [DoctorConsultations] ([RecordKey]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261218040517_Baseline'
)
BEGIN
    CREATE INDEX [IX_DoctorConsultations_StudentId_StartedAt] ON [DoctorConsultations] ([StudentId], [StartedAt]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261218040517_Baseline'
)
BEGIN
    CREATE UNIQUE INDEX [IX_DoctorConsultations_VisitId] ON [DoctorConsultations] ([VisitId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261218040517_Baseline'
)
BEGIN
    CREATE INDEX [IX_DutyAssignmentClasses_SchoolClassId] ON [DutyAssignmentClasses] ([SchoolClassId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261218040517_Baseline'
)
BEGIN
    CREATE INDEX [IX_DutyAssignments_BackupStaffId] ON [DutyAssignments] ([BackupStaffId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261218040517_Baseline'
)
BEGIN
    CREATE INDEX [IX_DutyAssignments_DutyDate_Component] ON [DutyAssignments] ([DutyDate], [Component]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261218040517_Baseline'
)
BEGIN
    CREATE INDEX [IX_DutyAssignments_DutyDate_Status] ON [DutyAssignments] ([DutyDate], [Status]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261218040517_Baseline'
)
BEGIN
    CREATE INDEX [IX_DutyAssignments_DutyType] ON [DutyAssignments] ([DutyType]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261218040517_Baseline'
)
BEGIN
    CREATE INDEX [IX_DutyAssignments_PrimaryStaffId] ON [DutyAssignments] ([PrimaryStaffId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261218040517_Baseline'
)
BEGIN
    CREATE INDEX [IX_DutyAudits_DutyAssignmentId_ChangedAt] ON [DutyAudits] ([DutyAssignmentId], [ChangedAt]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261218040517_Baseline'
)
BEGIN
    CREATE INDEX [IX_DutyAudits_DutyDate] ON [DutyAudits] ([DutyDate]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261218040517_Baseline'
)
BEGIN
    CREATE INDEX [IX_DutyBackupResponses_DutyAssignmentId_RecordedAt] ON [DutyBackupResponses] ([DutyAssignmentId], [RecordedAt]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261218040517_Baseline'
)
BEGIN
    CREATE INDEX [IX_DutyBackupResponses_StaffMemberId] ON [DutyBackupResponses] ([StaffMemberId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261218040517_Baseline'
)
BEGIN
    CREATE INDEX [IX_DutyCoverageReports_DutyAssignmentId] ON [DutyCoverageReports] ([DutyAssignmentId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261218040517_Baseline'
)
BEGIN
    CREATE INDEX [IX_DutyCoverageReports_DutyDate_Component] ON [DutyCoverageReports] ([DutyDate], [Component]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261218040517_Baseline'
)
BEGIN
    CREATE INDEX [IX_DutyCoverageReports_SupersedesId] ON [DutyCoverageReports] ([SupersedesId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261218040517_Baseline'
)
BEGIN
    CREATE UNIQUE INDEX [IX_DutyMainDuties_Name] ON [DutyMainDuties] ([Name]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261218040517_Baseline'
)
BEGIN
    CREATE UNIQUE INDEX [IX_DutyMainDuties_Slug] ON [DutyMainDuties] ([Slug]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261218040517_Baseline'
)
BEGIN
    CREATE INDEX [IX_DutyMainSchedules_DutyType_EffectiveFrom] ON [DutyMainSchedules] ([DutyType], [EffectiveFrom]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261218040517_Baseline'
)
BEGIN
    CREATE UNIQUE INDEX [IX_DutySections_Slug] ON [DutySections] ([Slug]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261218040517_Baseline'
)
BEGIN
    CREATE INDEX [IX_DutySectionSchedules_DepartmentId] ON [DutySectionSchedules] ([DepartmentId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261218040517_Baseline'
)
BEGIN
    CREATE INDEX [IX_DutySectionSchedules_DutySectionId_EffectiveFrom] ON [DutySectionSchedules] ([DutySectionId], [EffectiveFrom]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261218040517_Baseline'
)
BEGIN
    CREATE INDEX [IX_DutyStaffAssignments_StaffMemberId_AssignedAt] ON [DutyStaffAssignments] ([StaffMemberId], [AssignedAt]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261218040517_Baseline'
)
BEGIN
    EXEC(N'CREATE UNIQUE INDEX [UX_DutyStaff_CurrentRole] ON [DutyStaffAssignments] ([DutyAssignmentId], [Role]) WHERE [IsCurrent] = 1');
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261218040517_Baseline'
)
BEGIN
    CREATE INDEX [IX_EnrollmentRegister_AcademicYearId] ON [EnrollmentRegister] ([AcademicYearId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261218040517_Baseline'
)
BEGIN
    CREATE UNIQUE INDEX [IX_EnrollmentRegister_RegisterNumber] ON [EnrollmentRegister] ([RegisterNumber]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261218040517_Baseline'
)
BEGIN
    CREATE UNIQUE INDEX [IX_EnrollmentRegister_StudentId] ON [EnrollmentRegister] ([StudentId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261218040517_Baseline'
)
BEGIN
    CREATE INDEX [IX_EnrollmentRegister_WithdrawalId] ON [EnrollmentRegister] ([WithdrawalId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261218040517_Baseline'
)
BEGIN
    CREATE INDEX [IX_FloorAreaInspections_AcademicYearId] ON [FloorAreaInspections] ([AcademicYearId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261218040517_Baseline'
)
BEGIN
    CREATE INDEX [IX_FloorAreaInspections_Date_TimeSlotId_Round] ON [FloorAreaInspections] ([Date], [TimeSlotId], [Round]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261218040517_Baseline'
)
BEGIN
    CREATE UNIQUE INDEX [IX_FloorAreaInspections_FloorAreaId_Date_TimeSlotId_Round] ON [FloorAreaInspections] ([FloorAreaId], [Date], [TimeSlotId], [Round]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261218040517_Baseline'
)
BEGIN
    CREATE INDEX [IX_FloorAreaInspections_FloorId_Date] ON [FloorAreaInspections] ([FloorId], [Date]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261218040517_Baseline'
)
BEGIN
    CREATE INDEX [IX_FloorAreaInspections_InspectorStaffId] ON [FloorAreaInspections] ([InspectorStaffId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261218040517_Baseline'
)
BEGIN
    CREATE INDEX [IX_FloorAreaInspections_TimeSlotId] ON [FloorAreaInspections] ([TimeSlotId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261218040517_Baseline'
)
BEGIN
    EXEC(N'CREATE UNIQUE INDEX [IX_FloorAreas_FloorId_NormalizedName] ON [FloorAreas] ([FloorId], [NormalizedName]) WHERE [NormalizedName] IS NOT NULL');
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261218040517_Baseline'
)
BEGIN
    EXEC(N'CREATE UNIQUE INDEX [IX_FloorAreas_SchoolClassId] ON [FloorAreas] ([SchoolClassId]) WHERE [SchoolClassId] IS NOT NULL');
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261218040517_Baseline'
)
BEGIN
    CREATE INDEX [IX_FloorAuditAccess_FloorId] ON [FloorAuditAccess] ([FloorId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261218040517_Baseline'
)
BEGIN
    CREATE INDEX [IX_FloorAuditAccess_StaffMemberId_EndedAt] ON [FloorAuditAccess] ([StaffMemberId], [EndedAt]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261218040517_Baseline'
)
BEGIN
    CREATE UNIQUE INDEX [IX_FloorAuditItems_NormalizedName] ON [FloorAuditItems] ([NormalizedName]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261218040517_Baseline'
)
BEGIN
    CREATE INDEX [IX_FloorAuditLog_At] ON [FloorAuditLog] ([At]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261218040517_Baseline'
)
BEGIN
    CREATE INDEX [IX_FloorAuditLog_Entity_EntityId] ON [FloorAuditLog] ([Entity], [EntityId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261218040517_Baseline'
)
BEGIN
    CREATE INDEX [IX_FloorInspectionAttachments_InspectionId] ON [FloorInspectionAttachments] ([InspectionId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261218040517_Baseline'
)
BEGIN
    CREATE UNIQUE INDEX [IX_FloorInspectionAttachments_StoredName] ON [FloorInspectionAttachments] ([StoredName]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261218040517_Baseline'
)
BEGIN
    EXEC(N'CREATE UNIQUE INDEX [IX_FloorInspectionResponses_InspectionId_ItemId] ON [FloorInspectionResponses] ([InspectionId], [ItemId]) WHERE [ItemId] IS NOT NULL');
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261218040517_Baseline'
)
BEGIN
    CREATE INDEX [IX_FloorInspectionResponses_ItemId] ON [FloorInspectionResponses] ([ItemId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261218040517_Baseline'
)
BEGIN
    CREATE INDEX [IX_FloorLessonChanges_ByStaffId] ON [FloorLessonChanges] ([ByStaffId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261218040517_Baseline'
)
BEGIN
    CREATE INDEX [IX_FloorLessonChanges_CheckId] ON [FloorLessonChanges] ([CheckId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261218040517_Baseline'
)
BEGIN
    CREATE INDEX [IX_FloorLessonChanges_ExitId] ON [FloorLessonChanges] ([ExitId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261218040517_Baseline'
)
BEGIN
    CREATE INDEX [IX_FloorLessonChanges_SessionId_At] ON [FloorLessonChanges] ([SessionId], [At]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261218040517_Baseline'
)
BEGIN
    EXEC(N'CREATE UNIQUE INDEX [IX_FloorLessonChecks_SessionId_CheckNumber] ON [FloorLessonChecks] ([SessionId], [CheckNumber]) WHERE [VoidedAt] IS NULL');
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261218040517_Baseline'
)
BEGIN
    CREATE INDEX [IX_FloorLessonChecks_SubmittedByStaffId] ON [FloorLessonChecks] ([SubmittedByStaffId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261218040517_Baseline'
)
BEGIN
    CREATE INDEX [IX_FloorLessonChecks_UpdatedByStaffId] ON [FloorLessonChecks] ([UpdatedByStaffId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261218040517_Baseline'
)
BEGIN
    CREATE INDEX [IX_FloorLessonChecks_VoidedByStaffId] ON [FloorLessonChecks] ([VoidedByStaffId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261218040517_Baseline'
)
BEGIN
    CREATE INDEX [IX_FloorLessonExits_RecordedByStaffId] ON [FloorLessonExits] ([RecordedByStaffId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261218040517_Baseline'
)
BEGIN
    CREATE INDEX [IX_FloorLessonExits_SessionId_ExitTime] ON [FloorLessonExits] ([SessionId], [ExitTime]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261218040517_Baseline'
)
BEGIN
    CREATE INDEX [IX_FloorLessonExits_UpdatedByStaffId] ON [FloorLessonExits] ([UpdatedByStaffId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261218040517_Baseline'
)
BEGIN
    CREATE INDEX [IX_FloorLessonExits_VoidedByStaffId] ON [FloorLessonExits] ([VoidedByStaffId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261218040517_Baseline'
)
BEGIN
    CREATE INDEX [IX_FloorLessonSessions_FloorId_Date] ON [FloorLessonSessions] ([FloorId], [Date]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261218040517_Baseline'
)
BEGIN
    CREATE UNIQUE INDEX [IX_FloorLessonSessions_SchoolClassId_Date_PeriodNumber] ON [FloorLessonSessions] ([SchoolClassId], [Date], [PeriodNumber]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261218040517_Baseline'
)
BEGIN
    CREATE INDEX [IX_FloorLessonSessions_SupervisorStaffId] ON [FloorLessonSessions] ([SupervisorStaffId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261218040517_Baseline'
)
BEGIN
    CREATE INDEX [IX_FloorLessonSessions_TimeSlotId] ON [FloorLessonSessions] ([TimeSlotId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261218040517_Baseline'
)
BEGIN
    CREATE INDEX [IX_FloorReportEvents_FloorReportId_At] ON [FloorReportEvents] ([FloorReportId], [At]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261218040517_Baseline'
)
BEGIN
    CREATE INDEX [IX_FloorReports_CreatedByStaffId] ON [FloorReports] ([CreatedByStaffId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261218040517_Baseline'
)
BEGIN
    CREATE INDEX [IX_FloorReports_FloorId_Status] ON [FloorReports] ([FloorId], [Status]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261218040517_Baseline'
)
BEGIN
    CREATE INDEX [IX_FloorReports_RecipientStaffId] ON [FloorReports] ([RecipientStaffId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261218040517_Baseline'
)
BEGIN
    CREATE INDEX [IX_FloorReports_RelatedStaffId] ON [FloorReports] ([RelatedStaffId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261218040517_Baseline'
)
BEGIN
    EXEC(N'CREATE UNIQUE INDEX [IX_FloorStaffAssignments_SourceKey] ON [FloorStaffAssignments] ([SourceKey]) WHERE [SourceKey] IS NOT NULL');
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261218040517_Baseline'
)
BEGIN
    CREATE INDEX [IX_FloorStaffAssignments_StaffMemberId_IsCurrent] ON [FloorStaffAssignments] ([StaffMemberId], [IsCurrent]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261218040517_Baseline'
)
BEGIN
    EXEC(N'CREATE UNIQUE INDEX [UX_FloorStaff_CurrentRole] ON [FloorStaffAssignments] ([FloorId], [StaffMemberId], [Role]) WHERE [IsCurrent] = 1');
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261218040517_Baseline'
)
BEGIN
    EXEC(N'CREATE UNIQUE INDEX [UX_FloorStaff_OneLead] ON [FloorStaffAssignments] ([FloorId], [Role]) WHERE [IsCurrent] = 1 AND [Role] IN (1, 2)');
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261218040517_Baseline'
)
BEGIN
    CREATE INDEX [IX_FloorStaffClasses_SchoolClassId] ON [FloorStaffClasses] ([SchoolClassId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261218040517_Baseline'
)
BEGIN
    CREATE INDEX [IX_FloorTicketEvents_FloorTicketId_At] ON [FloorTicketEvents] ([FloorTicketId], [At]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261218040517_Baseline'
)
BEGIN
    CREATE INDEX [IX_FloorTickets_AssignedSocialWorkerId] ON [FloorTickets] ([AssignedSocialWorkerId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261218040517_Baseline'
)
BEGIN
    CREATE INDEX [IX_FloorTickets_CreatedByStaffId] ON [FloorTickets] ([CreatedByStaffId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261218040517_Baseline'
)
BEGIN
    CREATE INDEX [IX_FloorTickets_FloorId_Status] ON [FloorTickets] ([FloorId], [Status]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261218040517_Baseline'
)
BEGIN
    CREATE INDEX [IX_FloorTickets_Number] ON [FloorTickets] ([Number]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261218040517_Baseline'
)
BEGIN
    CREATE INDEX [IX_FloorTickets_SchoolClassId] ON [FloorTickets] ([SchoolClassId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261218040517_Baseline'
)
BEGIN
    CREATE INDEX [IX_FloorTickets_StudentId] ON [FloorTickets] ([StudentId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261218040517_Baseline'
)
BEGIN
    CREATE INDEX [IX_GuardianConsents_GuardianId] ON [GuardianConsents] ([GuardianId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261218040517_Baseline'
)
BEGIN
    EXEC(N'CREATE UNIQUE INDEX [IX_GuardianConsents_OneCurrent] ON [GuardianConsents] ([StudentId], [Purpose]) WHERE [SupersededAt] IS NULL');
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261218040517_Baseline'
)
BEGIN
    CREATE INDEX [IX_GuardianConsents_Purpose_Status] ON [GuardianConsents] ([Purpose], [Status]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261218040517_Baseline'
)
BEGIN
    EXEC(N'CREATE UNIQUE INDEX [IX_GuardianDuplicateProposals_GuardianAId_GuardianBId] ON [GuardianDuplicateProposals] ([GuardianAId], [GuardianBId]) WHERE [Status] = 1');
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261218040517_Baseline'
)
BEGIN
    CREATE INDEX [IX_GuardianDuplicateProposals_GuardianBId] ON [GuardianDuplicateProposals] ([GuardianBId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261218040517_Baseline'
)
BEGIN
    CREATE INDEX [IX_GuardianDuplicateProposals_Status] ON [GuardianDuplicateProposals] ([Status]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261218040517_Baseline'
)
BEGIN
    CREATE INDEX [IX_GuardianLegalEvidence_ExpiresOn] ON [GuardianLegalEvidence] ([ExpiresOn]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261218040517_Baseline'
)
BEGIN
    CREATE INDEX [IX_GuardianLegalEvidence_GuardianId_Status] ON [GuardianLegalEvidence] ([GuardianId], [Status]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261218040517_Baseline'
)
BEGIN
    CREATE INDEX [IX_GuardianLegalEvidenceStudents_StudentId] ON [GuardianLegalEvidenceStudents] ([StudentId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261218040517_Baseline'
)
BEGIN
    CREATE INDEX [IX_GuardianNotifications_CreatedAt] ON [GuardianNotifications] ([CreatedAt]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261218040517_Baseline'
)
BEGIN
    CREATE INDEX [IX_GuardianNotifications_GuardianId] ON [GuardianNotifications] ([GuardianId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261218040517_Baseline'
)
BEGIN
    CREATE UNIQUE INDEX [IX_GuardianNotifications_RecordKey] ON [GuardianNotifications] ([RecordKey]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261218040517_Baseline'
)
BEGIN
    CREATE INDEX [IX_GuardianNotifications_Status_NextAttemptAt] ON [GuardianNotifications] ([Status], [NextAttemptAt]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261218040517_Baseline'
)
BEGIN
    CREATE INDEX [IX_GuardianNotifications_StudentId] ON [GuardianNotifications] ([StudentId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261218040517_Baseline'
)
BEGIN
    CREATE INDEX [IX_GuardianNotifications_VisitId_Event] ON [GuardianNotifications] ([VisitId], [Event]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261218040517_Baseline'
)
BEGIN
    CREATE INDEX [IX_Guardians_FullName] ON [Guardians] ([FullName]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261218040517_Baseline'
)
BEGIN
    CREATE INDEX [IX_Guardians_MergedIntoGuardianId] ON [Guardians] ([MergedIntoGuardianId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261218040517_Baseline'
)
BEGIN
    CREATE INDEX [IX_Guardians_NormalizedPhone] ON [Guardians] ([NormalizedPhone]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261218040517_Baseline'
)
BEGIN
    CREATE INDEX [IX_HealthBreakGlassSessions_ActorUserAccountId_StudentId_EndedAt] ON [HealthBreakGlassSessions] ([ActorUserAccountId], [StudentId], [EndedAt]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261218040517_Baseline'
)
BEGIN
    CREATE INDEX [IX_HealthBreakGlassSessions_ReviewStatus_StartedAt] ON [HealthBreakGlassSessions] ([ReviewStatus], [StartedAt]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261218040517_Baseline'
)
BEGIN
    CREATE INDEX [IX_HealthBreakGlassSessions_StudentId_StartedAt] ON [HealthBreakGlassSessions] ([StudentId], [StartedAt]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261218040517_Baseline'
)
BEGIN
    CREATE UNIQUE INDEX [IX_HealthConditions_RecordKey] ON [HealthConditions] ([RecordKey]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261218040517_Baseline'
)
BEGIN
    EXEC(N'CREATE INDEX [IX_HealthConditions_SharedNotices] ON [HealthConditions] ([StudentId], [Severity]) WHERE [Active] = 1 AND [ShareWithStaff] = 1 AND [ShareApprovedAt] IS NOT NULL');
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261218040517_Baseline'
)
BEGIN
    CREATE INDEX [IX_HealthConditions_StudentId_Active] ON [HealthConditions] ([StudentId], [Active]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261218040517_Baseline'
)
BEGIN
    CREATE UNIQUE INDEX [IX_HealthRecordChanges_RecordKey] ON [HealthRecordChanges] ([RecordKey]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261218040517_Baseline'
)
BEGIN
    CREATE INDEX [IX_HealthRecordChanges_RecordType_RecordId_ChangedAt] ON [HealthRecordChanges] ([RecordType], [RecordId], [ChangedAt]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261218040517_Baseline'
)
BEGIN
    CREATE INDEX [IX_HealthRecordChanges_StudentId_ChangedAt] ON [HealthRecordChanges] ([StudentId], [ChangedAt]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261218040517_Baseline'
)
BEGIN
    CREATE INDEX [IX_HrPermissionGrants_Permission_RevokedAt] ON [HrPermissionGrants] ([Permission], [RevokedAt]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261218040517_Baseline'
)
BEGIN
    CREATE INDEX [IX_HrPermissionGrants_StaffMemberId] ON [HrPermissionGrants] ([StaffMemberId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261218040517_Baseline'
)
BEGIN
    CREATE INDEX [IX_HrPermissionGrants_StaffPositionId] ON [HrPermissionGrants] ([StaffPositionId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261218040517_Baseline'
)
BEGIN
    CREATE INDEX [IX_HrRequestEvents_At] ON [HrRequestEvents] ([At]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261218040517_Baseline'
)
BEGIN
    CREATE INDEX [IX_HrRequestEvents_HrRequestId_At] ON [HrRequestEvents] ([HrRequestId], [At]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261218040517_Baseline'
)
BEGIN
    CREATE INDEX [IX_HrRequests_DutyAssignmentId] ON [HrRequests] ([DutyAssignmentId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261218040517_Baseline'
)
BEGIN
    CREATE INDEX [IX_HrRequests_StaffDocumentTypeId] ON [HrRequests] ([StaffDocumentTypeId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261218040517_Baseline'
)
BEGIN
    CREATE INDEX [IX_HrRequests_StaffMemberId_Status] ON [HrRequests] ([StaffMemberId], [Status]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261218040517_Baseline'
)
BEGIN
    CREATE INDEX [IX_HrRequests_Status_LastSubmittedAt] ON [HrRequests] ([Status], [LastSubmittedAt]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261218040517_Baseline'
)
BEGIN
    CREATE INDEX [IX_IncidentActions_IncidentId_SortOrder] ON [IncidentActions] ([IncidentId], [SortOrder]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261218040517_Baseline'
)
BEGIN
    CREATE INDEX [IX_IncidentHistory_IncidentId_At] ON [IncidentHistory] ([IncidentId], [At]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261218040517_Baseline'
)
BEGIN
    CREATE INDEX [IX_Incidents_IncidentDate] ON [Incidents] ([IncidentDate]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261218040517_Baseline'
)
BEGIN
    CREATE INDEX [IX_Incidents_PreparedByStaffId] ON [Incidents] ([PreparedByStaffId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261218040517_Baseline'
)
BEGIN
    CREATE INDEX [IX_Incidents_ReviewedByStaffId] ON [Incidents] ([ReviewedByStaffId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261218040517_Baseline'
)
BEGIN
    CREATE INDEX [IX_Incidents_Status_Severity] ON [Incidents] ([Status], [Severity]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261218040517_Baseline'
)
BEGIN
    CREATE UNIQUE INDEX [UX_Incident_Reference] ON [Incidents] ([ReferenceId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261218040517_Baseline'
)
BEGIN
    CREATE INDEX [IX_IncidentStudents_SchoolClassId] ON [IncidentStudents] ([SchoolClassId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261218040517_Baseline'
)
BEGIN
    CREATE INDEX [IX_IncidentStudents_StudentId] ON [IncidentStudents] ([StudentId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261218040517_Baseline'
)
BEGIN
    CREATE UNIQUE INDEX [UX_IncidentStudent_Student] ON [IncidentStudents] ([IncidentId], [StudentId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261218040517_Baseline'
)
BEGIN
    CREATE INDEX [IX_IncidentTimelineEntries_IncidentId_SortOrder] ON [IncidentTimelineEntries] ([IncidentId], [SortOrder]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261218040517_Baseline'
)
BEGIN
    CREATE INDEX [IX_IncidentTimelineStudents_IncidentStudentId] ON [IncidentTimelineStudents] ([IncidentStudentId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261218040517_Baseline'
)
BEGIN
    EXEC(N'CREATE UNIQUE INDEX [IX_InjuryReports_ClinicVisitId] ON [InjuryReports] ([ClinicVisitId]) WHERE [ClinicVisitId] IS NOT NULL');
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261218040517_Baseline'
)
BEGIN
    CREATE INDEX [IX_InjuryReports_FloorAreaId] ON [InjuryReports] ([FloorAreaId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261218040517_Baseline'
)
BEGIN
    CREATE INDEX [IX_InjuryReports_IncidentId] ON [InjuryReports] ([IncidentId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261218040517_Baseline'
)
BEGIN
    CREATE UNIQUE INDEX [IX_InjuryReports_Number] ON [InjuryReports] ([Number]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261218040517_Baseline'
)
BEGIN
    CREATE INDEX [IX_InjuryReports_OccurredAt] ON [InjuryReports] ([OccurredAt]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261218040517_Baseline'
)
BEGIN
    CREATE UNIQUE INDEX [IX_InjuryReports_RecordKey] ON [InjuryReports] ([RecordKey]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261218040517_Baseline'
)
BEGIN
    CREATE INDEX [IX_InjuryReports_StudentId] ON [InjuryReports] ([StudentId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261218040517_Baseline'
)
BEGIN
    CREATE INDEX [IX_InjuryReports_SupervisingStaffId] ON [InjuryReports] ([SupervisingStaffId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261218040517_Baseline'
)
BEGIN
    CREATE INDEX [IX_InjuryWitnesses_InjuryReportId] ON [InjuryWitnesses] ([InjuryReportId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261218040517_Baseline'
)
BEGIN
    CREATE INDEX [IX_InjuryWitnesses_StaffMemberId] ON [InjuryWitnesses] ([StaffMemberId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261218040517_Baseline'
)
BEGIN
    CREATE UNIQUE INDEX [IX_IssuedCertificates_SerialNumber] ON [IssuedCertificates] ([SerialNumber]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261218040517_Baseline'
)
BEGIN
    CREATE INDEX [IX_IssuedCertificates_StudentId] ON [IssuedCertificates] ([StudentId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261218040517_Baseline'
)
BEGIN
    CREATE UNIQUE INDEX [UX_ManagementCustomPositions_Title] ON [ManagementCustomPositions] ([NormalizedTitle]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261218040517_Baseline'
)
BEGIN
    CREATE INDEX [IX_ManagementPositionAssignments_Position_AssignedAt] ON [ManagementPositionAssignments] ([Position], [AssignedAt]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261218040517_Baseline'
)
BEGIN
    EXEC(N'CREATE UNIQUE INDEX [UX_PositionAssignments_CurrentPerMember] ON [ManagementPositionAssignments] ([ManagementMemberId]) WHERE [IsCurrent] = 1');
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261218040517_Baseline'
)
BEGIN
    EXEC(N'CREATE UNIQUE INDEX [UX_PositionAssignments_CurrentPerPosition] ON [ManagementPositionAssignments] ([Position]) WHERE [IsCurrent] = 1');
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261218040517_Baseline'
)
BEGIN
    CREATE INDEX [IX_ManagementTaskHistory_StaffMemberId_ChangedAt] ON [ManagementTaskHistory] ([StaffMemberId], [ChangedAt]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261218040517_Baseline'
)
BEGIN
    CREATE INDEX [IX_ManagementTaskHistory_TaskId] ON [ManagementTaskHistory] ([TaskId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261218040517_Baseline'
)
BEGIN
    CREATE INDEX [IX_ManagementTasks_AssignedToId_Status] ON [ManagementTasks] ([AssignedToId], [Status]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261218040517_Baseline'
)
BEGIN
    CREATE INDEX [IX_ManagementTasks_CreatedById] ON [ManagementTasks] ([CreatedById]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261218040517_Baseline'
)
BEGIN
    CREATE INDEX [IX_ManagementTasks_ReviewerId] ON [ManagementTasks] ([ReviewerId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261218040517_Baseline'
)
BEGIN
    CREATE INDEX [IX_ManagementTasks_Status_DueDate] ON [ManagementTasks] ([Status], [DueDate]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261218040517_Baseline'
)
BEGIN
    EXEC(N'CREATE INDEX [IX_MedicationAdministrations_ClinicOrderId_GivenAt] ON [MedicationAdministrations] ([ClinicOrderId], [GivenAt]) WHERE [ClinicOrderId] IS NOT NULL');
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261218040517_Baseline'
)
BEGIN
    CREATE INDEX [IX_MedicationAdministrations_ClinicVisitId] ON [MedicationAdministrations] ([ClinicVisitId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261218040517_Baseline'
)
BEGIN
    EXEC(N'CREATE UNIQUE INDEX [IX_MedicationAdministrations_CorrectsId] ON [MedicationAdministrations] ([CorrectsId]) WHERE [CorrectsId] IS NOT NULL');
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261218040517_Baseline'
)
BEGIN
    CREATE INDEX [IX_MedicationAdministrations_GivenAt] ON [MedicationAdministrations] ([GivenAt]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261218040517_Baseline'
)
BEGIN
    EXEC(N'CREATE UNIQUE INDEX [IX_MedicationAdministrations_OnePerScheduledDose] ON [MedicationAdministrations] ([AuthorizationId], [ScheduledFor]) WHERE [AuthorizationId] IS NOT NULL AND [ScheduledFor] IS NOT NULL AND [CorrectsId] IS NULL');
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261218040517_Baseline'
)
BEGIN
    CREATE UNIQUE INDEX [IX_MedicationAdministrations_RecordKey] ON [MedicationAdministrations] ([RecordKey]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261218040517_Baseline'
)
BEGIN
    CREATE INDEX [IX_MedicationAdministrations_StandingOrderId] ON [MedicationAdministrations] ([StandingOrderId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261218040517_Baseline'
)
BEGIN
    CREATE INDEX [IX_MedicationAdministrations_StudentId_GivenAt] ON [MedicationAdministrations] ([StudentId], [GivenAt]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261218040517_Baseline'
)
BEGIN
    CREATE UNIQUE INDEX [IX_MedicationAdministrations_SubmissionKey] ON [MedicationAdministrations] ([SubmissionKey]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261218040517_Baseline'
)
BEGIN
    CREATE INDEX [IX_MedicationAdministrations_WitnessStaffId] ON [MedicationAdministrations] ([WitnessStaffId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261218040517_Baseline'
)
BEGIN
    CREATE INDEX [IX_MedicationAuthorizations_ConsentFileId] ON [MedicationAuthorizations] ([ConsentFileId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261218040517_Baseline'
)
BEGIN
    CREATE INDEX [IX_MedicationAuthorizations_ConsentGuardianId] ON [MedicationAuthorizations] ([ConsentGuardianId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261218040517_Baseline'
)
BEGIN
    CREATE INDEX [IX_MedicationAuthorizations_MedicineId] ON [MedicationAuthorizations] ([MedicineId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261218040517_Baseline'
)
BEGIN
    CREATE INDEX [IX_MedicationAuthorizations_PrescriptionFileId] ON [MedicationAuthorizations] ([PrescriptionFileId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261218040517_Baseline'
)
BEGIN
    CREATE UNIQUE INDEX [IX_MedicationAuthorizations_RecordKey] ON [MedicationAuthorizations] ([RecordKey]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261218040517_Baseline'
)
BEGIN
    CREATE INDEX [IX_MedicationAuthorizations_StudentId_Status] ON [MedicationAuthorizations] ([StudentId], [Status]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261218040517_Baseline'
)
BEGIN
    EXEC(N'CREATE UNIQUE INDEX [IX_MedicationErrorReports_AdministrationId] ON [MedicationErrorReports] ([AdministrationId]) WHERE [AdministrationId] IS NOT NULL');
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261218040517_Baseline'
)
BEGIN
    CREATE INDEX [IX_MedicationErrorReports_AuthorizationId] ON [MedicationErrorReports] ([AuthorizationId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261218040517_Baseline'
)
BEGIN
    CREATE INDEX [IX_MedicationErrorReports_ClinicVisitId] ON [MedicationErrorReports] ([ClinicVisitId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261218040517_Baseline'
)
BEGIN
    CREATE UNIQUE INDEX [IX_MedicationErrorReports_Number] ON [MedicationErrorReports] ([Number]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261218040517_Baseline'
)
BEGIN
    CREATE INDEX [IX_MedicationErrorReports_OccurredAt] ON [MedicationErrorReports] ([OccurredAt]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261218040517_Baseline'
)
BEGIN
    CREATE UNIQUE INDEX [IX_MedicationErrorReports_RecordKey] ON [MedicationErrorReports] ([RecordKey]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261218040517_Baseline'
)
BEGIN
    CREATE INDEX [IX_MedicationErrorReports_StandingOrderId] ON [MedicationErrorReports] ([StandingOrderId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261218040517_Baseline'
)
BEGIN
    CREATE INDEX [IX_MedicationErrorReports_StudentId] ON [MedicationErrorReports] ([StudentId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261218040517_Baseline'
)
BEGIN
    CREATE INDEX [IX_ModuleAccessGrants_Module_RevokedAt] ON [ModuleAccessGrants] ([Module], [RevokedAt]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261218040517_Baseline'
)
BEGIN
    CREATE INDEX [IX_ModuleAccessGrants_StaffMemberId] ON [ModuleAccessGrants] ([StaffMemberId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261218040517_Baseline'
)
BEGIN
    CREATE INDEX [IX_ModuleAccessGrants_StaffPositionId] ON [ModuleAccessGrants] ([StaffPositionId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261218040517_Baseline'
)
BEGIN
    CREATE INDEX [IX_ModuleActivities_Module_At] ON [ModuleActivities] ([Module], [At]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261218040517_Baseline'
)
BEGIN
    CREATE INDEX [IX_ModuleActivities_Module_RecordType_RecordId_At] ON [ModuleActivities] ([Module], [RecordType], [RecordId], [At]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261218040517_Baseline'
)
BEGIN
    CREATE INDEX [IX_MorningRevisionRecords_DutyAssignmentId] ON [MorningRevisionRecords] ([DutyAssignmentId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261218040517_Baseline'
)
BEGIN
    CREATE INDEX [IX_MorningRevisionRecords_SchoolClassId] ON [MorningRevisionRecords] ([SchoolClassId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261218040517_Baseline'
)
BEGIN
    CREATE INDEX [IX_MorningRevisionRecords_TeacherId_DutyAssignmentId] ON [MorningRevisionRecords] ([TeacherId], [DutyAssignmentId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261218040517_Baseline'
)
BEGIN
    CREATE INDEX [IX_NotificationDeliveryAttempts_NotificationId_At] ON [NotificationDeliveryAttempts] ([NotificationId], [At]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261218040517_Baseline'
)
BEGIN
    CREATE UNIQUE INDEX [IX_NurseAssessments_RecordKey] ON [NurseAssessments] ([RecordKey]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261218040517_Baseline'
)
BEGIN
    CREATE INDEX [IX_NurseAssessments_StudentId_AssessedAt] ON [NurseAssessments] ([StudentId], [AssessedAt]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261218040517_Baseline'
)
BEGIN
    CREATE INDEX [IX_NurseAssessments_VisitId_AssessedAt] ON [NurseAssessments] ([VisitId], [AssessedAt]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261218040517_Baseline'
)
BEGIN
    CREATE INDEX [IX_NurseAssessments_VitalSignId] ON [NurseAssessments] ([VitalSignId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261218040517_Baseline'
)
BEGIN
    CREATE UNIQUE INDEX [IX_OrgTiers_NormalizedName] ON [OrgTiers] ([NormalizedName]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261218040517_Baseline'
)
BEGIN
    CREATE INDEX [IX_OrgTiers_SortOrder] ON [OrgTiers] ([SortOrder]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261218040517_Baseline'
)
BEGIN
    EXEC(N'CREATE UNIQUE INDEX [IX_OrgTiers_SourceKey] ON [OrgTiers] ([SourceKey]) WHERE [SourceKey] IS NOT NULL');
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261218040517_Baseline'
)
BEGIN
    CREATE INDEX [IX_OrgUnitDepartments_DepartmentId] ON [OrgUnitDepartments] ([DepartmentId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261218040517_Baseline'
)
BEGIN
    CREATE INDEX [IX_OrgUnitDepartments_DepartmentSubcategoryId] ON [OrgUnitDepartments] ([DepartmentSubcategoryId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261218040517_Baseline'
)
BEGIN
    CREATE UNIQUE INDEX [IX_OrgUnits_OrgTierId_NormalizedName] ON [OrgUnits] ([OrgTierId], [NormalizedName]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261218040517_Baseline'
)
BEGIN
    CREATE INDEX [IX_OrgUnits_ParentUnitId] ON [OrgUnits] ([ParentUnitId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261218040517_Baseline'
)
BEGIN
    EXEC(N'CREATE UNIQUE INDEX [IX_OrgUnits_SourceKey] ON [OrgUnits] ([SourceKey]) WHERE [SourceKey] IS NOT NULL');
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261218040517_Baseline'
)
BEGIN
    CREATE INDEX [IX_PeEquipmentItems_TimetableAssignmentId_SortOrder] ON [PeEquipmentItems] ([TimetableAssignmentId], [SortOrder]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261218040517_Baseline'
)
BEGIN
    CREATE INDEX [IX_PeSessionDetails_CoTeacherId] ON [PeSessionDetails] ([CoTeacherId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261218040517_Baseline'
)
BEGIN
    CREATE INDEX [IX_PtcBookingSubjects_AssignedTeacherStaffMemberId] ON [PtcBookingSubjects] ([AssignedTeacherStaffMemberId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261218040517_Baseline'
)
BEGIN
    CREATE INDEX [IX_PtcBookingSubjects_DepartmentId] ON [PtcBookingSubjects] ([DepartmentId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261218040517_Baseline'
)
BEGIN
    CREATE INDEX [IX_PtcBookingSubjects_SourcePtcClassTeacherId] ON [PtcBookingSubjects] ([SourcePtcClassTeacherId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261218040517_Baseline'
)
BEGIN
    CREATE INDEX [IX_PtcBookingSubjects_SourceTimetableAssignmentId] ON [PtcBookingSubjects] ([SourceTimetableAssignmentId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261218040517_Baseline'
)
BEGIN
    EXEC(N'CREATE UNIQUE INDEX [UX_PtcBookingSubjects_BookingSubject] ON [PtcBookingSubjects] ([PtcParentBookingId], [DepartmentId], [SubjectName]) WHERE [Status] = 1');
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261218040517_Baseline'
)
BEGIN
    CREATE INDEX [IX_PtcClassSchedules_EventDate] ON [PtcClassSchedules] ([EventDate]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261218040517_Baseline'
)
BEGIN
    CREATE INDEX [IX_PtcClassSchedules_SchoolClassId_EventDate] ON [PtcClassSchedules] ([SchoolClassId], [EventDate]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261218040517_Baseline'
)
BEGIN
    EXEC(N'CREATE UNIQUE INDEX [UX_PtcClassSchedules_EventClass] ON [PtcClassSchedules] ([PtcEventId], [SchoolClassId]) WHERE [Status] <> 3');
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261218040517_Baseline'
)
BEGIN
    CREATE INDEX [IX_PtcClassTeachers_DepartmentId] ON [PtcClassTeachers] ([DepartmentId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261218040517_Baseline'
)
BEGIN
    CREATE INDEX [IX_PtcClassTeachers_StaffMemberId] ON [PtcClassTeachers] ([StaffMemberId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261218040517_Baseline'
)
BEGIN
    EXEC(N'CREATE UNIQUE INDEX [UX_PtcClassTeachers_ScheduleSubject] ON [PtcClassTeachers] ([PtcClassScheduleId], [DepartmentId], [SubjectName]) WHERE [Status] = 1');
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261218040517_Baseline'
)
BEGIN
    CREATE INDEX [IX_PtcEvents_AcademicYearId_Status] ON [PtcEvents] ([AcademicYearId], [Status]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261218040517_Baseline'
)
BEGIN
    EXEC(N'CREATE UNIQUE INDEX [UX_PtcEvents_PublicToken] ON [PtcEvents] ([PublicToken]) WHERE [PublicToken] IS NOT NULL');
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261218040517_Baseline'
)
BEGIN
    CREATE INDEX [IX_PtcFeedback_AssignedStaffMemberId] ON [PtcFeedback] ([AssignedStaffMemberId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261218040517_Baseline'
)
BEGIN
    CREATE INDEX [IX_PtcFeedback_ConcernStatus] ON [PtcFeedback] ([ConcernStatus]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261218040517_Baseline'
)
BEGIN
    CREATE INDEX [IX_PtcFeedback_PtcClassScheduleId] ON [PtcFeedback] ([PtcClassScheduleId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261218040517_Baseline'
)
BEGIN
    CREATE INDEX [IX_PtcFeedback_PtcEventId_SubmittedAt] ON [PtcFeedback] ([PtcEventId], [SubmittedAt]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261218040517_Baseline'
)
BEGIN
    CREATE UNIQUE INDEX [IX_PtcFeedback_Reference] ON [PtcFeedback] ([Reference]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261218040517_Baseline'
)
BEGIN
    CREATE UNIQUE INDEX [UX_PtcFeedback_Booking] ON [PtcFeedback] ([PtcParentBookingId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261218040517_Baseline'
)
BEGIN
    CREATE INDEX [IX_PtcFeedbackHistory_PtcFeedbackId_At] ON [PtcFeedbackHistory] ([PtcFeedbackId], [At]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261218040517_Baseline'
)
BEGIN
    CREATE INDEX [IX_PtcInterviewEvents_At] ON [PtcInterviewEvents] ([At]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261218040517_Baseline'
)
BEGIN
    CREATE INDEX [IX_PtcInterviewEvents_PtcParentBookingId_TeacherStaffMemberId_At] ON [PtcInterviewEvents] ([PtcParentBookingId], [TeacherStaffMemberId], [At]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261218040517_Baseline'
)
BEGIN
    CREATE INDEX [IX_PtcInterviewEvents_TeacherStaffMemberId] ON [PtcInterviewEvents] ([TeacherStaffMemberId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261218040517_Baseline'
)
BEGIN
    CREATE UNIQUE INDEX [IX_PtcParentBookings_BookingReference] ON [PtcParentBookings] ([BookingReference]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261218040517_Baseline'
)
BEGIN
    CREATE INDEX [IX_PtcParentBookings_ParentContact] ON [PtcParentBookings] ([ParentContact]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261218040517_Baseline'
)
BEGIN
    CREATE INDEX [IX_PtcParentBookings_StudentId] ON [PtcParentBookings] ([StudentId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261218040517_Baseline'
)
BEGIN
    EXEC(N'CREATE UNIQUE INDEX [UX_PtcParentBookings_RoundSlot] ON [PtcParentBookings] ([PtcRoundId], [SlotNumber]) WHERE [Status] <> 2');
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261218040517_Baseline'
)
BEGIN
    EXEC(N'CREATE UNIQUE INDEX [UX_PtcParentBookings_RoundStudent] ON [PtcParentBookings] ([PtcRoundId], [StudentId]) WHERE [Status] <> 2');
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261218040517_Baseline'
)
BEGIN
    EXEC(N'CREATE UNIQUE INDEX [UX_PtcParentBookings_ScheduleStudent] ON [PtcParentBookings] ([PtcClassScheduleId], [StudentId]) WHERE [Status] <> 2');
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261218040517_Baseline'
)
BEGIN
    CREATE UNIQUE INDEX [UX_PtcRounds_ScheduleNumber] ON [PtcRounds] ([PtcClassScheduleId], [RoundNumber]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261218040517_Baseline'
)
BEGIN
    CREATE INDEX [IX_PtcScheduleChanges_PtcClassScheduleId] ON [PtcScheduleChanges] ([PtcClassScheduleId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261218040517_Baseline'
)
BEGIN
    CREATE INDEX [IX_PtcScheduleChanges_PtcEventId_ChangedAt] ON [PtcScheduleChanges] ([PtcEventId], [ChangedAt]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261218040517_Baseline'
)
BEGIN
    CREATE INDEX [IX_PtcScheduleChanges_PtcParentBookingId] ON [PtcScheduleChanges] ([PtcParentBookingId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261218040517_Baseline'
)
BEGIN
    CREATE INDEX [IX_PtcScheduleChanges_PtcRoundId] ON [PtcScheduleChanges] ([PtcRoundId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261218040517_Baseline'
)
BEGIN
    CREATE INDEX [IX_PtcSubstituteAssignments_OriginalTeacherStaffMemberId] ON [PtcSubstituteAssignments] ([OriginalTeacherStaffMemberId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261218040517_Baseline'
)
BEGIN
    CREATE INDEX [IX_PtcSubstituteAssignments_PtcClassScheduleId_Status] ON [PtcSubstituteAssignments] ([PtcClassScheduleId], [Status]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261218040517_Baseline'
)
BEGIN
    CREATE INDEX [IX_PtcSubstituteAssignments_SubstituteTeacherStaffMemberId] ON [PtcSubstituteAssignments] ([SubstituteTeacherStaffMemberId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261218040517_Baseline'
)
BEGIN
    CREATE INDEX [IX_PtcSubstituteAssignments_TimetableAssignmentId] ON [PtcSubstituteAssignments] ([TimetableAssignmentId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261218040517_Baseline'
)
BEGIN
    EXEC(N'CREATE UNIQUE INDEX [UX_PtcSubstitutes_ScheduleLesson] ON [PtcSubstituteAssignments] ([PtcClassScheduleId], [TimetableAssignmentId]) WHERE [Status] = 1 AND [TimetableAssignmentId] IS NOT NULL');
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261218040517_Baseline'
)
BEGIN
    CREATE INDEX [IX_PtcSubstituteChanges_NewSubstituteStaffMemberId] ON [PtcSubstituteChanges] ([NewSubstituteStaffMemberId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261218040517_Baseline'
)
BEGIN
    CREATE INDEX [IX_PtcSubstituteChanges_OldSubstituteStaffMemberId] ON [PtcSubstituteChanges] ([OldSubstituteStaffMemberId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261218040517_Baseline'
)
BEGIN
    CREATE INDEX [IX_PtcSubstituteChanges_OriginalTeacherStaffMemberId] ON [PtcSubstituteChanges] ([OriginalTeacherStaffMemberId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261218040517_Baseline'
)
BEGIN
    CREATE INDEX [IX_PtcSubstituteChanges_PtcClassScheduleId] ON [PtcSubstituteChanges] ([PtcClassScheduleId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261218040517_Baseline'
)
BEGIN
    CREATE INDEX [IX_PtcSubstituteChanges_PtcEventId_ChangedAt] ON [PtcSubstituteChanges] ([PtcEventId], [ChangedAt]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261218040517_Baseline'
)
BEGIN
    CREATE INDEX [IX_PtcSubstituteChanges_PtcSubstituteAssignmentId] ON [PtcSubstituteChanges] ([PtcSubstituteAssignmentId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261218040517_Baseline'
)
BEGIN
    CREATE UNIQUE INDEX [IX_PtcTeacherFeedback_PtcFeedbackId_TeacherStaffMemberId] ON [PtcTeacherFeedback] ([PtcFeedbackId], [TeacherStaffMemberId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261218040517_Baseline'
)
BEGIN
    CREATE INDEX [IX_PtcTeacherFeedback_TeacherStaffMemberId] ON [PtcTeacherFeedback] ([TeacherStaffMemberId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261218040517_Baseline'
)
BEGIN
    CREATE INDEX [IX_PtcTeacherInterviews_PtcParentBookingId] ON [PtcTeacherInterviews] ([PtcParentBookingId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261218040517_Baseline'
)
BEGIN
    CREATE INDEX [IX_PtcTeacherInterviews_TeacherStaffMemberId_Date_ScheduledStart] ON [PtcTeacherInterviews] ([TeacherStaffMemberId], [Date], [ScheduledStart]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261218040517_Baseline'
)
BEGIN
    EXEC(N'CREATE UNIQUE INDEX [UX_PtcTeacherInterviews_Subject] ON [PtcTeacherInterviews] ([PtcBookingSubjectId]) WHERE [Status] <> 4');
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261218040517_Baseline'
)
BEGIN
    CREATE INDEX [IX_SchoolCalendarEvents_AcademicYearId_ListMonth_SortOrder] ON [SchoolCalendarEvents] ([AcademicYearId], [ListMonth], [SortOrder]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261218040517_Baseline'
)
BEGIN
    CREATE UNIQUE INDEX [IX_SchoolCalendarMarks_AcademicYearId_Date] ON [SchoolCalendarMarks] ([AcademicYearId], [Date]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261218040517_Baseline'
)
BEGIN
    CREATE UNIQUE INDEX [IX_SchoolFloors_NormalizedName] ON [SchoolFloors] ([NormalizedName]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261218040517_Baseline'
)
BEGIN
    CREATE UNIQUE INDEX [IX_SchoolGrades_Code] ON [SchoolGrades] ([Code]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261218040517_Baseline'
)
BEGIN
    CREATE INDEX [IX_SchoolHolidays_StartDate_EndDate] ON [SchoolHolidays] ([StartDate], [EndDate]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261218040517_Baseline'
)
BEGIN
    CREATE INDEX [IX_SchoolPolicies_CategoryId] ON [SchoolPolicies] ([CategoryId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261218040517_Baseline'
)
BEGIN
    CREATE UNIQUE INDEX [IX_SchoolPolicies_Reference] ON [SchoolPolicies] ([Reference]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261218040517_Baseline'
)
BEGIN
    CREATE INDEX [IX_SchoolPolicies_ResponsibleStaffId] ON [SchoolPolicies] ([ResponsibleStaffId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261218040517_Baseline'
)
BEGIN
    CREATE INDEX [IX_SchoolPolicies_Status_CategoryId] ON [SchoolPolicies] ([Status], [CategoryId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261218040517_Baseline'
)
BEGIN
    CREATE INDEX [IX_SchoolPolicies_UpdatedAt] ON [SchoolPolicies] ([UpdatedAt]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261218040517_Baseline'
)
BEGIN
    CREATE INDEX [IX_SchoolPolicyAttachments_PolicyId_RemovedAt] ON [SchoolPolicyAttachments] ([PolicyId], [RemovedAt]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261218040517_Baseline'
)
BEGIN
    CREATE UNIQUE INDEX [IX_SchoolPolicyAttachments_StoredName] ON [SchoolPolicyAttachments] ([StoredName]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261218040517_Baseline'
)
BEGIN
    CREATE UNIQUE INDEX [IX_SchoolPolicyCategories_Name] ON [SchoolPolicyCategories] ([Name]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261218040517_Baseline'
)
BEGIN
    EXEC(N'CREATE INDEX [IX_SensitiveAccessLogs_BreakGlass] ON [SensitiveAccessLogs] ([BreakGlassSessionId]) WHERE [BreakGlassSessionId] IS NOT NULL');
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261218040517_Baseline'
)
BEGIN
    CREATE INDEX [IX_SensitiveAccessLogs_Module_At] ON [SensitiveAccessLogs] ([Module], [At]) INCLUDE ([Action], [Actor]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261218040517_Baseline'
)
BEGIN
    CREATE INDEX [IX_SensitiveAccessLogs_Module_RecordType_RecordId_At] ON [SensitiveAccessLogs] ([Module], [RecordType], [RecordId], [At]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261218040517_Baseline'
)
BEGIN
    CREATE INDEX [IX_SensitiveAccessLogs_Module_Subject_At] ON [SensitiveAccessLogs] ([Module], [SubjectStudentId], [At]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261218040517_Baseline'
)
BEGIN
    CREATE INDEX [IX_SessionAttendanceCorrections_SessionAttendanceRecordId_CorrectedAt] ON [SessionAttendanceCorrections] ([SessionAttendanceRecordId], [CorrectedAt]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261218040517_Baseline'
)
BEGIN
    CREATE INDEX [IX_SessionAttendanceRecords_SchoolClassId] ON [SessionAttendanceRecords] ([SchoolClassId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261218040517_Baseline'
)
BEGIN
    CREATE INDEX [IX_SessionAttendanceRecords_SessionDate_SchoolClassId] ON [SessionAttendanceRecords] ([SessionDate], [SchoolClassId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261218040517_Baseline'
)
BEGIN
    CREATE INDEX [IX_SessionAttendanceRecords_TimetableAssignmentId_SessionDate] ON [SessionAttendanceRecords] ([TimetableAssignmentId], [SessionDate]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261218040517_Baseline'
)
BEGIN
    CREATE UNIQUE INDEX [UX_SessionAttendance_StudentLessonDay] ON [SessionAttendanceRecords] ([StudentId], [TimetableAssignmentId], [SessionDate]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261218040517_Baseline'
)
BEGIN
    CREATE INDEX [IX_SessionCancellations_SessionDate] ON [SessionCancellations] ([SessionDate]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261218040517_Baseline'
)
BEGIN
    CREATE UNIQUE INDEX [UX_SessionCancellation_LessonDay] ON [SessionCancellations] ([TimetableAssignmentId], [SessionDate]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261218040517_Baseline'
)
BEGIN
    CREATE INDEX [IX_SickLeaveCertificates_ClinicVisitId] ON [SickLeaveCertificates] ([ClinicVisitId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261218040517_Baseline'
)
BEGIN
    CREATE INDEX [IX_SickLeaveCertificates_FileId] ON [SickLeaveCertificates] ([FileId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261218040517_Baseline'
)
BEGIN
    CREATE UNIQUE INDEX [IX_SickLeaveCertificates_Number] ON [SickLeaveCertificates] ([Number]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261218040517_Baseline'
)
BEGIN
    EXEC(N'CREATE UNIQUE INDEX [IX_SickLeaveCertificates_OneLivePerNumber] ON [SickLeaveCertificates] ([StudentId], [CertificateNumber]) WHERE [CertificateNumber] IS NOT NULL AND [Status] IN (1, 2)');
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261218040517_Baseline'
)
BEGIN
    CREATE UNIQUE INDEX [IX_SickLeaveCertificates_RecordKey] ON [SickLeaveCertificates] ([RecordKey]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261218040517_Baseline'
)
BEGIN
    CREATE INDEX [IX_SickLeaveCertificates_StudentId_FromDate] ON [SickLeaveCertificates] ([StudentId], [FromDate]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261218040517_Baseline'
)
BEGIN
    CREATE INDEX [IX_StaffAttendanceCorrections_StaffAttendanceRecordId_CorrectedAt] ON [StaffAttendanceCorrections] ([StaffAttendanceRecordId], [CorrectedAt]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261218040517_Baseline'
)
BEGIN
    CREATE INDEX [IX_StaffAttendanceRecords_Date] ON [StaffAttendanceRecords] ([Date]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261218040517_Baseline'
)
BEGIN
    CREATE UNIQUE INDEX [UX_StaffAttendance_StaffDay] ON [StaffAttendanceRecords] ([StaffMemberId], [Date]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261218040517_Baseline'
)
BEGIN
    CREATE INDEX [IX_StaffChangeLogs_StaffMemberId_ChangedAt] ON [StaffChangeLogs] ([StaffMemberId], [ChangedAt]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261218040517_Baseline'
)
BEGIN
    CREATE INDEX [IX_StaffChangeLogs_StaffMemberId_Field] ON [StaffChangeLogs] ([StaffMemberId], [Field]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261218040517_Baseline'
)
BEGIN
    EXEC(N'CREATE UNIQUE INDEX [IX_StaffDataQualityFlags_SourceKey] ON [StaffDataQualityFlags] ([SourceKey]) WHERE [SourceKey] IS NOT NULL');
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261218040517_Baseline'
)
BEGIN
    CREATE INDEX [IX_StaffDataQualityFlags_StaffMemberId_IsResolved] ON [StaffDataQualityFlags] ([StaffMemberId], [IsResolved]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261218040517_Baseline'
)
BEGIN
    CREATE INDEX [IX_StaffDocumentEvents_At] ON [StaffDocumentEvents] ([At]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261218040517_Baseline'
)
BEGIN
    CREATE INDEX [IX_StaffDocumentEvents_StaffDocumentId_At] ON [StaffDocumentEvents] ([StaffDocumentId], [At]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261218040517_Baseline'
)
BEGIN
    EXEC(N'CREATE INDEX [IX_StaffDocuments_ExpiryDate] ON [StaffDocuments] ([ExpiryDate]) WHERE [ExpiryDate] IS NOT NULL AND [ReplacedById] IS NULL AND [RemovedAt] IS NULL');
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261218040517_Baseline'
)
BEGIN
    CREATE INDEX [IX_StaffDocuments_ReplacedById] ON [StaffDocuments] ([ReplacedById]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261218040517_Baseline'
)
BEGIN
    CREATE INDEX [IX_StaffDocuments_StaffDocumentTypeId] ON [StaffDocuments] ([StaffDocumentTypeId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261218040517_Baseline'
)
BEGIN
    CREATE INDEX [IX_StaffDocuments_StaffMemberId_StaffDocumentTypeId] ON [StaffDocuments] ([StaffMemberId], [StaffDocumentTypeId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261218040517_Baseline'
)
BEGIN
    CREATE UNIQUE INDEX [IX_StaffDocuments_StoredName] ON [StaffDocuments] ([StoredName]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261218040517_Baseline'
)
BEGIN
    CREATE UNIQUE INDEX [IX_StaffDocumentTypes_Name] ON [StaffDocumentTypes] ([Name]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261218040517_Baseline'
)
BEGIN
    CREATE INDEX [IX_StaffDutyFeedback_DutyStaffAssignmentId_CreatedAt] ON [StaffDutyFeedback] ([DutyStaffAssignmentId], [CreatedAt]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261218040517_Baseline'
)
BEGIN
    CREATE INDEX [IX_StaffDutyFeedback_EvaluatorStaffId] ON [StaffDutyFeedback] ([EvaluatorStaffId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261218040517_Baseline'
)
BEGIN
    CREATE INDEX [IX_StaffMembers_CreatedAt] ON [StaffMembers] ([CreatedAt]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261218040517_Baseline'
)
BEGIN
    CREATE INDEX [IX_StaffMembers_DepartmentId] ON [StaffMembers] ([DepartmentId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261218040517_Baseline'
)
BEGIN
    CREATE INDEX [IX_StaffMembers_JobTitle] ON [StaffMembers] ([JobTitle]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261218040517_Baseline'
)
BEGIN
    CREATE UNIQUE INDEX [IX_StaffMembers_StaffType_NormalizedName_NormalizedContact] ON [StaffMembers] ([StaffType], [NormalizedName], [NormalizedContact]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261218040517_Baseline'
)
BEGIN
    EXEC(N'CREATE UNIQUE INDEX [UX_StaffMembers_CustomPosition] ON [StaffMembers] ([CustomPositionId]) WHERE [CustomPositionId] IS NOT NULL');
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261218040517_Baseline'
)
BEGIN
    EXEC(N'CREATE UNIQUE INDEX [UX_StaffMembers_ManagementPosition] ON [StaffMembers] ([Position]) WHERE [Position] IS NOT NULL');
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261218040517_Baseline'
)
BEGIN
    CREATE INDEX [IX_StaffNotes_ReplacedById] ON [StaffNotes] ([ReplacedById]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261218040517_Baseline'
)
BEGIN
    CREATE INDEX [IX_StaffNotes_StaffMemberId_CreatedAt] ON [StaffNotes] ([StaffMemberId], [CreatedAt]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261218040517_Baseline'
)
BEGIN
    CREATE INDEX [IX_StaffPositionAssignments_ReportsToStaffMemberId] ON [StaffPositionAssignments] ([ReportsToStaffMemberId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261218040517_Baseline'
)
BEGIN
    EXEC(N'CREATE UNIQUE INDEX [IX_StaffPositionAssignments_SourceKey] ON [StaffPositionAssignments] ([SourceKey]) WHERE [SourceKey] IS NOT NULL');
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261218040517_Baseline'
)
BEGIN
    CREATE INDEX [IX_StaffPositionAssignments_StaffPositionId_IsCurrent] ON [StaffPositionAssignments] ([StaffPositionId], [IsCurrent]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261218040517_Baseline'
)
BEGIN
    EXEC(N'CREATE UNIQUE INDEX [UX_StaffPositionAssignments_CurrentPerPosition] ON [StaffPositionAssignments] ([StaffMemberId], [StaffPositionId]) WHERE [IsCurrent] = 1');
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261218040517_Baseline'
)
BEGIN
    EXEC(N'CREATE UNIQUE INDEX [UX_StaffPositionAssignments_OnePrimary] ON [StaffPositionAssignments] ([StaffMemberId]) WHERE [IsCurrent] = 1 AND [IsPrimary] = 1');
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261218040517_Baseline'
)
BEGIN
    CREATE UNIQUE INDEX [IX_StaffPositions_OrgUnitId_NormalizedTitle_GradeRange] ON [StaffPositions] ([OrgUnitId], [NormalizedTitle], [GradeRange]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261218040517_Baseline'
)
BEGIN
    CREATE INDEX [IX_StaffPositions_RoleType] ON [StaffPositions] ([RoleType]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261218040517_Baseline'
)
BEGIN
    EXEC(N'CREATE UNIQUE INDEX [IX_StaffPositions_SourceKey] ON [StaffPositions] ([SourceKey]) WHERE [SourceKey] IS NOT NULL');
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261218040517_Baseline'
)
BEGIN
    CREATE INDEX [IX_StaffQualifications_SourceValueId] ON [StaffQualifications] ([SourceValueId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261218040517_Baseline'
)
BEGIN
    CREATE INDEX [IX_StaffQualifications_StaffMemberId_SortOrder] ON [StaffQualifications] ([StaffMemberId], [SortOrder]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261218040517_Baseline'
)
BEGIN
    CREATE INDEX [IX_StaffQualifications_SupportingDocumentId] ON [StaffQualifications] ([SupportingDocumentId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261218040517_Baseline'
)
BEGIN
    CREATE INDEX [IX_StaffSourceValues_StaffMemberId_Status] ON [StaffSourceValues] ([StaffMemberId], [Status]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261218040517_Baseline'
)
BEGIN
    CREATE INDEX [IX_StaffSourceValues_Status] ON [StaffSourceValues] ([Status]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261218040517_Baseline'
)
BEGIN
    CREATE UNIQUE INDEX [UX_StaffSourceValues_Cell] ON [StaffSourceValues] ([Workbook], [Worksheet], [RowNumber], [Column]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261218040517_Baseline'
)
BEGIN
    CREATE INDEX [IX_StandingOrders_MedicineId] ON [StandingOrders] ([MedicineId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261218040517_Baseline'
)
BEGIN
    CREATE INDEX [IX_StandingOrders_ValidFrom_ValidUntil] ON [StandingOrders] ([ValidFrom], [ValidUntil]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261218040517_Baseline'
)
BEGIN
    CREATE INDEX [IX_StudentArrivalCorrections_StudentArrivalRecordId] ON [StudentArrivalCorrections] ([StudentArrivalRecordId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261218040517_Baseline'
)
BEGIN
    CREATE INDEX [IX_StudentArrivalRecords_ArrivalDate_SchoolClassId] ON [StudentArrivalRecords] ([ArrivalDate], [SchoolClassId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261218040517_Baseline'
)
BEGIN
    CREATE INDEX [IX_StudentArrivalRecords_ReceivedByStaffId] ON [StudentArrivalRecords] ([ReceivedByStaffId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261218040517_Baseline'
)
BEGIN
    CREATE INDEX [IX_StudentArrivalRecords_SchoolClassId] ON [StudentArrivalRecords] ([SchoolClassId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261218040517_Baseline'
)
BEGIN
    CREATE UNIQUE INDEX [UX_StudentArrival_StudentDay] ON [StudentArrivalRecords] ([StudentId], [ArrivalDate]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261218040517_Baseline'
)
BEGIN
    CREATE INDEX [IX_StudentDocumentFollowUps_FollowUpStatus_DueOn] ON [StudentDocumentFollowUps] ([FollowUpStatus], [DueOn]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261218040517_Baseline'
)
BEGIN
    CREATE INDEX [IX_StudentDocumentFollowUps_ResponsibleStaffId] ON [StudentDocumentFollowUps] ([ResponsibleStaffId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261218040517_Baseline'
)
BEGIN
    CREATE UNIQUE INDEX [IX_StudentDocumentFollowUps_StudentId_TypeId] ON [StudentDocumentFollowUps] ([StudentId], [TypeId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261218040517_Baseline'
)
BEGIN
    CREATE INDEX [IX_StudentDocumentFollowUps_TypeId] ON [StudentDocumentFollowUps] ([TypeId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261218040517_Baseline'
)
BEGIN
    CREATE INDEX [IX_StudentDocuments_ApplicationId_TypeId] ON [StudentDocuments] ([ApplicationId], [TypeId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261218040517_Baseline'
)
BEGIN
    CREATE INDEX [IX_StudentDocuments_StudentId_TypeId] ON [StudentDocuments] ([StudentId], [TypeId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261218040517_Baseline'
)
BEGIN
    CREATE INDEX [IX_StudentDocuments_TypeId] ON [StudentDocuments] ([TypeId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261218040517_Baseline'
)
BEGIN
    CREATE INDEX [IX_StudentGuardians_EducationalGuardianshipEvidenceId] ON [StudentGuardians] ([EducationalGuardianshipEvidenceId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261218040517_Baseline'
)
BEGIN
    CREATE INDEX [IX_StudentGuardians_GuardianId] ON [StudentGuardians] ([GuardianId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261218040517_Baseline'
)
BEGIN
    EXEC(N'CREATE UNIQUE INDEX [IX_StudentGuardians_OnePrimary] ON [StudentGuardians] ([StudentId]) WHERE [IsPrimary] = 1 AND [EndedAt] IS NULL');
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261218040517_Baseline'
)
BEGIN
    EXEC(N'CREATE UNIQUE INDEX [IX_StudentGuardians_StudentId_GuardianId] ON [StudentGuardians] ([StudentId], [GuardianId]) WHERE [EndedAt] IS NULL');
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261218040517_Baseline'
)
BEGIN
    CREATE INDEX [IX_StudentMovements_Date_FromFloorId] ON [StudentMovements] ([Date], [FromFloorId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261218040517_Baseline'
)
BEGIN
    CREATE INDEX [IX_StudentMovements_Date_StudentId] ON [StudentMovements] ([Date], [StudentId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261218040517_Baseline'
)
BEGIN
    CREATE INDEX [IX_StudentMovements_Date_ToFloorId] ON [StudentMovements] ([Date], [ToFloorId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261218040517_Baseline'
)
BEGIN
    CREATE INDEX [IX_StudentMovements_FromAreaId] ON [StudentMovements] ([FromAreaId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261218040517_Baseline'
)
BEGIN
    CREATE INDEX [IX_StudentMovements_FromClassId] ON [StudentMovements] ([FromClassId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261218040517_Baseline'
)
BEGIN
    CREATE INDEX [IX_StudentMovements_FromFloorId] ON [StudentMovements] ([FromFloorId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261218040517_Baseline'
)
BEGIN
    CREATE INDEX [IX_StudentMovements_ToAreaId] ON [StudentMovements] ([ToAreaId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261218040517_Baseline'
)
BEGIN
    CREATE INDEX [IX_StudentMovements_ToFloorId] ON [StudentMovements] ([ToFloorId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261218040517_Baseline'
)
BEGIN
    EXEC(N'CREATE UNIQUE INDEX [UX_StudentMovements_OneOpenPerStudent] ON [StudentMovements] ([StudentId]) WHERE [ReturnAt] IS NULL AND [VoidedAt] IS NULL');
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261218040517_Baseline'
)
BEGIN
    CREATE INDEX [IX_StudentProfileChanges_ReviewedAt] ON [StudentProfileChanges] ([ReviewedAt]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261218040517_Baseline'
)
BEGIN
    CREATE INDEX [IX_StudentProfileChanges_StudentId_ChangedAt] ON [StudentProfileChanges] ([StudentId], [ChangedAt]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261218040517_Baseline'
)
BEGIN
    EXEC(N'CREATE UNIQUE INDEX [IX_StudentRegistrations_NationalId] ON [StudentRegistrations] ([NationalId]) WHERE [NationalId] IS NOT NULL');
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261218040517_Baseline'
)
BEGIN
    CREATE INDEX [IX_Students_CreatedAt] ON [Students] ([CreatedAt]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261218040517_Baseline'
)
BEGIN
    CREATE INDEX [IX_Students_NormalizedName] ON [Students] ([NormalizedName]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261218040517_Baseline'
)
BEGIN
    CREATE UNIQUE INDEX [IX_Students_SchoolClassId_NormalizedName] ON [Students] ([SchoolClassId], [NormalizedName]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261218040517_Baseline'
)
BEGIN
    CREATE INDEX [IX_Students_Status] ON [Students] ([Status]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261218040517_Baseline'
)
BEGIN
    EXEC(N'CREATE UNIQUE INDEX [UX_Students_StudentNumber] ON [Students] ([StudentNumber]) WHERE [StudentNumber] IS NOT NULL');
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261218040517_Baseline'
)
BEGIN
    CREATE INDEX [IX_StudentStatusChanges_StudentId_EffectiveFrom_Id] ON [StudentStatusChanges] ([StudentId], [EffectiveFrom], [Id]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261218040517_Baseline'
)
BEGIN
    CREATE INDEX [IX_StudentTransferHistories_FromClassId] ON [StudentTransferHistories] ([FromClassId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261218040517_Baseline'
)
BEGIN
    CREATE INDEX [IX_StudentTransferHistories_StudentId_TransferredAt] ON [StudentTransferHistories] ([StudentId], [TransferredAt]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261218040517_Baseline'
)
BEGIN
    CREATE INDEX [IX_StudentTransferHistories_ToClassId] ON [StudentTransferHistories] ([ToClassId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261218040517_Baseline'
)
BEGIN
    CREATE UNIQUE INDEX [IX_StudentWithdrawals_Number] ON [StudentWithdrawals] ([Number]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261218040517_Baseline'
)
BEGIN
    EXEC(N'CREATE UNIQUE INDEX [IX_StudentWithdrawals_OneOpen] ON [StudentWithdrawals] ([StudentId]) WHERE [Status] IN (1, 2, 3)');
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261218040517_Baseline'
)
BEGIN
    CREATE INDEX [IX_StudentWithdrawals_RequestedByGuardianId] ON [StudentWithdrawals] ([RequestedByGuardianId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261218040517_Baseline'
)
BEGIN
    CREATE UNIQUE INDEX [IX_TaskAttachments_StagingKey] ON [TaskAttachments] ([StagingKey]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261218040517_Baseline'
)
BEGIN
    CREATE UNIQUE INDEX [IX_TaskAttachments_StoredName] ON [TaskAttachments] ([StoredName]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261218040517_Baseline'
)
BEGIN
    CREATE INDEX [IX_TaskAttachments_TaskId_UploadedAt] ON [TaskAttachments] ([TaskId], [UploadedAt]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261218040517_Baseline'
)
BEGIN
    CREATE INDEX [IX_TeacherWorkloadAssignments_DutyAssignmentId] ON [TeacherWorkloadAssignments] ([DutyAssignmentId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261218040517_Baseline'
)
BEGIN
    CREATE INDEX [IX_TeacherWorkloadAssignments_SchoolClassId] ON [TeacherWorkloadAssignments] ([SchoolClassId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261218040517_Baseline'
)
BEGIN
    CREATE INDEX [IX_TeacherWorkloadAssignments_TeacherId_WeekStart] ON [TeacherWorkloadAssignments] ([TeacherId], [WeekStart]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261218040517_Baseline'
)
BEGIN
    CREATE INDEX [IX_TeacherWorkloadAssignments_TimeSlotId] ON [TeacherWorkloadAssignments] ([TimeSlotId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261218040517_Baseline'
)
BEGIN
    CREATE INDEX [IX_TeacherWorkloadAssignments_WeekStart_Category] ON [TeacherWorkloadAssignments] ([WeekStart], [Category]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261218040517_Baseline'
)
BEGIN
    EXEC(N'CREATE UNIQUE INDEX [UX_Workload_ClassPerWeek] ON [TeacherWorkloadAssignments] ([TeacherId], [WeekStart], [SchoolClassId]) WHERE [Category] = 1 AND [SchoolClassId] IS NOT NULL');
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261218040517_Baseline'
)
BEGIN
    EXEC(N'CREATE UNIQUE INDEX [UX_Workload_DutyOnce] ON [TeacherWorkloadAssignments] ([TeacherId], [DutyAssignmentId]) WHERE [DutyAssignmentId] IS NOT NULL');
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261218040517_Baseline'
)
BEGIN
    EXEC(N'CREATE UNIQUE INDEX [UX_Workload_TeacherSlotPerWeek] ON [TeacherWorkloadAssignments] ([TeacherId], [WeekStart], [Day], [TimeSlotId]) WHERE [TimeSlotId] IS NOT NULL');
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261218040517_Baseline'
)
BEGIN
    CREATE INDEX [IX_TeachingRosterDepartments_DepartmentId] ON [TeachingRosterDepartments] ([DepartmentId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261218040517_Baseline'
)
BEGIN
    CREATE INDEX [IX_TeachingRosterDepartments_DepartmentSubcategoryId] ON [TeachingRosterDepartments] ([DepartmentSubcategoryId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261218040517_Baseline'
)
BEGIN
    CREATE UNIQUE INDEX [IX_TeachingRosterEntries_SourceKey] ON [TeachingRosterEntries] ([SourceKey]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261218040517_Baseline'
)
BEGIN
    CREATE UNIQUE INDEX [IX_TeachingRosterEntries_SourceName_RowNumber] ON [TeachingRosterEntries] ([SourceName], [RowNumber]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261218040517_Baseline'
)
BEGIN
    CREATE INDEX [IX_TeachingRosterEntries_StaffMemberId] ON [TeachingRosterEntries] ([StaffMemberId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261218040517_Baseline'
)
BEGIN
    CREATE UNIQUE INDEX [IX_TeachingRosterReviewItems_SourceKey] ON [TeachingRosterReviewItems] ([SourceKey]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261218040517_Baseline'
)
BEGIN
    CREATE INDEX [IX_TeachingRosterReviewItems_TeachingRosterEntryId_IsResolved] ON [TeachingRosterReviewItems] ([TeachingRosterEntryId], [IsResolved]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261218040517_Baseline'
)
BEGIN
    CREATE INDEX [IX_TimeSlots_ReplacesTimeSlotId] ON [TimeSlots] ([ReplacesTimeSlotId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261218040517_Baseline'
)
BEGIN
    CREATE INDEX [IX_TimeSlots_SchoolClassId_Number] ON [TimeSlots] ([SchoolClassId], [Number]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261218040517_Baseline'
)
BEGIN
    EXEC(N'CREATE UNIQUE INDEX [UX_TimeSlots_ClassReplacement] ON [TimeSlots] ([SchoolClassId], [ReplacesTimeSlotId]) WHERE [ReplacesTimeSlotId] IS NOT NULL');
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261218040517_Baseline'
)
BEGIN
    CREATE INDEX [IX_TimetableAssignments_DepartmentId] ON [TimetableAssignments] ([DepartmentId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261218040517_Baseline'
)
BEGIN
    CREATE INDEX [IX_TimetableAssignments_TeacherId_StartsOn_EndedOn] ON [TimetableAssignments] ([TeacherId], [StartsOn], [EndedOn]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261218040517_Baseline'
)
BEGIN
    CREATE INDEX [IX_TimetableAssignments_TimeSlotId] ON [TimetableAssignments] ([TimeSlotId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261218040517_Baseline'
)
BEGIN
    EXEC(N'CREATE UNIQUE INDEX [UX_Timetable_ClassSlot] ON [TimetableAssignments] ([SchoolClassId], [Day], [TimeSlotId]) WHERE [EndedOn] IS NULL');
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261218040517_Baseline'
)
BEGIN
    EXEC(N'CREATE UNIQUE INDEX [UX_Timetable_TeacherSlot] ON [TimetableAssignments] ([TeacherId], [Day], [TimeSlotId]) WHERE [EndedOn] IS NULL AND [TeacherId] IS NOT NULL');
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261218040517_Baseline'
)
BEGIN
    CREATE INDEX [IX_TimetableImports_AcademicYearId] ON [TimetableImports] ([AcademicYearId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261218040517_Baseline'
)
BEGIN
    CREATE INDEX [IX_TimetableImports_SchoolClassId_ImportedAt] ON [TimetableImports] ([SchoolClassId], [ImportedAt]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261218040517_Baseline'
)
BEGIN
    CREATE INDEX [IX_WithdrawalClearances_DepartmentId] ON [WithdrawalClearances] ([DepartmentId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261218040517_Baseline'
)
BEGIN
    CREATE UNIQUE INDEX [IX_WithdrawalClearances_WithdrawalId_DepartmentId] ON [WithdrawalClearances] ([WithdrawalId], [DepartmentId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261218040517_Baseline'
)
BEGIN
    CREATE INDEX [IX_WorkloadAssignmentHistory_TeacherId_ChangedAt] ON [WorkloadAssignmentHistory] ([TeacherId], [ChangedAt]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261218040517_Baseline'
)
BEGIN
    EXEC(N'
    CREATE   TRIGGER [dbo].[TR_TeacherWorkloadAssignments_MaxWeeklyPeriods]
    ON [dbo].[TeacherWorkloadAssignments]
    AFTER INSERT, UPDATE
    AS
    BEGIN
        SET NOCOUNT ON;
        IF EXISTS (
            SELECT 1
            FROM (SELECT DISTINCT TeacherId, WeekStart FROM inserted) AS k
            CROSS APPLY (
                SELECT ISNULL((SELECT SUM(w.Periods) FROM [dbo].[TeacherWorkloadAssignments] AS w WITH (UPDLOCK, HOLDLOCK)
                               WHERE w.TeacherId = k.TeacherId AND w.WeekStart = k.WeekStart), 0)
                     + (SELECT COUNT(*) FROM [dbo].[TimetableAssignments] AS t WITH (UPDLOCK, HOLDLOCK)
                        WHERE t.TeacherId = k.TeacherId AND t.StartsOn <= k.WeekStart AND (t.EndedOn IS NULL OR t.EndedOn > k.WeekStart)) AS Total
            ) AS s
            WHERE s.Total > 24)
        BEGIN
            THROW 51000, ''A teacher cannot have more than 24 periods in a week.'', 1;
        END
    END
    ');
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261218040517_Baseline'
)
BEGIN
    EXEC(N'
    CREATE TRIGGER [dbo].[TR_TimetableAssignments_MaxWeeklyPeriods]
    ON [dbo].[TimetableAssignments]
    AFTER INSERT, UPDATE
    AS
    BEGIN
        SET NOCOUNT ON;
        IF EXISTS (
            SELECT 1
            FROM (SELECT DISTINCT TeacherId, StartsOn FROM inserted WHERE EndedOn IS NULL) AS k
            CROSS APPLY (
                SELECT k.StartsOn AS WeekStart
                UNION SELECT w.WeekStart FROM [dbo].[TeacherWorkloadAssignments] AS w WHERE w.TeacherId = k.TeacherId AND w.WeekStart > k.StartsOn
                UNION SELECT t.StartsOn FROM [dbo].[TimetableAssignments] AS t WHERE t.TeacherId = k.TeacherId AND t.StartsOn > k.StartsOn
            ) AS wk
            CROSS APPLY (
                SELECT ISNULL((SELECT SUM(w.Periods) FROM [dbo].[TeacherWorkloadAssignments] AS w WITH (UPDLOCK, HOLDLOCK)
                               WHERE w.TeacherId = k.TeacherId AND w.WeekStart = wk.WeekStart), 0)
                     + (SELECT COUNT(*) FROM [dbo].[TimetableAssignments] AS t WITH (UPDLOCK, HOLDLOCK)
                        WHERE t.TeacherId = k.TeacherId AND t.StartsOn <= wk.WeekStart AND (t.EndedOn IS NULL OR t.EndedOn > wk.WeekStart)) AS Total) AS s
            WHERE s.Total > 24)
        BEGIN
            THROW 51000, ''A teacher cannot have more than 24 periods in a week.'', 1;
        END
    END
    ');
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261218040517_Baseline'
)
BEGIN
    ALTER TABLE [AcademicMaterialRecords] ADD DEFAULT ('0001-01-01T00:00:00.0000000') FOR [CreatedAt];
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261218040517_Baseline'
)
BEGIN
    ALTER TABLE [ClinicMedicines] ADD DEFAULT (CONVERT([bit],(0))) FOR [IsAntibiotic];
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261218040517_Baseline'
)
BEGIN
    ALTER TABLE [ClinicVisits] ADD DEFAULT (CONVERT([tinyint],(0))) FOR [Stage];
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261218040517_Baseline'
)
BEGIN
    ALTER TABLE [ClinicVisits] ADD DEFAULT (CONVERT([bit],(0))) FOR [TeacherNotified];
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261218040517_Baseline'
)
BEGIN
    ALTER TABLE [ClinicVisits] ADD DEFAULT (CONVERT([tinyint],(0))) FOR [Urgency];
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261218040517_Baseline'
)
BEGIN
    ALTER TABLE [DutyAssignments] ADD DEFAULT (CONVERT([bit],(0))) FOR [FollowUpRequired];
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261218040517_Baseline'
)
BEGIN
    ALTER TABLE [Incidents] ADD DEFAULT (CONVERT([bit],(0))) FOR [IsDraft];
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261218040517_Baseline'
)
BEGIN
    ALTER TABLE [MedicationAdministrations] ADD DEFAULT (CONVERT([bit],(0))) FOR [ControlledStoreChecked];
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261218040517_Baseline'
)
BEGIN
    ALTER TABLE [PtcEvents] ADD DEFAULT ('0001-01-01') FOR [EndDate];
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261218040517_Baseline'
)
BEGIN
    ALTER TABLE [PtcEvents] ADD DEFAULT ('0001-01-01') FOR [StartDate];
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261218040517_Baseline'
)
BEGIN
    ALTER TABLE [StudentDocumentTypes] ADD DEFAULT (CONVERT([bit],(0))) FOR [IsRecommended];
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261218040517_Baseline'
)
BEGIN
    ALTER TABLE [StudentDocumentTypes] ADD DEFAULT (CONVERT([bit],(0))) FOR [RecordsComputerIssued];
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261218040517_Baseline'
)
BEGIN
    ALTER TABLE [StudentGuardians] ADD DEFAULT (CONVERT([bit],(0))) FOR [HasEducationalGuardianship];
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261218040517_Baseline'
)
BEGIN
    EXEC(N'IF NOT EXISTS (SELECT 1 FROM [StudentDocumentTypes] WHERE [Name] = N''Proof of residence (utility bill)'')
        INSERT INTO [StudentDocumentTypes] ([Name], [Description], [IsRequired], [RequiredForAdmission], [IsRecommended], [ResponsibleDepartment], [TracksExpiry], [SortOrder], [IsActive], [Applicability], [ApplicabilityNote], [RecordsComputerIssued], [CreatedAt], [UpdatedAt])
        VALUES (N''Proof of residence (utility bill)'', N''A recent utility bill (electricity, water or gas) showing the family''''s address (إيصال مرافق).'', 0, 0, 0, NULL, 0, 90, 1, 1, NULL, 0, SYSUTCDATETIME(), SYSUTCDATETIME());');
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261218040517_Baseline'
)
BEGIN
    EXEC(N'IF NOT EXISTS (SELECT 1 FROM [StudentDocumentTypes] WHERE [Name] = N''Health insurance card'')
        INSERT INTO [StudentDocumentTypes] ([Name], [Description], [IsRequired], [RequiredForAdmission], [IsRecommended], [ResponsibleDepartment], [TracksExpiry], [SortOrder], [IsActive], [Applicability], [ApplicabilityNote], [RecordsComputerIssued], [CreatedAt], [UpdatedAt])
        VALUES (N''Health insurance card'', N''The student''''s health insurance card (كارت التأمين الصحي), when the school asks for it.'', 0, 0, 0, NULL, 0, 100, 1, 1, NULL, 0, SYSUTCDATETIME(), SYSUTCDATETIME());');
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261218040517_Baseline'
)
BEGIN
    EXEC(N'IF NOT EXISTS (SELECT 1 FROM [StudentDocumentTypes] WHERE [Name] = N''Educational guardianship order'')
        INSERT INTO [StudentDocumentTypes] ([Name], [Description], [IsRequired], [RequiredForAdmission], [IsRecommended], [ResponsibleDepartment], [TracksExpiry], [SortOrder], [IsActive], [Applicability], [ApplicabilityNote], [RecordsComputerIssued], [CreatedAt], [UpdatedAt])
        VALUES (N''Educational guardianship order'', N''Court or official decision giving educational guardianship (قرار الولاية التعليمية), when the educational guardian is not the father.'', 0, 0, 0, NULL, 0, 110, 1, 3, NULL, 0, SYSUTCDATETIME(), SYSUTCDATETIME());');
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261218040517_Baseline'
)
BEGIN
    EXEC(N'IF NOT EXISTS (SELECT 1 FROM [StudentDocumentTypes] WHERE [Name] = N''Equivalency or placement decision'')
        INSERT INTO [StudentDocumentTypes] ([Name], [Description], [IsRequired], [RequiredForAdmission], [IsRecommended], [ResponsibleDepartment], [TracksExpiry], [SortOrder], [IsActive], [Applicability], [ApplicabilityNote], [RecordsComputerIssued], [CreatedAt], [UpdatedAt])
        VALUES (N''Equivalency or placement decision'', N''Equivalency (معادلة) or placement decision for a student coming from another education system.'', 0, 0, 0, NULL, 0, 120, 1, 4, N''Students from a foreign or international system.'', 0, SYSUTCDATETIME(), SYSUTCDATETIME());');
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261218040517_Baseline'
)
BEGIN
    EXEC(N'IF NOT EXISTS (SELECT 1 FROM [StudentDocumentTypes] WHERE [Name] = N''Inclusion committee decision'')
        INSERT INTO [StudentDocumentTypes] ([Name], [Description], [IsRequired], [RequiredForAdmission], [IsRecommended], [ResponsibleDepartment], [TracksExpiry], [SortOrder], [IsActive], [Applicability], [ApplicabilityNote], [RecordsComputerIssued], [CreatedAt], [UpdatedAt])
        VALUES (N''Inclusion committee decision'', N''Decision of the inclusion (دمج) committee for a student with additional needs.'', 0, 0, 0, NULL, 0, 130, 1, 4, N''Students considered for inclusion.'', 0, SYSUTCDATETIME(), SYSUTCDATETIME());');
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261218040517_Baseline'
)
BEGIN
    EXEC(N'IF NOT EXISTS (SELECT 1 FROM [StudentDocumentTypes] WHERE [Name] = N''Previous school financial clearance'')
        INSERT INTO [StudentDocumentTypes] ([Name], [Description], [IsRequired], [RequiredForAdmission], [IsRecommended], [ResponsibleDepartment], [TracksExpiry], [SortOrder], [IsActive], [Applicability], [ApplicabilityNote], [RecordsComputerIssued], [CreatedAt], [UpdatedAt])
        VALUES (N''Previous school financial clearance'', N''Clearance (إخلاء طرف مالي) from the previous school, for a student joining from another school.'', 0, 0, 0, NULL, 0, 140, 1, 2, NULL, 0, SYSUTCDATETIME(), SYSUTCDATETIME());');
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261218040517_Baseline'
)
BEGIN
    INSERT INTO [__EFMigrationsHistory] ([MigrationId], [ProductVersion])
    VALUES (N'20261218040517_Baseline', N'9.0.20');
END;

COMMIT;
GO

