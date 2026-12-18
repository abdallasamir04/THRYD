BEGIN TRANSACTION;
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

