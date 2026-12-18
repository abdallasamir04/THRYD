# Health & Clinic — Phase 1b (Records, Consents, Staff Notices, Health Documents) — implementation record

> **Superseded in part (18 Dec 2026):** Health & Clinic no longer uses field or file encryption, key rings, certificates, `RealDataApproved`, `SyntheticDataOnly` or a records lock; clinic records are stored like every other module's and reached through sign-in, permissions, consent and the access log. Current record: `docs/erp/HEALTH_CLINIC_NO_ENCRYPTION_2026-12-18.md`.

Date: 2026-12-14. Source: `HEALTH_CLINIC_IMPLEMENTATION_BLUEPRINT.md` revision 4.1 and the owner's Phase 1b execution authorisation.
Scope: Phase 1b only (A–E below). **Phases 1c, 1d and 1e are not started.**

**Database target.** Migration `20261213221647_HealthClinicPhase1bRecords` is in source. The test fixture applied it only to the
isolated test database **`SchoolManagementDb_TestsErp`** on `.`. The fixture refuses any name that does not start with
`SchoolManagementDb_Test` and recreates that database for each run. The migration has **NOT** been applied to the live
`SchoolManagementDb`: no query, change, restore or overwrite of the live database was made. No production connection string,
key, certificate, hosting or authentication setting was changed. The real-data approval flags were not touched:
`HealthClinic:Enabled` and `HealthClinic:RealDataApproved` stay false by default, and `appsettings.json` was not changed.
The Phase 1a migration is unchanged (its two files have the same hashes as before Phase 1b).

Review scripts, to run with `sqlcmd -b`:
- `docs/erp/sql/HealthClinicPhase1bRecords_Up_idempotent.sql`: from Phase 1a to Phase 1b.
- `docs/erp/sql/HealthClinicPhase1bRecords_Down_idempotent.sql`: back to Phase 1a. It refuses with error 50002 while Phase 1b data exists.

## Results at a glance

| Check | Result |
|---|---|
| Full test suite (`THRYD_TEST_DB=SchoolManagementDb_TestsErp`) | **1,057 / 1,057 passed**, 0 failed, 0 skipped (5 min 56 s). Phase 1a had 1,038; Phase 1b adds 19 tests. **No pre-existing failures** in this run |
| Focused tests after the last change (Health & Clinic + Student Affairs) | 177 / 177 passed |
| Phase 1a test that pins `ISensitiveAccessLogger` at two methods | Unchanged and passing (the batch method lives on a new interface, see Design notes) |
| `dotnet ef migrations has-pending-model-changes` | No changes |
| Phase 1a migration files | Unchanged: `.cs` MD5 `9b4262056ac1de2d996cfb82a5d0d326`, `.Designer.cs` MD5 `7348b4b7062750cf2167eb79214e5a32` |
| Browser checks (Edge, isolated test database, 375 / 768 / 1024 / 1366 px) | 68 page views: every page 200, no horizontal overflow, no clipped element, no console error. Found and fixed: the print page linked the wrong stylesheet |
| Existing tests weakened or deleted | None |

## What was built

### A. Student health profiles and conditions (`Services/HealthClinic/HealthProfiles.cs`)
- **`StudentHealthProfile`** (one per student, unique index): blood group and Rh, insurance, emergency notes. Encrypted with
  AES-256-GCM through the Phase 1a field cipher, bound to table, column, row key and key version: `RegularMedicationsNote` 🔒
  and `HistoryNote` 🔒. A profile is archived, never deleted.
- **`HealthCondition`**: category, name, allergen type and class, severity, epinephrine and its location, source, and the
  staff part (`StaffNotice`, `StaffAction`, sharing proposal and approval). Encrypted: `Reaction` 🔒 and `ClinicalDetail` 🔒.
  The name is clinic-only and never reaches staff. Conditions are ended, never deleted. A `RecordKey` GUID binds encrypted
  fields to the row before its id exists.
- **`HealthRecordChange`**: every field change, with the before and after values encrypted. It is shown as History on the
  record page (latest 100).
- **Sensitivity**: S1 identity and existence; S2 the staff notice and action; S3 the condition name and category; S4 the
  encrypted fields. Saving or showing anything clinical (S3–S4) needs a valid purpose-6 consent with `ClinicRecords`. This is
  checked at every read and write.
- **Access**: `ProfilesView` (20) to read, `ProfilesManage` (21) to write. Requires a verified sign-in and the module enabled.
  The Super Admin has **no clinical access**: only overview, setup, permissions, the access log and break-glass, as in Phase 1a.
  Every list and record view is logged (`SensitiveAccessLogs`, module Health & Clinic, action and subject student).
- **Screens**: `/clinic/students` (search, class, filters: with conditions, critical, notice shared, no clinic-records
  consent), `/clinic/students/{id}` (profile, consent state, conditions, history), profile form, condition form.
- **No clinical recommendations**: the forms record what the clinic enters. Nothing suggests a diagnosis, a treatment or an
  action.

### B. Consents (`Services/HealthClinic/HealthConsents.cs`, `Services/StudentAffairs/GuardianConsentRules.cs`)
- The clinic records **purposes 6 (HealthDataProcessing) and 7 (StandingMedication)** only, at `/clinic/students/{id}/consents`.
  It shows **purpose 4 read-only**. Student Affairs keeps purposes 1–5, and its record path still refuses 6–8 (Phase 1a).
- **Purpose 8 (Vaccination) is refused** with "reserved for a later phase".
- **Scopes** are validated only through the central `ConsentScopes` (exact codes `ClinicRecords`, `StaffSafetyNotices`,
  `EmergencyCard`). An answer with no scope ticked grants nothing, and the form says so.
- **Validity**: `ValidFrom` and `ValidUntil` are checked against the school's date. A revocation records the date and the
  reason. A new answer for the same purpose **supersedes** the previous one, which is kept.
- Shared rules (who may answer, method, evidence file, supersession) were extracted from `ConsentService` into
  `GuardianConsentRules`, so Student Affairs and the clinic use one implementation. **Student Affairs behaviour is
  unchanged**: its 150+ tests pass unchanged.
- Opening and recording consents is logged.
- **No consent wording was invented**: the forms show the purpose names already in the blueprint and leave the wording to G4.

### C. Staff notices (`Services/HealthClinic/HealthNotices.cs`, `HealthNoticeUi.cs`, `health-notices.js`, `health-notices.css`)
- **`IHealthNoticeService`** shows a notice only when every one of these holds, checked at every read:
  1. the condition is active;
  2. the clinic proposed sharing and a holder of `StaffNoticesManage` (22) **approved** it (any later change to the notice,
     action, severity or sharing asks for approval again);
  3. a valid purpose-6 consent covers `StaffSafetyNotices`;
  4. the student is in the **viewer's reach**.
- **Reach**: a verified Super Admin; the existing StudentRecords staff rule; the Student Affairs RecordsView holders; the
  homeroom teacher and co-teachers in the current year (the newest year when no quarters exist); the floor team for the
  student's floor.
- **Minimum content**: the notice, the action, the severity and the epinephrine flag. Never the condition name, reaction,
  clinical detail or source.
- **Five places**, each showing a small icon after the student's name. The button is labelled "Show health notice: {name}".
  The dialog opens on click or Enter, closes with Escape, and takes focus on Close.
  1. Lesson register
  2. Daily Attendance
  3. Class roster (Class Details)
  4. Floor Management class view
  5. Student profile header
- **Printable per-class list**: `/health-notices/print/class/{classId}` (linked from the class roster when notices exist).
  There is also a per-student print. Each print is logged before the page is built.
- **O10 logging** (`HealthNoticeInteractions`, a singleton):
  - The server issues a page-interaction id bound to the account and the place. The id is valid for 2 hours, and at most
    20,000 are kept.
  - Each newly visible icon is logged **once per interaction**. Automatic refreshes (Floor Management) send the id in
    `X-Health-Notice-Interaction`.
  - A **forged or foreign id is rejected**, and the display is treated as a new interaction and logged.
  - Reveal (the dialog) and print are logged on every use.
- **Fail-closed**:
  - If the log cannot be written, the notices are not shown: the icon is replaced by "Notice unavailable", and the reveal
    returns 503.
  - The logger refuses to save while **unrelated EF changes are pending** (`PendingChangesException`), so an unrelated
    change is never saved with the log entry. A test confirms it.
  - Audit entries hold the place, the student and the action. They never hold clinical text.
- The reveal endpoint is a POST with an antiforgery token and returns JSON. The dialog is built with `textContent` only.

### D. Health documents (`Services/HealthClinic/HealthDocuments.cs`, `StudentDocumentService.cs`, `AdmissionService.cs`)
- **`StudentDocumentTypes.IsHealthDocument`** (nullable bit, added by this migration, all existing rows left NULL).
  NULL means **not assessed**, and an unassessed type is **protected exactly like a health type**.
- **Classification review**:
  - `/clinic/settings` lists each type with its state.
  - Changing it needs `SetupManage` (80), a reason (10–300 characters) and, for a change that would open files to Student
    Affairs, a second confirmation.
  - An activity entry records the type, before, after and the reason, with no file names. There is no bulk action and no
    suggestion.
- **New health uploads** go to the encrypted clinic store (`ClinicFiles` table plus `EncryptedClinicFileStore`, Phase 1a
  cipher, SHA-256 verified).
- **Student Affairs (O13 = B, C12)**:
  - Lists show the full metadata: type, file name, size, upload date, notes and received status. A note "Kept by the
    clinic / opens only in Health & Clinic" marks protected types.
  - There is **no** View, download or preview link for them.
  - `OpenAsync` returns nothing for health and unassessed types.
  - `UploadAsync` refuses a file for them, although paper-only "received" still works.
- **Admission upload, permission 56 (`HealthDocumentsAdmissionUpload`)**:
  - Write-only: it opens nothing.
  - It is in **no role template**.
  - Checks run in this order: verified sign-in → module enabled → 56 → Student Affairs application access → application
    status (not closed) → type is classified as health → file (type, size 16 MB, content).
  - `IClinicAccess.AnyAsync` **ignores 56**, so holding only 56 never opens the clinic module or its sidebar entry.
  - The form appears on the Student Affairs admission page only for holders of 56.
- **Enrolment**: `AdmissionService.EnrollAsync` calls `IClinicFileTransfer.MoveFromApplicationAsync` **inside its
  transaction**. The clinic file's owner changes from the application to the student, keeping the same row, stored bytes and
  hash. A failure rolls back, and the files stay with the application (tested).
- **Clinic route**: `/clinic/files/{id}` and `/clinic/student-documents/{id}` need `HealthDocumentsOpen` (55). They are
  **logged before the file is sent** and returned as an attachment with `no-store` and `nosniff`.
- **Existing files were not moved, copied, renamed or changed.**

### E. UI
- Built with the THRYD design layer (`thryd-system.css` cards, tabs and pills) and the module stylesheet
  (`health-clinic.css` for the Phase 1b section; `health-notices.css`).
- The clinic tabs are Overview, Students, Documents, Settings and Access log. Each tab shows only with its permission.
- Every state-changing action (end, approve, withdraw, revoke, classify, upload) uses the existing confirmation dialog.
- Missing values read "Not recorded". There are no placeholder screens. The development banner stays while real data is not
  approved.

## Database (migration `20261213221647_HealthClinicPhase1bRecords`)

- **Adds only**: `StudentDocumentTypes.IsHealthDocument` (nullable), and the tables `StudentHealthProfiles`, `HealthConditions`,
  `HealthRecordChanges` and `ClinicFiles`, with their indexes and check constraints.
- **Existing data is not changed.** Eight generated no-op `UpdateData` calls (IsHealthDocument = NULL on seeded types) were
  removed.
- **`Down` refuses** (THROW 50002, nothing dropped) while any profile, condition, change, clinic file or non-NULL
  classification exists. This is tested.
- **Applied only to `SchoolManagementDb_TestsErp` by the test fixture.** For the browser checks, the app ran against the same
  test database with `Database:MigrateOnStartup=false`.
- **Test fixture only** (`tests/.../DbFixture.cs`): it sets the seeded document types of its own database to "not health"
  (`IsHealthDocument = 0`), so the existing Student Affairs document tests keep running. This never runs against any other
  database. **On a real database every type starts NULL (protected) until the clinic reviews it** (see Owner actions).

## Security audit (self-review; not the independent review required by G14)

| Area | Finding |
|---|---|
| Authorisation | Every clinic action requires: the route constraint (404 when disabled), `ClinicGate` (403 unverified, `no-store`, `noindex`), the `StaffAccess` filter, and the service's own `EnsureAsync`. Unknown or out-of-reach records return 404, not 403, so existence does not leak. Cross-record ids (a condition of another student, a consent of another student) are checked in the query |
| Clinical text exposure | Condition names and encrypted fields are read only in clinic services, after the consent check. Staff surfaces call `IHealthNoticeService`, which projects only notice, action, severity and the epinephrine flag. Tests confirm the condition name never appears in the five places, the reveal JSON or the print page |
| Encryption | Encrypted fields and files use the Phase 1a cipher with row-bound associated data. No key, path or ciphertext is sent to the browser. **The cipher is still not independently reviewed (G14).** |
| Logging | Every clinical view, notice display, reveal, print and file open is logged. There is no clinical text in the logs or in the activity entries. Logging fails closed. No `ILogger` call in the clinic code writes clinical values |
| Files | Downloads are attachments with `nosniff` and `no-store`. Nothing is served from `wwwroot`. Uploads are limited to 16 MB with a type and content check |
| CSRF / XSS | Every POST action (10 of 10) carries `[ValidateAntiForgeryToken]`. Razor encodes output, and the notice dialog uses `textContent` |
| Student Affairs | No content path for protected types (`OpenAsync` returns null; no link is rendered). Permission 56 opens nothing and does not count as clinic access |
| Residual risks | The interaction registry is held in memory: a restart or a second server instance logs displays again (more logging, never less). File names and notes of health documents are visible to Student Affairs by the owner's decision (O13, recorded risk). Reach for subject teachers is not possible because the timetable has no teachers |

## Interpretations taken (for the owner's review)

1. **"Floor Management class views"** means the Floor Management movement table (`_MovementTable`) in live and floor modes.
   The history mode shows past movements and has no icon.
2. **"Class roster"** means the Class Details roster (`/classes/{id}`). The school-wide `/students` list has no icon, because
   it is not a per-class view.
3. **Break-glass** (Phase 1a) still opens the access log path only. It was not extended to the health record page; doing so is
   a separate decision.

## Owner decision needed (blocker, isolated; nothing was built for it)

**Uploading a health document for an already-enrolled student.** Revision 4.1 gives permission 56 for admission uploads only.
There is no approved clinic permission for adding a health document to an enrolled student. Today an enrolled student's health
document can only be marked "received" on paper in Student Affairs. Decision needed:
- which permission allows it (a new one, or `ProfilesManage` 21);
- whether a consent is required first.

## Gates (none passed by this work)

G4 (consent wording), G7 (Student Affairs metadata risk), G14 (independent cryptographic review) and G15 (individual Super
Admin identity) are **not passed**. `HealthClinic:RealDataApproved` stays false. **No real medical data may be entered.**

## Owner actions before any live use (not done, not authorised)
1. Review this record and the two SQL scripts.
2. Rehearse the migration on a restored copy, take a verified backup, and apply only with approval.
3. After it is applied, every existing document type is **not assessed (protected)** until the clinic classifies it in
   Settings. Student Affairs files of those types will not open in Student Affairs until then.
4. Resolve the decision above, and the gates.

## Files

**New**
- `Entities/HealthClinicRecords.cs`
- `Data/SchoolDbContext.HealthClinic.cs` (Phase 1b section)
- `Data/Migrations/20261213221647_HealthClinicPhase1bRecords.cs` and `.Designer.cs`
- Services in `Services/HealthClinic/`: `HealthProfiles.cs`, `HealthConsents.cs`, `HealthNotices.cs`, `HealthNoticeUi.cs`,
  `HealthDocuments.cs`; `Services/StudentAffairs/GuardianConsentRules.cs` (rules shared by both modules)
- `Controllers/HealthClinicRecordsControllers.cs`
- Views in `Views/HealthClinic/`: `_StudentHead`, `Students`, `Record`, `ProfileForm`, `ConditionForm`, `Consents`,
  `ConsentForm`, `Documents`, `ApplicationDocuments`, `Settings`, `ClassifyForm`, `NoticePrint`, `_HealthNoticeHost`
- `wwwroot/css/health-notices.css`
- `wwwroot/js/health-notices.js`
- Tests: `tests/.../HealthClinicRecordsTests.cs` (16), `tests/.../HealthClinicPagesTests.cs` (3)
- `docs/erp/sql/HealthClinicPhase1bRecords_Up_idempotent.sql` and `_Down_idempotent.sql`

**Changed**
- Services:
  - `ClinicAccess.cs` (permission 56, `AnyAsync` ignores it);
  - `ErpFoundation.cs` (`ISensitiveAccessBatchLogger`);
  - `ClinicCrypto.cs` (`DeleteUnsaved`);
  - `ConsentService.cs` (uses the shared rules);
  - `StudentDocumentService.cs`;
  - `AdmissionService.cs`.
- `Entities/StudentAffairs.cs` (`IsHealthDocument`)
- `Data/Migrations/SchoolDbContextModelSnapshot.cs`
- `Program.cs` (service registrations)
- Views:
  - `Views/HealthClinic/_Head.cshtml` and `Index.cshtml`;
  - the five notice places: `Attendance/_SessionRegister`, `Arrivals/_Daily`, `Students/_Table`,
    `FloorAudit/_MovementTable` and `Students/_StudentHeader`;
  - `StudentAffairs/StudentDocuments.cshtml` and `Admission.cshtml`;
  - `Shared/_Layout.cshtml` (stylesheet and script links).
- CSS and JS: `wwwroot/css/health-clinic.css`, `student-affairs.css`, `wwwroot/js/floor-audit.js` (interaction header).
- `tests/.../DbFixture.cs` (clinic storage and key folders for tests; test-DB classification).
- **Not changed:** `appsettings.json`, the Phase 1a migration, and the real-data flags.

## Stop point
Phase 1b is complete. **Phases 1c, 1d and 1e are not started.** Waiting for the owner's review.
