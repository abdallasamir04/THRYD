# Grade 11 and Grade 12 — preconfigured, locked, activatable grades (17 Dec 2026)

Task: make Grade 11 and Grade 12 real grades of High School from the start, locked by default, each activated on its own
page and then usable like any grade. No class is ever created automatically. Grade 10 (G10A, G10B) and all existing data
are untouched.

**Status:** implemented, tested and rehearsed (rollback included). **Applied to live on 18 Dec 2026, 00:02, with the owner's
authorization** (§6): live is at 66 migrations, with G11 and G12 locked. Activating either grade is left to the school.

## 1. Behaviour

| Where | Locked grade (G11 / G12 as seeded) | After activation |
|---|---|---|
| Classes → High School (`/classes/stages/high`) | Three grade sections G10, G11, G12 in the same card shell. G11/G12 are muted (dashed border), with a "Not activated" badge, a lock, "Open Grade 11", and no counts, capacity, seats, meter or Add class | Normal grade section with its real figures and Add class. With no classes it shows the usual "No G11 classes yet" empty state |
| Grade page (`/classes/grades/g11`, `/g12`; also `/g10`, `/kg1` …) | Title, a "Not activated" badge, "Part of High School.", and an activation panel with an explanation and **Activate Grade 11** (confirmation dialog). Staff without the permission see a note instead of the button | "Active · Activated 17 Dec 2026 by …", the grade's classes and Add class. Repeating the activation is reported as "already active" |
| Add class (group form, all-grades form, service) | Not offered; a posted G11/G12 is refused: "Grade 11 is not activated. Open Grade 11 under Classes → High School and activate it before adding classes." | Offered; automatic section letters (G11A, then G11B), capacity as given |
| Rename a class into the grade (Edit) | Refused (same message) | Allowed (normal rules) |
| Classes import (Import / Export → Classes) | Row is Invalid: "Grade 12 is not activated, so its classes cannot be imported yet. Activate it under Classes → High School first." (The old "one new grade at a time" rule for High School is gone: High School is now bounded at 10–12) | Imported normally |
| Dashboard "Students by class" | G11 and G12 appear at the end of the axis as greyed, locked columns ("Not activated", a lock, no point, no number). The line stops at the last class. Legend item "Grade not activated". Each column links to the grade page | An activated grade with no classes is an empty column in the line colour ("No classes"). Once it has classes, those classes are ordinary columns with real figures |
| Dashboard totals (students, capacity, available, over capacity) | Not affected (the grade columns are not classes) | Change only by the real classes and students added |
| Students, Timetables, Attendance, reports, class pickers | Nothing to show: these list real classes, and a locked grade can have none | Its real classes appear everywhere like any class (tested: Classes, all classes, Students list, Class Timetables under High School) |
| Student Affairs → new admission application | Grade not offered; a posted G11/G12 is refused: "Grade 11 is not activated, so it takes no applications yet. Open Grade 11 under Classes → High School and activate it first." An application already for that grade keeps it when edited | Offered |
| Student Affairs → list filters, enrolment register filter, age rules | Unchanged (they filter or configure records and create nothing in the grade) | Unchanged |

English only. No new banners. No invented figures: a locked grade shows no numbers at all.

## 2. Activation rules

- `POST /classes/grades/{grade}/activate`, anti-forgery token, behind a confirmation dialog (`data-confirm`).
- **Permission:** the class-management permission. The Super Admin always has it; a staff account needs the Student Records
  grant (`IStudentRecordsAccess.CanEditAsync`, the same check as Add class). It is checked inside the action, so it also
  applies where the global staff-access filter is not active. Refusal: HTTP 403 with "Only the Super Admin and staff
  authorized for student records can activate a grade." (AJAX: `success:false`, 403).
- **Validation:** an unknown grade identifier gives 404 (only the 15 grades of the structure exist; case-insensitive key such as `g11`).
- **Atomic and repeat-safe:** a single conditional `UPDATE … WHERE Code = 'G11' AND IsActive = 0`. Concurrent or repeated
  requests activate once; the others report "Grade 11 is already active." and change nothing (tested with 4 concurrent requests).
- **Independent:** G11 and G12 are separate rows; activating one never touches the other.
- **No approval chain, no automatic classes.**
- **Audit:** the row keeps `ActivatedAt` (UTC), `ActivatedBy` (account name) and `ActivatedByStaffId`; the grade page shows
  who and when. The app log records `Grade G11 was activated by … (staff …)`. Classes has no audit table, and
  `ModuleActivity` belongs to the ERP modules, so no new audit framework was added.
- There is no "deactivate" action (not requested). A grade is locked again only by restoring a backup (§6).

## 3. Data model

New table `SchoolGrades`: one row per grade of the school structure (`ClassStages.Grades`: PREK, KG1, KG2, G1–G12, 15 rows).
Columns: `Id`, `Code` (unique, ≤10), `IsActive`, `ActivatedAt`, `ActivatedBy` (≤150), `ActivatedByStaffId`, `CreatedAt`, `UpdatedAt`.
Seeded with `HasData`: Pre-K … G10 active (as today), G11 and G12 inactive; no seeded row has `ActivatedAt`.

- Activation is never inferred from whether classes exist.
- No feature-flag framework is used.
- A grade with no row counts as active, so older structures behave as before.
- `ClassStages`: High School is now bounded at Grades 10–12 (it was open-ended "Grade 10 onward").
  `ClassGrade` gains `Key`, `Slug` and `Title`. New: `ClassStages.Grades` and `FindGrade(slug)`.

## 4. Migration `20261217202211_SchoolGradeActivation`

- Purely additive: creates `SchoolGrades` with its unique index `IX_SchoolGrades_Code` and inserts the 15 rows.
  It reads or changes no other table.
- `Down` drops the table only while no grade has been activated. Once one has (`ActivatedAt` set) it refuses with
  `THROW 50008` ("SchoolGradeActivation cannot be rolled back: a grade has been activated. Nothing was changed."):
  roll back by restoring the pre-migration backup.
- Review SQL: `docs/erp/sql/SchoolGradeActivation_Up_idempotent.sql` and `..._Down_idempotent.sql`
  (generated with `--idempotent`; run with `sqlcmd -I`).

### Rehearsal (17 Dec 2026, 22:54–23:05, workspace `E:\noo\_thryd_rehearsal\GradeActivation_20261217\rehearsal`)

| Step | Result |
|---|---|
| R02 copy-only backup of live, CHECKSUM, `RESTORE VERIFYONLY` (reads live only) | `SchoolManagementDb_PreGradesRehearsal_20261217_225408.bak`, 85,061,632 bytes, SHA-256 `C8E5DA95…CEAB050`, copy identical, valid |
| R03 restore to `SchoolManagementDb_Rehearsal_Grades20261217` + DBCC CHECKDB | ONLINE, no errors; history 65 / SchoolPoliciesModule |
| R05 one start with `--Database:MigrateOnStartup=true` (`scripts\10_migrate_by_start.ps1`: refuses unless history = 65 / SchoolPoliciesModule and the only pending migration is SchoolGradeActivation) | `Applying migration '20261217202211_SchoolGradeActivation'`; history 66 |
| R06 data and schema compared with the pre-migration snapshot | 206 existing tables unchanged (rows and checksums); 1 new table with 15 rows (G11, G12 inactive); 0 schema lines removed, 0 added on existing tables; 25 classes, 420 students |
| R07 rollback with the Down script | history 65; all 207 tables and the schema identical to the pre-migration snapshot |
| R08 Up script, then again | applied (identical to R06), then an idempotent no-op |
| Browser checks (§5) on the copy | G11 and G12 activated through the page, G11A added, one synthetic student |
| R09 guard: Down run after those activations | refused: `Msg 50008 … Nothing was changed.`; 15 rows and history 66 kept |

`SchoolManagementDb_Rehearsal_Grades20261217` is kept for inspection. It contains rehearsal-only synthetic data
(G11/G12 activated, class G11A, "Synthetic Rehearsal Student"). Never point the live app at it.

## 5. Verification

- **Tests:** a new `GradeActivationTests` (15 cases), plus one new Student Affairs test, cover:
  - the seeded state;
  - the High School and grade pages;
  - 404 for unknown grades, and 400 without the anti-forgery token;
  - activation of each grade, independence, persistence, repeat and concurrent requests;
  - refusal for unauthorized staff, and success for an authorized one (recorded `ActivatedByStaffId`);
  - every class entry point refusing locked grades;
  - class creation after activation (G11A then G11B, existing classes unchanged);
  - the import;
  - dashboard columns, totals unchanged, then real figures;
  - admissions.

  Existing tests that assumed the open-ended High School or created G11/G12 classes were updated. They now activate the
  grade for the test and lock it again in `finally` (`DbFixture.SetGradeAsync`), or use Grade 10.
  Full suite: §7.
- **Browser** (Edge, rehearsal copy, `scripts\grade_checks.py`, screenshots in `...\GradeActivation_20261217\shots`):
  - At 375, 768 and 1366 px: Classes landing, High School, Grade 10, Grade 11, Grade 12 and the dashboard, before and
    after activation. No horizontal overflow, no console errors and no HTTP errors (88/88 checks).
  - High School at 1366 px shows three equal columns.
  - A locked column opens its grade page.
  - The dashboard places G11 and G12 last and locked, and the line ends at the last class.
  - Activation of each grade went through the confirmation dialog (Cancel keeps it locked), with no class created.
  - Add class preselected Grade 11 with "next class G11A" and created G11A.
  - After activation: G11A is an ordinary chart column; G12 is an empty activated column. Totals went 420 → 421 students,
    550 → 575 capacity and 135 → 159 available seats, exactly the synthetic class and student added.

## 6. Live rollout — DONE 18 Dec 2026 00:01–00:03 (owner authorization; workspace `E:\noo\_thryd_rehearsal\GradeActivation_20261217\live`, script `scripts\20_live_rollout.ps1`)

| Step | Result |
|---|---|
| Target | `appsettings.json`: server `.`, database `SchoolManagementDb`, Windows authentication. The VS `http`/`https` profiles have no override, so they use the same live database. `clinic-dev` uses ClinicDev |
| L00 pre-flight | no THRYD process, port free, 0 sessions; history 65 / SchoolPoliciesModule; `SchoolGrades` absent; source 66 migrations. Attendance for 17 Dec was already finalized (420 + 120 rows at 12:21 UTC), and 18 Dec is a Friday (no school day), so a start writes no absences |
| SQL review | regenerated Up script byte-identical to the reviewed and rehearsed `SchoolGradeActivation_Up_idempotent.sql` |
| L01–L02 backup | `SchoolManagementDb_PreGradesLive_20261218_000120.bak`, 85,061,632 bytes, SHA-256 `0A8E1F78…AB98A99D`, VERIFYONLY valid, copy identical (instance Backup folder + `live\`) |
| L02b restorable | restored into `SchoolManagementDb_Rehearsal_PreGradesLiveCheck`, CHECKDB clean, every table (rows + checksum) identical to live |
| L03 migrate | one start with `--Database:MigrateOnStartup=true`, background jobs off: `Applying migration '20261217202211_SchoolGradeActivation'`; history 66 |
| L04 CHECKDB live | clean |
| L05 compare | 206 existing tables unchanged (rows + checksums); new `SchoolGrades` 15 rows; history +1; 0 schema lines removed, none added on existing tables |
| L06 grades | 15 rows, 13 active, G11 and G12 locked, none activated |
| L07 post backup | `SchoolManagementDb_PostGradesLive_20261218_000218.bak`, 86,110,208 bytes, SHA-256 `37720327…34CA77EF`, valid, copy identical |
| S02 normal start (VS `https` profile settings: Development, `https://localhost:7255;http://localhost:5014`, no overrides, migrations off) | Health & Clinic startup validation passed; no `fail:`/`crit:`; **left running** (pid in `live\S02.pid`) |
| S03 anonymous smoke | sign-in 200; Classes, High School, G10/G11/G12, dashboard, Timetables, Health & Clinic, Student Affairs, School Policies and Students all redirect to sign-in (no 5xx); anonymous activation POST refused; grade CSS served; sign-in clean at 375/768/1366. `http://localhost:5014` answers 307 → HTTPS (the app's HTTPS redirection, expected when the HTTPS port runs) |
| S04/S05 row counts | no table changed by the start or the checks; G11/G12 still locked |
| Signed-in checks on `SchoolManagementDb_Rehearsal_PostGradesLiveCheck` (restore of the post backup; sign-in off; nothing inserted) | 46/46 grade checks at 375/768/1366 (three sections, G11/G12 locked without figures, dashboard G11/G12 locked at the end, totals 420 / 550 / 135 / 5 unchanged). Timetables, Student Affairs, School Policies and Students 200 with no errors; Class Timetables High School = G10A, G10B. Activate shown to the Super Admin and to an authorized staff member, hidden for another staff member, whose POST is refused with 403. `/clinic` answers "Health & Clinic requires sign-in" without a verified sign-in, by design |
| Tests | relevant classes 98/98 (test DB); full suite 1,227/1,227 (§7) |

On live, Student Records has no configured grant, so with sign-in on only the Super Admin opens Classes and can activate a grade.

Rollback:
- Before any activation: run the Down script (`sqlcmd -I`).
- After an activation: restore `SchoolManagementDb_PreGradesLive_20261218_000120.bak`; the Down script refuses then.

### Procedure that was followed (kept for reference)

1. Copy-only verified backup of live (`scripts\01_backup.ps1 -Prefix PreGradesLive`), copied and hashed.
2. Stop nothing else; with no THRYD process running, one start with migrations on:
   `scripts\10_migrate_by_start.ps1 -Target Live -Database SchoolManagementDb -Log …` (refuses unless live is at
   65 / SchoolPoliciesModule and SchoolGradeActivation is the only pending migration).
3. Verify: history 66, `SchoolGrades` 15 rows with G11 and G12 inactive, and the row counts of every other table unchanged
   (`snapshot.sql` before and after).
4. Start the app as usual (live start procedure); check High School, Grade 11 and the dashboard anonymously or as the Super Admin.
5. Activating Grade 11 or Grade 12 on live is a school decision, made on the grade page by the Super Admin or a staff
   member authorized for student records. It is not part of the rollout.

Rollback:
- Before any activation: run the Down script (`sqlcmd -I`).
- After an activation: restore the backup from step 1.

Until the migration is applied, **do not deploy this build to live**. The new code reads `SchoolGrades`, which does not
exist on live yet.

## 7. Full test suite

17 Dec 2026, after the last code change: **1,227 / 1,227 passed** (9 m 21 s; `THRYD_TEST_DB=SchoolManagementDb_TestsErp`), log `E:\noo\_thryd_rehearsal\GradeActivation_20261217\tests_full.log`. Before: 1,211.
