# THRYD (SchoolManagement) — Project Handover Audit

> **Superseded in part (18 Dec 2026):** Health & Clinic no longer uses field or file encryption, key rings, certificates, `RealDataApproved`, `SyntheticDataOnly` or a records lock; clinic records are stored like every other module's and reached through sign-in, permissions, consent and the access log. Current record: `docs/erp/HEALTH_CLINIC_NO_ENCRYPTION_2026-12-18.md`.

**Audit date:** 2026-12-09 · **Scope:** read-only investigation (no code, data, tests, git or deployment changes)
**Repository:** `E:\noo\SchoolManagement` · **Branch:** `main` @ `42e59cb` (= `origin/main`, pushed)

> **Status update, 2026-12-15 (Health & Clinic).**
> - **Live migrations: 62.** `HealthClinicPhase1aFoundation`, `…1bRecords`, `…1cVisits` and `…1dCare` were applied on 2026-12-15 at 00:53, after a rehearsal and a rollback rehearsal on restored copies. Existing data is unchanged and the 16 new tables are empty.
> - **Health & Clinic is a live School Administration module** (`/clinic`), with clinical records **locked** (`RealDataApproved=false`). Real medical data is blocked by gates G1–G15.
> - **Backups:** the latest verified backup is `SchoolManagementDb_PostHealthClinicLive_20261215_005416.bak`; the pre-migration one is `…PreHealthClinicLive_20261215_005223.bak`.
> - **Tests:** 1,109/1,109 pass.
> - Records:
>   - `docs/erp/HEALTH_CLINIC_PRODUCTION_ROLLOUT_2026-12-15.md` (including recovery);
>   - `docs/erp/HEALTH_CLINIC_PRODUCTION_READINESS_CHECKLIST.md` (owner, legal and security actions).
>
> **Status update, 2026-12-13.** This audit is a snapshot of 2026-12-09 and is kept as the record of that day. These facts have changed since:
> - **Automatic migrations are off.** `Database:MigrateOnStartup` is `false` in `appsettings.json`, and a missing setting defaults to false (`Data/StartupMigrations.cs`). Migrations are applied only with the owner's approval, after a rehearsal (see `CLAUDE.md`). This resolves V1 and next step 1.
> - **Migrations:** 58. Since this audit: `StudentAffairsFoundation` (applied by a normal start on 2026-12-12), `StudentAffairsGuardianship` (2026-12-13 06:33) and `StudentAffairsP1Compliance` (2026-12-13 19:06). All are applied to live.
> - **Student Affairs module** (ERP expansion, branch `feature/erp-expansion`): see `docs/erp/`, mainly `STUDENT_AFFAIRS_COMPLETION_2026-12-13.md` and `STUDENT_AFFAIRS_P1_COMPLIANCE_2026-12-13.md`. Migration SQL for review is in `docs/erp/sql/`.
> - **Tests:** 994/994 pass. The 11 failures listed in §8 no longer occur. Run the suite with `THRYD_TEST_DB=SchoolManagementDb_TestsErp`, because the orphaned `SchoolManagementDb_Tests.mdf` (V3) is still in the DATA folder.
> - **Backups:** the latest verified copy-only backup is `SchoolManagementDb_PostP1Live_20261213_190712.bak` (instance `Backup` folder).
> - **Rehearsal databases:** the 10 older rehearsal and preview databases in §4 were dropped on 2026-12-13. The current rehearsal and verification copies are named `SchoolManagementDb_Rehearsal_*` and `SchoolManagementDb_Verify_*`.
> - The empty `.github/workflows` folder (V7) was removed on 2026-12-13. There is still no CI or deployment configuration.

Evidence legend: file paths are relative to `src/SchoolManagement.Web/` unless stated. **[DB]** = verified by a read-only `SELECT` against the live database on 2026-12-09. **[MEM]** = taken from the previous sessions' notes in `C:\Users\user\.claude\projects\E--noo-SchoolManagement\memory\` and *not* re-verified here (where re-verified, it says so).

---

## 1. Project overview

THRYD is an internal **school operations and management system** for one school (Royal Kings, Cairo; login domain `royalkings.com`, time zone `Africa/Cairo` — `appsettings.json`). It is a server-rendered ASP.NET Core MVC app that covers staff, students, classes, attendance, timetables, the school calendar, duties, floor management/monitoring/audit, tasks, HR documents/requests, parent-teacher conferences (PTC), a discipline policy page, and staff and student portals.

Scale of the live data [DB]: **123 staff (120 active)**, **420 students**, **25 classes**, **519 Identity accounts** (420 students + 98 staff + 1 Super Admin), **60 staff qualifications**, **387 staff change-log rows**, **17 staff notes**.

There is **no README, CLAUDE.md or AGENTS.md** in the repo (before this audit). Project knowledge lived in the previous Claude sessions' memory folder and in `C:\Users\user\Desktop\Drafts\` reports.

## 2. Technical architecture

| Item | Value | Evidence |
|---|---|---|
| Solution | `SchoolManagement.sln` → 2 projects | root |
| Web app | `src/SchoolManagement.Web` (`Microsoft.NET.Sdk.Web`), **net9.0**, nullable on | `SchoolManagement.Web.csproj` |
| Tests | `tests/SchoolManagement.Tests` — xUnit 2.9, `Mvc.Testing`, PdfPig; 92 `.cs` files, ~585 `[Fact]/[Theory]` | `SchoolManagement.Tests.csproj` |
| Packages | EF Core SqlServer 9.0.20, Identity.EFCore 9.0.20, ClosedXML 0.104.2 (Excel), QuestPDF 2026.9.1 (PDF) | csproj |
| Database | SQL Server 2022 Developer on `.` (local default instance), DB **`SchoolManagementDb`**, Windows auth (`Trusted_Connection`); no password in config | `appsettings.json` |
| Data layer | Single `SchoolDbContext` split into partials (`Data/SchoolDbContext.*.cs`: Accounts, FloorAudit, FloorManagement, FloorMonitoring, Hr, OrgStructure, …), 55 migrations in `Data/Migrations` | `Data/` |
| Pattern | Controllers → interface-based scoped services (`Services/**`, ~153 files) → EF Core. No repository layer. View models in `ViewModels/`; entities in `Entities/` | `Program.cs` L63–192 |
| Auth | ASP.NET Core Identity (`AppUser`), cookie `thryd.auth`, login `/account/login`, fallback policy = authenticated, custom `SignInRequiredHandler`, claims factory `ThrydClaimsFactory`, login rate limiter | `Program.cs` L103–148 |
| Background services | `AttendanceAlertSweep`, `ArrivalFinalizer` (student auto-absence), `StaffAttendanceFinalizer` (cutoff `09:30`) | `Program.cs` ~L224–235 |
| CLI commands | `Program.cs` dispatches `dotnet run -- <cmd>`: test-data, `seed-org-structure`, teaching roster, `seed-floor-management`, official staff, official timetable, `provision-accounts` (+recovery), `provision-student-accounts`, `import-staff-sources`, `correct-staff-qualifications`, `reconcile-staff-records`, `auto-resolve-staff-sources` | `Program.cs` L16–39, L277–355 |
| Frontend | Razor views (~420 files), plain CSS (25 sheets in `wwwroot/css`), vanilla JS + jQuery/validation (`wwwroot/js`, 26 files). No Bootstrap, no chart library (charts are server-rendered SVG partials) | `Views/Shared/_Layout.cshtml` L119–134, 314–320 |
| PDF fonts | Embedded Manrope + Noto Sans Arabic (`Resources/Fonts`) | csproj |
| File storage | `App_Data/` (git-ignored): `student-photos`, `staff-documents`, `task-attachments`, `secure-exports` (student credentials workbook) | `App_Data/` |
| Hosting | Only `launchSettings.json` (http 5014 / https 7255). **No deployment config** (no Dockerfile, publish profile, or CI workflow — `.github/workflows` is empty) | NEEDS VERIFICATION for any production host |

### ⚠️ Critical startup behaviour (as of 2026-12-09; **resolved 2026-12-13**: automatic migrations are now off by default, see the status update above)
`Database:MigrateOnStartup` is **`true`** (`appsettings.json`; `Program.cs` L263–267). **Any normal start of the app applies pending migrations to the live `SchoolManagementDb`.** Currently there are no pending migrations (55 in code, 55 applied [DB]), but any new migration will go live the next time someone presses F5. To run safely: `--Database:MigrateOnStartup=false` [MEM, code-verified default].

## 3. Module-by-module status

Status legend: COMPLETE · PARTIALLY COMPLETE · IN PROGRESS · NOT STARTED · NEEDS VERIFICATION · BLOCKED. "Complete" means implemented, committed and wired up; no module was run in a browser during this audit.

| Module | Purpose | Main files | Status | Notes / gaps |
|---|---|---|---|---|
| **Dashboard** | Home overview, capacity & coverage | `HomeController`, `DashboardService` | COMPLETE | Tests `DashboardCapacityTests`, `DashboardCoverageTests` |
| **Accounts & sign-in** | One role-neutral login for Super Admin, staff, students; landing decided server-side (Super Admin → `/`, staff → `/me`, student → `/student`) | `AccountController`, `Services/Accounts/*`, `Views/Account/Login.cshtml`, `css/login-portal.css` | COMPLETE | `Authentication:Enabled=true`, `SuperAdminOnly=false`, `StudentPortalEnabled=true` (`appsettings.json`). No SMTP → no password reset; staff get least-privilege (only `/me`, `/ptc/my` + explicit grants) [MEM] |
| **Staff directory & hubs** | Staff list, Teachers, Management, Departments, landing hubs | `StaffController`, `TeachersController`, `ManagementController`, `DepartmentsController`, `Views/Staff/Hub.cshtml` | COMPLETE | 11 pre-existing failing tests touch StaffDirectory/StaffManagement (§8) |
| **Staff profile (unified, 9 tabs)** | `/staff/{id}/<tab>`: overview, personal, employment, qualifications, organization, documents, tasks, duties, notes (Super Admin) | `StaffProfileController`, `Views/StaffProfile/*`, `css/staff-profile.css` | COMPLETE (with small copy gaps) | Source tab removed from nav but `/staff/{id}/source` + `SourceReview` still reachable for Super Admin [MEM]. Old `Views/Staff/Profile.cshtml` and `Views/Management/Profile.cshtml` left unused [MEM] |
| **Staff Records workspace** | `/staff/records` (Super Admin): current/new employees, details, history, note editor, qualification editor | `StaffRecordsController`, `Services/StaffRecords/StaffRecordsWorkspace.cs`, `Views/StaffRecords/*`, `css/staff-records.css` | COMPLETE | Review queue now empty by design (§6) |
| **Staff import & reconciliation** | Workbook import, qualification correction, auto-resolve | `Services/StaffRecords/*` (8 files, 3,317 lines) | COMPLETE (data gaps remain) | See §6 |
| **Staff attendance** | Daily staff attendance, auto-finalize at 09:30 | `StaffAttendanceController`, `StaffAttendanceService`, `StaffAttendanceFinalizer` | COMPLETE | — |
| **Org structure** | Positions, primary position drives job title | `OrgStructureController`, `Services/OrgStructure/*` | COMPLETE — **dangerous import** | `seed-org-structure` and the Org page's Import (`POST /org/import`) create ~35 duplicate staff — never run on the real DB [MEM]. Job titles are overwritten from the primary org position on every org change (`OrgStructureService.SyncJobTitleAsync`) |
| **Students** | List, register PDF/Excel, form, import/export | `StudentsController`, `StudentService`, PDF services | COMPLETE | No gender/guardian-name/archive fields — don't invent [MEM] |
| **Student profile (7 tabs)** | Overview, personal, academic, guardian, attendance, discipline, transfers + disk photos | `Views/Students/*`, `_StudentHeader`, `StudentProfileService`, `css/student-profile.css` (`.stu` scope) | COMPLETE (3rd redesign, committed in `42e59cb`) | Known: top bar overflows ~20–60px at ~768px on long titles [MEM, not re-verified]. Photos are files, **not in SQL backups** |
| **Student Portal** | `/student` portal; 420 accounts provisioned | `StudentPortalController`, `Services/StudentPortal/*`, `StudentAccountsController` | COMPLETE | Credentials workbook in `App_Data/secure-exports/` (git-ignored, Super Admin download) |
| **Student attendance / Arrivals** | Daily, session attendance, auto-absence | `AttendanceController`, `ArrivalsController`, `ArrivalFinalizer` | COMPLETE; overview redesigned 2026-12-09 | `Views/Attendance/Index.cshtml`, `Views/Arrivals/Index.cshtml` changed in `42e59cb` |
| **Behaviour / Incidents** | Incident reports, drafts | `BehaviourController`, `Views/Behaviour/*` | COMPLETE | Incidents visible only when sign-in is off or viewer is Super Admin [MEM] |
| **Belongings (personal + academic)** | Daily/lesson checks; academic = exceptions only | `BelongingsController`, `css/belongings.css`, `css/academic-belongings.css` | COMPLETE | Book/Copy Book/Homework compliant by default [MEM] |
| **Classes** | Stage tabs, grade board, add class, roster report, Excel | `ClassesController`, `Views/Classes/*`, `ViewModels/ClassesUiViewModels.cs`, `css/classes.css` | COMPLETE (redesign committed in `42e59cb`) | Test-locked markup hooks (see §7) |
| **Timetables** | Official PDF timetable (875 lessons, no teachers), uploads, categories | `TimetableController`, `TimetablesController`, `TimetableUploadController`, `Services/Timetables/**` | PARTIALLY COMPLETE | Official timetable has **no teacher assignments**; this blocks PTC subject→teacher resolution and lesson-clash rules [MEM]. 3 timetable tests fail (§8) |
| **School / Academic Calendar** | Printed calendar, PDF | `AcademicCalendarController`, `css/school-calendar.css` | COMPLETE | Two kinds of quarter dates: printed (approved) vs 8-week seeder values [MEM] |
| **PTC (Phases 1–7)** | Events, parent booking portal, scheduling, live ops, coverage, feedback, reports | `PtcController`, `PtcPortalController`, `PtcTeacherController`, `PtcFeedbackController`, `PtcReportsController` | PARTIALLY COMPLETE / BLOCKED in practice | Code complete through Phase 7 [MEM]; usable bookings depend on timetable teachers and parent phone numbers (no Parent entity) |
| **Duties & Duty Audit** | Duty schedules, coverage, audit | `DutiesController`, `DutyService`, `DutyBoardService` | COMPLETE | — |
| **Floor Management / Monitoring / Audit** | Floors, posts, monitoring workflow with edit/cancel audit, floor audit | `FloorManagementController`, `FloorMonitoringController`, `FloorAuditController` | COMPLETE | 1 FloorAudit test fails (§8); Nour Tarek left Not Assigned by decision [MEM] |
| **Tasks / Management tasks** | Global & department tasks with attachments | `TasksController`, `ManagementTasksController`, `DiskTaskFileStore` | COMPLETE | 1 GlobalTasks test fails (§8) |
| **Workload** | Teacher workload | `WorkloadController`, `WorkloadService` | COMPLETE | — |
| **HR** | `/hr` = 7 cards; Overview dashboard; Documents Center (9 categories), Requests, Work Plans, Reports, Permissions | `HrController`, `HrControllers.cs`, `Services/Hr/*`, `css/hr.css`, `css/hr-overview.css` | PARTIALLY COMPLETE | No leave/payroll by decision. **Open school decisions:** who gets HR grants (none granted by default), required categories, request types [MEM] |
| **Discipline Policy** | Read-only policy page (Decree 150) | `DisciplinePolicyController`, `css/discipline-policy.css` | PARTIALLY COMPLETE | Pages 1–8, 13, 19+ of the decree were never provided [MEM] |
| **PE, Activities, Me, Operator, Settings, Import/Export** | Smaller modules | respective controllers | NEEDS VERIFICATION | Not inspected in depth in this audit |

## 4. Database and migrations

- **Live DB:** `SchoolManagementDb` on `.` (SQL Server 2022 Developer). Connection: Windows integrated auth, no secrets in config.
- **Migrations:** 55 in `Data/Migrations` (first 2026-11-1x … last `20261208091913_StaffRecordsWorkspace`). **All 55 are applied** [DB: `__EFMigrationsHistory` count = 55, top = `20261208091913_StaffRecordsWorkspace`]. No pending migrations.
- **Recent schema changes:** `20261204122526_HrNineDocumentCategories` (fixed 9 document type ids + check constraint), `20261206181137_StudentPortalFoundation`, `20261207092741_StaffProfileRecords` (StaffMembers.DateOfBirth; StaffQualifications, StaffNotes, StaffSourceValues, StaffChangeLogs), `20261208091913_StaffRecordsWorkspace`.
- **Change capture:** staff edits are written to `StaffChangeLogs` automatically by `SchoolDbContext.StaffRecords` [MEM; table has 387 rows DB].
- **Other databases on the server** [DB]: `_Demo`, `_FloorAuditPreview`, `_FloorWorkflowDemo`, `_HrPreview`, `_PortalRehearsal`, `_ProfilePreview`, `_QualRehearsal`, `_RecordsRehearsal`, `_SeedRehearsal`, `_StaffRehearsal`, `_TestsRun`, `_WorkflowPreview` — rehearsal/preview copies. **Never confuse them with the live DB.** Their cleanup awaits the owner's approval [MEM].
- **Backups:** latest verified full backup `C:\Users\user\Desktop\SchoolManagementDb_FullBackup_20261209_123847.bak` (taken before the last commit) [MEM]. SQL Server cannot write to the Desktop — stage in the instance `Backup` folder [MEM]. Uploaded files under `App_Data/` are **not** in `.bak` files.

## 5. Recent changes and redesign history

### Git timeline (all committed, author Abdalla)
| Commit | Date | Content |
|---|---|---|
| `42e59cb` | 2026-12-09 12:50 | **"Redesign application UI and update pages"** — new `css/thryd-system.css` (+325), `classes.css` (+281), `student-profile.css` rewrite, Classes views/partials/view models, Student profile tab views, Attendance & Arrivals overview, `Views/Staff/Hub.cshtml`, `_Layout.cshtml` (+2 lines: system sheet link) |
| `f5a6af2` | 2026-12-08 14:41 | Huge commit (578 files, +49k lines): staff profile (9 tabs), Staff Records workspace, staff import/reconcile/auto-resolve, HR phase 2, Student Portal, unified login, student profile |
| `9041cbb`, `c8854fb`, `d499f23` | 12-03…12-05 | Student register PDF redesign, student profile |
| `cc40833`, `b5f1412`, `597000c` | 12-02 | Timetable categories, official PDF timetable, floor monitoring workflow |
| `3b80f54` | 11-27 | PTC system, parent portal, account management |
| earlier | 11-11…11-24 | Initial system, attendance/incidents/timetable, floor management, org structure |

Note: previous-session memory notes describe several of these as "not committed"; that is **out of date** — they were committed in `f5a6af2`/`42e59cb`.

### THRYD design-system redesign (state verified in code)
- **Shared layer:** `wwwroot/css/thryd-system.css` is linked **last** in `_Layout.cshtml` (L133–134), after every module sheet, so it overrides at equal specificity. It restyles shared classes only (no markup dependency): `.hub > .hub-card` landing cards, summary/sa/ops tiles (label above value via CSS `order`), `.segmented` tabs, card heads, day bars, `ses-card` class cards [file + MEM].
- **Older shared sheets still loaded:** `app.css` (88 KB), `operations.css` (106 KB), `staff.css` (106 KB), `thryd-ui.css` — the system layer sits on top of them; there is no single token source. Expect cascade conflicts when restyling.
- **References:** `E:\noo\ref` (8 images) and `E:\noo\ptofile Ref` (9 images) — screenshot references only.

| Area | Redesign state |
|---|---|
| Landing/hub pages (shared `Views/Staff/Hub.cshtml`, used by Staff, Students, Management, Duties, Behaviour, Belongings controllers) | **Fully redesigned** (markup + system CSS) |
| Classes (Index, Stage, Groups, All) | **Fully redesigned** (own `classes.css`, new partials) |
| Student profile (7 tabs) | **Fully redesigned** (3rd iteration, `.stu` scope) |
| Student Attendance Overview (`Views/Attendance/Index.cshtml`) | **Restructured** (day bar first, Sections, Day summary) |
| School Attendance / Arrivals (`Views/Arrivals/Index.cshtml`) | **Restructured** (tabs + class selector on one `.sa-controls` row) |
| Staff profile (9 tabs) | Redesigned 2026-12-07 in `staff-profile.css` (container queries); **not touched by the 12-09 system pass** beyond shared classes |
| HR | Own redesign (12-03/04, `hr.css`); `.hr-card` aligned with hub cards |
| Login | Own redesign (`login-portal.css`) |
| All other modules (PTC, Floor*, Duties detail pages, Timetables, Tasks, Settings, Import/Export, Workload, PE…) | **Shared styling only** (inherit tiles/tabs/card heads from `thryd-system.css`) — NEEDS VERIFICATION visually |
| Navigation/sidebar (`_Layout.cshtml`) | Not redesigned in the last pass (only the stylesheet link added) |

## 6. Staff import and data reconciliation status

### Pipeline (code-verified)
1. `import-staff-sources --folder E:\noo\staff --preview x.xlsx [--apply]` — `StaffSourceImporter.cs`: stores **every workbook cell** as a `StaffSourceValue` (workbook, sheet, row, column, header, raw value, match evidence). Matches people only; never creates or merges staff. Running `--apply` also runs the auto-resolver [MEM].
2. `correct-staff-qualifications` — `StaffQualificationCorrector.cs` + `QualificationReadings.cs` (checked wording map): English title, `OriginalText` keeps the Arabic/typed text.
3. `reconcile-staff-records` — `StaffRecordsReconciler.cs`.
4. `auto-resolve-staff-sources [--apply]` — `StaffSourceAutoResolver.cs`: **no manual review queue** (owner decision 2026-12-08). Rules in the class doc comment (L9–21): Staff List Sheet1 beats the hiring report; same-rank disagreement keeps the THRYD value; typed dates dd/MM/yyyy; Excel date cells as stored; replaced phone moves to the second phone; every outcome gets a reason in the change history. Without `--apply` = rolled-back transaction (exact preview).

### Requirement checks
| Requirement | Status | Evidence |
|---|---|---|
| Imported data applied automatically, nothing left pending | **COMPLETE** | [DB] `Conflict` (8) and `NeedsVerification` (8) source values all have `ReviewedAt` set → 0 open. Qualifications page's "awaits review" callout only shows when `OpenQualificationReviews > 0` |
| `9/11/2026` = 9 Nov 2026 | **COMPLETE** for typed text | `StaffSourceImporter.ReadDate` (L397–413): typed text is day-first, never ambiguous; `StaffSourceAutoResolver.ParseDate` (L290–301) same; regex `^(\d{1,2})[/|](\d{1,2})[/|](\d{4})$` |
| Excel serial dates | Read **as stored** (the cell's real date value) | `ReadDate` uses `excel.Day/Month/Year`; flagged ambiguous only when day≤12, month≤12, day≠month |
| Clean qualification display | **COMPLETE** | `Views/StaffProfile/Qualifications.cshtml` L31–48: list shows only `q.Title` + edit/remove; no workbook/row/source labels |
| Original wording on open | **COMPLETE** | Title links to `/qualifications/{id}/edit` modal; `QualificationForm.cshtml` L28–40 shows "Original wording" (editable textarea when `EditOriginal`, otherwise read-only `<bdi dir=auto>`) |
| Original wording editable where permitted | **COMPLETE** | Profile form (above) + Staff Records `QualificationEditor.cshtml` (Arabic textarea `dir=rtl`, extracted text kept read-only as evidence) |
| Arabic/English handling | **COMPLETE** | `dir="auto"`/`dir="rtl" lang="ar"` on titles and inputs; [DB] all 60 qualifications have `OriginalText` |

### Why contract start dates still show "Not recorded" — **root cause verified: missing source data, not a parsing/display bug**
- [DB] 73 of 120 active staff have `ContractStartDate IS NULL`.
- [DB] **0** of those 73 have any start-date `StaffSourceValue` matched to them.
- [DB] 68 of the 73 *are* in the source workbooks, but their **Staff List column F ("start date ") is empty** — the Staff List supplied only 14 start-date cells; the hiring report supplied 50 (+11 in its older copy). 5 of the 73 appear in no workbook at all.
- Display path is correct: `Views/StaffProfile/Employment.cshtml` L23 and `Overview.cshtml` L129 render `StudentFacts.NotRecorded` only when `ContractStart` is null.
- Unapplied start dates [DB]: 3 retained for conflict, 3 retained as informational (older/other value already applied), 12 unmatched rows (people not in THRYD / not on the Staff List roster, e.g. Gehan Ashraf Farouk, Salma Ali Abdelmongy, Hajer Medjekh), 8 duplicates.
- **Data-quality risk (verified):** [DB] 9 active staff have start dates `2026-02-08` (6), `2026-01-08` (2), `2026-10-08` (1). These came from hiring-report **Excel date cells** applied as stored; where the Staff List also had a date it said 2 Aug, so these are probably day/month swaps made when the cell was typed (8 Feb ↔ 2 Aug). They were flagged to the owner but **not corrected** [MEM]. Consistent with the owner's "fix on request" rule.

### Other staff-data facts
- Identity decisions: #129 ≠ #232 (different Ashrafs); #230 and #203 Nada not merged; Nany rows and 6 hiring-report-only people are **not staff** (unmatched source values only) [MEM].
- Phone rule: a number is never shared between two staff (`StaffSourceAutoResolver.Blocker`).
- Applied-but-awaiting-owner-confirmation items: terminology title changes (Sara Hossam, Aliaa/Heba Ibrahim, Zainab, Menna), 17 English note renderings written by Claude, contract "Done" ×28 [MEM].

## 7. Important business rules (verified in code where cited)

1. **One record per real person.** Importers match, never create or merge staff (`StaffSourceAutoResolver` doc L13).
2. **Source values are never changed or deleted**; every applied value has a reason in `StaffChangeLogs`.
3. **Staff job title comes from the primary org position** and is overwritten on org changes; Sheet1 of `E:\noo\Staff List.xlsx` is the authoritative roster/title source [MEM].
4. **Never run** `seed-org-structure`, the Org page Import button, or `reconcile-official-staff` on the live DB [MEM].
5. **Empty is better than wrong:** missing values display "Not recorded"; nothing is invented (`Views/StaffProfile/Overview.cshtml` L4 comment).
6. **Qualification status is never auto-Verified** — needs a document or written reference [MEM].
7. **Sign-in:** unified login; staff least privilege; incidents only for Super Admin [MEM + config].
8. **HR document categories are exactly 9 fixed ids** (check constraint `CK_StaffDocumentTypes_Approved`), no payroll/leave/calendar by owner decision [MEM].
9. **Academic belongings are exceptions-only**; never touch Personal Belongings when working on Academic [MEM].
10. **Student data:** no student archive field — ask before removals; `Students.ListNumber` = name-list number [MEM].
11. **Test-locked markup hooks** (do not change when restyling): `class="hub-card "` counts, `<span class="hub-card__title">`, `class="hub hub--large "`, `page-head__actions` without nested divs, tile value-before-label order, Classes `class-card__code`/`stage-block__actions`/`class-downloads` structure [MEM].
12. **Database work:** read-only unless asked; back up first; run commands with `--Database:MigrateOnStartup=false`.

## 8. Known issues and incomplete work

### Verified
| # | Issue | Evidence |
|---|---|---|
| V1 | **`MigrateOnStartup=true`** — starting the app migrates the live DB (**resolved 2026-12-13**) | `appsettings.json`; `Program.cs` L263 |
| V2 | **Build output and IDE state are tracked in git**: 1,542 `bin/`/`obj/` files and 17 `.vs/` files; `.gitignore` only ignores `*.bak` and `Backups_*/`. Every commit carries DLL/PDB churn; `.vs/.suo` is the only "modified" file now | `git ls-files`, `.gitignore` |
| V3 | **Test database blocked:** orphaned `SchoolManagementDb_Tests.mdf` (dated 2026-12-08 12:07) still sits in the SQL `DATA` folder, while the committed `DbFixture.cs` L21–22 points at `SchoolManagementDb_Tests` → the suite fails in the fixture until an admin deletes the file. A workaround DB `SchoolManagementDb_TestsRun` exists (last written 2026-12-09 12:29) | DATA folder listing, `DbFixture.cs` |
| V4 | 73/120 active staff lack a contract start date — source workbooks don't contain them | §6 [DB] |
| V5 | 9 suspected day/month-swapped contract start dates (Feb/Jan/Oct 8) | §6 [DB] |
| V6 | Stale copy on the Qualifications tab: empty state says "record a value from the source workbooks **below**", callout says "Decide **below**", but the page no longer renders anything below (source list moved off-nav) | `Views/StaffProfile/Qualifications.cshtml` L22, L26 |
| V7 | No deployment/CI configuration; `.github/workflows` is empty | repo |
| V8 | No project README/CLAUDE.md before this audit | repo |
| V9 | 12 rehearsal/preview databases on the server | [DB] `sys.databases` |

### From previous sessions (NEEDS VERIFICATION — tests were not run in this audit)
- **11 pre-existing failing tests** (since before HR; **none fail as of 2026-12-13**, 994/994): FloorAudit, OrgStructure tiers, StaffDirectory ×2, StaffDirectoryExport, GlobalTasks, StaffManagement timetable, TeachingRoster, TimetableCenter ×2, TimetableTests slots [MEM].
- `dotnet build` fails with MSB4062 when VS Code Dev Kit env vars are set; workaround: `env -u CustomAfterMicrosoftCommonTargets -u CustomAfterMicrosoftCommonCrossTargetingTargets -u EnableProjectDataOnBuild dotnet build` [MEM].
- Razor runtime compilation is off → view edits need a rebuild [MEM].
- Remote-validated Edit modals (Students, Teachers) post natively under automation and land on the list after save [MEM].
- Top-bar overflow ~20–60px at ~768px on long titles [MEM].
- HR quirk: "Export HR reports" works only together with "View HR reports"; its own scope is ignored [MEM].
- Open roster rows without Sheet1 evidence (rows 31, 38/53, 43/59, 42, 52) [MEM].
- Unused views `Views/Staff/Profile.cshtml`, `Views/Management/Profile.cshtml` [MEM].
- Previous-session C: drive cleanup items awaiting approval (hiberfil, rehearsal DBs) [MEM].

### Suspected
- CSS cascade: four large legacy sheets (`app.css`, `operations.css`, `staff.css`, `thryd-ui.css`, ~320 KB total) plus `thryd-system.css` overrides — likely dead/duplicated rules; risk of regressions when restyling.
- `Program.cs` builds a 12-way boolean to decide whether to pass `args` to the host builder (L39): adding a command without updating it would let the command's args reach configuration.

## 9. Git working tree status (at audit time)

```
branch main @ 42e59cb  (main == origin/main; nothing unpushed)
 M .vs/SchoolManagement/v17/.suo      ← Visual Studio state only
!! Backups/                           ← ignored (local DB backup folders)
!! src/SchoolManagement.Web/App_Data/secure-exports/   ← ignored (credentials workbook)
```
No stashes, no other branches, no source file newer than the last commit. **There is no unfinished, uncommitted code.**

## 10. Important files

| File | Responsibility |
|---|---|
| `Program.cs` | DI, Identity, auth middleware, rate limiting, hosted services, **migrate-on-start**, CLI command dispatch |
| `appsettings.json` | Connection, auth switches, student portal, staff attendance cutoff, access lists |
| `Data/SchoolDbContext*.cs` | EF model (partials per domain); staff change capture |
| `Entities/StaffRecords.cs` | `StaffSourceValue`, `StaffSourceField`, `StaffSourceStatus`, qualifications, notes, change logs |
| `Services/StaffRecords/StaffSourceImporter.cs` | Workbook → source values; date reading |
| `Services/StaffRecords/StaffSourceAutoResolver.cs` | Automatic application rules |
| `Services/StaffRecords/StaffRecordsService.cs` / `StaffRecordsWorkspace.cs` | Profile data + `/staff/records` workspace |
| `Services/StaffRecords/QualificationReadings.cs` | Checked Arabic→English qualification wording map |
| `Controllers/StaffProfileController.cs` + `Views/StaffProfile/*` | 9-tab staff profile |
| `Views/Shared/_Layout.cshtml` | Shell, sidebar, stylesheet order |
| `wwwroot/css/thryd-system.css` | System-wide design layer (loaded last) |
| `Views/Staff/Hub.cshtml` | Shared landing-page template |
| `tests/SchoolManagement.Tests/DbFixture.cs` | Test DB (`SchoolManagementDb_Tests`) setup |
| `C:\Users\user\Desktop\Drafts\` | Previous discovery/implementation reports, auto-reconciliation log, credentials workbook (owner-only) |

## 11. Exact current stopping point

- The last work session ended on **2026-12-09 ~12:50**: a verified full DB backup was taken at 12:38, the test suite ran against `SchoolManagementDb_TestsRun` around 12:29, and the **system-wide UI redesign (thryd-system.css + Classes + Student profile + Attendance/Arrivals overviews + hub template) was committed as `42e59cb` and pushed.**
- The working tree is clean (only `.vs/.suo`), the live DB has all migrations applied, and the staff review queue is empty.
- No half-finished feature exists in code. The open threads are **owner decisions and data gaps**, not code: missing contract start dates (source data), suspected swapped dates, HR grants/required categories, roster rows, timetable teachers (for PTC), and the test DB orphan file.

## 12. Recommended next steps (priority order)

1. **Protect the live DB:** set `Database:MigrateOnStartup` to `false` in `appsettings.Development.json` (or document running with the flag) so a future migration can't go live by accident. *(needs your go-ahead — config change)*
2. **Unblock tests:** from an admin prompt, delete `C:\Program Files\Microsoft SQL Server\MSSQL16.MSSQLSERVER\MSSQL\DATA\SchoolManagementDb_Tests.mdf`, then run the suite once to get a fresh baseline (expect the 11 known failures).
3. **Stop tracking build output:** add `bin/`, `obj/`, `.vs/` to `.gitignore` and `git rm --cached` them (no file deletion on disk).
4. **Staff data, owner decisions:** (a) supply contract start dates for the 73 staff (or confirm none exist); (b) confirm the 9 Feb/Jan/Oct-8 start dates vs 2 Aug; (c) confirm the pending terminology/note/contract-Done changes.
5. **Fix the stale Qualifications-tab copy** ("below") — small view-only change.
6. **Visual verification pass** of modules that only received shared styling (PTC, Floor*, Timetables, Tasks, Settings, Import/Export).
7. **Timetable teacher assignments** — prerequisite for PTC subject/teacher resolution.
8. **HR configuration decisions:** grants, required document categories, request types.
9. **Fix or quarantine the 11 known failing tests.**
10. **Housekeeping (owner approval):** drop rehearsal DBs, remove unused profile views, consolidate legacy CSS into the system layer, add deployment/CI configuration before production.
