# THRYD — architecture map

> **Superseded in part (18 Dec 2026):** Health & Clinic no longer uses field or file encryption, key rings, certificates, `RealDataApproved`, `SyntheticDataOnly` or a records lock; clinic records are stored like every other module's and reached through sign-in, permissions, consent and the access log. Current record: `docs/erp/HEALTH_CLINIC_NO_ENCRYPTION_2026-12-18.md`.

2026-12-14, read-only. Tags: **[V]** verified in source today, **[D]** documented, **[R]** previously reported, **[U]**
unverified. Paths are relative to `src/SchoolManagement.Web/`.

## 1. Projects and namespaces [V]

| Project | Type | Root namespace |
|---|---|---|
| `src/SchoolManagement.Web` | ASP.NET Core MVC (`Microsoft.NET.Sdk.Web`), net9.0 | `SchoolManagement.Web` |
| `tests/SchoolManagement.Tests` | xUnit, references the web project | `SchoolManagement.Tests` |

| Namespace | Contents |
|---|---|
| `SchoolManagement.Web.Controllers` | 48 controller files (some hold several controllers) |
| `SchoolManagement.Web.Entities` | 31 entity files (`Entities.cs` = Student, SchoolClass, AppSetting…; `Erp.cs`; `StudentAffairs*.cs`; `HealthClinic*.cs`; `FloorAudit.cs`; `FloorMonitoring.cs`; `Incidents.cs`; `Attendance.cs`; `AuditAndArrivals.cs`; …) |
| `SchoolManagement.Web.Data` | `SchoolDbContext` (partials), `Migrations`, `StartupMigrations`, `TestData` |
| `SchoolManagement.Web.Services` (+ `.Accounts`, `.Erp`, `.StudentAffairs`, `.HealthClinic`, `.FloorAudit`, `.FloorManagement`, `.Hr`, `.OrgStructure`, `.Ptc`, `.StaffRecords`, `.StudentPortal`, `.TeachingRoster`, `.Timetables`, `.Pdf`, `.Excel`, `.Import`) | Business services |
| `SchoolManagement.Web.ViewModels`, `Views`, `Common`, `wwwroot` | UI |

## 2. DbContext partials and tables [V `Data/SchoolDbContext*.cs`]

| Partial | DbSets (abridged) |
|---|---|
| `SchoolDbContext.cs` | Classes, **Students**, StudentStatusChanges, StudentTransfers, **StaffMembers**, Teachers, StaffAttendance, Departments, Settings, Duty*, Workload*, **StudentArrivals** (+Corrections), ManagementTasks, TaskAttachments, Timetable*, AcademicYears/Quarters, Belongings*, SchoolCalendar*, **SessionAttendance** (+Corrections), **AttendanceAlerts** (+Events), **Incidents**, **IncidentStudents**, Incident timeline/actions/history, Activities*, **ClassTeachingAssignments** |
| `.Erp.cs` | **ModuleAccessGrants**, **SerialCounters**, **ModuleActivities**, **SensitiveAccessLogs**, StudentRegistrations, **Guardians**, **StudentGuardians**, AdmissionPeriods, **AdmissionApplications**, **StudentDocumentTypes**, **StudentDocuments**, ClearanceDepartments, StudentWithdrawals, WithdrawalClearances, **DismissalRequests**, IssuedCertificates, LegalEvidence, GuardianLegalEvidenceStudents, GuardianDuplicateProposals, StudentDocumentFollowUps, AdmissionAgeRules, **GuardianConsents**, EnrollmentRegister |
| `.FloorAudit.cs` | Floors, **FloorAreas**, FloorAuditItems, FloorInspections(+Responses, Attachments), **StudentMovements**, FloorAuditAccess, FloorAuditLog |
| `.FloorManagement.cs` | **FloorStaffAssignments**, **FloorStaffClasses**, FloorReports(+Events), FloorTickets(+Events) |
| `.FloorMonitoring.cs` | FloorLessonSessions, FloorLessonChecks, **FloorLessonExits**, FloorLessonChanges |
| `.HealthClinic.cs` | HealthBreakGlassSessions, StudentHealthProfiles, HealthConditions, HealthRecordChanges, ClinicFiles |
| `.Hr.cs`, `.OrgStructure.cs`, `.Ptc.cs`, `.PtcFeedback.cs`, `.StaffRecords.cs`, `.TeachingRoster.cs`, `.Accounts.cs` | HR grants/documents/requests; org tiers/units/positions; PTC; staff qualifications/notes/source values/change logs; teaching roster; Identity |

151 `DbSet`s plus Identity tables. 60 migrations. Snapshot `Data/Migrations/SchoolDbContextModelSnapshot.cs`.

## 3. Authoritative entity per concept (do not duplicate)

| Concept | Authoritative entity / service | Notes |
|---|---|---|
| Student | `Student` (`Entities/Entities.cs`) + `IStudentService`, `IStudentStatusService` | Registration extras in `StudentRegistration` (Arabic name, national ID, gender). No archive field; `Status` + `StudentStatusChange` |
| Guardian | `Guardian` + `StudentGuardian` (emergency order, pickup rights/restrictions, custody/guardianship flags) + `GuardianService` | `Student.ParentContactNumber` kept; never create unnamed guardians [D] |
| Staff | `StaffMember` (+ positions in OrgStructure) | One record per person; job title from primary position |
| Class | `SchoolClass` (grade parsed from the name); `ClassTeachingAssignment` for homeroom/co-teachers | |
| Student movement out of class | `StudentMovement` (Floor Audit) + `IStudentMovementService` | Per student, one open movement per student; `ToAreaId` can be a `NurseRoom` facility |
| Anonymous lesson exits | `FloorLessonExit` (Floor Monitoring) | Counts only; destination `Clinic = 1` |
| Early dismissal / pickup | `DismissalRequest` + `IDismissalService` | Channel `Clinic = 4`; free-text `Reason` visible to Student Affairs/gate |
| Incident | `Incident` + `IncidentStudent` + `IIncidentService` | Reference `INC-{year}-{seq}`; Super Admin only when sign-in is on |
| Documents | `StudentDocument` / `StudentDocumentType` (Student Affairs store); `ClinicFile` (clinic store, encrypted) | Health types gated by `IsHealthDocument` |
| School-day attendance | `StudentArrivalRecord` (`ArrivalStatus` Present 1 / Absent 2 only) + `IArrivalService` | No school-day Excused |
| Lesson attendance | `SessionAttendanceRecord` (`SessionAttendanceStatus` … Excused 4) + `ISessionAttendanceService` | |
| Consents | `GuardianConsent` (purposes 1–5 Student Affairs, 6–7 clinic, 8 reserved) | One current answer per student and purpose |
| Read audit | `SensitiveAccessLog` via `ISensitiveAccessLogger` / `ISensitiveAccessBatchLogger` | No second log system |
| Record timeline | `ModuleActivity` via `IModuleActivityLog` | No clinical text |
| Serial numbers | `SerialCounter` via `ISerialNumberService.NextAsync(series, year)` | Series in use: ADM, WD, CERT, ED/TP; clinic plans CV, INJ, MAE, SLC |
| Settings | `AppSetting` key/value via `ISettingsService` | |

## 4. Core relationships (Mermaid)

```mermaid
erDiagram
    Student ||--o| StudentRegistration : "details"
    Student }o--|| SchoolClass : "in"
    Student ||--o{ StudentGuardian : ""
    Guardian ||--o{ StudentGuardian : ""
    Student ||--o{ GuardianConsent : "per purpose"
    Guardian ||--o{ GuardianConsent : "answered by"
    Student ||--o{ DismissalRequest : ""
    Student ||--o{ StudentMovement : "Floor Audit"
    StudentMovement }o--o| FloorArea : "ToArea (NurseRoom)"
    Student ||--o{ StudentArrivalRecord : "school day"
    Student ||--o{ SessionAttendanceRecord : "lesson"
    Incident ||--o{ IncidentStudent : ""
    Student ||--o{ IncidentStudent : ""
    AdmissionApplication ||--o{ StudentDocument : "before enrolment"
    Student ||--o{ StudentDocument : ""
    StudentDocumentType ||--o{ StudentDocument : "IsHealthDocument?"
    Student ||--o| StudentHealthProfile : "PK=StudentId"
    Student ||--o{ HealthCondition : ""
    Student ||--o{ HealthRecordChange : ""
    Student ||--o{ ClinicFile : "exactly one owner"
    AdmissionApplication ||--o{ ClinicFile : "exactly one owner"
    ClinicFile }o--o| StudentDocument : "checklist row"
    Student ||--o{ HealthBreakGlassSession : ""
```

Planned (Phases 1c–1e, **not built**): `ClinicVisit` (→ StudentMovement?, FloorLessonExit?, DismissalRequest?),
`ClinicVitalSign`, `ClinicVisitEvent`, `MedicationAuthorization`, `StandingOrder`, `MedicationAdministration`,
`MedicationErrorReport`, `InjuryReport` (→ ClinicVisit?, Incident?, FloorArea?), `InjuryWitness`,
`SickLeaveCertificate`, `AttendanceExcuse` (Attendance-owned) [D blueprint §4].

## 5. Authorization flow

```mermaid
flowchart TD
    R[Request] --> A{Authentication:Enabled?}
    A -- false / missing --> AN[User = anonymous; ICurrentUser.IsSuperAdmin = true unless 'Working as' cookie]
    A -- true --> SP{SignInPolicy allows account?}
    SP -- no --> SO[Signed out server-side]
    SP -- yes --> FP[Fallback policy: SignInRequired]
    AN --> FP
    FP --> SAF[StaffAccessFilter]
    SAF -->|Super Admin| CTRL[Controller]
    SAF -->|staff: action has StaffAccess rule and evaluator allows| CTRL
    SAF -->|no attribute| DENY[403: Super Admin only]
    CTRL --> SVC[Service method]
    SVC -->|ERP module| MA[IModuleAccess: grants by staff, position, role type; scope; Super Admin = all]
    SVC -->|Health & Clinic| CA[IClinicAccess: Enabled AND RequireAuthentication AND IsVerified; Super Admin = 1, 75, 80 only; staff = whole-school grants]
    SVC -->|HR| HA[IHrAccess]
    SVC -->|Students / Duty Audit / Org| CFG[config-based access: StudentRecords, DutyAudit, OrgStructure sections]
```

Key facts [V]:
- `ICurrentUser.IsVerified` = authenticated cookie; `IsSuperAdmin` = role `SuperAdmin` when authenticated, else "no
  Working-as staff" (`Services/CurrentUser.cs`).
- `StaffAccessRule`: Self 1, FloorTeam 2, DutyAudit 3, OrgStructure 4, StudentRecords 5, Hr 6, StudentAffairs 7,
  HealthClinic 8; 9–11 reserved (`Services/Accounts/StaffAccess.cs`).
- `ErpModule`: SchoolPolicies 1, HealthClinic 2, InventoryAssets 3, StudentAffairs 4, Finance 5 (`Entities/Erp.cs`).
- Clinic controllers: `[ClinicGate]` (verified, no-store/noindex, 403/404 mapping) + `[StaffAccess(HealthClinic)]` +
  `ClinicEnabled` routing constraint; services call `EnsureAsync` again.
- Student Affairs permissions: 1, 10–14, 20–22, 30–37, 40–44, 50–53, 60–64, 70, 80–81, 90, 100–101, 110–112
  (`Services/StudentAffairs/StudentAffairsAccess.cs`).
- Login rate limiting (`RateLimits:Login`), Identity lockout 5 tries / 15 min, password ≥ 12 with complexity
  (`Program.cs` 86–127).

## 6. Request pipeline and startup [V `Program.cs`]

1. Build services (DI, Identity, options, hosted services, rate limiter, antiforgery header `RequestVerificationToken`).
2. `SchoolTime.Current` set; `HealthClinicStartup.Validate` (refuses real data with a development key).
3. Migrate **only** if `Database:MigrateOnStartup` is true.
4. Load the duty catalogue; run a CLI command and exit if one was given.
5. Middleware: forwarded headers (only with `ForwardedHeaders:KnownProxies`) → exception handler + HSTS (non-Development) →
   status pages → HTTPS redirect → routing → rate limiter → authentication → sign-in policy middleware → authorization →
   static assets (anonymous) → MVC default route.

Hosted services: `AttendanceAlertSweep`, `ArrivalFinalizer` (`Attendance:AutoFinalize`), `StaffAttendanceFinalizer`
(`StaffAttendance:AutoFinalize`, cutoff 09:30).

CLI commands (`dotnet run -- <name>`): test data, `seed-org-structure` (**never on live**), teaching roster,
`seed-floor-management`, official staff (`reconcile-official-staff`, **never on live**), official timetable,
`provision-accounts` (+recovery), student account provisioning, `import-staff-sources`, `correct-staff-qualifications`,
`reconcile-staff-records`, `auto-resolve-staff-sources`.

## 7. Shared infrastructure

| Concern | Implementation |
|---|---|
| Time | `ISchoolTimeService` (Africa/Cairo); test-only `FileDemoClock` in Development |
| Files | `DiskTaskFileStore` pattern under `Storage:*` roots outside `wwwroot` (`StudentDocuments`, `StaffDocuments`, `StudentPhotos`, `ClinicFiles` (encrypted), credential exports) |
| PDF | `Services/Pdf/*` (QuestPDF; Arabic fonts; RTL lesson: Latin values in a left-to-right box) |
| Excel | `IExcelExportService` (ClosedXML) |
| Caching | `IMemoryCache` (settings and others); clinic `HealthNoticeInteractions` singleton (in-memory) |
| Logging/audit | `ILogger`; `ModuleActivities`; `SensitiveAccessLogs`; staff change capture into `StaffChangeLogs`; per-domain history tables |
| Notifications | **None** (SMTP sender class exists for account e-mail; no SMS/push) [D] |
| Data Protection | Default (no `AddDataProtection`); used by cookies, antiforgery, PTC tokens |

## 8. Health & Clinic integration points

(Updated 2026-12-14: Phases 1c–1e built in source and verified on the test database; nothing on live.)

```mermaid
flowchart LR
    subgraph Clinic[Health & Clinic]
        HP[Profiles / conditions]:::built
        NC[Staff notices]:::built
        CF[Clinic files]:::built
        CV[Visits]:::built
        MED[Medication / MAR]:::built
        INJ[Injury reports]:::built
        SL[Sick leave]:::built
        EC[Emergency card PDF]:::built
    end
    GC[(GuardianConsents 4 / 6 / 7)] --> HP
    GC --> NC
    GC --> EC
    SG[(StudentGuardians: emergency contacts)] --> EC
    SG --> CV
    NC --> V1[Lesson register / Daily attendance / Class Details / Floor Audit movement table / Profile header]
    SD[(StudentDocuments + IsHealthDocument)] --> CF
    ADM[AdmissionService.EnrollAsync] -->|MoveFromApplicationAsync in same tx| CF
    SM[(StudentMovements to NurseRoom)] -->|On the way; ConfirmReturnFromClinicAsync D5| CV
    FLE[(FloorLessonExits Clinic counts)] -->|Unidentified exits D6, read only| CV
    CV -->|CreateFromClinicAsync D4, same tx| DR[(DismissalRequests)]
    INJ -->|reference INC-yyyy-nnnn D7| INC[(Incidents / IncidentStudents)]
    SL -->|accepted| AE[(AttendanceExcuse D3, Attendance-owned)]
    AE --> ALR[AttendanceAlertService re-sync]
    CV -->|presence times only| LR[Lesson register chip / Floor Audit movement table]
    INJ -->|INJ number only| INCV[Incident page line]
    classDef built fill:#d6f5d6,stroke:#2b7a2b;
    classDef todo fill:#fde2e2,stroke:#a33;
```

New methods the integration needs in other modules (none exists yet [V]):
- `IDismissalService.CreateFromClinicAsync(...)`: joins the caller's transaction; today `CreateAsync` opens its own at
  `DismissalService.cs` 209.
- `IStudentMovementService.ConfirmReturnFromClinicAsync(movementId, visitId)`: server time, clinic permission, no Floor
  Audit role; the existing `ReturnAsync(id, string? time)` needs `CanRecordMovements`.
- An `AttendanceExcuse` service, with alert re-sync and "Absent (excused – medical)" labels in attendance, Student
  Affairs and Student Portal readers.
- A read-only "injury report linked" indicator on the incident page.
