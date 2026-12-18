using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

#pragma warning disable CA1814 // Prefer jagged arrays over multidimensional

namespace SchoolManagement.Web.Data.Migrations
{
    /// <inheritdoc />
    public partial class Baseline : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "AcademicYears",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    Name = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: false),
                    CreatedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    UpdatedAt = table.Column<DateTime>(type: "datetime2", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_AcademicYears", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "AccountAuditEvents",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    At = table.Column<DateTime>(type: "datetime2", nullable: false),
                    Action = table.Column<int>(type: "int", nullable: false),
                    ActorUserId = table.Column<string>(type: "nvarchar(450)", maxLength: 450, nullable: true),
                    ActorName = table.Column<string>(type: "nvarchar(300)", maxLength: 300, nullable: true),
                    TargetUserId = table.Column<string>(type: "nvarchar(450)", maxLength: 450, nullable: true),
                    TargetStaffMemberId = table.Column<int>(type: "int", nullable: true),
                    TargetStudentId = table.Column<int>(type: "int", nullable: true),
                    TargetName = table.Column<string>(type: "nvarchar(300)", maxLength: 300, nullable: true),
                    OldValue = table.Column<string>(type: "nvarchar(300)", maxLength: 300, nullable: true),
                    NewValue = table.Column<string>(type: "nvarchar(300)", maxLength: 300, nullable: true),
                    Detail = table.Column<string>(type: "nvarchar(300)", maxLength: 300, nullable: true),
                    IpAddress = table.Column<string>(type: "nvarchar(64)", maxLength: 64, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_AccountAuditEvents", x => x.Id);
                    table.CheckConstraint("CK_AccountAuditEvents_Action", "[Action] BETWEEN 1 AND 17");
                });

            migrationBuilder.CreateTable(
                name: "AdmissionAgeRules",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    Grade = table.Column<string>(type: "nvarchar(10)", maxLength: 10, nullable: false),
                    MinAgeMonths = table.Column<int>(type: "int", nullable: true),
                    MaxAgeMonths = table.Column<int>(type: "int", nullable: true),
                    Source = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: true),
                    Notes = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                    IsActive = table.Column<bool>(type: "bit", nullable: false),
                    UpdatedBy = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: true),
                    CreatedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    UpdatedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    RowVersion = table.Column<byte[]>(type: "rowversion", rowVersion: true, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_AdmissionAgeRules", x => x.Id);
                    table.CheckConstraint("CK_AdmissionAgeRules_Range", "([MinAgeMonths] IS NOT NULL OR [MaxAgeMonths] IS NOT NULL) AND ([MinAgeMonths] IS NULL OR [MinAgeMonths] >= 0) AND ([MaxAgeMonths] IS NULL OR [MaxAgeMonths] >= 0) AND ([MinAgeMonths] IS NULL OR [MaxAgeMonths] IS NULL OR [MaxAgeMonths] >= [MinAgeMonths])");
                });

            migrationBuilder.CreateTable(
                name: "AppSettings",
                columns: table => new
                {
                    Key = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    Value = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                    UpdatedAt = table.Column<DateTime>(type: "datetime2", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_AppSettings", x => x.Key);
                });

            migrationBuilder.CreateTable(
                name: "AspNetRoles",
                columns: table => new
                {
                    Id = table.Column<string>(type: "nvarchar(450)", nullable: false),
                    Name = table.Column<string>(type: "nvarchar(256)", maxLength: 256, nullable: true),
                    NormalizedName = table.Column<string>(type: "nvarchar(256)", maxLength: 256, nullable: true),
                    ConcurrencyStamp = table.Column<string>(type: "nvarchar(max)", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_AspNetRoles", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "Classes",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    Name = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: false),
                    NormalizedName = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: false),
                    SortOrder = table.Column<int>(type: "int", nullable: false),
                    Capacity = table.Column<int>(type: "int", nullable: false, defaultValue: 22),
                    IsActive = table.Column<bool>(type: "bit", nullable: false, defaultValue: true),
                    CreatedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    UpdatedAt = table.Column<DateTime>(type: "datetime2", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Classes", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "ClearanceDepartments",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    Name = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    Description = table.Column<string>(type: "nvarchar(300)", maxLength: 300, nullable: true),
                    BlocksApproval = table.Column<bool>(type: "bit", nullable: false),
                    SortOrder = table.Column<int>(type: "int", nullable: false),
                    IsActive = table.Column<bool>(type: "bit", nullable: false),
                    CreatedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    UpdatedAt = table.Column<DateTime>(type: "datetime2", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ClearanceDepartments", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "ClinicBeds",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    Label = table.Column<string>(type: "nvarchar(40)", maxLength: 40, nullable: false),
                    SortOrder = table.Column<int>(type: "int", nullable: false),
                    Status = table.Column<byte>(type: "tinyint", nullable: false),
                    Notes = table.Column<string>(type: "nvarchar(300)", maxLength: 300, nullable: true),
                    LastCleanedAt = table.Column<DateTime>(type: "datetime2", nullable: true),
                    LastCleanedBy = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: true),
                    ArchivedAt = table.Column<DateTime>(type: "datetime2", nullable: true),
                    CreatedBy = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: true),
                    UpdatedBy = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: true),
                    CreatedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    UpdatedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    RowVersion = table.Column<byte[]>(type: "rowversion", rowVersion: true, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ClinicBeds", x => x.Id);
                    table.CheckConstraint("CK_ClinicBeds_Status", "[Status] BETWEEN 1 AND 4");
                });

            migrationBuilder.CreateTable(
                name: "ClinicFacilities",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    Kind = table.Column<byte>(type: "tinyint", nullable: false),
                    Name = table.Column<string>(type: "nvarchar(120)", maxLength: 120, nullable: false),
                    Quantity = table.Column<int>(type: "int", nullable: false),
                    Condition = table.Column<byte>(type: "tinyint", nullable: false),
                    IsEssential = table.Column<bool>(type: "bit", nullable: false),
                    LastCheckedOn = table.Column<DateOnly>(type: "date", nullable: true),
                    NextCheckDue = table.Column<DateOnly>(type: "date", nullable: true),
                    Notes = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                    ArchivedAt = table.Column<DateTime>(type: "datetime2", nullable: true),
                    ArchivedBy = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: true),
                    CreatedBy = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: true),
                    UpdatedBy = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: true),
                    CreatedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    UpdatedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    RowVersion = table.Column<byte[]>(type: "rowversion", rowVersion: true, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ClinicFacilities", x => x.Id);
                    table.CheckConstraint("CK_ClinicFacilities_Condition", "[Condition] BETWEEN 1 AND 3");
                    table.CheckConstraint("CK_ClinicFacilities_Kind", "[Kind] BETWEEN 1 AND 16 OR [Kind] = 99");
                    table.CheckConstraint("CK_ClinicFacilities_Quantity", "[Quantity] BETWEEN 0 AND 10000");
                });

            migrationBuilder.CreateTable(
                name: "ClinicMedicineInteractions",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    IngredientA = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    IngredientB = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    Note = table.Column<string>(type: "nvarchar(300)", maxLength: 300, nullable: true),
                    IsActive = table.Column<bool>(type: "bit", nullable: false),
                    CreatedBy = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: true),
                    UpdatedBy = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: true),
                    CreatedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    UpdatedAt = table.Column<DateTime>(type: "datetime2", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ClinicMedicineInteractions", x => x.Id);
                    table.CheckConstraint("CK_ClinicMedicineInteractions_Order", "[IngredientA] < [IngredientB]");
                });

            migrationBuilder.CreateTable(
                name: "ClinicMedicines",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    Name = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    Strength = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: true),
                    Form = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: false),
                    Route = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: true),
                    AllergyClass = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: true),
                    IsControlled = table.Column<bool>(type: "bit", nullable: false),
                    IsActive = table.Column<bool>(type: "bit", nullable: false),
                    Note = table.Column<string>(type: "nvarchar(300)", maxLength: 300, nullable: true),
                    BrandName = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true),
                    ActiveIngredient = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true),
                    Category = table.Column<byte>(type: "tinyint", nullable: true),
                    Storage = table.Column<byte>(type: "tinyint", nullable: true),
                    IsAntibiotic = table.Column<bool>(type: "bit", nullable: false),
                    DoseUnit = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: true),
                    MaxSingleDose = table.Column<decimal>(type: "decimal(10,3)", precision: 10, scale: 3, nullable: true),
                    MaxDailyDose = table.Column<decimal>(type: "decimal(10,3)", precision: 10, scale: 3, nullable: true),
                    MinIntervalMinutes = table.Column<int>(type: "int", nullable: true),
                    MinimumStock = table.Column<decimal>(type: "decimal(12,3)", precision: 12, scale: 3, nullable: true),
                    CreatedBy = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: true),
                    UpdatedBy = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: true),
                    CreatedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    UpdatedAt = table.Column<DateTime>(type: "datetime2", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ClinicMedicines", x => x.Id);
                    table.CheckConstraint("CK_ClinicMedicines_Category", "[Category] IS NULL OR [Category] BETWEEN 1 AND 9 OR [Category] = 99");
                    table.CheckConstraint("CK_ClinicMedicines_Interval", "[MinIntervalMinutes] IS NULL OR [MinIntervalMinutes] BETWEEN 1 AND 10080");
                    table.CheckConstraint("CK_ClinicMedicines_Limits", "([MaxSingleDose] IS NULL OR [MaxSingleDose] > 0) AND ([MaxDailyDose] IS NULL OR [MaxDailyDose] > 0)");
                    table.CheckConstraint("CK_ClinicMedicines_LimitUnit", "([MaxSingleDose] IS NULL AND [MaxDailyDose] IS NULL) OR [DoseUnit] IS NOT NULL");
                    table.CheckConstraint("CK_ClinicMedicines_MinStock", "[MinimumStock] IS NULL OR [MinimumStock] >= 0");
                });

            migrationBuilder.CreateTable(
                name: "ClinicNotificationTemplates",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    Event = table.Column<byte>(type: "tinyint", nullable: false),
                    Language = table.Column<string>(type: "varchar(2)", unicode: false, maxLength: 2, nullable: false),
                    Body = table.Column<string>(type: "nvarchar(1000)", maxLength: 1000, nullable: false),
                    IsActive = table.Column<bool>(type: "bit", nullable: false),
                    CreatedBy = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: true),
                    UpdatedBy = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: true),
                    CreatedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    UpdatedAt = table.Column<DateTime>(type: "datetime2", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ClinicNotificationTemplates", x => x.Id);
                    table.CheckConstraint("CK_ClinicNotificationTemplates_Event", "[Event] BETWEEN 1 AND 13");
                    table.CheckConstraint("CK_ClinicNotificationTemplates_Language", "[Language] IN ('ar', 'en')");
                });

            migrationBuilder.CreateTable(
                name: "ClinicProfiles",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false),
                    Name = table.Column<string>(type: "nvarchar(120)", maxLength: 120, nullable: false),
                    Code = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: true),
                    Description = table.Column<string>(type: "nvarchar(1000)", maxLength: 1000, nullable: true),
                    RoomNote = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: true),
                    Phone = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: true),
                    WorkingDays = table.Column<int>(type: "int", nullable: false),
                    OpensAt = table.Column<TimeOnly>(type: "time", nullable: true),
                    ClosesAt = table.Column<TimeOnly>(type: "time", nullable: true),
                    EmergencyContactName = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: true),
                    EmergencyContactPhone = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: true),
                    AmbulanceNumber = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: true),
                    NearestHospital = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: true),
                    NearestHospitalPhone = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: true),
                    EmergencyProcedure = table.Column<string>(type: "nvarchar(4000)", maxLength: 4000, nullable: true),
                    WaitingPlaces = table.Column<int>(type: "int", nullable: true),
                    StatusOverride = table.Column<byte>(type: "tinyint", nullable: true),
                    StatusNote = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: true),
                    ObservationIntervalMinutes = table.Column<int>(type: "int", nullable: false),
                    WaitingAlertMinutes = table.Column<int>(type: "int", nullable: false),
                    CreatedBy = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: true),
                    UpdatedBy = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: true),
                    CreatedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    UpdatedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    RowVersion = table.Column<byte[]>(type: "rowversion", rowVersion: true, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ClinicProfiles", x => x.Id);
                    table.CheckConstraint("CK_ClinicProfiles_Days", "[WorkingDays] BETWEEN 0 AND 127");
                    table.CheckConstraint("CK_ClinicProfiles_Hours", "[OpensAt] IS NULL OR [ClosesAt] IS NULL OR [ClosesAt] > [OpensAt]");
                    table.CheckConstraint("CK_ClinicProfiles_Interval", "[ObservationIntervalMinutes] BETWEEN 1 AND 240");
                    table.CheckConstraint("CK_ClinicProfiles_Places", "[WaitingPlaces] IS NULL OR [WaitingPlaces] BETWEEN 0 AND 500");
                    table.CheckConstraint("CK_ClinicProfiles_Single", "[Id] = 1");
                    table.CheckConstraint("CK_ClinicProfiles_Status", "[StatusOverride] IS NULL OR [StatusOverride] BETWEEN 1 AND 3");
                    table.CheckConstraint("CK_ClinicProfiles_WaitAlert", "[WaitingAlertMinutes] BETWEEN 1 AND 480");
                });

            migrationBuilder.CreateTable(
                name: "CredentialExports",
                columns: table => new
                {
                    Id = table.Column<string>(type: "varchar(32)", unicode: false, maxLength: 32, nullable: false),
                    Kind = table.Column<byte>(type: "tinyint", nullable: false),
                    Status = table.Column<byte>(type: "tinyint", nullable: false),
                    FileName = table.Column<string>(type: "nvarchar(120)", maxLength: 120, nullable: false),
                    CreatedByUserId = table.Column<string>(type: "nvarchar(450)", maxLength: 450, nullable: false),
                    CreatedByName = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: true),
                    CreatedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    CredentialCount = table.Column<int>(type: "int", nullable: false),
                    DownloadCount = table.Column<int>(type: "int", nullable: false),
                    LastDownloadedAt = table.Column<DateTime>(type: "datetime2", nullable: true),
                    DeletedAt = table.Column<DateTime>(type: "datetime2", nullable: true),
                    DeletedByUserId = table.Column<string>(type: "nvarchar(450)", maxLength: 450, nullable: true),
                    DeletedByName = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_CredentialExports", x => x.Id);
                    table.CheckConstraint("CK_CredentialExports_Kind", "[Kind] BETWEEN 1 AND 4");
                    table.CheckConstraint("CK_CredentialExports_Status", "[Status] BETWEEN 1 AND 4");
                });

            migrationBuilder.CreateTable(
                name: "Departments",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    Name = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    NormalizedName = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    Description = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                    Subcategories = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: true),
                    SubcategoryLabel = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: true),
                    SubjectLabel = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: true),
                    SortOrder = table.Column<int>(type: "int", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Departments", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "DutyAudits",
                columns: table => new
                {
                    Id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    DutyAssignmentId = table.Column<int>(type: "int", nullable: false),
                    DutyType = table.Column<int>(type: "int", nullable: false),
                    Component = table.Column<int>(type: "int", nullable: false),
                    DutyDate = table.Column<DateOnly>(type: "date", nullable: false),
                    Description = table.Column<string>(type: "nvarchar(300)", maxLength: 300, nullable: false),
                    Action = table.Column<int>(type: "int", nullable: false),
                    StatusAfter = table.Column<int>(type: "int", nullable: false),
                    Summary = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: false),
                    ChangedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    ChangedBy = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_DutyAudits", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "DutyCoverageReports",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    DutyDate = table.Column<DateOnly>(type: "date", nullable: false),
                    Component = table.Column<int>(type: "int", nullable: false),
                    DutyAssignmentId = table.Column<int>(type: "int", nullable: true),
                    Area = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: false),
                    Reason = table.Column<int>(type: "int", nullable: false),
                    Notes = table.Column<string>(type: "nvarchar(1000)", maxLength: 1000, nullable: true),
                    SupersedesId = table.Column<int>(type: "int", nullable: true),
                    Withdrawn = table.Column<bool>(type: "bit", nullable: false),
                    RecordedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    RecordedBy = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_DutyCoverageReports", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "DutyMainDuties",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false),
                    Name = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    Slug = table.Column<string>(type: "nvarchar(60)", maxLength: 60, nullable: false),
                    Summary = table.Column<string>(type: "nvarchar(300)", maxLength: 300, nullable: false),
                    Icon = table.Column<string>(type: "nvarchar(40)", maxLength: 40, nullable: false),
                    SortOrder = table.Column<int>(type: "int", nullable: false),
                    CreatedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    CreatedBy = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_DutyMainDuties", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "DutyMainSchedules",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    DutyType = table.Column<int>(type: "int", nullable: false),
                    EffectiveFrom = table.Column<DateOnly>(type: "date", nullable: false),
                    StartTime = table.Column<TimeOnly>(type: "time", nullable: false),
                    EndTime = table.Column<TimeOnly>(type: "time", nullable: false),
                    DayMask = table.Column<int>(type: "int", nullable: false),
                    CreatedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    CreatedBy = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_DutyMainSchedules", x => x.Id);
                    table.CheckConstraint("CK_DutyMainSchedules_Times", "[EndTime] > [StartTime]");
                });

            migrationBuilder.CreateTable(
                name: "DutySections",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false),
                    DutyType = table.Column<int>(type: "int", nullable: false),
                    Name = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    Slug = table.Column<string>(type: "nvarchar(60)", maxLength: 60, nullable: false),
                    Summary = table.Column<string>(type: "nvarchar(300)", maxLength: 300, nullable: false),
                    Icon = table.Column<string>(type: "nvarchar(40)", maxLength: 40, nullable: false),
                    HasClasses = table.Column<bool>(type: "bit", nullable: false),
                    DetailsPending = table.Column<bool>(type: "bit", nullable: false),
                    Grades = table.Column<string>(type: "nvarchar(80)", maxLength: 80, nullable: true),
                    SortOrder = table.Column<int>(type: "int", nullable: false),
                    RetiredOn = table.Column<DateOnly>(type: "date", nullable: true),
                    CreatedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    CreatedBy = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_DutySections", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "FloorAuditItems",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    Name = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    NormalizedName = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    Description = table.Column<string>(type: "nvarchar(300)", maxLength: 300, nullable: true),
                    AppliesTo = table.Column<int>(type: "int", nullable: false),
                    ResponseType = table.Column<int>(type: "int", nullable: false),
                    IsRequired = table.Column<bool>(type: "bit", nullable: false),
                    IsActive = table.Column<bool>(type: "bit", nullable: false),
                    IsDefault = table.Column<bool>(type: "bit", nullable: false),
                    SortOrder = table.Column<int>(type: "int", nullable: false),
                    CreatedBy = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: true),
                    UpdatedBy = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: true),
                    CreatedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    UpdatedAt = table.Column<DateTime>(type: "datetime2", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_FloorAuditItems", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "FloorAuditLog",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    Entity = table.Column<string>(type: "nvarchar(40)", maxLength: 40, nullable: false),
                    EntityId = table.Column<int>(type: "int", nullable: true),
                    FloorId = table.Column<int>(type: "int", nullable: true),
                    Action = table.Column<string>(type: "nvarchar(40)", maxLength: 40, nullable: false),
                    Text = table.Column<string>(type: "nvarchar(2000)", maxLength: 2000, nullable: false),
                    At = table.Column<DateTime>(type: "datetime2", nullable: false),
                    ByStaffId = table.Column<int>(type: "int", nullable: true),
                    By = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_FloorAuditLog", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "Guardians",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    FullName = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: false),
                    FullNameAr = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: true),
                    Phone = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: false),
                    NormalizedPhone = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: false),
                    Phone2 = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: true),
                    Email = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: true),
                    NationalId = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: true),
                    PassportNumber = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: true),
                    Occupation = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true),
                    Address = table.Column<string>(type: "nvarchar(300)", maxLength: 300, nullable: true),
                    Notes = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                    ArchivedAt = table.Column<DateTime>(type: "datetime2", nullable: true),
                    MergedIntoGuardianId = table.Column<int>(type: "int", nullable: true),
                    MergedAt = table.Column<DateTime>(type: "datetime2", nullable: true),
                    MergedBy = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: true),
                    CreatedBy = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: true),
                    UpdatedBy = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: true),
                    CreatedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    UpdatedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    RowVersion = table.Column<byte[]>(type: "rowversion", rowVersion: true, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Guardians", x => x.Id);
                    table.ForeignKey(
                        name: "FK_Guardians_Guardians_MergedIntoGuardianId",
                        column: x => x.MergedIntoGuardianId,
                        principalTable: "Guardians",
                        principalColumn: "Id");
                });

            migrationBuilder.CreateTable(
                name: "HealthBreakGlassSessions",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    ActorUserAccountId = table.Column<string>(type: "nvarchar(450)", maxLength: 450, nullable: false),
                    ActorAccountName = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: false),
                    ActorDisplayName = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: true),
                    ActorStaffId = table.Column<int>(type: "int", nullable: true),
                    ActorIsIndividual = table.Column<bool>(type: "bit", nullable: false),
                    StudentId = table.Column<int>(type: "int", nullable: false),
                    Reason = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: false),
                    ReasonAcknowledged = table.Column<bool>(type: "bit", nullable: false),
                    StartedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    ExpiresAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    EndedAt = table.Column<DateTime>(type: "datetime2", nullable: true),
                    EndedBy = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: true),
                    NotificationCreatedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    ReviewStatus = table.Column<byte>(type: "tinyint", nullable: false),
                    ReviewOutcome = table.Column<byte>(type: "tinyint", nullable: true),
                    ReviewNote = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                    ReviewedBy = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: true),
                    ReviewedByStaffId = table.Column<int>(type: "int", nullable: true),
                    ReviewedAt = table.Column<DateTime>(type: "datetime2", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_HealthBreakGlassSessions", x => x.Id);
                    table.CheckConstraint("CK_HealthBreakGlassSessions_Acknowledged", "[ReasonAcknowledged] = 1");
                    table.CheckConstraint("CK_HealthBreakGlassSessions_Expiry", "[ExpiresAt] > [StartedAt]");
                    table.CheckConstraint("CK_HealthBreakGlassSessions_Reason", "LEN([Reason]) >= 20");
                    table.CheckConstraint("CK_HealthBreakGlassSessions_Reviewed", "[ReviewStatus] = 1 OR ([ReviewOutcome] IS NOT NULL AND [ReviewedAt] IS NOT NULL AND [ReviewedBy] IS NOT NULL)");
                    table.CheckConstraint("CK_HealthBreakGlassSessions_ReviewOutcome", "[ReviewOutcome] IS NULL OR [ReviewOutcome] BETWEEN 1 AND 3");
                    table.CheckConstraint("CK_HealthBreakGlassSessions_ReviewStatus", "[ReviewStatus] IN (1, 2)");
                });

            migrationBuilder.CreateTable(
                name: "HealthRecordChanges",
                columns: table => new
                {
                    Id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    RecordKey = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    StudentId = table.Column<int>(type: "int", nullable: false),
                    RecordType = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: false),
                    RecordId = table.Column<int>(type: "int", nullable: false),
                    Field = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: false),
                    Kind = table.Column<byte>(type: "tinyint", nullable: false),
                    BeforeValue = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    AfterValue = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    ChangedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    ChangedBy = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: true),
                    ChangedByStaffId = table.Column<int>(type: "int", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_HealthRecordChanges", x => x.Id);
                    table.CheckConstraint("CK_HealthRecordChanges_Kind", "[Kind] BETWEEN 1 AND 5");
                });

            migrationBuilder.CreateTable(
                name: "ManagementCustomPositions",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    Title = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    NormalizedTitle = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    CreatedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    CreatedBy = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ManagementCustomPositions", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "ModuleActivities",
                columns: table => new
                {
                    Id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    Module = table.Column<byte>(type: "tinyint", nullable: false),
                    RecordType = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: false),
                    RecordId = table.Column<int>(type: "int", nullable: false),
                    Action = table.Column<string>(type: "nvarchar(60)", maxLength: 60, nullable: false),
                    Summary = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                    Actor = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: true),
                    ActorStaffId = table.Column<int>(type: "int", nullable: true),
                    At = table.Column<DateTime>(type: "datetime2", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ModuleActivities", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "OrgTiers",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    SourceKey = table.Column<string>(type: "varchar(60)", unicode: false, maxLength: 60, nullable: true),
                    Name = table.Column<string>(type: "nvarchar(120)", maxLength: 120, nullable: false),
                    NormalizedName = table.Column<string>(type: "nvarchar(120)", maxLength: 120, nullable: false),
                    Description = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                    Section = table.Column<int>(type: "int", nullable: false),
                    SortOrder = table.Column<int>(type: "int", nullable: false),
                    IsActive = table.Column<bool>(type: "bit", nullable: false),
                    CreatedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    UpdatedAt = table.Column<DateTime>(type: "datetime2", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_OrgTiers", x => x.Id);
                    table.CheckConstraint("CK_OrgTiers_Section", "[Section] BETWEEN 1 AND 3");
                });

            migrationBuilder.CreateTable(
                name: "SchoolFloors",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    Name = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: false),
                    NormalizedName = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: false),
                    SortOrder = table.Column<int>(type: "int", nullable: false),
                    GradeRange = table.Column<string>(type: "nvarchar(60)", maxLength: 60, nullable: true),
                    IsActive = table.Column<bool>(type: "bit", nullable: false),
                    CreatedBy = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: true),
                    UpdatedBy = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: true),
                    CreatedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    UpdatedAt = table.Column<DateTime>(type: "datetime2", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_SchoolFloors", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "SchoolGrades",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    Code = table.Column<string>(type: "nvarchar(10)", maxLength: 10, nullable: false),
                    IsActive = table.Column<bool>(type: "bit", nullable: false),
                    ActivatedAt = table.Column<DateTime>(type: "datetime2", nullable: true),
                    ActivatedBy = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: true),
                    ActivatedByStaffId = table.Column<int>(type: "int", nullable: true),
                    CreatedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    UpdatedAt = table.Column<DateTime>(type: "datetime2", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_SchoolGrades", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "SchoolHolidays",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    Name = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    StartDate = table.Column<DateOnly>(type: "date", nullable: false),
                    EndDate = table.Column<DateOnly>(type: "date", nullable: false),
                    CreatedBy = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: true),
                    CreatedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    UpdatedAt = table.Column<DateTime>(type: "datetime2", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_SchoolHolidays", x => x.Id);
                    table.CheckConstraint("CK_SchoolHolidays_Range", "[EndDate] >= [StartDate]");
                });

            migrationBuilder.CreateTable(
                name: "SchoolPolicyCategories",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    Name = table.Column<string>(type: "nvarchar(80)", maxLength: 80, nullable: false),
                    CreatedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    UpdatedAt = table.Column<DateTime>(type: "datetime2", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_SchoolPolicyCategories", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "SensitiveAccessLogs",
                columns: table => new
                {
                    Id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    Module = table.Column<byte>(type: "tinyint", nullable: false),
                    RecordType = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: false),
                    RecordId = table.Column<int>(type: "int", nullable: false),
                    Section = table.Column<string>(type: "nvarchar(60)", maxLength: 60, nullable: false),
                    Actor = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: true),
                    ActorStaffId = table.Column<int>(type: "int", nullable: true),
                    IpAddress = table.Column<string>(type: "nvarchar(45)", maxLength: 45, nullable: true),
                    At = table.Column<DateTime>(type: "datetime2", nullable: false),
                    Action = table.Column<byte>(type: "tinyint", nullable: true),
                    SubjectStudentId = table.Column<int>(type: "int", nullable: true),
                    Reason = table.Column<string>(type: "nvarchar(300)", maxLength: 300, nullable: true),
                    BreakGlassSessionId = table.Column<int>(type: "int", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_SensitiveAccessLogs", x => x.Id);
                    table.CheckConstraint("CK_SensitiveAccessLogs_Action", "[Action] IS NULL OR [Action] BETWEEN 1 AND 6");
                });

            migrationBuilder.CreateTable(
                name: "SerialCounters",
                columns: table => new
                {
                    SeriesKey = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    Year = table.Column<int>(type: "int", nullable: false),
                    NextValue = table.Column<int>(type: "int", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_SerialCounters", x => new { x.SeriesKey, x.Year });
                });

            migrationBuilder.CreateTable(
                name: "StaffDocumentTypes",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    Name = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    Description = table.Column<string>(type: "nvarchar(300)", maxLength: 300, nullable: true),
                    IsRequired = table.Column<bool>(type: "bit", nullable: false),
                    Audience = table.Column<int>(type: "int", nullable: false),
                    TracksExpiry = table.Column<bool>(type: "bit", nullable: false),
                    SortOrder = table.Column<int>(type: "int", nullable: false),
                    IsActive = table.Column<bool>(type: "bit", nullable: false, defaultValue: true),
                    UpdatedBy = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: true),
                    CreatedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    UpdatedAt = table.Column<DateTime>(type: "datetime2", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_StaffDocumentTypes", x => x.Id);
                    table.CheckConstraint("CK_StaffDocumentTypes_Approved", "[Id] BETWEEN 1 AND 9");
                    table.CheckConstraint("CK_StaffDocumentTypes_Audience", "[Audience] BETWEEN 0 AND 3");
                });

            migrationBuilder.CreateTable(
                name: "StudentDocumentTypes",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    Name = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    Description = table.Column<string>(type: "nvarchar(300)", maxLength: 300, nullable: true),
                    IsRequired = table.Column<bool>(type: "bit", nullable: false),
                    RequiredForAdmission = table.Column<bool>(type: "bit", nullable: false),
                    IsRecommended = table.Column<bool>(type: "bit", nullable: false),
                    ResponsibleDepartment = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true),
                    TracksExpiry = table.Column<bool>(type: "bit", nullable: false),
                    SortOrder = table.Column<int>(type: "int", nullable: false),
                    IsActive = table.Column<bool>(type: "bit", nullable: false),
                    Applicability = table.Column<byte>(type: "tinyint", nullable: false, defaultValue: (byte)1),
                    ApplicabilityNote = table.Column<string>(type: "nvarchar(300)", maxLength: 300, nullable: true),
                    RecordsComputerIssued = table.Column<bool>(type: "bit", nullable: false),
                    IsHealthDocument = table.Column<bool>(type: "bit", nullable: true),
                    CreatedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    UpdatedAt = table.Column<DateTime>(type: "datetime2", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_StudentDocumentTypes", x => x.Id);
                    table.CheckConstraint("CK_StudentDocumentTypes_Applicability", "[Applicability] BETWEEN 1 AND 4");
                });

            migrationBuilder.CreateTable(
                name: "AcademicQuarters",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    AcademicYearId = table.Column<int>(type: "int", nullable: false),
                    Number = table.Column<int>(type: "int", nullable: false),
                    Name = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: false),
                    StartDate = table.Column<DateOnly>(type: "date", nullable: true),
                    EndDate = table.Column<DateOnly>(type: "date", nullable: true),
                    CalendarStartDate = table.Column<DateOnly>(type: "date", nullable: true),
                    CalendarEndDate = table.Column<DateOnly>(type: "date", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_AcademicQuarters", x => x.Id);
                    table.CheckConstraint("CK_AcademicQuarters_CalendarDates", "([CalendarStartDate] IS NULL AND [CalendarEndDate] IS NULL) OR ([CalendarStartDate] IS NOT NULL AND [CalendarEndDate] IS NOT NULL AND [CalendarEndDate] >= [CalendarStartDate])");
                    table.CheckConstraint("CK_AcademicQuarters_Dates", "([StartDate] IS NULL AND [EndDate] IS NULL) OR ([StartDate] IS NOT NULL AND [EndDate] IS NOT NULL AND [EndDate] >= [StartDate])");
                    table.CheckConstraint("CK_AcademicQuarters_Number", "[Number] BETWEEN 1 AND 4");
                    table.ForeignKey(
                        name: "FK_AcademicQuarters_AcademicYears_AcademicYearId",
                        column: x => x.AcademicYearId,
                        principalTable: "AcademicYears",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "AdmissionPeriods",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    AcademicYearId = table.Column<int>(type: "int", nullable: false),
                    Name = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    OpensOn = table.Column<DateOnly>(type: "date", nullable: false),
                    ClosesOn = table.Column<DateOnly>(type: "date", nullable: false),
                    IsActive = table.Column<bool>(type: "bit", nullable: false),
                    Notes = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                    CreatedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    UpdatedAt = table.Column<DateTime>(type: "datetime2", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_AdmissionPeriods", x => x.Id);
                    table.CheckConstraint("CK_AdmissionPeriods_Dates", "[ClosesOn] >= [OpensOn]");
                    table.ForeignKey(
                        name: "FK_AdmissionPeriods_AcademicYears_AcademicYearId",
                        column: x => x.AcademicYearId,
                        principalTable: "AcademicYears",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "PtcEvents",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    Title = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: false),
                    Description = table.Column<string>(type: "nvarchar(1000)", maxLength: 1000, nullable: true),
                    AcademicYearId = table.Column<int>(type: "int", nullable: false),
                    StartDate = table.Column<DateOnly>(type: "date", nullable: false),
                    EndDate = table.Column<DateOnly>(type: "date", nullable: false),
                    Status = table.Column<int>(type: "int", nullable: false),
                    PublicToken = table.Column<string>(type: "varchar(32)", unicode: false, maxLength: 32, nullable: true),
                    CreatedBy = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: true),
                    UpdatedBy = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: true),
                    CreatedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    UpdatedAt = table.Column<DateTime>(type: "datetime2", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_PtcEvents", x => x.Id);
                    table.CheckConstraint("CK_PtcEvents_Dates", "[EndDate] >= [StartDate]");
                    table.CheckConstraint("CK_PtcEvents_Status", "[Status] BETWEEN 1 AND 4");
                    table.ForeignKey(
                        name: "FK_PtcEvents_AcademicYears_AcademicYearId",
                        column: x => x.AcademicYearId,
                        principalTable: "AcademicYears",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "SchoolCalendarEvents",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    AcademicYearId = table.Column<int>(type: "int", nullable: false),
                    Title = table.Column<string>(type: "nvarchar(300)", maxLength: 300, nullable: false),
                    StartDate = table.Column<DateOnly>(type: "date", nullable: true),
                    EndDate = table.Column<DateOnly>(type: "date", nullable: true),
                    DateLabel = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: true),
                    ListMonth = table.Column<DateOnly>(type: "date", nullable: false),
                    Color = table.Column<int>(type: "int", nullable: false),
                    AccentText = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true),
                    NeedsConfirmation = table.Column<bool>(type: "bit", nullable: false),
                    Notes = table.Column<string>(type: "nvarchar(1000)", maxLength: 1000, nullable: true),
                    SortOrder = table.Column<int>(type: "int", nullable: false),
                    IsHidden = table.Column<bool>(type: "bit", nullable: false),
                    HiddenFromStudents = table.Column<bool>(type: "bit", nullable: false, defaultValue: false),
                    CreatedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    UpdatedAt = table.Column<DateTime>(type: "datetime2", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_SchoolCalendarEvents", x => x.Id);
                    table.CheckConstraint("CK_SchoolCalendarEvents_Color", "[Color] BETWEEN 0 AND 9");
                    table.CheckConstraint("CK_SchoolCalendarEvents_Dates", "[EndDate] IS NULL OR ([StartDate] IS NOT NULL AND [EndDate] >= [StartDate])");
                    table.ForeignKey(
                        name: "FK_SchoolCalendarEvents_AcademicYears_AcademicYearId",
                        column: x => x.AcademicYearId,
                        principalTable: "AcademicYears",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "SchoolCalendarMarks",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    AcademicYearId = table.Column<int>(type: "int", nullable: false),
                    Date = table.Column<DateOnly>(type: "date", nullable: false),
                    Color = table.Column<int>(type: "int", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_SchoolCalendarMarks", x => x.Id);
                    table.CheckConstraint("CK_SchoolCalendarMarks_Color", "[Color] BETWEEN 1 AND 9");
                    table.ForeignKey(
                        name: "FK_SchoolCalendarMarks_AcademicYears_AcademicYearId",
                        column: x => x.AcademicYearId,
                        principalTable: "AcademicYears",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "AspNetRoleClaims",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    RoleId = table.Column<string>(type: "nvarchar(450)", nullable: false),
                    ClaimType = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    ClaimValue = table.Column<string>(type: "nvarchar(max)", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_AspNetRoleClaims", x => x.Id);
                    table.ForeignKey(
                        name: "FK_AspNetRoleClaims_AspNetRoles_RoleId",
                        column: x => x.RoleId,
                        principalTable: "AspNetRoles",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "Students",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    FullName = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: false),
                    NormalizedName = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: false),
                    SchoolClassId = table.Column<int>(type: "int", nullable: false),
                    NameMarker = table.Column<string>(type: "nvarchar(8)", maxLength: 8, nullable: true),
                    HighlightColor = table.Column<string>(type: "varchar(7)", unicode: false, maxLength: 7, nullable: true),
                    NameColor = table.Column<string>(type: "varchar(7)", unicode: false, maxLength: 7, nullable: true),
                    ListNumber = table.Column<int>(type: "int", nullable: true),
                    Religion = table.Column<string>(type: "nvarchar(10)", maxLength: 10, nullable: true),
                    SecondLanguage = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: true),
                    BirthDate = table.Column<DateOnly>(type: "date", nullable: true),
                    AdmissionApplicationDate = table.Column<DateOnly>(type: "date", nullable: true),
                    DismissalMethod = table.Column<int>(type: "int", nullable: true),
                    ParentContactNumber = table.Column<string>(type: "varchar(30)", unicode: false, maxLength: 30, nullable: true),
                    StudentNumber = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: true),
                    Status = table.Column<byte>(type: "tinyint", nullable: false, defaultValue: (byte)1),
                    CreatedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    UpdatedAt = table.Column<DateTime>(type: "datetime2", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Students", x => x.Id);
                    table.CheckConstraint("CK_Students_ApplicationAfterBirth", "[BirthDate] IS NULL OR [AdmissionApplicationDate] IS NULL OR [AdmissionApplicationDate] >= [BirthDate]");
                    table.CheckConstraint("CK_Students_DismissalMethod", "[DismissalMethod] IS NULL OR [DismissalMethod] BETWEEN 1 AND 2");
                    table.CheckConstraint("CK_Students_HighlightColor", "[HighlightColor] IS NULL OR [HighlightColor] LIKE '#[0-9A-F][0-9A-F][0-9A-F][0-9A-F][0-9A-F][0-9A-F]'");
                    table.CheckConstraint("CK_Students_NameColor", "[NameColor] IS NULL OR [NameColor] LIKE '#[0-9A-F][0-9A-F][0-9A-F][0-9A-F][0-9A-F][0-9A-F]'");
                    table.CheckConstraint("CK_Students_Status", "[Status] BETWEEN 1 AND 5");
                    table.ForeignKey(
                        name: "FK_Students_Classes_SchoolClassId",
                        column: x => x.SchoolClassId,
                        principalTable: "Classes",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "TimeSlots",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    Number = table.Column<int>(type: "int", nullable: false),
                    Name = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: true),
                    StartTime = table.Column<TimeOnly>(type: "time", nullable: true),
                    EndTime = table.Column<TimeOnly>(type: "time", nullable: true),
                    IsActive = table.Column<bool>(type: "bit", nullable: false, defaultValue: true),
                    SchoolClassId = table.Column<int>(type: "int", nullable: true),
                    ReplacesTimeSlotId = table.Column<int>(type: "int", nullable: true),
                    DayMask = table.Column<int>(type: "int", nullable: false, defaultValue: 0),
                    ArchivedAt = table.Column<DateTime>(type: "datetime2", nullable: true),
                    UpdatedBy = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: true),
                    UpdatedAt = table.Column<DateTime>(type: "datetime2", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_TimeSlots", x => x.Id);
                    table.CheckConstraint("CK_TimeSlots_DayMask", "[DayMask] BETWEEN 0 AND 127");
                    table.CheckConstraint("CK_TimeSlots_Number", "[Number] BETWEEN 1 AND 999");
                    table.CheckConstraint("CK_TimeSlots_ReplacesNeedsClass", "[ReplacesTimeSlotId] IS NULL OR [SchoolClassId] IS NOT NULL");
                    table.CheckConstraint("CK_TimeSlots_Times", "([StartTime] IS NULL AND [EndTime] IS NULL) OR ([StartTime] IS NOT NULL AND [EndTime] IS NOT NULL AND [EndTime] > [StartTime])");
                    table.ForeignKey(
                        name: "FK_TimeSlots_Classes_SchoolClassId",
                        column: x => x.SchoolClassId,
                        principalTable: "Classes",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_TimeSlots_TimeSlots_ReplacesTimeSlotId",
                        column: x => x.ReplacesTimeSlotId,
                        principalTable: "TimeSlots",
                        principalColumn: "Id");
                });

            migrationBuilder.CreateTable(
                name: "TimetableImports",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    SchoolClassId = table.Column<int>(type: "int", nullable: false),
                    AcademicYearId = table.Column<int>(type: "int", nullable: true),
                    FileName = table.Column<string>(type: "nvarchar(260)", maxLength: 260, nullable: false),
                    SheetName = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true),
                    Days = table.Column<int>(type: "int", nullable: false),
                    Periods = table.Column<int>(type: "int", nullable: false),
                    SubjectAssignments = table.Column<int>(type: "int", nullable: false),
                    TeacherAssignments = table.Column<int>(type: "int", nullable: false),
                    UnassignedTeachers = table.Column<int>(type: "int", nullable: false),
                    Breaks = table.Column<int>(type: "int", nullable: false),
                    Warnings = table.Column<int>(type: "int", nullable: false),
                    ReplacedLessons = table.Column<int>(type: "int", nullable: false),
                    Details = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    ImportedBy = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: true),
                    ImportedAt = table.Column<DateTime>(type: "datetime2", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_TimetableImports", x => x.Id);
                    table.ForeignKey(
                        name: "FK_TimetableImports_AcademicYears_AcademicYearId",
                        column: x => x.AcademicYearId,
                        principalTable: "AcademicYears",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_TimetableImports_Classes_SchoolClassId",
                        column: x => x.SchoolClassId,
                        principalTable: "Classes",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "ClinicStockBatches",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    MedicineId = table.Column<int>(type: "int", nullable: false),
                    BatchNumber = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: false),
                    ExpiresOn = table.Column<DateOnly>(type: "date", nullable: false),
                    Unit = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    Supplier = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: true),
                    StorageLocation = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: true),
                    ReceivedOn = table.Column<DateOnly>(type: "date", nullable: false),
                    ReceivedQuantity = table.Column<decimal>(type: "decimal(12,3)", precision: 12, scale: 3, nullable: false),
                    Balance = table.Column<decimal>(type: "decimal(12,3)", precision: 12, scale: 3, nullable: false),
                    CreatedBy = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: true),
                    UpdatedBy = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: true),
                    CreatedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    UpdatedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    RowVersion = table.Column<byte[]>(type: "rowversion", rowVersion: true, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ClinicStockBatches", x => x.Id);
                    table.CheckConstraint("CK_ClinicStockBatches_Balance", "[Balance] >= 0");
                    table.CheckConstraint("CK_ClinicStockBatches_Received", "[ReceivedQuantity] > 0");
                    table.ForeignKey(
                        name: "FK_ClinicStockBatches_ClinicMedicines_MedicineId",
                        column: x => x.MedicineId,
                        principalTable: "ClinicMedicines",
                        principalColumn: "Id");
                });

            migrationBuilder.CreateTable(
                name: "StandingOrders",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    DrugName = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    Strength = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: true),
                    Form = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: false),
                    Dose = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: false),
                    Route = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: false),
                    Indication = table.Column<string>(type: "nvarchar(300)", maxLength: 300, nullable: false),
                    MinIntervalMinutes = table.Column<int>(type: "int", nullable: true),
                    MaxPerDay = table.Column<int>(type: "int", nullable: true),
                    AllergyClass = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: true),
                    MedicineId = table.Column<int>(type: "int", nullable: true),
                    ApprovedByName = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    ApprovedByStaffId = table.Column<int>(type: "int", nullable: true),
                    ApprovedOn = table.Column<DateOnly>(type: "date", nullable: false),
                    ValidFrom = table.Column<DateOnly>(type: "date", nullable: false),
                    ValidUntil = table.Column<DateOnly>(type: "date", nullable: false),
                    RevokedAt = table.Column<DateTime>(type: "datetime2", nullable: true),
                    RevokedBy = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: true),
                    RevokedReason = table.Column<string>(type: "nvarchar(300)", maxLength: 300, nullable: true),
                    CreatedBy = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: true),
                    UpdatedBy = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: true),
                    CreatedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    UpdatedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    RowVersion = table.Column<byte[]>(type: "rowversion", rowVersion: true, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_StandingOrders", x => x.Id);
                    table.CheckConstraint("CK_StandingOrders_Limits", "([MinIntervalMinutes] IS NULL OR [MinIntervalMinutes] BETWEEN 1 AND 1440) AND ([MaxPerDay] IS NULL OR [MaxPerDay] BETWEEN 1 AND 24)");
                    table.CheckConstraint("CK_StandingOrders_Revoked", "([RevokedAt] IS NULL AND [RevokedReason] IS NULL) OR ([RevokedAt] IS NOT NULL AND [RevokedReason] IS NOT NULL)");
                    table.CheckConstraint("CK_StandingOrders_Validity", "[ValidUntil] >= [ValidFrom]");
                    table.ForeignKey(
                        name: "FK_StandingOrders_ClinicMedicines_MedicineId",
                        column: x => x.MedicineId,
                        principalTable: "ClinicMedicines",
                        principalColumn: "Id");
                });

            migrationBuilder.CreateTable(
                name: "Activities",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    Name = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    NormalizedName = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    Description = table.Column<string>(type: "nvarchar(300)", maxLength: 300, nullable: false),
                    Category = table.Column<string>(type: "nvarchar(60)", maxLength: 60, nullable: true),
                    Icon = table.Column<string>(type: "nvarchar(40)", maxLength: 40, nullable: false),
                    Color = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    DepartmentId = table.Column<int>(type: "int", nullable: true),
                    Location = table.Column<string>(type: "nvarchar(120)", maxLength: 120, nullable: true),
                    IsActive = table.Column<bool>(type: "bit", nullable: false, defaultValue: true),
                    CreatedBy = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: true),
                    UpdatedBy = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: true),
                    CreatedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    UpdatedAt = table.Column<DateTime>(type: "datetime2", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Activities", x => x.Id);
                    table.ForeignKey(
                        name: "FK_Activities_Departments_DepartmentId",
                        column: x => x.DepartmentId,
                        principalTable: "Departments",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "DepartmentSubcategories",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    DepartmentId = table.Column<int>(type: "int", nullable: false),
                    ParentId = table.Column<int>(type: "int", nullable: true),
                    Name = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: false),
                    NormalizedName = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: false),
                    IsActive = table.Column<bool>(type: "bit", nullable: false, defaultValue: true),
                    SortOrder = table.Column<int>(type: "int", nullable: false),
                    CreatedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    UpdatedAt = table.Column<DateTime>(type: "datetime2", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_DepartmentSubcategories", x => x.Id);
                    table.ForeignKey(
                        name: "FK_DepartmentSubcategories_DepartmentSubcategories_ParentId",
                        column: x => x.ParentId,
                        principalTable: "DepartmentSubcategories",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_DepartmentSubcategories_Departments_DepartmentId",
                        column: x => x.DepartmentId,
                        principalTable: "Departments",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "DutySectionSchedules",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    DutySectionId = table.Column<int>(type: "int", nullable: false),
                    EffectiveFrom = table.Column<DateOnly>(type: "date", nullable: false),
                    StartTime = table.Column<TimeOnly>(type: "time", nullable: false),
                    EndTime = table.Column<TimeOnly>(type: "time", nullable: false),
                    DayMask = table.Column<int>(type: "int", nullable: false),
                    IsRequired = table.Column<bool>(type: "bit", nullable: false),
                    DepartmentId = table.Column<int>(type: "int", nullable: true),
                    CreatedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    CreatedBy = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_DutySectionSchedules", x => x.Id);
                    table.CheckConstraint("CK_DutySectionSchedules_Times", "[EndTime] > [StartTime]");
                    table.ForeignKey(
                        name: "FK_DutySectionSchedules_Departments_DepartmentId",
                        column: x => x.DepartmentId,
                        principalTable: "Departments",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_DutySectionSchedules_DutySections_DutySectionId",
                        column: x => x.DutySectionId,
                        principalTable: "DutySections",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "GuardianDuplicateProposals",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    GuardianAId = table.Column<int>(type: "int", nullable: false),
                    GuardianBId = table.Column<int>(type: "int", nullable: false),
                    Reasons = table.Column<string>(type: "nvarchar(300)", maxLength: 300, nullable: false),
                    Score = table.Column<int>(type: "int", nullable: false),
                    Status = table.Column<byte>(type: "tinyint", nullable: false),
                    DetectedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    DetectedBy = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: true),
                    ReviewedBy = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: true),
                    ReviewedAt = table.Column<DateTime>(type: "datetime2", nullable: true),
                    ReviewNote = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                    SurvivorGuardianId = table.Column<int>(type: "int", nullable: true),
                    MergeSummaryJson = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    RowVersion = table.Column<byte[]>(type: "rowversion", rowVersion: true, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_GuardianDuplicateProposals", x => x.Id);
                    table.CheckConstraint("CK_GuardianDuplicateProposals_Order", "[GuardianAId] < [GuardianBId]");
                    table.CheckConstraint("CK_GuardianDuplicateProposals_Status", "[Status] BETWEEN 1 AND 4");
                    table.ForeignKey(
                        name: "FK_GuardianDuplicateProposals_Guardians_GuardianAId",
                        column: x => x.GuardianAId,
                        principalTable: "Guardians",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_GuardianDuplicateProposals_Guardians_GuardianBId",
                        column: x => x.GuardianBId,
                        principalTable: "Guardians",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "GuardianLegalEvidence",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    GuardianId = table.Column<int>(type: "int", nullable: false),
                    Kind = table.Column<byte>(type: "tinyint", nullable: false),
                    Description = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: true),
                    IssuingAuthority = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: true),
                    CourtName = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: true),
                    CaseNumber = table.Column<string>(type: "nvarchar(80)", maxLength: 80, nullable: true),
                    IssuedOn = table.Column<DateOnly>(type: "date", nullable: true),
                    EffectiveFrom = table.Column<DateOnly>(type: "date", nullable: true),
                    ExpiresOn = table.Column<DateOnly>(type: "date", nullable: true),
                    Status = table.Column<byte>(type: "tinyint", nullable: false),
                    FileName = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: true),
                    Extension = table.Column<string>(type: "nvarchar(10)", maxLength: 10, nullable: true),
                    SizeBytes = table.Column<long>(type: "bigint", nullable: true),
                    StoredName = table.Column<string>(type: "nvarchar(32)", maxLength: 32, nullable: true),
                    Sha256 = table.Column<string>(type: "nvarchar(64)", maxLength: 64, nullable: true),
                    UploadedAt = table.Column<DateTime>(type: "datetime2", nullable: true),
                    UploadedBy = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: true),
                    ReviewedBy = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: true),
                    ReviewedAt = table.Column<DateTime>(type: "datetime2", nullable: true),
                    ReviewNote = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                    Notes = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                    CreatedBy = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: true),
                    UpdatedBy = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: true),
                    CreatedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    UpdatedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    RowVersion = table.Column<byte[]>(type: "rowversion", rowVersion: true, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_GuardianLegalEvidence", x => x.Id);
                    table.CheckConstraint("CK_GuardianLegalEvidence_Dates", "[ExpiresOn] IS NULL OR [EffectiveFrom] IS NULL OR [ExpiresOn] >= [EffectiveFrom]");
                    table.CheckConstraint("CK_GuardianLegalEvidence_Kind", "[Kind] BETWEEN 1 AND 5");
                    table.CheckConstraint("CK_GuardianLegalEvidence_Status", "[Status] BETWEEN 1 AND 5");
                    table.ForeignKey(
                        name: "FK_GuardianLegalEvidence_Guardians_GuardianId",
                        column: x => x.GuardianId,
                        principalTable: "Guardians",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "StaffMembers",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    FullName = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: false),
                    NormalizedName = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: false),
                    JobTitle = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true),
                    ContactNumber = table.Column<string>(type: "varchar(30)", unicode: false, maxLength: 30, nullable: true),
                    NormalizedContact = table.Column<string>(type: "varchar(30)", unicode: false, maxLength: 30, nullable: false, defaultValue: ""),
                    SecondaryContactNumber = table.Column<string>(type: "varchar(30)", unicode: false, maxLength: 30, nullable: true),
                    DateOfBirth = table.Column<DateOnly>(type: "date", nullable: true),
                    ContractStatus = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true),
                    DepartmentId = table.Column<int>(type: "int", nullable: true),
                    Subcategory = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: true),
                    Subject = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: true),
                    ContractStartDate = table.Column<DateOnly>(type: "date", nullable: true),
                    ContractEndDate = table.Column<DateOnly>(type: "date", nullable: true),
                    ProbationLength = table.Column<int>(type: "int", nullable: true),
                    ProbationUnit = table.Column<int>(type: "int", nullable: true),
                    ProbationStartDate = table.Column<DateOnly>(type: "date", nullable: true),
                    ProbationEndDate = table.Column<DateOnly>(type: "date", nullable: true),
                    EmploymentType = table.Column<int>(type: "int", nullable: true),
                    WorkingHoursType = table.Column<int>(type: "int", nullable: true),
                    WorkStart = table.Column<TimeOnly>(type: "time", nullable: true),
                    WorkEnd = table.Column<TimeOnly>(type: "time", nullable: true),
                    ArchivedAt = table.Column<DateTime>(type: "datetime2", nullable: true),
                    ArchiveReason = table.Column<string>(type: "nvarchar(300)", maxLength: 300, nullable: true),
                    CreatedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    UpdatedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    StaffType = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: false),
                    Position = table.Column<int>(type: "int", nullable: true),
                    CustomPositionId = table.Column<int>(type: "int", nullable: true),
                    Email = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: true),
                    AppointedOn = table.Column<DateOnly>(type: "date", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_StaffMembers", x => x.Id);
                    table.CheckConstraint("CK_StaffMembers_ContractDates", "[ContractEndDate] IS NULL OR [ContractStartDate] IS NULL OR [ContractEndDate] >= [ContractStartDate]");
                    table.CheckConstraint("CK_StaffMembers_ManagementHasNoDepartment", "[StaffType] <> 'Management' OR ([DepartmentId] IS NULL AND [Subcategory] IS NULL AND [Subject] IS NULL)");
                    table.CheckConstraint("CK_StaffMembers_OnePosition", "[Position] IS NULL OR [CustomPositionId] IS NULL");
                    table.CheckConstraint("CK_StaffMembers_Probation", "[ProbationLength] IS NULL OR ([ProbationLength] BETWEEN 0 AND 104 AND [ProbationUnit] IS NOT NULL)");
                    table.CheckConstraint("CK_StaffMembers_ProbationDates", "[ProbationEndDate] IS NULL OR ([ProbationStartDate] IS NOT NULL AND [ProbationEndDate] >= [ProbationStartDate])");
                    table.CheckConstraint("CK_StaffMembers_WorkHours", "[WorkStart] IS NULL OR [WorkEnd] IS NULL OR [WorkEnd] > [WorkStart]");
                    table.ForeignKey(
                        name: "FK_StaffMembers_Departments_DepartmentId",
                        column: x => x.DepartmentId,
                        principalTable: "Departments",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.SetNull);
                    table.ForeignKey(
                        name: "FK_StaffMembers_ManagementCustomPositions_CustomPositionId",
                        column: x => x.CustomPositionId,
                        principalTable: "ManagementCustomPositions",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "OrgUnits",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    SourceKey = table.Column<string>(type: "varchar(60)", unicode: false, maxLength: 60, nullable: true),
                    Name = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: false),
                    NormalizedName = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: false),
                    Description = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                    OrgTierId = table.Column<int>(type: "int", nullable: false),
                    ParentUnitId = table.Column<int>(type: "int", nullable: true),
                    SortOrder = table.Column<int>(type: "int", nullable: false),
                    IsActive = table.Column<bool>(type: "bit", nullable: false),
                    CreatedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    UpdatedAt = table.Column<DateTime>(type: "datetime2", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_OrgUnits", x => x.Id);
                    table.ForeignKey(
                        name: "FK_OrgUnits_OrgTiers_OrgTierId",
                        column: x => x.OrgTierId,
                        principalTable: "OrgTiers",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_OrgUnits_OrgUnits_ParentUnitId",
                        column: x => x.ParentUnitId,
                        principalTable: "OrgUnits",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "FloorAreas",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    FloorId = table.Column<int>(type: "int", nullable: false),
                    Kind = table.Column<int>(type: "int", nullable: false),
                    SchoolClassId = table.Column<int>(type: "int", nullable: true),
                    Name = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true),
                    NormalizedName = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true),
                    FacilityType = table.Column<int>(type: "int", nullable: true),
                    Description = table.Column<string>(type: "nvarchar(300)", maxLength: 300, nullable: true),
                    IsActive = table.Column<bool>(type: "bit", nullable: false),
                    SortOrder = table.Column<int>(type: "int", nullable: false),
                    CreatedBy = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: true),
                    UpdatedBy = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: true),
                    CreatedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    UpdatedAt = table.Column<DateTime>(type: "datetime2", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_FloorAreas", x => x.Id);
                    table.CheckConstraint("CK_FloorAreas_Kind", "([Kind] = 1 AND [SchoolClassId] IS NOT NULL AND [Name] IS NULL) OR ([Kind] = 2 AND [SchoolClassId] IS NULL AND [Name] IS NOT NULL)");
                    table.ForeignKey(
                        name: "FK_FloorAreas_Classes_SchoolClassId",
                        column: x => x.SchoolClassId,
                        principalTable: "Classes",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_FloorAreas_SchoolFloors_FloorId",
                        column: x => x.FloorId,
                        principalTable: "SchoolFloors",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "PtcClassSchedules",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    PtcEventId = table.Column<int>(type: "int", nullable: false),
                    SchoolClassId = table.Column<int>(type: "int", nullable: false),
                    EventDate = table.Column<DateOnly>(type: "date", nullable: false),
                    StartTime = table.Column<TimeOnly>(type: "time", nullable: false),
                    EndTime = table.Column<TimeOnly>(type: "time", nullable: false),
                    Status = table.Column<int>(type: "int", nullable: false),
                    Notes = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                    CreatedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    UpdatedAt = table.Column<DateTime>(type: "datetime2", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_PtcClassSchedules", x => x.Id);
                    table.CheckConstraint("CK_PtcClassSchedules_EndAfterStart", "[EndTime] > [StartTime]");
                    table.CheckConstraint("CK_PtcClassSchedules_Status", "[Status] BETWEEN 1 AND 3");
                    table.ForeignKey(
                        name: "FK_PtcClassSchedules_Classes_SchoolClassId",
                        column: x => x.SchoolClassId,
                        principalTable: "Classes",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_PtcClassSchedules_PtcEvents_PtcEventId",
                        column: x => x.PtcEventId,
                        principalTable: "PtcEvents",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "AttendanceExcuses",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    StudentId = table.Column<int>(type: "int", nullable: false),
                    FromDate = table.Column<DateOnly>(type: "date", nullable: false),
                    ToDate = table.Column<DateOnly>(type: "date", nullable: false),
                    ReasonCategory = table.Column<byte>(type: "tinyint", nullable: false),
                    SupportingReferenceType = table.Column<string>(type: "nvarchar(40)", maxLength: 40, nullable: false),
                    SupportingReferenceId = table.Column<int>(type: "int", nullable: false),
                    SupportingReferenceNumber = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    Status = table.Column<byte>(type: "tinyint", nullable: false),
                    CreatedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    CreatedBy = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: true),
                    CreatedByStaffId = table.Column<int>(type: "int", nullable: true),
                    DecidedAt = table.Column<DateTime>(type: "datetime2", nullable: true),
                    DecidedBy = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: true),
                    DecidedByStaffId = table.Column<int>(type: "int", nullable: true),
                    DecisionNote = table.Column<string>(type: "nvarchar(300)", maxLength: 300, nullable: true),
                    RevokedAt = table.Column<DateTime>(type: "datetime2", nullable: true),
                    RevokedBy = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: true),
                    RevokedReason = table.Column<string>(type: "nvarchar(300)", maxLength: 300, nullable: true),
                    RowVersion = table.Column<byte[]>(type: "rowversion", rowVersion: true, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_AttendanceExcuses", x => x.Id);
                    table.CheckConstraint("CK_AttendanceExcuses_Dates", "[ToDate] >= [FromDate]");
                    table.CheckConstraint("CK_AttendanceExcuses_Reason", "[ReasonCategory] BETWEEN 1 AND 3");
                    table.CheckConstraint("CK_AttendanceExcuses_Revoked", "[Status] <> 4 OR ([RevokedAt] IS NOT NULL AND [RevokedReason] IS NOT NULL)");
                    table.CheckConstraint("CK_AttendanceExcuses_Status", "[Status] BETWEEN 1 AND 4");
                    table.ForeignKey(
                        name: "FK_AttendanceExcuses_Students_StudentId",
                        column: x => x.StudentId,
                        principalTable: "Students",
                        principalColumn: "Id");
                });

            migrationBuilder.CreateTable(
                name: "BelongingsRecords",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    StudentId = table.Column<int>(type: "int", nullable: false),
                    SchoolClassId = table.Column<int>(type: "int", nullable: false),
                    AcademicQuarterId = table.Column<int>(type: "int", nullable: false),
                    Date = table.Column<DateOnly>(type: "date", nullable: false),
                    Jacket = table.Column<int>(type: "int", nullable: true),
                    SchoolBag = table.Column<int>(type: "int", nullable: true),
                    PencilCase = table.Column<int>(type: "int", nullable: true),
                    WaterFlask = table.Column<int>(type: "int", nullable: true),
                    LunchBox = table.Column<int>(type: "int", nullable: true),
                    Notes = table.Column<string>(type: "nvarchar(2000)", maxLength: 2000, nullable: true),
                    RecordedBy = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: true),
                    UpdatedBy = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: true),
                    CreatedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    UpdatedAt = table.Column<DateTime>(type: "datetime2", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_BelongingsRecords", x => x.Id);
                    table.CheckConstraint("CK_BelongingsRecords_Jacket", "[Jacket] IS NULL OR [Jacket] BETWEEN 1 AND 3");
                    table.CheckConstraint("CK_BelongingsRecords_LunchBox", "[LunchBox] IS NULL OR [LunchBox] BETWEEN 1 AND 3");
                    table.CheckConstraint("CK_BelongingsRecords_PencilCase", "[PencilCase] IS NULL OR [PencilCase] BETWEEN 1 AND 3");
                    table.CheckConstraint("CK_BelongingsRecords_SchoolBag", "[SchoolBag] IS NULL OR [SchoolBag] BETWEEN 1 AND 3");
                    table.CheckConstraint("CK_BelongingsRecords_WaterFlask", "[WaterFlask] IS NULL OR [WaterFlask] BETWEEN 1 AND 3");
                    table.ForeignKey(
                        name: "FK_BelongingsRecords_AcademicQuarters_AcademicQuarterId",
                        column: x => x.AcademicQuarterId,
                        principalTable: "AcademicQuarters",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_BelongingsRecords_Classes_SchoolClassId",
                        column: x => x.SchoolClassId,
                        principalTable: "Classes",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_BelongingsRecords_Students_StudentId",
                        column: x => x.StudentId,
                        principalTable: "Students",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "DismissalRequests",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    Number = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    StudentId = table.Column<int>(type: "int", nullable: false),
                    SchoolClassId = table.Column<int>(type: "int", nullable: false),
                    Kind = table.Column<byte>(type: "tinyint", nullable: false),
                    Date = table.Column<DateOnly>(type: "date", nullable: false),
                    ValidUntil = table.Column<DateOnly>(type: "date", nullable: true),
                    RequestedTime = table.Column<TimeOnly>(type: "time", nullable: true),
                    Reason = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: false),
                    Channel = table.Column<byte>(type: "tinyint", nullable: false),
                    RequestedByGuardianId = table.Column<int>(type: "int", nullable: true),
                    RequestedByName = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: true),
                    PickupGuardianId = table.Column<int>(type: "int", nullable: true),
                    PickupName = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: true),
                    PickupRelation = table.Column<string>(type: "nvarchar(60)", maxLength: 60, nullable: true),
                    PickupPhone = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: true),
                    PickupIdNumber = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: true),
                    Status = table.Column<byte>(type: "tinyint", nullable: false),
                    DecidedAt = table.Column<DateTime>(type: "datetime2", nullable: true),
                    DecidedBy = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: true),
                    DecidedByStaffId = table.Column<int>(type: "int", nullable: true),
                    DecisionNote = table.Column<string>(type: "nvarchar(300)", maxLength: 300, nullable: true),
                    ReleasedAt = table.Column<DateTime>(type: "datetime2", nullable: true),
                    ReleasedBy = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: true),
                    ReleasedByStaffId = table.Column<int>(type: "int", nullable: true),
                    ReleasedToName = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: true),
                    ReleasedToRelation = table.Column<string>(type: "nvarchar(60)", maxLength: 60, nullable: true),
                    ReleasedToGuardianId = table.Column<int>(type: "int", nullable: true),
                    IdentityVerified = table.Column<bool>(type: "bit", nullable: false),
                    VerificationMethod = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true),
                    ReleasedToIdNumber = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: true),
                    ReleaseNote = table.Column<string>(type: "nvarchar(300)", maxLength: 300, nullable: true),
                    CreatedBy = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: true),
                    CreatedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    UpdatedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    RowVersion = table.Column<byte[]>(type: "rowversion", rowVersion: true, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_DismissalRequests", x => x.Id);
                    table.CheckConstraint("CK_DismissalRequests_Release", "[Status] <> 4 OR ([ReleasedAt] IS NOT NULL AND [ReleasedToName] IS NOT NULL)");
                    table.CheckConstraint("CK_DismissalRequests_Status", "[Status] BETWEEN 1 AND 5");
                    table.ForeignKey(
                        name: "FK_DismissalRequests_Classes_SchoolClassId",
                        column: x => x.SchoolClassId,
                        principalTable: "Classes",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_DismissalRequests_Guardians_PickupGuardianId",
                        column: x => x.PickupGuardianId,
                        principalTable: "Guardians",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_DismissalRequests_Guardians_RequestedByGuardianId",
                        column: x => x.RequestedByGuardianId,
                        principalTable: "Guardians",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_DismissalRequests_Students_StudentId",
                        column: x => x.StudentId,
                        principalTable: "Students",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "GuardianConsents",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    StudentId = table.Column<int>(type: "int", nullable: false),
                    GuardianId = table.Column<int>(type: "int", nullable: false),
                    Purpose = table.Column<byte>(type: "tinyint", nullable: false),
                    Status = table.Column<byte>(type: "tinyint", nullable: false),
                    WordingVersion = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: false),
                    WordingText = table.Column<string>(type: "nvarchar(2000)", maxLength: 2000, nullable: true),
                    AnsweredOn = table.Column<DateOnly>(type: "date", nullable: true),
                    Method = table.Column<byte>(type: "tinyint", nullable: true),
                    Notes = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                    FileName = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: true),
                    Extension = table.Column<string>(type: "nvarchar(10)", maxLength: 10, nullable: true),
                    SizeBytes = table.Column<long>(type: "bigint", nullable: true),
                    StoredName = table.Column<string>(type: "nvarchar(32)", maxLength: 32, nullable: true),
                    Sha256 = table.Column<string>(type: "nvarchar(64)", maxLength: 64, nullable: true),
                    RecordedBy = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: true),
                    RecordedByStaffId = table.Column<int>(type: "int", nullable: true),
                    RevokedOn = table.Column<DateOnly>(type: "date", nullable: true),
                    RevokedAt = table.Column<DateTime>(type: "datetime2", nullable: true),
                    RevokedBy = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: true),
                    RevocationReason = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                    SupersededAt = table.Column<DateTime>(type: "datetime2", nullable: true),
                    SupersededById = table.Column<int>(type: "int", nullable: true),
                    ValidFrom = table.Column<DateOnly>(type: "date", nullable: true),
                    ValidUntil = table.Column<DateOnly>(type: "date", nullable: true),
                    Scope = table.Column<string>(type: "nvarchar(300)", maxLength: 300, nullable: true),
                    CreatedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    UpdatedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    RowVersion = table.Column<byte[]>(type: "rowversion", rowVersion: true, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_GuardianConsents", x => x.Id);
                    table.CheckConstraint("CK_GuardianConsents_Answered", "[Status] = 1 OR [AnsweredOn] IS NOT NULL");
                    table.CheckConstraint("CK_GuardianConsents_Method", "[Method] IS NULL OR [Method] BETWEEN 1 AND 4");
                    table.CheckConstraint("CK_GuardianConsents_Purpose", "[Purpose] BETWEEN 1 AND 8");
                    table.CheckConstraint("CK_GuardianConsents_Revoked", "[Status] <> 4 OR ([RevokedAt] IS NOT NULL AND [RevocationReason] IS NOT NULL)");
                    table.CheckConstraint("CK_GuardianConsents_Scope", "[Scope] IS NULL OR ([Scope] <> N'' AND [Scope] COLLATE Latin1_General_BIN2 NOT LIKE '%[^A-Za-z;]%' AND [Scope] NOT LIKE ';%' AND [Scope] NOT LIKE '%;' AND [Scope] NOT LIKE '%;;%')");
                    table.CheckConstraint("CK_GuardianConsents_ScopePurpose", "[Scope] IS NULL OR [Purpose] = 6");
                    table.CheckConstraint("CK_GuardianConsents_Status", "[Status] BETWEEN 1 AND 4");
                    table.CheckConstraint("CK_GuardianConsents_Validity", "[ValidUntil] IS NULL OR [ValidFrom] IS NULL OR [ValidFrom] <= [ValidUntil]");
                    table.ForeignKey(
                        name: "FK_GuardianConsents_Guardians_GuardianId",
                        column: x => x.GuardianId,
                        principalTable: "Guardians",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_GuardianConsents_Students_StudentId",
                        column: x => x.StudentId,
                        principalTable: "Students",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "HealthConditions",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    RecordKey = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    StudentId = table.Column<int>(type: "int", nullable: false),
                    Category = table.Column<byte>(type: "tinyint", nullable: false),
                    Name = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    AllergenType = table.Column<byte>(type: "tinyint", nullable: true),
                    AllergyClass = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: true),
                    Reaction = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    Severity = table.Column<byte>(type: "tinyint", nullable: false),
                    RequiresEpinephrine = table.Column<bool>(type: "bit", nullable: false),
                    EpinephrineLocation = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true),
                    ClinicalDetail = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    StaffNotice = table.Column<string>(type: "nvarchar(120)", maxLength: 120, nullable: true),
                    StaffAction = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: true),
                    ShareWithStaff = table.Column<bool>(type: "bit", nullable: false),
                    ShareApprovedByStaffId = table.Column<int>(type: "int", nullable: true),
                    ShareApprovedBy = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: true),
                    ShareApprovedAt = table.Column<DateTime>(type: "datetime2", nullable: true),
                    Active = table.Column<bool>(type: "bit", nullable: false),
                    DiagnosedOn = table.Column<DateOnly>(type: "date", nullable: true),
                    Source = table.Column<byte>(type: "tinyint", nullable: false),
                    EndedAt = table.Column<DateTime>(type: "datetime2", nullable: true),
                    EndedReason = table.Column<string>(type: "nvarchar(300)", maxLength: 300, nullable: true),
                    EndedBy = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: true),
                    CreatedBy = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: true),
                    UpdatedBy = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: true),
                    CreatedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    UpdatedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    RowVersion = table.Column<byte[]>(type: "rowversion", rowVersion: true, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_HealthConditions", x => x.Id);
                    table.CheckConstraint("CK_HealthConditions_AllergenType", "[AllergenType] IS NULL OR [AllergenType] IN (1, 2, 3, 4, 5, 99)");
                    table.CheckConstraint("CK_HealthConditions_Category", "[Category] IN (1, 2, 3, 4, 99)");
                    table.CheckConstraint("CK_HealthConditions_Ended", "([Active] = 1 AND [EndedAt] IS NULL) OR ([Active] = 0 AND [EndedAt] IS NOT NULL)");
                    table.CheckConstraint("CK_HealthConditions_Severity", "[Severity] BETWEEN 1 AND 4");
                    table.CheckConstraint("CK_HealthConditions_ShareApproved", "[ShareApprovedAt] IS NULL OR ([ShareWithStaff] = 1 AND [StaffNotice] IS NOT NULL AND [ShareApprovedBy] IS NOT NULL)");
                    table.CheckConstraint("CK_HealthConditions_Source", "[Source] IN (1, 2, 3, 99)");
                    table.ForeignKey(
                        name: "FK_HealthConditions_Students_StudentId",
                        column: x => x.StudentId,
                        principalTable: "Students",
                        principalColumn: "Id");
                });

            migrationBuilder.CreateTable(
                name: "IssuedCertificates",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    SerialNumber = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: false),
                    Type = table.Column<byte>(type: "tinyint", nullable: false),
                    StudentId = table.Column<int>(type: "int", nullable: false),
                    AddressedTo = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: true),
                    Purpose = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: true),
                    SnapshotJson = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    IssuedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    IssuedBy = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: true),
                    IssuedByStaffId = table.Column<int>(type: "int", nullable: true),
                    ReprintCount = table.Column<int>(type: "int", nullable: false),
                    VoidedAt = table.Column<DateTime>(type: "datetime2", nullable: true),
                    VoidedBy = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: true),
                    VoidReason = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_IssuedCertificates", x => x.Id);
                    table.ForeignKey(
                        name: "FK_IssuedCertificates_Students_StudentId",
                        column: x => x.StudentId,
                        principalTable: "Students",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "StudentHealthProfiles",
                columns: table => new
                {
                    StudentId = table.Column<int>(type: "int", nullable: false),
                    BloodGroup = table.Column<byte>(type: "tinyint", nullable: true),
                    Rh = table.Column<byte>(type: "tinyint", nullable: true),
                    FamilyDoctorName = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true),
                    FamilyDoctorPhone = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: true),
                    InsuranceType = table.Column<byte>(type: "tinyint", nullable: true),
                    InsuranceProvider = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true),
                    InsuranceNumber = table.Column<string>(type: "nvarchar(60)", maxLength: 60, nullable: true),
                    DietaryNotes = table.Column<string>(type: "nvarchar(300)", maxLength: 300, nullable: true),
                    RegularMedicationsNote = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    HistoryNote = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    LastReviewedAt = table.Column<DateTime>(type: "datetime2", nullable: true),
                    LastReviewedByStaffId = table.Column<int>(type: "int", nullable: true),
                    LastReviewedBy = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: true),
                    ArchivedAt = table.Column<DateTime>(type: "datetime2", nullable: true),
                    ArchivedBy = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: true),
                    CreatedBy = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: true),
                    UpdatedBy = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: true),
                    CreatedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    UpdatedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    RowVersion = table.Column<byte[]>(type: "rowversion", rowVersion: true, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_StudentHealthProfiles", x => x.StudentId);
                    table.CheckConstraint("CK_StudentHealthProfiles_BloodGroup", "[BloodGroup] IS NULL OR [BloodGroup] IN (1, 2, 3, 4, 9)");
                    table.CheckConstraint("CK_StudentHealthProfiles_Insurance", "[InsuranceType] IS NULL OR [InsuranceType] IN (1, 2, 3, 4, 9)");
                    table.CheckConstraint("CK_StudentHealthProfiles_Rh", "[Rh] IS NULL OR [Rh] IN (1, 2, 9)");
                    table.ForeignKey(
                        name: "FK_StudentHealthProfiles_Students_StudentId",
                        column: x => x.StudentId,
                        principalTable: "Students",
                        principalColumn: "Id");
                });

            migrationBuilder.CreateTable(
                name: "StudentProfileChanges",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    StudentId = table.Column<int>(type: "int", nullable: false),
                    Field = table.Column<byte>(type: "tinyint", nullable: false),
                    OldValue = table.Column<string>(type: "nvarchar(300)", maxLength: 300, nullable: true),
                    NewValue = table.Column<string>(type: "nvarchar(300)", maxLength: 300, nullable: true),
                    Source = table.Column<byte>(type: "tinyint", nullable: false),
                    ChangedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    ActorUserId = table.Column<string>(type: "nvarchar(450)", maxLength: 450, nullable: true),
                    ActorName = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: true),
                    IpAddress = table.Column<string>(type: "nvarchar(64)", maxLength: 64, nullable: true),
                    ReviewedAt = table.Column<DateTime>(type: "datetime2", nullable: true),
                    ReviewedBy = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_StudentProfileChanges", x => x.Id);
                    table.CheckConstraint("CK_StudentProfileChanges_Field", "[Field] BETWEEN 1 AND 2");
                    table.CheckConstraint("CK_StudentProfileChanges_Source", "[Source] BETWEEN 1 AND 2");
                    table.ForeignKey(
                        name: "FK_StudentProfileChanges_Students_StudentId",
                        column: x => x.StudentId,
                        principalTable: "Students",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "StudentRegistrations",
                columns: table => new
                {
                    StudentId = table.Column<int>(type: "int", nullable: false),
                    FullNameAr = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: true),
                    NationalId = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: true),
                    PassportNumber = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: true),
                    Nationality = table.Column<string>(type: "nvarchar(60)", maxLength: 60, nullable: true),
                    Gender = table.Column<byte>(type: "tinyint", nullable: true),
                    PlaceOfBirth = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true),
                    PreviousSchool = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: true),
                    AdmissionDate = table.Column<DateOnly>(type: "date", nullable: true),
                    Notes = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                    UpdatedBy = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: true),
                    CreatedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    UpdatedAt = table.Column<DateTime>(type: "datetime2", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_StudentRegistrations", x => x.StudentId);
                    table.CheckConstraint("CK_StudentRegistrations_Gender", "[Gender] IS NULL OR [Gender] IN (1, 2)");
                    table.ForeignKey(
                        name: "FK_StudentRegistrations_Students_StudentId",
                        column: x => x.StudentId,
                        principalTable: "Students",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "StudentStatusChanges",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    StudentId = table.Column<int>(type: "int", nullable: false),
                    Status = table.Column<byte>(type: "tinyint", nullable: false),
                    EffectiveFrom = table.Column<DateOnly>(type: "date", nullable: false),
                    Reason = table.Column<string>(type: "nvarchar(300)", maxLength: 300, nullable: true),
                    ChangedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    ChangedBy = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: true),
                    ActorUserId = table.Column<string>(type: "nvarchar(450)", maxLength: 450, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_StudentStatusChanges", x => x.Id);
                    table.CheckConstraint("CK_StudentStatusChanges_Status", "[Status] BETWEEN 1 AND 5");
                    table.ForeignKey(
                        name: "FK_StudentStatusChanges_Students_StudentId",
                        column: x => x.StudentId,
                        principalTable: "Students",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "StudentTransferHistories",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    StudentId = table.Column<int>(type: "int", nullable: false),
                    FromClassId = table.Column<int>(type: "int", nullable: false),
                    ToClassId = table.Column<int>(type: "int", nullable: false),
                    TransferredAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    TransferredBy = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_StudentTransferHistories", x => x.Id);
                    table.ForeignKey(
                        name: "FK_StudentTransferHistories_Classes_FromClassId",
                        column: x => x.FromClassId,
                        principalTable: "Classes",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_StudentTransferHistories_Classes_ToClassId",
                        column: x => x.ToClassId,
                        principalTable: "Classes",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_StudentTransferHistories_Students_StudentId",
                        column: x => x.StudentId,
                        principalTable: "Students",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "StudentWithdrawals",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    Number = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    StudentId = table.Column<int>(type: "int", nullable: false),
                    Type = table.Column<byte>(type: "tinyint", nullable: false),
                    Reason = table.Column<string>(type: "nvarchar(1000)", maxLength: 1000, nullable: false),
                    DestinationSchool = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: true),
                    RequestedByGuardianId = table.Column<int>(type: "int", nullable: true),
                    RequestedByName = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: true),
                    RequestedOn = table.Column<DateOnly>(type: "date", nullable: false),
                    EffectiveDate = table.Column<DateOnly>(type: "date", nullable: false),
                    Status = table.Column<byte>(type: "tinyint", nullable: false),
                    DecidedAt = table.Column<DateTime>(type: "datetime2", nullable: true),
                    DecidedBy = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: true),
                    DecisionNote = table.Column<string>(type: "nvarchar(1000)", maxLength: 1000, nullable: true),
                    CompletedAt = table.Column<DateTime>(type: "datetime2", nullable: true),
                    CompletedBy = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: true),
                    Notes = table.Column<string>(type: "nvarchar(1000)", maxLength: 1000, nullable: true),
                    CreatedBy = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: true),
                    CreatedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    UpdatedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    RowVersion = table.Column<byte[]>(type: "rowversion", rowVersion: true, nullable: false),
                    RequesterAuthority = table.Column<byte>(type: "tinyint", nullable: true),
                    AuthorityOverrideReason = table.Column<string>(type: "nvarchar(1000)", maxLength: 1000, nullable: true),
                    AuthorityOverrideBy = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: true),
                    AuthorityOverrideAt = table.Column<DateTime>(type: "datetime2", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_StudentWithdrawals", x => x.Id);
                    table.CheckConstraint("CK_StudentWithdrawals_AuthorityOverride", "[AuthorityOverrideAt] IS NULL OR [AuthorityOverrideReason] IS NOT NULL");
                    table.CheckConstraint("CK_StudentWithdrawals_Status", "[Status] BETWEEN 1 AND 6");
                    table.ForeignKey(
                        name: "FK_StudentWithdrawals_Guardians_RequestedByGuardianId",
                        column: x => x.RequestedByGuardianId,
                        principalTable: "Guardians",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_StudentWithdrawals_Students_StudentId",
                        column: x => x.StudentId,
                        principalTable: "Students",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "ActivityClasses",
                columns: table => new
                {
                    SchoolActivityId = table.Column<int>(type: "int", nullable: false),
                    SchoolClassId = table.Column<int>(type: "int", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ActivityClasses", x => new { x.SchoolActivityId, x.SchoolClassId });
                    table.ForeignKey(
                        name: "FK_ActivityClasses_Activities_SchoolActivityId",
                        column: x => x.SchoolActivityId,
                        principalTable: "Activities",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_ActivityClasses_Classes_SchoolClassId",
                        column: x => x.SchoolClassId,
                        principalTable: "Classes",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "ActivityHistory",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    SchoolActivityId = table.Column<int>(type: "int", nullable: false),
                    Action = table.Column<string>(type: "nvarchar(80)", maxLength: 80, nullable: false),
                    Details = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                    At = table.Column<DateTime>(type: "datetime2", nullable: false),
                    By = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ActivityHistory", x => x.Id);
                    table.ForeignKey(
                        name: "FK_ActivityHistory_Activities_SchoolActivityId",
                        column: x => x.SchoolActivityId,
                        principalTable: "Activities",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "ActivitySchedule",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    SchoolActivityId = table.Column<int>(type: "int", nullable: false),
                    Day = table.Column<int>(type: "int", nullable: false),
                    StartTime = table.Column<TimeOnly>(type: "time", nullable: false),
                    EndTime = table.Column<TimeOnly>(type: "time", nullable: false),
                    Location = table.Column<string>(type: "nvarchar(120)", maxLength: 120, nullable: true),
                    Notes = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ActivitySchedule", x => x.Id);
                    table.CheckConstraint("CK_ActivitySchedule_Day", "[Day] BETWEEN 0 AND 6");
                    table.CheckConstraint("CK_ActivitySchedule_Times", "[EndTime] > [StartTime]");
                    table.ForeignKey(
                        name: "FK_ActivitySchedule_Activities_SchoolActivityId",
                        column: x => x.SchoolActivityId,
                        principalTable: "Activities",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "GuardianLegalEvidenceStudents",
                columns: table => new
                {
                    EvidenceId = table.Column<int>(type: "int", nullable: false),
                    StudentId = table.Column<int>(type: "int", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_GuardianLegalEvidenceStudents", x => new { x.EvidenceId, x.StudentId });
                    table.ForeignKey(
                        name: "FK_GuardianLegalEvidenceStudents_GuardianLegalEvidence_EvidenceId",
                        column: x => x.EvidenceId,
                        principalTable: "GuardianLegalEvidence",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_GuardianLegalEvidenceStudents_Students_StudentId",
                        column: x => x.StudentId,
                        principalTable: "Students",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "StudentGuardians",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    StudentId = table.Column<int>(type: "int", nullable: false),
                    GuardianId = table.Column<int>(type: "int", nullable: false),
                    Relationship = table.Column<byte>(type: "tinyint", nullable: false),
                    RelationshipOther = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: true),
                    IsPrimary = table.Column<bool>(type: "bit", nullable: false),
                    HasLegalCustody = table.Column<bool>(type: "bit", nullable: false),
                    CanPickUp = table.Column<bool>(type: "bit", nullable: false),
                    PickupRestricted = table.Column<bool>(type: "bit", nullable: false),
                    PickupRestrictionNote = table.Column<string>(type: "nvarchar(300)", maxLength: 300, nullable: true),
                    IsEmergencyContact = table.Column<bool>(type: "bit", nullable: false),
                    EmergencyOrder = table.Column<int>(type: "int", nullable: true),
                    LivesWithStudent = table.Column<bool>(type: "bit", nullable: false),
                    EndedAt = table.Column<DateTime>(type: "datetime2", nullable: true),
                    EndedBy = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: true),
                    EndedReason = table.Column<string>(type: "nvarchar(300)", maxLength: 300, nullable: true),
                    IsLegalGuardian = table.Column<bool>(type: "bit", nullable: true),
                    HasEducationalGuardianship = table.Column<bool>(type: "bit", nullable: false),
                    EducationalGuardianshipReviewOn = table.Column<DateOnly>(type: "date", nullable: true),
                    PickupRestrictionValidUntil = table.Column<DateOnly>(type: "date", nullable: true),
                    EducationalGuardianshipBasis = table.Column<byte>(type: "tinyint", nullable: true),
                    EducationalGuardianshipEvidenceId = table.Column<int>(type: "int", nullable: true),
                    EducationalGuardianshipDecidedBy = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: true),
                    EducationalGuardianshipDecidedAt = table.Column<DateTime>(type: "datetime2", nullable: true),
                    EducationalGuardianshipNote = table.Column<string>(type: "nvarchar(300)", maxLength: 300, nullable: true),
                    CreatedBy = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: true),
                    UpdatedBy = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: true),
                    CreatedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    UpdatedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    RowVersion = table.Column<byte[]>(type: "rowversion", rowVersion: true, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_StudentGuardians", x => x.Id);
                    table.CheckConstraint("CK_StudentGuardians_EducationalBasis", "[EducationalGuardianshipBasis] IS NULL OR ([EducationalGuardianshipBasis] = 1 AND [EducationalGuardianshipEvidenceId] IS NOT NULL) OR ([EducationalGuardianshipBasis] = 2 AND [EducationalGuardianshipNote] IS NOT NULL)");
                    table.CheckConstraint("CK_StudentGuardians_Relationship", "[Relationship] BETWEEN 1 AND 7");
                    table.ForeignKey(
                        name: "FK_StudentGuardians_GuardianLegalEvidence_EducationalGuardianshipEvidenceId",
                        column: x => x.EducationalGuardianshipEvidenceId,
                        principalTable: "GuardianLegalEvidence",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_StudentGuardians_Guardians_GuardianId",
                        column: x => x.GuardianId,
                        principalTable: "Guardians",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_StudentGuardians_Students_StudentId",
                        column: x => x.StudentId,
                        principalTable: "Students",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "ActivityStaff",
                columns: table => new
                {
                    SchoolActivityId = table.Column<int>(type: "int", nullable: false),
                    StaffMemberId = table.Column<int>(type: "int", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ActivityStaff", x => new { x.SchoolActivityId, x.StaffMemberId });
                    table.ForeignKey(
                        name: "FK_ActivityStaff_Activities_SchoolActivityId",
                        column: x => x.SchoolActivityId,
                        principalTable: "Activities",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_ActivityStaff_StaffMembers_StaffMemberId",
                        column: x => x.StaffMemberId,
                        principalTable: "StaffMembers",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "AdmissionApplications",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    Number = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    AcademicYearId = table.Column<int>(type: "int", nullable: false),
                    AdmissionPeriodId = table.Column<int>(type: "int", nullable: true),
                    TargetGrade = table.Column<string>(type: "nvarchar(10)", maxLength: 10, nullable: false),
                    Status = table.Column<byte>(type: "tinyint", nullable: false),
                    Source = table.Column<byte>(type: "tinyint", nullable: false),
                    ApplicantName = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: false),
                    ApplicantNameAr = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: true),
                    BirthDate = table.Column<DateOnly>(type: "date", nullable: true),
                    Gender = table.Column<byte>(type: "tinyint", nullable: true),
                    Nationality = table.Column<string>(type: "nvarchar(60)", maxLength: 60, nullable: true),
                    NationalId = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: true),
                    PreviousSchool = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: true),
                    PreviousGrade = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: true),
                    Guardian1Name = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: false),
                    Guardian1Relationship = table.Column<byte>(type: "tinyint", nullable: false),
                    Guardian1Phone = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: false),
                    Guardian1NormalizedPhone = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: false),
                    Guardian1Email = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: true),
                    Guardian2Name = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: true),
                    Guardian2Relationship = table.Column<byte>(type: "tinyint", nullable: true),
                    Guardian2Phone = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: true),
                    Guardian2Email = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: true),
                    InquiryDate = table.Column<DateOnly>(type: "date", nullable: false),
                    AppliedOn = table.Column<DateOnly>(type: "date", nullable: true),
                    AssessmentAt = table.Column<DateTime>(type: "datetime2", nullable: true),
                    AssessorStaffId = table.Column<int>(type: "int", nullable: true),
                    AssessmentResult = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true),
                    AssessmentNotes = table.Column<string>(type: "nvarchar(2000)", maxLength: 2000, nullable: true),
                    DecisionAt = table.Column<DateTime>(type: "datetime2", nullable: true),
                    DecidedBy = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: true),
                    DecisionNote = table.Column<string>(type: "nvarchar(2000)", maxLength: 2000, nullable: true),
                    WaitlistRank = table.Column<int>(type: "int", nullable: true),
                    OfferExpiresOn = table.Column<DateOnly>(type: "date", nullable: true),
                    PlacedClassId = table.Column<int>(type: "int", nullable: true),
                    StudentId = table.Column<int>(type: "int", nullable: true),
                    EnrolledAt = table.Column<DateTime>(type: "datetime2", nullable: true),
                    Notes = table.Column<string>(type: "nvarchar(2000)", maxLength: 2000, nullable: true),
                    CreatedBy = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: true),
                    CreatedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    UpdatedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    RowVersion = table.Column<byte[]>(type: "rowversion", rowVersion: true, nullable: false),
                    AgeOverrideAt = table.Column<DateTime>(type: "datetime2", nullable: true),
                    AgeOverrideBy = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: true),
                    AgeOverrideByStaffId = table.Column<int>(type: "int", nullable: true),
                    AgeOverrideReason = table.Column<string>(type: "nvarchar(2000)", maxLength: 2000, nullable: true),
                    AgeOverrideOutcome = table.Column<string>(type: "nvarchar(300)", maxLength: 300, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_AdmissionApplications", x => x.Id);
                    table.CheckConstraint("CK_AdmissionApplications_AgeOverride", "[AgeOverrideAt] IS NULL OR [AgeOverrideReason] IS NOT NULL");
                    table.CheckConstraint("CK_AdmissionApplications_Enrolled", "[Status] <> 8 OR [StudentId] IS NOT NULL");
                    table.CheckConstraint("CK_AdmissionApplications_Status", "[Status] BETWEEN 1 AND 12");
                    table.ForeignKey(
                        name: "FK_AdmissionApplications_AcademicYears_AcademicYearId",
                        column: x => x.AcademicYearId,
                        principalTable: "AcademicYears",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_AdmissionApplications_AdmissionPeriods_AdmissionPeriodId",
                        column: x => x.AdmissionPeriodId,
                        principalTable: "AdmissionPeriods",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_AdmissionApplications_Classes_PlacedClassId",
                        column: x => x.PlacedClassId,
                        principalTable: "Classes",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_AdmissionApplications_StaffMembers_AssessorStaffId",
                        column: x => x.AssessorStaffId,
                        principalTable: "StaffMembers",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_AdmissionApplications_Students_StudentId",
                        column: x => x.StudentId,
                        principalTable: "Students",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "AspNetUsers",
                columns: table => new
                {
                    Id = table.Column<string>(type: "nvarchar(450)", nullable: false),
                    StaffMemberId = table.Column<int>(type: "int", nullable: true),
                    StudentId = table.Column<int>(type: "int", nullable: true),
                    DisplayName = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: false),
                    IsDisabled = table.Column<bool>(type: "bit", nullable: false),
                    CreatedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    CreatedBy = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: true),
                    LastLoginAt = table.Column<DateTime>(type: "datetime2", nullable: true),
                    UserName = table.Column<string>(type: "nvarchar(256)", maxLength: 256, nullable: true),
                    NormalizedUserName = table.Column<string>(type: "nvarchar(256)", maxLength: 256, nullable: true),
                    Email = table.Column<string>(type: "nvarchar(256)", maxLength: 256, nullable: true),
                    NormalizedEmail = table.Column<string>(type: "nvarchar(256)", maxLength: 256, nullable: true),
                    EmailConfirmed = table.Column<bool>(type: "bit", nullable: false),
                    PasswordHash = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    SecurityStamp = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    ConcurrencyStamp = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    PhoneNumber = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    PhoneNumberConfirmed = table.Column<bool>(type: "bit", nullable: false),
                    TwoFactorEnabled = table.Column<bool>(type: "bit", nullable: false),
                    LockoutEnd = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true),
                    LockoutEnabled = table.Column<bool>(type: "bit", nullable: false),
                    AccessFailedCount = table.Column<int>(type: "int", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_AspNetUsers", x => x.Id);
                    table.CheckConstraint("CK_AspNetUsers_OnePerson", "[StaffMemberId] IS NULL OR [StudentId] IS NULL");
                    table.ForeignKey(
                        name: "FK_AspNetUsers_StaffMembers_StaffMemberId",
                        column: x => x.StaffMemberId,
                        principalTable: "StaffMembers",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_AspNetUsers_Students_StudentId",
                        column: x => x.StudentId,
                        principalTable: "Students",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "ClassTeachingAssignments",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    SchoolClassId = table.Column<int>(type: "int", nullable: false),
                    StaffMemberId = table.Column<int>(type: "int", nullable: false),
                    AcademicYearId = table.Column<int>(type: "int", nullable: false),
                    Role = table.Column<int>(type: "int", nullable: false),
                    IsActive = table.Column<bool>(type: "bit", nullable: false, defaultValue: true),
                    AssignedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    AssignedBy = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: true),
                    EndedAt = table.Column<DateTime>(type: "datetime2", nullable: true),
                    EndedBy = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: true),
                    EndReason = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: true),
                    CreatedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    UpdatedAt = table.Column<DateTime>(type: "datetime2", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ClassTeachingAssignments", x => x.Id);
                    table.CheckConstraint("CK_ClassTeachingAssignments_Ended", "([IsActive] = 1 AND [EndedAt] IS NULL) OR ([IsActive] = 0 AND [EndedAt] IS NOT NULL)");
                    table.CheckConstraint("CK_ClassTeachingAssignments_Role", "[Role] IN (1, 2)");
                    table.ForeignKey(
                        name: "FK_ClassTeachingAssignments_AcademicYears_AcademicYearId",
                        column: x => x.AcademicYearId,
                        principalTable: "AcademicYears",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_ClassTeachingAssignments_Classes_SchoolClassId",
                        column: x => x.SchoolClassId,
                        principalTable: "Classes",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_ClassTeachingAssignments_StaffMembers_StaffMemberId",
                        column: x => x.StaffMemberId,
                        principalTable: "StaffMembers",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "ClassTeachingHistory",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    SchoolClassId = table.Column<int>(type: "int", nullable: false),
                    AcademicYearId = table.Column<int>(type: "int", nullable: false),
                    StaffMemberId = table.Column<int>(type: "int", nullable: false),
                    Operation = table.Column<int>(type: "int", nullable: false),
                    PreviousRole = table.Column<int>(type: "int", nullable: true),
                    NewRole = table.Column<int>(type: "int", nullable: true),
                    Details = table.Column<string>(type: "nvarchar(300)", maxLength: 300, nullable: true),
                    At = table.Column<DateTime>(type: "datetime2", nullable: false),
                    By = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ClassTeachingHistory", x => x.Id);
                    table.CheckConstraint("CK_ClassTeachingHistory_NewRole", "[NewRole] IS NULL OR [NewRole] IN (1, 2)");
                    table.CheckConstraint("CK_ClassTeachingHistory_PreviousRole", "[PreviousRole] IS NULL OR [PreviousRole] IN (1, 2)");
                    table.ForeignKey(
                        name: "FK_ClassTeachingHistory_AcademicYears_AcademicYearId",
                        column: x => x.AcademicYearId,
                        principalTable: "AcademicYears",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_ClassTeachingHistory_Classes_SchoolClassId",
                        column: x => x.SchoolClassId,
                        principalTable: "Classes",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_ClassTeachingHistory_StaffMembers_StaffMemberId",
                        column: x => x.StaffMemberId,
                        principalTable: "StaffMembers",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "ClinicStaffProfiles",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    StaffMemberId = table.Column<int>(type: "int", nullable: false),
                    Role = table.Column<byte>(type: "tinyint", nullable: false),
                    Qualification = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: true),
                    Specialty = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: true),
                    LicenseNumber = table.Column<string>(type: "nvarchar(60)", maxLength: 60, nullable: true),
                    LicenseIssuer = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: true),
                    LicenseExpiresOn = table.Column<DateOnly>(type: "date", nullable: true),
                    Verification = table.Column<byte>(type: "tinyint", nullable: false),
                    VerifiedAt = table.Column<DateTime>(type: "datetime2", nullable: true),
                    VerifiedBy = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: true),
                    VerifiedByStaffId = table.Column<int>(type: "int", nullable: true),
                    VerificationNote = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                    IsActive = table.Column<bool>(type: "bit", nullable: false),
                    StartedOn = table.Column<DateOnly>(type: "date", nullable: true),
                    EndedOn = table.Column<DateOnly>(type: "date", nullable: true),
                    CreatedBy = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: true),
                    UpdatedBy = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: true),
                    CreatedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    UpdatedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    RowVersion = table.Column<byte[]>(type: "rowversion", rowVersion: true, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ClinicStaffProfiles", x => x.Id);
                    table.CheckConstraint("CK_ClinicStaffProfiles_Role", "[Role] BETWEEN 1 AND 5");
                    table.CheckConstraint("CK_ClinicStaffProfiles_Verification", "[Verification] BETWEEN 1 AND 3");
                    table.CheckConstraint("CK_ClinicStaffProfiles_Verified", "[Verification] = 1 OR ([VerifiedAt] IS NOT NULL AND [VerifiedBy] IS NOT NULL)");
                    table.CheckConstraint("CK_ClinicStaffProfiles_VerifiedHasLicence", "[Verification] <> 2 OR [LicenseNumber] IS NOT NULL");
                    table.ForeignKey(
                        name: "FK_ClinicStaffProfiles_StaffMembers_StaffMemberId",
                        column: x => x.StaffMemberId,
                        principalTable: "StaffMembers",
                        principalColumn: "Id");
                });

            migrationBuilder.CreateTable(
                name: "DepartmentHeadAssignments",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    DepartmentId = table.Column<int>(type: "int", nullable: false),
                    TeacherId = table.Column<int>(type: "int", nullable: false),
                    IsCurrent = table.Column<bool>(type: "bit", nullable: false),
                    StartDate = table.Column<DateOnly>(type: "date", nullable: false),
                    EndDate = table.Column<DateOnly>(type: "date", nullable: true),
                    AssignedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    EndedAt = table.Column<DateTime>(type: "datetime2", nullable: true),
                    EndReason = table.Column<string>(type: "nvarchar(300)", maxLength: 300, nullable: true),
                    Note = table.Column<string>(type: "nvarchar(300)", maxLength: 300, nullable: true),
                    AssignedBy = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_DepartmentHeadAssignments", x => x.Id);
                    table.CheckConstraint("CK_DepartmentHeads_CurrentHasNoEnd", "[IsCurrent] = 0 OR [EndedAt] IS NULL");
                    table.ForeignKey(
                        name: "FK_DepartmentHeadAssignments_Departments_DepartmentId",
                        column: x => x.DepartmentId,
                        principalTable: "Departments",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_DepartmentHeadAssignments_StaffMembers_TeacherId",
                        column: x => x.TeacherId,
                        principalTable: "StaffMembers",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "DutyAssignments",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    Component = table.Column<int>(type: "int", nullable: false),
                    DutyDate = table.Column<DateOnly>(type: "date", nullable: false),
                    Description = table.Column<string>(type: "nvarchar(300)", maxLength: 300, nullable: false),
                    StartTime = table.Column<TimeOnly>(type: "time", nullable: false),
                    EndTime = table.Column<TimeOnly>(type: "time", nullable: false),
                    Location = table.Column<string>(type: "nvarchar(120)", maxLength: 120, nullable: true),
                    PrimaryStaffId = table.Column<int>(type: "int", nullable: false),
                    PrimaryAttendance = table.Column<int>(type: "int", nullable: false),
                    BackupStaffId = table.Column<int>(type: "int", nullable: true),
                    BackupStatus = table.Column<int>(type: "int", nullable: false),
                    BackupAttendance = table.Column<int>(type: "int", nullable: false),
                    Notes = table.Column<string>(type: "nvarchar(2000)", maxLength: 2000, nullable: true),
                    CreatedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    UpdatedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    DutyType = table.Column<int>(type: "int", nullable: false, defaultValue: 1),
                    Status = table.Column<int>(type: "int", nullable: false, defaultValue: 1),
                    AuditNotes = table.Column<string>(type: "nvarchar(2000)", maxLength: 2000, nullable: true),
                    IssuesEncountered = table.Column<string>(type: "nvarchar(2000)", maxLength: 2000, nullable: true),
                    FollowUpRequired = table.Column<bool>(type: "bit", nullable: false),
                    CreatedBy = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: true),
                    UpdatedBy = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_DutyAssignments", x => x.Id);
                    table.CheckConstraint("CK_DutyAssignments_BackupNotPrimary", "[BackupStaffId] IS NULL OR [BackupStaffId] <> [PrimaryStaffId]");
                    table.CheckConstraint("CK_DutyAssignments_Time", "[EndTime] > [StartTime]");
                    table.ForeignKey(
                        name: "FK_DutyAssignments_StaffMembers_BackupStaffId",
                        column: x => x.BackupStaffId,
                        principalTable: "StaffMembers",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_DutyAssignments_StaffMembers_PrimaryStaffId",
                        column: x => x.PrimaryStaffId,
                        principalTable: "StaffMembers",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "FloorAuditAccess",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    StaffMemberId = table.Column<int>(type: "int", nullable: false),
                    Role = table.Column<int>(type: "int", nullable: false),
                    FloorId = table.Column<int>(type: "int", nullable: true),
                    CanRecordMovements = table.Column<bool>(type: "bit", nullable: false),
                    GrantedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    GrantedBy = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: true),
                    EndedAt = table.Column<DateTime>(type: "datetime2", nullable: true),
                    EndedBy = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_FloorAuditAccess", x => x.Id);
                    table.ForeignKey(
                        name: "FK_FloorAuditAccess_SchoolFloors_FloorId",
                        column: x => x.FloorId,
                        principalTable: "SchoolFloors",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_FloorAuditAccess_StaffMembers_StaffMemberId",
                        column: x => x.StaffMemberId,
                        principalTable: "StaffMembers",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "FloorLessonSessions",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    FloorId = table.Column<int>(type: "int", nullable: false),
                    FloorName = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: false),
                    SchoolClassId = table.Column<int>(type: "int", nullable: false),
                    ClassName = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: false),
                    Date = table.Column<DateOnly>(type: "date", nullable: false),
                    TimeSlotId = table.Column<int>(type: "int", nullable: false),
                    PeriodNumber = table.Column<int>(type: "int", nullable: false),
                    SessionLabel = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    Start = table.Column<TimeOnly>(type: "time", nullable: false),
                    End = table.Column<TimeOnly>(type: "time", nullable: true),
                    TimetableAssignmentId = table.Column<int>(type: "int", nullable: true),
                    Subject = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: false),
                    TeacherName = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: true),
                    SupervisorStaffId = table.Column<int>(type: "int", nullable: true),
                    SupervisorName = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: true),
                    CreatedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    UpdatedAt = table.Column<DateTime>(type: "datetime2", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_FloorLessonSessions", x => x.Id);
                    table.ForeignKey(
                        name: "FK_FloorLessonSessions_Classes_SchoolClassId",
                        column: x => x.SchoolClassId,
                        principalTable: "Classes",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_FloorLessonSessions_SchoolFloors_FloorId",
                        column: x => x.FloorId,
                        principalTable: "SchoolFloors",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_FloorLessonSessions_StaffMembers_SupervisorStaffId",
                        column: x => x.SupervisorStaffId,
                        principalTable: "StaffMembers",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_FloorLessonSessions_TimeSlots_TimeSlotId",
                        column: x => x.TimeSlotId,
                        principalTable: "TimeSlots",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "FloorReports",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    FloorId = table.Column<int>(type: "int", nullable: false),
                    Title = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: false),
                    Description = table.Column<string>(type: "nvarchar(2000)", maxLength: 2000, nullable: false),
                    Category = table.Column<int>(type: "int", nullable: false),
                    RelatedStaffId = table.Column<int>(type: "int", nullable: true),
                    OccurredAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    Recipient = table.Column<int>(type: "int", nullable: false),
                    RecipientStaffId = table.Column<int>(type: "int", nullable: true),
                    Status = table.Column<int>(type: "int", nullable: false),
                    CreatedByStaffId = table.Column<int>(type: "int", nullable: true),
                    CreatedBy = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: true),
                    CreatedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    UpdatedAt = table.Column<DateTime>(type: "datetime2", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_FloorReports", x => x.Id);
                    table.CheckConstraint("CK_FloorReports_Category", "[Category] BETWEEN 1 AND 5");
                    table.CheckConstraint("CK_FloorReports_NotToRelated", "[RelatedStaffId] IS NULL OR [RecipientStaffId] IS NULL OR [RelatedStaffId] <> [RecipientStaffId]");
                    table.CheckConstraint("CK_FloorReports_Recipient", "[Recipient] BETWEEN 1 AND 3");
                    table.CheckConstraint("CK_FloorReports_Status", "[Status] BETWEEN 1 AND 5");
                    table.ForeignKey(
                        name: "FK_FloorReports_SchoolFloors_FloorId",
                        column: x => x.FloorId,
                        principalTable: "SchoolFloors",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_FloorReports_StaffMembers_CreatedByStaffId",
                        column: x => x.CreatedByStaffId,
                        principalTable: "StaffMembers",
                        principalColumn: "Id");
                    table.ForeignKey(
                        name: "FK_FloorReports_StaffMembers_RecipientStaffId",
                        column: x => x.RecipientStaffId,
                        principalTable: "StaffMembers",
                        principalColumn: "Id");
                    table.ForeignKey(
                        name: "FK_FloorReports_StaffMembers_RelatedStaffId",
                        column: x => x.RelatedStaffId,
                        principalTable: "StaffMembers",
                        principalColumn: "Id");
                });

            migrationBuilder.CreateTable(
                name: "FloorStaffAssignments",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    SourceKey = table.Column<string>(type: "varchar(120)", unicode: false, maxLength: 120, nullable: true),
                    FloorId = table.Column<int>(type: "int", nullable: false),
                    StaffMemberId = table.Column<int>(type: "int", nullable: false),
                    Role = table.Column<int>(type: "int", nullable: false),
                    Coverage = table.Column<string>(type: "nvarchar(60)", maxLength: 60, nullable: true),
                    IsCurrent = table.Column<bool>(type: "bit", nullable: false),
                    StartDate = table.Column<DateOnly>(type: "date", nullable: false),
                    EndDate = table.Column<DateOnly>(type: "date", nullable: true),
                    EndReason = table.Column<string>(type: "nvarchar(300)", maxLength: 300, nullable: true),
                    Note = table.Column<string>(type: "nvarchar(300)", maxLength: 300, nullable: true),
                    AssignedBy = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: true),
                    CreatedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    UpdatedAt = table.Column<DateTime>(type: "datetime2", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_FloorStaffAssignments", x => x.Id);
                    table.CheckConstraint("CK_FloorStaff_CurrentHasNoEnd", "[IsCurrent] = 0 OR [EndDate] IS NULL");
                    table.CheckConstraint("CK_FloorStaff_Role", "[Role] BETWEEN 1 AND 5");
                    table.ForeignKey(
                        name: "FK_FloorStaffAssignments_SchoolFloors_FloorId",
                        column: x => x.FloorId,
                        principalTable: "SchoolFloors",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_FloorStaffAssignments_StaffMembers_StaffMemberId",
                        column: x => x.StaffMemberId,
                        principalTable: "StaffMembers",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "FloorTickets",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    Number = table.Column<string>(type: "varchar(20)", unicode: false, maxLength: 20, nullable: false),
                    StudentId = table.Column<int>(type: "int", nullable: false),
                    FloorId = table.Column<int>(type: "int", nullable: false),
                    SchoolClassId = table.Column<int>(type: "int", nullable: false),
                    Category = table.Column<int>(type: "int", nullable: false),
                    Priority = table.Column<int>(type: "int", nullable: false),
                    Status = table.Column<int>(type: "int", nullable: false),
                    Description = table.Column<string>(type: "nvarchar(2000)", maxLength: 2000, nullable: false),
                    AssignedSocialWorkerId = table.Column<int>(type: "int", nullable: true),
                    ResolutionNotes = table.Column<string>(type: "nvarchar(2000)", maxLength: 2000, nullable: true),
                    CreatedByStaffId = table.Column<int>(type: "int", nullable: true),
                    CreatedBy = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: true),
                    CreatedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    UpdatedAt = table.Column<DateTime>(type: "datetime2", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_FloorTickets", x => x.Id);
                    table.CheckConstraint("CK_FloorTickets_Category", "[Category] BETWEEN 1 AND 4");
                    table.CheckConstraint("CK_FloorTickets_Status", "[Status] BETWEEN 1 AND 6");
                    table.ForeignKey(
                        name: "FK_FloorTickets_Classes_SchoolClassId",
                        column: x => x.SchoolClassId,
                        principalTable: "Classes",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_FloorTickets_SchoolFloors_FloorId",
                        column: x => x.FloorId,
                        principalTable: "SchoolFloors",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_FloorTickets_StaffMembers_AssignedSocialWorkerId",
                        column: x => x.AssignedSocialWorkerId,
                        principalTable: "StaffMembers",
                        principalColumn: "Id");
                    table.ForeignKey(
                        name: "FK_FloorTickets_StaffMembers_CreatedByStaffId",
                        column: x => x.CreatedByStaffId,
                        principalTable: "StaffMembers",
                        principalColumn: "Id");
                    table.ForeignKey(
                        name: "FK_FloorTickets_Students_StudentId",
                        column: x => x.StudentId,
                        principalTable: "Students",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "Incidents",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    ReferenceId = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    Category = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: false),
                    IncidentDate = table.Column<DateOnly>(type: "date", nullable: false),
                    ReportingDepartment = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: false),
                    Severity = table.Column<int>(type: "int", nullable: false),
                    Status = table.Column<int>(type: "int", nullable: false),
                    IsDraft = table.Column<bool>(type: "bit", nullable: false),
                    PreparedByStaffId = table.Column<int>(type: "int", nullable: true),
                    PreparedByText = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: true),
                    SignOffSchool = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: true),
                    ReportDate = table.Column<DateOnly>(type: "date", nullable: true),
                    ReviewedByStaffId = table.Column<int>(type: "int", nullable: true),
                    Approval = table.Column<int>(type: "int", nullable: false, defaultValue: 1),
                    ApprovalNotes = table.Column<string>(type: "nvarchar(2000)", maxLength: 2000, nullable: true),
                    IsClosed = table.Column<bool>(type: "bit", nullable: false),
                    ClosedAt = table.Column<DateTime>(type: "datetime2", nullable: true),
                    ClosedBy = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: true),
                    CreatedBy = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: true),
                    UpdatedBy = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: true),
                    CreatedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    UpdatedAt = table.Column<DateTime>(type: "datetime2", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Incidents", x => x.Id);
                    table.CheckConstraint("CK_Incidents_Approval", "[Approval] BETWEEN 1 AND 4");
                    table.CheckConstraint("CK_Incidents_Severity", "[Severity] BETWEEN 1 AND 4");
                    table.CheckConstraint("CK_Incidents_Status", "[Status] BETWEEN 1 AND 4");
                    table.ForeignKey(
                        name: "FK_Incidents_StaffMembers_PreparedByStaffId",
                        column: x => x.PreparedByStaffId,
                        principalTable: "StaffMembers",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_Incidents_StaffMembers_ReviewedByStaffId",
                        column: x => x.ReviewedByStaffId,
                        principalTable: "StaffMembers",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "ManagementPositionAssignments",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    ManagementMemberId = table.Column<int>(type: "int", nullable: false),
                    Position = table.Column<int>(type: "int", nullable: false),
                    IsCurrent = table.Column<bool>(type: "bit", nullable: false),
                    StartDate = table.Column<DateOnly>(type: "date", nullable: false),
                    EndDate = table.Column<DateOnly>(type: "date", nullable: true),
                    AssignedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    EndedAt = table.Column<DateTime>(type: "datetime2", nullable: true),
                    EndReason = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: true),
                    AssignedBy = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ManagementPositionAssignments", x => x.Id);
                    table.CheckConstraint("CK_PositionAssignments_Position", "[Position] BETWEEN 1 AND 7");
                    table.ForeignKey(
                        name: "FK_ManagementPositionAssignments_StaffMembers_ManagementMemberId",
                        column: x => x.ManagementMemberId,
                        principalTable: "StaffMembers",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "ManagementTaskHistory",
                columns: table => new
                {
                    Id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    TaskId = table.Column<int>(type: "int", nullable: false),
                    StaffMemberId = table.Column<int>(type: "int", nullable: false),
                    TaskTitle = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: false),
                    Action = table.Column<int>(type: "int", nullable: false),
                    StatusAfter = table.Column<int>(type: "int", nullable: false),
                    Summary = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: false),
                    ChangedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    ChangedBy = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ManagementTaskHistory", x => x.Id);
                    table.ForeignKey(
                        name: "FK_ManagementTaskHistory_StaffMembers_StaffMemberId",
                        column: x => x.StaffMemberId,
                        principalTable: "StaffMembers",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "ManagementTasks",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    Title = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: false),
                    Description = table.Column<string>(type: "nvarchar(2000)", maxLength: 2000, nullable: true),
                    Notes = table.Column<string>(type: "nvarchar(2000)", maxLength: 2000, nullable: true),
                    AssignedToId = table.Column<int>(type: "int", nullable: false),
                    ReviewerId = table.Column<int>(type: "int", nullable: true),
                    CreatedById = table.Column<int>(type: "int", nullable: true),
                    Status = table.Column<int>(type: "int", nullable: false, defaultValue: 1),
                    Priority = table.Column<int>(type: "int", nullable: false, defaultValue: 2),
                    DueDate = table.Column<DateOnly>(type: "date", nullable: true),
                    DueTime = table.Column<TimeOnly>(type: "time", nullable: true),
                    CompletedAt = table.Column<DateTime>(type: "datetime2", nullable: true),
                    CreatedBy = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: true),
                    UpdatedBy = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: true),
                    CreatedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    UpdatedAt = table.Column<DateTime>(type: "datetime2", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ManagementTasks", x => x.Id);
                    table.CheckConstraint("CK_ManagementTasks_Priority", "[Priority] BETWEEN 1 AND 4");
                    table.CheckConstraint("CK_ManagementTasks_Status", "[Status] BETWEEN 1 AND 5");
                    table.CheckConstraint("CK_ManagementTasks_TimeNeedsDate", "[DueTime] IS NULL OR [DueDate] IS NOT NULL");
                    table.ForeignKey(
                        name: "FK_ManagementTasks_StaffMembers_AssignedToId",
                        column: x => x.AssignedToId,
                        principalTable: "StaffMembers",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_ManagementTasks_StaffMembers_CreatedById",
                        column: x => x.CreatedById,
                        principalTable: "StaffMembers",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_ManagementTasks_StaffMembers_ReviewerId",
                        column: x => x.ReviewerId,
                        principalTable: "StaffMembers",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "SchoolPolicies",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    Reference = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    Title = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: false),
                    CategoryId = table.Column<int>(type: "int", nullable: false),
                    Summary = table.Column<string>(type: "nvarchar(1000)", maxLength: 1000, nullable: false),
                    Content = table.Column<string>(type: "nvarchar(max)", maxLength: 100000, nullable: false),
                    EffectiveDate = table.Column<DateOnly>(type: "date", nullable: true),
                    ReviewDate = table.Column<DateOnly>(type: "date", nullable: true),
                    Status = table.Column<byte>(type: "tinyint", nullable: false),
                    ResponsibleStaffId = table.Column<int>(type: "int", nullable: true),
                    Revision = table.Column<int>(type: "int", nullable: false, defaultValue: 1),
                    CreatedBy = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: true),
                    UpdatedBy = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: true),
                    PublishedAt = table.Column<DateTime>(type: "datetime2", nullable: true),
                    PublishedBy = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: true),
                    ArchivedAt = table.Column<DateTime>(type: "datetime2", nullable: true),
                    ArchivedBy = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: true),
                    RowVersion = table.Column<byte[]>(type: "rowversion", rowVersion: true, nullable: false),
                    CreatedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    UpdatedAt = table.Column<DateTime>(type: "datetime2", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_SchoolPolicies", x => x.Id);
                    table.CheckConstraint("CK_SchoolPolicies_PublishedHasEffectiveDate", "[Status] <> 2 OR [EffectiveDate] IS NOT NULL");
                    table.CheckConstraint("CK_SchoolPolicies_ReviewAfterEffective", "[ReviewDate] IS NULL OR [EffectiveDate] IS NULL OR [ReviewDate] >= [EffectiveDate]");
                    table.CheckConstraint("CK_SchoolPolicies_Revision", "[Revision] >= 1");
                    table.CheckConstraint("CK_SchoolPolicies_Status", "[Status] BETWEEN 1 AND 3");
                    table.ForeignKey(
                        name: "FK_SchoolPolicies_SchoolPolicyCategories_CategoryId",
                        column: x => x.CategoryId,
                        principalTable: "SchoolPolicyCategories",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_SchoolPolicies_StaffMembers_ResponsibleStaffId",
                        column: x => x.ResponsibleStaffId,
                        principalTable: "StaffMembers",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "StaffAttendanceRecords",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    StaffMemberId = table.Column<int>(type: "int", nullable: false),
                    Date = table.Column<DateOnly>(type: "date", nullable: false),
                    Status = table.Column<int>(type: "int", nullable: false),
                    ArrivalTime = table.Column<TimeOnly>(type: "time", nullable: true),
                    Notes = table.Column<string>(type: "nvarchar(300)", maxLength: 300, nullable: true),
                    RecordedBy = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: true),
                    UpdatedBy = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: true),
                    CreatedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    UpdatedAt = table.Column<DateTime>(type: "datetime2", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_StaffAttendanceRecords", x => x.Id);
                    table.CheckConstraint("CK_StaffAttendance_ArrivalTime", "([Status] = 3 AND [ArrivalTime] IS NULL) OR ([Status] IN (1, 2) AND [ArrivalTime] IS NOT NULL)");
                    table.CheckConstraint("CK_StaffAttendance_Status", "[Status] BETWEEN 1 AND 3");
                    table.ForeignKey(
                        name: "FK_StaffAttendanceRecords_StaffMembers_StaffMemberId",
                        column: x => x.StaffMemberId,
                        principalTable: "StaffMembers",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "StaffChangeLogs",
                columns: table => new
                {
                    Id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    StaffMemberId = table.Column<int>(type: "int", nullable: false),
                    Field = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    OldValue = table.Column<string>(type: "nvarchar(1000)", maxLength: 1000, nullable: true),
                    NewValue = table.Column<string>(type: "nvarchar(1000)", maxLength: 1000, nullable: true),
                    ChangedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    ChangedBy = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: true),
                    Source = table.Column<string>(type: "nvarchar(300)", maxLength: 300, nullable: true),
                    Entity = table.Column<string>(type: "varchar(30)", unicode: false, maxLength: 30, nullable: true),
                    EntityId = table.Column<int>(type: "int", nullable: true),
                    Reason = table.Column<string>(type: "nvarchar(300)", maxLength: 300, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_StaffChangeLogs", x => x.Id);
                    table.ForeignKey(
                        name: "FK_StaffChangeLogs_StaffMembers_StaffMemberId",
                        column: x => x.StaffMemberId,
                        principalTable: "StaffMembers",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "StaffDataQualityFlags",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    SourceKey = table.Column<string>(type: "varchar(60)", unicode: false, maxLength: 60, nullable: true),
                    StaffMemberId = table.Column<int>(type: "int", nullable: false),
                    Kind = table.Column<int>(type: "int", nullable: false),
                    Message = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: false),
                    IsResolved = table.Column<bool>(type: "bit", nullable: false),
                    CreatedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    ResolvedAt = table.Column<DateTime>(type: "datetime2", nullable: true),
                    ResolvedBy = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_StaffDataQualityFlags", x => x.Id);
                    table.CheckConstraint("CK_StaffDataQualityFlags_Kind", "[Kind] BETWEEN 1 AND 3");
                    table.ForeignKey(
                        name: "FK_StaffDataQualityFlags_StaffMembers_StaffMemberId",
                        column: x => x.StaffMemberId,
                        principalTable: "StaffMembers",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "StaffDocuments",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    StaffMemberId = table.Column<int>(type: "int", nullable: false),
                    StaffDocumentTypeId = table.Column<int>(type: "int", nullable: false),
                    Title = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: true),
                    DocumentNumber = table.Column<string>(type: "nvarchar(60)", maxLength: 60, nullable: true),
                    IssueDate = table.Column<DateOnly>(type: "date", nullable: true),
                    ExpiryDate = table.Column<DateOnly>(type: "date", nullable: true),
                    Notes = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                    Status = table.Column<int>(type: "int", nullable: false),
                    StatusNote = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                    StatusAt = table.Column<DateTime>(type: "datetime2", nullable: true),
                    StatusBy = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: true),
                    FileName = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: false),
                    Extension = table.Column<string>(type: "varchar(10)", unicode: false, maxLength: 10, nullable: false),
                    SizeBytes = table.Column<long>(type: "bigint", nullable: false),
                    StoredName = table.Column<string>(type: "varchar(32)", unicode: false, maxLength: 32, nullable: false),
                    Sha256 = table.Column<string>(type: "varchar(64)", unicode: false, maxLength: 64, nullable: false),
                    UploadedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    UploadedBy = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: true),
                    ReplacedById = table.Column<int>(type: "int", nullable: true),
                    RemovedAt = table.Column<DateTime>(type: "datetime2", nullable: true),
                    RemovedBy = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: true),
                    RemoveReason = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                    CreatedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    UpdatedAt = table.Column<DateTime>(type: "datetime2", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_StaffDocuments", x => x.Id);
                    table.CheckConstraint("CK_StaffDocuments_Dates", "[ExpiryDate] IS NULL OR [IssueDate] IS NULL OR [ExpiryDate] >= [IssueDate]");
                    table.CheckConstraint("CK_StaffDocuments_Size", "[SizeBytes] > 0");
                    table.CheckConstraint("CK_StaffDocuments_Status", "[Status] BETWEEN 1 AND 3");
                    table.ForeignKey(
                        name: "FK_StaffDocuments_StaffDocumentTypes_StaffDocumentTypeId",
                        column: x => x.StaffDocumentTypeId,
                        principalTable: "StaffDocumentTypes",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_StaffDocuments_StaffDocuments_ReplacedById",
                        column: x => x.ReplacedById,
                        principalTable: "StaffDocuments",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_StaffDocuments_StaffMembers_StaffMemberId",
                        column: x => x.StaffMemberId,
                        principalTable: "StaffMembers",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "StaffNotes",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    StaffMemberId = table.Column<int>(type: "int", nullable: false),
                    Category = table.Column<int>(type: "int", nullable: false),
                    Text = table.Column<string>(type: "nvarchar(2000)", maxLength: 2000, nullable: false),
                    Source = table.Column<string>(type: "nvarchar(300)", maxLength: 300, nullable: true),
                    CreatedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    CreatedBy = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: true),
                    RemovedAt = table.Column<DateTime>(type: "datetime2", nullable: true),
                    RemovedBy = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: true),
                    Translation = table.Column<string>(type: "nvarchar(2000)", maxLength: 2000, nullable: true),
                    TranslatedBy = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: true),
                    ReplacedById = table.Column<int>(type: "int", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_StaffNotes", x => x.Id);
                    table.CheckConstraint("CK_StaffNotes_Category", "[Category] BETWEEN 1 AND 3");
                    table.ForeignKey(
                        name: "FK_StaffNotes_StaffMembers_StaffMemberId",
                        column: x => x.StaffMemberId,
                        principalTable: "StaffMembers",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_StaffNotes_StaffNotes_ReplacedById",
                        column: x => x.ReplacedById,
                        principalTable: "StaffNotes",
                        principalColumn: "Id");
                });

            migrationBuilder.CreateTable(
                name: "StaffSourceValues",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    StaffMemberId = table.Column<int>(type: "int", nullable: true),
                    Workbook = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: false),
                    Worksheet = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    RowNumber = table.Column<int>(type: "int", nullable: false),
                    Column = table.Column<string>(type: "varchar(5)", unicode: false, maxLength: 5, nullable: false),
                    Header = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: true),
                    Value = table.Column<string>(type: "nvarchar(2000)", maxLength: 2000, nullable: false),
                    SourceName = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: false),
                    Field = table.Column<int>(type: "int", nullable: false),
                    Status = table.Column<int>(type: "int", nullable: false),
                    Note = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                    MatchEvidence = table.Column<string>(type: "nvarchar(300)", maxLength: 300, nullable: true),
                    ImportBatch = table.Column<string>(type: "nvarchar(60)", maxLength: 60, nullable: false),
                    ImportedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    ReviewedAt = table.Column<DateTime>(type: "datetime2", nullable: true),
                    ReviewedBy = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: true),
                    Resolution = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_StaffSourceValues", x => x.Id);
                    table.CheckConstraint("CK_StaffSourceValues_Field", "[Field] BETWEEN 0 AND 11");
                    table.CheckConstraint("CK_StaffSourceValues_Status", "[Status] BETWEEN 1 AND 7");
                    table.ForeignKey(
                        name: "FK_StaffSourceValues_StaffMembers_StaffMemberId",
                        column: x => x.StaffMemberId,
                        principalTable: "StaffMembers",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.SetNull);
                });

            migrationBuilder.CreateTable(
                name: "StaffWorkingDays",
                columns: table => new
                {
                    StaffMemberId = table.Column<int>(type: "int", nullable: false),
                    Day = table.Column<int>(type: "int", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_StaffWorkingDays", x => new { x.StaffMemberId, x.Day });
                    table.CheckConstraint("CK_StaffWorkingDays_Day", "[Day] BETWEEN 0 AND 6");
                    table.ForeignKey(
                        name: "FK_StaffWorkingDays_StaffMembers_StaffMemberId",
                        column: x => x.StaffMemberId,
                        principalTable: "StaffMembers",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "StudentArrivalRecords",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    StudentId = table.Column<int>(type: "int", nullable: false),
                    SchoolClassId = table.Column<int>(type: "int", nullable: false),
                    ArrivalDate = table.Column<DateOnly>(type: "date", nullable: false),
                    Status = table.Column<int>(type: "int", nullable: false),
                    ArrivalTime = table.Column<TimeOnly>(type: "time", nullable: true),
                    Method = table.Column<int>(type: "int", nullable: true),
                    ArrivalLocation = table.Column<string>(type: "nvarchar(120)", maxLength: 120, nullable: true),
                    LateStatus = table.Column<int>(type: "int", nullable: true),
                    DeadlineUsed = table.Column<TimeOnly>(type: "time", nullable: true),
                    CutoffUsed = table.Column<TimeOnly>(type: "time", nullable: true),
                    ReceivedByStaffId = table.Column<int>(type: "int", nullable: true),
                    ReceivingConfirmed = table.Column<bool>(type: "bit", nullable: false),
                    Notes = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                    RecordedBy = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: true),
                    CreatedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    UpdatedAt = table.Column<DateTime>(type: "datetime2", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_StudentArrivalRecords", x => x.Id);
                    table.CheckConstraint("CK_StudentArrivals_AbsentNotLate", "[Status] <> 2 OR [LateStatus] IS NULL");
                    table.CheckConstraint("CK_StudentArrivals_PresentHasTime", "[Status] <> 1 OR [ArrivalTime] IS NOT NULL");
                    table.ForeignKey(
                        name: "FK_StudentArrivalRecords_Classes_SchoolClassId",
                        column: x => x.SchoolClassId,
                        principalTable: "Classes",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_StudentArrivalRecords_StaffMembers_ReceivedByStaffId",
                        column: x => x.ReceivedByStaffId,
                        principalTable: "StaffMembers",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_StudentArrivalRecords_Students_StudentId",
                        column: x => x.StudentId,
                        principalTable: "Students",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "StudentDocumentFollowUps",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    StudentId = table.Column<int>(type: "int", nullable: false),
                    TypeId = table.Column<int>(type: "int", nullable: false),
                    State = table.Column<byte>(type: "tinyint", nullable: false),
                    MissingReason = table.Column<string>(type: "nvarchar(300)", maxLength: 300, nullable: true),
                    ResponsibleDepartment = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true),
                    ResponsibleStaffId = table.Column<int>(type: "int", nullable: true),
                    FollowUpStatus = table.Column<byte>(type: "tinyint", nullable: false),
                    DueOn = table.Column<DateOnly>(type: "date", nullable: true),
                    LastContactOn = table.Column<DateOnly>(type: "date", nullable: true),
                    Notes = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                    CreatedBy = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: true),
                    UpdatedBy = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: true),
                    CreatedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    UpdatedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    RowVersion = table.Column<byte[]>(type: "rowversion", rowVersion: true, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_StudentDocumentFollowUps", x => x.Id);
                    table.CheckConstraint("CK_StudentDocumentFollowUps_State", "[State] BETWEEN 1 AND 2");
                    table.CheckConstraint("CK_StudentDocumentFollowUps_Status", "[FollowUpStatus] BETWEEN 1 AND 4");
                    table.ForeignKey(
                        name: "FK_StudentDocumentFollowUps_StaffMembers_ResponsibleStaffId",
                        column: x => x.ResponsibleStaffId,
                        principalTable: "StaffMembers",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_StudentDocumentFollowUps_StudentDocumentTypes_TypeId",
                        column: x => x.TypeId,
                        principalTable: "StudentDocumentTypes",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_StudentDocumentFollowUps_Students_StudentId",
                        column: x => x.StudentId,
                        principalTable: "Students",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "TeachingRosterEntries",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    SourceKey = table.Column<string>(type: "varchar(60)", unicode: false, maxLength: 60, nullable: false),
                    SourceName = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    AcademicYear = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    RowNumber = table.Column<int>(type: "int", nullable: false),
                    IsBlank = table.Column<bool>(type: "bit", nullable: false),
                    StaffName = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true),
                    Subject = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true),
                    GradeLevels = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true),
                    NumberOfClasses = table.Column<int>(type: "int", nullable: true),
                    ص = table.Column<int>(type: "int", nullable: true),
                    م = table.Column<int>(type: "int", nullable: true),
                    بريك = table.Column<int>(type: "int", nullable: true),
                    Role = table.Column<int>(type: "int", nullable: true),
                    StaffMemberId = table.Column<int>(type: "int", nullable: true),
                    MatchNote = table.Column<string>(type: "nvarchar(300)", maxLength: 300, nullable: true),
                    CreatedAt = table.Column<DateTime>(type: "datetime2", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_TeachingRosterEntries", x => x.Id);
                    table.CheckConstraint("CK_TeachingRoster_Blank", "[IsBlank] = 0 OR ([StaffName] IS NULL AND [StaffMemberId] IS NULL)");
                    table.CheckConstraint("CK_TeachingRoster_Role", "[Role] IS NULL OR [Role] BETWEEN 1 AND 2");
                    table.ForeignKey(
                        name: "FK_TeachingRosterEntries_StaffMembers_StaffMemberId",
                        column: x => x.StaffMemberId,
                        principalTable: "StaffMembers",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "TimetableAssignments",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    SchoolClassId = table.Column<int>(type: "int", nullable: false),
                    Day = table.Column<int>(type: "int", nullable: false),
                    TimeSlotId = table.Column<int>(type: "int", nullable: false),
                    DepartmentId = table.Column<int>(type: "int", nullable: false),
                    Subject = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    TeacherId = table.Column<int>(type: "int", nullable: true),
                    Notes = table.Column<string>(type: "nvarchar(300)", maxLength: 300, nullable: true),
                    StartsOn = table.Column<DateOnly>(type: "date", nullable: false),
                    EndedOn = table.Column<DateOnly>(type: "date", nullable: true),
                    EndReason = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: true),
                    CreatedBy = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: true),
                    UpdatedBy = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: true),
                    CreatedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    UpdatedAt = table.Column<DateTime>(type: "datetime2", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_TimetableAssignments", x => x.Id);
                    table.CheckConstraint("CK_Timetable_EndAfterStart", "[EndedOn] IS NULL OR [EndedOn] >= [StartsOn]");
                    table.CheckConstraint("CK_Timetable_SchoolDay", "[Day] BETWEEN 0 AND 4");
                    table.ForeignKey(
                        name: "FK_TimetableAssignments_Classes_SchoolClassId",
                        column: x => x.SchoolClassId,
                        principalTable: "Classes",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_TimetableAssignments_Departments_DepartmentId",
                        column: x => x.DepartmentId,
                        principalTable: "Departments",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_TimetableAssignments_StaffMembers_TeacherId",
                        column: x => x.TeacherId,
                        principalTable: "StaffMembers",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_TimetableAssignments_TimeSlots_TimeSlotId",
                        column: x => x.TimeSlotId,
                        principalTable: "TimeSlots",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "WorkloadAssignmentHistory",
                columns: table => new
                {
                    Id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    AssignmentId = table.Column<int>(type: "int", nullable: false),
                    TeacherId = table.Column<int>(type: "int", nullable: false),
                    WeekStart = table.Column<DateOnly>(type: "date", nullable: false),
                    Change = table.Column<int>(type: "int", nullable: false),
                    Category = table.Column<int>(type: "int", nullable: false),
                    PeriodsBefore = table.Column<int>(type: "int", nullable: true),
                    PeriodsAfter = table.Column<int>(type: "int", nullable: true),
                    WeekTotalAfter = table.Column<int>(type: "int", nullable: false),
                    Summary = table.Column<string>(type: "nvarchar(400)", maxLength: 400, nullable: false),
                    ChangedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    ChangedBy = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_WorkloadAssignmentHistory", x => x.Id);
                    table.ForeignKey(
                        name: "FK_WorkloadAssignmentHistory_StaffMembers_TeacherId",
                        column: x => x.TeacherId,
                        principalTable: "StaffMembers",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "OrgUnitDepartments",
                columns: table => new
                {
                    OrgUnitId = table.Column<int>(type: "int", nullable: false),
                    DepartmentId = table.Column<int>(type: "int", nullable: false),
                    DepartmentSubcategoryId = table.Column<int>(type: "int", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_OrgUnitDepartments", x => new { x.OrgUnitId, x.DepartmentId });
                    table.ForeignKey(
                        name: "FK_OrgUnitDepartments_DepartmentSubcategories_DepartmentSubcategoryId",
                        column: x => x.DepartmentSubcategoryId,
                        principalTable: "DepartmentSubcategories",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_OrgUnitDepartments_Departments_DepartmentId",
                        column: x => x.DepartmentId,
                        principalTable: "Departments",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_OrgUnitDepartments_OrgUnits_OrgUnitId",
                        column: x => x.OrgUnitId,
                        principalTable: "OrgUnits",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "StaffPositions",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    SourceKey = table.Column<string>(type: "varchar(60)", unicode: false, maxLength: 60, nullable: true),
                    Title = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: false),
                    NormalizedTitle = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: false),
                    Description = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                    OrgUnitId = table.Column<int>(type: "int", nullable: false),
                    RoleType = table.Column<int>(type: "int", nullable: false),
                    GradeRange = table.Column<string>(type: "nvarchar(60)", maxLength: 60, nullable: true),
                    IsActive = table.Column<bool>(type: "bit", nullable: false),
                    SortOrder = table.Column<int>(type: "int", nullable: false),
                    CreatedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    UpdatedAt = table.Column<DateTime>(type: "datetime2", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_StaffPositions", x => x.Id);
                    table.CheckConstraint("CK_StaffPositions_RoleType", "[RoleType] BETWEEN 1 AND 12");
                    table.ForeignKey(
                        name: "FK_StaffPositions_OrgUnits_OrgUnitId",
                        column: x => x.OrgUnitId,
                        principalTable: "OrgUnits",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "FloorAreaInspections",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    FloorAreaId = table.Column<int>(type: "int", nullable: false),
                    FloorId = table.Column<int>(type: "int", nullable: false),
                    AreaName = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: false),
                    AreaKind = table.Column<int>(type: "int", nullable: false),
                    SchoolClassId = table.Column<int>(type: "int", nullable: true),
                    AcademicYearId = table.Column<int>(type: "int", nullable: true),
                    Date = table.Column<DateOnly>(type: "date", nullable: false),
                    TimeSlotId = table.Column<int>(type: "int", nullable: false),
                    SessionLabel = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    SessionStart = table.Column<TimeOnly>(type: "time", nullable: false),
                    Round = table.Column<int>(type: "int", nullable: false),
                    ScheduledTime = table.Column<TimeOnly>(type: "time", nullable: false),
                    Status = table.Column<int>(type: "int", nullable: false),
                    StartedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    CompletedAt = table.Column<DateTime>(type: "datetime2", nullable: true),
                    InspectorStaffId = table.Column<int>(type: "int", nullable: true),
                    InspectorName = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: true),
                    CompletedBy = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: true),
                    Observations = table.Column<string>(type: "nvarchar(2000)", maxLength: 2000, nullable: true),
                    IssueCount = table.Column<int>(type: "int", nullable: false),
                    IssueSummary = table.Column<string>(type: "nvarchar(2000)", maxLength: 2000, nullable: true),
                    UpdatedBy = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: true),
                    CreatedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    UpdatedAt = table.Column<DateTime>(type: "datetime2", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_FloorAreaInspections", x => x.Id);
                    table.CheckConstraint("CK_FloorAreaInspections_Completed", "([Status] = 2 AND [CompletedAt] IS NOT NULL) OR ([Status] = 1 AND [CompletedAt] IS NULL)");
                    table.CheckConstraint("CK_FloorAreaInspections_Round", "[Round] BETWEEN 1 AND 3");
                    table.ForeignKey(
                        name: "FK_FloorAreaInspections_AcademicYears_AcademicYearId",
                        column: x => x.AcademicYearId,
                        principalTable: "AcademicYears",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_FloorAreaInspections_FloorAreas_FloorAreaId",
                        column: x => x.FloorAreaId,
                        principalTable: "FloorAreas",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_FloorAreaInspections_SchoolFloors_FloorId",
                        column: x => x.FloorId,
                        principalTable: "SchoolFloors",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_FloorAreaInspections_StaffMembers_InspectorStaffId",
                        column: x => x.InspectorStaffId,
                        principalTable: "StaffMembers",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_FloorAreaInspections_TimeSlots_TimeSlotId",
                        column: x => x.TimeSlotId,
                        principalTable: "TimeSlots",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "StudentMovements",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    StudentId = table.Column<int>(type: "int", nullable: false),
                    Date = table.Column<DateOnly>(type: "date", nullable: false),
                    FromClassId = table.Column<int>(type: "int", nullable: false),
                    FromAreaId = table.Column<int>(type: "int", nullable: true),
                    FromFloorId = table.Column<int>(type: "int", nullable: true),
                    ToAreaId = table.Column<int>(type: "int", nullable: true),
                    ToFloorId = table.Column<int>(type: "int", nullable: true),
                    ToName = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: false),
                    IsCustomDestination = table.Column<bool>(type: "bit", nullable: false),
                    ExitAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    ReturnAt = table.Column<DateTime>(type: "datetime2", nullable: true),
                    Notes = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                    RecordedByStaffId = table.Column<int>(type: "int", nullable: true),
                    RecordedBy = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: true),
                    ReturnedByStaffId = table.Column<int>(type: "int", nullable: true),
                    ReturnedBy = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: true),
                    VoidedAt = table.Column<DateTime>(type: "datetime2", nullable: true),
                    VoidedBy = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: true),
                    VoidReason = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                    CreatedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    UpdatedAt = table.Column<DateTime>(type: "datetime2", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_StudentMovements", x => x.Id);
                    table.CheckConstraint("CK_StudentMovements_ReturnAfterExit", "[ReturnAt] IS NULL OR [ReturnAt] > [ExitAt]");
                    table.ForeignKey(
                        name: "FK_StudentMovements_Classes_FromClassId",
                        column: x => x.FromClassId,
                        principalTable: "Classes",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_StudentMovements_FloorAreas_FromAreaId",
                        column: x => x.FromAreaId,
                        principalTable: "FloorAreas",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_StudentMovements_FloorAreas_ToAreaId",
                        column: x => x.ToAreaId,
                        principalTable: "FloorAreas",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_StudentMovements_SchoolFloors_FromFloorId",
                        column: x => x.FromFloorId,
                        principalTable: "SchoolFloors",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_StudentMovements_SchoolFloors_ToFloorId",
                        column: x => x.ToFloorId,
                        principalTable: "SchoolFloors",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_StudentMovements_Students_StudentId",
                        column: x => x.StudentId,
                        principalTable: "Students",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "PtcClassTeachers",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    PtcClassScheduleId = table.Column<int>(type: "int", nullable: false),
                    StaffMemberId = table.Column<int>(type: "int", nullable: false),
                    DepartmentId = table.Column<int>(type: "int", nullable: false),
                    SubjectName = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    Status = table.Column<int>(type: "int", nullable: false),
                    AssignedBy = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: true),
                    RemovedAt = table.Column<DateTime>(type: "datetime2", nullable: true),
                    RemovedBy = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: true),
                    CreatedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    UpdatedAt = table.Column<DateTime>(type: "datetime2", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_PtcClassTeachers", x => x.Id);
                    table.CheckConstraint("CK_PtcClassTeachers_Removed", "([Status] = 2 AND [RemovedAt] IS NOT NULL) OR ([Status] <> 2 AND [RemovedAt] IS NULL)");
                    table.CheckConstraint("CK_PtcClassTeachers_Status", "[Status] BETWEEN 1 AND 2");
                    table.ForeignKey(
                        name: "FK_PtcClassTeachers_Departments_DepartmentId",
                        column: x => x.DepartmentId,
                        principalTable: "Departments",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_PtcClassTeachers_PtcClassSchedules_PtcClassScheduleId",
                        column: x => x.PtcClassScheduleId,
                        principalTable: "PtcClassSchedules",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_PtcClassTeachers_StaffMembers_StaffMemberId",
                        column: x => x.StaffMemberId,
                        principalTable: "StaffMembers",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "PtcRounds",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    PtcClassScheduleId = table.Column<int>(type: "int", nullable: false),
                    RoundNumber = table.Column<int>(type: "int", nullable: false),
                    StartTime = table.Column<TimeOnly>(type: "time", nullable: false),
                    EndTime = table.Column<TimeOnly>(type: "time", nullable: false),
                    Capacity = table.Column<int>(type: "int", nullable: false),
                    MeetingDurationMinutes = table.Column<int>(type: "int", nullable: false),
                    TransitionDurationMinutes = table.Column<int>(type: "int", nullable: false),
                    Status = table.Column<int>(type: "int", nullable: false),
                    CreatedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    UpdatedAt = table.Column<DateTime>(type: "datetime2", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_PtcRounds", x => x.Id);
                    table.CheckConstraint("CK_PtcRounds_Capacity", "[Capacity] >= 1");
                    table.CheckConstraint("CK_PtcRounds_Durations", "[MeetingDurationMinutes] >= 1 AND [TransitionDurationMinutes] >= 0");
                    table.CheckConstraint("CK_PtcRounds_EndAfterStart", "[EndTime] > [StartTime]");
                    table.CheckConstraint("CK_PtcRounds_Number", "[RoundNumber] >= 1");
                    table.CheckConstraint("CK_PtcRounds_Status", "[Status] BETWEEN 1 AND 3");
                    table.ForeignKey(
                        name: "FK_PtcRounds_PtcClassSchedules_PtcClassScheduleId",
                        column: x => x.PtcClassScheduleId,
                        principalTable: "PtcClassSchedules",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "BelongingsChanges",
                columns: table => new
                {
                    Id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    BelongingsRecordId = table.Column<int>(type: "int", nullable: false),
                    AcademicMaterialRecordId = table.Column<int>(type: "int", nullable: true),
                    Item = table.Column<string>(type: "nvarchar(40)", maxLength: 40, nullable: false),
                    Context = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: true),
                    Before = table.Column<string>(type: "nvarchar(300)", maxLength: 300, nullable: true),
                    After = table.Column<string>(type: "nvarchar(300)", maxLength: 300, nullable: true),
                    ChangedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    ChangedBy = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_BelongingsChanges", x => x.Id);
                    table.ForeignKey(
                        name: "FK_BelongingsChanges_BelongingsRecords_BelongingsRecordId",
                        column: x => x.BelongingsRecordId,
                        principalTable: "BelongingsRecords",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "BelongingsNoteHistory",
                columns: table => new
                {
                    Id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    BelongingsRecordId = table.Column<int>(type: "int", nullable: false),
                    PreviousNotes = table.Column<string>(type: "nvarchar(2000)", maxLength: 2000, nullable: true),
                    ChangedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    ChangedBy = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_BelongingsNoteHistory", x => x.Id);
                    table.ForeignKey(
                        name: "FK_BelongingsNoteHistory_BelongingsRecords_BelongingsRecordId",
                        column: x => x.BelongingsRecordId,
                        principalTable: "BelongingsRecords",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "EnrollmentRegister",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    RegisterNumber = table.Column<int>(type: "int", nullable: false),
                    StudentId = table.Column<int>(type: "int", nullable: false),
                    Source = table.Column<byte>(type: "tinyint", nullable: false),
                    EnrolledOn = table.Column<DateOnly>(type: "date", nullable: true),
                    AcademicYearId = table.Column<int>(type: "int", nullable: true),
                    GradeAtEntry = table.Column<string>(type: "nvarchar(10)", maxLength: 10, nullable: true),
                    ClassAtEntry = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: true),
                    LeftOn = table.Column<DateOnly>(type: "date", nullable: true),
                    LeavingReason = table.Column<string>(type: "nvarchar(300)", maxLength: 300, nullable: true),
                    WithdrawalId = table.Column<int>(type: "int", nullable: true),
                    Notes = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                    AssignedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    AssignedBy = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: true),
                    AssignedByStaffId = table.Column<int>(type: "int", nullable: true),
                    UpdatedBy = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: true),
                    CreatedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    UpdatedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    RowVersion = table.Column<byte[]>(type: "rowversion", rowVersion: true, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_EnrollmentRegister", x => x.Id);
                    table.CheckConstraint("CK_EnrollmentRegister_Number", "[RegisterNumber] > 0");
                    table.CheckConstraint("CK_EnrollmentRegister_Source", "[Source] BETWEEN 1 AND 2");
                    table.ForeignKey(
                        name: "FK_EnrollmentRegister_AcademicYears_AcademicYearId",
                        column: x => x.AcademicYearId,
                        principalTable: "AcademicYears",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_EnrollmentRegister_StudentWithdrawals_WithdrawalId",
                        column: x => x.WithdrawalId,
                        principalTable: "StudentWithdrawals",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_EnrollmentRegister_Students_StudentId",
                        column: x => x.StudentId,
                        principalTable: "Students",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "WithdrawalClearances",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    WithdrawalId = table.Column<int>(type: "int", nullable: false),
                    DepartmentId = table.Column<int>(type: "int", nullable: false),
                    DepartmentName = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    BlocksApproval = table.Column<bool>(type: "bit", nullable: false),
                    Status = table.Column<byte>(type: "tinyint", nullable: false),
                    Note = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                    DecidedBy = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: true),
                    DecidedByStaffId = table.Column<int>(type: "int", nullable: true),
                    DecidedAt = table.Column<DateTime>(type: "datetime2", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_WithdrawalClearances", x => x.Id);
                    table.CheckConstraint("CK_WithdrawalClearances_Status", "[Status] BETWEEN 1 AND 4");
                    table.ForeignKey(
                        name: "FK_WithdrawalClearances_ClearanceDepartments_DepartmentId",
                        column: x => x.DepartmentId,
                        principalTable: "ClearanceDepartments",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_WithdrawalClearances_StudentWithdrawals_WithdrawalId",
                        column: x => x.WithdrawalId,
                        principalTable: "StudentWithdrawals",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "StudentDocuments",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    StudentId = table.Column<int>(type: "int", nullable: true),
                    ApplicationId = table.Column<int>(type: "int", nullable: true),
                    TypeId = table.Column<int>(type: "int", nullable: false),
                    Status = table.Column<byte>(type: "tinyint", nullable: false),
                    OriginalSeen = table.Column<bool>(type: "bit", nullable: false),
                    IsComputerIssued = table.Column<bool>(type: "bit", nullable: true),
                    DocumentNumber = table.Column<string>(type: "nvarchar(60)", maxLength: 60, nullable: true),
                    ExpiryDate = table.Column<DateOnly>(type: "date", nullable: true),
                    Note = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                    StatusNote = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                    StatusAt = table.Column<DateTime>(type: "datetime2", nullable: true),
                    StatusBy = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: true),
                    FileName = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: true),
                    Extension = table.Column<string>(type: "nvarchar(10)", maxLength: 10, nullable: true),
                    SizeBytes = table.Column<long>(type: "bigint", nullable: true),
                    StoredName = table.Column<string>(type: "nvarchar(32)", maxLength: 32, nullable: true),
                    Sha256 = table.Column<string>(type: "nvarchar(64)", maxLength: 64, nullable: true),
                    UploadedAt = table.Column<DateTime>(type: "datetime2", nullable: true),
                    UploadedBy = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: true),
                    RemovedAt = table.Column<DateTime>(type: "datetime2", nullable: true),
                    RemovedBy = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: true),
                    RemovedReason = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                    CreatedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    UpdatedAt = table.Column<DateTime>(type: "datetime2", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_StudentDocuments", x => x.Id);
                    table.CheckConstraint("CK_StudentDocuments_Owner", "([StudentId] IS NOT NULL AND [ApplicationId] IS NULL) OR ([StudentId] IS NULL AND [ApplicationId] IS NOT NULL)");
                    table.CheckConstraint("CK_StudentDocuments_Status", "[Status] BETWEEN 1 AND 4");
                    table.ForeignKey(
                        name: "FK_StudentDocuments_AdmissionApplications_ApplicationId",
                        column: x => x.ApplicationId,
                        principalTable: "AdmissionApplications",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_StudentDocuments_StudentDocumentTypes_TypeId",
                        column: x => x.TypeId,
                        principalTable: "StudentDocumentTypes",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_StudentDocuments_Students_StudentId",
                        column: x => x.StudentId,
                        principalTable: "Students",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "AspNetUserClaims",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    UserId = table.Column<string>(type: "nvarchar(450)", nullable: false),
                    ClaimType = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    ClaimValue = table.Column<string>(type: "nvarchar(max)", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_AspNetUserClaims", x => x.Id);
                    table.ForeignKey(
                        name: "FK_AspNetUserClaims_AspNetUsers_UserId",
                        column: x => x.UserId,
                        principalTable: "AspNetUsers",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "AspNetUserLogins",
                columns: table => new
                {
                    LoginProvider = table.Column<string>(type: "nvarchar(450)", nullable: false),
                    ProviderKey = table.Column<string>(type: "nvarchar(450)", nullable: false),
                    ProviderDisplayName = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    UserId = table.Column<string>(type: "nvarchar(450)", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_AspNetUserLogins", x => new { x.LoginProvider, x.ProviderKey });
                    table.ForeignKey(
                        name: "FK_AspNetUserLogins_AspNetUsers_UserId",
                        column: x => x.UserId,
                        principalTable: "AspNetUsers",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "AspNetUserRoles",
                columns: table => new
                {
                    UserId = table.Column<string>(type: "nvarchar(450)", nullable: false),
                    RoleId = table.Column<string>(type: "nvarchar(450)", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_AspNetUserRoles", x => new { x.UserId, x.RoleId });
                    table.ForeignKey(
                        name: "FK_AspNetUserRoles_AspNetRoles_RoleId",
                        column: x => x.RoleId,
                        principalTable: "AspNetRoles",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_AspNetUserRoles_AspNetUsers_UserId",
                        column: x => x.UserId,
                        principalTable: "AspNetUsers",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "AspNetUserTokens",
                columns: table => new
                {
                    UserId = table.Column<string>(type: "nvarchar(450)", nullable: false),
                    LoginProvider = table.Column<string>(type: "nvarchar(450)", nullable: false),
                    Name = table.Column<string>(type: "nvarchar(450)", nullable: false),
                    Value = table.Column<string>(type: "nvarchar(max)", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_AspNetUserTokens", x => new { x.UserId, x.LoginProvider, x.Name });
                    table.ForeignKey(
                        name: "FK_AspNetUserTokens_AspNetUsers_UserId",
                        column: x => x.UserId,
                        principalTable: "AspNetUsers",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "ClinicAccountGrants",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    AccountId = table.Column<string>(type: "nvarchar(450)", maxLength: 450, nullable: false),
                    Permission = table.Column<int>(type: "int", nullable: false),
                    Reason = table.Column<string>(type: "nvarchar(300)", maxLength: 300, nullable: false),
                    GrantedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    GrantedBy = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: false),
                    RevokedAt = table.Column<DateTime>(type: "datetime2", nullable: true),
                    RevokedBy = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: true),
                    RevokedReason = table.Column<string>(type: "nvarchar(300)", maxLength: 300, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ClinicAccountGrants", x => x.Id);
                    table.CheckConstraint("CK_ClinicAccountGrants_Permission", "[Permission] BETWEEN 1 AND 99");
                    table.CheckConstraint("CK_ClinicAccountGrants_Revoked", "([RevokedAt] IS NULL AND [RevokedBy] IS NULL AND [RevokedReason] IS NULL) OR ([RevokedAt] IS NOT NULL AND [RevokedBy] IS NOT NULL AND [RevokedReason] IS NOT NULL)");
                    table.ForeignKey(
                        name: "FK_ClinicAccountGrants_AspNetUsers_AccountId",
                        column: x => x.AccountId,
                        principalTable: "AspNetUsers",
                        principalColumn: "Id");
                });

            migrationBuilder.CreateTable(
                name: "ClinicDutyShifts",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    StaffProfileId = table.Column<int>(type: "int", nullable: false),
                    Date = table.Column<DateOnly>(type: "date", nullable: false),
                    StartsAt = table.Column<TimeOnly>(type: "time", nullable: false),
                    EndsAt = table.Column<TimeOnly>(type: "time", nullable: false),
                    Status = table.Column<byte>(type: "tinyint", nullable: false),
                    Unplanned = table.Column<bool>(type: "bit", nullable: false),
                    AbsenceReason = table.Column<string>(type: "nvarchar(300)", maxLength: 300, nullable: true),
                    ReplacesShiftId = table.Column<int>(type: "int", nullable: true),
                    CheckedInAt = table.Column<DateTime>(type: "datetime2", nullable: true),
                    CheckedInBy = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: true),
                    CheckedOutAt = table.Column<DateTime>(type: "datetime2", nullable: true),
                    CheckedOutBy = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: true),
                    Note = table.Column<string>(type: "nvarchar(300)", maxLength: 300, nullable: true),
                    CreatedBy = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: true),
                    UpdatedBy = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: true),
                    CreatedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    UpdatedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    RowVersion = table.Column<byte[]>(type: "rowversion", rowVersion: true, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ClinicDutyShifts", x => x.Id);
                    table.CheckConstraint("CK_ClinicDutyShifts_Absent", "[Status] <> 2 OR ([AbsenceReason] IS NOT NULL AND [CheckedInAt] IS NULL)");
                    table.CheckConstraint("CK_ClinicDutyShifts_NotSelf", "[ReplacesShiftId] IS NULL OR [ReplacesShiftId] <> [Id]");
                    table.CheckConstraint("CK_ClinicDutyShifts_Out", "[CheckedOutAt] IS NULL OR ([CheckedInAt] IS NOT NULL AND [CheckedOutAt] >= [CheckedInAt])");
                    table.CheckConstraint("CK_ClinicDutyShifts_Status", "[Status] BETWEEN 1 AND 3");
                    table.CheckConstraint("CK_ClinicDutyShifts_Times", "[EndsAt] > [StartsAt]");
                    table.ForeignKey(
                        name: "FK_ClinicDutyShifts_ClinicDutyShifts_ReplacesShiftId",
                        column: x => x.ReplacesShiftId,
                        principalTable: "ClinicDutyShifts",
                        principalColumn: "Id");
                    table.ForeignKey(
                        name: "FK_ClinicDutyShifts_ClinicStaffProfiles_StaffProfileId",
                        column: x => x.StaffProfileId,
                        principalTable: "ClinicStaffProfiles",
                        principalColumn: "Id");
                });

            migrationBuilder.CreateTable(
                name: "DutyAssignmentClasses",
                columns: table => new
                {
                    DutyAssignmentId = table.Column<int>(type: "int", nullable: false),
                    SchoolClassId = table.Column<int>(type: "int", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_DutyAssignmentClasses", x => new { x.DutyAssignmentId, x.SchoolClassId });
                    table.ForeignKey(
                        name: "FK_DutyAssignmentClasses_Classes_SchoolClassId",
                        column: x => x.SchoolClassId,
                        principalTable: "Classes",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_DutyAssignmentClasses_DutyAssignments_DutyAssignmentId",
                        column: x => x.DutyAssignmentId,
                        principalTable: "DutyAssignments",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "DutyBackupResponses",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    DutyAssignmentId = table.Column<int>(type: "int", nullable: false),
                    StaffMemberId = table.Column<int>(type: "int", nullable: false),
                    Response = table.Column<int>(type: "int", nullable: false),
                    Note = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                    RecordedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    RecordedBy = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_DutyBackupResponses", x => x.Id);
                    table.ForeignKey(
                        name: "FK_DutyBackupResponses_DutyAssignments_DutyAssignmentId",
                        column: x => x.DutyAssignmentId,
                        principalTable: "DutyAssignments",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_DutyBackupResponses_StaffMembers_StaffMemberId",
                        column: x => x.StaffMemberId,
                        principalTable: "StaffMembers",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "DutyStaffAssignments",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    DutyAssignmentId = table.Column<int>(type: "int", nullable: false),
                    StaffMemberId = table.Column<int>(type: "int", nullable: false),
                    Role = table.Column<int>(type: "int", nullable: false),
                    Attendance = table.Column<int>(type: "int", nullable: false),
                    BackupStatus = table.Column<int>(type: "int", nullable: false),
                    IsCurrent = table.Column<bool>(type: "bit", nullable: false),
                    AssignedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    EndedAt = table.Column<DateTime>(type: "datetime2", nullable: true),
                    EndReason = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: true),
                    AssignedBy = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_DutyStaffAssignments", x => x.Id);
                    table.CheckConstraint("CK_DutyStaffAssignments_Role", "[Role] IN (1, 2)");
                    table.ForeignKey(
                        name: "FK_DutyStaffAssignments_DutyAssignments_DutyAssignmentId",
                        column: x => x.DutyAssignmentId,
                        principalTable: "DutyAssignments",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_DutyStaffAssignments_StaffMembers_StaffMemberId",
                        column: x => x.StaffMemberId,
                        principalTable: "StaffMembers",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "HrRequests",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    StaffMemberId = table.Column<int>(type: "int", nullable: false),
                    Type = table.Column<int>(type: "int", nullable: false),
                    Subject = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: false),
                    Details = table.Column<string>(type: "nvarchar(2000)", maxLength: 2000, nullable: true),
                    StaffDocumentTypeId = table.Column<int>(type: "int", nullable: true),
                    DutyAssignmentId = table.Column<int>(type: "int", nullable: true),
                    Status = table.Column<int>(type: "int", nullable: false),
                    SubmittedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    LastSubmittedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    DecidedAt = table.Column<DateTime>(type: "datetime2", nullable: true),
                    DecidedBy = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: true),
                    DecidedByStaffId = table.Column<int>(type: "int", nullable: true),
                    DecisionNote = table.Column<string>(type: "nvarchar(1000)", maxLength: 1000, nullable: true),
                    CreatedBy = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: true),
                    CreatedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    UpdatedAt = table.Column<DateTime>(type: "datetime2", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_HrRequests", x => x.Id);
                    table.CheckConstraint("CK_HrRequests_Status", "[Status] BETWEEN 1 AND 5");
                    table.CheckConstraint("CK_HrRequests_Type", "[Type] BETWEEN 1 AND 7");
                    table.ForeignKey(
                        name: "FK_HrRequests_DutyAssignments_DutyAssignmentId",
                        column: x => x.DutyAssignmentId,
                        principalTable: "DutyAssignments",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_HrRequests_StaffDocumentTypes_StaffDocumentTypeId",
                        column: x => x.StaffDocumentTypeId,
                        principalTable: "StaffDocumentTypes",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_HrRequests_StaffMembers_StaffMemberId",
                        column: x => x.StaffMemberId,
                        principalTable: "StaffMembers",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "MorningRevisionRecords",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    DutyAssignmentId = table.Column<int>(type: "int", nullable: false),
                    SchoolClassId = table.Column<int>(type: "int", nullable: false),
                    TeacherId = table.Column<int>(type: "int", nullable: false),
                    Lesson = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: false),
                    EntryTime = table.Column<TimeOnly>(type: "time", nullable: true),
                    ExitTime = table.Column<TimeOnly>(type: "time", nullable: true),
                    CreatedBy = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: true),
                    UpdatedBy = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: true),
                    CreatedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    UpdatedAt = table.Column<DateTime>(type: "datetime2", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_MorningRevisionRecords", x => x.Id);
                    table.CheckConstraint("CK_MorningRevision_ExitAfterEntry", "[EntryTime] IS NULL OR [ExitTime] IS NULL OR [ExitTime] > [EntryTime]");
                    table.ForeignKey(
                        name: "FK_MorningRevisionRecords_Classes_SchoolClassId",
                        column: x => x.SchoolClassId,
                        principalTable: "Classes",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_MorningRevisionRecords_DutyAssignments_DutyAssignmentId",
                        column: x => x.DutyAssignmentId,
                        principalTable: "DutyAssignments",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_MorningRevisionRecords_StaffMembers_TeacherId",
                        column: x => x.TeacherId,
                        principalTable: "StaffMembers",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "TeacherWorkloadAssignments",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    TeacherId = table.Column<int>(type: "int", nullable: false),
                    WeekStart = table.Column<DateOnly>(type: "date", nullable: false),
                    Category = table.Column<int>(type: "int", nullable: false),
                    Periods = table.Column<int>(type: "int", nullable: false),
                    SchoolClassId = table.Column<int>(type: "int", nullable: true),
                    DutyAssignmentId = table.Column<int>(type: "int", nullable: true),
                    Description = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: true),
                    Day = table.Column<int>(type: "int", nullable: true),
                    TimeSlotId = table.Column<int>(type: "int", nullable: true),
                    CreatedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    UpdatedAt = table.Column<DateTime>(type: "datetime2", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_TeacherWorkloadAssignments", x => x.Id);
                    table.CheckConstraint("CK_TeacherWorkloadAssignments_Category", "[Category] BETWEEN 1 AND 4");
                    table.CheckConstraint("CK_TeacherWorkloadAssignments_ClassNeedsClass", "[Category] <> 1 OR [SchoolClassId] IS NOT NULL");
                    table.CheckConstraint("CK_TeacherWorkloadAssignments_DutyLink", "[DutyAssignmentId] IS NULL OR [Category] = 3");
                    table.CheckConstraint("CK_TeacherWorkloadAssignments_Periods", "[Periods] BETWEEN 1 AND 24");
                    table.CheckConstraint("CK_TeacherWorkloadAssignments_Slot", "([Day] IS NULL AND [TimeSlotId] IS NULL) OR ([Day] BETWEEN 0 AND 4 AND [TimeSlotId] IS NOT NULL AND [Periods] = 1)");
                    table.ForeignKey(
                        name: "FK_TeacherWorkloadAssignments_Classes_SchoolClassId",
                        column: x => x.SchoolClassId,
                        principalTable: "Classes",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_TeacherWorkloadAssignments_DutyAssignments_DutyAssignmentId",
                        column: x => x.DutyAssignmentId,
                        principalTable: "DutyAssignments",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_TeacherWorkloadAssignments_StaffMembers_TeacherId",
                        column: x => x.TeacherId,
                        principalTable: "StaffMembers",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_TeacherWorkloadAssignments_TimeSlots_TimeSlotId",
                        column: x => x.TimeSlotId,
                        principalTable: "TimeSlots",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "FloorLessonChecks",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    SessionId = table.Column<int>(type: "int", nullable: false),
                    CheckNumber = table.Column<int>(type: "int", nullable: false),
                    ScheduledTime = table.Column<TimeOnly>(type: "time", nullable: false),
                    SubmittedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    SubmittedByStaffId = table.Column<int>(type: "int", nullable: true),
                    SubmittedBy = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: true),
                    TeacherArrival = table.Column<int>(type: "int", nullable: true),
                    TeacherArrivedAt = table.Column<TimeOnly>(type: "time", nullable: true),
                    MaterialsReady = table.Column<bool>(type: "bit", nullable: true),
                    AttendanceTaken = table.Column<int>(type: "int", nullable: true),
                    ClassroomReady = table.Column<bool>(type: "bit", nullable: true),
                    ReadinessIssue = table.Column<string>(type: "nvarchar(1000)", maxLength: 1000, nullable: true),
                    NeedsAssistance = table.Column<bool>(type: "bit", nullable: true),
                    AssistanceDetails = table.Column<string>(type: "nvarchar(1000)", maxLength: 1000, nullable: true),
                    ClassroomStable = table.Column<bool>(type: "bit", nullable: true),
                    TeachingProperly = table.Column<bool>(type: "bit", nullable: true),
                    LessonProgressing = table.Column<bool>(type: "bit", nullable: true),
                    ProgressNotes = table.Column<string>(type: "nvarchar(1000)", maxLength: 1000, nullable: true),
                    ClassroomClean = table.Column<bool>(type: "bit", nullable: true),
                    CleanlinessIssue = table.Column<string>(type: "nvarchar(1000)", maxLength: 1000, nullable: true),
                    EverythingInOrder = table.Column<bool>(type: "bit", nullable: true),
                    ProblemsOccurred = table.Column<bool>(type: "bit", nullable: true),
                    ProblemDetails = table.Column<string>(type: "nvarchar(1000)", maxLength: 1000, nullable: true),
                    TeacherPresent = table.Column<bool>(type: "bit", nullable: true),
                    Notes = table.Column<string>(type: "nvarchar(1000)", maxLength: 1000, nullable: true),
                    IssueCount = table.Column<int>(type: "int", nullable: false),
                    UpdatedAt = table.Column<DateTime>(type: "datetime2", nullable: true),
                    UpdatedByStaffId = table.Column<int>(type: "int", nullable: true),
                    UpdatedBy = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: true),
                    EditCount = table.Column<int>(type: "int", nullable: false),
                    VoidedAt = table.Column<DateTime>(type: "datetime2", nullable: true),
                    VoidedByStaffId = table.Column<int>(type: "int", nullable: true),
                    VoidedBy = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: true),
                    VoidReason = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_FloorLessonChecks", x => x.Id);
                    table.CheckConstraint("CK_FloorLessonChecks_LateHasTime", "[TeacherArrivedAt] IS NULL OR [TeacherArrival] = 2");
                    table.CheckConstraint("CK_FloorLessonChecks_Number", "[CheckNumber] BETWEEN 1 AND 3");
                    table.CheckConstraint("CK_FloorLessonChecks_VoidHasReason", "[VoidedAt] IS NULL OR [VoidReason] IS NOT NULL");
                    table.ForeignKey(
                        name: "FK_FloorLessonChecks_FloorLessonSessions_SessionId",
                        column: x => x.SessionId,
                        principalTable: "FloorLessonSessions",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_FloorLessonChecks_StaffMembers_SubmittedByStaffId",
                        column: x => x.SubmittedByStaffId,
                        principalTable: "StaffMembers",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_FloorLessonChecks_StaffMembers_UpdatedByStaffId",
                        column: x => x.UpdatedByStaffId,
                        principalTable: "StaffMembers",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_FloorLessonChecks_StaffMembers_VoidedByStaffId",
                        column: x => x.VoidedByStaffId,
                        principalTable: "StaffMembers",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "FloorLessonExits",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    SessionId = table.Column<int>(type: "int", nullable: false),
                    StudentCount = table.Column<int>(type: "int", nullable: false),
                    Destination = table.Column<int>(type: "int", nullable: false),
                    DestinationName = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    ExitTime = table.Column<TimeOnly>(type: "time", nullable: false),
                    Notes = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                    RecordedByStaffId = table.Column<int>(type: "int", nullable: true),
                    RecordedBy = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: true),
                    CreatedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    UpdatedAt = table.Column<DateTime>(type: "datetime2", nullable: true),
                    UpdatedByStaffId = table.Column<int>(type: "int", nullable: true),
                    UpdatedBy = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: true),
                    EditCount = table.Column<int>(type: "int", nullable: false),
                    VoidedAt = table.Column<DateTime>(type: "datetime2", nullable: true),
                    VoidedByStaffId = table.Column<int>(type: "int", nullable: true),
                    VoidedBy = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: true),
                    VoidReason = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_FloorLessonExits", x => x.Id);
                    table.CheckConstraint("CK_FloorLessonExits_Count", "[StudentCount] BETWEEN 1 AND 60");
                    table.CheckConstraint("CK_FloorLessonExits_VoidHasReason", "[VoidedAt] IS NULL OR [VoidReason] IS NOT NULL");
                    table.ForeignKey(
                        name: "FK_FloorLessonExits_FloorLessonSessions_SessionId",
                        column: x => x.SessionId,
                        principalTable: "FloorLessonSessions",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_FloorLessonExits_StaffMembers_RecordedByStaffId",
                        column: x => x.RecordedByStaffId,
                        principalTable: "StaffMembers",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_FloorLessonExits_StaffMembers_UpdatedByStaffId",
                        column: x => x.UpdatedByStaffId,
                        principalTable: "StaffMembers",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_FloorLessonExits_StaffMembers_VoidedByStaffId",
                        column: x => x.VoidedByStaffId,
                        principalTable: "StaffMembers",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "FloorReportEvents",
                columns: table => new
                {
                    Id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    FloorReportId = table.Column<int>(type: "int", nullable: false),
                    Action = table.Column<int>(type: "int", nullable: false),
                    StatusAfter = table.Column<int>(type: "int", nullable: false),
                    RecipientAfter = table.Column<int>(type: "int", nullable: true),
                    RecipientStaffIdAfter = table.Column<int>(type: "int", nullable: true),
                    Note = table.Column<string>(type: "nvarchar(1000)", maxLength: 1000, nullable: true),
                    ByStaffId = table.Column<int>(type: "int", nullable: true),
                    By = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: true),
                    At = table.Column<DateTime>(type: "datetime2", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_FloorReportEvents", x => x.Id);
                    table.ForeignKey(
                        name: "FK_FloorReportEvents_FloorReports_FloorReportId",
                        column: x => x.FloorReportId,
                        principalTable: "FloorReports",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "FloorStaffClasses",
                columns: table => new
                {
                    FloorStaffAssignmentId = table.Column<int>(type: "int", nullable: false),
                    SchoolClassId = table.Column<int>(type: "int", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_FloorStaffClasses", x => new { x.FloorStaffAssignmentId, x.SchoolClassId });
                    table.ForeignKey(
                        name: "FK_FloorStaffClasses_Classes_SchoolClassId",
                        column: x => x.SchoolClassId,
                        principalTable: "Classes",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_FloorStaffClasses_FloorStaffAssignments_FloorStaffAssignmentId",
                        column: x => x.FloorStaffAssignmentId,
                        principalTable: "FloorStaffAssignments",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "FloorTicketEvents",
                columns: table => new
                {
                    Id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    FloorTicketId = table.Column<int>(type: "int", nullable: false),
                    Action = table.Column<int>(type: "int", nullable: false),
                    StatusAfter = table.Column<int>(type: "int", nullable: false),
                    AssignedAfterId = table.Column<int>(type: "int", nullable: true),
                    Note = table.Column<string>(type: "nvarchar(1000)", maxLength: 1000, nullable: true),
                    ByStaffId = table.Column<int>(type: "int", nullable: true),
                    By = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: true),
                    At = table.Column<DateTime>(type: "datetime2", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_FloorTicketEvents", x => x.Id);
                    table.ForeignKey(
                        name: "FK_FloorTicketEvents_FloorTickets_FloorTicketId",
                        column: x => x.FloorTicketId,
                        principalTable: "FloorTickets",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "IncidentActions",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    IncidentId = table.Column<int>(type: "int", nullable: false),
                    SortOrder = table.Column<int>(type: "int", nullable: false),
                    ActionItem = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: false),
                    Finding = table.Column<string>(type: "nvarchar(4000)", maxLength: 4000, nullable: false),
                    Details = table.Column<string>(type: "nvarchar(4000)", maxLength: 4000, nullable: true),
                    Status = table.Column<int>(type: "int", nullable: false),
                    UpdatedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    UpdatedBy = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_IncidentActions", x => x.Id);
                    table.CheckConstraint("CK_IncidentActions_Status", "[Status] BETWEEN 1 AND 5");
                    table.ForeignKey(
                        name: "FK_IncidentActions_Incidents_IncidentId",
                        column: x => x.IncidentId,
                        principalTable: "Incidents",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "IncidentHistory",
                columns: table => new
                {
                    Id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    IncidentId = table.Column<int>(type: "int", nullable: false),
                    Action = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    Details = table.Column<string>(type: "nvarchar(2000)", maxLength: 2000, nullable: true),
                    At = table.Column<DateTime>(type: "datetime2", nullable: false),
                    By = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_IncidentHistory", x => x.Id);
                    table.ForeignKey(
                        name: "FK_IncidentHistory_Incidents_IncidentId",
                        column: x => x.IncidentId,
                        principalTable: "Incidents",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "IncidentStudents",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    IncidentId = table.Column<int>(type: "int", nullable: false),
                    StudentId = table.Column<int>(type: "int", nullable: false),
                    SchoolClassId = table.Column<int>(type: "int", nullable: false),
                    Role = table.Column<int>(type: "int", nullable: false),
                    RoleOther = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true),
                    Involvement = table.Column<string>(type: "nvarchar(4000)", maxLength: 4000, nullable: false),
                    SortOrder = table.Column<int>(type: "int", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_IncidentStudents", x => x.Id);
                    table.CheckConstraint("CK_IncidentStudents_Role", "[Role] BETWEEN 1 AND 5");
                    table.ForeignKey(
                        name: "FK_IncidentStudents_Classes_SchoolClassId",
                        column: x => x.SchoolClassId,
                        principalTable: "Classes",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_IncidentStudents_Incidents_IncidentId",
                        column: x => x.IncidentId,
                        principalTable: "Incidents",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_IncidentStudents_Students_StudentId",
                        column: x => x.StudentId,
                        principalTable: "Students",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "IncidentTimelineEntries",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    IncidentId = table.Column<int>(type: "int", nullable: false),
                    SortOrder = table.Column<int>(type: "int", nullable: false),
                    TimePeriod = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: false),
                    Time = table.Column<TimeOnly>(type: "time", nullable: true),
                    Location = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: false),
                    OthersPresent = table.Column<string>(type: "nvarchar(300)", maxLength: 300, nullable: true),
                    Account = table.Column<string>(type: "nvarchar(4000)", maxLength: 4000, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_IncidentTimelineEntries", x => x.Id);
                    table.ForeignKey(
                        name: "FK_IncidentTimelineEntries_Incidents_IncidentId",
                        column: x => x.IncidentId,
                        principalTable: "Incidents",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "TaskAttachments",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    TaskId = table.Column<int>(type: "int", nullable: true),
                    Purpose = table.Column<int>(type: "int", nullable: false),
                    StagingKey = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    FileName = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: false),
                    Extension = table.Column<string>(type: "nvarchar(10)", maxLength: 10, nullable: false),
                    SizeBytes = table.Column<long>(type: "bigint", nullable: false),
                    StoredName = table.Column<string>(type: "nvarchar(64)", maxLength: 64, nullable: false),
                    Sha256 = table.Column<string>(type: "nvarchar(64)", maxLength: 64, nullable: false),
                    UploadedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    UploadedBy = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_TaskAttachments", x => x.Id);
                    table.CheckConstraint("CK_TaskAttachments_Purpose", "[Purpose] = 1");
                    table.ForeignKey(
                        name: "FK_TaskAttachments_ManagementTasks_TaskId",
                        column: x => x.TaskId,
                        principalTable: "ManagementTasks",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "SchoolPolicyAttachments",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    PolicyId = table.Column<int>(type: "int", nullable: false),
                    FileName = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: false),
                    Extension = table.Column<string>(type: "nvarchar(10)", maxLength: 10, nullable: false),
                    SizeBytes = table.Column<long>(type: "bigint", nullable: false),
                    StoredName = table.Column<string>(type: "char(32)", unicode: false, fixedLength: true, maxLength: 32, nullable: false),
                    Sha256 = table.Column<string>(type: "char(64)", unicode: false, fixedLength: true, maxLength: 64, nullable: false),
                    UploadedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    UploadedBy = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: true),
                    RemovedAt = table.Column<DateTime>(type: "datetime2", nullable: true),
                    RemovedBy = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_SchoolPolicyAttachments", x => x.Id);
                    table.CheckConstraint("CK_SchoolPolicyAttachments_Size", "[SizeBytes] > 0");
                    table.ForeignKey(
                        name: "FK_SchoolPolicyAttachments_SchoolPolicies_PolicyId",
                        column: x => x.PolicyId,
                        principalTable: "SchoolPolicies",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "StaffAttendanceCorrections",
                columns: table => new
                {
                    Id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    StaffAttendanceRecordId = table.Column<int>(type: "int", nullable: false),
                    Before = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    After = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    Reason = table.Column<string>(type: "nvarchar(300)", maxLength: 300, nullable: true),
                    CorrectedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    CorrectedBy = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_StaffAttendanceCorrections", x => x.Id);
                    table.ForeignKey(
                        name: "FK_StaffAttendanceCorrections_StaffAttendanceRecords_StaffAttendanceRecordId",
                        column: x => x.StaffAttendanceRecordId,
                        principalTable: "StaffAttendanceRecords",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "StaffDocumentEvents",
                columns: table => new
                {
                    Id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    StaffDocumentId = table.Column<int>(type: "int", nullable: false),
                    Action = table.Column<int>(type: "int", nullable: false),
                    Note = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                    Actor = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: true),
                    ActorStaffId = table.Column<int>(type: "int", nullable: true),
                    At = table.Column<DateTime>(type: "datetime2", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_StaffDocumentEvents", x => x.Id);
                    table.ForeignKey(
                        name: "FK_StaffDocumentEvents_StaffDocuments_StaffDocumentId",
                        column: x => x.StaffDocumentId,
                        principalTable: "StaffDocuments",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "StaffQualifications",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    StaffMemberId = table.Column<int>(type: "int", nullable: false),
                    Title = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: false),
                    DegreeType = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true),
                    Faculty = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: true),
                    Specialization = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: true),
                    Institution = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: true),
                    GraduationYear = table.Column<int>(type: "int", nullable: true),
                    Grade = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: true),
                    Notes = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                    OriginalText = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                    Source = table.Column<string>(type: "nvarchar(300)", maxLength: 300, nullable: true),
                    ArabicText = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                    VerificationStatus = table.Column<int>(type: "int", nullable: false, defaultValue: 2),
                    VerificationNote = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                    SupportingDocumentId = table.Column<int>(type: "int", nullable: true),
                    DocumentReference = table.Column<string>(type: "nvarchar(300)", maxLength: 300, nullable: true),
                    VerifiedAt = table.Column<DateTime>(type: "datetime2", nullable: true),
                    VerifiedBy = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: true),
                    SourceValueId = table.Column<int>(type: "int", nullable: true),
                    SortOrder = table.Column<int>(type: "int", nullable: false),
                    CreatedBy = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: true),
                    UpdatedBy = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: true),
                    CreatedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    UpdatedAt = table.Column<DateTime>(type: "datetime2", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_StaffQualifications", x => x.Id);
                    table.CheckConstraint("CK_StaffQualifications_Status", "[VerificationStatus] BETWEEN 1 AND 4");
                    table.CheckConstraint("CK_StaffQualifications_Year", "[GraduationYear] IS NULL OR [GraduationYear] BETWEEN 1940 AND 2100");
                    table.ForeignKey(
                        name: "FK_StaffQualifications_StaffDocuments_SupportingDocumentId",
                        column: x => x.SupportingDocumentId,
                        principalTable: "StaffDocuments",
                        principalColumn: "Id");
                    table.ForeignKey(
                        name: "FK_StaffQualifications_StaffMembers_StaffMemberId",
                        column: x => x.StaffMemberId,
                        principalTable: "StaffMembers",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_StaffQualifications_StaffSourceValues_SourceValueId",
                        column: x => x.SourceValueId,
                        principalTable: "StaffSourceValues",
                        principalColumn: "Id");
                });

            migrationBuilder.CreateTable(
                name: "StudentArrivalCorrections",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    StudentArrivalRecordId = table.Column<int>(type: "int", nullable: false),
                    Before = table.Column<string>(type: "nvarchar(600)", maxLength: 600, nullable: false),
                    After = table.Column<string>(type: "nvarchar(600)", maxLength: 600, nullable: false),
                    Reason = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: false),
                    CorrectedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    CorrectedBy = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_StudentArrivalCorrections", x => x.Id);
                    table.ForeignKey(
                        name: "FK_StudentArrivalCorrections_StudentArrivalRecords_StudentArrivalRecordId",
                        column: x => x.StudentArrivalRecordId,
                        principalTable: "StudentArrivalRecords",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "TeachingRosterDepartments",
                columns: table => new
                {
                    TeachingRosterEntryId = table.Column<int>(type: "int", nullable: false),
                    DepartmentId = table.Column<int>(type: "int", nullable: false),
                    DepartmentSubcategoryId = table.Column<int>(type: "int", nullable: true),
                    SourcePart = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_TeachingRosterDepartments", x => new { x.TeachingRosterEntryId, x.DepartmentId });
                    table.ForeignKey(
                        name: "FK_TeachingRosterDepartments_DepartmentSubcategories_DepartmentSubcategoryId",
                        column: x => x.DepartmentSubcategoryId,
                        principalTable: "DepartmentSubcategories",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_TeachingRosterDepartments_Departments_DepartmentId",
                        column: x => x.DepartmentId,
                        principalTable: "Departments",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_TeachingRosterDepartments_TeachingRosterEntries_TeachingRosterEntryId",
                        column: x => x.TeachingRosterEntryId,
                        principalTable: "TeachingRosterEntries",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "TeachingRosterReviewItems",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    SourceKey = table.Column<string>(type: "varchar(120)", unicode: false, maxLength: 120, nullable: false),
                    TeachingRosterEntryId = table.Column<int>(type: "int", nullable: false),
                    Kind = table.Column<int>(type: "int", nullable: false),
                    Field = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: true),
                    SourceValue = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: true),
                    ObservedValue = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: true),
                    Note = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: false),
                    IsResolved = table.Column<bool>(type: "bit", nullable: false),
                    CreatedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    ResolvedAt = table.Column<DateTime>(type: "datetime2", nullable: true),
                    Resolution = table.Column<string>(type: "nvarchar(300)", maxLength: 300, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_TeachingRosterReviewItems", x => x.Id);
                    table.CheckConstraint("CK_TeachingRosterReview_Kind", "[Kind] BETWEEN 1 AND 7");
                    table.ForeignKey(
                        name: "FK_TeachingRosterReviewItems_TeachingRosterEntries_TeachingRosterEntryId",
                        column: x => x.TeachingRosterEntryId,
                        principalTable: "TeachingRosterEntries",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "AcademicMaterialRecords",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    BelongingsRecordId = table.Column<int>(type: "int", nullable: false),
                    DepartmentId = table.Column<int>(type: "int", nullable: false),
                    Subject = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    Book = table.Column<int>(type: "int", nullable: true),
                    CopyBook = table.Column<int>(type: "int", nullable: true),
                    Homework = table.Column<int>(type: "int", nullable: true),
                    HomeworkSubmittedAt = table.Column<DateTime>(type: "datetime2", nullable: true),
                    HomeworkNote = table.Column<string>(type: "nvarchar(300)", maxLength: 300, nullable: true),
                    TimetableAssignmentId = table.Column<int>(type: "int", nullable: true),
                    PeriodNumber = table.Column<int>(type: "int", nullable: true),
                    PeriodName = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: true),
                    LessonStart = table.Column<TimeOnly>(type: "time", nullable: true),
                    LessonEnd = table.Column<TimeOnly>(type: "time", nullable: true),
                    TeacherId = table.Column<int>(type: "int", nullable: true),
                    TeacherName = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: true),
                    Notes = table.Column<string>(type: "nvarchar(300)", maxLength: 300, nullable: true),
                    RecordedBy = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: true),
                    UpdatedBy = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: true),
                    CreatedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    UpdatedAt = table.Column<DateTime>(type: "datetime2", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_AcademicMaterialRecords", x => x.Id);
                    table.CheckConstraint("CK_AcademicMaterials_Book", "[Book] IS NULL OR [Book] BETWEEN 1 AND 3");
                    table.CheckConstraint("CK_AcademicMaterials_CopyBook", "[CopyBook] IS NULL OR [CopyBook] BETWEEN 1 AND 3");
                    table.CheckConstraint("CK_AcademicMaterials_Homework", "[Homework] IS NULL OR [Homework] IN (2, 3)");
                    table.CheckConstraint("CK_AcademicMaterials_HomeworkNote", "[HomeworkNote] IS NULL OR [Homework] IN (2, 3)");
                    table.CheckConstraint("CK_AcademicMaterials_HomeworkSubmittedAt", "([Homework] = 2 AND [HomeworkSubmittedAt] IS NOT NULL) OR (([Homework] IS NULL OR [Homework] <> 2) AND [HomeworkSubmittedAt] IS NULL)");
                    table.ForeignKey(
                        name: "FK_AcademicMaterialRecords_BelongingsRecords_BelongingsRecordId",
                        column: x => x.BelongingsRecordId,
                        principalTable: "BelongingsRecords",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_AcademicMaterialRecords_Departments_DepartmentId",
                        column: x => x.DepartmentId,
                        principalTable: "Departments",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_AcademicMaterialRecords_TimetableAssignments_TimetableAssignmentId",
                        column: x => x.TimetableAssignmentId,
                        principalTable: "TimetableAssignments",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "ActivitySessionCoverage",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    Kind = table.Column<int>(type: "int", nullable: false),
                    TimetableAssignmentId = table.Column<int>(type: "int", nullable: true),
                    ActivityScheduleId = table.Column<int>(type: "int", nullable: true),
                    SessionDate = table.Column<DateOnly>(type: "date", nullable: false),
                    Status = table.Column<int>(type: "int", nullable: false),
                    UpdatedBy = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: true),
                    CreatedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    UpdatedAt = table.Column<DateTime>(type: "datetime2", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ActivitySessionCoverage", x => x.Id);
                    table.CheckConstraint("CK_ActivitySessionCoverage_Link", "([Kind] = 1 AND [TimetableAssignmentId] IS NOT NULL AND [ActivityScheduleId] IS NULL) OR ([Kind] = 2 AND [ActivityScheduleId] IS NOT NULL AND [TimetableAssignmentId] IS NULL)");
                    table.CheckConstraint("CK_ActivitySessionCoverage_Status", "[Status] BETWEEN 1 AND 3");
                    table.ForeignKey(
                        name: "FK_ActivitySessionCoverage_ActivitySchedule_ActivityScheduleId",
                        column: x => x.ActivityScheduleId,
                        principalTable: "ActivitySchedule",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_ActivitySessionCoverage_TimetableAssignments_TimetableAssignmentId",
                        column: x => x.TimetableAssignmentId,
                        principalTable: "TimetableAssignments",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "AttendanceAlerts",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    Type = table.Column<int>(type: "int", nullable: false),
                    Key = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    StudentId = table.Column<int>(type: "int", nullable: false),
                    SchoolClassId = table.Column<int>(type: "int", nullable: false),
                    FirstDate = table.Column<DateOnly>(type: "date", nullable: false),
                    LastDate = table.Column<DateOnly>(type: "date", nullable: false),
                    DayCount = table.Column<int>(type: "int", nullable: false),
                    AbsenceDates = table.Column<string>(type: "nvarchar(2000)", maxLength: 2000, nullable: true),
                    TimetableAssignmentId = table.Column<int>(type: "int", nullable: true),
                    Status = table.Column<int>(type: "int", nullable: false),
                    ResolvedAt = table.Column<DateTime>(type: "datetime2", nullable: true),
                    ResolvedBy = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: true),
                    Resolution = table.Column<string>(type: "nvarchar(1000)", maxLength: 1000, nullable: true),
                    CreatedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    UpdatedAt = table.Column<DateTime>(type: "datetime2", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_AttendanceAlerts", x => x.Id);
                    table.CheckConstraint("CK_AttendanceAlerts_Dates", "[LastDate] >= [FirstDate]");
                    table.CheckConstraint("CK_AttendanceAlerts_SessionLink", "[Type] <> 2 OR [TimetableAssignmentId] IS NOT NULL");
                    table.ForeignKey(
                        name: "FK_AttendanceAlerts_Classes_SchoolClassId",
                        column: x => x.SchoolClassId,
                        principalTable: "Classes",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_AttendanceAlerts_Students_StudentId",
                        column: x => x.StudentId,
                        principalTable: "Students",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_AttendanceAlerts_TimetableAssignments_TimetableAssignmentId",
                        column: x => x.TimetableAssignmentId,
                        principalTable: "TimetableAssignments",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "PeSessionDetails",
                columns: table => new
                {
                    TimetableAssignmentId = table.Column<int>(type: "int", nullable: false),
                    CoTeacherId = table.Column<int>(type: "int", nullable: true),
                    Facility = table.Column<int>(type: "int", nullable: true),
                    Activity = table.Column<string>(type: "nvarchar(300)", maxLength: 300, nullable: true),
                    Notes = table.Column<string>(type: "nvarchar(2000)", maxLength: 2000, nullable: true),
                    UpdatedBy = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: true),
                    CreatedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    UpdatedAt = table.Column<DateTime>(type: "datetime2", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_PeSessionDetails", x => x.TimetableAssignmentId);
                    table.CheckConstraint("CK_PeSessionDetails_Facility", "[Facility] IS NULL OR [Facility] BETWEEN 1 AND 3");
                    table.ForeignKey(
                        name: "FK_PeSessionDetails_StaffMembers_CoTeacherId",
                        column: x => x.CoTeacherId,
                        principalTable: "StaffMembers",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.SetNull);
                    table.ForeignKey(
                        name: "FK_PeSessionDetails_TimetableAssignments_TimetableAssignmentId",
                        column: x => x.TimetableAssignmentId,
                        principalTable: "TimetableAssignments",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "PtcSubstituteAssignments",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    PtcClassScheduleId = table.Column<int>(type: "int", nullable: false),
                    OriginalTeacherStaffMemberId = table.Column<int>(type: "int", nullable: false),
                    SubstituteTeacherStaffMemberId = table.Column<int>(type: "int", nullable: false),
                    StartTime = table.Column<TimeOnly>(type: "time", nullable: false),
                    EndTime = table.Column<TimeOnly>(type: "time", nullable: false),
                    Reason = table.Column<string>(type: "nvarchar(300)", maxLength: 300, nullable: true),
                    TimetableAssignmentId = table.Column<int>(type: "int", nullable: true),
                    Notes = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                    Status = table.Column<int>(type: "int", nullable: false),
                    AssignedBy = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: true),
                    CancelledAt = table.Column<DateTime>(type: "datetime2", nullable: true),
                    CancelledBy = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: true),
                    CreatedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    UpdatedAt = table.Column<DateTime>(type: "datetime2", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_PtcSubstituteAssignments", x => x.Id);
                    table.CheckConstraint("CK_PtcSubstitutes_Cancelled", "([Status] = 2 AND [CancelledAt] IS NOT NULL) OR ([Status] <> 2 AND [CancelledAt] IS NULL)");
                    table.CheckConstraint("CK_PtcSubstitutes_EndAfterStart", "[EndTime] > [StartTime]");
                    table.CheckConstraint("CK_PtcSubstitutes_NotSelf", "[OriginalTeacherStaffMemberId] <> [SubstituteTeacherStaffMemberId]");
                    table.CheckConstraint("CK_PtcSubstitutes_Status", "[Status] BETWEEN 1 AND 2");
                    table.ForeignKey(
                        name: "FK_PtcSubstituteAssignments_PtcClassSchedules_PtcClassScheduleId",
                        column: x => x.PtcClassScheduleId,
                        principalTable: "PtcClassSchedules",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_PtcSubstituteAssignments_StaffMembers_OriginalTeacherStaffMemberId",
                        column: x => x.OriginalTeacherStaffMemberId,
                        principalTable: "StaffMembers",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_PtcSubstituteAssignments_StaffMembers_SubstituteTeacherStaffMemberId",
                        column: x => x.SubstituteTeacherStaffMemberId,
                        principalTable: "StaffMembers",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_PtcSubstituteAssignments_TimetableAssignments_TimetableAssignmentId",
                        column: x => x.TimetableAssignmentId,
                        principalTable: "TimetableAssignments",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.SetNull);
                });

            migrationBuilder.CreateTable(
                name: "SessionAttendanceRecords",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    StudentId = table.Column<int>(type: "int", nullable: false),
                    TimetableAssignmentId = table.Column<int>(type: "int", nullable: false),
                    SessionDate = table.Column<DateOnly>(type: "date", nullable: false),
                    SchoolClassId = table.Column<int>(type: "int", nullable: false),
                    Status = table.Column<int>(type: "int", nullable: false),
                    Notes = table.Column<string>(type: "nvarchar(300)", maxLength: 300, nullable: true),
                    RecordedBy = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: true),
                    UpdatedBy = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: true),
                    CreatedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    UpdatedAt = table.Column<DateTime>(type: "datetime2", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_SessionAttendanceRecords", x => x.Id);
                    table.CheckConstraint("CK_SessionAttendance_Status", "[Status] BETWEEN 1 AND 4");
                    table.ForeignKey(
                        name: "FK_SessionAttendanceRecords_Classes_SchoolClassId",
                        column: x => x.SchoolClassId,
                        principalTable: "Classes",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_SessionAttendanceRecords_Students_StudentId",
                        column: x => x.StudentId,
                        principalTable: "Students",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_SessionAttendanceRecords_TimetableAssignments_TimetableAssignmentId",
                        column: x => x.TimetableAssignmentId,
                        principalTable: "TimetableAssignments",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "SessionCancellations",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    TimetableAssignmentId = table.Column<int>(type: "int", nullable: false),
                    SessionDate = table.Column<DateOnly>(type: "date", nullable: false),
                    Reason = table.Column<string>(type: "nvarchar(300)", maxLength: 300, nullable: false),
                    CancelledBy = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: true),
                    CancelledAt = table.Column<DateTime>(type: "datetime2", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_SessionCancellations", x => x.Id);
                    table.ForeignKey(
                        name: "FK_SessionCancellations_TimetableAssignments_TimetableAssignmentId",
                        column: x => x.TimetableAssignmentId,
                        principalTable: "TimetableAssignments",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "HrPermissionGrants",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    Permission = table.Column<int>(type: "int", nullable: false),
                    GranteeKind = table.Column<int>(type: "int", nullable: false),
                    StaffMemberId = table.Column<int>(type: "int", nullable: true),
                    StaffPositionId = table.Column<int>(type: "int", nullable: true),
                    RoleType = table.Column<int>(type: "int", nullable: true),
                    Scope = table.Column<int>(type: "int", nullable: false),
                    GrantedBy = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: true),
                    RevokedAt = table.Column<DateTime>(type: "datetime2", nullable: true),
                    RevokedBy = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: true),
                    CreatedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    UpdatedAt = table.Column<DateTime>(type: "datetime2", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_HrPermissionGrants", x => x.Id);
                    table.CheckConstraint("CK_HrPermissionGrants_Grantee", "([GranteeKind] = 1 AND [StaffMemberId] IS NOT NULL AND [StaffPositionId] IS NULL AND [RoleType] IS NULL) OR ([GranteeKind] = 2 AND [StaffPositionId] IS NOT NULL AND [StaffMemberId] IS NULL AND [RoleType] IS NULL) OR ([GranteeKind] = 3 AND [RoleType] IS NOT NULL AND [StaffMemberId] IS NULL AND [StaffPositionId] IS NULL)");
                    table.CheckConstraint("CK_HrPermissionGrants_Scope", "[Scope] BETWEEN 1 AND 3");
                    table.ForeignKey(
                        name: "FK_HrPermissionGrants_StaffMembers_StaffMemberId",
                        column: x => x.StaffMemberId,
                        principalTable: "StaffMembers",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_HrPermissionGrants_StaffPositions_StaffPositionId",
                        column: x => x.StaffPositionId,
                        principalTable: "StaffPositions",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "ModuleAccessGrants",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    Module = table.Column<byte>(type: "tinyint", nullable: false),
                    Permission = table.Column<int>(type: "int", nullable: false),
                    GranteeKind = table.Column<int>(type: "int", nullable: false),
                    StaffMemberId = table.Column<int>(type: "int", nullable: true),
                    StaffPositionId = table.Column<int>(type: "int", nullable: true),
                    RoleType = table.Column<int>(type: "int", nullable: true),
                    Scope = table.Column<byte>(type: "tinyint", nullable: false),
                    ScopeValue = table.Column<string>(type: "nvarchar(40)", maxLength: 40, nullable: true),
                    TemplateKey = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: true),
                    GrantedBy = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: true),
                    RevokedAt = table.Column<DateTime>(type: "datetime2", nullable: true),
                    RevokedBy = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: true),
                    CreatedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    UpdatedAt = table.Column<DateTime>(type: "datetime2", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ModuleAccessGrants", x => x.Id);
                    table.CheckConstraint("CK_ModuleAccessGrants_Grantee", "([GranteeKind] = 1 AND [StaffMemberId] IS NOT NULL AND [StaffPositionId] IS NULL AND [RoleType] IS NULL) OR ([GranteeKind] = 2 AND [StaffPositionId] IS NOT NULL AND [StaffMemberId] IS NULL AND [RoleType] IS NULL) OR ([GranteeKind] = 3 AND [RoleType] IS NOT NULL AND [StaffMemberId] IS NULL AND [StaffPositionId] IS NULL)");
                    table.CheckConstraint("CK_ModuleAccessGrants_Module", "[Module] BETWEEN 1 AND 5");
                    table.CheckConstraint("CK_ModuleAccessGrants_Scope", "([Scope] = 1 AND [ScopeValue] IS NULL) OR ([Scope] IN (2, 3) AND [ScopeValue] IS NOT NULL)");
                    table.ForeignKey(
                        name: "FK_ModuleAccessGrants_StaffMembers_StaffMemberId",
                        column: x => x.StaffMemberId,
                        principalTable: "StaffMembers",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_ModuleAccessGrants_StaffPositions_StaffPositionId",
                        column: x => x.StaffPositionId,
                        principalTable: "StaffPositions",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "StaffPositionAssignments",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    SourceKey = table.Column<string>(type: "varchar(60)", unicode: false, maxLength: 60, nullable: true),
                    StaffMemberId = table.Column<int>(type: "int", nullable: false),
                    StaffPositionId = table.Column<int>(type: "int", nullable: false),
                    GradeRange = table.Column<string>(type: "nvarchar(60)", maxLength: 60, nullable: true),
                    Scope = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true),
                    ReportsToStaffMemberId = table.Column<int>(type: "int", nullable: true),
                    IsPrimary = table.Column<bool>(type: "bit", nullable: false),
                    IsCurrent = table.Column<bool>(type: "bit", nullable: false),
                    StartDate = table.Column<DateOnly>(type: "date", nullable: false),
                    EndDate = table.Column<DateOnly>(type: "date", nullable: true),
                    EndReason = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: true),
                    Notes = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                    AssignedBy = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: true),
                    CreatedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    UpdatedAt = table.Column<DateTime>(type: "datetime2", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_StaffPositionAssignments", x => x.Id);
                    table.CheckConstraint("CK_StaffPositionAssignments_CurrentHasNoEnd", "[IsCurrent] = 0 OR [EndDate] IS NULL");
                    table.CheckConstraint("CK_StaffPositionAssignments_Dates", "[EndDate] IS NULL OR [EndDate] >= [StartDate]");
                    table.CheckConstraint("CK_StaffPositionAssignments_NotOwnManager", "[ReportsToStaffMemberId] IS NULL OR [ReportsToStaffMemberId] <> [StaffMemberId]");
                    table.CheckConstraint("CK_StaffPositionAssignments_PrimaryIsCurrent", "[IsPrimary] = 0 OR [IsCurrent] = 1");
                    table.ForeignKey(
                        name: "FK_StaffPositionAssignments_StaffMembers_ReportsToStaffMemberId",
                        column: x => x.ReportsToStaffMemberId,
                        principalTable: "StaffMembers",
                        principalColumn: "Id");
                    table.ForeignKey(
                        name: "FK_StaffPositionAssignments_StaffMembers_StaffMemberId",
                        column: x => x.StaffMemberId,
                        principalTable: "StaffMembers",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_StaffPositionAssignments_StaffPositions_StaffPositionId",
                        column: x => x.StaffPositionId,
                        principalTable: "StaffPositions",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "FloorInspectionAttachments",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    InspectionId = table.Column<int>(type: "int", nullable: false),
                    StoredName = table.Column<string>(type: "char(32)", unicode: false, fixedLength: true, maxLength: 32, nullable: false),
                    FileName = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: false),
                    Extension = table.Column<string>(type: "varchar(10)", unicode: false, maxLength: 10, nullable: false),
                    SizeBytes = table.Column<long>(type: "bigint", nullable: false),
                    UploadedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    UploadedBy = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_FloorInspectionAttachments", x => x.Id);
                    table.ForeignKey(
                        name: "FK_FloorInspectionAttachments_FloorAreaInspections_InspectionId",
                        column: x => x.InspectionId,
                        principalTable: "FloorAreaInspections",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "FloorInspectionResponses",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    InspectionId = table.Column<int>(type: "int", nullable: false),
                    ItemId = table.Column<int>(type: "int", nullable: true),
                    ItemName = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    ItemDescription = table.Column<string>(type: "nvarchar(300)", maxLength: 300, nullable: true),
                    ResponseType = table.Column<int>(type: "int", nullable: false),
                    IsRequired = table.Column<bool>(type: "bit", nullable: false),
                    SortOrder = table.Column<int>(type: "int", nullable: false),
                    Value = table.Column<string>(type: "nvarchar(1000)", maxLength: 1000, nullable: true),
                    IsIssue = table.Column<bool>(type: "bit", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_FloorInspectionResponses", x => x.Id);
                    table.ForeignKey(
                        name: "FK_FloorInspectionResponses_FloorAreaInspections_InspectionId",
                        column: x => x.InspectionId,
                        principalTable: "FloorAreaInspections",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_FloorInspectionResponses_FloorAuditItems_ItemId",
                        column: x => x.ItemId,
                        principalTable: "FloorAuditItems",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "PtcParentBookings",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    PtcRoundId = table.Column<int>(type: "int", nullable: false),
                    PtcClassScheduleId = table.Column<int>(type: "int", nullable: false),
                    StudentId = table.Column<int>(type: "int", nullable: false),
                    ParentContact = table.Column<string>(type: "varchar(15)", unicode: false, maxLength: 15, nullable: false),
                    BookingReference = table.Column<string>(type: "varchar(12)", unicode: false, maxLength: 12, nullable: false),
                    SlotNumber = table.Column<int>(type: "int", nullable: false),
                    Status = table.Column<int>(type: "int", nullable: false),
                    Notes = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                    BookedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    BookedBy = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: true),
                    UpdatedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    CancelledAt = table.Column<DateTime>(type: "datetime2", nullable: true),
                    CancelledBy = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_PtcParentBookings", x => x.Id);
                    table.CheckConstraint("CK_PtcParentBookings_Cancelled", "([Status] = 2 AND [CancelledAt] IS NOT NULL) OR ([Status] <> 2 AND [CancelledAt] IS NULL)");
                    table.CheckConstraint("CK_PtcParentBookings_Slot", "[SlotNumber] >= 1");
                    table.CheckConstraint("CK_PtcParentBookings_Status", "[Status] BETWEEN 1 AND 2");
                    table.ForeignKey(
                        name: "FK_PtcParentBookings_PtcClassSchedules_PtcClassScheduleId",
                        column: x => x.PtcClassScheduleId,
                        principalTable: "PtcClassSchedules",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_PtcParentBookings_PtcRounds_PtcRoundId",
                        column: x => x.PtcRoundId,
                        principalTable: "PtcRounds",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_PtcParentBookings_Students_StudentId",
                        column: x => x.StudentId,
                        principalTable: "Students",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "ClinicFiles",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    OwnerType = table.Column<byte>(type: "tinyint", nullable: false),
                    OwnerId = table.Column<int>(type: "int", nullable: true),
                    StudentId = table.Column<int>(type: "int", nullable: true),
                    ApplicationId = table.Column<int>(type: "int", nullable: true),
                    DocumentTypeId = table.Column<int>(type: "int", nullable: true),
                    StudentDocumentId = table.Column<int>(type: "int", nullable: true),
                    FileName = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: false),
                    Extension = table.Column<string>(type: "nvarchar(10)", maxLength: 10, nullable: false),
                    SizeBytes = table.Column<long>(type: "bigint", nullable: false),
                    StoredName = table.Column<string>(type: "varchar(32)", unicode: false, maxLength: 32, nullable: false),
                    Sha256 = table.Column<string>(type: "varchar(64)", unicode: false, maxLength: 64, nullable: false),
                    KeyVersion = table.Column<int>(type: "int", nullable: false),
                    Note = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                    UploadedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    UploadedBy = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: true),
                    UploadedByStaffId = table.Column<int>(type: "int", nullable: true),
                    TransferredFromApplicationId = table.Column<int>(type: "int", nullable: true),
                    TransferredAt = table.Column<DateTime>(type: "datetime2", nullable: true),
                    TransferredBy = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: true),
                    RemovedAt = table.Column<DateTime>(type: "datetime2", nullable: true),
                    RemovedBy = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: true),
                    RemovedReason = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                    CreatedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    UpdatedAt = table.Column<DateTime>(type: "datetime2", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ClinicFiles", x => x.Id);
                    table.CheckConstraint("CK_ClinicFiles_HealthDocument", "[OwnerType] <> 6 OR [DocumentTypeId] IS NOT NULL");
                    table.CheckConstraint("CK_ClinicFiles_KeyVersion", "[KeyVersion] >= 1");
                    table.CheckConstraint("CK_ClinicFiles_Owner", "([StudentId] IS NOT NULL AND [ApplicationId] IS NULL) OR ([StudentId] IS NULL AND [ApplicationId] IS NOT NULL)");
                    table.CheckConstraint("CK_ClinicFiles_OwnerType", "[OwnerType] IN (1, 2, 3, 4, 5, 6, 99)");
                    table.CheckConstraint("CK_ClinicFiles_Size", "[SizeBytes] > 0");
                    table.CheckConstraint("CK_ClinicFiles_StoredName", "LEN([StoredName]) = 32 AND [StoredName] NOT LIKE '%[^0-9a-f]%'");
                    table.ForeignKey(
                        name: "FK_ClinicFiles_AdmissionApplications_ApplicationId",
                        column: x => x.ApplicationId,
                        principalTable: "AdmissionApplications",
                        principalColumn: "Id");
                    table.ForeignKey(
                        name: "FK_ClinicFiles_StudentDocumentTypes_DocumentTypeId",
                        column: x => x.DocumentTypeId,
                        principalTable: "StudentDocumentTypes",
                        principalColumn: "Id");
                    table.ForeignKey(
                        name: "FK_ClinicFiles_StudentDocuments_StudentDocumentId",
                        column: x => x.StudentDocumentId,
                        principalTable: "StudentDocuments",
                        principalColumn: "Id");
                    table.ForeignKey(
                        name: "FK_ClinicFiles_Students_StudentId",
                        column: x => x.StudentId,
                        principalTable: "Students",
                        principalColumn: "Id");
                });

            migrationBuilder.CreateTable(
                name: "StaffDutyFeedback",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    DutyStaffAssignmentId = table.Column<int>(type: "int", nullable: false),
                    Rating = table.Column<int>(type: "int", nullable: false),
                    Feedback = table.Column<string>(type: "nvarchar(2000)", maxLength: 2000, nullable: false),
                    Strengths = table.Column<string>(type: "nvarchar(1000)", maxLength: 1000, nullable: true),
                    Issues = table.Column<string>(type: "nvarchar(1000)", maxLength: 1000, nullable: true),
                    FollowUpRequired = table.Column<bool>(type: "bit", nullable: false),
                    EvaluatorStaffId = table.Column<int>(type: "int", nullable: false),
                    EvaluationDate = table.Column<DateOnly>(type: "date", nullable: false),
                    CreatedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    RecordedBy = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_StaffDutyFeedback", x => x.Id);
                    table.CheckConstraint("CK_StaffDutyFeedback_Rating", "[Rating] BETWEEN 1 AND 5");
                    table.ForeignKey(
                        name: "FK_StaffDutyFeedback_DutyStaffAssignments_DutyStaffAssignmentId",
                        column: x => x.DutyStaffAssignmentId,
                        principalTable: "DutyStaffAssignments",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_StaffDutyFeedback_StaffMembers_EvaluatorStaffId",
                        column: x => x.EvaluatorStaffId,
                        principalTable: "StaffMembers",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "HrRequestEvents",
                columns: table => new
                {
                    Id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    HrRequestId = table.Column<int>(type: "int", nullable: false),
                    Action = table.Column<int>(type: "int", nullable: false),
                    FromStatus = table.Column<int>(type: "int", nullable: true),
                    ToStatus = table.Column<int>(type: "int", nullable: false),
                    Note = table.Column<string>(type: "nvarchar(1000)", maxLength: 1000, nullable: true),
                    Actor = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: true),
                    ActorStaffId = table.Column<int>(type: "int", nullable: true),
                    At = table.Column<DateTime>(type: "datetime2", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_HrRequestEvents", x => x.Id);
                    table.ForeignKey(
                        name: "FK_HrRequestEvents_HrRequests_HrRequestId",
                        column: x => x.HrRequestId,
                        principalTable: "HrRequests",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "ClinicVisits",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    RecordKey = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    Number = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    StudentId = table.Column<int>(type: "int", nullable: false),
                    SchoolClassId = table.Column<int>(type: "int", nullable: true),
                    Source = table.Column<byte>(type: "tinyint", nullable: false),
                    StudentMovementId = table.Column<int>(type: "int", nullable: true),
                    FloorLessonExitId = table.Column<int>(type: "int", nullable: true),
                    Status = table.Column<byte>(type: "tinyint", nullable: false),
                    Location = table.Column<byte>(type: "tinyint", nullable: false),
                    ArrivedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    LeftAt = table.Column<DateTime>(type: "datetime2", nullable: true),
                    RecordedWithoutConsent = table.Column<bool>(type: "bit", nullable: false),
                    ComplaintCategory = table.Column<string>(type: "nvarchar(60)", maxLength: 60, nullable: true),
                    ComplaintText = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    Assessment = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    Treatment = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    ConfidentialNote = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    HeadInjury = table.Column<bool>(type: "bit", nullable: false),
                    Disposition = table.Column<byte>(type: "tinyint", nullable: true),
                    ReferralTarget = table.Column<byte>(type: "tinyint", nullable: true),
                    ReferralNote = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    EscortStaffId = table.Column<int>(type: "int", nullable: true),
                    GuardianContacted = table.Column<bool>(type: "bit", nullable: false),
                    ContactedGuardianId = table.Column<int>(type: "int", nullable: true),
                    ContactChannel = table.Column<byte>(type: "tinyint", nullable: true),
                    ContactOutcome = table.Column<byte>(type: "tinyint", nullable: true),
                    ContactedAt = table.Column<DateTime>(type: "datetime2", nullable: true),
                    ContactedByStaffId = table.Column<int>(type: "int", nullable: true),
                    ContactedBy = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: true),
                    DismissalRequestId = table.Column<int>(type: "int", nullable: true),
                    PickupIssue = table.Column<string>(type: "nvarchar(300)", maxLength: 300, nullable: true),
                    ReturnConfirmedAt = table.Column<DateTime>(type: "datetime2", nullable: true),
                    ReturnConfirmedByStaffId = table.Column<int>(type: "int", nullable: true),
                    ReturnConfirmedBy = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: true),
                    AttendedByStaffId = table.Column<int>(type: "int", nullable: true),
                    AttendedBy = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: true),
                    Stage = table.Column<byte>(type: "tinyint", nullable: false),
                    StageChangedAt = table.Column<DateTime>(type: "datetime2", nullable: true),
                    Urgency = table.Column<byte>(type: "tinyint", nullable: false),
                    AssignedNurseStaffId = table.Column<int>(type: "int", nullable: true),
                    AssignedNurseName = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: true),
                    AssignedDoctorStaffId = table.Column<int>(type: "int", nullable: true),
                    AssignedDoctorName = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: true),
                    SentBy = table.Column<byte>(type: "tinyint", nullable: true),
                    ReferringStaffId = table.Column<int>(type: "int", nullable: true),
                    ReferringName = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: true),
                    Escorted = table.Column<bool>(type: "bit", nullable: true),
                    Origin = table.Column<string>(type: "nvarchar(300)", maxLength: 300, nullable: true),
                    Reasons = table.Column<string>(type: "nvarchar(300)", maxLength: 300, nullable: true),
                    ReceptionNote = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    EmergencyBasisAt = table.Column<DateTime>(type: "datetime2", nullable: true),
                    EmergencyBasisBy = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: true),
                    EmergencyBasisReason = table.Column<string>(type: "nvarchar(300)", maxLength: 300, nullable: true),
                    EmergencyDeclaredAt = table.Column<DateTime>(type: "datetime2", nullable: true),
                    EmergencyDeclaredBy = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: true),
                    EmergencyResponsibleStaffId = table.Column<int>(type: "int", nullable: true),
                    EmergencyResponsibleName = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: true),
                    EmergencyClosedAt = table.Column<DateTime>(type: "datetime2", nullable: true),
                    EmergencyClosedBy = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: true),
                    EmergencyReview = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    ReturnClassId = table.Column<int>(type: "int", nullable: true),
                    DischargeInstructions = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    TeacherNotified = table.Column<bool>(type: "bit", nullable: false),
                    DischargedAt = table.Column<DateTime>(type: "datetime2", nullable: true),
                    DischargedBy = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: true),
                    VoidedAt = table.Column<DateTime>(type: "datetime2", nullable: true),
                    VoidedBy = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: true),
                    VoidReason = table.Column<string>(type: "nvarchar(300)", maxLength: 300, nullable: true),
                    CreatedBy = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: true),
                    UpdatedBy = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: true),
                    CreatedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    UpdatedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    RowVersion = table.Column<byte[]>(type: "rowversion", rowVersion: true, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ClinicVisits", x => x.Id);
                    table.CheckConstraint("CK_ClinicVisits_AwaitingPickup", "[Status] <> 4 OR [DismissalRequestId] IS NOT NULL");
                    table.CheckConstraint("CK_ClinicVisits_Channel", "[ContactChannel] IS NULL OR [ContactChannel] IN (1, 2, 3, 99)");
                    table.CheckConstraint("CK_ClinicVisits_Closed", "[Status] <> 5 OR ([Disposition] IS NOT NULL AND [LeftAt] IS NOT NULL)");
                    table.CheckConstraint("CK_ClinicVisits_Disposition", "[Disposition] IS NULL OR [Disposition] BETWEEN 1 AND 5");
                    table.CheckConstraint("CK_ClinicVisits_EmergencyBasis", "[EmergencyBasisAt] IS NULL OR ([EmergencyBasisBy] IS NOT NULL AND [EmergencyBasisReason] IS NOT NULL)");
                    table.CheckConstraint("CK_ClinicVisits_EmergencyClosed", "[EmergencyClosedAt] IS NULL OR [EmergencyDeclaredAt] IS NOT NULL");
                    table.CheckConstraint("CK_ClinicVisits_LeftAfterArrival", "[LeftAt] IS NULL OR [LeftAt] >= [ArrivedAt]");
                    table.CheckConstraint("CK_ClinicVisits_Location", "[Location] BETWEEN 1 AND 3");
                    table.CheckConstraint("CK_ClinicVisits_OperationalOnly", "[RecordedWithoutConsent] = 0 OR ([ComplaintCategory] IS NULL AND [ComplaintText] IS NULL AND [Assessment] IS NULL AND [Treatment] IS NULL AND [ConfidentialNote] IS NULL AND [ReferralNote] IS NULL AND [HeadInjury] = 0 AND [Reasons] IS NULL AND [ReceptionNote] IS NULL AND [DischargeInstructions] IS NULL AND [EmergencyReview] IS NULL)");
                    table.CheckConstraint("CK_ClinicVisits_Outcome", "[ContactOutcome] IS NULL OR [ContactOutcome] IN (1, 2, 3, 99)");
                    table.CheckConstraint("CK_ClinicVisits_Referral", "[ReferralTarget] IS NULL OR [ReferralTarget] IN (1, 2, 3, 4, 99)");
                    table.CheckConstraint("CK_ClinicVisits_SentBy", "[SentBy] IS NULL OR [SentBy] IN (1, 2, 3, 99)");
                    table.CheckConstraint("CK_ClinicVisits_Source", "[Source] BETWEEN 1 AND 6");
                    table.CheckConstraint("CK_ClinicVisits_Stage", "[Stage] BETWEEN 1 AND 10");
                    table.CheckConstraint("CK_ClinicVisits_Status", "[Status] IN (1, 2, 3, 4, 5, 9)");
                    table.CheckConstraint("CK_ClinicVisits_Urgency", "[Urgency] BETWEEN 1 AND 4");
                    table.CheckConstraint("CK_ClinicVisits_Voided", "([Status] = 9 AND [VoidedAt] IS NOT NULL AND [VoidReason] IS NOT NULL) OR ([Status] <> 9 AND [VoidedAt] IS NULL)");
                    table.ForeignKey(
                        name: "FK_ClinicVisits_Classes_ReturnClassId",
                        column: x => x.ReturnClassId,
                        principalTable: "Classes",
                        principalColumn: "Id");
                    table.ForeignKey(
                        name: "FK_ClinicVisits_Classes_SchoolClassId",
                        column: x => x.SchoolClassId,
                        principalTable: "Classes",
                        principalColumn: "Id");
                    table.ForeignKey(
                        name: "FK_ClinicVisits_DismissalRequests_DismissalRequestId",
                        column: x => x.DismissalRequestId,
                        principalTable: "DismissalRequests",
                        principalColumn: "Id");
                    table.ForeignKey(
                        name: "FK_ClinicVisits_FloorLessonExits_FloorLessonExitId",
                        column: x => x.FloorLessonExitId,
                        principalTable: "FloorLessonExits",
                        principalColumn: "Id");
                    table.ForeignKey(
                        name: "FK_ClinicVisits_Guardians_ContactedGuardianId",
                        column: x => x.ContactedGuardianId,
                        principalTable: "Guardians",
                        principalColumn: "Id");
                    table.ForeignKey(
                        name: "FK_ClinicVisits_StudentMovements_StudentMovementId",
                        column: x => x.StudentMovementId,
                        principalTable: "StudentMovements",
                        principalColumn: "Id");
                    table.ForeignKey(
                        name: "FK_ClinicVisits_Students_StudentId",
                        column: x => x.StudentId,
                        principalTable: "Students",
                        principalColumn: "Id");
                });

            migrationBuilder.CreateTable(
                name: "FloorLessonChanges",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    SessionId = table.Column<int>(type: "int", nullable: false),
                    CheckId = table.Column<int>(type: "int", nullable: true),
                    ExitId = table.Column<int>(type: "int", nullable: true),
                    Action = table.Column<int>(type: "int", nullable: false),
                    At = table.Column<DateTime>(type: "datetime2", nullable: false),
                    ByStaffId = table.Column<int>(type: "int", nullable: true),
                    By = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: true),
                    Reason = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                    Before = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    After = table.Column<string>(type: "nvarchar(max)", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_FloorLessonChanges", x => x.Id);
                    table.CheckConstraint("CK_FloorLessonChanges_Action", "[Action] IN (1, 2)");
                    table.CheckConstraint("CK_FloorLessonChanges_OneRecord", "([CheckId] IS NULL AND [ExitId] IS NOT NULL) OR ([CheckId] IS NOT NULL AND [ExitId] IS NULL)");
                    table.ForeignKey(
                        name: "FK_FloorLessonChanges_FloorLessonChecks_CheckId",
                        column: x => x.CheckId,
                        principalTable: "FloorLessonChecks",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_FloorLessonChanges_FloorLessonExits_ExitId",
                        column: x => x.ExitId,
                        principalTable: "FloorLessonExits",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_FloorLessonChanges_FloorLessonSessions_SessionId",
                        column: x => x.SessionId,
                        principalTable: "FloorLessonSessions",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_FloorLessonChanges_StaffMembers_ByStaffId",
                        column: x => x.ByStaffId,
                        principalTable: "StaffMembers",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "IncidentTimelineStudents",
                columns: table => new
                {
                    IncidentTimelineEntryId = table.Column<int>(type: "int", nullable: false),
                    IncidentStudentId = table.Column<int>(type: "int", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_IncidentTimelineStudents", x => new { x.IncidentTimelineEntryId, x.IncidentStudentId });
                    table.ForeignKey(
                        name: "FK_IncidentTimelineStudents_IncidentStudents_IncidentStudentId",
                        column: x => x.IncidentStudentId,
                        principalTable: "IncidentStudents",
                        principalColumn: "Id");
                    table.ForeignKey(
                        name: "FK_IncidentTimelineStudents_IncidentTimelineEntries_IncidentTimelineEntryId",
                        column: x => x.IncidentTimelineEntryId,
                        principalTable: "IncidentTimelineEntries",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "AttendanceAlertEvents",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    AttendanceAlertId = table.Column<int>(type: "int", nullable: false),
                    Kind = table.Column<int>(type: "int", nullable: false),
                    Text = table.Column<string>(type: "nvarchar(1000)", maxLength: 1000, nullable: false),
                    At = table.Column<DateTime>(type: "datetime2", nullable: false),
                    By = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_AttendanceAlertEvents", x => x.Id);
                    table.ForeignKey(
                        name: "FK_AttendanceAlertEvents_AttendanceAlerts_AttendanceAlertId",
                        column: x => x.AttendanceAlertId,
                        principalTable: "AttendanceAlerts",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "PeEquipmentItems",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    TimetableAssignmentId = table.Column<int>(type: "int", nullable: false),
                    Name = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    IsChecked = table.Column<bool>(type: "bit", nullable: false),
                    SortOrder = table.Column<int>(type: "int", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_PeEquipmentItems", x => x.Id);
                    table.ForeignKey(
                        name: "FK_PeEquipmentItems_PeSessionDetails_TimetableAssignmentId",
                        column: x => x.TimetableAssignmentId,
                        principalTable: "PeSessionDetails",
                        principalColumn: "TimetableAssignmentId",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "PtcSubstituteChanges",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    PtcEventId = table.Column<int>(type: "int", nullable: false),
                    PtcClassScheduleId = table.Column<int>(type: "int", nullable: false),
                    PtcSubstituteAssignmentId = table.Column<int>(type: "int", nullable: false),
                    Kind = table.Column<int>(type: "int", nullable: false),
                    OriginalTeacherStaffMemberId = table.Column<int>(type: "int", nullable: false),
                    OldSubstituteStaffMemberId = table.Column<int>(type: "int", nullable: true),
                    NewSubstituteStaffMemberId = table.Column<int>(type: "int", nullable: true),
                    Lesson = table.Column<string>(type: "nvarchar(300)", maxLength: 300, nullable: true),
                    Reason = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                    Notes = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                    ChangedBy = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: true),
                    ChangedAt = table.Column<DateTime>(type: "datetime2", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_PtcSubstituteChanges", x => x.Id);
                    table.CheckConstraint("CK_PtcSubstituteChanges_Kind", "[Kind] BETWEEN 1 AND 4");
                    table.ForeignKey(
                        name: "FK_PtcSubstituteChanges_PtcClassSchedules_PtcClassScheduleId",
                        column: x => x.PtcClassScheduleId,
                        principalTable: "PtcClassSchedules",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_PtcSubstituteChanges_PtcEvents_PtcEventId",
                        column: x => x.PtcEventId,
                        principalTable: "PtcEvents",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_PtcSubstituteChanges_PtcSubstituteAssignments_PtcSubstituteAssignmentId",
                        column: x => x.PtcSubstituteAssignmentId,
                        principalTable: "PtcSubstituteAssignments",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_PtcSubstituteChanges_StaffMembers_NewSubstituteStaffMemberId",
                        column: x => x.NewSubstituteStaffMemberId,
                        principalTable: "StaffMembers",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_PtcSubstituteChanges_StaffMembers_OldSubstituteStaffMemberId",
                        column: x => x.OldSubstituteStaffMemberId,
                        principalTable: "StaffMembers",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_PtcSubstituteChanges_StaffMembers_OriginalTeacherStaffMemberId",
                        column: x => x.OriginalTeacherStaffMemberId,
                        principalTable: "StaffMembers",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "SessionAttendanceCorrections",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    SessionAttendanceRecordId = table.Column<int>(type: "int", nullable: false),
                    Before = table.Column<string>(type: "nvarchar(400)", maxLength: 400, nullable: false),
                    After = table.Column<string>(type: "nvarchar(400)", maxLength: 400, nullable: false),
                    Reason = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                    CorrectedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    CorrectedBy = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_SessionAttendanceCorrections", x => x.Id);
                    table.ForeignKey(
                        name: "FK_SessionAttendanceCorrections_SessionAttendanceRecords_SessionAttendanceRecordId",
                        column: x => x.SessionAttendanceRecordId,
                        principalTable: "SessionAttendanceRecords",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "PtcBookingSubjects",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    PtcParentBookingId = table.Column<int>(type: "int", nullable: false),
                    DepartmentId = table.Column<int>(type: "int", nullable: false),
                    SubjectName = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    AssignedTeacherStaffMemberId = table.Column<int>(type: "int", nullable: false),
                    SourceTimetableAssignmentId = table.Column<int>(type: "int", nullable: true),
                    SourcePtcClassTeacherId = table.Column<int>(type: "int", nullable: true),
                    Status = table.Column<int>(type: "int", nullable: false),
                    CreatedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    UpdatedAt = table.Column<DateTime>(type: "datetime2", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_PtcBookingSubjects", x => x.Id);
                    table.CheckConstraint("CK_PtcBookingSubjects_Source", "([SourceTimetableAssignmentId] IS NOT NULL AND [SourcePtcClassTeacherId] IS NULL) OR ([SourceTimetableAssignmentId] IS NULL AND [SourcePtcClassTeacherId] IS NOT NULL)");
                    table.CheckConstraint("CK_PtcBookingSubjects_Status", "[Status] BETWEEN 1 AND 2");
                    table.ForeignKey(
                        name: "FK_PtcBookingSubjects_Departments_DepartmentId",
                        column: x => x.DepartmentId,
                        principalTable: "Departments",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_PtcBookingSubjects_PtcClassTeachers_SourcePtcClassTeacherId",
                        column: x => x.SourcePtcClassTeacherId,
                        principalTable: "PtcClassTeachers",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_PtcBookingSubjects_PtcParentBookings_PtcParentBookingId",
                        column: x => x.PtcParentBookingId,
                        principalTable: "PtcParentBookings",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_PtcBookingSubjects_StaffMembers_AssignedTeacherStaffMemberId",
                        column: x => x.AssignedTeacherStaffMemberId,
                        principalTable: "StaffMembers",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_PtcBookingSubjects_TimetableAssignments_SourceTimetableAssignmentId",
                        column: x => x.SourceTimetableAssignmentId,
                        principalTable: "TimetableAssignments",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "PtcFeedback",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    Reference = table.Column<string>(type: "varchar(11)", unicode: false, maxLength: 11, nullable: false),
                    PtcEventId = table.Column<int>(type: "int", nullable: false),
                    PtcClassScheduleId = table.Column<int>(type: "int", nullable: false),
                    PtcParentBookingId = table.Column<int>(type: "int", nullable: false),
                    OverallRating = table.Column<int>(type: "int", nullable: true),
                    CommunicationRating = table.Column<int>(type: "int", nullable: true),
                    OrganizationRating = table.Column<int>(type: "int", nullable: true),
                    MeetingHelpful = table.Column<int>(type: "int", nullable: true),
                    Comments = table.Column<string>(type: "nvarchar(2000)", maxLength: 2000, nullable: true),
                    ConcernCategory = table.Column<int>(type: "int", nullable: true),
                    ConcernText = table.Column<string>(type: "nvarchar(2000)", maxLength: 2000, nullable: true),
                    SubmittedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    ReviewStatus = table.Column<int>(type: "int", nullable: false),
                    ReviewedAt = table.Column<DateTime>(type: "datetime2", nullable: true),
                    ReviewedBy = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: true),
                    ConcernStatus = table.Column<int>(type: "int", nullable: true),
                    AssignedStaffMemberId = table.Column<int>(type: "int", nullable: true),
                    AssignedBy = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: true),
                    AssignedAt = table.Column<DateTime>(type: "datetime2", nullable: true),
                    ResolutionNotes = table.Column<string>(type: "nvarchar(2000)", maxLength: 2000, nullable: true),
                    ResolvedAt = table.Column<DateTime>(type: "datetime2", nullable: true),
                    ResolvedBy = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: true),
                    UpdatedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    Version = table.Column<byte[]>(type: "rowversion", rowVersion: true, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_PtcFeedback", x => x.Id);
                    table.CheckConstraint("CK_PtcFeedback_Category", "[ConcernCategory] IS NULL OR [ConcernCategory] BETWEEN 1 AND 6");
                    table.CheckConstraint("CK_PtcFeedback_Communication", "[CommunicationRating] IS NULL OR [CommunicationRating] BETWEEN 1 AND 4");
                    table.CheckConstraint("CK_PtcFeedback_Concern", "([ConcernText] IS NULL AND [ConcernStatus] IS NULL) OR ([ConcernText] IS NOT NULL AND [ConcernStatus] IS NOT NULL)");
                    table.CheckConstraint("CK_PtcFeedback_ConcernStatus", "[ConcernStatus] IS NULL OR [ConcernStatus] BETWEEN 1 AND 5");
                    table.CheckConstraint("CK_PtcFeedback_Helpful", "[MeetingHelpful] IS NULL OR [MeetingHelpful] BETWEEN 1 AND 3");
                    table.CheckConstraint("CK_PtcFeedback_Organization", "[OrganizationRating] IS NULL OR [OrganizationRating] BETWEEN 1 AND 4");
                    table.CheckConstraint("CK_PtcFeedback_Overall", "[OverallRating] IS NULL OR [OverallRating] BETWEEN 1 AND 4");
                    table.CheckConstraint("CK_PtcFeedback_Review", "[ReviewStatus] BETWEEN 1 AND 2");
                    table.ForeignKey(
                        name: "FK_PtcFeedback_PtcClassSchedules_PtcClassScheduleId",
                        column: x => x.PtcClassScheduleId,
                        principalTable: "PtcClassSchedules",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_PtcFeedback_PtcEvents_PtcEventId",
                        column: x => x.PtcEventId,
                        principalTable: "PtcEvents",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_PtcFeedback_PtcParentBookings_PtcParentBookingId",
                        column: x => x.PtcParentBookingId,
                        principalTable: "PtcParentBookings",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_PtcFeedback_StaffMembers_AssignedStaffMemberId",
                        column: x => x.AssignedStaffMemberId,
                        principalTable: "StaffMembers",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "PtcInterviewEvents",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    PtcParentBookingId = table.Column<int>(type: "int", nullable: false),
                    TeacherStaffMemberId = table.Column<int>(type: "int", nullable: false),
                    Kind = table.Column<int>(type: "int", nullable: false),
                    OldStatus = table.Column<int>(type: "int", nullable: true),
                    NewStatus = table.Column<int>(type: "int", nullable: false),
                    OldActualStart = table.Column<DateTime>(type: "datetime2", nullable: true),
                    OldActualEnd = table.Column<DateTime>(type: "datetime2", nullable: true),
                    NewActualStart = table.Column<DateTime>(type: "datetime2", nullable: true),
                    NewActualEnd = table.Column<DateTime>(type: "datetime2", nullable: true),
                    Reason = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                    By = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: true),
                    ByStaffId = table.Column<int>(type: "int", nullable: true),
                    At = table.Column<DateTime>(type: "datetime2", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_PtcInterviewEvents", x => x.Id);
                    table.CheckConstraint("CK_PtcInterviewEvents_Kind", "[Kind] BETWEEN 1 AND 3");
                    table.CheckConstraint("CK_PtcInterviewEvents_Reason", "[Kind] <> 3 OR [Reason] IS NOT NULL");
                    table.CheckConstraint("CK_PtcInterviewEvents_Times", "[NewActualStart] IS NULL OR [NewActualEnd] IS NULL OR [NewActualEnd] >= [NewActualStart]");
                    table.ForeignKey(
                        name: "FK_PtcInterviewEvents_PtcParentBookings_PtcParentBookingId",
                        column: x => x.PtcParentBookingId,
                        principalTable: "PtcParentBookings",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_PtcInterviewEvents_StaffMembers_TeacherStaffMemberId",
                        column: x => x.TeacherStaffMemberId,
                        principalTable: "StaffMembers",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "PtcScheduleChanges",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    PtcEventId = table.Column<int>(type: "int", nullable: false),
                    PtcClassScheduleId = table.Column<int>(type: "int", nullable: false),
                    PtcRoundId = table.Column<int>(type: "int", nullable: false),
                    PtcParentBookingId = table.Column<int>(type: "int", nullable: true),
                    Kind = table.Column<int>(type: "int", nullable: false),
                    Date = table.Column<DateOnly>(type: "date", nullable: false),
                    OldSlot = table.Column<int>(type: "int", nullable: true),
                    NewSlot = table.Column<int>(type: "int", nullable: true),
                    OldStart = table.Column<TimeOnly>(type: "time", nullable: false),
                    OldEnd = table.Column<TimeOnly>(type: "time", nullable: false),
                    NewStart = table.Column<TimeOnly>(type: "time", nullable: false),
                    NewEnd = table.Column<TimeOnly>(type: "time", nullable: false),
                    Teachers = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                    Reason = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: false),
                    ChangedBy = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: true),
                    ChangedAt = table.Column<DateTime>(type: "datetime2", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_PtcScheduleChanges", x => x.Id);
                    table.CheckConstraint("CK_PtcScheduleChanges_Kind", "[Kind] BETWEEN 1 AND 2");
                    table.ForeignKey(
                        name: "FK_PtcScheduleChanges_PtcClassSchedules_PtcClassScheduleId",
                        column: x => x.PtcClassScheduleId,
                        principalTable: "PtcClassSchedules",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_PtcScheduleChanges_PtcEvents_PtcEventId",
                        column: x => x.PtcEventId,
                        principalTable: "PtcEvents",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_PtcScheduleChanges_PtcParentBookings_PtcParentBookingId",
                        column: x => x.PtcParentBookingId,
                        principalTable: "PtcParentBookings",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_PtcScheduleChanges_PtcRounds_PtcRoundId",
                        column: x => x.PtcRoundId,
                        principalTable: "PtcRounds",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "MedicationAuthorizations",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    RecordKey = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    StudentId = table.Column<int>(type: "int", nullable: false),
                    DrugName = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    Strength = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: true),
                    Form = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: false),
                    Dose = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: false),
                    Route = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: false),
                    ScheduleTimes = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true),
                    IsPrn = table.Column<bool>(type: "bit", nullable: false),
                    PrnIndication = table.Column<string>(type: "nvarchar(4000)", maxLength: 4000, nullable: true),
                    MinIntervalMinutes = table.Column<int>(type: "int", nullable: true),
                    MaxDosesPerDay = table.Column<int>(type: "int", nullable: true),
                    StartDate = table.Column<DateOnly>(type: "date", nullable: false),
                    EndDate = table.Column<DateOnly>(type: "date", nullable: false),
                    PrescriberName = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true),
                    PrescriptionFileId = table.Column<int>(type: "int", nullable: true),
                    ConsentGuardianId = table.Column<int>(type: "int", nullable: true),
                    ConsentOn = table.Column<DateOnly>(type: "date", nullable: true),
                    ConsentFileId = table.Column<int>(type: "int", nullable: true),
                    OriginalPackageVerified = table.Column<bool>(type: "bit", nullable: false),
                    LabelCheckedByStaffId = table.Column<int>(type: "int", nullable: true),
                    LabelCheckedBy = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: true),
                    LabelCheckedAt = table.Column<DateTime>(type: "datetime2", nullable: true),
                    LabelExpiry = table.Column<DateOnly>(type: "date", nullable: true),
                    AllergyClass = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: true),
                    SelfCarry = table.Column<bool>(type: "bit", nullable: false),
                    BackupInClinic = table.Column<bool>(type: "bit", nullable: false),
                    Storage = table.Column<byte>(type: "tinyint", nullable: true),
                    IsControlled = table.Column<bool>(type: "bit", nullable: false),
                    MedicineId = table.Column<int>(type: "int", nullable: true),
                    Status = table.Column<byte>(type: "tinyint", nullable: false),
                    AuthorizedByStaffId = table.Column<int>(type: "int", nullable: true),
                    AuthorizedBy = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: true),
                    AuthorizedAt = table.Column<DateTime>(type: "datetime2", nullable: true),
                    StatusReason = table.Column<string>(type: "nvarchar(300)", maxLength: 300, nullable: true),
                    CreatedBy = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: true),
                    UpdatedBy = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: true),
                    CreatedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    UpdatedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    RowVersion = table.Column<byte[]>(type: "rowversion", rowVersion: true, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_MedicationAuthorizations", x => x.Id);
                    table.CheckConstraint("CK_MedicationAuthorizations_Active", "[Status] <> 2 OR ([PrescriberName] IS NOT NULL AND [ConsentGuardianId] IS NOT NULL AND [ConsentOn] IS NOT NULL AND [OriginalPackageVerified] = 1 AND [LabelCheckedAt] IS NOT NULL AND [AuthorizedAt] IS NOT NULL)");
                    table.CheckConstraint("CK_MedicationAuthorizations_Dates", "[EndDate] >= [StartDate]");
                    table.CheckConstraint("CK_MedicationAuthorizations_Limits", "([MinIntervalMinutes] IS NULL OR [MinIntervalMinutes] BETWEEN 1 AND 1440) AND ([MaxDosesPerDay] IS NULL OR [MaxDosesPerDay] BETWEEN 1 AND 24)");
                    table.CheckConstraint("CK_MedicationAuthorizations_Schedule", "([IsPrn] = 1) OR ([ScheduleTimes] IS NOT NULL)");
                    table.CheckConstraint("CK_MedicationAuthorizations_Status", "[Status] BETWEEN 1 AND 4");
                    table.CheckConstraint("CK_MedicationAuthorizations_Storage", "[Storage] IS NULL OR [Storage] BETWEEN 1 AND 4");
                    table.ForeignKey(
                        name: "FK_MedicationAuthorizations_ClinicFiles_ConsentFileId",
                        column: x => x.ConsentFileId,
                        principalTable: "ClinicFiles",
                        principalColumn: "Id");
                    table.ForeignKey(
                        name: "FK_MedicationAuthorizations_ClinicFiles_PrescriptionFileId",
                        column: x => x.PrescriptionFileId,
                        principalTable: "ClinicFiles",
                        principalColumn: "Id");
                    table.ForeignKey(
                        name: "FK_MedicationAuthorizations_ClinicMedicines_MedicineId",
                        column: x => x.MedicineId,
                        principalTable: "ClinicMedicines",
                        principalColumn: "Id");
                    table.ForeignKey(
                        name: "FK_MedicationAuthorizations_Guardians_ConsentGuardianId",
                        column: x => x.ConsentGuardianId,
                        principalTable: "Guardians",
                        principalColumn: "Id");
                    table.ForeignKey(
                        name: "FK_MedicationAuthorizations_Students_StudentId",
                        column: x => x.StudentId,
                        principalTable: "Students",
                        principalColumn: "Id");
                });

            migrationBuilder.CreateTable(
                name: "ClinicEmergencyActions",
                columns: table => new
                {
                    Id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    RecordKey = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    VisitId = table.Column<int>(type: "int", nullable: false),
                    StudentId = table.Column<int>(type: "int", nullable: false),
                    Kind = table.Column<byte>(type: "tinyint", nullable: false),
                    At = table.Column<DateTime>(type: "datetime2", nullable: false),
                    Note = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    ByStaffId = table.Column<int>(type: "int", nullable: true),
                    By = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ClinicEmergencyActions", x => x.Id);
                    table.CheckConstraint("CK_ClinicEmergencyActions_Kind", "[Kind] BETWEEN 1 AND 7 OR [Kind] = 99");
                    table.ForeignKey(
                        name: "FK_ClinicEmergencyActions_ClinicVisits_VisitId",
                        column: x => x.VisitId,
                        principalTable: "ClinicVisits",
                        principalColumn: "Id");
                    table.ForeignKey(
                        name: "FK_ClinicEmergencyActions_Students_StudentId",
                        column: x => x.StudentId,
                        principalTable: "Students",
                        principalColumn: "Id");
                });

            migrationBuilder.CreateTable(
                name: "ClinicFollowUps",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    RecordKey = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    StudentId = table.Column<int>(type: "int", nullable: false),
                    VisitId = table.Column<int>(type: "int", nullable: true),
                    DueOn = table.Column<DateOnly>(type: "date", nullable: false),
                    What = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    Source = table.Column<byte>(type: "tinyint", nullable: false),
                    Status = table.Column<byte>(type: "tinyint", nullable: false),
                    DoneAt = table.Column<DateTime>(type: "datetime2", nullable: true),
                    DoneBy = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: true),
                    Outcome = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    CreatedBy = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: true),
                    UpdatedBy = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: true),
                    CreatedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    UpdatedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    RowVersion = table.Column<byte[]>(type: "rowversion", rowVersion: true, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ClinicFollowUps", x => x.Id);
                    table.CheckConstraint("CK_ClinicFollowUps_Done", "[Status] = 1 OR ([DoneAt] IS NOT NULL AND [DoneBy] IS NOT NULL)");
                    table.CheckConstraint("CK_ClinicFollowUps_Source", "[Source] BETWEEN 1 AND 4");
                    table.CheckConstraint("CK_ClinicFollowUps_Status", "[Status] BETWEEN 1 AND 3");
                    table.ForeignKey(
                        name: "FK_ClinicFollowUps_ClinicVisits_VisitId",
                        column: x => x.VisitId,
                        principalTable: "ClinicVisits",
                        principalColumn: "Id");
                    table.ForeignKey(
                        name: "FK_ClinicFollowUps_Students_StudentId",
                        column: x => x.StudentId,
                        principalTable: "Students",
                        principalColumn: "Id");
                });

            migrationBuilder.CreateTable(
                name: "ClinicGuardianCollections",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    VisitId = table.Column<int>(type: "int", nullable: false),
                    StudentId = table.Column<int>(type: "int", nullable: false),
                    Reason = table.Column<string>(type: "nvarchar(300)", maxLength: 300, nullable: false),
                    GuardianId = table.Column<int>(type: "int", nullable: true),
                    ContactedAt = table.Column<DateTime>(type: "datetime2", nullable: true),
                    ExpectedArrivalAt = table.Column<DateTime>(type: "datetime2", nullable: true),
                    ArrivedAt = table.Column<DateTime>(type: "datetime2", nullable: true),
                    ArrivedPersonName = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: true),
                    CreatedBy = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: true),
                    UpdatedBy = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: true),
                    CreatedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    UpdatedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    RowVersion = table.Column<byte[]>(type: "rowversion", rowVersion: true, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ClinicGuardianCollections", x => x.Id);
                    table.CheckConstraint("CK_ClinicGuardianCollections_Arrival", "[ArrivedAt] IS NULL OR [ArrivedPersonName] IS NOT NULL");
                    table.ForeignKey(
                        name: "FK_ClinicGuardianCollections_ClinicVisits_VisitId",
                        column: x => x.VisitId,
                        principalTable: "ClinicVisits",
                        principalColumn: "Id");
                    table.ForeignKey(
                        name: "FK_ClinicGuardianCollections_Guardians_GuardianId",
                        column: x => x.GuardianId,
                        principalTable: "Guardians",
                        principalColumn: "Id");
                    table.ForeignKey(
                        name: "FK_ClinicGuardianCollections_Students_StudentId",
                        column: x => x.StudentId,
                        principalTable: "Students",
                        principalColumn: "Id");
                });

            migrationBuilder.CreateTable(
                name: "ClinicHospitalReferrals",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    RecordKey = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    VisitId = table.Column<int>(type: "int", nullable: false),
                    StudentId = table.Column<int>(type: "int", nullable: false),
                    Reason = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    Destination = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: false),
                    DestinationPhone = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: true),
                    ReferredAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    ClinicianStaffId = table.Column<int>(type: "int", nullable: true),
                    ClinicianName = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: false),
                    Transport = table.Column<byte>(type: "tinyint", nullable: false),
                    EscortStaffId = table.Column<int>(type: "int", nullable: true),
                    EscortName = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: true),
                    AmbulanceCalledAt = table.Column<DateTime>(type: "datetime2", nullable: true),
                    GuardianContactedAt = table.Column<DateTime>(type: "datetime2", nullable: true),
                    GuardianResponse = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: true),
                    EmergencyActions = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    ClinicalSummary = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    Status = table.Column<byte>(type: "tinyint", nullable: false),
                    DepartedAt = table.Column<DateTime>(type: "datetime2", nullable: true),
                    DepartedConfirmedBy = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: true),
                    CancelledReason = table.Column<string>(type: "nvarchar(300)", maxLength: 300, nullable: true),
                    CreatedBy = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: true),
                    UpdatedBy = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: true),
                    CreatedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    UpdatedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    RowVersion = table.Column<byte[]>(type: "rowversion", rowVersion: true, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ClinicHospitalReferrals", x => x.Id);
                    table.CheckConstraint("CK_ClinicHospitalReferrals_Cancelled", "[Status] <> 3 OR [CancelledReason] IS NOT NULL");
                    table.CheckConstraint("CK_ClinicHospitalReferrals_Departed", "([Status] = 2 AND [DepartedAt] IS NOT NULL AND [DepartedConfirmedBy] IS NOT NULL) OR ([Status] <> 2 AND [DepartedAt] IS NULL)");
                    table.CheckConstraint("CK_ClinicHospitalReferrals_Status", "[Status] BETWEEN 1 AND 3");
                    table.CheckConstraint("CK_ClinicHospitalReferrals_Transport", "[Transport] IN (1, 2, 3, 99)");
                    table.ForeignKey(
                        name: "FK_ClinicHospitalReferrals_ClinicVisits_VisitId",
                        column: x => x.VisitId,
                        principalTable: "ClinicVisits",
                        principalColumn: "Id");
                    table.ForeignKey(
                        name: "FK_ClinicHospitalReferrals_Students_StudentId",
                        column: x => x.StudentId,
                        principalTable: "Students",
                        principalColumn: "Id");
                });

            migrationBuilder.CreateTable(
                name: "ClinicObservationSessions",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    RecordKey = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    VisitId = table.Column<int>(type: "int", nullable: false),
                    StudentId = table.Column<int>(type: "int", nullable: false),
                    BedId = table.Column<int>(type: "int", nullable: false),
                    StartedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    EndedAt = table.Column<DateTime>(type: "datetime2", nullable: true),
                    ResponsibleStaffId = table.Column<int>(type: "int", nullable: true),
                    ResponsibleName = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: false),
                    IntervalMinutes = table.Column<int>(type: "int", nullable: false),
                    Decision = table.Column<byte>(type: "tinyint", nullable: true),
                    EndNote = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    CreatedBy = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: true),
                    UpdatedBy = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: true),
                    CreatedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    UpdatedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    RowVersion = table.Column<byte[]>(type: "rowversion", rowVersion: true, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ClinicObservationSessions", x => x.Id);
                    table.CheckConstraint("CK_ClinicObservationSessions_Decision", "[Decision] IS NULL OR [Decision] BETWEEN 1 AND 5");
                    table.CheckConstraint("CK_ClinicObservationSessions_Ended", "([EndedAt] IS NULL AND [Decision] IS NULL) OR ([EndedAt] IS NOT NULL AND [Decision] IS NOT NULL AND [EndedAt] >= [StartedAt])");
                    table.CheckConstraint("CK_ClinicObservationSessions_Interval", "[IntervalMinutes] BETWEEN 1 AND 240");
                    table.ForeignKey(
                        name: "FK_ClinicObservationSessions_ClinicBeds_BedId",
                        column: x => x.BedId,
                        principalTable: "ClinicBeds",
                        principalColumn: "Id");
                    table.ForeignKey(
                        name: "FK_ClinicObservationSessions_ClinicVisits_VisitId",
                        column: x => x.VisitId,
                        principalTable: "ClinicVisits",
                        principalColumn: "Id");
                    table.ForeignKey(
                        name: "FK_ClinicObservationSessions_Students_StudentId",
                        column: x => x.StudentId,
                        principalTable: "Students",
                        principalColumn: "Id");
                });

            migrationBuilder.CreateTable(
                name: "ClinicVisitEvents",
                columns: table => new
                {
                    Id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    RecordKey = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    VisitId = table.Column<int>(type: "int", nullable: false),
                    StudentId = table.Column<int>(type: "int", nullable: false),
                    Kind = table.Column<byte>(type: "tinyint", nullable: false),
                    Summary = table.Column<string>(type: "nvarchar(300)", maxLength: 300, nullable: false),
                    Field = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: true),
                    BeforeValue = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    AfterValue = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    At = table.Column<DateTime>(type: "datetime2", nullable: false),
                    By = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: true),
                    ByStaffId = table.Column<int>(type: "int", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ClinicVisitEvents", x => x.Id);
                    table.CheckConstraint("CK_ClinicVisitEvents_Kind", "[Kind] BETWEEN 1 AND 29");
                    table.ForeignKey(
                        name: "FK_ClinicVisitEvents_ClinicVisits_VisitId",
                        column: x => x.VisitId,
                        principalTable: "ClinicVisits",
                        principalColumn: "Id");
                });

            migrationBuilder.CreateTable(
                name: "ClinicVisitStepLogs",
                columns: table => new
                {
                    Id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    VisitId = table.Column<int>(type: "int", nullable: false),
                    StudentId = table.Column<int>(type: "int", nullable: false),
                    Kind = table.Column<byte>(type: "tinyint", nullable: false),
                    FromValue = table.Column<int>(type: "int", nullable: true),
                    ToValue = table.Column<int>(type: "int", nullable: true),
                    Reason = table.Column<string>(type: "nvarchar(300)", maxLength: 300, nullable: true),
                    At = table.Column<DateTime>(type: "datetime2", nullable: false),
                    ByStaffId = table.Column<int>(type: "int", nullable: true),
                    By = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ClinicVisitStepLogs", x => x.Id);
                    table.CheckConstraint("CK_ClinicVisitStepLogs_Kind", "[Kind] BETWEEN 1 AND 4");
                    table.ForeignKey(
                        name: "FK_ClinicVisitStepLogs_ClinicVisits_VisitId",
                        column: x => x.VisitId,
                        principalTable: "ClinicVisits",
                        principalColumn: "Id");
                    table.ForeignKey(
                        name: "FK_ClinicVisitStepLogs_Students_StudentId",
                        column: x => x.StudentId,
                        principalTable: "Students",
                        principalColumn: "Id");
                });

            migrationBuilder.CreateTable(
                name: "ClinicVitalSigns",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    VisitId = table.Column<int>(type: "int", nullable: false),
                    StudentId = table.Column<int>(type: "int", nullable: false),
                    RecordedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    TemperatureC = table.Column<decimal>(type: "decimal(4,1)", precision: 4, scale: 1, nullable: true),
                    Systolic = table.Column<int>(type: "int", nullable: true),
                    Diastolic = table.Column<int>(type: "int", nullable: true),
                    Pulse = table.Column<int>(type: "int", nullable: true),
                    RespiratoryRate = table.Column<int>(type: "int", nullable: true),
                    SpO2 = table.Column<int>(type: "int", nullable: true),
                    GlucoseMgDl = table.Column<int>(type: "int", nullable: true),
                    PainScore = table.Column<int>(type: "int", nullable: true),
                    WeightKg = table.Column<decimal>(type: "decimal(5,1)", precision: 5, scale: 1, nullable: true),
                    ByStaffId = table.Column<int>(type: "int", nullable: true),
                    By = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: true),
                    StruckAt = table.Column<DateTime>(type: "datetime2", nullable: true),
                    StruckBy = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: true),
                    StruckReason = table.Column<string>(type: "nvarchar(300)", maxLength: 300, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ClinicVitalSigns", x => x.Id);
                    table.CheckConstraint("CK_ClinicVitalSigns_AnyValue", "COALESCE([TemperatureC], [Systolic], [Diastolic], [Pulse], [RespiratoryRate], [SpO2], [GlucoseMgDl], [PainScore], [WeightKg]) IS NOT NULL");
                    table.CheckConstraint("CK_ClinicVitalSigns_Diastolic", "[Diastolic] IS NULL OR [Diastolic] BETWEEN 20 AND 180");
                    table.CheckConstraint("CK_ClinicVitalSigns_Glucose", "[GlucoseMgDl] IS NULL OR [GlucoseMgDl] BETWEEN 10 AND 1000");
                    table.CheckConstraint("CK_ClinicVitalSigns_Pain", "[PainScore] IS NULL OR [PainScore] BETWEEN 0 AND 10");
                    table.CheckConstraint("CK_ClinicVitalSigns_Pulse", "[Pulse] IS NULL OR [Pulse] BETWEEN 20 AND 250");
                    table.CheckConstraint("CK_ClinicVitalSigns_Respiratory", "[RespiratoryRate] IS NULL OR [RespiratoryRate] BETWEEN 4 AND 80");
                    table.CheckConstraint("CK_ClinicVitalSigns_SpO2", "[SpO2] IS NULL OR [SpO2] BETWEEN 50 AND 100");
                    table.CheckConstraint("CK_ClinicVitalSigns_Struck", "([StruckAt] IS NULL AND [StruckReason] IS NULL) OR ([StruckAt] IS NOT NULL AND [StruckReason] IS NOT NULL)");
                    table.CheckConstraint("CK_ClinicVitalSigns_Systolic", "[Systolic] IS NULL OR [Systolic] BETWEEN 40 AND 260");
                    table.CheckConstraint("CK_ClinicVitalSigns_Temperature", "[TemperatureC] IS NULL OR [TemperatureC] BETWEEN 25.0 AND 45.0");
                    table.CheckConstraint("CK_ClinicVitalSigns_Weight", "[WeightKg] IS NULL OR [WeightKg] BETWEEN 2.0 AND 250.0");
                    table.ForeignKey(
                        name: "FK_ClinicVitalSigns_ClinicVisits_VisitId",
                        column: x => x.VisitId,
                        principalTable: "ClinicVisits",
                        principalColumn: "Id");
                });

            migrationBuilder.CreateTable(
                name: "DoctorConsultations",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    RecordKey = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    VisitId = table.Column<int>(type: "int", nullable: false),
                    StudentId = table.Column<int>(type: "int", nullable: false),
                    DoctorStaffId = table.Column<int>(type: "int", nullable: true),
                    DoctorName = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: true),
                    Status = table.Column<byte>(type: "tinyint", nullable: false),
                    StartedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    FinalizedAt = table.Column<DateTime>(type: "datetime2", nullable: true),
                    Revision = table.Column<int>(type: "int", nullable: false),
                    Observations = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    Findings = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    PreliminaryAssessment = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    Diagnosis = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    Plan = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    Recommendations = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    FollowUp = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    FollowUpOn = table.Column<DateOnly>(type: "date", nullable: true),
                    Referral = table.Column<byte>(type: "tinyint", nullable: true),
                    CanReturnToClass = table.Column<bool>(type: "bit", nullable: true),
                    GuardianCollectionRequired = table.Column<bool>(type: "bit", nullable: true),
                    CreatedBy = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: true),
                    UpdatedBy = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: true),
                    CreatedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    UpdatedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    RowVersion = table.Column<byte[]>(type: "rowversion", rowVersion: true, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_DoctorConsultations", x => x.Id);
                    table.CheckConstraint("CK_DoctorConsultations_Final", "([Status] = 1 AND [FinalizedAt] IS NULL AND [Revision] = 0) OR ([Status] = 2 AND [FinalizedAt] IS NOT NULL AND [Revision] >= 1)");
                    table.CheckConstraint("CK_DoctorConsultations_Referral", "[Referral] IS NULL OR [Referral] IN (1, 2, 3, 4, 99)");
                    table.CheckConstraint("CK_DoctorConsultations_Status", "[Status] BETWEEN 1 AND 2");
                    table.ForeignKey(
                        name: "FK_DoctorConsultations_ClinicVisits_VisitId",
                        column: x => x.VisitId,
                        principalTable: "ClinicVisits",
                        principalColumn: "Id");
                    table.ForeignKey(
                        name: "FK_DoctorConsultations_Students_StudentId",
                        column: x => x.StudentId,
                        principalTable: "Students",
                        principalColumn: "Id");
                });

            migrationBuilder.CreateTable(
                name: "GuardianNotifications",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    RecordKey = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    StudentId = table.Column<int>(type: "int", nullable: false),
                    VisitId = table.Column<int>(type: "int", nullable: true),
                    GuardianId = table.Column<int>(type: "int", nullable: false),
                    Event = table.Column<byte>(type: "tinyint", nullable: false),
                    Language = table.Column<string>(type: "varchar(2)", unicode: false, maxLength: 2, nullable: false),
                    Channel = table.Column<byte>(type: "tinyint", nullable: true),
                    Recipient = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: true),
                    Body = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    RequiresResponse = table.Column<bool>(type: "bit", nullable: false),
                    Status = table.Column<byte>(type: "tinyint", nullable: false),
                    Attempts = table.Column<int>(type: "int", nullable: false),
                    LastAttemptAt = table.Column<DateTime>(type: "datetime2", nullable: true),
                    NextAttemptAt = table.Column<DateTime>(type: "datetime2", nullable: true),
                    ProviderMessageId = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true),
                    LastError = table.Column<string>(type: "nvarchar(300)", maxLength: 300, nullable: true),
                    DeliveredAt = table.Column<DateTime>(type: "datetime2", nullable: true),
                    ManualContactAt = table.Column<DateTime>(type: "datetime2", nullable: true),
                    ManualContactBy = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: true),
                    ManualChannel = table.Column<byte>(type: "tinyint", nullable: true),
                    ManualOutcome = table.Column<byte>(type: "tinyint", nullable: true),
                    GuardianResponded = table.Column<bool>(type: "bit", nullable: true),
                    ResponseNote = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    CreatedBy = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: true),
                    UpdatedBy = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: true),
                    CreatedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    UpdatedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    RowVersion = table.Column<byte[]>(type: "rowversion", rowVersion: true, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_GuardianNotifications", x => x.Id);
                    table.CheckConstraint("CK_GuardianNotifications_Attempts", "[Attempts] BETWEEN 0 AND 20");
                    table.CheckConstraint("CK_GuardianNotifications_Channel", "[Channel] IS NULL OR [Channel] BETWEEN 1 AND 4");
                    table.CheckConstraint("CK_GuardianNotifications_Delivered", "([Status] = 4 AND [DeliveredAt] IS NOT NULL) OR ([Status] <> 4 AND [DeliveredAt] IS NULL)");
                    table.CheckConstraint("CK_GuardianNotifications_Event", "[Event] BETWEEN 1 AND 13");
                    table.CheckConstraint("CK_GuardianNotifications_Language", "[Language] IN ('ar', 'en')");
                    table.CheckConstraint("CK_GuardianNotifications_Manual", "[ManualContactAt] IS NULL OR ([ManualContactBy] IS NOT NULL AND [ManualOutcome] IS NOT NULL)");
                    table.CheckConstraint("CK_GuardianNotifications_Status", "[Status] BETWEEN 1 AND 6");
                    table.ForeignKey(
                        name: "FK_GuardianNotifications_ClinicVisits_VisitId",
                        column: x => x.VisitId,
                        principalTable: "ClinicVisits",
                        principalColumn: "Id");
                    table.ForeignKey(
                        name: "FK_GuardianNotifications_Guardians_GuardianId",
                        column: x => x.GuardianId,
                        principalTable: "Guardians",
                        principalColumn: "Id");
                    table.ForeignKey(
                        name: "FK_GuardianNotifications_Students_StudentId",
                        column: x => x.StudentId,
                        principalTable: "Students",
                        principalColumn: "Id");
                });

            migrationBuilder.CreateTable(
                name: "InjuryReports",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    RecordKey = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    Number = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    StudentId = table.Column<int>(type: "int", nullable: false),
                    ClinicVisitId = table.Column<int>(type: "int", nullable: true),
                    OccurredAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    FloorAreaId = table.Column<int>(type: "int", nullable: true),
                    LocationKind = table.Column<byte>(type: "tinyint", nullable: false),
                    LocationText = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: true),
                    Activity = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: true),
                    InjuryType = table.Column<byte>(type: "tinyint", nullable: true),
                    Severity = table.Column<byte>(type: "tinyint", nullable: true),
                    BodyParts = table.Column<string>(type: "nvarchar(4000)", maxLength: 4000, nullable: true),
                    HowItHappened = table.Column<string>(type: "nvarchar(max)", maxLength: 8000, nullable: true),
                    FirstAid = table.Column<string>(type: "nvarchar(max)", maxLength: 8000, nullable: true),
                    HospitalReferral = table.Column<bool>(type: "bit", nullable: false),
                    HeadInjury = table.Column<bool>(type: "bit", nullable: false),
                    SupervisingStaffId = table.Column<int>(type: "int", nullable: true),
                    IncidentId = table.Column<int>(type: "int", nullable: true),
                    IncidentLinkedAt = table.Column<DateTime>(type: "datetime2", nullable: true),
                    IncidentLinkedByStaffId = table.Column<int>(type: "int", nullable: true),
                    IncidentLinkedBy = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: true),
                    Status = table.Column<byte>(type: "tinyint", nullable: false),
                    SubmittedAt = table.Column<DateTime>(type: "datetime2", nullable: true),
                    ReviewedByStaffId = table.Column<int>(type: "int", nullable: true),
                    ReviewedBy = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: true),
                    ReviewedAt = table.Column<DateTime>(type: "datetime2", nullable: true),
                    ReviewNote = table.Column<string>(type: "nvarchar(max)", maxLength: 8000, nullable: true),
                    LastPrintedAt = table.Column<DateTime>(type: "datetime2", nullable: true),
                    CreatedBy = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: true),
                    UpdatedBy = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: true),
                    CreatedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    UpdatedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    RowVersion = table.Column<byte[]>(type: "rowversion", rowVersion: true, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_InjuryReports", x => x.Id);
                    table.CheckConstraint("CK_InjuryReports_Incident", "([IncidentId] IS NULL AND [IncidentLinkedAt] IS NULL) OR ([IncidentId] IS NOT NULL AND [IncidentLinkedAt] IS NOT NULL)");
                    table.CheckConstraint("CK_InjuryReports_Location", "[LocationKind] IN (1, 2, 3, 4, 5, 6, 7, 99)");
                    table.CheckConstraint("CK_InjuryReports_Severity", "[Severity] IS NULL OR [Severity] BETWEEN 1 AND 3");
                    table.CheckConstraint("CK_InjuryReports_Status", "[Status] BETWEEN 1 AND 4");
                    table.CheckConstraint("CK_InjuryReports_Type", "[InjuryType] IS NULL OR [InjuryType] IN (1, 2, 3, 4, 5, 6, 7, 8, 9, 99)");
                    table.ForeignKey(
                        name: "FK_InjuryReports_ClinicVisits_ClinicVisitId",
                        column: x => x.ClinicVisitId,
                        principalTable: "ClinicVisits",
                        principalColumn: "Id");
                    table.ForeignKey(
                        name: "FK_InjuryReports_FloorAreas_FloorAreaId",
                        column: x => x.FloorAreaId,
                        principalTable: "FloorAreas",
                        principalColumn: "Id");
                    table.ForeignKey(
                        name: "FK_InjuryReports_Incidents_IncidentId",
                        column: x => x.IncidentId,
                        principalTable: "Incidents",
                        principalColumn: "Id");
                    table.ForeignKey(
                        name: "FK_InjuryReports_StaffMembers_SupervisingStaffId",
                        column: x => x.SupervisingStaffId,
                        principalTable: "StaffMembers",
                        principalColumn: "Id");
                    table.ForeignKey(
                        name: "FK_InjuryReports_Students_StudentId",
                        column: x => x.StudentId,
                        principalTable: "Students",
                        principalColumn: "Id");
                });

            migrationBuilder.CreateTable(
                name: "SickLeaveCertificates",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    RecordKey = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    Number = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    StudentId = table.Column<int>(type: "int", nullable: false),
                    ClinicVisitId = table.Column<int>(type: "int", nullable: true),
                    FromDate = table.Column<DateOnly>(type: "date", nullable: false),
                    ToDate = table.Column<DateOnly>(type: "date", nullable: false),
                    IssuerType = table.Column<byte>(type: "tinyint", nullable: false),
                    IssuerName = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: false),
                    CertificateNumber = table.Column<string>(type: "nvarchar(60)", maxLength: 60, nullable: true),
                    FileId = table.Column<int>(type: "int", nullable: true),
                    ReceivedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    ReceivedByStaffId = table.Column<int>(type: "int", nullable: true),
                    ReceivedBy = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: true),
                    ReceivedChannel = table.Column<byte>(type: "tinyint", nullable: false),
                    LateSubmission = table.Column<bool>(type: "bit", nullable: false),
                    Status = table.Column<byte>(type: "tinyint", nullable: false),
                    DecisionReason = table.Column<string>(type: "nvarchar(300)", maxLength: 300, nullable: true),
                    ReviewedByStaffId = table.Column<int>(type: "int", nullable: true),
                    ReviewedBy = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: true),
                    ReviewedAt = table.Column<DateTime>(type: "datetime2", nullable: true),
                    CreatedBy = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: true),
                    UpdatedBy = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: true),
                    CreatedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    UpdatedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    RowVersion = table.Column<byte[]>(type: "rowversion", rowVersion: true, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_SickLeaveCertificates", x => x.Id);
                    table.CheckConstraint("CK_SickLeaveCertificates_Channel", "[ReceivedChannel] IN (1, 2, 99)");
                    table.CheckConstraint("CK_SickLeaveCertificates_Dates", "[ToDate] >= [FromDate]");
                    table.CheckConstraint("CK_SickLeaveCertificates_Decision", "[Status] IN (1, 2) OR [DecisionReason] IS NOT NULL");
                    table.CheckConstraint("CK_SickLeaveCertificates_Issuer", "[IssuerType] IN (1, 2, 3, 4, 5, 99)");
                    table.CheckConstraint("CK_SickLeaveCertificates_Status", "[Status] BETWEEN 1 AND 4");
                    table.ForeignKey(
                        name: "FK_SickLeaveCertificates_ClinicFiles_FileId",
                        column: x => x.FileId,
                        principalTable: "ClinicFiles",
                        principalColumn: "Id");
                    table.ForeignKey(
                        name: "FK_SickLeaveCertificates_ClinicVisits_ClinicVisitId",
                        column: x => x.ClinicVisitId,
                        principalTable: "ClinicVisits",
                        principalColumn: "Id");
                    table.ForeignKey(
                        name: "FK_SickLeaveCertificates_Students_StudentId",
                        column: x => x.StudentId,
                        principalTable: "Students",
                        principalColumn: "Id");
                });

            migrationBuilder.CreateTable(
                name: "PtcTeacherInterviews",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    PtcParentBookingId = table.Column<int>(type: "int", nullable: false),
                    PtcBookingSubjectId = table.Column<int>(type: "int", nullable: false),
                    TeacherStaffMemberId = table.Column<int>(type: "int", nullable: false),
                    Date = table.Column<DateOnly>(type: "date", nullable: false),
                    ScheduledStart = table.Column<TimeOnly>(type: "time", nullable: false),
                    ScheduledEnd = table.Column<TimeOnly>(type: "time", nullable: false),
                    ActualStart = table.Column<DateTime>(type: "datetime2", nullable: true),
                    ActualEnd = table.Column<DateTime>(type: "datetime2", nullable: true),
                    Status = table.Column<int>(type: "int", nullable: false),
                    CreatedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    UpdatedAt = table.Column<DateTime>(type: "datetime2", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_PtcTeacherInterviews", x => x.Id);
                    table.CheckConstraint("CK_PtcTeacherInterviews_Actual", "[ActualStart] IS NULL OR [ActualEnd] IS NULL OR [ActualEnd] >= [ActualStart]");
                    table.CheckConstraint("CK_PtcTeacherInterviews_Scheduled", "[ScheduledEnd] > [ScheduledStart]");
                    table.CheckConstraint("CK_PtcTeacherInterviews_Status", "[Status] BETWEEN 1 AND 5");
                    table.ForeignKey(
                        name: "FK_PtcTeacherInterviews_PtcBookingSubjects_PtcBookingSubjectId",
                        column: x => x.PtcBookingSubjectId,
                        principalTable: "PtcBookingSubjects",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_PtcTeacherInterviews_PtcParentBookings_PtcParentBookingId",
                        column: x => x.PtcParentBookingId,
                        principalTable: "PtcParentBookings",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_PtcTeacherInterviews_StaffMembers_TeacherStaffMemberId",
                        column: x => x.TeacherStaffMemberId,
                        principalTable: "StaffMembers",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "PtcFeedbackHistory",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    PtcFeedbackId = table.Column<int>(type: "int", nullable: false),
                    Kind = table.Column<int>(type: "int", nullable: false),
                    OldValue = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: true),
                    NewValue = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: true),
                    Note = table.Column<string>(type: "nvarchar(2000)", maxLength: 2000, nullable: true),
                    By = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: true),
                    At = table.Column<DateTime>(type: "datetime2", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_PtcFeedbackHistory", x => x.Id);
                    table.CheckConstraint("CK_PtcFeedbackHistory_Kind", "[Kind] BETWEEN 1 AND 7");
                    table.ForeignKey(
                        name: "FK_PtcFeedbackHistory_PtcFeedback_PtcFeedbackId",
                        column: x => x.PtcFeedbackId,
                        principalTable: "PtcFeedback",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "PtcTeacherFeedback",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    PtcFeedbackId = table.Column<int>(type: "int", nullable: false),
                    TeacherStaffMemberId = table.Column<int>(type: "int", nullable: false),
                    CommunicationRating = table.Column<int>(type: "int", nullable: true),
                    MeetingHelpful = table.Column<int>(type: "int", nullable: true),
                    Comment = table.Column<string>(type: "nvarchar(1000)", maxLength: 1000, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_PtcTeacherFeedback", x => x.Id);
                    table.CheckConstraint("CK_PtcTeacherFeedback_Communication", "[CommunicationRating] IS NULL OR [CommunicationRating] BETWEEN 1 AND 4");
                    table.CheckConstraint("CK_PtcTeacherFeedback_Helpful", "[MeetingHelpful] IS NULL OR [MeetingHelpful] BETWEEN 1 AND 3");
                    table.ForeignKey(
                        name: "FK_PtcTeacherFeedback_PtcFeedback_PtcFeedbackId",
                        column: x => x.PtcFeedbackId,
                        principalTable: "PtcFeedback",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_PtcTeacherFeedback_StaffMembers_TeacherStaffMemberId",
                        column: x => x.TeacherStaffMemberId,
                        principalTable: "StaffMembers",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "ClinicMedicationOrders",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    RecordKey = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    StudentId = table.Column<int>(type: "int", nullable: false),
                    VisitId = table.Column<int>(type: "int", nullable: false),
                    MedicineId = table.Column<int>(type: "int", nullable: false),
                    DoseAmount = table.Column<decimal>(type: "decimal(10,3)", precision: 10, scale: 3, nullable: false),
                    DoseUnit = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    Route = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: false),
                    Frequency = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: true),
                    Duration = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: true),
                    Instructions = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    Basis = table.Column<byte>(type: "tinyint", nullable: false),
                    StandingOrderId = table.Column<int>(type: "int", nullable: true),
                    AuthorizationId = table.Column<int>(type: "int", nullable: true),
                    PrescriptionFileId = table.Column<int>(type: "int", nullable: true),
                    PrescriberStaffId = table.Column<int>(type: "int", nullable: true),
                    PrescriberName = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: false),
                    OrderedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    Status = table.Column<byte>(type: "tinyint", nullable: false),
                    AllergyOverridden = table.Column<bool>(type: "bit", nullable: false),
                    OverrideReason = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    DuplicateAcknowledged = table.Column<bool>(type: "bit", nullable: false),
                    EndedAt = table.Column<DateTime>(type: "datetime2", nullable: true),
                    EndedBy = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: true),
                    EndedReason = table.Column<string>(type: "nvarchar(300)", maxLength: 300, nullable: true),
                    CreatedBy = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: true),
                    UpdatedBy = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: true),
                    CreatedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    UpdatedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    RowVersion = table.Column<byte[]>(type: "rowversion", rowVersion: true, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ClinicMedicationOrders", x => x.Id);
                    table.CheckConstraint("CK_ClinicMedicationOrders_Basis", "[Basis] BETWEEN 1 AND 3");
                    table.CheckConstraint("CK_ClinicMedicationOrders_BasisLink", "([Basis] = 1 AND [StandingOrderId] IS NULL AND [AuthorizationId] IS NULL AND [PrescriberStaffId] IS NOT NULL) OR ([Basis] = 2 AND [StandingOrderId] IS NOT NULL AND [AuthorizationId] IS NULL) OR ([Basis] = 3 AND [AuthorizationId] IS NOT NULL AND [StandingOrderId] IS NULL)");
                    table.CheckConstraint("CK_ClinicMedicationOrders_Dose", "[DoseAmount] > 0");
                    table.CheckConstraint("CK_ClinicMedicationOrders_Ended", "[Status] = 1 OR [EndedAt] IS NOT NULL");
                    table.CheckConstraint("CK_ClinicMedicationOrders_Override", "[AllergyOverridden] = 0 OR [OverrideReason] IS NOT NULL");
                    table.CheckConstraint("CK_ClinicMedicationOrders_Status", "[Status] BETWEEN 1 AND 3");
                    table.ForeignKey(
                        name: "FK_ClinicMedicationOrders_ClinicFiles_PrescriptionFileId",
                        column: x => x.PrescriptionFileId,
                        principalTable: "ClinicFiles",
                        principalColumn: "Id");
                    table.ForeignKey(
                        name: "FK_ClinicMedicationOrders_ClinicMedicines_MedicineId",
                        column: x => x.MedicineId,
                        principalTable: "ClinicMedicines",
                        principalColumn: "Id");
                    table.ForeignKey(
                        name: "FK_ClinicMedicationOrders_ClinicVisits_VisitId",
                        column: x => x.VisitId,
                        principalTable: "ClinicVisits",
                        principalColumn: "Id");
                    table.ForeignKey(
                        name: "FK_ClinicMedicationOrders_MedicationAuthorizations_AuthorizationId",
                        column: x => x.AuthorizationId,
                        principalTable: "MedicationAuthorizations",
                        principalColumn: "Id");
                    table.ForeignKey(
                        name: "FK_ClinicMedicationOrders_StandingOrders_StandingOrderId",
                        column: x => x.StandingOrderId,
                        principalTable: "StandingOrders",
                        principalColumn: "Id");
                    table.ForeignKey(
                        name: "FK_ClinicMedicationOrders_Students_StudentId",
                        column: x => x.StudentId,
                        principalTable: "Students",
                        principalColumn: "Id");
                });

            migrationBuilder.CreateTable(
                name: "ClinicObservationReadings",
                columns: table => new
                {
                    Id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    RecordKey = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    SessionId = table.Column<int>(type: "int", nullable: false),
                    VisitId = table.Column<int>(type: "int", nullable: false),
                    StudentId = table.Column<int>(type: "int", nullable: false),
                    At = table.Column<DateTime>(type: "datetime2", nullable: false),
                    VitalSignId = table.Column<int>(type: "int", nullable: true),
                    Trend = table.Column<byte>(type: "tinyint", nullable: false),
                    Note = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    ByStaffId = table.Column<int>(type: "int", nullable: true),
                    By = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ClinicObservationReadings", x => x.Id);
                    table.CheckConstraint("CK_ClinicObservationReadings_Trend", "[Trend] BETWEEN 1 AND 3");
                    table.ForeignKey(
                        name: "FK_ClinicObservationReadings_ClinicObservationSessions_SessionId",
                        column: x => x.SessionId,
                        principalTable: "ClinicObservationSessions",
                        principalColumn: "Id");
                    table.ForeignKey(
                        name: "FK_ClinicObservationReadings_ClinicVisits_VisitId",
                        column: x => x.VisitId,
                        principalTable: "ClinicVisits",
                        principalColumn: "Id");
                    table.ForeignKey(
                        name: "FK_ClinicObservationReadings_ClinicVitalSigns_VitalSignId",
                        column: x => x.VitalSignId,
                        principalTable: "ClinicVitalSigns",
                        principalColumn: "Id");
                });

            migrationBuilder.CreateTable(
                name: "NurseAssessments",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    RecordKey = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    VisitId = table.Column<int>(type: "int", nullable: false),
                    StudentId = table.Column<int>(type: "int", nullable: false),
                    AssessedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    MainComplaint = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    Symptoms = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    Onset = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    Avpu = table.Column<byte>(type: "tinyint", nullable: true),
                    VisibleInjury = table.Column<bool>(type: "bit", nullable: false),
                    InjuryDescription = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    Observations = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    Urgency = table.Column<byte>(type: "tinyint", nullable: false),
                    Decision = table.Column<byte>(type: "tinyint", nullable: false),
                    VitalSignId = table.Column<int>(type: "int", nullable: true),
                    OutOfRangeConfirmed = table.Column<bool>(type: "bit", nullable: false),
                    ByStaffId = table.Column<int>(type: "int", nullable: true),
                    By = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_NurseAssessments", x => x.Id);
                    table.CheckConstraint("CK_NurseAssessments_Avpu", "[Avpu] IS NULL OR [Avpu] BETWEEN 1 AND 4");
                    table.CheckConstraint("CK_NurseAssessments_Decision", "[Decision] BETWEEN 1 AND 6");
                    table.CheckConstraint("CK_NurseAssessments_Urgency", "[Urgency] BETWEEN 1 AND 4");
                    table.ForeignKey(
                        name: "FK_NurseAssessments_ClinicVisits_VisitId",
                        column: x => x.VisitId,
                        principalTable: "ClinicVisits",
                        principalColumn: "Id");
                    table.ForeignKey(
                        name: "FK_NurseAssessments_ClinicVitalSigns_VitalSignId",
                        column: x => x.VitalSignId,
                        principalTable: "ClinicVitalSigns",
                        principalColumn: "Id");
                    table.ForeignKey(
                        name: "FK_NurseAssessments_Students_StudentId",
                        column: x => x.StudentId,
                        principalTable: "Students",
                        principalColumn: "Id");
                });

            migrationBuilder.CreateTable(
                name: "ConsultationRevisions",
                columns: table => new
                {
                    Id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    RecordKey = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    ConsultationId = table.Column<int>(type: "int", nullable: false),
                    Revision = table.Column<int>(type: "int", nullable: false),
                    Snapshot = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    ChangedFields = table.Column<string>(type: "nvarchar(300)", maxLength: 300, nullable: true),
                    Reason = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    At = table.Column<DateTime>(type: "datetime2", nullable: false),
                    ByStaffId = table.Column<int>(type: "int", nullable: true),
                    By = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ConsultationRevisions", x => x.Id);
                    table.CheckConstraint("CK_ConsultationRevisions_Reason", "[Revision] = 1 OR [Reason] IS NOT NULL");
                    table.ForeignKey(
                        name: "FK_ConsultationRevisions_DoctorConsultations_ConsultationId",
                        column: x => x.ConsultationId,
                        principalTable: "DoctorConsultations",
                        principalColumn: "Id");
                });

            migrationBuilder.CreateTable(
                name: "NotificationDeliveryAttempts",
                columns: table => new
                {
                    Id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    NotificationId = table.Column<int>(type: "int", nullable: false),
                    Attempt = table.Column<int>(type: "int", nullable: false),
                    Channel = table.Column<byte>(type: "tinyint", nullable: true),
                    Result = table.Column<byte>(type: "tinyint", nullable: false),
                    Detail = table.Column<string>(type: "nvarchar(300)", maxLength: 300, nullable: true),
                    ProviderMessageId = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true),
                    At = table.Column<DateTime>(type: "datetime2", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_NotificationDeliveryAttempts", x => x.Id);
                    table.CheckConstraint("CK_NotificationDeliveryAttempts_Result", "[Result] BETWEEN 1 AND 4");
                    table.ForeignKey(
                        name: "FK_NotificationDeliveryAttempts_GuardianNotifications_NotificationId",
                        column: x => x.NotificationId,
                        principalTable: "GuardianNotifications",
                        principalColumn: "Id");
                });

            migrationBuilder.CreateTable(
                name: "ClinicAttachments",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    RecordKey = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    VisitId = table.Column<int>(type: "int", nullable: false),
                    StudentId = table.Column<int>(type: "int", nullable: false),
                    InjuryReportId = table.Column<int>(type: "int", nullable: true),
                    FileId = table.Column<int>(type: "int", nullable: false),
                    Category = table.Column<byte>(type: "tinyint", nullable: false),
                    Description = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    CapturedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    UploadedByStaffId = table.Column<int>(type: "int", nullable: true),
                    UploadedBy = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: true),
                    EmergencyBasis = table.Column<bool>(type: "bit", nullable: false),
                    EmergencyReason = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    RetainUntil = table.Column<DateOnly>(type: "date", nullable: false),
                    LegalHold = table.Column<bool>(type: "bit", nullable: false),
                    RemovedAt = table.Column<DateTime>(type: "datetime2", nullable: true),
                    RemovedBy = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: true),
                    RemovedReason = table.Column<string>(type: "nvarchar(300)", maxLength: 300, nullable: true),
                    DestroyedAt = table.Column<DateTime>(type: "datetime2", nullable: true),
                    CreatedBy = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: true),
                    UpdatedBy = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: true),
                    CreatedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    UpdatedAt = table.Column<DateTime>(type: "datetime2", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ClinicAttachments", x => x.Id);
                    table.CheckConstraint("CK_ClinicAttachments_Category", "[Category] BETWEEN 1 AND 6");
                    table.CheckConstraint("CK_ClinicAttachments_Emergency", "[EmergencyBasis] = 0 OR [EmergencyReason] IS NOT NULL");
                    table.CheckConstraint("CK_ClinicAttachments_Removed", "[RemovedAt] IS NULL OR ([RemovedBy] IS NOT NULL AND [RemovedReason] IS NOT NULL)");
                    table.ForeignKey(
                        name: "FK_ClinicAttachments_ClinicFiles_FileId",
                        column: x => x.FileId,
                        principalTable: "ClinicFiles",
                        principalColumn: "Id");
                    table.ForeignKey(
                        name: "FK_ClinicAttachments_ClinicVisits_VisitId",
                        column: x => x.VisitId,
                        principalTable: "ClinicVisits",
                        principalColumn: "Id");
                    table.ForeignKey(
                        name: "FK_ClinicAttachments_InjuryReports_InjuryReportId",
                        column: x => x.InjuryReportId,
                        principalTable: "InjuryReports",
                        principalColumn: "Id");
                    table.ForeignKey(
                        name: "FK_ClinicAttachments_Students_StudentId",
                        column: x => x.StudentId,
                        principalTable: "Students",
                        principalColumn: "Id");
                });

            migrationBuilder.CreateTable(
                name: "InjuryWitnesses",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    InjuryReportId = table.Column<int>(type: "int", nullable: false),
                    StaffMemberId = table.Column<int>(type: "int", nullable: true),
                    Name = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_InjuryWitnesses", x => x.Id);
                    table.CheckConstraint("CK_InjuryWitnesses_Who", "[StaffMemberId] IS NOT NULL OR [Name] IS NOT NULL");
                    table.ForeignKey(
                        name: "FK_InjuryWitnesses_InjuryReports_InjuryReportId",
                        column: x => x.InjuryReportId,
                        principalTable: "InjuryReports",
                        principalColumn: "Id");
                    table.ForeignKey(
                        name: "FK_InjuryWitnesses_StaffMembers_StaffMemberId",
                        column: x => x.StaffMemberId,
                        principalTable: "StaffMembers",
                        principalColumn: "Id");
                });

            migrationBuilder.CreateTable(
                name: "MedicationAdministrations",
                columns: table => new
                {
                    Id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    RecordKey = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    SubmissionKey = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    StudentId = table.Column<int>(type: "int", nullable: false),
                    AuthorizationId = table.Column<int>(type: "int", nullable: true),
                    StandingOrderId = table.Column<int>(type: "int", nullable: true),
                    ClinicVisitId = table.Column<int>(type: "int", nullable: true),
                    ClinicOrderId = table.Column<int>(type: "int", nullable: true),
                    IdentityCheck = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true),
                    ScheduledFor = table.Column<DateTime>(type: "datetime2", nullable: true),
                    GivenAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    DoseGiven = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: true),
                    Outcome = table.Column<byte>(type: "tinyint", nullable: false),
                    Note = table.Column<string>(type: "nvarchar(4000)", maxLength: 4000, nullable: true),
                    RightsConfirmed = table.Column<byte>(type: "tinyint", nullable: false),
                    LabelRechecked = table.Column<bool>(type: "bit", nullable: false),
                    PhotoShown = table.Column<bool>(type: "bit", nullable: false),
                    Overrides = table.Column<byte>(type: "tinyint", nullable: false),
                    OverrideReason = table.Column<string>(type: "nvarchar(300)", maxLength: 300, nullable: true),
                    OverrideByStaffId = table.Column<int>(type: "int", nullable: true),
                    OverrideBy = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: true),
                    GuardianNotified = table.Column<bool>(type: "bit", nullable: false),
                    ControlledStoreChecked = table.Column<bool>(type: "bit", nullable: false),
                    WitnessStaffId = table.Column<int>(type: "int", nullable: true),
                    WitnessName = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: true),
                    CorrectsId = table.Column<long>(type: "bigint", nullable: true),
                    CorrectionReason = table.Column<string>(type: "nvarchar(300)", maxLength: 300, nullable: true),
                    ByStaffId = table.Column<int>(type: "int", nullable: true),
                    By = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: true),
                    CreatedAt = table.Column<DateTime>(type: "datetime2", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_MedicationAdministrations", x => x.Id);
                    table.CheckConstraint("CK_MedicationAdministrations_Correction", "([CorrectsId] IS NULL AND [CorrectionReason] IS NULL) OR ([CorrectsId] IS NOT NULL AND [CorrectionReason] IS NOT NULL)");
                    table.CheckConstraint("CK_MedicationAdministrations_Given", "[Outcome] NOT IN (1, 8) OR [RightsConfirmed] = 31");
                    table.CheckConstraint("CK_MedicationAdministrations_OneBasis", "([AuthorizationId] IS NOT NULL AND [StandingOrderId] IS NULL) OR ([AuthorizationId] IS NULL AND [StandingOrderId] IS NOT NULL) OR ([AuthorizationId] IS NULL AND [StandingOrderId] IS NULL AND [ClinicOrderId] IS NOT NULL)");
                    table.CheckConstraint("CK_MedicationAdministrations_Outcome", "[Outcome] BETWEEN 1 AND 8");
                    table.CheckConstraint("CK_MedicationAdministrations_Override", "[Overrides] = 0 OR [OverrideReason] IS NOT NULL");
                    table.CheckConstraint("CK_MedicationAdministrations_Witness", "[WitnessStaffId] IS NULL OR [ByStaffId] IS NULL OR [WitnessStaffId] <> [ByStaffId]");
                    table.ForeignKey(
                        name: "FK_MedicationAdministrations_ClinicMedicationOrders_ClinicOrderId",
                        column: x => x.ClinicOrderId,
                        principalTable: "ClinicMedicationOrders",
                        principalColumn: "Id");
                    table.ForeignKey(
                        name: "FK_MedicationAdministrations_ClinicVisits_ClinicVisitId",
                        column: x => x.ClinicVisitId,
                        principalTable: "ClinicVisits",
                        principalColumn: "Id");
                    table.ForeignKey(
                        name: "FK_MedicationAdministrations_MedicationAdministrations_CorrectsId",
                        column: x => x.CorrectsId,
                        principalTable: "MedicationAdministrations",
                        principalColumn: "Id");
                    table.ForeignKey(
                        name: "FK_MedicationAdministrations_MedicationAuthorizations_AuthorizationId",
                        column: x => x.AuthorizationId,
                        principalTable: "MedicationAuthorizations",
                        principalColumn: "Id");
                    table.ForeignKey(
                        name: "FK_MedicationAdministrations_StaffMembers_WitnessStaffId",
                        column: x => x.WitnessStaffId,
                        principalTable: "StaffMembers",
                        principalColumn: "Id");
                    table.ForeignKey(
                        name: "FK_MedicationAdministrations_StandingOrders_StandingOrderId",
                        column: x => x.StandingOrderId,
                        principalTable: "StandingOrders",
                        principalColumn: "Id");
                    table.ForeignKey(
                        name: "FK_MedicationAdministrations_Students_StudentId",
                        column: x => x.StudentId,
                        principalTable: "Students",
                        principalColumn: "Id");
                });

            migrationBuilder.CreateTable(
                name: "ClinicAdverseReactions",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    RecordKey = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    StudentId = table.Column<int>(type: "int", nullable: false),
                    VisitId = table.Column<int>(type: "int", nullable: true),
                    AdministrationId = table.Column<long>(type: "bigint", nullable: true),
                    OrderId = table.Column<int>(type: "int", nullable: true),
                    ObservedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    Severity = table.Column<byte>(type: "tinyint", nullable: false),
                    Description = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    ActionTaken = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    DoctorInformedAt = table.Column<DateTime>(type: "datetime2", nullable: true),
                    DoctorInformedBy = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: true),
                    FollowUpId = table.Column<int>(type: "int", nullable: true),
                    ByStaffId = table.Column<int>(type: "int", nullable: true),
                    By = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: true),
                    CreatedBy = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: true),
                    UpdatedBy = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: true),
                    CreatedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    UpdatedAt = table.Column<DateTime>(type: "datetime2", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ClinicAdverseReactions", x => x.Id);
                    table.CheckConstraint("CK_ClinicAdverseReactions_Severity", "[Severity] BETWEEN 1 AND 3");
                    table.ForeignKey(
                        name: "FK_ClinicAdverseReactions_ClinicFollowUps_FollowUpId",
                        column: x => x.FollowUpId,
                        principalTable: "ClinicFollowUps",
                        principalColumn: "Id");
                    table.ForeignKey(
                        name: "FK_ClinicAdverseReactions_ClinicMedicationOrders_OrderId",
                        column: x => x.OrderId,
                        principalTable: "ClinicMedicationOrders",
                        principalColumn: "Id");
                    table.ForeignKey(
                        name: "FK_ClinicAdverseReactions_ClinicVisits_VisitId",
                        column: x => x.VisitId,
                        principalTable: "ClinicVisits",
                        principalColumn: "Id");
                    table.ForeignKey(
                        name: "FK_ClinicAdverseReactions_MedicationAdministrations_AdministrationId",
                        column: x => x.AdministrationId,
                        principalTable: "MedicationAdministrations",
                        principalColumn: "Id");
                    table.ForeignKey(
                        name: "FK_ClinicAdverseReactions_Students_StudentId",
                        column: x => x.StudentId,
                        principalTable: "Students",
                        principalColumn: "Id");
                });

            migrationBuilder.CreateTable(
                name: "ClinicStockTransactions",
                columns: table => new
                {
                    Id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    BatchId = table.Column<int>(type: "int", nullable: false),
                    MedicineId = table.Column<int>(type: "int", nullable: false),
                    Kind = table.Column<byte>(type: "tinyint", nullable: false),
                    Quantity = table.Column<decimal>(type: "decimal(12,3)", precision: 12, scale: 3, nullable: false),
                    BalanceAfter = table.Column<decimal>(type: "decimal(12,3)", precision: 12, scale: 3, nullable: false),
                    Reason = table.Column<string>(type: "nvarchar(300)", maxLength: 300, nullable: true),
                    AdministrationId = table.Column<long>(type: "bigint", nullable: true),
                    ReversesId = table.Column<long>(type: "bigint", nullable: true),
                    At = table.Column<DateTime>(type: "datetime2", nullable: false),
                    ByStaffId = table.Column<int>(type: "int", nullable: true),
                    By = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ClinicStockTransactions", x => x.Id);
                    table.CheckConstraint("CK_ClinicStockTransactions_BalanceAfter", "[BalanceAfter] >= 0");
                    table.CheckConstraint("CK_ClinicStockTransactions_Kind", "[Kind] BETWEEN 1 AND 7");
                    table.CheckConstraint("CK_ClinicStockTransactions_NonZero", "[Quantity] <> 0");
                    table.CheckConstraint("CK_ClinicStockTransactions_Reason", "[Kind] IN (1, 2) OR [Reason] IS NOT NULL");
                    table.CheckConstraint("CK_ClinicStockTransactions_Reversal", "([Kind] = 6 AND [ReversesId] IS NOT NULL) OR ([Kind] <> 6 AND [ReversesId] IS NULL)");
                    table.CheckConstraint("CK_ClinicStockTransactions_Sign", "([Kind] = 1 AND [Quantity] > 0) OR ([Kind] IN (2, 4, 5) AND [Quantity] < 0) OR [Kind] IN (3, 6, 7)");
                    table.ForeignKey(
                        name: "FK_ClinicStockTransactions_ClinicMedicines_MedicineId",
                        column: x => x.MedicineId,
                        principalTable: "ClinicMedicines",
                        principalColumn: "Id");
                    table.ForeignKey(
                        name: "FK_ClinicStockTransactions_ClinicStockBatches_BatchId",
                        column: x => x.BatchId,
                        principalTable: "ClinicStockBatches",
                        principalColumn: "Id");
                    table.ForeignKey(
                        name: "FK_ClinicStockTransactions_ClinicStockTransactions_ReversesId",
                        column: x => x.ReversesId,
                        principalTable: "ClinicStockTransactions",
                        principalColumn: "Id");
                    table.ForeignKey(
                        name: "FK_ClinicStockTransactions_MedicationAdministrations_AdministrationId",
                        column: x => x.AdministrationId,
                        principalTable: "MedicationAdministrations",
                        principalColumn: "Id");
                });

            migrationBuilder.CreateTable(
                name: "MedicationErrorReports",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    RecordKey = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    Number = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    StudentId = table.Column<int>(type: "int", nullable: false),
                    AuthorizationId = table.Column<int>(type: "int", nullable: true),
                    StandingOrderId = table.Column<int>(type: "int", nullable: true),
                    AdministrationId = table.Column<long>(type: "bigint", nullable: true),
                    ClinicVisitId = table.Column<int>(type: "int", nullable: true),
                    OccurredAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    ReportedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    ReportedByStaffId = table.Column<int>(type: "int", nullable: true),
                    ReportedBy = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: true),
                    ErrorType = table.Column<byte>(type: "tinyint", nullable: false),
                    Description = table.Column<string>(type: "nvarchar(max)", maxLength: 8000, nullable: true),
                    ImmediateResponse = table.Column<string>(type: "nvarchar(max)", maxLength: 8000, nullable: true),
                    DoctorInformedAt = table.Column<DateTime>(type: "datetime2", nullable: true),
                    DoctorInformedBy = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true),
                    PrincipalInformedAt = table.Column<DateTime>(type: "datetime2", nullable: true),
                    PrincipalInformedBy = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true),
                    GuardianInformedAt = table.Column<DateTime>(type: "datetime2", nullable: true),
                    GuardianInformedBy = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true),
                    FollowUp = table.Column<string>(type: "nvarchar(max)", maxLength: 8000, nullable: true),
                    FollowUpDueOn = table.Column<DateOnly>(type: "date", nullable: true),
                    FollowUpDoneAt = table.Column<DateTime>(type: "datetime2", nullable: true),
                    Status = table.Column<byte>(type: "tinyint", nullable: false),
                    ReviewedByStaffId = table.Column<int>(type: "int", nullable: true),
                    ReviewedBy = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: true),
                    ReviewedAt = table.Column<DateTime>(type: "datetime2", nullable: true),
                    ReviewNote = table.Column<string>(type: "nvarchar(max)", maxLength: 8000, nullable: true),
                    CreatedBy = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: true),
                    UpdatedBy = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: true),
                    CreatedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    UpdatedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    RowVersion = table.Column<byte[]>(type: "rowversion", rowVersion: true, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_MedicationErrorReports", x => x.Id);
                    table.CheckConstraint("CK_MedicationErrorReports_Reported", "[ReportedAt] >= [OccurredAt]");
                    table.CheckConstraint("CK_MedicationErrorReports_Status", "[Status] BETWEEN 1 AND 4");
                    table.CheckConstraint("CK_MedicationErrorReports_Type", "[ErrorType] IN (1, 2, 3, 4, 5, 6, 7, 99)");
                    table.ForeignKey(
                        name: "FK_MedicationErrorReports_ClinicVisits_ClinicVisitId",
                        column: x => x.ClinicVisitId,
                        principalTable: "ClinicVisits",
                        principalColumn: "Id");
                    table.ForeignKey(
                        name: "FK_MedicationErrorReports_MedicationAdministrations_AdministrationId",
                        column: x => x.AdministrationId,
                        principalTable: "MedicationAdministrations",
                        principalColumn: "Id");
                    table.ForeignKey(
                        name: "FK_MedicationErrorReports_MedicationAuthorizations_AuthorizationId",
                        column: x => x.AuthorizationId,
                        principalTable: "MedicationAuthorizations",
                        principalColumn: "Id");
                    table.ForeignKey(
                        name: "FK_MedicationErrorReports_StandingOrders_StandingOrderId",
                        column: x => x.StandingOrderId,
                        principalTable: "StandingOrders",
                        principalColumn: "Id");
                    table.ForeignKey(
                        name: "FK_MedicationErrorReports_Students_StudentId",
                        column: x => x.StudentId,
                        principalTable: "Students",
                        principalColumn: "Id");
                });

            migrationBuilder.InsertData(
                table: "Classes",
                columns: new[] { "Id", "Capacity", "CreatedAt", "IsActive", "Name", "NormalizedName", "SortOrder", "UpdatedAt" },
                values: new object[,]
                {
                    { 1, 22, new DateTime(2026, 11, 10, 0, 0, 0, 0, DateTimeKind.Utc), true, "PreK", "PREK", 10, new DateTime(2026, 11, 10, 0, 0, 0, 0, DateTimeKind.Utc) },
                    { 2, 22, new DateTime(2026, 11, 10, 0, 0, 0, 0, DateTimeKind.Utc), true, "KG1A", "KG1A", 20, new DateTime(2026, 11, 10, 0, 0, 0, 0, DateTimeKind.Utc) },
                    { 3, 22, new DateTime(2026, 11, 10, 0, 0, 0, 0, DateTimeKind.Utc), true, "KG1B", "KG1B", 30, new DateTime(2026, 11, 10, 0, 0, 0, 0, DateTimeKind.Utc) },
                    { 4, 22, new DateTime(2026, 11, 10, 0, 0, 0, 0, DateTimeKind.Utc), true, "KG2A", "KG2A", 40, new DateTime(2026, 11, 10, 0, 0, 0, 0, DateTimeKind.Utc) },
                    { 5, 22, new DateTime(2026, 11, 10, 0, 0, 0, 0, DateTimeKind.Utc), true, "KG2B", "KG2B", 50, new DateTime(2026, 11, 10, 0, 0, 0, 0, DateTimeKind.Utc) },
                    { 6, 22, new DateTime(2026, 11, 10, 0, 0, 0, 0, DateTimeKind.Utc), true, "G1A", "G1A", 60, new DateTime(2026, 11, 10, 0, 0, 0, 0, DateTimeKind.Utc) },
                    { 7, 22, new DateTime(2026, 11, 10, 0, 0, 0, 0, DateTimeKind.Utc), true, "G1B", "G1B", 70, new DateTime(2026, 11, 10, 0, 0, 0, 0, DateTimeKind.Utc) },
                    { 8, 22, new DateTime(2026, 11, 10, 0, 0, 0, 0, DateTimeKind.Utc), true, "G2A", "G2A", 80, new DateTime(2026, 11, 10, 0, 0, 0, 0, DateTimeKind.Utc) },
                    { 9, 22, new DateTime(2026, 11, 10, 0, 0, 0, 0, DateTimeKind.Utc), true, "G2B", "G2B", 90, new DateTime(2026, 11, 10, 0, 0, 0, 0, DateTimeKind.Utc) },
                    { 10, 22, new DateTime(2026, 11, 10, 0, 0, 0, 0, DateTimeKind.Utc), true, "G3A", "G3A", 100, new DateTime(2026, 11, 10, 0, 0, 0, 0, DateTimeKind.Utc) },
                    { 11, 22, new DateTime(2026, 11, 10, 0, 0, 0, 0, DateTimeKind.Utc), true, "G3B", "G3B", 110, new DateTime(2026, 11, 10, 0, 0, 0, 0, DateTimeKind.Utc) },
                    { 12, 22, new DateTime(2026, 11, 10, 0, 0, 0, 0, DateTimeKind.Utc), true, "G4A", "G4A", 120, new DateTime(2026, 11, 10, 0, 0, 0, 0, DateTimeKind.Utc) },
                    { 13, 22, new DateTime(2026, 11, 10, 0, 0, 0, 0, DateTimeKind.Utc), true, "G4B", "G4B", 130, new DateTime(2026, 11, 10, 0, 0, 0, 0, DateTimeKind.Utc) },
                    { 14, 22, new DateTime(2026, 11, 10, 0, 0, 0, 0, DateTimeKind.Utc), true, "G5A", "G5A", 140, new DateTime(2026, 11, 10, 0, 0, 0, 0, DateTimeKind.Utc) },
                    { 15, 22, new DateTime(2026, 11, 10, 0, 0, 0, 0, DateTimeKind.Utc), true, "G5B", "G5B", 150, new DateTime(2026, 11, 10, 0, 0, 0, 0, DateTimeKind.Utc) },
                    { 16, 22, new DateTime(2026, 11, 10, 0, 0, 0, 0, DateTimeKind.Utc), true, "G6A", "G6A", 160, new DateTime(2026, 11, 10, 0, 0, 0, 0, DateTimeKind.Utc) },
                    { 17, 22, new DateTime(2026, 11, 10, 0, 0, 0, 0, DateTimeKind.Utc), true, "G6B", "G6B", 170, new DateTime(2026, 11, 10, 0, 0, 0, 0, DateTimeKind.Utc) },
                    { 18, 22, new DateTime(2026, 11, 10, 0, 0, 0, 0, DateTimeKind.Utc), true, "G7A", "G7A", 180, new DateTime(2026, 11, 10, 0, 0, 0, 0, DateTimeKind.Utc) },
                    { 19, 22, new DateTime(2026, 11, 10, 0, 0, 0, 0, DateTimeKind.Utc), true, "G7B", "G7B", 190, new DateTime(2026, 11, 10, 0, 0, 0, 0, DateTimeKind.Utc) },
                    { 20, 22, new DateTime(2026, 11, 10, 0, 0, 0, 0, DateTimeKind.Utc), true, "G8A", "G8A", 200, new DateTime(2026, 11, 10, 0, 0, 0, 0, DateTimeKind.Utc) },
                    { 21, 22, new DateTime(2026, 11, 10, 0, 0, 0, 0, DateTimeKind.Utc), true, "G8B", "G8B", 210, new DateTime(2026, 11, 10, 0, 0, 0, 0, DateTimeKind.Utc) },
                    { 22, 22, new DateTime(2026, 11, 10, 0, 0, 0, 0, DateTimeKind.Utc), true, "G9A", "G9A", 220, new DateTime(2026, 11, 10, 0, 0, 0, 0, DateTimeKind.Utc) },
                    { 23, 22, new DateTime(2026, 11, 10, 0, 0, 0, 0, DateTimeKind.Utc), true, "G9B", "G9B", 230, new DateTime(2026, 11, 10, 0, 0, 0, 0, DateTimeKind.Utc) },
                    { 24, 22, new DateTime(2026, 11, 10, 0, 0, 0, 0, DateTimeKind.Utc), true, "G10A", "G10A", 240, new DateTime(2026, 11, 10, 0, 0, 0, 0, DateTimeKind.Utc) },
                    { 25, 22, new DateTime(2026, 11, 10, 0, 0, 0, 0, DateTimeKind.Utc), true, "G10B", "G10B", 250, new DateTime(2026, 11, 10, 0, 0, 0, 0, DateTimeKind.Utc) }
                });

            migrationBuilder.InsertData(
                table: "ClearanceDepartments",
                columns: new[] { "Id", "BlocksApproval", "CreatedAt", "Description", "IsActive", "Name", "SortOrder", "UpdatedAt" },
                values: new object[,]
                {
                    { 1, false, new DateTime(2026, 12, 11, 0, 0, 0, 0, DateTimeKind.Utc), "Fees and other amounts owed.", true, "Finance", 10, new DateTime(2026, 12, 11, 0, 0, 0, 0, DateTimeKind.Utc) },
                    { 2, false, new DateTime(2026, 12, 11, 0, 0, 0, 0, DateTimeKind.Utc), "School books, devices and other items issued to the student.", true, "Books & Inventory", 20, new DateTime(2026, 12, 11, 0, 0, 0, 0, DateTimeKind.Utc) },
                    { 3, false, new DateTime(2026, 12, 11, 0, 0, 0, 0, DateTimeKind.Utc), "Medication or medical items held by the clinic.", true, "Clinic", 30, new DateTime(2026, 12, 11, 0, 0, 0, 0, DateTimeKind.Utc) },
                    { 4, false, new DateTime(2026, 12, 11, 0, 0, 0, 0, DateTimeKind.Utc), "Student file, documents and certificates.", true, "Student Affairs", 40, new DateTime(2026, 12, 11, 0, 0, 0, 0, DateTimeKind.Utc) },
                    { 5, false, new DateTime(2026, 12, 11, 0, 0, 0, 0, DateTimeKind.Utc), "Borrowed library books.", false, "Library", 50, new DateTime(2026, 12, 11, 0, 0, 0, 0, DateTimeKind.Utc) }
                });

            migrationBuilder.InsertData(
                table: "Departments",
                columns: new[] { "Id", "Description", "Name", "NormalizedName", "SortOrder", "Subcategories", "SubcategoryLabel", "SubjectLabel" },
                values: new object[,]
                {
                    { 1, null, "Arabic", "ARABIC", 1, null, null, null },
                    { 2, null, "English", "ENGLISH", 2, null, null, null },
                    { 3, null, "Math", "MATH", 3, null, null, null },
                    { 4, null, "Science", "SCIENCE", 4, null, null, null },
                    { 5, null, "ASS", "ASS", 5, null, null, null },
                    { 6, null, "ESS", "ESS", 6, null, null, null },
                    { 7, null, "Religion", "RELIGION", 7, "Islamic,Christian", "Religion type", "Subject" },
                    { 8, null, "PE", "PE", 8, null, null, null },
                    { 9, null, "Art", "ART", 9, null, null, null },
                    { 10, null, "ICT", "ICT", 10, "ICT,AI", "Specialisation", null },
                    { 11, null, "Music", "MUSIC", 11, null, null, null },
                    { 12, null, "Library / Reading", "LIBRARY / READING", 12, null, null, null },
                    { 13, null, "Second Language", "SECOND LANGUAGE", 13, "French,Deutsch", "Language", null },
                    { 14, null, "Drama", "DRAMA", 14, null, null, null },
                    { 15, "Wellbeing, Support & Development", "WSD", "WSD", 15, "Wellbeing,Support,Discipline,Character Building", "Subdepartment", null }
                });

            migrationBuilder.InsertData(
                table: "DutyMainDuties",
                columns: new[] { "Id", "CreatedAt", "CreatedBy", "Icon", "Name", "Slug", "SortOrder", "Summary" },
                values: new object[,]
                {
                    { 1, new DateTime(2026, 11, 16, 0, 0, 0, 0, DateTimeKind.Utc), null, "shield-check", "Morning Duty", "morning", 1, "Students arrival check, morning revision in the classrooms and the morning assembly line-up." },
                    { 2, new DateTime(2026, 11, 16, 0, 0, 0, 0, DateTimeKind.Utc), null, "sun", "Midday Duty", "midday", 2, "Break supervision by stage: Pre-K / KG1, KG2, Lower and Upper Elementary, Middle / High School." },
                    { 3, new DateTime(2026, 11, 16, 0, 0, 0, 0, DateTimeKind.Utc), null, "door", "Dismissal Duty", "dismissal", 3, "End-of-day duties: students leaving by bus and pickup at the gates." }
                });

            migrationBuilder.InsertData(
                table: "DutySections",
                columns: new[] { "Id", "CreatedAt", "CreatedBy", "DetailsPending", "DutyType", "Grades", "HasClasses", "Icon", "Name", "RetiredOn", "Slug", "SortOrder", "Summary" },
                values: new object[,]
                {
                    { 1, new DateTime(2026, 11, 16, 0, 0, 0, 0, DateTimeKind.Utc), null, false, 1, null, false, "users", "Students Arrival Check", null, "students-arrival", 1, "Staff on duty while students arrive at school." },
                    { 2, new DateTime(2026, 11, 16, 0, 0, 0, 0, DateTimeKind.Utc), null, false, 1, null, true, "door", "Morning Revision", null, "in-class-morning", 2, "Classroom revision before the first lesson: which teacher revised which lesson with which class, and when they entered and left." },
                    { 3, new DateTime(2026, 11, 16, 0, 0, 0, 0, DateTimeKind.Utc), null, true, 1, null, false, "activity", "Morning Assembly (Line) / Proadcast", null, "morning-assembly", 3, "Assembly line-up and proadcast duty." },
                    { 4, new DateTime(2026, 11, 16, 0, 0, 0, 0, DateTimeKind.Utc), null, false, 2, "Grades 7–10", false, "users", "Middle / High School Break", null, "middle-high-break", 5, "Break supervision for grades 7–10." },
                    { 5, new DateTime(2026, 11, 16, 0, 0, 0, 0, DateTimeKind.Utc), null, false, 2, "Grades 4–6", false, "users", "Upper Elementary", null, "upper-elementary", 4, "Break supervision for grades 4–6." },
                    { 6, new DateTime(2026, 11, 16, 0, 0, 0, 0, DateTimeKind.Utc), null, false, 2, "Grades 1–3", false, "users", "Lower Elementary", null, "lower-elementary", 3, "Break supervision for grades 1–3." },
                    { 7, new DateTime(2026, 11, 16, 0, 0, 0, 0, DateTimeKind.Utc), null, false, 2, "Grade KG2", false, "school", "KG2", null, "kg2", 2, "Break supervision for KG2." },
                    { 8, new DateTime(2026, 11, 16, 0, 0, 0, 0, DateTimeKind.Utc), null, false, 2, "Grades Pre-K and KG1", false, "school", "Pre-K / KG1", null, "prek-kg1", 1, "Break supervision for Pre-K and KG1." },
                    { 9, new DateTime(2026, 11, 16, 0, 0, 0, 0, DateTimeKind.Utc), null, false, 3, null, false, "door", "Bus", null, "bus", 1, "Staff seeing students onto the school buses. Gate and bus details go in location and notes." },
                    { 10, new DateTime(2026, 11, 16, 0, 0, 0, 0, DateTimeKind.Utc), null, false, 3, null, false, "user", "Pickup", null, "pickup", 2, "Staff handing students over to parents at pickup. Gate details go in location and notes." }
                });

            migrationBuilder.InsertData(
                table: "FloorAuditItems",
                columns: new[] { "Id", "AppliesTo", "CreatedAt", "CreatedBy", "Description", "IsActive", "IsDefault", "IsRequired", "Name", "NormalizedName", "ResponseType", "SortOrder", "UpdatedAt", "UpdatedBy" },
                values: new object[,]
                {
                    { 1, 1, new DateTime(2026, 11, 10, 0, 0, 0, 0, DateTimeKind.Utc), null, "Students in the classroom at the time of the inspection.", true, true, true, "Student Count", "STUDENT COUNT", 5, 10, new DateTime(2026, 11, 10, 0, 0, 0, 0, DateTimeKind.Utc), null },
                    { 2, 1, new DateTime(2026, 11, 10, 0, 0, 0, 0, DateTimeKind.Utc), null, "A teacher or staff member is with the class.", true, true, true, "Teacher / Staff Presence", "TEACHER / STAFF PRESENCE", 4, 20, new DateTime(2026, 11, 10, 0, 0, 0, 0, DateTimeKind.Utc), null },
                    { 3, 1, new DateTime(2026, 11, 10, 0, 0, 0, 0, DateTimeKind.Utc), null, null, true, true, true, "Classroom Cleanliness", "CLASSROOM CLEANLINESS", 3, 30, new DateTime(2026, 11, 10, 0, 0, 0, 0, DateTimeKind.Utc), null },
                    { 4, 1, new DateTime(2026, 11, 10, 0, 0, 0, 0, DateTimeKind.Utc), null, "No hazard to students (furniture, windows, cables, behaviour).", true, true, true, "Student Safety", "STUDENT SAFETY", 1, 40, new DateTime(2026, 11, 10, 0, 0, 0, 0, DateTimeKind.Utc), null },
                    { 5, 1, new DateTime(2026, 11, 10, 0, 0, 0, 0, DateTimeKind.Utc), null, "Lights, air conditioning, doors, windows and furniture.", true, true, true, "Classroom Condition", "CLASSROOM CONDITION", 3, 50, new DateTime(2026, 11, 10, 0, 0, 0, 0, DateTimeKind.Utc), null },
                    { 6, 1, new DateTime(2026, 11, 10, 0, 0, 0, 0, DateTimeKind.Utc), null, null, true, true, true, "Classroom Organization", "CLASSROOM ORGANIZATION", 3, 60, new DateTime(2026, 11, 10, 0, 0, 0, 0, DateTimeKind.Utc), null },
                    { 7, 1, new DateTime(2026, 11, 10, 0, 0, 0, 0, DateTimeKind.Utc), null, "Board, screen and the materials needed for the lesson.", true, true, true, "Equipment and Learning Materials", "EQUIPMENT AND LEARNING MATERIALS", 3, 70, new DateTime(2026, 11, 10, 0, 0, 0, 0, DateTimeKind.Utc), null },
                    { 8, 1, new DateTime(2026, 11, 10, 0, 0, 0, 0, DateTimeKind.Utc), null, "Anything written here is recorded as an issue.", true, true, false, "Any Issues or Incidents", "ANY ISSUES OR INCIDENTS", 7, 80, new DateTime(2026, 11, 10, 0, 0, 0, 0, DateTimeKind.Utc), null },
                    { 9, 2, new DateTime(2026, 11, 10, 0, 0, 0, 0, DateTimeKind.Utc), null, null, true, true, true, "Cleanliness", "CLEANLINESS", 3, 90, new DateTime(2026, 11, 10, 0, 0, 0, 0, DateTimeKind.Utc), null },
                    { 10, 2, new DateTime(2026, 11, 10, 0, 0, 0, 0, DateTimeKind.Utc), null, "No hazard (wet floor, broken fittings, blocked exits).", true, true, true, "Safety", "SAFETY", 1, 100, new DateTime(2026, 11, 10, 0, 0, 0, 0, DateTimeKind.Utc), null },
                    { 11, 2, new DateTime(2026, 11, 10, 0, 0, 0, 0, DateTimeKind.Utc), null, "The facility is open and can be used.", true, true, true, "Accessibility", "ACCESSIBILITY", 2, 110, new DateTime(2026, 11, 10, 0, 0, 0, 0, DateTimeKind.Utc), null },
                    { 12, 2, new DateTime(2026, 11, 10, 0, 0, 0, 0, DateTimeKind.Utc), null, null, true, true, true, "Facility Condition", "FACILITY CONDITION", 3, 120, new DateTime(2026, 11, 10, 0, 0, 0, 0, DateTimeKind.Utc), null },
                    { 13, 2, new DateTime(2026, 11, 10, 0, 0, 0, 0, DateTimeKind.Utc), null, null, true, true, true, "Equipment Condition", "EQUIPMENT CONDITION", 3, 130, new DateTime(2026, 11, 10, 0, 0, 0, 0, DateTimeKind.Utc), null },
                    { 14, 2, new DateTime(2026, 11, 10, 0, 0, 0, 0, DateTimeKind.Utc), null, "Describe any maintenance needed; anything written here is recorded as an issue.", true, true, false, "Maintenance Issues", "MAINTENANCE ISSUES", 7, 140, new DateTime(2026, 11, 10, 0, 0, 0, 0, DateTimeKind.Utc), null },
                    { 15, 2, new DateTime(2026, 11, 10, 0, 0, 0, 0, DateTimeKind.Utc), null, null, true, true, false, "Any Other Observations", "ANY OTHER OBSERVATIONS", 6, 150, new DateTime(2026, 11, 10, 0, 0, 0, 0, DateTimeKind.Utc), null }
                });

            migrationBuilder.InsertData(
                table: "SchoolFloors",
                columns: new[] { "Id", "CreatedAt", "CreatedBy", "GradeRange", "IsActive", "Name", "NormalizedName", "SortOrder", "UpdatedAt", "UpdatedBy" },
                values: new object[,]
                {
                    { 1, new DateTime(2026, 11, 10, 0, 0, 0, 0, DateTimeKind.Utc), null, null, true, "Ground Floor", "GROUND FLOOR", 0, new DateTime(2026, 11, 10, 0, 0, 0, 0, DateTimeKind.Utc), null },
                    { 2, new DateTime(2026, 11, 10, 0, 0, 0, 0, DateTimeKind.Utc), null, null, true, "1st Floor", "1ST FLOOR", 1, new DateTime(2026, 11, 10, 0, 0, 0, 0, DateTimeKind.Utc), null },
                    { 3, new DateTime(2026, 11, 10, 0, 0, 0, 0, DateTimeKind.Utc), null, null, true, "2nd Floor", "2ND FLOOR", 2, new DateTime(2026, 11, 10, 0, 0, 0, 0, DateTimeKind.Utc), null },
                    { 4, new DateTime(2026, 11, 10, 0, 0, 0, 0, DateTimeKind.Utc), null, null, true, "3rd Floor", "3RD FLOOR", 3, new DateTime(2026, 11, 10, 0, 0, 0, 0, DateTimeKind.Utc), null }
                });

            migrationBuilder.InsertData(
                table: "SchoolGrades",
                columns: new[] { "Id", "ActivatedAt", "ActivatedBy", "ActivatedByStaffId", "Code", "CreatedAt", "IsActive", "UpdatedAt" },
                values: new object[,]
                {
                    { 1, null, null, null, "PREK", new DateTime(2026, 12, 17, 0, 0, 0, 0, DateTimeKind.Utc), true, new DateTime(2026, 12, 17, 0, 0, 0, 0, DateTimeKind.Utc) },
                    { 2, null, null, null, "KG1", new DateTime(2026, 12, 17, 0, 0, 0, 0, DateTimeKind.Utc), true, new DateTime(2026, 12, 17, 0, 0, 0, 0, DateTimeKind.Utc) },
                    { 3, null, null, null, "KG2", new DateTime(2026, 12, 17, 0, 0, 0, 0, DateTimeKind.Utc), true, new DateTime(2026, 12, 17, 0, 0, 0, 0, DateTimeKind.Utc) },
                    { 4, null, null, null, "G1", new DateTime(2026, 12, 17, 0, 0, 0, 0, DateTimeKind.Utc), true, new DateTime(2026, 12, 17, 0, 0, 0, 0, DateTimeKind.Utc) },
                    { 5, null, null, null, "G2", new DateTime(2026, 12, 17, 0, 0, 0, 0, DateTimeKind.Utc), true, new DateTime(2026, 12, 17, 0, 0, 0, 0, DateTimeKind.Utc) },
                    { 6, null, null, null, "G3", new DateTime(2026, 12, 17, 0, 0, 0, 0, DateTimeKind.Utc), true, new DateTime(2026, 12, 17, 0, 0, 0, 0, DateTimeKind.Utc) },
                    { 7, null, null, null, "G4", new DateTime(2026, 12, 17, 0, 0, 0, 0, DateTimeKind.Utc), true, new DateTime(2026, 12, 17, 0, 0, 0, 0, DateTimeKind.Utc) },
                    { 8, null, null, null, "G5", new DateTime(2026, 12, 17, 0, 0, 0, 0, DateTimeKind.Utc), true, new DateTime(2026, 12, 17, 0, 0, 0, 0, DateTimeKind.Utc) },
                    { 9, null, null, null, "G6", new DateTime(2026, 12, 17, 0, 0, 0, 0, DateTimeKind.Utc), true, new DateTime(2026, 12, 17, 0, 0, 0, 0, DateTimeKind.Utc) },
                    { 10, null, null, null, "G7", new DateTime(2026, 12, 17, 0, 0, 0, 0, DateTimeKind.Utc), true, new DateTime(2026, 12, 17, 0, 0, 0, 0, DateTimeKind.Utc) },
                    { 11, null, null, null, "G8", new DateTime(2026, 12, 17, 0, 0, 0, 0, DateTimeKind.Utc), true, new DateTime(2026, 12, 17, 0, 0, 0, 0, DateTimeKind.Utc) },
                    { 12, null, null, null, "G9", new DateTime(2026, 12, 17, 0, 0, 0, 0, DateTimeKind.Utc), true, new DateTime(2026, 12, 17, 0, 0, 0, 0, DateTimeKind.Utc) },
                    { 13, null, null, null, "G10", new DateTime(2026, 12, 17, 0, 0, 0, 0, DateTimeKind.Utc), true, new DateTime(2026, 12, 17, 0, 0, 0, 0, DateTimeKind.Utc) },
                    { 14, null, null, null, "G11", new DateTime(2026, 12, 17, 0, 0, 0, 0, DateTimeKind.Utc), false, new DateTime(2026, 12, 17, 0, 0, 0, 0, DateTimeKind.Utc) },
                    { 15, null, null, null, "G12", new DateTime(2026, 12, 17, 0, 0, 0, 0, DateTimeKind.Utc), false, new DateTime(2026, 12, 17, 0, 0, 0, 0, DateTimeKind.Utc) }
                });

            migrationBuilder.InsertData(
                table: "StaffDocumentTypes",
                columns: new[] { "Id", "Audience", "CreatedAt", "Description", "IsActive", "IsRequired", "Name", "SortOrder", "TracksExpiry", "UpdatedAt", "UpdatedBy" },
                values: new object[,]
                {
                    { 1, 0, new DateTime(2026, 12, 3, 0, 0, 0, 0, DateTimeKind.Utc), "A copy of the national ID card or passport.", true, false, "ID Copy", 20, true, new DateTime(2026, 12, 3, 0, 0, 0, 0, DateTimeKind.Utc), null },
                    { 2, 0, new DateTime(2026, 12, 3, 0, 0, 0, 0, DateTimeKind.Utc), "The signed employment contract and its renewals.", true, false, "Contract", 30, false, new DateTime(2026, 12, 3, 0, 0, 0, 0, DateTimeKind.Utc), null },
                    { 3, 0, new DateTime(2026, 12, 3, 0, 0, 0, 0, DateTimeKind.Utc), "A recent personal photo of the staff member.", true, false, "Avatar", 10, false, new DateTime(2026, 12, 3, 0, 0, 0, 0, DateTimeKind.Utc), null },
                    { 4, 0, new DateTime(2026, 12, 3, 0, 0, 0, 0, DateTimeKind.Utc), "University degree or graduation certificate.", true, false, "Graduation Certificate", 40, false, new DateTime(2026, 12, 3, 0, 0, 0, 0, DateTimeKind.Utc), null },
                    { 5, 0, new DateTime(2026, 12, 3, 0, 0, 0, 0, DateTimeKind.Utc), "The staff member's birth certificate.", true, false, "Birth Certificate", 50, false, new DateTime(2026, 12, 3, 0, 0, 0, 0, DateTimeKind.Utc), null },
                    { 6, 0, new DateTime(2026, 12, 3, 0, 0, 0, 0, DateTimeKind.Utc), "The labor office notice for the staff member.", true, false, "Labor Office Notice", 70, false, new DateTime(2026, 12, 3, 0, 0, 0, 0, DateTimeKind.Utc), null },
                    { 7, 0, new DateTime(2026, 12, 3, 0, 0, 0, 0, DateTimeKind.Utc), "Military service status certificate, where applicable.", true, false, "Military Certificate", 60, false, new DateTime(2026, 12, 3, 0, 0, 0, 0, DateTimeKind.Utc), null },
                    { 8, 0, new DateTime(2026, 12, 3, 0, 0, 0, 0, DateTimeKind.Utc), "Criminal record (good conduct) certificate.", true, false, "Criminal Record", 90, true, new DateTime(2026, 12, 3, 0, 0, 0, 0, DateTimeKind.Utc), null },
                    { 9, 0, new DateTime(2026, 12, 3, 0, 0, 0, 0, DateTimeKind.Utc), "The social insurance print (insurance record).", true, false, "Social Insurance Print", 80, false, new DateTime(2026, 12, 3, 0, 0, 0, 0, DateTimeKind.Utc), null }
                });

            migrationBuilder.InsertData(
                table: "StudentDocumentTypes",
                columns: new[] { "Id", "Applicability", "ApplicabilityNote", "CreatedAt", "Description", "IsActive", "IsHealthDocument", "IsRecommended", "IsRequired", "Name", "RecordsComputerIssued", "RequiredForAdmission", "ResponsibleDepartment", "SortOrder", "TracksExpiry", "UpdatedAt" },
                values: new object[,]
                {
                    { 1, (byte)1, null, new DateTime(2026, 12, 11, 0, 0, 0, 0, DateTimeKind.Utc), "Official birth certificate (شهادة الميلاد).", true, null, false, false, "Birth certificate", true, false, null, 10, false, new DateTime(2026, 12, 11, 0, 0, 0, 0, DateTimeKind.Utc) },
                    { 2, (byte)1, null, new DateTime(2026, 12, 11, 0, 0, 0, 0, DateTimeKind.Utc), "The student's national ID card or passport.", true, null, false, false, "National ID or passport copy", false, false, null, 20, true, new DateTime(2026, 12, 11, 0, 0, 0, 0, DateTimeKind.Utc) },
                    { 3, (byte)1, null, new DateTime(2026, 12, 11, 0, 0, 0, 0, DateTimeKind.Utc), "Recent passport-size photos.", true, null, false, false, "Personal photos", false, false, null, 30, false, new DateTime(2026, 12, 11, 0, 0, 0, 0, DateTimeKind.Utc) },
                    { 4, (byte)1, null, new DateTime(2026, 12, 11, 0, 0, 0, 0, DateTimeKind.Utc), "Result or certificate from the previous school.", true, null, false, false, "Previous school certificate", false, false, null, 40, false, new DateTime(2026, 12, 11, 0, 0, 0, 0, DateTimeKind.Utc) },
                    { 5, (byte)1, null, new DateTime(2026, 12, 11, 0, 0, 0, 0, DateTimeKind.Utc), "Transfer card or file (بطاقة نقل) for a student joining from another school.", true, null, false, false, "Transfer file from previous school", false, false, null, 50, false, new DateTime(2026, 12, 11, 0, 0, 0, 0, DateTimeKind.Utc) },
                    { 6, (byte)1, null, new DateTime(2026, 12, 11, 0, 0, 0, 0, DateTimeKind.Utc), "Vaccination card or record.", true, null, false, false, "Vaccination record", false, false, null, 60, false, new DateTime(2026, 12, 11, 0, 0, 0, 0, DateTimeKind.Utc) },
                    { 7, (byte)1, null, new DateTime(2026, 12, 11, 0, 0, 0, 0, DateTimeKind.Utc), "The guardian's national ID or passport.", true, null, false, false, "Guardian ID copy", false, false, null, 70, true, new DateTime(2026, 12, 11, 0, 0, 0, 0, DateTimeKind.Utc) },
                    { 8, (byte)1, null, new DateTime(2026, 12, 11, 0, 0, 0, 0, DateTimeKind.Utc), "A medical report, when the family provides one.", true, null, false, false, "Medical report", false, false, null, 80, false, new DateTime(2026, 12, 11, 0, 0, 0, 0, DateTimeKind.Utc) }
                });

            migrationBuilder.InsertData(
                table: "TimeSlots",
                columns: new[] { "Id", "ArchivedAt", "EndTime", "IsActive", "Name", "Number", "ReplacesTimeSlotId", "SchoolClassId", "StartTime", "UpdatedAt", "UpdatedBy" },
                values: new object[,]
                {
                    { 1, null, null, true, null, 1, null, null, null, new DateTime(2026, 11, 10, 0, 0, 0, 0, DateTimeKind.Utc), null },
                    { 2, null, null, true, null, 2, null, null, null, new DateTime(2026, 11, 10, 0, 0, 0, 0, DateTimeKind.Utc), null },
                    { 3, null, null, true, null, 3, null, null, null, new DateTime(2026, 11, 10, 0, 0, 0, 0, DateTimeKind.Utc), null },
                    { 4, null, null, true, null, 4, null, null, null, new DateTime(2026, 11, 10, 0, 0, 0, 0, DateTimeKind.Utc), null },
                    { 5, null, null, true, null, 5, null, null, null, new DateTime(2026, 11, 10, 0, 0, 0, 0, DateTimeKind.Utc), null },
                    { 6, null, null, true, null, 6, null, null, null, new DateTime(2026, 11, 10, 0, 0, 0, 0, DateTimeKind.Utc), null },
                    { 7, null, null, true, null, 7, null, null, null, new DateTime(2026, 11, 10, 0, 0, 0, 0, DateTimeKind.Utc), null },
                    { 8, null, null, true, null, 8, null, null, null, new DateTime(2026, 11, 10, 0, 0, 0, 0, DateTimeKind.Utc), null },
                    { 9, null, null, true, null, 9, null, null, null, new DateTime(2026, 11, 10, 0, 0, 0, 0, DateTimeKind.Utc), null },
                    { 10, null, null, true, null, 10, null, null, null, new DateTime(2026, 11, 10, 0, 0, 0, 0, DateTimeKind.Utc), null }
                });

            migrationBuilder.InsertData(
                table: "DepartmentSubcategories",
                columns: new[] { "Id", "CreatedAt", "DepartmentId", "IsActive", "Name", "NormalizedName", "ParentId", "SortOrder", "UpdatedAt" },
                values: new object[,]
                {
                    { 1, new DateTime(2026, 11, 10, 0, 0, 0, 0, DateTimeKind.Utc), 7, true, "Islamic", "ISLAMIC", null, 1, new DateTime(2026, 11, 10, 0, 0, 0, 0, DateTimeKind.Utc) },
                    { 2, new DateTime(2026, 11, 10, 0, 0, 0, 0, DateTimeKind.Utc), 7, true, "Christian", "CHRISTIAN", null, 2, new DateTime(2026, 11, 10, 0, 0, 0, 0, DateTimeKind.Utc) },
                    { 6, new DateTime(2026, 11, 10, 0, 0, 0, 0, DateTimeKind.Utc), 13, true, "French", "FRENCH", null, 1, new DateTime(2026, 11, 10, 0, 0, 0, 0, DateTimeKind.Utc) },
                    { 7, new DateTime(2026, 11, 10, 0, 0, 0, 0, DateTimeKind.Utc), 13, true, "Deutsch", "DEUTSCH", null, 2, new DateTime(2026, 11, 10, 0, 0, 0, 0, DateTimeKind.Utc) },
                    { 8, new DateTime(2026, 11, 10, 0, 0, 0, 0, DateTimeKind.Utc), 10, true, "ICT", "ICT", null, 1, new DateTime(2026, 11, 10, 0, 0, 0, 0, DateTimeKind.Utc) },
                    { 9, new DateTime(2026, 11, 10, 0, 0, 0, 0, DateTimeKind.Utc), 10, true, "AI", "AI", null, 2, new DateTime(2026, 11, 10, 0, 0, 0, 0, DateTimeKind.Utc) },
                    { 10, new DateTime(2026, 11, 10, 0, 0, 0, 0, DateTimeKind.Utc), 15, true, "Wellbeing", "WELLBEING", null, 1, new DateTime(2026, 11, 10, 0, 0, 0, 0, DateTimeKind.Utc) },
                    { 11, new DateTime(2026, 11, 10, 0, 0, 0, 0, DateTimeKind.Utc), 15, true, "Support", "SUPPORT", null, 2, new DateTime(2026, 11, 10, 0, 0, 0, 0, DateTimeKind.Utc) },
                    { 12, new DateTime(2026, 11, 10, 0, 0, 0, 0, DateTimeKind.Utc), 15, true, "Discipline", "DISCIPLINE", null, 3, new DateTime(2026, 11, 10, 0, 0, 0, 0, DateTimeKind.Utc) },
                    { 13, new DateTime(2026, 11, 10, 0, 0, 0, 0, DateTimeKind.Utc), 15, true, "Character Building", "CHARACTER BUILDING", null, 4, new DateTime(2026, 11, 10, 0, 0, 0, 0, DateTimeKind.Utc) },
                    { 3, new DateTime(2026, 11, 10, 0, 0, 0, 0, DateTimeKind.Utc), 7, true, "Religion", "RELIGION", 1, 1, new DateTime(2026, 11, 10, 0, 0, 0, 0, DateTimeKind.Utc) },
                    { 4, new DateTime(2026, 11, 10, 0, 0, 0, 0, DateTimeKind.Utc), 7, true, "Quran", "QURAN", 1, 2, new DateTime(2026, 11, 10, 0, 0, 0, 0, DateTimeKind.Utc) },
                    { 5, new DateTime(2026, 11, 10, 0, 0, 0, 0, DateTimeKind.Utc), 7, true, "Christian Religion", "CHRISTIAN RELIGION", 2, 1, new DateTime(2026, 11, 10, 0, 0, 0, 0, DateTimeKind.Utc) }
                });

            migrationBuilder.CreateIndex(
                name: "IX_AcademicMaterialRecords_DepartmentId",
                table: "AcademicMaterialRecords",
                column: "DepartmentId");

            migrationBuilder.CreateIndex(
                name: "IX_AcademicMaterialRecords_TimetableAssignmentId",
                table: "AcademicMaterialRecords",
                column: "TimetableAssignmentId");

            migrationBuilder.CreateIndex(
                name: "UX_AcademicMaterials_RecordLesson",
                table: "AcademicMaterialRecords",
                columns: new[] { "BelongingsRecordId", "TimetableAssignmentId" },
                unique: true,
                filter: "[TimetableAssignmentId] IS NOT NULL");

            migrationBuilder.CreateIndex(
                name: "UX_AcademicMaterials_RecordSubject",
                table: "AcademicMaterialRecords",
                columns: new[] { "BelongingsRecordId", "DepartmentId", "Subject" },
                unique: true,
                filter: "[TimetableAssignmentId] IS NULL");

            migrationBuilder.CreateIndex(
                name: "IX_AcademicQuarters_AcademicYearId_Number",
                table: "AcademicQuarters",
                columns: new[] { "AcademicYearId", "Number" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_AcademicYears_Name",
                table: "AcademicYears",
                column: "Name",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_AccountAuditEvents_At",
                table: "AccountAuditEvents",
                column: "At");

            migrationBuilder.CreateIndex(
                name: "IX_AccountAuditEvents_TargetStaffMemberId",
                table: "AccountAuditEvents",
                column: "TargetStaffMemberId");

            migrationBuilder.CreateIndex(
                name: "IX_AccountAuditEvents_TargetStudentId",
                table: "AccountAuditEvents",
                column: "TargetStudentId");

            migrationBuilder.CreateIndex(
                name: "IX_AccountAuditEvents_TargetUserId",
                table: "AccountAuditEvents",
                column: "TargetUserId");

            migrationBuilder.CreateIndex(
                name: "IX_Activities_DepartmentId",
                table: "Activities",
                column: "DepartmentId");

            migrationBuilder.CreateIndex(
                name: "UX_Activities_Name",
                table: "Activities",
                column: "NormalizedName",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_ActivityClasses_SchoolClassId",
                table: "ActivityClasses",
                column: "SchoolClassId");

            migrationBuilder.CreateIndex(
                name: "IX_ActivityHistory_SchoolActivityId_At",
                table: "ActivityHistory",
                columns: new[] { "SchoolActivityId", "At" });

            migrationBuilder.CreateIndex(
                name: "IX_ActivitySchedule_SchoolActivityId_Day_StartTime",
                table: "ActivitySchedule",
                columns: new[] { "SchoolActivityId", "Day", "StartTime" });

            migrationBuilder.CreateIndex(
                name: "IX_ActivitySessionCoverage_SessionDate",
                table: "ActivitySessionCoverage",
                column: "SessionDate");

            migrationBuilder.CreateIndex(
                name: "UX_ActivitySessionCoverage_Lesson",
                table: "ActivitySessionCoverage",
                columns: new[] { "TimetableAssignmentId", "SessionDate" },
                unique: true,
                filter: "[TimetableAssignmentId] IS NOT NULL");

            migrationBuilder.CreateIndex(
                name: "UX_ActivitySessionCoverage_Meeting",
                table: "ActivitySessionCoverage",
                columns: new[] { "ActivityScheduleId", "SessionDate" },
                unique: true,
                filter: "[ActivityScheduleId] IS NOT NULL");

            migrationBuilder.CreateIndex(
                name: "IX_ActivityStaff_StaffMemberId",
                table: "ActivityStaff",
                column: "StaffMemberId");

            migrationBuilder.CreateIndex(
                name: "IX_AdmissionAgeRules_Grade",
                table: "AdmissionAgeRules",
                column: "Grade",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_AdmissionApplications_AcademicYearId_Status",
                table: "AdmissionApplications",
                columns: new[] { "AcademicYearId", "Status" });

            migrationBuilder.CreateIndex(
                name: "IX_AdmissionApplications_AdmissionPeriodId",
                table: "AdmissionApplications",
                column: "AdmissionPeriodId");

            migrationBuilder.CreateIndex(
                name: "IX_AdmissionApplications_AssessorStaffId",
                table: "AdmissionApplications",
                column: "AssessorStaffId");

            migrationBuilder.CreateIndex(
                name: "IX_AdmissionApplications_Guardian1NormalizedPhone",
                table: "AdmissionApplications",
                column: "Guardian1NormalizedPhone");

            migrationBuilder.CreateIndex(
                name: "IX_AdmissionApplications_Number",
                table: "AdmissionApplications",
                column: "Number",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_AdmissionApplications_PlacedClassId",
                table: "AdmissionApplications",
                column: "PlacedClassId");

            migrationBuilder.CreateIndex(
                name: "IX_AdmissionApplications_StudentId",
                table: "AdmissionApplications",
                column: "StudentId",
                unique: true,
                filter: "[StudentId] IS NOT NULL");

            migrationBuilder.CreateIndex(
                name: "IX_AdmissionPeriods_AcademicYearId",
                table: "AdmissionPeriods",
                column: "AcademicYearId");

            migrationBuilder.CreateIndex(
                name: "IX_AspNetRoleClaims_RoleId",
                table: "AspNetRoleClaims",
                column: "RoleId");

            migrationBuilder.CreateIndex(
                name: "RoleNameIndex",
                table: "AspNetRoles",
                column: "NormalizedName",
                unique: true,
                filter: "[NormalizedName] IS NOT NULL");

            migrationBuilder.CreateIndex(
                name: "IX_AspNetUserClaims_UserId",
                table: "AspNetUserClaims",
                column: "UserId");

            migrationBuilder.CreateIndex(
                name: "IX_AspNetUserLogins_UserId",
                table: "AspNetUserLogins",
                column: "UserId");

            migrationBuilder.CreateIndex(
                name: "IX_AspNetUserRoles_RoleId",
                table: "AspNetUserRoles",
                column: "RoleId");

            migrationBuilder.CreateIndex(
                name: "UserNameIndex",
                table: "AspNetUsers",
                column: "NormalizedUserName",
                unique: true,
                filter: "[NormalizedUserName] IS NOT NULL");

            migrationBuilder.CreateIndex(
                name: "UX_AspNetUsers_NormalizedEmail",
                table: "AspNetUsers",
                column: "NormalizedEmail",
                unique: true,
                filter: "[NormalizedEmail] IS NOT NULL");

            migrationBuilder.CreateIndex(
                name: "UX_AspNetUsers_StaffMember",
                table: "AspNetUsers",
                column: "StaffMemberId",
                unique: true,
                filter: "[StaffMemberId] IS NOT NULL");

            migrationBuilder.CreateIndex(
                name: "UX_AspNetUsers_Student",
                table: "AspNetUsers",
                column: "StudentId",
                unique: true,
                filter: "[StudentId] IS NOT NULL");

            migrationBuilder.CreateIndex(
                name: "IX_AttendanceAlertEvents_AttendanceAlertId_At",
                table: "AttendanceAlertEvents",
                columns: new[] { "AttendanceAlertId", "At" });

            migrationBuilder.CreateIndex(
                name: "IX_AttendanceAlerts_SchoolClassId",
                table: "AttendanceAlerts",
                column: "SchoolClassId");

            migrationBuilder.CreateIndex(
                name: "IX_AttendanceAlerts_Status_Type_LastDate",
                table: "AttendanceAlerts",
                columns: new[] { "Status", "Type", "LastDate" });

            migrationBuilder.CreateIndex(
                name: "IX_AttendanceAlerts_StudentId_Type",
                table: "AttendanceAlerts",
                columns: new[] { "StudentId", "Type" });

            migrationBuilder.CreateIndex(
                name: "IX_AttendanceAlerts_TimetableAssignmentId",
                table: "AttendanceAlerts",
                column: "TimetableAssignmentId");

            migrationBuilder.CreateIndex(
                name: "UX_AttendanceAlert_Key",
                table: "AttendanceAlerts",
                column: "Key",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_AttendanceExcuses_OneLivePerReference",
                table: "AttendanceExcuses",
                columns: new[] { "SupportingReferenceType", "SupportingReferenceId" },
                unique: true,
                filter: "[Status] IN (1, 2)");

            migrationBuilder.CreateIndex(
                name: "IX_AttendanceExcuses_StudentId_FromDate_ToDate",
                table: "AttendanceExcuses",
                columns: new[] { "StudentId", "FromDate", "ToDate" });

            migrationBuilder.CreateIndex(
                name: "IX_BelongingsChanges_BelongingsRecordId_ChangedAt",
                table: "BelongingsChanges",
                columns: new[] { "BelongingsRecordId", "ChangedAt" });

            migrationBuilder.CreateIndex(
                name: "IX_BelongingsNoteHistory_BelongingsRecordId_ChangedAt",
                table: "BelongingsNoteHistory",
                columns: new[] { "BelongingsRecordId", "ChangedAt" });

            migrationBuilder.CreateIndex(
                name: "IX_BelongingsRecords_AcademicQuarterId_Date",
                table: "BelongingsRecords",
                columns: new[] { "AcademicQuarterId", "Date" });

            migrationBuilder.CreateIndex(
                name: "IX_BelongingsRecords_SchoolClassId",
                table: "BelongingsRecords",
                column: "SchoolClassId");

            migrationBuilder.CreateIndex(
                name: "UX_Belongings_StudentDay",
                table: "BelongingsRecords",
                columns: new[] { "StudentId", "Date" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_Classes_NormalizedName",
                table: "Classes",
                column: "NormalizedName",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_Classes_SortOrder",
                table: "Classes",
                column: "SortOrder");

            migrationBuilder.CreateIndex(
                name: "IX_ClassTeachingAssignments_AcademicYearId",
                table: "ClassTeachingAssignments",
                column: "AcademicYearId");

            migrationBuilder.CreateIndex(
                name: "IX_ClassTeachingAssignments_StaffMemberId_AcademicYearId",
                table: "ClassTeachingAssignments",
                columns: new[] { "StaffMemberId", "AcademicYearId" });

            migrationBuilder.CreateIndex(
                name: "UX_ClassTeaching_CoTeacher",
                table: "ClassTeachingAssignments",
                columns: new[] { "SchoolClassId", "AcademicYearId" },
                unique: true,
                filter: "[IsActive] = 1 AND [Role] = 2");

            migrationBuilder.CreateIndex(
                name: "UX_ClassTeaching_Homeroom",
                table: "ClassTeachingAssignments",
                columns: new[] { "SchoolClassId", "AcademicYearId" },
                unique: true,
                filter: "[IsActive] = 1 AND [Role] = 1");

            migrationBuilder.CreateIndex(
                name: "UX_ClassTeaching_StaffOnce",
                table: "ClassTeachingAssignments",
                columns: new[] { "SchoolClassId", "AcademicYearId", "StaffMemberId" },
                unique: true,
                filter: "[IsActive] = 1");

            migrationBuilder.CreateIndex(
                name: "IX_ClassTeachingHistory_AcademicYearId",
                table: "ClassTeachingHistory",
                column: "AcademicYearId");

            migrationBuilder.CreateIndex(
                name: "IX_ClassTeachingHistory_SchoolClassId_At",
                table: "ClassTeachingHistory",
                columns: new[] { "SchoolClassId", "At" });

            migrationBuilder.CreateIndex(
                name: "IX_ClassTeachingHistory_StaffMemberId",
                table: "ClassTeachingHistory",
                column: "StaffMemberId");

            migrationBuilder.CreateIndex(
                name: "IX_ClinicAccountGrants_GrantedAt",
                table: "ClinicAccountGrants",
                column: "GrantedAt");

            migrationBuilder.CreateIndex(
                name: "IX_ClinicAccountGrants_OneLive",
                table: "ClinicAccountGrants",
                columns: new[] { "AccountId", "Permission" },
                unique: true,
                filter: "[RevokedAt] IS NULL");

            migrationBuilder.CreateIndex(
                name: "IX_ClinicAdverseReactions_AdministrationId",
                table: "ClinicAdverseReactions",
                column: "AdministrationId");

            migrationBuilder.CreateIndex(
                name: "IX_ClinicAdverseReactions_FollowUpId",
                table: "ClinicAdverseReactions",
                column: "FollowUpId");

            migrationBuilder.CreateIndex(
                name: "IX_ClinicAdverseReactions_OrderId",
                table: "ClinicAdverseReactions",
                column: "OrderId");

            migrationBuilder.CreateIndex(
                name: "IX_ClinicAdverseReactions_RecordKey",
                table: "ClinicAdverseReactions",
                column: "RecordKey",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_ClinicAdverseReactions_StudentId_ObservedAt",
                table: "ClinicAdverseReactions",
                columns: new[] { "StudentId", "ObservedAt" });

            migrationBuilder.CreateIndex(
                name: "IX_ClinicAdverseReactions_VisitId",
                table: "ClinicAdverseReactions",
                column: "VisitId");

            migrationBuilder.CreateIndex(
                name: "IX_ClinicAttachments_FileId",
                table: "ClinicAttachments",
                column: "FileId",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_ClinicAttachments_InjuryReportId",
                table: "ClinicAttachments",
                column: "InjuryReportId");

            migrationBuilder.CreateIndex(
                name: "IX_ClinicAttachments_RecordKey",
                table: "ClinicAttachments",
                column: "RecordKey",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_ClinicAttachments_RetainUntil",
                table: "ClinicAttachments",
                column: "RetainUntil");

            migrationBuilder.CreateIndex(
                name: "IX_ClinicAttachments_StudentId",
                table: "ClinicAttachments",
                column: "StudentId");

            migrationBuilder.CreateIndex(
                name: "IX_ClinicAttachments_VisitId_CapturedAt",
                table: "ClinicAttachments",
                columns: new[] { "VisitId", "CapturedAt" });

            migrationBuilder.CreateIndex(
                name: "IX_ClinicBeds_LiveLabel",
                table: "ClinicBeds",
                column: "Label",
                unique: true,
                filter: "[ArchivedAt] IS NULL");

            migrationBuilder.CreateIndex(
                name: "IX_ClinicDutyShifts_Date_StaffProfileId",
                table: "ClinicDutyShifts",
                columns: new[] { "Date", "StaffProfileId" });

            migrationBuilder.CreateIndex(
                name: "IX_ClinicDutyShifts_OneOpenCheckIn",
                table: "ClinicDutyShifts",
                column: "StaffProfileId",
                unique: true,
                filter: "[CheckedInAt] IS NOT NULL AND [CheckedOutAt] IS NULL");

            migrationBuilder.CreateIndex(
                name: "IX_ClinicDutyShifts_OneReplacement",
                table: "ClinicDutyShifts",
                column: "ReplacesShiftId",
                unique: true,
                filter: "[ReplacesShiftId] IS NOT NULL AND [Status] <> 3");

            migrationBuilder.CreateIndex(
                name: "IX_ClinicEmergencyActions_RecordKey",
                table: "ClinicEmergencyActions",
                column: "RecordKey",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_ClinicEmergencyActions_StudentId",
                table: "ClinicEmergencyActions",
                column: "StudentId");

            migrationBuilder.CreateIndex(
                name: "IX_ClinicEmergencyActions_VisitId_At",
                table: "ClinicEmergencyActions",
                columns: new[] { "VisitId", "At" });

            migrationBuilder.CreateIndex(
                name: "IX_ClinicFacilities_LiveName",
                table: "ClinicFacilities",
                column: "Name",
                unique: true,
                filter: "[ArchivedAt] IS NULL");

            migrationBuilder.CreateIndex(
                name: "IX_ClinicFiles_ApplicationId",
                table: "ClinicFiles",
                column: "ApplicationId");

            migrationBuilder.CreateIndex(
                name: "IX_ClinicFiles_DocumentTypeId",
                table: "ClinicFiles",
                column: "DocumentTypeId");

            migrationBuilder.CreateIndex(
                name: "IX_ClinicFiles_OwnerType_OwnerId",
                table: "ClinicFiles",
                columns: new[] { "OwnerType", "OwnerId" });

            migrationBuilder.CreateIndex(
                name: "IX_ClinicFiles_StoredName",
                table: "ClinicFiles",
                column: "StoredName",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_ClinicFiles_StudentDocumentId",
                table: "ClinicFiles",
                column: "StudentDocumentId",
                unique: true,
                filter: "[StudentDocumentId] IS NOT NULL");

            migrationBuilder.CreateIndex(
                name: "IX_ClinicFiles_StudentId",
                table: "ClinicFiles",
                column: "StudentId");

            migrationBuilder.CreateIndex(
                name: "IX_ClinicFollowUps_RecordKey",
                table: "ClinicFollowUps",
                column: "RecordKey",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_ClinicFollowUps_Status_DueOn",
                table: "ClinicFollowUps",
                columns: new[] { "Status", "DueOn" });

            migrationBuilder.CreateIndex(
                name: "IX_ClinicFollowUps_StudentId_DueOn",
                table: "ClinicFollowUps",
                columns: new[] { "StudentId", "DueOn" });

            migrationBuilder.CreateIndex(
                name: "IX_ClinicFollowUps_VisitId",
                table: "ClinicFollowUps",
                column: "VisitId");

            migrationBuilder.CreateIndex(
                name: "IX_ClinicGuardianCollections_GuardianId",
                table: "ClinicGuardianCollections",
                column: "GuardianId");

            migrationBuilder.CreateIndex(
                name: "IX_ClinicGuardianCollections_StudentId",
                table: "ClinicGuardianCollections",
                column: "StudentId");

            migrationBuilder.CreateIndex(
                name: "IX_ClinicGuardianCollections_VisitId",
                table: "ClinicGuardianCollections",
                column: "VisitId",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_ClinicHospitalReferrals_OneLivePerVisit",
                table: "ClinicHospitalReferrals",
                column: "VisitId",
                unique: true,
                filter: "[Status] <> 3");

            migrationBuilder.CreateIndex(
                name: "IX_ClinicHospitalReferrals_RecordKey",
                table: "ClinicHospitalReferrals",
                column: "RecordKey",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_ClinicHospitalReferrals_ReferredAt",
                table: "ClinicHospitalReferrals",
                column: "ReferredAt");

            migrationBuilder.CreateIndex(
                name: "IX_ClinicHospitalReferrals_StudentId",
                table: "ClinicHospitalReferrals",
                column: "StudentId");

            migrationBuilder.CreateIndex(
                name: "IX_ClinicMedicationOrders_AuthorizationId",
                table: "ClinicMedicationOrders",
                column: "AuthorizationId");

            migrationBuilder.CreateIndex(
                name: "IX_ClinicMedicationOrders_MedicineId",
                table: "ClinicMedicationOrders",
                column: "MedicineId");

            migrationBuilder.CreateIndex(
                name: "IX_ClinicMedicationOrders_PrescriptionFileId",
                table: "ClinicMedicationOrders",
                column: "PrescriptionFileId");

            migrationBuilder.CreateIndex(
                name: "IX_ClinicMedicationOrders_RecordKey",
                table: "ClinicMedicationOrders",
                column: "RecordKey",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_ClinicMedicationOrders_StandingOrderId",
                table: "ClinicMedicationOrders",
                column: "StandingOrderId");

            migrationBuilder.CreateIndex(
                name: "IX_ClinicMedicationOrders_StudentId_OrderedAt",
                table: "ClinicMedicationOrders",
                columns: new[] { "StudentId", "OrderedAt" });

            migrationBuilder.CreateIndex(
                name: "IX_ClinicMedicationOrders_VisitId_Status",
                table: "ClinicMedicationOrders",
                columns: new[] { "VisitId", "Status" });

            migrationBuilder.CreateIndex(
                name: "IX_ClinicMedicineInteractions_IngredientA_IngredientB",
                table: "ClinicMedicineInteractions",
                columns: new[] { "IngredientA", "IngredientB" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_ClinicMedicines_ActiveIngredient",
                table: "ClinicMedicines",
                column: "ActiveIngredient");

            migrationBuilder.CreateIndex(
                name: "IX_ClinicMedicines_Product",
                table: "ClinicMedicines",
                columns: new[] { "Name", "Strength", "Form" },
                unique: true,
                filter: "[Strength] IS NOT NULL");

            migrationBuilder.CreateIndex(
                name: "IX_ClinicNotificationTemplates_Event_Language",
                table: "ClinicNotificationTemplates",
                columns: new[] { "Event", "Language" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_ClinicObservationReadings_RecordKey",
                table: "ClinicObservationReadings",
                column: "RecordKey",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_ClinicObservationReadings_SessionId_At",
                table: "ClinicObservationReadings",
                columns: new[] { "SessionId", "At" });

            migrationBuilder.CreateIndex(
                name: "IX_ClinicObservationReadings_VisitId",
                table: "ClinicObservationReadings",
                column: "VisitId");

            migrationBuilder.CreateIndex(
                name: "IX_ClinicObservationReadings_VitalSignId",
                table: "ClinicObservationReadings",
                column: "VitalSignId");

            migrationBuilder.CreateIndex(
                name: "IX_ClinicObservationSessions_OneOpenPerBed",
                table: "ClinicObservationSessions",
                column: "BedId",
                unique: true,
                filter: "[EndedAt] IS NULL");

            migrationBuilder.CreateIndex(
                name: "IX_ClinicObservationSessions_OneOpenPerVisit",
                table: "ClinicObservationSessions",
                column: "VisitId",
                unique: true,
                filter: "[EndedAt] IS NULL");

            migrationBuilder.CreateIndex(
                name: "IX_ClinicObservationSessions_RecordKey",
                table: "ClinicObservationSessions",
                column: "RecordKey",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_ClinicObservationSessions_StartedAt",
                table: "ClinicObservationSessions",
                column: "StartedAt");

            migrationBuilder.CreateIndex(
                name: "IX_ClinicObservationSessions_StudentId",
                table: "ClinicObservationSessions",
                column: "StudentId");

            migrationBuilder.CreateIndex(
                name: "IX_ClinicStaffProfiles_StaffMemberId",
                table: "ClinicStaffProfiles",
                column: "StaffMemberId",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_ClinicStockBatches_MedicineId_BatchNumber",
                table: "ClinicStockBatches",
                columns: new[] { "MedicineId", "BatchNumber" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_ClinicStockBatches_MedicineId_ExpiresOn",
                table: "ClinicStockBatches",
                columns: new[] { "MedicineId", "ExpiresOn" });

            migrationBuilder.CreateIndex(
                name: "IX_ClinicStockTransactions_BatchId_At",
                table: "ClinicStockTransactions",
                columns: new[] { "BatchId", "At" });

            migrationBuilder.CreateIndex(
                name: "IX_ClinicStockTransactions_MedicineId_At",
                table: "ClinicStockTransactions",
                columns: new[] { "MedicineId", "At" });

            migrationBuilder.CreateIndex(
                name: "IX_ClinicStockTransactions_OneIssuePerDose",
                table: "ClinicStockTransactions",
                column: "AdministrationId",
                unique: true,
                filter: "[AdministrationId] IS NOT NULL AND [Kind] = 2");

            migrationBuilder.CreateIndex(
                name: "IX_ClinicStockTransactions_ReversesId",
                table: "ClinicStockTransactions",
                column: "ReversesId",
                unique: true,
                filter: "[ReversesId] IS NOT NULL");

            migrationBuilder.CreateIndex(
                name: "IX_ClinicVisitEvents_At",
                table: "ClinicVisitEvents",
                column: "At");

            migrationBuilder.CreateIndex(
                name: "IX_ClinicVisitEvents_RecordKey",
                table: "ClinicVisitEvents",
                column: "RecordKey",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_ClinicVisitEvents_VisitId_At",
                table: "ClinicVisitEvents",
                columns: new[] { "VisitId", "At" });

            migrationBuilder.CreateIndex(
                name: "IX_ClinicVisits_ArrivedAt",
                table: "ClinicVisits",
                column: "ArrivedAt");

            migrationBuilder.CreateIndex(
                name: "IX_ClinicVisits_ContactedGuardianId",
                table: "ClinicVisits",
                column: "ContactedGuardianId");

            migrationBuilder.CreateIndex(
                name: "IX_ClinicVisits_DismissalRequestId",
                table: "ClinicVisits",
                column: "DismissalRequestId",
                unique: true,
                filter: "[DismissalRequestId] IS NOT NULL");

            migrationBuilder.CreateIndex(
                name: "IX_ClinicVisits_FloorLessonExitId",
                table: "ClinicVisits",
                column: "FloorLessonExitId");

            migrationBuilder.CreateIndex(
                name: "IX_ClinicVisits_Number",
                table: "ClinicVisits",
                column: "Number",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_ClinicVisits_OneOpenPerStudent",
                table: "ClinicVisits",
                column: "StudentId",
                unique: true,
                filter: "[Status] IN (1, 2, 3, 4)");

            migrationBuilder.CreateIndex(
                name: "IX_ClinicVisits_Open",
                table: "ClinicVisits",
                column: "Status",
                filter: "[Status] IN (1, 2, 3, 4)");

            migrationBuilder.CreateIndex(
                name: "IX_ClinicVisits_Queue",
                table: "ClinicVisits",
                columns: new[] { "Stage", "Urgency" },
                filter: "[Status] IN (1, 2, 3, 4)");

            migrationBuilder.CreateIndex(
                name: "IX_ClinicVisits_RecordKey",
                table: "ClinicVisits",
                column: "RecordKey",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_ClinicVisits_ReturnClassId",
                table: "ClinicVisits",
                column: "ReturnClassId");

            migrationBuilder.CreateIndex(
                name: "IX_ClinicVisits_SchoolClassId",
                table: "ClinicVisits",
                column: "SchoolClassId");

            migrationBuilder.CreateIndex(
                name: "IX_ClinicVisits_StudentId_ArrivedAt",
                table: "ClinicVisits",
                columns: new[] { "StudentId", "ArrivedAt" });

            migrationBuilder.CreateIndex(
                name: "IX_ClinicVisits_StudentMovementId",
                table: "ClinicVisits",
                column: "StudentMovementId",
                unique: true,
                filter: "[StudentMovementId] IS NOT NULL");

            migrationBuilder.CreateIndex(
                name: "IX_ClinicVisitStepLogs_At",
                table: "ClinicVisitStepLogs",
                column: "At");

            migrationBuilder.CreateIndex(
                name: "IX_ClinicVisitStepLogs_StudentId",
                table: "ClinicVisitStepLogs",
                column: "StudentId");

            migrationBuilder.CreateIndex(
                name: "IX_ClinicVisitStepLogs_VisitId_At",
                table: "ClinicVisitStepLogs",
                columns: new[] { "VisitId", "At" });

            migrationBuilder.CreateIndex(
                name: "IX_ClinicVitalSigns_VisitId_RecordedAt",
                table: "ClinicVitalSigns",
                columns: new[] { "VisitId", "RecordedAt" });

            migrationBuilder.CreateIndex(
                name: "IX_ConsultationRevisions_ConsultationId_Revision",
                table: "ConsultationRevisions",
                columns: new[] { "ConsultationId", "Revision" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_ConsultationRevisions_RecordKey",
                table: "ConsultationRevisions",
                column: "RecordKey",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_CredentialExports_Status_CreatedAt",
                table: "CredentialExports",
                columns: new[] { "Status", "CreatedAt" });

            migrationBuilder.CreateIndex(
                name: "IX_DepartmentHeadAssignments_DepartmentId_AssignedAt",
                table: "DepartmentHeadAssignments",
                columns: new[] { "DepartmentId", "AssignedAt" });

            migrationBuilder.CreateIndex(
                name: "UX_DepartmentHead_CurrentPerDepartment",
                table: "DepartmentHeadAssignments",
                column: "DepartmentId",
                unique: true,
                filter: "[IsCurrent] = 1");

            migrationBuilder.CreateIndex(
                name: "UX_DepartmentHead_CurrentPerTeacher",
                table: "DepartmentHeadAssignments",
                column: "TeacherId",
                unique: true,
                filter: "[IsCurrent] = 1");

            migrationBuilder.CreateIndex(
                name: "IX_Departments_NormalizedName",
                table: "Departments",
                column: "NormalizedName",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_DepartmentSubcategories_ParentId",
                table: "DepartmentSubcategories",
                column: "ParentId");

            migrationBuilder.CreateIndex(
                name: "UX_DepartmentSubcategories_Name",
                table: "DepartmentSubcategories",
                columns: new[] { "DepartmentId", "ParentId", "NormalizedName" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_DismissalRequests_Date_Status",
                table: "DismissalRequests",
                columns: new[] { "Date", "Status" });

            migrationBuilder.CreateIndex(
                name: "IX_DismissalRequests_Number",
                table: "DismissalRequests",
                column: "Number",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_DismissalRequests_PickupGuardianId",
                table: "DismissalRequests",
                column: "PickupGuardianId");

            migrationBuilder.CreateIndex(
                name: "IX_DismissalRequests_RequestedByGuardianId",
                table: "DismissalRequests",
                column: "RequestedByGuardianId");

            migrationBuilder.CreateIndex(
                name: "IX_DismissalRequests_SchoolClassId",
                table: "DismissalRequests",
                column: "SchoolClassId");

            migrationBuilder.CreateIndex(
                name: "IX_DismissalRequests_StudentId_Date",
                table: "DismissalRequests",
                columns: new[] { "StudentId", "Date" });

            migrationBuilder.CreateIndex(
                name: "IX_DoctorConsultations_RecordKey",
                table: "DoctorConsultations",
                column: "RecordKey",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_DoctorConsultations_StudentId_StartedAt",
                table: "DoctorConsultations",
                columns: new[] { "StudentId", "StartedAt" });

            migrationBuilder.CreateIndex(
                name: "IX_DoctorConsultations_VisitId",
                table: "DoctorConsultations",
                column: "VisitId",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_DutyAssignmentClasses_SchoolClassId",
                table: "DutyAssignmentClasses",
                column: "SchoolClassId");

            migrationBuilder.CreateIndex(
                name: "IX_DutyAssignments_BackupStaffId",
                table: "DutyAssignments",
                column: "BackupStaffId");

            migrationBuilder.CreateIndex(
                name: "IX_DutyAssignments_DutyDate_Component",
                table: "DutyAssignments",
                columns: new[] { "DutyDate", "Component" });

            migrationBuilder.CreateIndex(
                name: "IX_DutyAssignments_DutyDate_Status",
                table: "DutyAssignments",
                columns: new[] { "DutyDate", "Status" });

            migrationBuilder.CreateIndex(
                name: "IX_DutyAssignments_DutyType",
                table: "DutyAssignments",
                column: "DutyType");

            migrationBuilder.CreateIndex(
                name: "IX_DutyAssignments_PrimaryStaffId",
                table: "DutyAssignments",
                column: "PrimaryStaffId");

            migrationBuilder.CreateIndex(
                name: "IX_DutyAudits_DutyAssignmentId_ChangedAt",
                table: "DutyAudits",
                columns: new[] { "DutyAssignmentId", "ChangedAt" });

            migrationBuilder.CreateIndex(
                name: "IX_DutyAudits_DutyDate",
                table: "DutyAudits",
                column: "DutyDate");

            migrationBuilder.CreateIndex(
                name: "IX_DutyBackupResponses_DutyAssignmentId_RecordedAt",
                table: "DutyBackupResponses",
                columns: new[] { "DutyAssignmentId", "RecordedAt" });

            migrationBuilder.CreateIndex(
                name: "IX_DutyBackupResponses_StaffMemberId",
                table: "DutyBackupResponses",
                column: "StaffMemberId");

            migrationBuilder.CreateIndex(
                name: "IX_DutyCoverageReports_DutyAssignmentId",
                table: "DutyCoverageReports",
                column: "DutyAssignmentId");

            migrationBuilder.CreateIndex(
                name: "IX_DutyCoverageReports_DutyDate_Component",
                table: "DutyCoverageReports",
                columns: new[] { "DutyDate", "Component" });

            migrationBuilder.CreateIndex(
                name: "IX_DutyCoverageReports_SupersedesId",
                table: "DutyCoverageReports",
                column: "SupersedesId");

            migrationBuilder.CreateIndex(
                name: "IX_DutyMainDuties_Name",
                table: "DutyMainDuties",
                column: "Name",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_DutyMainDuties_Slug",
                table: "DutyMainDuties",
                column: "Slug",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_DutyMainSchedules_DutyType_EffectiveFrom",
                table: "DutyMainSchedules",
                columns: new[] { "DutyType", "EffectiveFrom" });

            migrationBuilder.CreateIndex(
                name: "IX_DutySections_Slug",
                table: "DutySections",
                column: "Slug",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_DutySectionSchedules_DepartmentId",
                table: "DutySectionSchedules",
                column: "DepartmentId");

            migrationBuilder.CreateIndex(
                name: "IX_DutySectionSchedules_DutySectionId_EffectiveFrom",
                table: "DutySectionSchedules",
                columns: new[] { "DutySectionId", "EffectiveFrom" });

            migrationBuilder.CreateIndex(
                name: "IX_DutyStaffAssignments_StaffMemberId_AssignedAt",
                table: "DutyStaffAssignments",
                columns: new[] { "StaffMemberId", "AssignedAt" });

            migrationBuilder.CreateIndex(
                name: "UX_DutyStaff_CurrentRole",
                table: "DutyStaffAssignments",
                columns: new[] { "DutyAssignmentId", "Role" },
                unique: true,
                filter: "[IsCurrent] = 1");

            migrationBuilder.CreateIndex(
                name: "IX_EnrollmentRegister_AcademicYearId",
                table: "EnrollmentRegister",
                column: "AcademicYearId");

            migrationBuilder.CreateIndex(
                name: "IX_EnrollmentRegister_RegisterNumber",
                table: "EnrollmentRegister",
                column: "RegisterNumber",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_EnrollmentRegister_StudentId",
                table: "EnrollmentRegister",
                column: "StudentId",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_EnrollmentRegister_WithdrawalId",
                table: "EnrollmentRegister",
                column: "WithdrawalId");

            migrationBuilder.CreateIndex(
                name: "IX_FloorAreaInspections_AcademicYearId",
                table: "FloorAreaInspections",
                column: "AcademicYearId");

            migrationBuilder.CreateIndex(
                name: "IX_FloorAreaInspections_Date_TimeSlotId_Round",
                table: "FloorAreaInspections",
                columns: new[] { "Date", "TimeSlotId", "Round" });

            migrationBuilder.CreateIndex(
                name: "IX_FloorAreaInspections_FloorAreaId_Date_TimeSlotId_Round",
                table: "FloorAreaInspections",
                columns: new[] { "FloorAreaId", "Date", "TimeSlotId", "Round" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_FloorAreaInspections_FloorId_Date",
                table: "FloorAreaInspections",
                columns: new[] { "FloorId", "Date" });

            migrationBuilder.CreateIndex(
                name: "IX_FloorAreaInspections_InspectorStaffId",
                table: "FloorAreaInspections",
                column: "InspectorStaffId");

            migrationBuilder.CreateIndex(
                name: "IX_FloorAreaInspections_TimeSlotId",
                table: "FloorAreaInspections",
                column: "TimeSlotId");

            migrationBuilder.CreateIndex(
                name: "IX_FloorAreas_FloorId_NormalizedName",
                table: "FloorAreas",
                columns: new[] { "FloorId", "NormalizedName" },
                unique: true,
                filter: "[NormalizedName] IS NOT NULL");

            migrationBuilder.CreateIndex(
                name: "IX_FloorAreas_SchoolClassId",
                table: "FloorAreas",
                column: "SchoolClassId",
                unique: true,
                filter: "[SchoolClassId] IS NOT NULL");

            migrationBuilder.CreateIndex(
                name: "IX_FloorAuditAccess_FloorId",
                table: "FloorAuditAccess",
                column: "FloorId");

            migrationBuilder.CreateIndex(
                name: "IX_FloorAuditAccess_StaffMemberId_EndedAt",
                table: "FloorAuditAccess",
                columns: new[] { "StaffMemberId", "EndedAt" });

            migrationBuilder.CreateIndex(
                name: "IX_FloorAuditItems_NormalizedName",
                table: "FloorAuditItems",
                column: "NormalizedName",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_FloorAuditLog_At",
                table: "FloorAuditLog",
                column: "At");

            migrationBuilder.CreateIndex(
                name: "IX_FloorAuditLog_Entity_EntityId",
                table: "FloorAuditLog",
                columns: new[] { "Entity", "EntityId" });

            migrationBuilder.CreateIndex(
                name: "IX_FloorInspectionAttachments_InspectionId",
                table: "FloorInspectionAttachments",
                column: "InspectionId");

            migrationBuilder.CreateIndex(
                name: "IX_FloorInspectionAttachments_StoredName",
                table: "FloorInspectionAttachments",
                column: "StoredName",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_FloorInspectionResponses_InspectionId_ItemId",
                table: "FloorInspectionResponses",
                columns: new[] { "InspectionId", "ItemId" },
                unique: true,
                filter: "[ItemId] IS NOT NULL");

            migrationBuilder.CreateIndex(
                name: "IX_FloorInspectionResponses_ItemId",
                table: "FloorInspectionResponses",
                column: "ItemId");

            migrationBuilder.CreateIndex(
                name: "IX_FloorLessonChanges_ByStaffId",
                table: "FloorLessonChanges",
                column: "ByStaffId");

            migrationBuilder.CreateIndex(
                name: "IX_FloorLessonChanges_CheckId",
                table: "FloorLessonChanges",
                column: "CheckId");

            migrationBuilder.CreateIndex(
                name: "IX_FloorLessonChanges_ExitId",
                table: "FloorLessonChanges",
                column: "ExitId");

            migrationBuilder.CreateIndex(
                name: "IX_FloorLessonChanges_SessionId_At",
                table: "FloorLessonChanges",
                columns: new[] { "SessionId", "At" });

            migrationBuilder.CreateIndex(
                name: "IX_FloorLessonChecks_SessionId_CheckNumber",
                table: "FloorLessonChecks",
                columns: new[] { "SessionId", "CheckNumber" },
                unique: true,
                filter: "[VoidedAt] IS NULL");

            migrationBuilder.CreateIndex(
                name: "IX_FloorLessonChecks_SubmittedByStaffId",
                table: "FloorLessonChecks",
                column: "SubmittedByStaffId");

            migrationBuilder.CreateIndex(
                name: "IX_FloorLessonChecks_UpdatedByStaffId",
                table: "FloorLessonChecks",
                column: "UpdatedByStaffId");

            migrationBuilder.CreateIndex(
                name: "IX_FloorLessonChecks_VoidedByStaffId",
                table: "FloorLessonChecks",
                column: "VoidedByStaffId");

            migrationBuilder.CreateIndex(
                name: "IX_FloorLessonExits_RecordedByStaffId",
                table: "FloorLessonExits",
                column: "RecordedByStaffId");

            migrationBuilder.CreateIndex(
                name: "IX_FloorLessonExits_SessionId_ExitTime",
                table: "FloorLessonExits",
                columns: new[] { "SessionId", "ExitTime" });

            migrationBuilder.CreateIndex(
                name: "IX_FloorLessonExits_UpdatedByStaffId",
                table: "FloorLessonExits",
                column: "UpdatedByStaffId");

            migrationBuilder.CreateIndex(
                name: "IX_FloorLessonExits_VoidedByStaffId",
                table: "FloorLessonExits",
                column: "VoidedByStaffId");

            migrationBuilder.CreateIndex(
                name: "IX_FloorLessonSessions_FloorId_Date",
                table: "FloorLessonSessions",
                columns: new[] { "FloorId", "Date" });

            migrationBuilder.CreateIndex(
                name: "IX_FloorLessonSessions_SchoolClassId_Date_PeriodNumber",
                table: "FloorLessonSessions",
                columns: new[] { "SchoolClassId", "Date", "PeriodNumber" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_FloorLessonSessions_SupervisorStaffId",
                table: "FloorLessonSessions",
                column: "SupervisorStaffId");

            migrationBuilder.CreateIndex(
                name: "IX_FloorLessonSessions_TimeSlotId",
                table: "FloorLessonSessions",
                column: "TimeSlotId");

            migrationBuilder.CreateIndex(
                name: "IX_FloorReportEvents_FloorReportId_At",
                table: "FloorReportEvents",
                columns: new[] { "FloorReportId", "At" });

            migrationBuilder.CreateIndex(
                name: "IX_FloorReports_CreatedByStaffId",
                table: "FloorReports",
                column: "CreatedByStaffId");

            migrationBuilder.CreateIndex(
                name: "IX_FloorReports_FloorId_Status",
                table: "FloorReports",
                columns: new[] { "FloorId", "Status" });

            migrationBuilder.CreateIndex(
                name: "IX_FloorReports_RecipientStaffId",
                table: "FloorReports",
                column: "RecipientStaffId");

            migrationBuilder.CreateIndex(
                name: "IX_FloorReports_RelatedStaffId",
                table: "FloorReports",
                column: "RelatedStaffId");

            migrationBuilder.CreateIndex(
                name: "IX_FloorStaffAssignments_SourceKey",
                table: "FloorStaffAssignments",
                column: "SourceKey",
                unique: true,
                filter: "[SourceKey] IS NOT NULL");

            migrationBuilder.CreateIndex(
                name: "IX_FloorStaffAssignments_StaffMemberId_IsCurrent",
                table: "FloorStaffAssignments",
                columns: new[] { "StaffMemberId", "IsCurrent" });

            migrationBuilder.CreateIndex(
                name: "UX_FloorStaff_CurrentRole",
                table: "FloorStaffAssignments",
                columns: new[] { "FloorId", "StaffMemberId", "Role" },
                unique: true,
                filter: "[IsCurrent] = 1");

            migrationBuilder.CreateIndex(
                name: "UX_FloorStaff_OneLead",
                table: "FloorStaffAssignments",
                columns: new[] { "FloorId", "Role" },
                unique: true,
                filter: "[IsCurrent] = 1 AND [Role] IN (1, 2)");

            migrationBuilder.CreateIndex(
                name: "IX_FloorStaffClasses_SchoolClassId",
                table: "FloorStaffClasses",
                column: "SchoolClassId");

            migrationBuilder.CreateIndex(
                name: "IX_FloorTicketEvents_FloorTicketId_At",
                table: "FloorTicketEvents",
                columns: new[] { "FloorTicketId", "At" });

            migrationBuilder.CreateIndex(
                name: "IX_FloorTickets_AssignedSocialWorkerId",
                table: "FloorTickets",
                column: "AssignedSocialWorkerId");

            migrationBuilder.CreateIndex(
                name: "IX_FloorTickets_CreatedByStaffId",
                table: "FloorTickets",
                column: "CreatedByStaffId");

            migrationBuilder.CreateIndex(
                name: "IX_FloorTickets_FloorId_Status",
                table: "FloorTickets",
                columns: new[] { "FloorId", "Status" });

            migrationBuilder.CreateIndex(
                name: "IX_FloorTickets_Number",
                table: "FloorTickets",
                column: "Number");

            migrationBuilder.CreateIndex(
                name: "IX_FloorTickets_SchoolClassId",
                table: "FloorTickets",
                column: "SchoolClassId");

            migrationBuilder.CreateIndex(
                name: "IX_FloorTickets_StudentId",
                table: "FloorTickets",
                column: "StudentId");

            migrationBuilder.CreateIndex(
                name: "IX_GuardianConsents_GuardianId",
                table: "GuardianConsents",
                column: "GuardianId");

            migrationBuilder.CreateIndex(
                name: "IX_GuardianConsents_OneCurrent",
                table: "GuardianConsents",
                columns: new[] { "StudentId", "Purpose" },
                unique: true,
                filter: "[SupersededAt] IS NULL");

            migrationBuilder.CreateIndex(
                name: "IX_GuardianConsents_Purpose_Status",
                table: "GuardianConsents",
                columns: new[] { "Purpose", "Status" });

            migrationBuilder.CreateIndex(
                name: "IX_GuardianDuplicateProposals_GuardianAId_GuardianBId",
                table: "GuardianDuplicateProposals",
                columns: new[] { "GuardianAId", "GuardianBId" },
                unique: true,
                filter: "[Status] = 1");

            migrationBuilder.CreateIndex(
                name: "IX_GuardianDuplicateProposals_GuardianBId",
                table: "GuardianDuplicateProposals",
                column: "GuardianBId");

            migrationBuilder.CreateIndex(
                name: "IX_GuardianDuplicateProposals_Status",
                table: "GuardianDuplicateProposals",
                column: "Status");

            migrationBuilder.CreateIndex(
                name: "IX_GuardianLegalEvidence_ExpiresOn",
                table: "GuardianLegalEvidence",
                column: "ExpiresOn");

            migrationBuilder.CreateIndex(
                name: "IX_GuardianLegalEvidence_GuardianId_Status",
                table: "GuardianLegalEvidence",
                columns: new[] { "GuardianId", "Status" });

            migrationBuilder.CreateIndex(
                name: "IX_GuardianLegalEvidenceStudents_StudentId",
                table: "GuardianLegalEvidenceStudents",
                column: "StudentId");

            migrationBuilder.CreateIndex(
                name: "IX_GuardianNotifications_CreatedAt",
                table: "GuardianNotifications",
                column: "CreatedAt");

            migrationBuilder.CreateIndex(
                name: "IX_GuardianNotifications_GuardianId",
                table: "GuardianNotifications",
                column: "GuardianId");

            migrationBuilder.CreateIndex(
                name: "IX_GuardianNotifications_RecordKey",
                table: "GuardianNotifications",
                column: "RecordKey",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_GuardianNotifications_Status_NextAttemptAt",
                table: "GuardianNotifications",
                columns: new[] { "Status", "NextAttemptAt" });

            migrationBuilder.CreateIndex(
                name: "IX_GuardianNotifications_StudentId",
                table: "GuardianNotifications",
                column: "StudentId");

            migrationBuilder.CreateIndex(
                name: "IX_GuardianNotifications_VisitId_Event",
                table: "GuardianNotifications",
                columns: new[] { "VisitId", "Event" });

            migrationBuilder.CreateIndex(
                name: "IX_Guardians_FullName",
                table: "Guardians",
                column: "FullName");

            migrationBuilder.CreateIndex(
                name: "IX_Guardians_MergedIntoGuardianId",
                table: "Guardians",
                column: "MergedIntoGuardianId");

            migrationBuilder.CreateIndex(
                name: "IX_Guardians_NormalizedPhone",
                table: "Guardians",
                column: "NormalizedPhone");

            migrationBuilder.CreateIndex(
                name: "IX_HealthBreakGlassSessions_ActorUserAccountId_StudentId_EndedAt",
                table: "HealthBreakGlassSessions",
                columns: new[] { "ActorUserAccountId", "StudentId", "EndedAt" });

            migrationBuilder.CreateIndex(
                name: "IX_HealthBreakGlassSessions_ReviewStatus_StartedAt",
                table: "HealthBreakGlassSessions",
                columns: new[] { "ReviewStatus", "StartedAt" });

            migrationBuilder.CreateIndex(
                name: "IX_HealthBreakGlassSessions_StudentId_StartedAt",
                table: "HealthBreakGlassSessions",
                columns: new[] { "StudentId", "StartedAt" });

            migrationBuilder.CreateIndex(
                name: "IX_HealthConditions_RecordKey",
                table: "HealthConditions",
                column: "RecordKey",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_HealthConditions_SharedNotices",
                table: "HealthConditions",
                columns: new[] { "StudentId", "Severity" },
                filter: "[Active] = 1 AND [ShareWithStaff] = 1 AND [ShareApprovedAt] IS NOT NULL");

            migrationBuilder.CreateIndex(
                name: "IX_HealthConditions_StudentId_Active",
                table: "HealthConditions",
                columns: new[] { "StudentId", "Active" });

            migrationBuilder.CreateIndex(
                name: "IX_HealthRecordChanges_RecordKey",
                table: "HealthRecordChanges",
                column: "RecordKey",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_HealthRecordChanges_RecordType_RecordId_ChangedAt",
                table: "HealthRecordChanges",
                columns: new[] { "RecordType", "RecordId", "ChangedAt" });

            migrationBuilder.CreateIndex(
                name: "IX_HealthRecordChanges_StudentId_ChangedAt",
                table: "HealthRecordChanges",
                columns: new[] { "StudentId", "ChangedAt" });

            migrationBuilder.CreateIndex(
                name: "IX_HrPermissionGrants_Permission_RevokedAt",
                table: "HrPermissionGrants",
                columns: new[] { "Permission", "RevokedAt" });

            migrationBuilder.CreateIndex(
                name: "IX_HrPermissionGrants_StaffMemberId",
                table: "HrPermissionGrants",
                column: "StaffMemberId");

            migrationBuilder.CreateIndex(
                name: "IX_HrPermissionGrants_StaffPositionId",
                table: "HrPermissionGrants",
                column: "StaffPositionId");

            migrationBuilder.CreateIndex(
                name: "IX_HrRequestEvents_At",
                table: "HrRequestEvents",
                column: "At");

            migrationBuilder.CreateIndex(
                name: "IX_HrRequestEvents_HrRequestId_At",
                table: "HrRequestEvents",
                columns: new[] { "HrRequestId", "At" });

            migrationBuilder.CreateIndex(
                name: "IX_HrRequests_DutyAssignmentId",
                table: "HrRequests",
                column: "DutyAssignmentId");

            migrationBuilder.CreateIndex(
                name: "IX_HrRequests_StaffDocumentTypeId",
                table: "HrRequests",
                column: "StaffDocumentTypeId");

            migrationBuilder.CreateIndex(
                name: "IX_HrRequests_StaffMemberId_Status",
                table: "HrRequests",
                columns: new[] { "StaffMemberId", "Status" });

            migrationBuilder.CreateIndex(
                name: "IX_HrRequests_Status_LastSubmittedAt",
                table: "HrRequests",
                columns: new[] { "Status", "LastSubmittedAt" });

            migrationBuilder.CreateIndex(
                name: "IX_IncidentActions_IncidentId_SortOrder",
                table: "IncidentActions",
                columns: new[] { "IncidentId", "SortOrder" });

            migrationBuilder.CreateIndex(
                name: "IX_IncidentHistory_IncidentId_At",
                table: "IncidentHistory",
                columns: new[] { "IncidentId", "At" });

            migrationBuilder.CreateIndex(
                name: "IX_Incidents_IncidentDate",
                table: "Incidents",
                column: "IncidentDate");

            migrationBuilder.CreateIndex(
                name: "IX_Incidents_PreparedByStaffId",
                table: "Incidents",
                column: "PreparedByStaffId");

            migrationBuilder.CreateIndex(
                name: "IX_Incidents_ReviewedByStaffId",
                table: "Incidents",
                column: "ReviewedByStaffId");

            migrationBuilder.CreateIndex(
                name: "IX_Incidents_Status_Severity",
                table: "Incidents",
                columns: new[] { "Status", "Severity" });

            migrationBuilder.CreateIndex(
                name: "UX_Incident_Reference",
                table: "Incidents",
                column: "ReferenceId",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_IncidentStudents_SchoolClassId",
                table: "IncidentStudents",
                column: "SchoolClassId");

            migrationBuilder.CreateIndex(
                name: "IX_IncidentStudents_StudentId",
                table: "IncidentStudents",
                column: "StudentId");

            migrationBuilder.CreateIndex(
                name: "UX_IncidentStudent_Student",
                table: "IncidentStudents",
                columns: new[] { "IncidentId", "StudentId" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_IncidentTimelineEntries_IncidentId_SortOrder",
                table: "IncidentTimelineEntries",
                columns: new[] { "IncidentId", "SortOrder" });

            migrationBuilder.CreateIndex(
                name: "IX_IncidentTimelineStudents_IncidentStudentId",
                table: "IncidentTimelineStudents",
                column: "IncidentStudentId");

            migrationBuilder.CreateIndex(
                name: "IX_InjuryReports_ClinicVisitId",
                table: "InjuryReports",
                column: "ClinicVisitId",
                unique: true,
                filter: "[ClinicVisitId] IS NOT NULL");

            migrationBuilder.CreateIndex(
                name: "IX_InjuryReports_FloorAreaId",
                table: "InjuryReports",
                column: "FloorAreaId");

            migrationBuilder.CreateIndex(
                name: "IX_InjuryReports_IncidentId",
                table: "InjuryReports",
                column: "IncidentId");

            migrationBuilder.CreateIndex(
                name: "IX_InjuryReports_Number",
                table: "InjuryReports",
                column: "Number",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_InjuryReports_OccurredAt",
                table: "InjuryReports",
                column: "OccurredAt");

            migrationBuilder.CreateIndex(
                name: "IX_InjuryReports_RecordKey",
                table: "InjuryReports",
                column: "RecordKey",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_InjuryReports_StudentId",
                table: "InjuryReports",
                column: "StudentId");

            migrationBuilder.CreateIndex(
                name: "IX_InjuryReports_SupervisingStaffId",
                table: "InjuryReports",
                column: "SupervisingStaffId");

            migrationBuilder.CreateIndex(
                name: "IX_InjuryWitnesses_InjuryReportId",
                table: "InjuryWitnesses",
                column: "InjuryReportId");

            migrationBuilder.CreateIndex(
                name: "IX_InjuryWitnesses_StaffMemberId",
                table: "InjuryWitnesses",
                column: "StaffMemberId");

            migrationBuilder.CreateIndex(
                name: "IX_IssuedCertificates_SerialNumber",
                table: "IssuedCertificates",
                column: "SerialNumber",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_IssuedCertificates_StudentId",
                table: "IssuedCertificates",
                column: "StudentId");

            migrationBuilder.CreateIndex(
                name: "UX_ManagementCustomPositions_Title",
                table: "ManagementCustomPositions",
                column: "NormalizedTitle",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_ManagementPositionAssignments_Position_AssignedAt",
                table: "ManagementPositionAssignments",
                columns: new[] { "Position", "AssignedAt" });

            migrationBuilder.CreateIndex(
                name: "UX_PositionAssignments_CurrentPerMember",
                table: "ManagementPositionAssignments",
                column: "ManagementMemberId",
                unique: true,
                filter: "[IsCurrent] = 1");

            migrationBuilder.CreateIndex(
                name: "UX_PositionAssignments_CurrentPerPosition",
                table: "ManagementPositionAssignments",
                column: "Position",
                unique: true,
                filter: "[IsCurrent] = 1");

            migrationBuilder.CreateIndex(
                name: "IX_ManagementTaskHistory_StaffMemberId_ChangedAt",
                table: "ManagementTaskHistory",
                columns: new[] { "StaffMemberId", "ChangedAt" });

            migrationBuilder.CreateIndex(
                name: "IX_ManagementTaskHistory_TaskId",
                table: "ManagementTaskHistory",
                column: "TaskId");

            migrationBuilder.CreateIndex(
                name: "IX_ManagementTasks_AssignedToId_Status",
                table: "ManagementTasks",
                columns: new[] { "AssignedToId", "Status" });

            migrationBuilder.CreateIndex(
                name: "IX_ManagementTasks_CreatedById",
                table: "ManagementTasks",
                column: "CreatedById");

            migrationBuilder.CreateIndex(
                name: "IX_ManagementTasks_ReviewerId",
                table: "ManagementTasks",
                column: "ReviewerId");

            migrationBuilder.CreateIndex(
                name: "IX_ManagementTasks_Status_DueDate",
                table: "ManagementTasks",
                columns: new[] { "Status", "DueDate" });

            migrationBuilder.CreateIndex(
                name: "IX_MedicationAdministrations_ClinicOrderId_GivenAt",
                table: "MedicationAdministrations",
                columns: new[] { "ClinicOrderId", "GivenAt" },
                filter: "[ClinicOrderId] IS NOT NULL");

            migrationBuilder.CreateIndex(
                name: "IX_MedicationAdministrations_ClinicVisitId",
                table: "MedicationAdministrations",
                column: "ClinicVisitId");

            migrationBuilder.CreateIndex(
                name: "IX_MedicationAdministrations_CorrectsId",
                table: "MedicationAdministrations",
                column: "CorrectsId",
                unique: true,
                filter: "[CorrectsId] IS NOT NULL");

            migrationBuilder.CreateIndex(
                name: "IX_MedicationAdministrations_GivenAt",
                table: "MedicationAdministrations",
                column: "GivenAt");

            migrationBuilder.CreateIndex(
                name: "IX_MedicationAdministrations_OnePerScheduledDose",
                table: "MedicationAdministrations",
                columns: new[] { "AuthorizationId", "ScheduledFor" },
                unique: true,
                filter: "[AuthorizationId] IS NOT NULL AND [ScheduledFor] IS NOT NULL AND [CorrectsId] IS NULL");

            migrationBuilder.CreateIndex(
                name: "IX_MedicationAdministrations_RecordKey",
                table: "MedicationAdministrations",
                column: "RecordKey",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_MedicationAdministrations_StandingOrderId",
                table: "MedicationAdministrations",
                column: "StandingOrderId");

            migrationBuilder.CreateIndex(
                name: "IX_MedicationAdministrations_StudentId_GivenAt",
                table: "MedicationAdministrations",
                columns: new[] { "StudentId", "GivenAt" });

            migrationBuilder.CreateIndex(
                name: "IX_MedicationAdministrations_SubmissionKey",
                table: "MedicationAdministrations",
                column: "SubmissionKey",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_MedicationAdministrations_WitnessStaffId",
                table: "MedicationAdministrations",
                column: "WitnessStaffId");

            migrationBuilder.CreateIndex(
                name: "IX_MedicationAuthorizations_ConsentFileId",
                table: "MedicationAuthorizations",
                column: "ConsentFileId");

            migrationBuilder.CreateIndex(
                name: "IX_MedicationAuthorizations_ConsentGuardianId",
                table: "MedicationAuthorizations",
                column: "ConsentGuardianId");

            migrationBuilder.CreateIndex(
                name: "IX_MedicationAuthorizations_MedicineId",
                table: "MedicationAuthorizations",
                column: "MedicineId");

            migrationBuilder.CreateIndex(
                name: "IX_MedicationAuthorizations_PrescriptionFileId",
                table: "MedicationAuthorizations",
                column: "PrescriptionFileId");

            migrationBuilder.CreateIndex(
                name: "IX_MedicationAuthorizations_RecordKey",
                table: "MedicationAuthorizations",
                column: "RecordKey",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_MedicationAuthorizations_StudentId_Status",
                table: "MedicationAuthorizations",
                columns: new[] { "StudentId", "Status" });

            migrationBuilder.CreateIndex(
                name: "IX_MedicationErrorReports_AdministrationId",
                table: "MedicationErrorReports",
                column: "AdministrationId",
                unique: true,
                filter: "[AdministrationId] IS NOT NULL");

            migrationBuilder.CreateIndex(
                name: "IX_MedicationErrorReports_AuthorizationId",
                table: "MedicationErrorReports",
                column: "AuthorizationId");

            migrationBuilder.CreateIndex(
                name: "IX_MedicationErrorReports_ClinicVisitId",
                table: "MedicationErrorReports",
                column: "ClinicVisitId");

            migrationBuilder.CreateIndex(
                name: "IX_MedicationErrorReports_Number",
                table: "MedicationErrorReports",
                column: "Number",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_MedicationErrorReports_OccurredAt",
                table: "MedicationErrorReports",
                column: "OccurredAt");

            migrationBuilder.CreateIndex(
                name: "IX_MedicationErrorReports_RecordKey",
                table: "MedicationErrorReports",
                column: "RecordKey",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_MedicationErrorReports_StandingOrderId",
                table: "MedicationErrorReports",
                column: "StandingOrderId");

            migrationBuilder.CreateIndex(
                name: "IX_MedicationErrorReports_StudentId",
                table: "MedicationErrorReports",
                column: "StudentId");

            migrationBuilder.CreateIndex(
                name: "IX_ModuleAccessGrants_Module_RevokedAt",
                table: "ModuleAccessGrants",
                columns: new[] { "Module", "RevokedAt" });

            migrationBuilder.CreateIndex(
                name: "IX_ModuleAccessGrants_StaffMemberId",
                table: "ModuleAccessGrants",
                column: "StaffMemberId");

            migrationBuilder.CreateIndex(
                name: "IX_ModuleAccessGrants_StaffPositionId",
                table: "ModuleAccessGrants",
                column: "StaffPositionId");

            migrationBuilder.CreateIndex(
                name: "IX_ModuleActivities_Module_At",
                table: "ModuleActivities",
                columns: new[] { "Module", "At" });

            migrationBuilder.CreateIndex(
                name: "IX_ModuleActivities_Module_RecordType_RecordId_At",
                table: "ModuleActivities",
                columns: new[] { "Module", "RecordType", "RecordId", "At" });

            migrationBuilder.CreateIndex(
                name: "IX_MorningRevisionRecords_DutyAssignmentId",
                table: "MorningRevisionRecords",
                column: "DutyAssignmentId");

            migrationBuilder.CreateIndex(
                name: "IX_MorningRevisionRecords_SchoolClassId",
                table: "MorningRevisionRecords",
                column: "SchoolClassId");

            migrationBuilder.CreateIndex(
                name: "IX_MorningRevisionRecords_TeacherId_DutyAssignmentId",
                table: "MorningRevisionRecords",
                columns: new[] { "TeacherId", "DutyAssignmentId" });

            migrationBuilder.CreateIndex(
                name: "IX_NotificationDeliveryAttempts_NotificationId_At",
                table: "NotificationDeliveryAttempts",
                columns: new[] { "NotificationId", "At" });

            migrationBuilder.CreateIndex(
                name: "IX_NurseAssessments_RecordKey",
                table: "NurseAssessments",
                column: "RecordKey",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_NurseAssessments_StudentId_AssessedAt",
                table: "NurseAssessments",
                columns: new[] { "StudentId", "AssessedAt" });

            migrationBuilder.CreateIndex(
                name: "IX_NurseAssessments_VisitId_AssessedAt",
                table: "NurseAssessments",
                columns: new[] { "VisitId", "AssessedAt" });

            migrationBuilder.CreateIndex(
                name: "IX_NurseAssessments_VitalSignId",
                table: "NurseAssessments",
                column: "VitalSignId");

            migrationBuilder.CreateIndex(
                name: "IX_OrgTiers_NormalizedName",
                table: "OrgTiers",
                column: "NormalizedName",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_OrgTiers_SortOrder",
                table: "OrgTiers",
                column: "SortOrder");

            migrationBuilder.CreateIndex(
                name: "IX_OrgTiers_SourceKey",
                table: "OrgTiers",
                column: "SourceKey",
                unique: true,
                filter: "[SourceKey] IS NOT NULL");

            migrationBuilder.CreateIndex(
                name: "IX_OrgUnitDepartments_DepartmentId",
                table: "OrgUnitDepartments",
                column: "DepartmentId");

            migrationBuilder.CreateIndex(
                name: "IX_OrgUnitDepartments_DepartmentSubcategoryId",
                table: "OrgUnitDepartments",
                column: "DepartmentSubcategoryId");

            migrationBuilder.CreateIndex(
                name: "IX_OrgUnits_OrgTierId_NormalizedName",
                table: "OrgUnits",
                columns: new[] { "OrgTierId", "NormalizedName" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_OrgUnits_ParentUnitId",
                table: "OrgUnits",
                column: "ParentUnitId");

            migrationBuilder.CreateIndex(
                name: "IX_OrgUnits_SourceKey",
                table: "OrgUnits",
                column: "SourceKey",
                unique: true,
                filter: "[SourceKey] IS NOT NULL");

            migrationBuilder.CreateIndex(
                name: "IX_PeEquipmentItems_TimetableAssignmentId_SortOrder",
                table: "PeEquipmentItems",
                columns: new[] { "TimetableAssignmentId", "SortOrder" });

            migrationBuilder.CreateIndex(
                name: "IX_PeSessionDetails_CoTeacherId",
                table: "PeSessionDetails",
                column: "CoTeacherId");

            migrationBuilder.CreateIndex(
                name: "IX_PtcBookingSubjects_AssignedTeacherStaffMemberId",
                table: "PtcBookingSubjects",
                column: "AssignedTeacherStaffMemberId");

            migrationBuilder.CreateIndex(
                name: "IX_PtcBookingSubjects_DepartmentId",
                table: "PtcBookingSubjects",
                column: "DepartmentId");

            migrationBuilder.CreateIndex(
                name: "IX_PtcBookingSubjects_SourcePtcClassTeacherId",
                table: "PtcBookingSubjects",
                column: "SourcePtcClassTeacherId");

            migrationBuilder.CreateIndex(
                name: "IX_PtcBookingSubjects_SourceTimetableAssignmentId",
                table: "PtcBookingSubjects",
                column: "SourceTimetableAssignmentId");

            migrationBuilder.CreateIndex(
                name: "UX_PtcBookingSubjects_BookingSubject",
                table: "PtcBookingSubjects",
                columns: new[] { "PtcParentBookingId", "DepartmentId", "SubjectName" },
                unique: true,
                filter: "[Status] = 1");

            migrationBuilder.CreateIndex(
                name: "IX_PtcClassSchedules_EventDate",
                table: "PtcClassSchedules",
                column: "EventDate");

            migrationBuilder.CreateIndex(
                name: "IX_PtcClassSchedules_SchoolClassId_EventDate",
                table: "PtcClassSchedules",
                columns: new[] { "SchoolClassId", "EventDate" });

            migrationBuilder.CreateIndex(
                name: "UX_PtcClassSchedules_EventClass",
                table: "PtcClassSchedules",
                columns: new[] { "PtcEventId", "SchoolClassId" },
                unique: true,
                filter: "[Status] <> 3");

            migrationBuilder.CreateIndex(
                name: "IX_PtcClassTeachers_DepartmentId",
                table: "PtcClassTeachers",
                column: "DepartmentId");

            migrationBuilder.CreateIndex(
                name: "IX_PtcClassTeachers_StaffMemberId",
                table: "PtcClassTeachers",
                column: "StaffMemberId");

            migrationBuilder.CreateIndex(
                name: "UX_PtcClassTeachers_ScheduleSubject",
                table: "PtcClassTeachers",
                columns: new[] { "PtcClassScheduleId", "DepartmentId", "SubjectName" },
                unique: true,
                filter: "[Status] = 1");

            migrationBuilder.CreateIndex(
                name: "IX_PtcEvents_AcademicYearId_Status",
                table: "PtcEvents",
                columns: new[] { "AcademicYearId", "Status" });

            migrationBuilder.CreateIndex(
                name: "UX_PtcEvents_PublicToken",
                table: "PtcEvents",
                column: "PublicToken",
                unique: true,
                filter: "[PublicToken] IS NOT NULL");

            migrationBuilder.CreateIndex(
                name: "IX_PtcFeedback_AssignedStaffMemberId",
                table: "PtcFeedback",
                column: "AssignedStaffMemberId");

            migrationBuilder.CreateIndex(
                name: "IX_PtcFeedback_ConcernStatus",
                table: "PtcFeedback",
                column: "ConcernStatus");

            migrationBuilder.CreateIndex(
                name: "IX_PtcFeedback_PtcClassScheduleId",
                table: "PtcFeedback",
                column: "PtcClassScheduleId");

            migrationBuilder.CreateIndex(
                name: "IX_PtcFeedback_PtcEventId_SubmittedAt",
                table: "PtcFeedback",
                columns: new[] { "PtcEventId", "SubmittedAt" });

            migrationBuilder.CreateIndex(
                name: "IX_PtcFeedback_Reference",
                table: "PtcFeedback",
                column: "Reference",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "UX_PtcFeedback_Booking",
                table: "PtcFeedback",
                column: "PtcParentBookingId",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_PtcFeedbackHistory_PtcFeedbackId_At",
                table: "PtcFeedbackHistory",
                columns: new[] { "PtcFeedbackId", "At" });

            migrationBuilder.CreateIndex(
                name: "IX_PtcInterviewEvents_At",
                table: "PtcInterviewEvents",
                column: "At");

            migrationBuilder.CreateIndex(
                name: "IX_PtcInterviewEvents_PtcParentBookingId_TeacherStaffMemberId_At",
                table: "PtcInterviewEvents",
                columns: new[] { "PtcParentBookingId", "TeacherStaffMemberId", "At" });

            migrationBuilder.CreateIndex(
                name: "IX_PtcInterviewEvents_TeacherStaffMemberId",
                table: "PtcInterviewEvents",
                column: "TeacherStaffMemberId");

            migrationBuilder.CreateIndex(
                name: "IX_PtcParentBookings_BookingReference",
                table: "PtcParentBookings",
                column: "BookingReference",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_PtcParentBookings_ParentContact",
                table: "PtcParentBookings",
                column: "ParentContact");

            migrationBuilder.CreateIndex(
                name: "IX_PtcParentBookings_StudentId",
                table: "PtcParentBookings",
                column: "StudentId");

            migrationBuilder.CreateIndex(
                name: "UX_PtcParentBookings_RoundSlot",
                table: "PtcParentBookings",
                columns: new[] { "PtcRoundId", "SlotNumber" },
                unique: true,
                filter: "[Status] <> 2");

            migrationBuilder.CreateIndex(
                name: "UX_PtcParentBookings_RoundStudent",
                table: "PtcParentBookings",
                columns: new[] { "PtcRoundId", "StudentId" },
                unique: true,
                filter: "[Status] <> 2");

            migrationBuilder.CreateIndex(
                name: "UX_PtcParentBookings_ScheduleStudent",
                table: "PtcParentBookings",
                columns: new[] { "PtcClassScheduleId", "StudentId" },
                unique: true,
                filter: "[Status] <> 2");

            migrationBuilder.CreateIndex(
                name: "UX_PtcRounds_ScheduleNumber",
                table: "PtcRounds",
                columns: new[] { "PtcClassScheduleId", "RoundNumber" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_PtcScheduleChanges_PtcClassScheduleId",
                table: "PtcScheduleChanges",
                column: "PtcClassScheduleId");

            migrationBuilder.CreateIndex(
                name: "IX_PtcScheduleChanges_PtcEventId_ChangedAt",
                table: "PtcScheduleChanges",
                columns: new[] { "PtcEventId", "ChangedAt" });

            migrationBuilder.CreateIndex(
                name: "IX_PtcScheduleChanges_PtcParentBookingId",
                table: "PtcScheduleChanges",
                column: "PtcParentBookingId");

            migrationBuilder.CreateIndex(
                name: "IX_PtcScheduleChanges_PtcRoundId",
                table: "PtcScheduleChanges",
                column: "PtcRoundId");

            migrationBuilder.CreateIndex(
                name: "IX_PtcSubstituteAssignments_OriginalTeacherStaffMemberId",
                table: "PtcSubstituteAssignments",
                column: "OriginalTeacherStaffMemberId");

            migrationBuilder.CreateIndex(
                name: "IX_PtcSubstituteAssignments_PtcClassScheduleId_Status",
                table: "PtcSubstituteAssignments",
                columns: new[] { "PtcClassScheduleId", "Status" });

            migrationBuilder.CreateIndex(
                name: "IX_PtcSubstituteAssignments_SubstituteTeacherStaffMemberId",
                table: "PtcSubstituteAssignments",
                column: "SubstituteTeacherStaffMemberId");

            migrationBuilder.CreateIndex(
                name: "IX_PtcSubstituteAssignments_TimetableAssignmentId",
                table: "PtcSubstituteAssignments",
                column: "TimetableAssignmentId");

            migrationBuilder.CreateIndex(
                name: "UX_PtcSubstitutes_ScheduleLesson",
                table: "PtcSubstituteAssignments",
                columns: new[] { "PtcClassScheduleId", "TimetableAssignmentId" },
                unique: true,
                filter: "[Status] = 1 AND [TimetableAssignmentId] IS NOT NULL");

            migrationBuilder.CreateIndex(
                name: "IX_PtcSubstituteChanges_NewSubstituteStaffMemberId",
                table: "PtcSubstituteChanges",
                column: "NewSubstituteStaffMemberId");

            migrationBuilder.CreateIndex(
                name: "IX_PtcSubstituteChanges_OldSubstituteStaffMemberId",
                table: "PtcSubstituteChanges",
                column: "OldSubstituteStaffMemberId");

            migrationBuilder.CreateIndex(
                name: "IX_PtcSubstituteChanges_OriginalTeacherStaffMemberId",
                table: "PtcSubstituteChanges",
                column: "OriginalTeacherStaffMemberId");

            migrationBuilder.CreateIndex(
                name: "IX_PtcSubstituteChanges_PtcClassScheduleId",
                table: "PtcSubstituteChanges",
                column: "PtcClassScheduleId");

            migrationBuilder.CreateIndex(
                name: "IX_PtcSubstituteChanges_PtcEventId_ChangedAt",
                table: "PtcSubstituteChanges",
                columns: new[] { "PtcEventId", "ChangedAt" });

            migrationBuilder.CreateIndex(
                name: "IX_PtcSubstituteChanges_PtcSubstituteAssignmentId",
                table: "PtcSubstituteChanges",
                column: "PtcSubstituteAssignmentId");

            migrationBuilder.CreateIndex(
                name: "IX_PtcTeacherFeedback_PtcFeedbackId_TeacherStaffMemberId",
                table: "PtcTeacherFeedback",
                columns: new[] { "PtcFeedbackId", "TeacherStaffMemberId" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_PtcTeacherFeedback_TeacherStaffMemberId",
                table: "PtcTeacherFeedback",
                column: "TeacherStaffMemberId");

            migrationBuilder.CreateIndex(
                name: "IX_PtcTeacherInterviews_PtcParentBookingId",
                table: "PtcTeacherInterviews",
                column: "PtcParentBookingId");

            migrationBuilder.CreateIndex(
                name: "IX_PtcTeacherInterviews_TeacherStaffMemberId_Date_ScheduledStart",
                table: "PtcTeacherInterviews",
                columns: new[] { "TeacherStaffMemberId", "Date", "ScheduledStart" });

            migrationBuilder.CreateIndex(
                name: "UX_PtcTeacherInterviews_Subject",
                table: "PtcTeacherInterviews",
                column: "PtcBookingSubjectId",
                unique: true,
                filter: "[Status] <> 4");

            migrationBuilder.CreateIndex(
                name: "IX_SchoolCalendarEvents_AcademicYearId_ListMonth_SortOrder",
                table: "SchoolCalendarEvents",
                columns: new[] { "AcademicYearId", "ListMonth", "SortOrder" });

            migrationBuilder.CreateIndex(
                name: "IX_SchoolCalendarMarks_AcademicYearId_Date",
                table: "SchoolCalendarMarks",
                columns: new[] { "AcademicYearId", "Date" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_SchoolFloors_NormalizedName",
                table: "SchoolFloors",
                column: "NormalizedName",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_SchoolGrades_Code",
                table: "SchoolGrades",
                column: "Code",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_SchoolHolidays_StartDate_EndDate",
                table: "SchoolHolidays",
                columns: new[] { "StartDate", "EndDate" });

            migrationBuilder.CreateIndex(
                name: "IX_SchoolPolicies_CategoryId",
                table: "SchoolPolicies",
                column: "CategoryId");

            migrationBuilder.CreateIndex(
                name: "IX_SchoolPolicies_Reference",
                table: "SchoolPolicies",
                column: "Reference",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_SchoolPolicies_ResponsibleStaffId",
                table: "SchoolPolicies",
                column: "ResponsibleStaffId");

            migrationBuilder.CreateIndex(
                name: "IX_SchoolPolicies_Status_CategoryId",
                table: "SchoolPolicies",
                columns: new[] { "Status", "CategoryId" });

            migrationBuilder.CreateIndex(
                name: "IX_SchoolPolicies_UpdatedAt",
                table: "SchoolPolicies",
                column: "UpdatedAt");

            migrationBuilder.CreateIndex(
                name: "IX_SchoolPolicyAttachments_PolicyId_RemovedAt",
                table: "SchoolPolicyAttachments",
                columns: new[] { "PolicyId", "RemovedAt" });

            migrationBuilder.CreateIndex(
                name: "IX_SchoolPolicyAttachments_StoredName",
                table: "SchoolPolicyAttachments",
                column: "StoredName",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_SchoolPolicyCategories_Name",
                table: "SchoolPolicyCategories",
                column: "Name",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_SensitiveAccessLogs_BreakGlass",
                table: "SensitiveAccessLogs",
                column: "BreakGlassSessionId",
                filter: "[BreakGlassSessionId] IS NOT NULL");

            migrationBuilder.CreateIndex(
                name: "IX_SensitiveAccessLogs_Module_At",
                table: "SensitiveAccessLogs",
                columns: new[] { "Module", "At" })
                .Annotation("SqlServer:Include", new[] { "Action", "Actor" });

            migrationBuilder.CreateIndex(
                name: "IX_SensitiveAccessLogs_Module_RecordType_RecordId_At",
                table: "SensitiveAccessLogs",
                columns: new[] { "Module", "RecordType", "RecordId", "At" });

            migrationBuilder.CreateIndex(
                name: "IX_SensitiveAccessLogs_Module_Subject_At",
                table: "SensitiveAccessLogs",
                columns: new[] { "Module", "SubjectStudentId", "At" });

            migrationBuilder.CreateIndex(
                name: "IX_SessionAttendanceCorrections_SessionAttendanceRecordId_CorrectedAt",
                table: "SessionAttendanceCorrections",
                columns: new[] { "SessionAttendanceRecordId", "CorrectedAt" });

            migrationBuilder.CreateIndex(
                name: "IX_SessionAttendanceRecords_SchoolClassId",
                table: "SessionAttendanceRecords",
                column: "SchoolClassId");

            migrationBuilder.CreateIndex(
                name: "IX_SessionAttendanceRecords_SessionDate_SchoolClassId",
                table: "SessionAttendanceRecords",
                columns: new[] { "SessionDate", "SchoolClassId" });

            migrationBuilder.CreateIndex(
                name: "IX_SessionAttendanceRecords_TimetableAssignmentId_SessionDate",
                table: "SessionAttendanceRecords",
                columns: new[] { "TimetableAssignmentId", "SessionDate" });

            migrationBuilder.CreateIndex(
                name: "UX_SessionAttendance_StudentLessonDay",
                table: "SessionAttendanceRecords",
                columns: new[] { "StudentId", "TimetableAssignmentId", "SessionDate" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_SessionCancellations_SessionDate",
                table: "SessionCancellations",
                column: "SessionDate");

            migrationBuilder.CreateIndex(
                name: "UX_SessionCancellation_LessonDay",
                table: "SessionCancellations",
                columns: new[] { "TimetableAssignmentId", "SessionDate" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_SickLeaveCertificates_ClinicVisitId",
                table: "SickLeaveCertificates",
                column: "ClinicVisitId");

            migrationBuilder.CreateIndex(
                name: "IX_SickLeaveCertificates_FileId",
                table: "SickLeaveCertificates",
                column: "FileId");

            migrationBuilder.CreateIndex(
                name: "IX_SickLeaveCertificates_Number",
                table: "SickLeaveCertificates",
                column: "Number",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_SickLeaveCertificates_OneLivePerNumber",
                table: "SickLeaveCertificates",
                columns: new[] { "StudentId", "CertificateNumber" },
                unique: true,
                filter: "[CertificateNumber] IS NOT NULL AND [Status] IN (1, 2)");

            migrationBuilder.CreateIndex(
                name: "IX_SickLeaveCertificates_RecordKey",
                table: "SickLeaveCertificates",
                column: "RecordKey",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_SickLeaveCertificates_StudentId_FromDate",
                table: "SickLeaveCertificates",
                columns: new[] { "StudentId", "FromDate" });

            migrationBuilder.CreateIndex(
                name: "IX_StaffAttendanceCorrections_StaffAttendanceRecordId_CorrectedAt",
                table: "StaffAttendanceCorrections",
                columns: new[] { "StaffAttendanceRecordId", "CorrectedAt" });

            migrationBuilder.CreateIndex(
                name: "IX_StaffAttendanceRecords_Date",
                table: "StaffAttendanceRecords",
                column: "Date");

            migrationBuilder.CreateIndex(
                name: "UX_StaffAttendance_StaffDay",
                table: "StaffAttendanceRecords",
                columns: new[] { "StaffMemberId", "Date" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_StaffChangeLogs_StaffMemberId_ChangedAt",
                table: "StaffChangeLogs",
                columns: new[] { "StaffMemberId", "ChangedAt" });

            migrationBuilder.CreateIndex(
                name: "IX_StaffChangeLogs_StaffMemberId_Field",
                table: "StaffChangeLogs",
                columns: new[] { "StaffMemberId", "Field" });

            migrationBuilder.CreateIndex(
                name: "IX_StaffDataQualityFlags_SourceKey",
                table: "StaffDataQualityFlags",
                column: "SourceKey",
                unique: true,
                filter: "[SourceKey] IS NOT NULL");

            migrationBuilder.CreateIndex(
                name: "IX_StaffDataQualityFlags_StaffMemberId_IsResolved",
                table: "StaffDataQualityFlags",
                columns: new[] { "StaffMemberId", "IsResolved" });

            migrationBuilder.CreateIndex(
                name: "IX_StaffDocumentEvents_At",
                table: "StaffDocumentEvents",
                column: "At");

            migrationBuilder.CreateIndex(
                name: "IX_StaffDocumentEvents_StaffDocumentId_At",
                table: "StaffDocumentEvents",
                columns: new[] { "StaffDocumentId", "At" });

            migrationBuilder.CreateIndex(
                name: "IX_StaffDocuments_ExpiryDate",
                table: "StaffDocuments",
                column: "ExpiryDate",
                filter: "[ExpiryDate] IS NOT NULL AND [ReplacedById] IS NULL AND [RemovedAt] IS NULL");

            migrationBuilder.CreateIndex(
                name: "IX_StaffDocuments_ReplacedById",
                table: "StaffDocuments",
                column: "ReplacedById");

            migrationBuilder.CreateIndex(
                name: "IX_StaffDocuments_StaffDocumentTypeId",
                table: "StaffDocuments",
                column: "StaffDocumentTypeId");

            migrationBuilder.CreateIndex(
                name: "IX_StaffDocuments_StaffMemberId_StaffDocumentTypeId",
                table: "StaffDocuments",
                columns: new[] { "StaffMemberId", "StaffDocumentTypeId" });

            migrationBuilder.CreateIndex(
                name: "IX_StaffDocuments_StoredName",
                table: "StaffDocuments",
                column: "StoredName",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_StaffDocumentTypes_Name",
                table: "StaffDocumentTypes",
                column: "Name",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_StaffDutyFeedback_DutyStaffAssignmentId_CreatedAt",
                table: "StaffDutyFeedback",
                columns: new[] { "DutyStaffAssignmentId", "CreatedAt" });

            migrationBuilder.CreateIndex(
                name: "IX_StaffDutyFeedback_EvaluatorStaffId",
                table: "StaffDutyFeedback",
                column: "EvaluatorStaffId");

            migrationBuilder.CreateIndex(
                name: "IX_StaffMembers_CreatedAt",
                table: "StaffMembers",
                column: "CreatedAt");

            migrationBuilder.CreateIndex(
                name: "IX_StaffMembers_DepartmentId",
                table: "StaffMembers",
                column: "DepartmentId");

            migrationBuilder.CreateIndex(
                name: "IX_StaffMembers_JobTitle",
                table: "StaffMembers",
                column: "JobTitle");

            migrationBuilder.CreateIndex(
                name: "IX_StaffMembers_StaffType_NormalizedName_NormalizedContact",
                table: "StaffMembers",
                columns: new[] { "StaffType", "NormalizedName", "NormalizedContact" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "UX_StaffMembers_CustomPosition",
                table: "StaffMembers",
                column: "CustomPositionId",
                unique: true,
                filter: "[CustomPositionId] IS NOT NULL");

            migrationBuilder.CreateIndex(
                name: "UX_StaffMembers_ManagementPosition",
                table: "StaffMembers",
                column: "Position",
                unique: true,
                filter: "[Position] IS NOT NULL");

            migrationBuilder.CreateIndex(
                name: "IX_StaffNotes_ReplacedById",
                table: "StaffNotes",
                column: "ReplacedById");

            migrationBuilder.CreateIndex(
                name: "IX_StaffNotes_StaffMemberId_CreatedAt",
                table: "StaffNotes",
                columns: new[] { "StaffMemberId", "CreatedAt" });

            migrationBuilder.CreateIndex(
                name: "IX_StaffPositionAssignments_ReportsToStaffMemberId",
                table: "StaffPositionAssignments",
                column: "ReportsToStaffMemberId");

            migrationBuilder.CreateIndex(
                name: "IX_StaffPositionAssignments_SourceKey",
                table: "StaffPositionAssignments",
                column: "SourceKey",
                unique: true,
                filter: "[SourceKey] IS NOT NULL");

            migrationBuilder.CreateIndex(
                name: "IX_StaffPositionAssignments_StaffPositionId_IsCurrent",
                table: "StaffPositionAssignments",
                columns: new[] { "StaffPositionId", "IsCurrent" });

            migrationBuilder.CreateIndex(
                name: "UX_StaffPositionAssignments_CurrentPerPosition",
                table: "StaffPositionAssignments",
                columns: new[] { "StaffMemberId", "StaffPositionId" },
                unique: true,
                filter: "[IsCurrent] = 1");

            migrationBuilder.CreateIndex(
                name: "UX_StaffPositionAssignments_OnePrimary",
                table: "StaffPositionAssignments",
                column: "StaffMemberId",
                unique: true,
                filter: "[IsCurrent] = 1 AND [IsPrimary] = 1");

            migrationBuilder.CreateIndex(
                name: "IX_StaffPositions_OrgUnitId_NormalizedTitle_GradeRange",
                table: "StaffPositions",
                columns: new[] { "OrgUnitId", "NormalizedTitle", "GradeRange" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_StaffPositions_RoleType",
                table: "StaffPositions",
                column: "RoleType");

            migrationBuilder.CreateIndex(
                name: "IX_StaffPositions_SourceKey",
                table: "StaffPositions",
                column: "SourceKey",
                unique: true,
                filter: "[SourceKey] IS NOT NULL");

            migrationBuilder.CreateIndex(
                name: "IX_StaffQualifications_SourceValueId",
                table: "StaffQualifications",
                column: "SourceValueId");

            migrationBuilder.CreateIndex(
                name: "IX_StaffQualifications_StaffMemberId_SortOrder",
                table: "StaffQualifications",
                columns: new[] { "StaffMemberId", "SortOrder" });

            migrationBuilder.CreateIndex(
                name: "IX_StaffQualifications_SupportingDocumentId",
                table: "StaffQualifications",
                column: "SupportingDocumentId");

            migrationBuilder.CreateIndex(
                name: "IX_StaffSourceValues_StaffMemberId_Status",
                table: "StaffSourceValues",
                columns: new[] { "StaffMemberId", "Status" });

            migrationBuilder.CreateIndex(
                name: "IX_StaffSourceValues_Status",
                table: "StaffSourceValues",
                column: "Status");

            migrationBuilder.CreateIndex(
                name: "UX_StaffSourceValues_Cell",
                table: "StaffSourceValues",
                columns: new[] { "Workbook", "Worksheet", "RowNumber", "Column" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_StandingOrders_MedicineId",
                table: "StandingOrders",
                column: "MedicineId");

            migrationBuilder.CreateIndex(
                name: "IX_StandingOrders_ValidFrom_ValidUntil",
                table: "StandingOrders",
                columns: new[] { "ValidFrom", "ValidUntil" });

            migrationBuilder.CreateIndex(
                name: "IX_StudentArrivalCorrections_StudentArrivalRecordId",
                table: "StudentArrivalCorrections",
                column: "StudentArrivalRecordId");

            migrationBuilder.CreateIndex(
                name: "IX_StudentArrivalRecords_ArrivalDate_SchoolClassId",
                table: "StudentArrivalRecords",
                columns: new[] { "ArrivalDate", "SchoolClassId" });

            migrationBuilder.CreateIndex(
                name: "IX_StudentArrivalRecords_ReceivedByStaffId",
                table: "StudentArrivalRecords",
                column: "ReceivedByStaffId");

            migrationBuilder.CreateIndex(
                name: "IX_StudentArrivalRecords_SchoolClassId",
                table: "StudentArrivalRecords",
                column: "SchoolClassId");

            migrationBuilder.CreateIndex(
                name: "UX_StudentArrival_StudentDay",
                table: "StudentArrivalRecords",
                columns: new[] { "StudentId", "ArrivalDate" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_StudentDocumentFollowUps_FollowUpStatus_DueOn",
                table: "StudentDocumentFollowUps",
                columns: new[] { "FollowUpStatus", "DueOn" });

            migrationBuilder.CreateIndex(
                name: "IX_StudentDocumentFollowUps_ResponsibleStaffId",
                table: "StudentDocumentFollowUps",
                column: "ResponsibleStaffId");

            migrationBuilder.CreateIndex(
                name: "IX_StudentDocumentFollowUps_StudentId_TypeId",
                table: "StudentDocumentFollowUps",
                columns: new[] { "StudentId", "TypeId" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_StudentDocumentFollowUps_TypeId",
                table: "StudentDocumentFollowUps",
                column: "TypeId");

            migrationBuilder.CreateIndex(
                name: "IX_StudentDocuments_ApplicationId_TypeId",
                table: "StudentDocuments",
                columns: new[] { "ApplicationId", "TypeId" });

            migrationBuilder.CreateIndex(
                name: "IX_StudentDocuments_StudentId_TypeId",
                table: "StudentDocuments",
                columns: new[] { "StudentId", "TypeId" });

            migrationBuilder.CreateIndex(
                name: "IX_StudentDocuments_TypeId",
                table: "StudentDocuments",
                column: "TypeId");

            migrationBuilder.CreateIndex(
                name: "IX_StudentGuardians_EducationalGuardianshipEvidenceId",
                table: "StudentGuardians",
                column: "EducationalGuardianshipEvidenceId");

            migrationBuilder.CreateIndex(
                name: "IX_StudentGuardians_GuardianId",
                table: "StudentGuardians",
                column: "GuardianId");

            migrationBuilder.CreateIndex(
                name: "IX_StudentGuardians_OnePrimary",
                table: "StudentGuardians",
                column: "StudentId",
                unique: true,
                filter: "[IsPrimary] = 1 AND [EndedAt] IS NULL");

            migrationBuilder.CreateIndex(
                name: "IX_StudentGuardians_StudentId_GuardianId",
                table: "StudentGuardians",
                columns: new[] { "StudentId", "GuardianId" },
                unique: true,
                filter: "[EndedAt] IS NULL");

            migrationBuilder.CreateIndex(
                name: "IX_StudentMovements_Date_FromFloorId",
                table: "StudentMovements",
                columns: new[] { "Date", "FromFloorId" });

            migrationBuilder.CreateIndex(
                name: "IX_StudentMovements_Date_StudentId",
                table: "StudentMovements",
                columns: new[] { "Date", "StudentId" });

            migrationBuilder.CreateIndex(
                name: "IX_StudentMovements_Date_ToFloorId",
                table: "StudentMovements",
                columns: new[] { "Date", "ToFloorId" });

            migrationBuilder.CreateIndex(
                name: "IX_StudentMovements_FromAreaId",
                table: "StudentMovements",
                column: "FromAreaId");

            migrationBuilder.CreateIndex(
                name: "IX_StudentMovements_FromClassId",
                table: "StudentMovements",
                column: "FromClassId");

            migrationBuilder.CreateIndex(
                name: "IX_StudentMovements_FromFloorId",
                table: "StudentMovements",
                column: "FromFloorId");

            migrationBuilder.CreateIndex(
                name: "IX_StudentMovements_ToAreaId",
                table: "StudentMovements",
                column: "ToAreaId");

            migrationBuilder.CreateIndex(
                name: "IX_StudentMovements_ToFloorId",
                table: "StudentMovements",
                column: "ToFloorId");

            migrationBuilder.CreateIndex(
                name: "UX_StudentMovements_OneOpenPerStudent",
                table: "StudentMovements",
                column: "StudentId",
                unique: true,
                filter: "[ReturnAt] IS NULL AND [VoidedAt] IS NULL");

            migrationBuilder.CreateIndex(
                name: "IX_StudentProfileChanges_ReviewedAt",
                table: "StudentProfileChanges",
                column: "ReviewedAt");

            migrationBuilder.CreateIndex(
                name: "IX_StudentProfileChanges_StudentId_ChangedAt",
                table: "StudentProfileChanges",
                columns: new[] { "StudentId", "ChangedAt" });

            migrationBuilder.CreateIndex(
                name: "IX_StudentRegistrations_NationalId",
                table: "StudentRegistrations",
                column: "NationalId",
                unique: true,
                filter: "[NationalId] IS NOT NULL");

            migrationBuilder.CreateIndex(
                name: "IX_Students_CreatedAt",
                table: "Students",
                column: "CreatedAt");

            migrationBuilder.CreateIndex(
                name: "IX_Students_NormalizedName",
                table: "Students",
                column: "NormalizedName");

            migrationBuilder.CreateIndex(
                name: "IX_Students_SchoolClassId_NormalizedName",
                table: "Students",
                columns: new[] { "SchoolClassId", "NormalizedName" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_Students_Status",
                table: "Students",
                column: "Status");

            migrationBuilder.CreateIndex(
                name: "UX_Students_StudentNumber",
                table: "Students",
                column: "StudentNumber",
                unique: true,
                filter: "[StudentNumber] IS NOT NULL");

            migrationBuilder.CreateIndex(
                name: "IX_StudentStatusChanges_StudentId_EffectiveFrom_Id",
                table: "StudentStatusChanges",
                columns: new[] { "StudentId", "EffectiveFrom", "Id" });

            migrationBuilder.CreateIndex(
                name: "IX_StudentTransferHistories_FromClassId",
                table: "StudentTransferHistories",
                column: "FromClassId");

            migrationBuilder.CreateIndex(
                name: "IX_StudentTransferHistories_StudentId_TransferredAt",
                table: "StudentTransferHistories",
                columns: new[] { "StudentId", "TransferredAt" });

            migrationBuilder.CreateIndex(
                name: "IX_StudentTransferHistories_ToClassId",
                table: "StudentTransferHistories",
                column: "ToClassId");

            migrationBuilder.CreateIndex(
                name: "IX_StudentWithdrawals_Number",
                table: "StudentWithdrawals",
                column: "Number",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_StudentWithdrawals_OneOpen",
                table: "StudentWithdrawals",
                column: "StudentId",
                unique: true,
                filter: "[Status] IN (1, 2, 3)");

            migrationBuilder.CreateIndex(
                name: "IX_StudentWithdrawals_RequestedByGuardianId",
                table: "StudentWithdrawals",
                column: "RequestedByGuardianId");

            migrationBuilder.CreateIndex(
                name: "IX_TaskAttachments_StagingKey",
                table: "TaskAttachments",
                column: "StagingKey",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_TaskAttachments_StoredName",
                table: "TaskAttachments",
                column: "StoredName",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_TaskAttachments_TaskId_UploadedAt",
                table: "TaskAttachments",
                columns: new[] { "TaskId", "UploadedAt" });

            migrationBuilder.CreateIndex(
                name: "IX_TeacherWorkloadAssignments_DutyAssignmentId",
                table: "TeacherWorkloadAssignments",
                column: "DutyAssignmentId");

            migrationBuilder.CreateIndex(
                name: "IX_TeacherWorkloadAssignments_SchoolClassId",
                table: "TeacherWorkloadAssignments",
                column: "SchoolClassId");

            migrationBuilder.CreateIndex(
                name: "IX_TeacherWorkloadAssignments_TeacherId_WeekStart",
                table: "TeacherWorkloadAssignments",
                columns: new[] { "TeacherId", "WeekStart" });

            migrationBuilder.CreateIndex(
                name: "IX_TeacherWorkloadAssignments_TimeSlotId",
                table: "TeacherWorkloadAssignments",
                column: "TimeSlotId");

            migrationBuilder.CreateIndex(
                name: "IX_TeacherWorkloadAssignments_WeekStart_Category",
                table: "TeacherWorkloadAssignments",
                columns: new[] { "WeekStart", "Category" });

            migrationBuilder.CreateIndex(
                name: "UX_Workload_ClassPerWeek",
                table: "TeacherWorkloadAssignments",
                columns: new[] { "TeacherId", "WeekStart", "SchoolClassId" },
                unique: true,
                filter: "[Category] = 1 AND [SchoolClassId] IS NOT NULL");

            migrationBuilder.CreateIndex(
                name: "UX_Workload_DutyOnce",
                table: "TeacherWorkloadAssignments",
                columns: new[] { "TeacherId", "DutyAssignmentId" },
                unique: true,
                filter: "[DutyAssignmentId] IS NOT NULL");

            migrationBuilder.CreateIndex(
                name: "UX_Workload_TeacherSlotPerWeek",
                table: "TeacherWorkloadAssignments",
                columns: new[] { "TeacherId", "WeekStart", "Day", "TimeSlotId" },
                unique: true,
                filter: "[TimeSlotId] IS NOT NULL");

            migrationBuilder.CreateIndex(
                name: "IX_TeachingRosterDepartments_DepartmentId",
                table: "TeachingRosterDepartments",
                column: "DepartmentId");

            migrationBuilder.CreateIndex(
                name: "IX_TeachingRosterDepartments_DepartmentSubcategoryId",
                table: "TeachingRosterDepartments",
                column: "DepartmentSubcategoryId");

            migrationBuilder.CreateIndex(
                name: "IX_TeachingRosterEntries_SourceKey",
                table: "TeachingRosterEntries",
                column: "SourceKey",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_TeachingRosterEntries_SourceName_RowNumber",
                table: "TeachingRosterEntries",
                columns: new[] { "SourceName", "RowNumber" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_TeachingRosterEntries_StaffMemberId",
                table: "TeachingRosterEntries",
                column: "StaffMemberId");

            migrationBuilder.CreateIndex(
                name: "IX_TeachingRosterReviewItems_SourceKey",
                table: "TeachingRosterReviewItems",
                column: "SourceKey",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_TeachingRosterReviewItems_TeachingRosterEntryId_IsResolved",
                table: "TeachingRosterReviewItems",
                columns: new[] { "TeachingRosterEntryId", "IsResolved" });

            migrationBuilder.CreateIndex(
                name: "IX_TimeSlots_ReplacesTimeSlotId",
                table: "TimeSlots",
                column: "ReplacesTimeSlotId");

            migrationBuilder.CreateIndex(
                name: "IX_TimeSlots_SchoolClassId_Number",
                table: "TimeSlots",
                columns: new[] { "SchoolClassId", "Number" });

            migrationBuilder.CreateIndex(
                name: "UX_TimeSlots_ClassReplacement",
                table: "TimeSlots",
                columns: new[] { "SchoolClassId", "ReplacesTimeSlotId" },
                unique: true,
                filter: "[ReplacesTimeSlotId] IS NOT NULL");

            migrationBuilder.CreateIndex(
                name: "IX_TimetableAssignments_DepartmentId",
                table: "TimetableAssignments",
                column: "DepartmentId");

            migrationBuilder.CreateIndex(
                name: "IX_TimetableAssignments_TeacherId_StartsOn_EndedOn",
                table: "TimetableAssignments",
                columns: new[] { "TeacherId", "StartsOn", "EndedOn" });

            migrationBuilder.CreateIndex(
                name: "IX_TimetableAssignments_TimeSlotId",
                table: "TimetableAssignments",
                column: "TimeSlotId");

            migrationBuilder.CreateIndex(
                name: "UX_Timetable_ClassSlot",
                table: "TimetableAssignments",
                columns: new[] { "SchoolClassId", "Day", "TimeSlotId" },
                unique: true,
                filter: "[EndedOn] IS NULL");

            migrationBuilder.CreateIndex(
                name: "UX_Timetable_TeacherSlot",
                table: "TimetableAssignments",
                columns: new[] { "TeacherId", "Day", "TimeSlotId" },
                unique: true,
                filter: "[EndedOn] IS NULL AND [TeacherId] IS NOT NULL");

            migrationBuilder.CreateIndex(
                name: "IX_TimetableImports_AcademicYearId",
                table: "TimetableImports",
                column: "AcademicYearId");

            migrationBuilder.CreateIndex(
                name: "IX_TimetableImports_SchoolClassId_ImportedAt",
                table: "TimetableImports",
                columns: new[] { "SchoolClassId", "ImportedAt" });

            migrationBuilder.CreateIndex(
                name: "IX_WithdrawalClearances_DepartmentId",
                table: "WithdrawalClearances",
                column: "DepartmentId");

            migrationBuilder.CreateIndex(
                name: "IX_WithdrawalClearances_WithdrawalId_DepartmentId",
                table: "WithdrawalClearances",
                columns: new[] { "WithdrawalId", "DepartmentId" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_WorkloadAssignmentHistory_TeacherId_ChangedAt",
                table: "WorkloadAssignmentHistory",
                columns: new[] { "TeacherId", "ChangedAt" });

            // ---- Carried over from the 66 migrations this Baseline replaces (20261110105130_InitialCreate …
            // 20261217202211_SchoolGradeActivation): what the EF model cannot express, so that a new database is identical to
            // one built by those migrations, and to live. Record: docs/erp/MIGRATION_BASELINE_2026-12-18.md.

            // 1. The two weekly-period triggers (24 periods a week per teacher), byte for byte as on live. EXEC keeps each one
            //    in its own batch, also inside an idempotent script.
            migrationBuilder.Sql(Exec(WorkloadLimitTriggerSql));
            migrationBuilder.Sql(Exec(TimetableLimitTriggerSql));

            // 2. Defaults that the old migrations left on columns they added to existing tables (the model has none for
            //    them; live has them). Inserts that name these columns are unaffected.
            migrationBuilder.Sql("ALTER TABLE [AcademicMaterialRecords] ADD DEFAULT ('0001-01-01T00:00:00.0000000') FOR [CreatedAt];");
            migrationBuilder.Sql("ALTER TABLE [ClinicMedicines] ADD DEFAULT (CONVERT([bit],(0))) FOR [IsAntibiotic];");
            migrationBuilder.Sql("ALTER TABLE [ClinicVisits] ADD DEFAULT (CONVERT([tinyint],(0))) FOR [Stage];");
            migrationBuilder.Sql("ALTER TABLE [ClinicVisits] ADD DEFAULT (CONVERT([bit],(0))) FOR [TeacherNotified];");
            migrationBuilder.Sql("ALTER TABLE [ClinicVisits] ADD DEFAULT (CONVERT([tinyint],(0))) FOR [Urgency];");
            migrationBuilder.Sql("ALTER TABLE [DutyAssignments] ADD DEFAULT (CONVERT([bit],(0))) FOR [FollowUpRequired];");
            migrationBuilder.Sql("ALTER TABLE [Incidents] ADD DEFAULT (CONVERT([bit],(0))) FOR [IsDraft];");
            migrationBuilder.Sql("ALTER TABLE [MedicationAdministrations] ADD DEFAULT (CONVERT([bit],(0))) FOR [ControlledStoreChecked];");
            migrationBuilder.Sql("ALTER TABLE [PtcEvents] ADD DEFAULT ('0001-01-01') FOR [EndDate];");
            migrationBuilder.Sql("ALTER TABLE [PtcEvents] ADD DEFAULT ('0001-01-01') FOR [StartDate];");
            migrationBuilder.Sql("ALTER TABLE [StudentDocumentTypes] ADD DEFAULT (CONVERT([bit],(0))) FOR [IsRecommended];");
            migrationBuilder.Sql("ALTER TABLE [StudentDocumentTypes] ADD DEFAULT (CONVERT([bit],(0))) FOR [RecordsComputerIssued];");
            migrationBuilder.Sql("ALTER TABLE [StudentGuardians] ADD DEFAULT (CONVERT([bit],(0))) FOR [HasEducationalGuardianship];");

            // 3. The six admission document types StudentAffairsP1Compliance inserted with SQL (not in the model's seed data;
            //    on live as Id 9–14). Unchanged statements.
            migrationBuilder.Sql(Deferred(@"IF NOT EXISTS (SELECT 1 FROM [StudentDocumentTypes] WHERE [Name] = N'Proof of residence (utility bill)')
    INSERT INTO [StudentDocumentTypes] ([Name], [Description], [IsRequired], [RequiredForAdmission], [IsRecommended], [ResponsibleDepartment], [TracksExpiry], [SortOrder], [IsActive], [Applicability], [ApplicabilityNote], [RecordsComputerIssued], [CreatedAt], [UpdatedAt])
    VALUES (N'Proof of residence (utility bill)', N'A recent utility bill (electricity, water or gas) showing the family''s address (إيصال مرافق).', 0, 0, 0, NULL, 0, 90, 1, 1, NULL, 0, SYSUTCDATETIME(), SYSUTCDATETIME());"));
            migrationBuilder.Sql(Deferred(@"IF NOT EXISTS (SELECT 1 FROM [StudentDocumentTypes] WHERE [Name] = N'Health insurance card')
    INSERT INTO [StudentDocumentTypes] ([Name], [Description], [IsRequired], [RequiredForAdmission], [IsRecommended], [ResponsibleDepartment], [TracksExpiry], [SortOrder], [IsActive], [Applicability], [ApplicabilityNote], [RecordsComputerIssued], [CreatedAt], [UpdatedAt])
    VALUES (N'Health insurance card', N'The student''s health insurance card (كارت التأمين الصحي), when the school asks for it.', 0, 0, 0, NULL, 0, 100, 1, 1, NULL, 0, SYSUTCDATETIME(), SYSUTCDATETIME());"));
            migrationBuilder.Sql(Deferred(@"IF NOT EXISTS (SELECT 1 FROM [StudentDocumentTypes] WHERE [Name] = N'Educational guardianship order')
    INSERT INTO [StudentDocumentTypes] ([Name], [Description], [IsRequired], [RequiredForAdmission], [IsRecommended], [ResponsibleDepartment], [TracksExpiry], [SortOrder], [IsActive], [Applicability], [ApplicabilityNote], [RecordsComputerIssued], [CreatedAt], [UpdatedAt])
    VALUES (N'Educational guardianship order', N'Court or official decision giving educational guardianship (قرار الولاية التعليمية), when the educational guardian is not the father.', 0, 0, 0, NULL, 0, 110, 1, 3, NULL, 0, SYSUTCDATETIME(), SYSUTCDATETIME());"));
            migrationBuilder.Sql(Deferred(@"IF NOT EXISTS (SELECT 1 FROM [StudentDocumentTypes] WHERE [Name] = N'Equivalency or placement decision')
    INSERT INTO [StudentDocumentTypes] ([Name], [Description], [IsRequired], [RequiredForAdmission], [IsRecommended], [ResponsibleDepartment], [TracksExpiry], [SortOrder], [IsActive], [Applicability], [ApplicabilityNote], [RecordsComputerIssued], [CreatedAt], [UpdatedAt])
    VALUES (N'Equivalency or placement decision', N'Equivalency (معادلة) or placement decision for a student coming from another education system.', 0, 0, 0, NULL, 0, 120, 1, 4, N'Students from a foreign or international system.', 0, SYSUTCDATETIME(), SYSUTCDATETIME());"));
            migrationBuilder.Sql(Deferred(@"IF NOT EXISTS (SELECT 1 FROM [StudentDocumentTypes] WHERE [Name] = N'Inclusion committee decision')
    INSERT INTO [StudentDocumentTypes] ([Name], [Description], [IsRequired], [RequiredForAdmission], [IsRecommended], [ResponsibleDepartment], [TracksExpiry], [SortOrder], [IsActive], [Applicability], [ApplicabilityNote], [RecordsComputerIssued], [CreatedAt], [UpdatedAt])
    VALUES (N'Inclusion committee decision', N'Decision of the inclusion (دمج) committee for a student with additional needs.', 0, 0, 0, NULL, 0, 130, 1, 4, N'Students considered for inclusion.', 0, SYSUTCDATETIME(), SYSUTCDATETIME());"));
            migrationBuilder.Sql(Deferred(@"IF NOT EXISTS (SELECT 1 FROM [StudentDocumentTypes] WHERE [Name] = N'Previous school financial clearance')
    INSERT INTO [StudentDocumentTypes] ([Name], [Description], [IsRequired], [RequiredForAdmission], [IsRecommended], [ResponsibleDepartment], [TracksExpiry], [SortOrder], [IsActive], [Applicability], [ApplicabilityNote], [RecordsComputerIssued], [CreatedAt], [UpdatedAt])
    VALUES (N'Previous school financial clearance', N'Clearance (إخلاء طرف مالي) from the previous school, for a student joining from another school.', 0, 0, 0, NULL, 0, 140, 1, 2, NULL, 0, SYSUTCDATETIME(), SYSUTCDATETIME());"));
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            // Rolling the Baseline back would drop every table of the school's database: refused (like the module guards
            // 50001–50008 it replaces). To go back, restore a verified backup.
            migrationBuilder.Sql("THROW 50009, N'The Baseline migration cannot be rolled back: it would drop the whole THRYD database. Nothing was changed. Restore a backup instead.', 1;");
        }

        /// <summary>Runs a statement through EXEC, so it is compiled only when it runs and stays alone in its batch.</summary>
        private static string Exec(string sql) => "EXEC(N'" + sql.Replace("'", "''") + "');";

        /// <summary>The statement run through EXEC, as in StudentAffairsP1Compliance.</summary>
        private static string Deferred(string sql) => "EXEC(N'" + sql.Replace("'", "''") + "');";

        /// <summary>TR_TeacherWorkloadAssignments_MaxWeeklyPeriods exactly as on live (sys.sql_modules).</summary>
        public const string WorkloadLimitTriggerSql = "\r\nCREATE   TRIGGER [dbo].[TR_TeacherWorkloadAssignments_MaxWeeklyPeriods]\r\nON [dbo].[TeacherWorkloadAssignments]\r\nAFTER INSERT, UPDATE\r\nAS\r\nBEGIN\r\n    SET NOCOUNT ON;\r\n    IF EXISTS (\r\n        SELECT 1\r\n        FROM (SELECT DISTINCT TeacherId, WeekStart FROM inserted) AS k\r\n        CROSS APPLY (\r\n            SELECT ISNULL((SELECT SUM(w.Periods) FROM [dbo].[TeacherWorkloadAssignments] AS w WITH (UPDLOCK, HOLDLOCK)\r\n                           WHERE w.TeacherId = k.TeacherId AND w.WeekStart = k.WeekStart), 0)\r\n                 + (SELECT COUNT(*) FROM [dbo].[TimetableAssignments] AS t WITH (UPDLOCK, HOLDLOCK)\r\n                    WHERE t.TeacherId = k.TeacherId AND t.StartsOn <= k.WeekStart AND (t.EndedOn IS NULL OR t.EndedOn > k.WeekStart)) AS Total\r\n        ) AS s\r\n        WHERE s.Total > 24)\r\n    BEGIN\r\n        THROW 51000, 'A teacher cannot have more than 24 periods in a week.', 1;\r\n    END\r\nEND\r\n";

        /// <summary>TR_TimetableAssignments_MaxWeeklyPeriods exactly as on live (sys.sql_modules).</summary>
        public const string TimetableLimitTriggerSql = "\r\nCREATE TRIGGER [dbo].[TR_TimetableAssignments_MaxWeeklyPeriods]\r\nON [dbo].[TimetableAssignments]\r\nAFTER INSERT, UPDATE\r\nAS\r\nBEGIN\r\n    SET NOCOUNT ON;\r\n    IF EXISTS (\r\n        SELECT 1\r\n        FROM (SELECT DISTINCT TeacherId, StartsOn FROM inserted WHERE EndedOn IS NULL) AS k\r\n        CROSS APPLY (\r\n            SELECT k.StartsOn AS WeekStart\r\n            UNION SELECT w.WeekStart FROM [dbo].[TeacherWorkloadAssignments] AS w WHERE w.TeacherId = k.TeacherId AND w.WeekStart > k.StartsOn\r\n            UNION SELECT t.StartsOn FROM [dbo].[TimetableAssignments] AS t WHERE t.TeacherId = k.TeacherId AND t.StartsOn > k.StartsOn\r\n        ) AS wk\r\n        CROSS APPLY (\r\n            SELECT ISNULL((SELECT SUM(w.Periods) FROM [dbo].[TeacherWorkloadAssignments] AS w WITH (UPDLOCK, HOLDLOCK)\r\n                           WHERE w.TeacherId = k.TeacherId AND w.WeekStart = wk.WeekStart), 0)\r\n                 + (SELECT COUNT(*) FROM [dbo].[TimetableAssignments] AS t WITH (UPDLOCK, HOLDLOCK)\r\n                    WHERE t.TeacherId = k.TeacherId AND t.StartsOn <= wk.WeekStart AND (t.EndedOn IS NULL OR t.EndedOn > wk.WeekStart)) AS Total) AS s\r\n        WHERE s.Total > 24)\r\n    BEGIN\r\n        THROW 51000, 'A teacher cannot have more than 24 periods in a week.', 1;\r\n    END\r\nEND\r\n";
    }
}
