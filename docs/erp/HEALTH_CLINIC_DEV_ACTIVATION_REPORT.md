# Health & Clinic: activation in the local Development environment (2026-12-14)

> **Superseded in part (18 Dec 2026):** Health & Clinic no longer uses field or file encryption, key rings, certificates, `RealDataApproved`, `SyntheticDataOnly` or a records lock; clinic records are stored like every other module's and reached through sign-in, permissions, consent and the access log. Current record: `docs/erp/HEALTH_CLINIC_NO_ENCRYPTION_2026-12-18.md`.

> **Update, 15 December 2026 (production integration).** Parts of §1 and §5 below are superseded. See
> `HEALTH_CLINIC_PRODUCTION_ROLLOUT_2026-12-15.md` and `HEALTH_CLINIC_PRODUCTION_READINESS_CHECKLIST.md`.
> - **Live is migrated.** The four Health & Clinic migrations (1a–1d) were applied to `SchoolManagementDb` after a rehearsal
>   on a restored copy (§5 blocker 1 is closed).
> - **The module is on in the main application,** with clinical records **locked**. `appsettings.json` now sets
>   `HealthClinic:Enabled=true` and `RealDataApproved=false`. Locked means:
>   - only the overview, settings, the access log and Permissions open;
>   - no clinic key is loaded;
>   - no medical data can be recorded.
>
>   So the 14 Dec rule "never put `HealthClinic:Enabled` in appsettings" is replaced by: **never set `RealDataApproved` or
>   `SyntheticDataOnly` for the live database.**
> - **`clinic-dev` still works as before** with one more setting: `HealthClinic__SyntheticDataOnly=true` declares its database
>   synthetic. Only then are records open under the development key.
>   - The application refuses that setting on any database not named `SchoolManagementDb_ClinicDev…` or
>     `SchoolManagementDb_Test…`. Rehearsal copies of live hold real students and are refused too.
>   - Without the setting, a database is treated as real and records stay locked.
> - The test suite declares its own database synthetic in `DbFixture`. Locked-mode behaviour has its own tests
>   (`HealthClinicProductionTests`).

Status: Health & Clinic (Phases 1a–1e) is **switched on and working in a local Development app on a synthetic database**.
Production configuration is unchanged (`HealthClinic` section absent from `appsettings.json`: Enabled and RealDataApproved
are false). The live database was not connected to, migrated or changed. Real medical data is not authorised
(`RealDataApproved=false`; every clinic page carries the development banner).

## 1. Which database the application uses

| How the app is started | Database | Health & Clinic |
|---|---|---|
| Visual Studio profiles `http` / `https` (unchanged) and any start without overrides | `appsettings.json` → **`SchoolManagementDb` (live, real school data)** | Off (no setting) |
| New profile **`clinic-dev`** (`Properties/launchSettings.json`), or the start script below | **`SchoolManagementDb_ClinicDev`** (new, synthetic) | **On**, RealDataApproved false |

`appsettings.Development.json` holds no connection string, so the ordinary Development start (F5) connects to the **live**
database. That is why `HealthClinic:Enabled` was **not** put in `appsettings.Development.json`: it would have switched the
clinic on over real students, on a database without its tables. The clinic is switched on only in the `clinic-dev` profile,
which also points the app at the synthetic database.

### The `Invalid object name 'AttendanceExcuses'` error

- **Cause.** `AttendanceExcuses` is created by the Phase 1d migration, which the live database does not have. The project
  records show live at `StudentAffairsP1Compliance`, with the four clinic migrations in source and test databases only. Live
  was not queried to confirm this.
- **Failing code.** `AttendanceAlertService` read that table on every alert re-sync (the alert sweep, and each attendance
  save), even with the clinic switched off.
- **Fix in code.** Attendance excuses are only ever requested by the clinic, so the alert service now reads them only while
  `HealthClinic:Enabled` is true. With the module off it behaves exactly as before Phase 1d and never touches the table.
  `/attendance/excuses` is now routed only while the module is on (404 otherwise, like `/clinic`).
- **Guard.** New startup check `HealthClinicStartup.EnsureSchemaAsync`: with `HealthClinic:Enabled=true`, the app refuses
  to start against a database that has pending migrations. It names them, reads the migration history only, never migrates
  and creates nothing. Switched off, it reads nothing.

## 2. The development database `SchoolManagementDb_ClinicDev`

- **Created** with `dotnet ef database update --connection …ClinicDev`: 62/62 migrations, up to `HealthClinicPhase1dCare`.
- **Seeded** with the project's own synthetic school (`seed-test-data`): 69 staff, 413 students, 25 classes, 875 timetable
  sessions, duties, workload and arrivals.
  - The seeder stopped at its `tasks` stage: "Task status failed: Choose To Do, In Progress, Completed or Cancelled". This
    is an existing issue in the Tasks module's seeder; it was not changed.
- **Not run:** `seed-floor-management`, which writes real staff names and phone numbers.
- **Accounts** were created with `provision-accounts --output-dir %LOCALAPPDATA%\THRYD\ClinicDev-credentials`.
  - The workbook stays in that folder, restricted to the Windows user. Passwords are never printed.
  - For the automated checks, two synthetic staff accounts got new random passwords, stored in `check-*.pw` files in the
    same restricted folder. They supersede the workbook passwords for those accounts:
    - Eyad Shawky (staff 1), the clinic nurse;
    - Shahd El-Masry (staff 2), a teacher with no clinic access.
  - The Super Admin password was then reissued with the app's own `reset-super-admin-password` command. The new password
    is in `THRYD_SuperAdmin_Recovery_….txt` in the same restricted folder.
- **Set up through the application's own pages,** as Super Admin:
  - a Floor Management facility "Clinic (synthetic dev)" (Nurse Room, Ground Floor);
  - clinic settings: that area, complaint categories, emergency numbers, accepted certificate issuers;
  - the Clinic Lead template (25 permissions) given to staff 1;
  - synthetic guardians linked to students 1–3 in Student Affairs.
- The live database and its rehearsal copies were not touched.

### Starting it

- **Visual Studio:** choose the profile **clinic-dev** and press F5. It opens http://localhost:5016/clinic.
- **Command line:** from `src/SchoolManagement.Web`, run `dotnet run --launch-profile clinic-dev` (with the usual build
  environment workaround from CLAUDE.md if MSB4062 appears).
- **The profile sets:**
  - `ASPNETCORE_ENVIRONMENT=Development`;
  - `ConnectionStrings__SchoolDb=…SchoolManagementDb_ClinicDev…`;
  - `HealthClinic__Enabled=true`;
  - `HealthClinic__RealDataApproved=false`;
  - `Database__MigrateOnStartup=false`.

## 3. Changes

| File | Change |
|---|---|
| `Views/Shared/_Layout.cshtml` | The School Administration entry links to `/clinic` when the module is on and the sign-in is verified. Otherwise it is muted and marked **Off** (switched off) or **Sign-in** (sign-in-off / "Working as" mode, which the clinic always refuses), never "Soon". Signed-in staff keep the existing per-access entry. |
| `Services/AttendanceAlertService.cs` | Excuses are read only while the clinic is on (see §1). |
| `Controllers/HealthClinicCareControllers.cs` | `[ClinicEnabled]` on `AttendanceExcusesController`. |
| `Services/HealthClinic/HealthClinicOptions.cs`, `Program.cs` | `EnsureSchemaAsync` startup check. |
| `Controllers/HealthClinicRecordsControllers.cs` | **Bug fix:** the condition actions name the student `{studentId}`. The route's `{id}` filled the form's own `Id`, so every new condition was saved as an "edit" of condition #studentId and refused ("This condition no longer exists"); editing was broken the same way. Same URLs. |
| `Services/HealthClinic/ClinicVisits.cs`, `ClinicOverview.cs`, `Views/HealthClinic/_Board.cshtml` | **Blueprint §C.4:** once the clinic confirms the return to class, the lesson register, the Floor Management table and the "In the clinic now" count stop showing the student in the clinic. The visit stays open (confirming never closes it) and the board marks it "Back in class since … · record how the visit ended". |
| `wwwroot/css/thryd-system.css` | Top bar: a long page title now shrinks (ellipsis) instead of pushing the account menu off a 768 px screen. Clinic pages overflowed by 2–23 px. |
| `Properties/launchSettings.json` | New `clinic-dev` profile; `http`/`https` unchanged. |
| Tests | 4 new and 4 extended (below). |

Not changed:
- permissions (no permission 57) and consent purposes or scopes;
- medication stock (not built) and the Daily Clinic Checklist (not built);
- the Phase 1a/1b protections, decisions O8/O20 and the single configured clinic area.

## 4. Verification

### Build
`dotnet build SchoolManagement.sln` succeeded with 0 errors. The only warnings are the existing ones.

### Tests (`SchoolManagementDb_TestsErp`)

**Targeted run:** Health & Clinic, Attendance and Student Affairs, 255/255.

**Full suite:**
- First run: 1,100 total, 1,099 passed, 1 failed, 8 m 6 s. The failure was
  `OrgStructureTests.Staff_directory_cards_show_the_official_positions`, which nothing in this change touches. It passed
  when run alone, and in both earlier full runs.
- Rerun of the whole suite with failure logging: **1,100 total, 1,100 passed, 0 failed, 0 skipped, 7 m 52 s**
  (18:44–18:52).

New or extended tests:
- `With_the_clinic_switched_off_the_alert_service_ignores_excuses_and_behaves_as_before_phase_1d`;
- `Switched_on_the_clinic_refuses_to_start_on_a_database_missing_migrations_and_switched_off_reads_nothing`, which also
  checks that nothing is created;
- `A_confirmed_return_ends_the_clinic_presence_while_the_visit_stays_open_to_be_closed`;
- the switched-off test now covers `/attendance/excuses` 404 and the muted "Off" entry;
- the sign-in-off test now covers the muted "Sign-in" entry;
- the overview test now checks the active sidebar link;
- the pages test now checks that the new-condition form has an empty `Id`.

### Running application (http://localhost:5016, synthetic data, Edge)

The workflows below were all carried out through the pages, as the real roles would, with synthetic records only.

1. **Setup.** Floor Management Nurse Room, clinic settings, the Clinic Lead grant, and guardians linked in Student Affairs.
2. **Consent and records.**
   - The health-data consent was recorded with its three scopes: clinic records, emergency card and staff notices.
   - The health profile was recorded with blood group A+.
   - An allergy was recorded. A staff notice that named the condition was refused; a plain-words notice was accepted.
3. **Visits and vital signs.**
   - A check-in without consent became a minimal operational record (O20).
   - A check-in with consent recorded clinical details and vital signs; a temperature of 45.5 °C was refused.
   - The student moved to observation on the resting bed, guardian contact was recorded, and the board showed both students.
4. **Send home and guardian collection (O8).**
   - Send-home was refused until a guardian contact was recorded.
   - Once allowed, it created Student Affairs request ED-2026-0001 and the visit showed "Waiting for pickup".
   - Student Affairs approved the request, then recorded the release to the guardian after checking identity.
   - The visit closed at the release time: "left 18:01".
5. **Floor Management and return to class.**
   - A teacher with movement rights sent student 3 to the clinic area, and the board listed the student "on the way".
   - "Arrived" checked the student in, linked to the movement.
   - "Confirm return to class" set the movement's `ReturnAt` to the server time, by the nurse.
   - Floor Management history shows the return, and the lesson register shows "Was at the clinic 6:01 PM–6:01 PM".
6. **Medication.**
   - An order was recorded, then authorized.
   - A PRN dose was given with the five rights checked.
   - A second dose inside the 240-minute interval was stopped with a warning.
   - A medication error was reported, then reviewed.
7. **Injury.**
   - A draft was saved; it could not be printed (404).
   - The report was submitted, and its PDF printed as an attachment with no-store.
   - It was reviewed, then linked to incident INC-2026-0001.
   - The incident page shows only "Linked to INJ-2026-0001".
8. **Sick leave and attendance excuse.**
   - The certificate was received, then accepted by the clinic.
   - The excuse waited for Attendance and was approved by the Super Admin (O6 interim).
9. **Printouts.** Emergency cards (with and without consent), the daily log PDF, the reports PDF and the injury PDF all
   returned 200, `application/pdf`, as an attachment, no-store.
10. **Access control.**
    - The Super Admin role alone was refused (403) on the board, visits, student record, injury, medications, emergency card
      and daily log.
    - A teacher without a grant has no sidebar entry and was refused (403) on `/clinic`, the board, the student record, the
      injury PDF and `/attendance/excuses`.
    - The granted nurse has the entry.
11. **Layout.** 114 page loads at 375, 768 and 1366 px: all 200, with no overflow on clinic or integration pages.
12. **Errors.** No browser console errors. The server log has no `fail`/`crit` entries; the only warning is the usual
    HTTPS-port notice.

Results are in `verify.json`, and screenshots in `shots/`, in the session scratchpad.

**Seen in other modules, not changed here:**
- The Student Affairs tab strip (`.saf-tab`) on the dismissal page, and the dashboard capacity chart (`.cap-chart`), are
  wider than the screen at 375 and 768 px.
- The Tasks seeder stage fails (see §2).
- A form validation response (HTTP 422) appears as a console message in browsers, as everywhere in the app.

## 5. Production-only blockers (separate approval needed)

1. **The live database lacks the four Health & Clinic migrations (1a–1d).**
   - These migrations also add columns to tables other modules use, so the current source needs them on live **even with
     the clinic switched off**:
     - `GuardianConsents`: `Scope`, `ValidFrom`, `ValidUntil` (Student Affairs consents);
     - `SensitiveAccessLogs`: `Action`, `Reason`, `SubjectStudentId`, `BreakGlassSessionId` (every Student Affairs
       sensitive-view log);
     - `StudentDocumentTypes`: `IsHealthDocument` (document types).
   - Until the approved rollout, a live app built from this source fails wherever those tables are read or written. The
     excuse-table failure is now avoided.
   - **Rollout:** rehearse on a restored copy, take a verified backup, apply with the idempotent script or one deliberate
     `MigrateOnStartup=true` start. Exact steps are in `HEALTH_CLINIC_PHASE1C_1E_REPORT.md` §8.
2. **Real medical data stays off.** Gates G1–G15 are open:
   - the production key ring;
   - an independent cryptographic review;
   - individual Super Admin accounts.

   O6, O7 and O9 and the controlled-medicine procedure are still owner decisions. `RealDataApproved` must stay false;
   the app refuses to start with it true and the development key.
3. **Switching the clinic on for live** is a separate decision, made after items 1–2. The new startup check refuses to
   start the clinic on a database that still has pending migrations.
