# THRYD Student Affairs: P1 functional completion (2026-12-13)

**Requirements source:** `C:\Users\user\Downloads\STUDENT_AFFAIRS_RESEARCH.md` (read only; not moved or changed).

**Scope:** functional work only. The saf-* design, `student-affairs.css` and `student-affairs.js` are unchanged. New pages reuse the existing classes.

**Where it ran:** built and tested on `SchoolManagementDb_TestsErp` with synthetic data, rehearsed on restored copies, then **migrated to live on 13 Dec 2026 at 19:06** with the owner's approval (section 4).

**Status (13 Dec 2026, after the live migration):** the matrix below is the state at completion; nothing in it has changed since. Full suite 994/994. The owner and legal items in sections 2–3 are still open.

## 1. Traceability matrix

Status values used below:
- **Verified**: implemented and verified by automated tests.
- **Partial**: partially implemented.
- **Owner**: requires an owner decision.
- **Legal**: requires legal verification.
- **Not impl.**: not implemented.

| Requirement | Current implementation | Evidence (files) | Status | Missing work | Priority |
|---|---|---|---|---|---|
| **P1.1 Age on 1 October of the admission year** | Uses the configured month-day, or 1 Oct when none is set. Takes the occurrence nearest the year's first day (earliest quarter start; otherwise 1 Sep of the year in the name). Fixed: 2026-27 (starts 4 Oct) gave 1 Oct 2027. | `ComplianceRules.cs` `AdmissionAge`; `StudentAffairsCalculations.cs` `ReferenceDateFrom` | Verified | — | P1 |
| Per-grade, configurable rules | `AdmissionAgeRules` table, one per grade: min/max in months (inclusive), a mandatory source, notes, active flag, row version. Settings → Admission age rules. No rule ships. | `StudentAffairsCompliance.cs`, `StudentAffairsAdmin.cs`, `AgeRuleForm.cshtml`, `Settings.cshtml` | Verified (values: Owner) | The owner enters the ranges for each grade (Q11). | P1 |
| Calculated age, result and explanation | The admission page shows the age, the outcome badge and a sentence. The outcomes are Eligible, Below, Above, Needs review (no DOB or reference), or Not configured (no rule; nothing is blocked). | `AdmissionService.GetAsync`, `Admission.cshtml` | Verified | — | P1 |
| Authorised override (reason, user, time, audit) | Uses the new permission `AdmissionsAgeOverride (14)`. A reason is required. The record keeps the user, staff id, UTC time, reason and an outcome snapshot, plus an activity entry. Approve, Offer and Enrol are refused while an override is needed. | `AdmissionService.OverrideAgeAsync/AgeBlockAsync/MoveAsync/EnrollAsync` | Verified | — | P1 |
| No silent rejection or change; no invented DOB | No existing record is changed. A missing DOB gives "Needs review", not a guessed age. | same | Verified | — | P1 |
| Age exceptions (for example G1 at 5.5 years) | Handled through the override with a reason. Not encoded as a rule. | — | Owner / Legal | Owner decision Q11 | P2 |
| **P1.2 Separate custody, educational guardianship, primary contact, pickup and restriction** | These were already separate fields. Educational guardianship now needs a basis: legal evidence (an EducationalGuardianship or CourtOrder record for this guardian and student, not rejected or withdrawn), or a school decision with a note (new permission `GuardianshipConfirm (37)`). | `GuardianService.SaveLinkAsync`, `GuardianLinkForm.cshtml` | Verified | — | P1 |
| Evidence link with reference, dates, review and expiry | The link points to `GuardianLegalEvidence` (case number, issue, effective and expiry dates, review state). Authority is derived on each check: pending, not yet in effect, expired, rejected or withdrawn, or review overdue. | `ComplianceRules.cs` `EducationalAuthority` | Verified | — | P1 |
| Never assumed from custody, primary contact, living together or pickup | Evaluate returns NotHolder unless the flag and its basis are recorded. | tests | Verified | — | P1 |
| Authority check before withdrawal or transfer | Checked on create and again on approve. Otherwise an override with a reason (new permission `WithdrawalsAuthorityOverride (44)`) is stored on the withdrawal and in its timeline. The state at the time of request is snapshotted. | `WithdrawalService`, `Withdrawal.cshtml`, `WithdrawalForm.cshtml` | Verified | Transfers are the withdrawal type "Transfer to another school". There is no separate transfer workflow. | P1 |
| History | Changes to the basis are written to the student's and the guardian's activity timelines. Evidence keeps its own history. | `GuardianService` | Verified | — | P1 |
| **P1.3 Consents** with all the required fields | `GuardianConsents`: purpose, status, wording version (required) and text, date, method, recorder, optional signed copy (SHA-256), revocation date, time, user and reason, and the superseded chain. | `ConsentService.cs`, `StudentConsents.cshtml`, `ConsentForm.cshtml`, `Consents.cshtml` | Verified | — | P1 |
| Separate purposes | Five purposes. One current answer per purpose, enforced by a filtered unique index. | migration | Verified | — | P1 |
| States missing, pending, granted, declined, revoked | Missing is derived, never stored. | `ConsentLabels` | Verified | — | P1 |
| Revocation and history | Only a current Granted answer can be revoked, with a date between the answer date and today and a reason. A new answer supersedes the old one, which is kept. | tests | Verified | — | P1 |
| Restricted access and audit | `ConsentsView (100)` and `ConsentsManage (101)` with stage reach. Viewing a student's consents or opening a signed copy is written to `SensitiveAccessLogs`. Changes go to the activity log. | | Verified | — | P1 |
| Guardian authorisation | The guardian must be a current guardian of the student. The form warns when the guardian is not recorded as a legal or educational guardian. | | Verified (rule: Legal) | Who may consent, the lawful basis and age thresholds: data-protection owner (Q15 to Q17). | P1 |
| No invented historical consents | Nothing is backfilled. Every student starts at "Not recorded". | | Verified | — | P1 |
| **P1.4 General enrolment register**: number, Arabic name, DOB, guardian, dates, reason, year, grade, class, status | `EnrollmentRegister` (number, student, source, joined date, year, grade and class at entry, left date, leaving reason, withdrawal, notes, assigned by and at). The other columns are read live. | `EnrollmentRegisterService.cs`, `Register.cshtml` | Verified | — | P1 |
| Unique, never reused, no renumbering, concurrency-safe | `MERGE … WITH (HOLDLOCK)` on the counter row (`REGISTER`, year 0) inside the saving transaction. A rolled-back number is returned. Unique indexes on number and student. No MAX+1. There is no edit or delete path. | | Verified (concurrency test with 6 parallel assignments) | — | P1 |
| Existing students | Listed under "Without a number". "Give the next number" works one student at a time (`RegisterManage 111`). No bulk numbering. Unknown join date and entry grade or class stay empty. | | Verified | Numbering order and transfer of the paper register: owner (Q10) | P1 |
| New students | Numbered at enrolment from Admissions, in the same transaction. | `AdmissionService.EnrollAsync` | Verified | — | P1 |
| Withdrawal history | Completing a withdrawal records the left date, reason and withdrawal id. The number is kept. | `WithdrawalService.CompleteAsync` | Verified | — | P1 |
| Filters, pagination | Year, grade at entry, current class, status, and name or number; 50 rows per page. | | Verified | — | P1 |
| Printable Arabic register | QuestPDF A4 landscape, right to left: official header, filters, printed at and by, entry count, "صفحة X من Y". Printing is logged (`RegisterExport 112`). | `RegisterPdf` | Verified (bytes are a PDF) | Official layout of the ministry form: owner (Q10). Visual check of the PDF not done. | P1 |
| **P1.5 Document types** added | Proof of residence, health insurance card, educational guardianship order, equivalency or placement decision, inclusion committee decision, previous-school financial clearance. Inserted by guarded SQL, as optional. The previous school's card was already type 5. | migration `StudentAffairsP1Compliance` | Verified | Which ones are required: owner | P1 |
| Computer-issued birth certificate indicator | `RecordsComputerIssued` is set on type 1. The upload form asks yes / no / not recorded, and the checklist shows the answer. | | Verified | — | P1 |
| Conditional applicability and requirement levels | Always; TransferIn (a previous school is recorded); NonFatherEducationalGuardian (a current educational guardian is not the father); CaseByCase (a document or follow-up has been started). Types that do not apply show Not applicable with the reason and are not counted. | `StudentCompleteness.Applicability` | Verified | — | P1 |
| States pending, missing, received, verified, expired, rejected, not applicable | These existed already: Pending, Missing document or Not recorded, Awaiting verification (received), Verified, Expired, Rejected, Not applicable. | | Verified | — | P1 |
| Responsible department | Already existed. Also shown when a document is rejected, expired or not recorded. | | Verified | — | P1 |
| Never fake receipt or verification | Receipt needs a file or a ticked paper copy. Verification is a separate permission. Rejection needs a note. | | Verified | — | P1 |
| **P1.6 Fees never block exams, attendance or certificates** | No check existed anywhere, and none was added. Policy is in `FinancialEligibility`. A reflection test proves only the Record and Indicators services read finance. A certificate is issued with no finance check. | `ComplianceRules.cs`, Settings → Fees and eligibility | Verified | — | P1 |
| No application, interview or file-withdrawal fees | None exist. The test asserts there are no fee fields on applications. | | Verified | — | P1 |
| Read-only finance boundary | `IStudentFinanceStatusSource` has only `StatusAsync`. | | Verified | A Finance module does not exist. | P1 |
| Clearance still works | The existing test with a blocking department still passes. | `StudentAffairsTests` | Verified | Whether the transfer file may be held for fees: Legal | P1 |

## 2. Owner decisions (blocking or shaping use)

1. **Licence type and governing rules** (Q1): private vs international affects the age rules and forms.
2. **Age ranges and exceptions** per grade (Q11): THRYD has the mechanism but no values.
3. **Attendance warning policy:** unchanged; the attendance module's rules still apply. Thresholds and letters need a decision.
4. **Data protection officer, consent wording and versions** (Q15 to Q17), and who may consent for which purpose.
5. **Inclusion students:** when the inclusion decision is required; currently case by case.
6. **Register format and numbering** (Q10): the first number (Settings), the order for existing students, the paper register, and the official print layout.
7. **Official forms:** the certificate and register layouts are THRYD's, not the ministry's printed forms.
8. **Financial clearance:** whether the Finance department blocks clearance (a per-department setting) and whether the file may be held (legal).
9. Which of the new document types are required, and which department is responsible for each.

## 3. Legal verification items

- Educational guardianship evidence types and their review (Child Law art. 54): what counts as sufficient.
- Lawful basis for each consent purpose, the age of consent, and health data (Personal Data Protection Law 151/2020).
- Holding the transfer file or clearance for unpaid fees (decree 420/2014 art. 13/e, 32): encoded as "needs legal review", and THRYD does not hold the file.
- Age exceptions (for example 5.5 years for G1) and the reference date if a year deviates from 1 October.

## 4. Migration `20261213143831_StudentAffairsP1Compliance`

Review script: `docs/erp/sql/StudentAffairsP1Compliance.sql`. This is the **idempotent** EF script (`dotnet ef migrations script 20261212232433_StudentAffairsGuardianship StudentAffairsP1Compliance --idempotent`), the only form that runs in sqlcmd; the plain form fails because SQL Server compiles the whole batch first. The rollback script is generated the same way in reverse; its rollback-tested copy is in the rehearsal folder (`scripts\down_StudentAffairsP1Compliance_idempotent.sql`). Live was migrated by one application start with `--Database:MigrateOnStartup=true`, as for StudentAffairsGuardianship.

**New tables**
- `AdmissionAgeRules`: unique Grade; check constraint `CK_AdmissionAgeRules_Range`.
- `GuardianConsents`
  - FKs to Students and Guardians: NO ACTION.
  - Check constraints: Purpose, Status, Method, Revoked, Answered.
  - Indexes: filtered unique `IX_GuardianConsents_OneCurrent (StudentId, Purpose) WHERE SupersededAt IS NULL`, plus (Purpose, Status) and GuardianId.
- `EnrollmentRegister`
  - FKs to Students, AcademicYears and StudentWithdrawals: NO ACTION.
  - Unique indexes on RegisterNumber and StudentId.
  - Checks: Number > 0; Source 1 to 2.

**New nullable columns**
- `StudentGuardians`: EducationalGuardianshipBasis, EvidenceId (FK to GuardianLegalEvidence, NO ACTION, indexed), DecidedBy, DecidedAt, Note. Check `CK_StudentGuardians_EducationalBasis`.
- `AdmissionApplications`: AgeOverrideAt, By, ByStaffId, Reason, Outcome. Check `CK_AdmissionApplications_AgeOverride`.
- `StudentWithdrawals`: RequesterAuthority, AuthorityOverrideReason, By, At. Check `CK_StudentWithdrawals_AuthorityOverride`.
- `StudentDocuments`: IsComputerIssued.

**New non-null columns with defaults**
- `StudentDocumentTypes.Applicability` (tinyint, default 1 = Always); check 1 to 4.
- `StudentDocumentTypes.RecordsComputerIssued` (bit, default 0).
- `StudentDocumentTypes.ApplicabilityNote` (nullable).

**Data changes**
- `UPDATE` on seeded document types 1 to 8 sets only the three new columns. Type 1 gets `RecordsComputerIssued = 1`; the others get the defaults.
- Six `IF NOT EXISTS … INSERT` statements add the new types: active, optional, not required.

**Review**
- Additive only: no column is altered or dropped, no existing data changes, and no student, guardian or document row is written.
- Existing guardian links keep `HasEducationalGuardianship`. Their basis is NULL, so they show "Educational guardianship not supported" until a basis is recorded. Nothing was rewritten.

**Rollback**
- `Down` deletes the six types only when no document or follow-up uses them. It then drops the new tables and columns.
- Rolling back loses consents, register numbers and overrides recorded after the upgrade. Back up first.

**Applied:** to `SchoolManagementDb_TestsErp` through the test fixture, and to the rehearsal copies below, and **to live on 13 Dec 2026 at 19:06 with the owner's approval** (`E:\noo\_thryd_rehearsal\StudentAffairsP1Compliance_20261213\live\LIVE_MIGRATION_REPORT.md`; backups `SchoolManagementDb_PreP1Live_20261213_190544.bak` / `SchoolManagementDb_PostP1Live_20261213_190712.bak`).

**Rehearsal (13 Dec 2026):** `E:\noo\_thryd_rehearsal\StudentAffairsP1Compliance_20261213\reports\REHEARSAL_REPORT.md`.
- Copy-only backup `SchoolManagementDb_PreP1Rehearsal_20261213_173632.bak`.
- Migration applied to the restored copy: 157 of 159 existing tables unchanged (only the history and document types changed, as designed); schema = test DB.
- Workflows and a 50-page sweep passed.
- Rollback and re-apply verified on a second copy.

**Fixed during the rehearsal**
- The six document-type inserts now run through `EXEC` (`Deferred`). A sqlcmd script compiles the whole batch, and they name new columns.
- The register PDF lays out years, codes and Latin names left to right. Before, it printed "2027–2026".

## 5. Permissions (new values)

| Value | Name | Templates |
|---|---|---|
| 14 | Override the age check | head |
| 37 | Confirm educational guardianship (school decision) | head |
| 44 | Override guardian authority | head |
| 100 / 101 | View / Record consents | head, registrar |
| 110 / 111 / 112 | View / Give register numbers / Print the register | head, registrar |

Every new action checks its permission on the server and applies stage reach. Nobody receives a grant automatically.
