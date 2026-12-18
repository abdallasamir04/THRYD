# Health & Clinic — Phases 1c, 1d and 1e implementation record

> **Superseded in part (18 Dec 2026):** Health & Clinic no longer uses field or file encryption, key rings, certificates, `RealDataApproved`, `SyntheticDataOnly` or a records lock; clinic records are stored like every other module's and reached through sign-in, permissions, consent and the access log. Current record: `docs/erp/HEALTH_CLINIC_NO_ENCRYPTION_2026-12-18.md`.

> **Status update, 15 December 2026: integrated into the main application, live migrated, real data still blocked.**
>
> | | Status |
> |---|---|
> | Deployed | Phases 1a–1e in the main THRYD application, with no separate demo application. `clinic-dev` stays as the isolated synthetic test environment. |
> | Migrated | `HealthClinicPhase1aFoundation`, `…1bRecords`, `…1cVisits` and `…1dCare` were applied to the live `SchoolManagementDb` after a rehearsal and a rollback rehearsal on restored copies. The new tables are empty. |
> | Enabled | `HealthClinic:Enabled=true`: a real School Administration module linking to `/clinic`. Clinical records are **locked** (`RealDataApproved=false`, database not synthetic). |
> | Locked | Visits, board, profiles, consents 6–7, medicines, injuries, sick notes, emergency cards, reports, documents, break-glass and staff notices. No clinic key is loaded. |
> | Legally blocked | Real medical data: gates G1–G15 are open. |
>
> The full record is in `HEALTH_CLINIC_PRODUCTION_ROLLOUT_2026-12-15.md`; what remains is in
> `HEALTH_CLINIC_PRODUCTION_READINESS_CHECKLIST.md`.
>
> Added in this step:
> - the records-locked mode (`HealthClinicOptions.RecordsLocked`, `ClinicAccess.AvailableWhileRecordsLocked`);
> - `HealthClinic:SyntheticDataOnly` with its database-name guard;
> - the production clinic key ring and the `clinic-keyring` command;
> - the opt-in Data Protection key ring;
> - `LinkedPersonSuperAdminPolicy` (individual Super Admin identity).
>
> §8's statements that the module is off and the live database untouched describe 14 December.

**Date:** 2026-12-14 (final verification the same day). **Status:** built in source and verified on the test database: build clean, full suite passing, browser checks passing (§9). **Not production-ready:** gates G1–G15 are open. **Scope:** the approved Phases 1c–1e of the Health & Clinic MVP (blueprint rev 4.1), built in source and
tested on the isolated test database `SchoolManagementDb_TestsErp` with synthetic data only.

**Not done, by instruction:**
- no Git command was run;
- the live database `SchoolManagementDb` was neither connected to nor changed;
- no migration was applied anywhere except the test database (by the test fixture, and the Up/Down checks in §9 run with an explicit test-database connection string);
- `MigrateOnStartup=true` was never used, and the old `bin/Release` build was never run;
- `HealthClinic:Enabled` and `HealthClinic:RealDataApproved` are still absent from `appsettings*.json`, so both are false;
- no real medical data was used.

**Gates G1–G15 stay open.** The module is still off in production.

Decisions applied (final, from the authorization): **O8 = Guardian**, **O20 = minimal operational record**, **one configured
clinic area**. Exclusions honoured:
- no medication stock or inventory of any kind;
- no Daily Clinic Checklist;
- none of the other listed Phase 2/3 features (vaccinations, screenings, IHCPs, parent portal, trip mode, KPI dashboards and the rest).

---

## 1. Phase 1c — visits, board, Floor Management, return, send home

| Area | What was built | Files |
|---|---|---|
| Settings | One configured clinic area (`HealthClinic.ClinicAreaId`), valid only if active, Facility and Nurse room. Never auto-created or auto-chosen; a missing or invalid area shows a configuration state. Also: complaint categories, accepted certificate issuers, sick-leave deadline, emergency numbers (all optional, typed by the school). | `Services/HealthClinic/ClinicSettings.cs`, `Views/HealthClinic/ClinicSettings.cshtml` |
| Visits | Check-in (one open visit per student, enforced by a unique filtered index); CV serial; clinical part (consent-gated, encrypted, history of changes); vital signs (plausibility ranges only, no interpretation, strike-through instead of delete); move; guardian contact (a recorded statement, THRYD sends nothing); close (a head injury requires a guardian contact); lock after close, with correction by `VisitsCorrect` and a reason; void with a reason. | `Entities/HealthClinicVisits.cs`, `Services/HealthClinic/ClinicVisits.cs`, `Controllers/HealthClinicVisitsControllers.cs`, views `Board`, `_Board`, `Visits`, `CheckIn`, `Visit` |
| O20 | Without a valid `ClinicRecords` consent the visit is a minimal operational record (`RecordedWithoutConsent`). The database refuses clinical values on it (`CK_ClinicVisits_OperationalOnly`). No inferred consent, no vital-interest path. | same |
| Board | "Currently in clinic": names, classes, times and status only; search and filters; 30-second refresh; on-the-way list only when the clinic area is valid; lesson exits shown as counts only. Every load is written to the access log. | `wwwroot/js/health-clinic.js` |
| Floor Management | The movement table shows "In the clinic since / Left the clinic / Seen in the clinic" times only, and only when the module is on and the request is verified. Return to class is confirmed once, at server time, through `StudentMovementService.ConfirmReturnFromClinicAsync`. Closing a visit never returns a movement, and no attendance is changed. | `Services/FloorAudit/StudentMovementService.cs` (+1 method), `Views/FloorAudit/_MovementTable.cshtml` |
| Lesson register (§7 E) | A neutral chip under the school-attendance chip: "In clinic since 10:12", "On the way to the clinic · left 10:05" (open movement to the clinic area, no visit yet) or "Was at the clinic 10:12–10:40". Times only, no complaint. Empty while the module is off or the request is unverified. **No mark is suggested or changed, and no alert is cleared automatically.** The blueprint's E.2 (suggesting Excused 4) and E.3 (auto-clearing `AbsentFromSession` alerts) change Attendance behaviour, so they are left for the owner (§7). | `IClinicPresenceService.ForStudentsAsync`, `Views/Attendance/_SessionRegister.cshtml`, `wwwroot/css/operations.css` |
| Send home (O8) | Requires a guardian contact with outcome *Reached*. Creates a Student Affairs `DismissalRequest` (Channel = Clinic, ED serial) inside the clinic transaction through `DismissalService.CreateFromClinicAsync`. The pickup guardian must be linked, allowed to pick up and not restricted. The visit becomes *Awaiting pickup*, and **the student is not departed until Student Affairs records Released**. Rejected or cancelled requests send the visit back to *In clinic* with a warning; a new request can then be made. No new pickup categories. | `Services/StudentAffairs/DismissalService.cs` (+1 method) |
| Migration | `20261214043448_HealthClinicPhase1cVisits`: creates ClinicVisits, ClinicVitalSigns and ClinicVisitEvents only. Its Down refuses (THROW 50003) while any row exists. | `docs/erp/sql/HealthClinicPhase1cVisits_{Up,Down}_idempotent.sql` |

## 2. Phase 1d — medication, error reports, injuries, sick leave, attendance excuses

| Area | What was built |
|---|---|
| Medication orders | Recorded as written (no suggested dose); prescription and consent scans stored as encrypted clinic files. Saved as *Waiting for authorization*; only `MedicationsAuthorize` (31) activates. Activation refuses an order that is incomplete (prescriber, guardian consent and date, original package and label check), past its end date, or has an expired label. The database refuses an active order without these (`CK_MedicationAuthorizations_Active`). Suspend and end need a reason. **Authorization is never inferred.** |
| Allergy check | Reads the student's active allergies only while the `ClinicRecords` consent is valid; otherwise it shows "allergy check unavailable" (never "clear"). A match needs `MedicationsOverride` (32) and a reason, both to authorize and to give. |
| Administration record (MAR) | Outcomes: Given, Refused, Absent, Unavailable, Held, Missed, **NotCompleted**, **GivenLate** (the nurse's judgement; no time threshold invented). Given or late needs all five rights. A note is required for held, missed, late and not completed. Scheduled doses must match the order's schedule. **One record per scheduled dose and one per form submission**, both enforced by unique indexes. Interval and daily maximum come from the order and need a reason to pass. **No edit and no delete**: a correction is a new row (`CorrectsId`) and always opens a medication error report in the same transaction, so errors cannot be omitted. **No stock or quantity column exists.** |
| Controlled medicines | Administration is **unavailable** and the page explains why: the school's witnessing and storage procedure is not defined. Orders can still be recorded. |
| Standing orders | `StandingOrdersManage` (33): copied from the doctor's signed order. Approving doctor, signature date (not in the future) and validity dates are required; revoke needs a reason. A dose needs the order valid today and a valid **purpose 7** (standing medication) consent. No protocol or dose is stored in code. |
| Medication error reports | MAE serial; reported with 34, reviewed with 35; facts, immediate response, review, follow-up, and "informed" statements (doctor, principal, guardian; THRYD sends nothing). No fault or blame field; nothing is copied to Behaviour, HR or Incidents. |
| Injury reports | INJ serial. Operational facts (time, place, area, activity, supervisor, witnesses) are always recordable. Clinical facts (type, severity, body parts, how it happened, first aid, head injury, hospital referral) only with the consent (O20); lists come from the blueprint and no severity is inferred. Draft → submit (locked) → review (41) → close. One report per visit. **Incident link by reference only**: draft incidents, unknown references and incidents that do not list the student all get one identical answer. No incident is created and nothing is copied. The incident page shows only the linked INJ number(s), and only when the module is on. |
| Sick-leave certificates | SLC serial. Intake (50) records dates, issuer type and name, certificate number and channel, plus an encrypted scan. Intake staff see only what they handed in that is still waiting, and cannot open it again. Review (51) sees everything, with warnings (late against the configured deadline, issuer not on the configured list, overlap); these are warnings only. No diagnosis is recorded. Duplicate certificate numbers per student are refused (unique filtered index). The scan opens only with 51 and is logged as a Download. |
| Attendance excuses | Owned by Attendance (`Services/AttendanceExcuses.cs`, `/attendance/excuses`). Accepting a certificate creates a **Pending** excuse holding only dates, reason category and the SLC number. **Never auto-approved; no arrival or lesson record is changed.** One live excuse per certificate (unique filtered index). Approve, reject and revoke are for a verified Super Admin only until O6 is decided. An approved excuse ends a consecutive-absence streak in `AttendanceAlertService` and clears its alert, naming the certificate. Revoking brings the alert back. With no approved excuses, alert behaviour is unchanged. |
| Migration | `20261214050628_HealthClinicPhase1dCare`: creates 8 tables only (MedicationAuthorizations, StandingOrders, MedicationAdministrations, MedicationErrorReports, InjuryReports, InjuryWitnesses, SickLeaveCertificates, AttendanceExcuses). Its Down refuses (THROW 50004) while any row exists. Review SQL: `docs/erp/sql/HealthClinicPhase1dCare_{Up,Down}_idempotent.sql`. |

## 3. Phase 1e — emergency card, daily clinic log, reports

**Emergency card PDF** (`EmergencyCardsPrint`, 60):
- Contacts (guardians, relationship, phone, emergency contact, may collect or restricted) and the configured emergency numbers are always on the card.
- Health information (active conditions with reaction, auto-injector location and staff action; active authorized medicines) appears only with a valid purpose 6 consent whose scope includes **EmergencyCard**. Otherwise the card says "Health information withheld: no consent for emergency-card use."
- Delivery:
  - built in memory and logged as **Print** before it is returned;
  - sent as an attachment with `no-store`;
  - never stored and never at a public URL;
  - contains no paths or keys.
- Every page footer reads "CONFIDENTIAL · printed by {account} · {time} · {reference}" (through the existing `PdfReport.FooterNote`; the shared PDF service is unchanged).
- The development banner is printed while real data is not approved.

**Watermark and footer on every clinic PDF** (blueprint §6.7; `ClinicPrintMarks`):
- a diagonal, semi-transparent watermark over every page: "CONFIDENTIAL · {account} · {school time} · {reference}";
- the footer: "Printed by {account} on {time}. Ref {reference}. Health record: handle under the school's health-records policy.";
- the watermark is a new optional `PdfReport.Watermark` property in the shared PDF service. It is null by default, so every non-clinic PDF is unchanged (all existing PDF tests pass).

**Emergency card additions (HC-71):**
- the emergency medical procedures consent (purpose 4, recorded by Student Affairs) prints status, guardian and date on every card. This is consent metadata, read the same way the 1b profile reads it;
- the blood group prints only inside the consented health section.

**Not printed:** the student photo, because the shared PDF service has no image section. See §7.

**Injury report PDF** (HC-69, §7 G.7; `GET /clinic/injuries/{id}/pdf`; `InjuriesReport` or `InjuriesReview`):
- only a submitted report prints; a draft returns 404, because it can still change;
- prints the operational facts, plus the clinical part only with a valid clinic-records consent (otherwise "Clinical details withheld");
- the incident appears as its reference only;
- blank signature lines for the nurse or doctor, the principal and the guardian. THRYD records no signature;
- the print is logged and `LastPrintedAt` set in one transaction before the document is returned.

**Overview counts** (HC-104 MVP subset; access matrix "Overview counts (S0)", `OverviewView`, Super Admin included). Today's numbers only, never a name:
- in the clinic now; waiting for collection; visits today;
- scheduled doses recorded out of due;
- medication errors open; injury reports to review; certificates to review.

**Daily clinic log** (`VisitsView`, 11):
- The day's visits with times, status and outcome.
- The complaint category is shown only for visits recorded with, and still covered by, the consent.
- Dose counts appear only for medication permissions, and the injury count only for injury permissions.
- PDF print, logged.
- This is a log of visits, not the excluded Daily Clinic Checklist.

**Reports** (`ReportsView`, 70; PDF needs `ReportsExport`, 71). Counts only, over at most one year:
- visits by class;
- by complaint category (only consented visits; the uncounted number is shown);
- outcomes;
- sent home, which counts only collections confirmed by Student Affairs;
- medication administration, with corrected records counted once;
- medication errors by kind and by review state;
- injuries by place and by state;
- sick-leave certificates, including late ones;
- attendance excuses.

The export is logged as **Export**.

## 4. Security and governance checks (all in tests unless marked)

1. **Super Admin by role alone:** opens no visit, board, medication, injury, sick-leave, print or report page. They hold only 1/75/80, as before. There is a test for each phase.
2. **Signed-in account required:** unverified requests are refused, and with the module off every new route is 404.
3. **No default staff access:** staff without clinic grants get 403 everywhere. The Attendance excuse page is refused to clinic staff.
4. **Consent is never bypassed:** O20 is enforced in service and database; the allergy check is reported unavailable rather than clear; emergency-card health information is withheld; report categories are counted only with consent.
5. **Encryption:** every new clinical free-text field uses `ClinicFieldCipher` with row-bound context. Tests confirm ciphertext at rest for a medication error description and injury first aid. The history of changes is in `HealthRecordChanges` (encrypted).
6. **Audit:**
   - the access log is written for every list, detail, print, download and export, after the service's own save;
   - the activity log holds no clinical text.
7. **Student Affairs boundary unchanged:**
   - Student Affairs still receives no health-file content, preview, URL, path or key;
   - permission 56 is unchanged;
   - no permission 57 was introduced;
   - no new consent purpose or scope;
   - existing health files are untouched.
8. **No stock** columns or operations; **no** Daily Clinic Checklist.

## 5. Existing code touched (minimal)

| File | Change |
|---|---|
| `Data/SchoolDbContext.cs`, `Data/SchoolDbContext.HealthClinic.cs` | hook the new configuration partials |
| `Services/StudentAffairs/DismissalService.cs` | `CreateFromClinicAsync`; must run inside the clinic's transaction |
| `Services/FloorAudit/StudentMovementService.cs` | `ConfirmReturnFromClinicAsync` |
| `Services/AttendanceAlertService.cs` | approved excuses end streaks; clear-text names the certificate |
| `Views/FloorAudit/_MovementTable.cshtml` | clinic presence times |
| `Views/Attendance/_SessionRegister.cshtml`, `wwwroot/css/operations.css` | clinic presence chip in the lesson register (times only) |
| `Views/Attendance/Excuses.cshtml` (new) | status filter uses "Waiting" and scrolls inside itself on narrow screens (fixed after the 375 px browser check) |
| `Services/Pdf/PdfReport.cs`, `Services/Pdf/PdfExportService.cs` | optional `Watermark`, null by default, so existing PDFs are unchanged |
| `Controllers/HealthClinicControllers.cs`, `Views/HealthClinic/Index.cshtml` | overview counts |
| `Views/Behaviour/Incident.cshtml` | read-only linked INJ number line |
| `Views/HealthClinic/_Head.cshtml`, `_StudentHead.cshtml`, `Settings.cshtml` | tabs, emergency-card link, settings card |
| `wwwroot/css/health-clinic.css` | 1c/1d/1e blocks appended |
| `Program.cs` | DI registrations |

## 6. Tests and browser checks

**New tests: 40.** The suite went from 1,057 to 1,097.

| Class | Facts |
|---|---|
| `HealthClinicVisitsTests` | 15 |
| `HealthClinicCareTests` | 16 |
| `HealthClinicPrintTests` | 3 |
| `HealthClinicPagesTests` | +6 (from 3 to 9) |

What they cover:
- 1c: visits, board, Floor Management presence, send home, lesson-register presence, overview counts;
- 1d: medication, MAR, error reports, injuries, incident link, sick leave, attendance excuses;
- 1e: emergency card (incl. purpose 4 and blood group), daily log, reports, injury PDF;
- every printout's no-store and attachment headers, the Super Admin 403s and module-off 404s.

**Browser checks.** Test app on `SchoolManagementDb_TestsErp`, Development environment, migrations off, module on for the process only, Edge.

Two test accounts were used, each given a random password that was never shown and deleted afterwards:
- a staff account with every clinic permission;
- the test database's Super Admin.

The lesson-register check needed one synthetic lesson for today, added to the test database only.

Page loads: 23 pages at 375 × 812, 768 × 1024 and 1366 × 900 = **69 loads**.
- Clinic staff, 18 pages: overview, board, visits, a visit, daily log, medications, errors, standing order form, order form, injuries, an injury, injury form, sick leave, intake form, reports, clinic settings, student picker, student record.
- Super Admin, 5 pages: the lesson register, Floor Management movements, the incident page, Attendance excuses and the clinic overview.
- **Results: 69/69 HTTP 200, 0 pages with horizontal overflow, 0 elements past the viewport edge, 0 console errors.**

**Functional checks: 15/15 passed:**
- a duplicate check-in is refused with a message;
- a draft injury has no print button; a submitted one does;
- an empty medication-error form shows validation;
- clinic staff are refused Attendance excuses (403) and the incident page (403);
- the lesson register shows "In clinic since" with no complaint text;
- the overview shows counts to the Super Admin;
- the Super Admin is refused the board, the injury PDF and the emergency card (403);
- the incident page shows only the linked INJ number.

**PDF downloads: 4/4** (emergency card, daily log, report, injury report): HTTP 200, `application/pdf`, attachment, `no-store`, valid `%PDF`.

**Defects found by the browser checks and fixed:**
- the stats row touched its card edge;
- the excuses filter widened the page at 375 px.

The first round's check-in also exposed a script assumption: the page correctly refuses a second open visit, so the script now treats that refusal as the expected result. That was not a product defect.

## 7. Open items (not closed by this work)

> **Update 15 Dec 2026 (Phase 1f, owner directive "Full Functionality").** O6, O7, O9, the controlled-medicine procedure, E.3, the F.4 and D.6 labels and the emergency-card photo below are **resolved and implemented**; E.2 is deliberately not built. See blueprint §0.6 and `HEALTH_CLINIC_FULL_FUNCTIONALITY_2026-12-15.md`. The list below is kept as written on 14 Dec 2026.

- **O6:** who approves attendance excuses (interim: verified Super Admin only).
- **O7:** a sent-home excuse for the rest of the day (not created).
- **O9:** incident roles and disclosure (any role on the incident qualifies; one generic refusal).
- **Controlled-medicine procedure:** administration stays unavailable until defined.
- **O14:** per-student medicine counts. None are recorded; stock belongs to Inventory & Assets.
- **Legal and governance:** all gates G1–G15, the key-ring issue (H-1…H-5), and the break-glass and identity residuals stay open. **Independent cryptographic review has not been done.**
- **Lesson register E.2/E.3 (owner decision):** suggesting lesson-level Excused for a student at the clinic, and auto-clearing `AbsentFromSession` alerts that overlap a visit, are not built. Both change Attendance behaviour automatically, and the authorization requires no automatic attendance change. Consequence: a teacher who marks a student at the clinic Absent still raises the existing alert, and the presence chip shows why.
- **Emergency card photo:** not printed, because the shared PDF service has no image section. Adding one is a shared-service change for separate approval.
- **"Left early (clinic)" on lessons after a release (§7 D.6)** and **"Absent (excused – medical)" labels across Attendance, Student Affairs and the Student Portal (§7 F.4):** not built. Approved excuses currently affect consecutive-absence alerts only, and the label work touches several existing modules.
- **In-app notices for medication errors (HC-58):** THRYD has no notification infrastructure. The overview's "Medication errors open" count is the in-app signal, and the "informed" fields on the report record who was told. No message is sent.
- **Mobile tabs:** with every permission there are 13 tabs. They scroll inside the existing tab strip (scrollbar hidden, unchanged 1a design).

## 8. Before any of this can reach live (exact steps; each needs the owner's approval)

1. Owner review of this record, of the open items in §7 and of the three pages that changed in other modules: lesson register, Floor Management movements and the incident page.
2. Restore a copy of the live database under a `SchoolManagementDb_*` rehearsal name. Run `docs/erp/sql/HealthClinicPhase1a…`, `…1b…`, `HealthClinicPhase1cVisits_Up_idempotent.sql` and `HealthClinicPhase1dCare_Up_idempotent.sql` in order on the copy (or one start against the copy with `--Database:MigrateOnStartup=true`). Check that the schema matches and that existing data is untouched.
3. Take a verified backup of the live database: instance `Backup` folder, then `RESTORE VERIFYONLY`, then copy. Uploaded files under `App_Data/` are not in the `.bak` and need a separate copy.
4. Apply the same reviewed scripts to live (or one start with `--Database:MigrateOnStartup=true`), with `HealthClinic:Enabled` left false.
5. Do not set `HealthClinic:Enabled` until the governance gates allow it. Do not set `RealDataApproved` until **all** gates G1–G15 are closed: key ring (H-1…H-5), independent cryptographic review (G14), individual Super Admin accounts (G15), and the legal items Q-L1…Q-L9.
6. Before merging to `main`, settle O19 (publishing from `main` runs migrations).

## 9. Verification results (2026-12-14)

**Build.** `dotnet build SchoolManagement.sln` (SDK 9.0.318, `ArtifactsPath=E:\noo\_thryd_build`, single node): **0 errors**. Only the warnings that were already there: EF1002 in the test-data seeders, CS8602 `AccountCore.cs:181`, CS7022 `DutyService.cs:48`.

**Model vs migrations (offline):** `dotnet ef migrations has-pending-model-changes` reports "No changes have been made to the model since the last migration."

**Migration Up/Down, on `SchoolManagementDb_TestsErp` only** (explicit `--connection`, `Database__MigrateOnStartup=false`):

| Step | Result |
|---|---|
| Roll back to 1b with clinic data present | Refused: `THROW 50004` ("…cannot be rolled back… Nothing was changed"). History (62 rows), tables and row counts unchanged |
| 1d tables emptied (synthetic rows), visits still present | 1d Down ran, then 1c Down refused with `THROW 50003`. EF rolled the whole update back: 1d is still the latest, its tables and the visit row intact |
| All clinic rows emptied, roll back to 1b | 11 tables (3 from 1c, 8 from 1d) removed; the 1b tables (`StudentHealthProfiles`, `HealthConditions`, `ClinicFiles`) untouched |
| Up to `HealthClinicPhase1dCare` | All 11 tables back |

**Tests on `SchoolManagementDb_TestsErp`:**

| Run | Command / filter | Result |
|---|---|---|
| Baseline, before any change | `dotnet test tests/SchoolManagement.Tests` | 1,057 total, 1,057 passed, 0 failed, 0 skipped, 8 m 37 s |
| Interrupted run (earlier session) | full suite | stopped by the session under memory pressure at 2 m 45 s; it had shown one real failure (a 1c test left a synthetic period active), since fixed |
| Full suite on the build before the review fixes | full suite | 1,093 / 1,093 passed, 17 m 33 s |
| Targeted, review fixes | HealthClinic*, PDF, attendance, incident, floor, timetable classes | 212 run: 211 passed, 1 failed (the new injury-PDF test expected a straight apostrophe; PDF text extraction returns ’). Test expectation corrected, then `HealthClinicCareTests` 16/16 |
| **Full suite on the review fixes** | full suite | **1,097 total, 1,097 passed, 0 failed, 0 skipped, 7 m 18 s** |
| After the excuses-filter fix | HealthClinicPagesTests + AttendanceTests | 44/44 |
| **Full suite on the final build** | `dotnet test tests/SchoolManagement.Tests` (THRYD_TEST_DB=SchoolManagementDb_TestsErp) | **1,097 total, 1,097 passed, 0 failed, 0 skipped, 8 m 49 s** (14:40–14:49) |
