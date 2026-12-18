# THRYD — Project master context

> **Superseded in part (18 Dec 2026):** Health & Clinic no longer uses field or file encryption, key rings, certificates, `RealDataApproved`, `SyntheticDataOnly` or a records lock; clinic records are stored like every other module's and reached through sign-in, permissions, consent and the access log. Current record: `docs/erp/HEALTH_CLINIC_NO_ENCRYPTION_2026-12-18.md`.

**Written:** 2026-12-14, by a read-only handover investigation (no code, database, configuration or Git change).
**Read this first.** The other handover documents in this folder are:

| Document | Use it for |
|---|---|
| `PROJECT_MASTER_CONTEXT.md` (this file) | What THRYD is, how it is built, the rules you must follow |
| `CURRENT_PROJECT_STATE.md` | What is done, partial, missing or waiting for approval, as of 2026-12-14 |
| `HEALTH_CLINIC_HANDOVER.md` | The Health & Clinic module in depth (Phases 1a and 1b, gates, decisions) |
| `ARCHITECTURE_MAP.md` | Projects, namespaces, entities, services, authorization flow, integration points (diagrams) |
| `NEXT_WORK_PLAN.md` | The Health & Clinic MVP still to build (Phases 1c, 1d, 1e) |
| `KNOWN_ISSUES_AND_DECISIONS.md` | Bugs, limits, open decisions, discrepancies, with evidence |

## Evidence legend (used in every handover document)

| Tag | Meaning |
|---|---|
| **[V]** | **Verified in source**: read in the repository during this investigation (2026-12-14) |
| **[D]** | **Documented**: stated in a project document (cited); not re-checked unless also [V] |
| **[R]** | **Previously reported**: claimed by the previous Claude session (reports or its memory notes); not re-run |
| **[U]** | **Unverified**: evidence is insufficient |
| **[O]** | **Open decision**: needs the owner (or a lawyer, DPO or IT) |

File paths are relative to `src/SchoolManagement.Web/` unless they start with `docs/`, `tests/` or a drive letter.

---

## 1. Purpose

THRYD is an internal school operations and management system for **one private school in Cairo** (login domain configured
in `Accounts:EmailDomain`, time zone `Africa/Cairo`) [V `appsettings.json`]. It covers staff, students, classes,
attendance, timetables, the school calendar, duties, floor management / monitoring / audit, tasks, HR documents and
requests, parent-teacher conferences (PTC), a discipline-policy page, staff and student portals, and an ERP expansion:
**Student Affairs** (built, live) and **Health & Clinic** (Phases 1a and 1b in source only) [V, D].

Scale of live data on 2026-12-09: 123 staff (120 active), 420 students, 25 classes, 519 accounts [D
`PROJECT_HANDOVER_AUDIT.md` §1; not re-queried].

## 2. Technology stack [V]

| Item | Value | Evidence |
|---|---|---|
| Framework | ASP.NET Core MVC, **net9.0**, nullable on, implicit usings | `SchoolManagement.Web.csproj` |
| SDK | pinned to 9.0.318 (`rollForward: latestPatch`) | `global.json` |
| Data | EF Core 9.0.20 + SQL Server (local default instance `.`), Windows authentication | csproj; connection string present in `appsettings.json` (value not reproduced) |
| Identity | ASP.NET Core Identity (`AppUser`, roles), cookie `thryd.auth`, 10 h sliding | `Program.cs` 107–139 |
| PDF | QuestPDF 2026.9.1 with embedded Manrope + Noto Sans Arabic | csproj, `Resources/Fonts` |
| Excel | ClosedXML 0.104.2 | csproj |
| Frontend | Razor views, plain CSS (no Bootstrap), vanilla JS + jQuery validation; shared design layer `wwwroot/css/thryd-system.css` loaded last | `Views/Shared/_Layout.cshtml`; [D] audit §2 says "No Bootstrap" |
| Tests | xUnit 2.9.2, `Microsoft.AspNetCore.Mvc.Testing`, PdfPig; real SQL Server test database | `tests/SchoolManagement.Tests/*.csproj`, `DbFixture.cs` |

**Note:** the user's handover brief mentions "Bootstrap". The code does not use it [D audit §2; not contradicted by
anything read]. Do not add it.

## 3. Repository structure [V]

```
E:\noo\SchoolManagement
├── CLAUDE.md                       project rules for Claude (read every session)
├── PROJECT_HANDOVER_AUDIT.md       2026-12-09 full audit + 2026-12-13 status note
├── SchoolManagement.sln            2 projects
├── global.json                     SDK pin
├── Backups\                        old .bak sets (git-ignored; NEVER delete)
├── docs\erp\                       ERP plan, Student Affairs + Health & Clinic records; sql\ = review scripts
├── docs\project-knowledge\handover\  these documents
├── src\SchoolManagement.Web\
│   ├── Program.cs                  DI, auth, middleware, CLI commands, startup checks
│   ├── Controllers\ (48 files)     one file may hold several controllers (e.g. StudentAffairsControllers.cs)
│   ├── Entities\ (31 files)        EF entities per domain
│   ├── Data\                       SchoolDbContext partials, Migrations\ (60), StartupMigrations.cs, TestData\
│   ├── Services\                   interface-based scoped services per domain (Erp, StudentAffairs, HealthClinic, …)
│   ├── ViewModels\, Views\, Common\, Resources\, wwwroot\
│   └── App_Data\                   uploaded files (git-ignored; NOT in .bak backups)
└── tests\SchoolManagement.Tests\   102 .cs files
```

Outside the repository (all on `E:\noo` unless stated) [V listing]:
- `E:\noo\_thryd_build\` — build output (`ArtifactsPath`), so tracked `bin/obj` in the repo are never rewritten.
- `E:\noo\_thryd_rehearsal\` — migration rehearsal evidence (StudentAffairsGuardianship, StudentAffairsP1Compliance).
- `E:\noo\_thryd_source_snapshots\` — pre-change source snapshots with SHA-256 lists.
- `E:\noo\_PreRollbackBackup_20261211_181622\` — the 11 Dec rollback safety copy (holds older module designs, e.g.
  `docs/project-knowledge/modules/HEALTH_CLINIC_DESIGN.md`, `STUDENT_AFFAIRS_DESIGN.md`).
- `E:\noo\THRYD-StudentAffairs-Lab\` — an independent experimental solution with its own databases (never copy data
  from it into THRYD) [R memory `student-affairs-lab`].
- `C:\Users\user\Downloads\HEALTH_CLINIC_RESEARCH.md` — the **functional source of truth** for Health & Clinic (Arabic,
  570 lines; read only, never move or edit). `STUDENT_AFFAIRS_RESEARCH.md` is the same for Student Affairs.
- `C:\Users\user\Downloads\استضافة THRYD وتوسيعه.html` — a 13 Dec hosting analysis (Arabic; see §9).
- `C:\Users\user\.claude\projects\E--noo-SchoolManagement\memory\` — the previous sessions' memory notes (33 files),
  loaded automatically by Claude Code on this machine.

## 4. Architecture in one paragraph [V]

A single server-rendered MVC application. **Controllers → interface-based scoped services → EF Core `SchoolDbContext`**
(no repository layer). The context is one class split into partial files per domain (`Data/SchoolDbContext.*.cs`,
151 `DbSet`s plus Identity). Services are registered in `Program.cs`. Authorization is layered: a fallback "signed-in"
policy, a global `StaffAccessFilter` driven by `[StaffAccess(rule)]` attributes (no attribute = Super Admin only), and
per-module permission services (`IModuleAccess` for the ERP modules, `IClinicAccess` for the clinic, `IHrAccess` for HR)
that every service method calls. Three hosted background services run attendance jobs. `Program.cs` also dispatches
CLI commands (`dotnet run -- <command>`). See `ARCHITECTURE_MAP.md` for diagrams.

## 5. Domain modules (summary; status detail in `CURRENT_PROJECT_STATE.md`)

| Group (sidebar) | Modules |
|---|---|
| People | Staff (directory, 9-tab profile, Staff Records workspace, imports), Students (list, 7-tab profile, register PDF/Excel), HR, Discipline Policy |
| Academics | Classes, Timetables, School Calendar, PTC (Super Admin) |
| Daily Operations | Duties / Duty Audit, Floor Management (incl. Floor Monitoring and Floor Audit / Student Movement), Tasks |
| School Administration (ERP) | School Policies (Soon), **Health & Clinic** (link only when enabled), Inventory & Assets (Soon), **Student Affairs**, Finance (Soon) |
| Data / System | Import / Export, Settings, Staff accounts, Student accounts |
| Other | Dashboard, Me (staff self-service), Student Portal (`/student`), Attendance / Arrivals, Behaviour / Incidents, Belongings, PE, Activities, Workload |

Sidebar groups and entries [V `Views/Shared/_Layout.cshtml` 42–91].

## 6. Database architecture

- **Live database:** `SchoolManagementDb` on `.` — **real school data** [D `CLAUDE.md`].
- **Rehearsal / verification copies:** `SchoolManagementDb_Rehearsal_*`, `SchoolManagementDb_Verify_*` — keep, never
  reset [D, R].
- **Test databases:** `SchoolManagementDb_Tests` (default; blocked by an orphaned `.mdf`) and
  `SchoolManagementDb_TestsErp` (use this via `THRYD_TEST_DB`). The fixture accepts only `SchoolManagementDb_Test*` names
  and recreates the database on every run [V `tests/SchoolManagement.Tests/DbFixture.cs` 25–34].
- **Migrations in source:** 60, latest `20261213221647_HealthClinicPhase1bRecords` [V `Data/Migrations`].
- **Live migration state:** at `20261213143831_StudentAffairsP1Compliance` (58) [D `CLAUDE.md`, audit status note].
  The two Health & Clinic migrations (59, 60) are **pending relative to live and must not be applied** without the owner's
  separate approval [D, R].
- **Automatic migrations are off:** `Database:MigrateOnStartup` is `false` in `appsettings.json`, and a missing setting
  means off [V `appsettings.json`, `Program.cs` 359–371]. A start with `--Database:MigrateOnStartup=true` against live
  would now apply **both Health & Clinic migrations**. Never do that without approval.
- **No database was connected to during this handover.** Live row counts and live migration history are [D]/[R] only.

## 7. Authorization (summary; full flow in `ARCHITECTURE_MAP.md` §5)

- `Authentication:Enabled` is `true` in `appsettings.json`; a **missing** setting defaults to **false**, and with sign-in
  off every request is anonymous and treated as the Super Admin ("Administration mode") [V `Program.cs` 106, 470–486;
  `Services/CurrentUser.cs` `IsSuperAdmin`].
- Staff accounts are least-privilege: a controller without `[StaffAccess]` is Super Admin only [V `Services/Accounts/StaffAccess.cs`].
- ERP modules use `ModuleAccessGrants` (grantee = staff, position or role type; scope WholeSchool / Stage / Department);
  the Super Admin holds every ERP permission — **except in Health & Clinic**, where `ClinicAccess` gives the Super Admin
  only Overview, Access log, Setup, the Permissions page and break-glass, and every clinic request must be a verified
  sign-in [V `Services/HealthClinic/ClinicAccess.cs`].
- Role templates exist for Student Affairs and Health & Clinic; **nobody is granted anything by default** [V catalogue;
  D/R that no grants exist on live].

## 8. Testing architecture

- `DbFixture` sets `Authentication__Enabled=false`, `Database__MigrateOnStartup=true` **for its own test database only**,
  clinic file and dev-key folders under the temp directory, and marks its own seeded document types as not-health
  (`IsHealthDocument = 0`) [V `DbFixture.cs` 51–78].
- Most tests run as the anonymous Super Admin; sign-in-on factories (`AuthTests`, Student Portal, Super Admin portal,
  Health & Clinic security tests) exercise real authorization [D blueprint §2.9; V file list].
- **Static count:** 665 `[Fact]` + 392 `[InlineData]` rows, no `MemberData`, no `Skip` = **1,057 test cases** [V grep].
  This matches the reported 1,057 total; the **pass result (1,057/1,057 on 2026-12-14) is [R]**, not re-run.
- Run: `THRYD_TEST_DB=SchoolManagementDb_TestsErp`, nothing else using SQL Server (restores or a running app can time out
  `TimetableCenterTests`) [D `CLAUDE.md`, R].
- Build: with `ArtifactsPath=E:\noo\_thryd_build`; if MSB4062, unset `CustomAfterMicrosoftCommonTargets`,
  `CustomAfterMicrosoftCommonCrossTargetingTargets`, `EnableProjectDataOnBuild` [D `CLAUDE.md`, R memory `erp-expansion`].
- Razor runtime compilation is off: view edits need a rebuild [D].
- Browser checks: Playwright with `channel="msedge"`, Development environment, against a **test** database, never with
  real credentials [R memory `running-app-for-browser-tests`].

## 9. Deployment architecture (evidence is thin)

- The repository has **no publish profile, no `web.config`, no Dockerfile and no CI** [D audit V7, blueprint §2.15;
  consistent with what was listed here].
- `launchSettings.json`: `http://localhost:5014`, `https://localhost:7255`, Development [V].
- The ERP plan records that **a MonsterASP publish from `main` runs migrations** [D `docs/erp/ERP_EXPANSION_PLAN.md` D5].
  This is blueprint open item **O19**.
- A 13 Dec hosting analysis in Downloads (not a project decision) states: MonsterASP free plan, site down with HTTP 500.30
  since 20 Nov, .NET 9 out of support since 10 Nov 2026, recommendation of a VPS in Cairo with .NET 10 [D external file;
  **[U]**: none of this was checked].
- No Data Protection key ring is configured (`AddDataProtection` absent) [V grep of `Program.cs`].

## 10. Conventions you must keep

1. **One record per real person.** Importers match, never create or merge staff; source values are never edited or deleted [D `CLAUDE.md`].
2. **"Not recorded"** for missing values; never invent data, legal rules, consents, amounts or numbers [D].
3. Typed dates are **day/month/year**; Excel date cells are read as stored [D].
4. Staff job titles come from the **primary org position** (overwritten on org changes); Sheet1 of `E:\noo\Staff List.xlsx` is the roster [D].
5. **Never** run `seed-org-structure`, the Org page Import (`POST /org/import`) or `reconcile-official-staff` on live [D].
6. Staff import commands preview without `--apply`; verified backup before `--apply` [D].
7. **No hard deletes and no cascade deletes** in ERP modules; records are voided / ended with a reason; enum values have explicit stored numbers; `rowversion` on concurrently edited rows [D blueprint §4; V entities].
8. Custom `migrationBuilder.Sql` that names new columns goes through `EXEC(N'…')`; review scripts are generated with `--idempotent` (the plain script fails in sqlcmd) [D].
9. UI: reuse `thryd-system.css` classes; module CSS prefixes (`saf-` Student Affairs, `sa-` School Attendance, `hc-` clinic); keep the **test-locked markup hooks** listed in `CLAUDE.md` [D].
10. Task reports and review SQL go in `docs/erp/` (SQL in `docs/erp/sql/`), not the root; dated docs get a dated status note instead of being rewritten [R memory `project-docs-layout`]. (These handover documents are in `docs/project-knowledge/handover/` because the 2026-12-14 brief asked for that location.)
11. Before cleanup edits, snapshot files to `E:\noo\_thryd_source_snapshots\<date>-<topic>\` with SHA256SUMS [R].

## 11. Critical safety rules (combined from `CLAUDE.md` and the 2026-12-14 owner brief)

- **No Git at all** in this engagement (no status, log, diff, commit, branch, stash, pull, push). Reconstruct state from files.
- **Never** modify, migrate, restore, reset or overwrite the live `SchoolManagementDb`; never confuse it with `SchoolManagementDb_*` copies.
- Pending migrations reach live only by: rehearsal on a restored copy → verified copy-only backup (instance `Backup`
  folder, `RESTORE VERIFYONLY`, copy, hash) → explicit owner approval → one start with `--Database:MigrateOnStartup=true`.
- **No real medical data**; never query live medical tables (none exist on live today); `HealthClinic:Enabled` and
  `HealthClinic:RealDataApproved` stay false in production; no production keys; no hosting or authentication changes.
- Never delete backups, MDF/LDF files or anything in `Backups\`; uploaded files in `App_Data\` are not in `.bak` files.
- Never print passwords, connection strings, keys or the credentials workbooks.
- Synthetic data only, in positively verified isolated test databases (`SchoolManagementDb_Test*`).
