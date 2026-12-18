# Student Affairs: gap analysis against the Egyptian requirements research

> 2026-12-12. Investigation only: no application code, database, migration or existing document was changed.
> Compares the Student Affairs module **as built** in `E:\noo\SchoolManagement` (branch working tree, uncommitted) with
> `E:\noo\STUDENT_AFFAIRS_RESEARCH.md` (the primary requirements source for this analysis).

## How to read this report

**Sources read in full**
- Research: `E:\noo\STUDENT_AFFAIRS_RESEARCH.md` (380 lines, sections 1–16 and the source list). `E:\noo\THRYD - شؤون الطلبة.pdf` is a 15-page rendering of the same document; it adds nothing.
- Design: `STUDENT_AFFAIRS_DESIGN.md` is **not in the project**. The only copy is in the pre-rollback backup:
  `E:\noo\_PreRollbackBackup_20261211_181622\SchoolManagement\docs\project-knowledge\modules\STUDENT_AFFAIRS_DESIGN.md` (2026-12-11 17:03).
  The working plan that replaced it is `docs/erp/ERP_EXPANSION_PLAN.md`. The module was built from that narrower plan.
- `docs/erp/STUDENT_AFFAIRS_VERIFICATION.md` (checklist, every item still open), `PROJECT_HANDOVER_AUDIT.md`, `CLAUDE.md`.
- Source code, listed in section 2.

**Database**
- No database was queried for this report.
- Earlier today (2026-12-12, during the warning audit) a read-only check of the live `SchoolManagementDb` showed:
  - its latest migration is `20261208091913_StaffRecordsWorkspace`;
  - it has **no Student Affairs tables**.
- The module therefore exists only in code and in test databases.

**Legal sources**
- No legal source was checked independently.
- Legal classifications (section 10) reflect how the research itself sources each rule, including its own **[للتحقق]** ("to verify") marks.

**Conventions**
- Code paths are relative to `src/SchoolManagement.Web/` unless they start with `tests/` or `docs/`.
- Research section numbers are written §n.

**Status values**

| Status | Meaning |
|---|---|
| Implemented | Workflow, persistence, authorization and validation verified in code (tests named where they exist) |
| Partial | Something exists; an important part the research requires does not |
| Designed Only | In `STUDENT_AFFAIRS_DESIGN.md` (backup) or the ERP plan, not in code |
| Missing | Nothing corresponds in code or design |
| Incorrect | Exists, but behaves against the requirement or creates a legal or safety risk |
| Implemented Elsewhere | Provided by another THRYD module; Student Affairs should consume it |
| Needs Confirmation | Cannot be decided without the school owner or legal counsel |

**Priority values**
- **P0**: critical legal, safety, security or data-integrity issue.
- **P1**: essential operational or regulatory requirement.
- **P2**: important.
- **P3**: enhancement.

---

## 1. Executive summary

**1. The research measures the wrong baseline.**
- Research §15 compares the requirements with the old `STUDENT_AFFAIRS_DESIGN.md`, not with the code.
- The built module is much narrower than that design. These are designed but not built:
  - the guardian communication log and warning/summons letters;
  - social-worker cases;
  - late slips and leave-and-return permits;
  - student ID cards;
  - four of the five certificate types;
  - per-year enrolment rows and the promotion run;
  - conditional document types;
  - national ID checksum validation.
- So several items the research marks "covered ✓" are **not implemented** (verification table in §4.14).

**2. What is built is solid for an operational registrar office.**
- **What exists:**
  - an admissions pipeline (12 statuses, sibling suggestions, enrolment through the existing `StudentService`);
  - restricted registration details;
  - guardians with pickup rights and restrictions, enforced at request and at release;
  - withdrawals with department clearance and override;
  - early dismissal with a recorded, identity-checked release;
  - a document checklist with "original seen", waive and paper copies;
  - an Arabic/English enrolment certificate with snapshot, serial number and void.
- **Infrastructure:** module grants with stage scope, a sensitive-access log, an activity timeline and gap-free serials.
- **Tests:** 27 Student Affairs tests plus 4 rendering tests pass (901/901 suite, 2026-12-12).

**3. The largest gaps are legal, not technical. The research is right about this.**
- **Educational guardianship (الولاية التعليمية) does not exist.**
  - Withdrawals can be requested by any linked guardian or by a free-text name. This is **Incorrect, P0**.
  - `HasLegalCustody` is the only legal attribute and has no supporting document.
- **No consent register** under Law 151/2020 for children's data. Religion and photos are already held. **P0**, pending legal verification of the details.
- **No general registration register (سجل القيد العام)** with a permanent number and an Arabic print.
  - The existing "Student Register" PDF is a class roster.
- **No regulatory absence workflow.**
  - Attendance alerts are a hard-coded 3-consecutive-day operational alert.
  - Day-level attendance has no excused or medical-leave status.
  - There are no warning letters, no attendance percentages and no at-risk list.
- **No admission age check** on 1 October.

**4. The Finance rules are currently satisfied because nothing exists to break them.**
- There are no fees, no exam gating and no document-eligibility hook.
- Withdrawal clearance can be configured so that Finance blocks approval.
  - It is seeded non-blocking, with override and a reason.
  - Whether holding the file for unpaid fees is lawful is a **legal question**.

**5. Risky behaviours found that the research did not mention:**
- Guardians created at enrolment all get pickup and emergency rights by default (`AdmissionService.cs:546`).
- The student profile's Parent / Guardian tab says guardian names "are not part of the student record in THRYD". It shows no pickup restriction.
- A Super Admin can set Left / Transferred / Graduated directly from Student Accounts, bypassing the exit workflow.
- `Religion` (sensitive data under Law 151) is shown in student lists, the register PDF/Excel and the Student Portal, with no access logging.
- The sensitive-access log is written but has no page to review it.

**Counts across the 158 requirements compared in section 4**

| Status | Count |
|---|---|
| Implemented | 22 |
| Partial | 42 |
| Designed Only | 11 |
| Missing | 69 |
| Incorrect | 3 |
| Implemented Elsewhere | 3 |
| Needs Confirmation | 8 |

**Readiness.**
- Student Affairs is ready for rehearsal and operational trials.
- It is **not ready for production use as the school's official, legally compliant registrar system** until three things are done:
  1. the P0/P1 items in Phases 0–2 of the roadmap (section 15);
  2. the open verification checklist;
  3. the owner decisions in section 16.

---

## 2. Existing THRYD Student Affairs architecture (verified in code)

### 2.1 Files

| Layer | Files |
|---|---|
| Entities | `Entities/StudentAffairs.cs` (597 lines), `Entities/Erp.cs` (foundation, 121) |
| Migration | `Data/Migrations/20261211213936_StudentAffairsFoundation.cs`: 16 tables, 36 indexes, 2 seed lists, all FKs Restrict; not applied to live |
| Services | `Services/StudentAffairs/`: `AdmissionService` (569), `GuardianService` (379), `WithdrawalService` (288), `DismissalService` (321), `StudentRecordService` (279), `StudentDocumentService` (244), `CertificateService` (289), `StudentAffairsAdmin` (settings, overview, attendance follow-up, reports; 540), `StudentAffairsAccess` (permissions; 160), `StudentAffairsCommon` (labels and helpers; 226); `Services/Erp/ErpFoundation.cs`, `Services/Erp/ModulePermissions.cs` |
| Controllers | `Controllers/StudentAffairsControllers.cs` (567): one area base `[StaffAccess(StaffAccessRule.StudentAffairs)]`, `[ValidateAntiForgeryToken]` on POSTs; Permissions are Super Admin only |
| Views | `Views/StudentAffairs/` (38 views and partials), `wwwroot/css/student-affairs.css` |
| Tests | `tests/SchoolManagement.Tests/StudentAffairsTests.cs` (12 facts / 27 cases), `StudentAffairsRenderingTests.cs` (4) |

### 2.2 Data model

| Entity | Purpose | Key fields |
|---|---|---|
| `StudentRegistration` (1:1, PK = StudentId) | Restricted registration details | FullNameAr, NationalId (restricted, unique filtered), PassportNumber (restricted), Nationality, Gender, PlaceOfBirth, PreviousSchool, AdmissionDate, Notes |
| `Guardian` | One record per real person | FullName, FullNameAr, Phone + NormalizedPhone (indexed), Phone2, Email, NationalId (restricted, **not unique-indexed**), Occupation, Address, ArchivedAt |
| `StudentGuardian` | Link with rights | Relationship (7 values), IsPrimary (unique per student), **HasLegalCustody**, CanPickUp, **PickupRestricted + PickupRestrictionNote**, IsEmergencyContact + EmergencyOrder, LivesWithStudent, EndedAt |
| `AdmissionPeriod` | Admission window per academic year | OpensOn, ClosesOn, IsActive |
| `AdmissionApplication` | Inquiry → enrolment | Number (ADM-yyyy-nnnn), AcademicYear, Period, TargetGrade, Status (12 values), Source, applicant identity, BirthDate, two guardian contacts, assessment (date, assessor, free-text result), decision, waitlist rank, offer expiry, PlacedClass, StudentId, RowVersion |
| `StudentDocumentType` | Configurable checklist (Settings) | Name, Description, IsRequired, RequiredForAdmission, TracksExpiry, SortOrder, IsActive; 8 seeded, **all optional** |
| `StudentDocument` | Document on a student **or** an application | Status (Submitted / Verified / Rejected / Waived), OriginalSeen, DocumentNumber, ExpiryDate, file fields (SHA-256), removal with reason |
| `ClearanceDepartment` | Configurable sign-off list | BlocksApproval; 5 seeded (Finance, Books & Inventory, Clinic, Student Affairs, Library inactive), **all seeded non-blocking** |
| `StudentWithdrawal` + `WithdrawalClearance` | Exit workflow | Number (WD-…), Type (TransferToSchool, Withdrawal, Relocation, Other; **no DB check constraint**), Reason, DestinationSchool, RequestedByGuardianId? / RequestedByName?, EffectiveDate, Status (6), decision fields |
| `DismissalRequest` | Early dismissal / temporary pickup | Number, Kind, Date / ValidUntil, Channel (incl. Clinic), requester, named pickup, decision, **release** (to whom, relation, identity verified + method, ID number restricted) |
| `IssuedCertificate` | Official certificates | SerialNumber (CERT-yyyy-nnnn), Type (**Enrollment only**), AddressedTo, Purpose, SnapshotJson, ReprintCount, void fields |
| Foundation: `ModuleAccessGrant`, `SerialCounter`, `ModuleActivity`, `SensitiveAccessLog` | Shared by the five ERP modules | Grants by staff / position / role type, scope WholeSchool / Stage / Department, revoke keeps the row; MERGE … HOLDLOCK serials; append-only timeline; append-only view log |

### 2.3 Workflows (as coded)

- **Admissions**
  - **Statuses.** Inquiry → Applied → DocumentsPending / UnderReview → Assessment → Approved / Waitlisted / Rejected → Offered → Enrolled.
  - **Closing an application.** Withdrawn or Declined at most stages. Rejected, Withdrawn and Declined need a reason.
  - **Permissions.** Decisions need `AdmissionsDecide`; enrolment needs `AdmissionsEnroll`.
  - **Enrolment.** Calls `StudentService.CreateAsync`, so class capacity is enforced (`Services/StudentService.cs:237`). It then:
    - creates the `StudentRegistration`;
    - links or creates guardians;
    - moves the application's documents to the student;
    - logs to the timeline.
  - **Not checked at enrolment:**
    - age;
    - whether required admission documents are present (`RequiredForAdmission` is display only, `AdmissionService.cs:279`);
    - whether the application date falls inside its period.
- **Withdrawals**
  - **Request.** Recorded only for Active students, one open withdrawal per student. The requester is optional: a linked guardian or a free-text name (`WithdrawalService.cs:168,180`).
  - **Clearance.** One row per active department; sign-off is limited to the person's department scope.
  - **Approval.** Not by the person who recorded the request, unless Super Admin. Blocking clearances need a reason to override.
  - **Completion.** Allowed on or after the effective date. Calls `StudentStatusService.ChangeAsync`: Transferred for TransferToSchool, otherwise Left (`:263`).
- **Dismissal**
  - Request → approve (changes nothing) → **release**.
  - At release, the receiver must be an allowed, unrestricted guardian, or a named person with an identity check. A restricted guardian is refused both at request and at release (`DismissalService.cs:196,266`).
  - Attendance is never changed.
- **Documents**
  - Upload or paper copy, verify / reject with reason, waive with reason, remove with reason.
  - Files: PDF/PNG/JPG, 15 MB, magic-byte check, SHA-256, stored outside wwwroot.
- **Certificates**
  - Enrolment certificate for **Active** students only (`CertificateService.cs:128`). Needs the official header in Settings (directorate, administration, Arabic school name, signatory).
  - Arabic right-to-left header with "جمهورية مصر العربية"; Arabic and English statements; "School stamp" placeholder.
  - Snapshot JSON so a reprint is identical; reprint count; void with reason prints "VOID".
- **Attendance follow-up** (read-only)
  - Open or follow-up `AttendanceAlerts` within the user's reach.
  - Students with at least 3 absences or lates in the last 30 days (`StudentAffairsAdmin.cs:365`).
  - Whether a recorded early release explains the alert.
- **Reports** (Excel; need `ReportsExport` plus the report's own permission)
  - Seven reports: register (extended), record completeness, guardians and pickup rights, admissions, withdrawals, dismissals, certificate log.
  - Identity numbers are masked unless the user has `RestrictedView`.

### 2.4 Permissions

- **27 permissions** in `StudentAffairsPermission`: Overview, Admissions ×4, Records ×3 (including RestrictedView), Guardians ×2, Withdrawals ×4, Dismissals ×4, Documents/Certificates ×5, Attendance, Reports ×2, Settings.
- **Six role templates:** Registrar, Admissions Officer, Gate / Reception, Clearance Officer, Student Affairs Head, Read-only Viewer.
- **Defaults and scope:**
  - Nothing is granted by default.
  - Templates only create ordinary grant rows.
  - Student-related permissions can be **stage-scoped**; clearance can be **department-scoped**.
- **Super Admin only:** the Permissions page and grant/revoke.

### 2.5 Related modules Student Affairs relies on (or should)

| Module | Relevant pieces (verified) |
|---|---|
| Students | `Student` (FullName, ListNumber, **Religion** as printed code, SecondLanguage, BirthDate, AdmissionApplicationDate, ParentContactNumber, **StudentNumber** school-provided and never generated, Status 1–5 with a DB check constraint); `StudentStatusChange` (dated, never edited); `StudentTransferHistory` (class moves); profile tabs including Guardian, Discipline and Transfers; Student Register PDF/Excel (class roster) |
| Student Accounts | Super Admin can change status directly (`Controllers/StudentAccountsController.cs:126-130`) |
| Attendance | `StudentArrivalRecord` (day level: **Present / Absent only**, late status); `SessionAttendanceRecord` (lesson level: Present / Absent / Late / **Excused**, with a correction audit); `AttendanceAlert` (ConsecutiveAbsence ≥ **3** hard-coded in `Services/AttendanceAlertService.cs:56`, AbsentFromSession); `SchoolHoliday` + `IsSchoolDay` |
| Behaviour / Incidents | `Incident` (Severity Level1–4, statuses, approval, reviewed by), `IncidentStudent`, actions, history; `Services/DisciplinePolicy.cs` = Decree 150 text (penalties, authorities, School Protection Committee) as **reading material only**; no penalty or decision records |
| Floor Management | `FloorTicket` = "a discipline / behavioural case for the floor's Social Worker" |
| Academic | Academic years and quarters (no year start/end on `AcademicYear` itself), classes, timetable; **no results, grades or exams** |
| Health & Clinic | **Not built** (sidebar "Soon") |
| Finance | **Not built** (sidebar "Soon") |
| Notifications | None to guardians. Only the account e-mail sender (SMTP not configured) and WhatsApp chat links on the profile |
| Settings | `AppSetting` key/value store (`SettingsService`), already used for configurable rules (for example `Arrival.LateCutoff`) |

---

## 3. Research requirements summary

| Research § | Requirement areas |
|---|---|
| 1 | Legal framework: Law 139/1981; Decree 420/2014 (private education); Child Law 12/1996 as amended (articles 54 and 96); Decree 150 (discipline); absence decrees **[للتحقق]**; Decree 252/2017 + circular 9/2024 (inclusion); Law 10/2018; Law 151/2020 + regulation 816/2025 **[secondary summary, verify]**; annual admission, transfer and non-payment rules |
| 2 | Lifecycle from inquiry to permanent archive |
| 3 | Admission age on 1 October, document list, tests, fee prohibitions, placement, density (+5% inclusion) |
| 4 | Art. 27 file and register (Arabic, numbered, stamped); paper file contents; Ministry systems and forms; exam lists; retention |
| 5 | Educational guardianship ≠ custody ≠ pickup restriction; who may request withdrawal or transfer; renewal |
| 6 | Absence rules by stage (warnings 5/10/12 and 7/14/21, dismissal 15/30, 70% / 85%, readmission, accepted excuse) and their system effects |
| 7 | Decree 150: levels, authorities, gradation, discipline file, monthly committee report |
| 8 | Transfers (window, conditions, international secondary, language placement, non-payment, refunds); 9 exit types |
| 9 | Inclusion: committee decision, accommodations, language exemption, cancellation, report, +5% |
| 10 | Fees: no exam denial, no blocking education, no file or interview fees, clearance, administrative transfer, exemptions |
| 11 | Certificates and who issues them; external attestation tracking |
| 12 | Clinic register, emergency data, pickup, child protection |
| 13 | Data protection: consent under 15, sensitive data, DPO and licence, breach notice, retention |
| 14 | Platform comparison |
| 15 | Gap analysis against the design (✓ / ◐ / ✗ G1–G17), entity proposals, owner questions Q10–Q16 |
| 16 | Recommended order |

---

## 4. Full requirements comparison

Columns:
- **ID**: identifier used in this report.
- **Req (§)**: the research requirement and its section.
- **THRYD today / evidence**: what the code does, with file references.
- **St**: status.
- **Missing / recommendation**: what is absent, and the proposed fix.
- **Deps**: dependencies on other modules.
- **P**: priority.
- **Dec**: whether an owner or legal decision is needed, and which question in section 16.

### 4.1 Student lifecycle (§2)

| ID | Req (§) | THRYD today / evidence | St | Missing / recommendation | Deps | P | Dec |
|---|---|---|---|---|---|---|---|
| LC-01 | Inquiry → application (§2) | `AdmissionStatus.Inquiry/Applied`; `AdmissionService.SaveAsync` (`AsApplication`) | Implemented | — | — | — | No |
| LC-02 | Check documents and age before test or decision | Document checklist on the application (`AdmissionService.GetAsync`); birth date only checked to be within 25 years (`AdmissionService.cs:379`) | Partial | Age-on-1-October check and an optional required-documents gate (ADM-01, ADM-16) | — | P1 | Yes (Q11) |
| LC-03 | Test / interview → decision | `AssessAsync`; `MoveAsync` with `AdmissionsDecide` for decisions | Implemented | — | — | — | No |
| LC-04 | Enrolment = register entry + student file | `EnrollAsync` creates the student, registration, guardians and moves documents | Partial | No register entry or permanent register number (REC-02/03) | — | P1 | Yes (Q15) |
| LC-05 | School year: attendance, warnings, discipline, certificates, permits, guardian follow-up | Read-only attendance follow-up, dismissals, enrolment certificate | Partial | Warnings, letters, contact log, discipline decisions (ATT, DSC) | Attendance, Behaviour | P1 | Yes |
| LC-06 | Year end: promotion / retention / repeat, exam lists, re-enrolment | Nothing in code; promotion run and re-enrolment in design §4.2 and §5.4 | Designed Only | Needs results data | Academic | P2 | Yes |
| LC-07 | Exit → permanent archive | 4 withdrawal types, status history, no deletes | Partial | Exit types, archive and retention policy (TRF-10, REC-18) | — | P1 | Yes |

### 4.2 Admissions (§3)

| ID | Req (§) | THRYD today / evidence | St | Missing / recommendation | Deps | P | Dec |
|---|---|---|---|---|---|---|---|
| ADM-01 | Age computed on **1 October** of the academic year, per grade: KG1 4–6, G1 6–9, G10 ≤ 18 (§3.1) [G1] | No age logic anywhere; `AdmissionService.cs:379` validates only a plausible date | Missing | Show age on 1 Oct on the application. Check it against a **configurable, effective-dated rule table per grade**, with mode Off / Warn / Block-with-override. Defaults are the research values marked unverified. Year start comes from the academic year name or first-quarter date (`AcademicYear` has no own dates) | — | P1 | Yes (Q11, Q10) |
| ADM-02 | G1 exception down to 5.5 years when places are available (Law 139 art. 15) | Missing | Missing | Part of ADM-01: an exception band needing an approver and a reason | — | P1 | Yes |
| ADM-03 | Private schools follow the official age table; exceptions need educational administration approval **[للتحقق]** | Missing | Needs Confirmation | Record the override approver, reason and an optional administration approval reference. Never hard-block until confirmed | — | P1 | Yes (legal) |
| ADM-04 | Priority order: oldest first (public); private school's own regulation; siblings and staff children (custom) | `WaitlistRank` manual (`Entities/StudentAffairs.cs:248`); sibling **suggestions** by phone (`AdmissionService.SiblingsAsync`); the design's staff-child link `Guardian.StaffMemberId` not built | Partial | Optional "staff child" and "sibling confirmed" flags on the application; ranking stays manual | HR (staff) | P3 | Yes |
| ADM-05 | Mechanised birth certificate (original + copies) [G16] | Seed type 1 "Birth certificate", `OriginalSeen` | Partial | Note "mechanised" in the type description (Settings, no code), or a per-document flag later | — | P3 | No |
| ADM-06 | Valid national ID of **father and mother**, validity tracked (expires every 7 years) | One seed type 7 "Guardian ID copy" with `TracksExpiry`; `Guardian.NationalId` restricted; the document is not linked to a guardian; no expiry alert | Partial | Two types (father, mother) via Settings; link the document to the guardian link (GRD-10); "expires in N days / expired" list | — | P2 | No |
| ADM-07 | Educational guardianship judgment when the applicant is not the father [G15] | No type, no concept | Missing | Document type plus the guardianship model (GRD-02/03) | — | P1 | Yes |
| ADM-08 | 6 personal photos 4×6 | Seed type 3 "Personal photos" | Implemented | — | — | — | No |
| ADM-09 | Recent utility bill (proof of address) [G15] | No type | Missing | Add via Settings (no code) | — | P3 | Yes |
| ADM-10 | Child's health insurance card [G15] | No type | Missing | Add via Settings (no code) | — | P3 | Yes |
| ADM-11 | Previous school result + school file / card for higher grades or transfers | Seed types 4 and 5 | Partial | Applicability by condition (transfer-in, grade > KG) is missing: the design's `Condition` was not built (ADM-15) | — | P2 | No |
| ADM-12 | Passport + residence + equivalency / placement decision for foreign certificates [G15] | Type 2 covers the passport; `StudentRegistration.PassportNumber`; no residence permit or equivalency type; no nationality condition | Partial | Types via Settings; condition "non-Egyptian / foreign certificate" later | — | P2 | No |
| ADM-13 | Medical reports, IQ test, inclusion committee decision for inclusion applicants | Seed type 8 "Medical report" | Partial | Inclusion committee decision type plus the inclusion record (INC) | Clinic | P2 | Yes (Q14) |
| ADM-14 | Vaccination certificate | Seed type 6 | Implemented | — | — | — | No |
| ADM-15 | Documents that apply only in some cases (non-Egyptian, transfer-in, custody case, special needs) | Design §5.5 `Condition` and `AppliesToStages`; built type has only `IsRequired` / `RequiredForAdmission` | Designed Only | Add an applicability condition (additive columns) so completeness counts are right | — | P2 | No |
| ADM-16 | Required admission documents present before a decision or enrolment | `RequiredForAdmission` displayed (`AdmissionService.cs:279`), **never enforced**; all seeds false | Partial | Warn at decision and enrolment; optional block with Head override | — | P2 | Yes |
| ADM-17 | Admission tests allowed if in the internal regulation (art. 26/ط) | `AssessAsync`: date, assessor, free-text result, notes | Implemented | Structured score optional | — | P3 | No |
| ADM-18 | No interview, file or application fees (Decree 420 art. 13/هـ) [G13] | No fee concept in Student Affairs; Finance not built | Implemented | Keep as a **constraint on Finance**: any admission fee only if it is part of the approved fees; add a test once Finance exists | Finance | P1 | Yes (legal) |
| ADM-19 | Arabic → language school: placement test in the foreign language; language → Arabic: direct (art. 43) | No previous-school type, no placement flag | Missing | On transfer-in applications: previous school type (Arabic / language / international) and "placement test required / result" | — | P2 | Yes (Q10) |
| ADM-20 | Class density from the licence; +5% only for inclusion students | `SchoolClass.Capacity` hard block (`Services/StudentService.cs:237-240`); set manually per class | Partial | Licensed density per grade (configurable) and an inclusion allowance (INC-10) | Classes | P2 | Yes (Q10, Q14) |
| ADM-21 | Transfer-in: vacancy, age, previous school clearance, school card received | `PreviousSchool` / `PreviousGrade` free text; transfer-in kind was designed (`StudentEnrollment.Kind`), not built | Partial | Application kind New / TransferIn with its document set and checks | Finance (clearance) | P2 | No |
| ADM-22 | International / secondary transfers: none into international G12 from 2026/27; from 2027/28 only into G10 | Missing | Needs Confirmation | Only if the school is international: configurable grade-entry restriction | — | P2 | Yes (Q10) |
| ADM-23 | Approval and override records | Decision note / actor / time and timeline (`ModuleActivities`) | Partial | Structured override record for rule exceptions (age, documents, capacity) | — | P1 | No |
| ADM-24 | Admission windows | `AdmissionPeriod` and Settings; the application date is not checked against the period | Implemented | Optional "outside the period" warning | — | P3 | No |
| ADM-25 | One-click conversion to a student; no student number invented | `EnrollAsync`; test `Enrolment_creates_exactly_one_student…` | Implemented | — | — | — | No |
| ADM-26 | Sibling detection without automatic merge | Suggestions only (not stored; the design's `AdmissionSiblingMatch` not built) | Implemented | — | — | — | No |

### 4.3 Registration, the student file and official records (§4)

| ID | Req (§) | THRYD today / evidence | St | Missing / recommendation | Deps | P | Dec |
|---|---|---|---|---|---|---|---|
| REC-01 | A file for every student from joining to leaving (Decree 420 art. 27) | Document checklist + registration + timeline + status history | Partial | Decisions, annual results and discipline decisions in the file (REC-09/10/11) | Academic, Behaviour | P1 | No |
| REC-02 | **General registration register (سجل القيد العام)**: Arabic, numbered pages, stamped, permanent; register number, name, birth, guardian, join date, leave date and reason [G4] | `Services/Pdf/StudentRegister.cs` is a **class roster** (No., name, REL, second language). The Student Affairs "register" Excel (`StudentAffairsAdmin.cs:426`) lists active students only, English headers, no leave data | Missing | Permanent register entry per student (number, dates, reason), Arabic PDF with page numbers and a running register order; leavers stay in it | — | P1 | Yes (Q15) |
| REC-03 | Permanent, sequential enrolment (register) number | `Student.StudentNumber` is school-provided, unique, never generated (`Entities/Entities.cs:95-100`); `SerialCounters` can generate gap-free numbers | Partial | Decide whether the register number is `StudentNumber` or a new number; back-fill the 420 students with a preview | — | P1 | Yes |
| REC-04 | Enrolment and departure dates | `StudentRegistration.AdmissionDate`; `StudentStatusChange.EffectiveFrom`; `StudentWithdrawal.EffectiveDate`; per-year `StudentEnrollment` designed, not built | Partial | Register entry holds the joined and left dates; per-year rows when promotion is built | — | P1 | No |
| REC-05 | Departure reason | `WithdrawalType` (4) + Reason; a direct status change has free text only | Partial | Structured exit type on every exit (TRF-10, TRF-16) | — | P1 | Yes |
| REC-06 | Registration form: 4-part Arabic name, national ID, date and place of birth, religion, nationality, address, father and mother details and occupation | FullNameAr, NationalId, BirthDate, PlaceOfBirth, Religion (printed code), Nationality, Gender; `Guardian.Occupation/Address` | Partial | Student address, birth certificate number; national ID format and checksum (promised by the design, absent: `SaText.IdNumber` only strips characters) | — | P2 | No |
| REC-07 | Ministry student code (studea.emis portal) | Design `MinistryStudentCode` not built | Designed Only | Optional restricted field; never generated | — | P2 | Yes |
| REC-08 | School card (البطاقة المدرسية) moving with the student **[للتحقق]** | Incoming: seed type 5. Outgoing: no handover record | Partial | "Handed over" record on withdrawal completion (TRF-14) | — | P2 | Yes (Q16) |
| REC-09 | Annual pass statements in the file | No results in THRYD | Missing | Owned by a future academic results module | Academic | P2 | No |
| REC-10 | Decisions in the file (warnings, dismissal, readmission, inclusion, exemption) | None | Missing | Arises from ATT-12, ATT-14, INC-02, INC-04 records shown on the student record | — | P1 | No |
| REC-11 | Decree 150 discipline file in the student file | Incidents linked to students; profile Discipline tab | Implemented Elsewhere | Penalty decision and guardian notification are missing in Incidents (DSC-06) | Behaviour | P2 | No |
| REC-12 | Guardianship and custody documents in the file | Configurable types, none seeded; not linked to a guardian link | Partial | Seed or add types; link to the guardian link (GRD-03) | — | P1 | No |
| REC-13 | Separate, confidential clinic record | Clinic not built | Missing | Owned by Health & Clinic | Clinic | P1 | No |
| REC-14 | School enters and updates student data in the Ministry portal, which produces certificate forms | Missing (external system) | Missing | Export of Ministry fields to help data entry; no integration claim | — | P3 | Yes (Q16) |
| REC-15 | Ministry-format outputs ("Kashf 12", "Sijillat 41") **[للتحقق]** | Missing | Needs Confirmation | Build only from the school's actual forms | — | P2 | Yes (Q16) |
| REC-16 | Exam candidate lists sent to the administration ≥ 2 months before exams (art. 41) [G9] | Missing | Missing | Export by grade with identity fields; due-date reminder | Academic | P2 | Yes |
| REC-17 | Records in Arabic | Certificate in Arabic and English; every report English | Partial | Arabic register and Arabic labels on official outputs | — | P1 | No |
| REC-18 | Register, file and results kept permanently **[للتحقق from the archives regulation]** | No hard deletes; status and timeline append-only; uploaded files in `App_Data` are **not** in SQL backups | Partial | Formal archive rule (permanent classes of data) and file backup procedure | — | P1 | Yes |
| REC-19 | Retention period per purpose; erase operational data when the purpose ends (Law 151) | Missing | Missing | Retention schedule per data class; purge or anonymise job with preview (never for permanent records) | — | P2 | Yes (legal) |
| REC-20 | Statements for former students (requested years later) | Enrolment certificate refused for non-Active students (`CertificateService.cs:128`) | Partial | "Was enrolled from … to …" statement from the register | — | P2 | Yes |

### 4.4 Guardians and educational guardianship (§5)

| ID | Req (§) | THRYD today / evidence | St | Missing / recommendation | Deps | P | Dec |
|---|---|---|---|---|---|---|---|
| GRD-01 | By default the father holds educational guardianship when there is no dispute | No concept | Missing | Default rule applied only when recorded data says so; never inferred silently from "Father" | — | P1 | Yes (legal) |
| GRD-02 | Child Law art. 54: educational guardianship belongs to the custodian; in a dispute it is set by the family court | No concept; `HasLegalCustody` only | Missing | `HasEducationalGuardianship` on `StudentGuardian`, document-backed | — | P1 | Yes |
| GRD-03 | Three separate attributes (custody, educational guardianship, pickup restriction), each backed by a document | `HasLegalCustody` (bool, no document); `PickupRestricted` + free-text note (no document); no guardianship | Partial | Supporting document reference and review or valid-until date for each | — | P1 | No |
| GRD-04 | Withdrawal, transfer and change-of-school requests **only from the educational guardian**, otherwise refused or suspended | `WithdrawalService.CreateAsync`: requester optional, any linked guardian or a free-text name (`:168, :180`); completion changes status and disables the account | **Incorrect** | Require the requester to be the educational guardian; otherwise the request is "Suspended – guardianship" until a Head override with reason and document | — | **P0** | Yes (enforce vs. warn) |
| GRD-05 | Admission initiated by the person entitled to the educational decision | Guardian 1 can be any relationship; no evidence | Missing | Flag the applying guardian's legal role; require the guardianship judgment when not the father (ADM-07) | — | P1 | Yes |
| GRD-06 | Guardianship decisions may need renewal → review date | Missing | Missing | `ReviewOn` with an "expired / due for review" list | — | P2 | Yes |
| GRD-07 | Inclusion requests made by the mother need a custody or guardianship decision | Missing | Missing | Check in the inclusion workflow (INC) | — | P2 | No |
| GRD-08 | Authorised pickup persons and court-ordered restrictions | Enforced at request and release (`DismissalService.cs:196, 266`); tests `A_restricted_guardian_cannot_be_named…`. But: no document or valid-until date; any `GuardiansManage` holder can lift a restriction alone; enrolment gives **every** new link `CanPickUp = true` and `IsEmergencyContact = true` (`AdmissionService.cs:546`) | Partial | Document reference, valid-until date, lift needs Head approval; enrolment form asks rights per guardian instead of defaulting | — | P1 | Yes (defaults) |
| GRD-09 | Disputes and exceptions (requests frozen while a court order is pending) | Notes only | Missing | "Guardianship dispute" flag on the student that holds withdrawal and transfer requests and shows a banner | — | P2 | Yes |
| GRD-10 | Identity documents per guardian (father, mother), expiry | `Guardian.NationalId` restricted; one document type; documents belong to the student, not the guardian | Partial | Nullable link from `StudentDocument` to the guardian link; expiry list | — | P2 | No |
| GRD-11 | Guardians and restrictions visible where staff look at the student | `Views/Students/Guardian.cshtml:49` says names, relationship and e-mail are "not part of the student record in THRYD"; no restriction shown on the profile or header | **Incorrect** | Profile Guardian tab shows the Student Affairs guardians (permission-checked) and a red restriction banner (this touches the Students module) | Students | P1 | Yes (approval to touch Students) |
| GRD-12 | One record per real person (no duplicate guardians) | Phone-match prompt with confirmation; no national ID uniqueness (no `IX_Guardians_NationalId`; the design promised unique filtered) | Partial | Unique filtered index on `Guardian.NationalId` and a match prompt | — | P2 | No |

### 4.5 Attendance and official warnings (§6)

Student Affairs must **consume** attendance and must not duplicate it.

| ID | Req (§) | THRYD today / evidence | St | Missing / recommendation | Deps | P | Dec |
|---|---|---|---|---|---|---|---|
| ATT-01 | Primary / preparatory warnings at 5 / 10 / 12 consecutive or 7 / 14 / 21 separate days **[للتحقق]** | `AttendanceAlertService`: `ConsecutiveDays = 3` constant (`:56`), operational alert only | Missing | Configurable rule set per stage (levels, consecutive and separate thresholds); results stored as warnings | Attendance | P1 | Yes (Q12) |
| ATT-02 | Separate (non-consecutive) absences counted | Only streaks (`:170-185`) | Missing | Cumulative unexcused-day count per academic year | Attendance | P1 | No |
| ATT-03 | Law 139 art. 19: guardian warned at 10 days' absence by a letter they sign | Missing | Missing | Warning letter with signature and receipt (ATT-12) | — | P1 | No |
| ATT-04 | Fine of 10 EGP per 10 days in the compulsory stage (art. 19 / 21) | Missing | Needs Confirmation | Imposed by the authority, not the school; record only if asked | — | P3 | Yes (legal) |
| ATT-05 | Secondary: dismissal after > 15 consecutive or 30 separate unexcused days, after a warning; transfer to home study | Missing | Missing | Recommendation to dismiss → decision → exit type "attendance dismissal / home study" | — | P1 if secondary is licensed | Yes (Q10) |
| ATT-06 | Minimum attendance: 70% (primary / preparatory, for promotion), 85% (secondary, to sit exams as a regular student) | No percentage calculated anywhere | Missing | Year-to-date attendance % from day records (excused days per rule) | Attendance | P1 | Yes |
| ATT-07 | At-risk list ("معرضون للحرمان") | Missing | Missing | List per stage, sorted by margin to the threshold | — | P1 | No |
| ATT-08 | Readmission: once a year, twice per stage, committee decision, fee ~25 EGP [G8] | Missing | Missing | Readmission record (decision number and date, fee reference, count in stage) | Finance (fee) | P2 | Yes |
| ATT-09 | Attendance and behaviour marks (5/100 primary; 10% preparatory and secondary) | Missing | Missing | Academic results module | Academic | P3 | Yes |
| ATT-10 | Only approved sick leave (health insurance) is an accepted excuse; three categories: accepted documented / unaccepted / none [G6] | Day level: `ArrivalStatus` Present / Absent only (`Entities/AuditAndArrivals.cs:127`). Lesson level: `Excused` without a document | Partial | **Attendance-owned** day-level absence excuse (category, document, accepted by, date). The accepted category list is configurable | Attendance | P1 | Yes (excuse list) |
| ATT-11 | Warnings computed automatically from attendance records | Missing | Missing | Nightly or on-demand evaluation over `StudentArrivalRecords` + excuses + `IsSchoolDay`; idempotent per level (like `AttendanceAlert.Key`) | Attendance | P1 | No |
| ATT-12 | Signed warning letter handed to the guardian with proof of receipt | Warning letters designed in `GuardianContact` (design §4.7), not built | Designed Only | Arabic letter PDF, serial number, delivery method, received-by, receipt scan or signature date | — | P1 | Yes (wording) |
| ATT-13 | Guardian notification | No channel (account SMTP only, not configured; WhatsApp links are manual) | Missing | Record the notification on the warning; delivery provider later | Notifications | P2 | Yes |
| ATT-14 | Status "dismissed / home study" and "readmitted", with decision number, date and count | `StudentStatus` 1–5 with DB check constraints on `Students` and `StudentStatusChanges` | Missing | Keep `StudentStatus` (Left / Active) and record the regulatory reason on the exit or readmission record, so the core tables need no migration | — | P2 | No |
| ATT-15 | Student Affairs consumes attendance without duplicating it | `StudentAffairsAdmin.cs:338-375` reads alerts and arrivals, read-only | Implemented | Keep | — | — | No |
| ATT-16 | Effect of an early dismissal on later lessons (design Q5) | Release shown next to alerts; attendance never changed | Partial | Owner decision: record later lessons as Excused or only show the release | Attendance | P3 | Yes (Q5) |
| ATT-17 | Temporary suspension (Decree 150) excluded from absence counts | Missing | Missing | Suspension periods from Behaviour decisions feed the warning engine as "not countable" | Behaviour | P2 | Yes |
| ATT-18 | School-day calendar for counting | `SchoolHoliday`, `IsSchoolDay` | Implemented Elsewhere | Reuse | Attendance | — | No |

### 4.6 Discipline and protection (§7)

| ID | Req (§) | THRYD today / evidence | St | Missing / recommendation | Deps | P | Dec |
|---|---|---|---|---|---|---|---|
| DSC-01 | 4 violation levels | `IncidentSeverity` Level1–4 (`Entities/Incidents.cs:10`) | Implemented Elsewhere | — | Behaviour | — | No |
| DSC-02 | Who imposes penalties by level (teacher / supervisor, principal, School Protection Committee) | Text only (`Services/DisciplinePolicy.cs:34-38`); incidents have `ReviewedBy` / `Approval`, not tied to level | Partial | Penalty decision with authority role (Behaviour module) | Behaviour | P2 | No |
| DSC-03 | Graded penalties up to suspension, disciplinary transfer and study from outside | Policy text only | Missing | `IncidentDecision` (penalty, dates, authority, appeal) in Behaviour | Behaviour | P2 | No |
| DSC-04 | Discipline file and **monthly report** to the sub-committee; committee meets monthly [G17] | Missing | Missing | Monthly counts by level and penalty (no confidential text) | Behaviour | P2 | No |
| DSC-05 | Committee hears appeals | Missing | Missing | Appeal record on the decision | Behaviour | P3 | No |
| DSC-06 | Each violation, decision and guardian notification placed in the student file | Incidents linked to the student; no decision or notification fields | Partial | Decision and notification records, shown on the student record | Behaviour | P2 | No |
| DSC-07 | Disciplinary transfer as an exit type | Not in `WithdrawalType` | Missing | Add an enum value (no DB constraint on `Type`) with its document rule | Behaviour | P2 | No |
| DSC-08 | Temporary suspension as a state that affects attendance | Missing | Missing | See ATT-17 | Behaviour, Attendance | P2 | No |
| DSC-09 | Good-conduct certificate warns about open Level 3–4 incidents | Design §4.5 | Designed Only | With CRT-02 | Behaviour | P2 | No |

### 4.7 Transfers, withdrawals and exit types (§8)

| ID | Req (§) | THRYD today / evidence | St | Missing / recommendation | Deps | P | Dec |
|---|---|---|---|---|---|---|---|
| TRF-01 | Transfer window (normally from July, set yearly), configurable, warning outside it [G11] | Missing (admission periods only) | Missing | "Transfer window" setting per year; warning on out-of-window requests | — | P3 | Yes |
| TRF-02 | Conditions: suitable age, vacancy, density | Capacity yes (enrolment); age no | Partial | ADM-01 on transfer-in | — | P2 | No |
| TRF-03 | International secondary restrictions | Missing | Needs Confirmation | See ADM-22 | — | P2 | Yes (Q10) |
| TRF-04 | Arabic → language: placement test; language → Arabic: direct | Missing | Missing | See ADM-19 | — | P2 | Yes |
| TRF-05 | Staying in a language school: 50% first and 40% second foreign language (art. 41) | Missing | Missing | Academic results | Academic | P3 | Yes (Q10) |
| TRF-06 | Unpaid fees: a clearance (مخالصة) is required at transfer | Seed department 1 "Finance", manual, non-blocking by default | Partial | Finance hint later; legality of blocking (FIN-05) | Finance | P1 | Yes (legal) |
| TRF-07 | Administrative transfer after two consecutive unpaid years (art. 32/4/أ) | Missing | Missing | Exit type + Finance evidence | Finance | P3 | Yes |
| TRF-08 | Refunds on transfer (art. 32) | Missing | Missing | Finance module | Finance | P3 | No |
| TRF-09 | Two-party approval, sent / accepted / rejected states (Saudi Noor practice) | Missing | Missing | Design inspiration only (not an Egyptian requirement) | — | P3 | No |
| TRF-10 | Exit types: transfer within Egypt, relocation, withdrawal without destination, disciplinary transfer, attendance dismissal, home study, administrative (non-payment), graduation, death [G7] | `WithdrawalType`: TransferToSchool, Withdrawal, Relocation, Other. Graduation only via direct status change; others absent | Partial | Additive enum values. Map each type to the resulting `StudentStatus` (Transferred / Left / Graduated) so no core-table migration is needed | Behaviour, Finance | P2 | Yes |
| TRF-11 | Documents and approving authority per type | Same clearance for every type | Missing | Per-type required documents and approver (configurable) | — | P2 | Yes |
| TRF-12 | Destination school and administration; Ministry decision number | `DestinationSchool` optional free text; design `DestinationAdministration` not built | Partial | Destination administration, decision number and date; destination required for transfers | — | P2 | No |
| TRF-13 | Department clearances recorded | `WithdrawalClearance`, department scope, override with reason; tests | Implemented | — | — | — | No |
| TRF-14 | Leaving documents (withdrawal letter, clearance certificate, file handover) | Design §4.4 `DocumentsIssued` step | Designed Only | Leaving-documents step before completion | — | P2 | Yes (wording) |
| TRF-15 | Historical record of exits | `StudentStatusChange` + withdrawal timeline | Implemented | — | — | — | No |
| TRF-16 | No exit outside the workflow | **Super Admin can set Left / Transferred / Graduated directly** (`Controllers/StudentAccountsController.cs:126-130`): no type, requester, clearance or guardianship check | **Incorrect** | Route exits through Student Affairs, or require an exit type and link on the direct path (graduation as a batch action later) | Students | P1 | Yes |
| TRF-17 | Do not claim to perform the Ministry transfer | No such feature or wording | Implemented | — | — | — | No |

### 4.8 Special education and inclusion (§9)

Health & Clinic must own the medical detail; Student Affairs holds only the administrative decision.

| ID | Req (§) | THRYD today / evidence | St | Missing / recommendation | Deps | P | Dec |
|---|---|---|---|---|---|---|---|
| INC-01 | Inclusion category | None (design `SpecialNeedsFlag` not built) | Missing | `StudentInclusionRecord.Category` (configurable list) | — | P2 | Yes (Q14) |
| INC-02 | Committee decision: number, date, body (directorate committee; for secondary also the Ministry committee) | None | Missing | Fields on the inclusion record + decision document | — | P2 | No |
| INC-03 | Inclusion admission mainly in KG1 / G1; later only for listed categories | None | Missing | Warning when the entry grade is outside the rule | — | P3 | Yes |
| INC-04 | Exemption from the second foreign language with the guardian's written consent | `Student.SecondLanguage` holds a printed code only | Missing | Exemption flag + consent reference (DPP consent) | — | P2 | No |
| INC-05 | Educational or legal companion in study and exams | None | Missing | Accommodation list on the record (no medical detail) | — | P2 | No |
| INC-06 | Not half the year regular, half inclusion | None | Missing | Date validation on the record | — | P3 | No |
| INC-07 | Ending inclusion: medical report, IQ ≥ 85, guardian declaration | None | Missing | End-of-inclusion fields and documents | Clinic | P3 | No |
| INC-08 | IQ referral only after a psychologist or social-worker referral | None (cases designed only) | Missing | Referral reference; ties to FloorTickets or future cases | Behaviour | P3 | No |
| INC-09 | Inclusion students report for the directorate | None | Missing | Report by grade and category | — | P2 | Yes (form) |
| INC-10 | +5% above density for inclusion students | Hard capacity block (`StudentService.cs:237`) | Missing | Capacity check allows licensed + 5% for students with an active inclusion record | Classes | P2 | Yes |
| INC-11 | Parent consent | None | Missing | Consent register (DPP-08) | — | P2 | No |

### 4.9 Financial restrictions (§10)

| ID | Req (§) | THRYD today / evidence | St | Missing / recommendation | Deps | P | Dec |
|---|---|---|---|---|---|---|---|
| FIN-01 | No exam denial for unpaid fees (art. 32/4/ج) | No Finance, no exams, no eligibility hook in code (searched for `IDocumentEligibility`, `IClearanceSource`, holds) | Implemented | Keep as a **hard design constraint**: Finance must never gate exams; regression test when Finance exists | Finance, Academic | P0 (constraint) | No |
| FIN-02 | No blocking of attendance, records or basic books for fees | Nothing gates them | Implemented | Same constraint and test | Finance | P0 (constraint) | No |
| FIN-03 | No file-withdrawal or interview fees (art. 13/هـ) | No fees | Implemented | Constraint on Finance's fee catalog | Finance | P1 | No |
| FIN-04 | Clearance and settlement may depend on payment | Finance department sign-off is manual; clearance certificate not built | Partial | Finance "balance hint" on the Finance clearance row; clearance certificate (CRT-05) | Finance | P2 | No |
| FIN-05 | Holding the student file at transfer for unpaid fees is a grey area: ask the school's legal counsel | `ClearanceDepartment.BlocksApproval` is configurable; seeded false; Head override with reason | Needs Confirmation | Keep non-blocking until counsel answers; if blocking is lawful, it must never delay the transfer of educational records | — | P1 | Yes (legal) |
| FIN-06 | Administrative transfer after two years unpaid | Missing | Missing | Finance evidence → exit type (TRF-07) | Finance | P3 | Yes |
| FIN-07 | Exemptions ≤ 5% of collected fees; administration notified of names (art. 37) [G14] | Missing | Missing | Finance module | Finance | P3 | No |
| FIN-08 | Eligibility hook restricted to clearance or settlement documents (answers design Q6) | Design `IDocumentEligibility`, not built | Designed Only | Allow-list by document type (only clearance / settlement may check fees); test that the enrolment certificate and good conduct are never blocked | Finance | P1 (with Finance) | Yes (legal) |

### 4.10 Certificates and official documents (§11)

| ID | Req (§) | THRYD today / evidence | St | Missing / recommendation | Deps | P | Dec |
|---|---|---|---|---|---|---|---|
| CRT-01 | Enrolment certificate (إفادة قيد), "addressed to" | `CertificateService`; `IssuedCertificate` snapshot; header required; void; reprint count; serial | Implemented | Wording still needs owner approval (design Q3, ERP D2) | — | — | Yes (wording) |
| CRT-02 | Good-conduct certificate | Design §4.5 | Designed Only | New `CertificateType` value + template | Behaviour | P2 | Yes (wording) |
| CRT-03 | To-whom-it-may-concern letter (English); may need administration then Foreign Affairs attestation | Design §4.5 | Designed Only | Template + attestation tracking (CRT-08) | — | P2 | Yes |
| CRT-04 | Pass / grade statement (school, approved by administration / directorate) | No results | Missing | Academic results | Academic | P2 | No |
| CRT-05 | Transfer / withdrawal letter, clearance certificate | Design §4.4–4.5 | Designed Only | From completed withdrawals only | — | P2 | Yes |
| CRT-06 | Compulsory-education completion certificate (issued by the administration, art. 18) | Missing | Missing | Track only; THRYD must not issue it | — | P3 | No |
| CRT-07 | Preparatory and secondary certificates (Ministry / directorate; school prepares forms) | Missing | Missing | Never issued by THRYD; forms export only (REC-15) | — | P3 | Yes (Q16) |
| CRT-08 | "External attestation required" status and tracking (sent to administration / approved / delivered) | Missing | Missing | Attestation fields + timeline on the issued certificate | — | P2 | No |
| CRT-09 | Sequential numbering | `SerialNumberService` MERGE … HOLDLOCK (`Services/Erp/ErpFoundation.cs:205-220`); test `Serial_numbers_are_sequential…`. Series per **calendar** year (`today.Year`) | Implemented | Owner decides calendar vs academic year (see risk R9) | — | P3 | Yes |
| CRT-10 | Cancellation and reissue history | Void + reason + reprint count + timeline; no "replaces" link; reprint rebuilt from the snapshot (design wanted a stored PDF + SHA-256) | Partial | `ReplacesCertificateId` on reissue | — | P3 | No |
| CRT-11 | The Republic emblem and stamp are applied on paper, not digitally | Text header + "School stamp" placeholder; no digital seal | Implemented | — | — | — | No |
| CRT-13 | Student ID cards | Design §4.5 | Designed Only | Later | — | P3 | No |
| CRT-14 | Certificates and statements for former students | Active students only | Missing | See REC-20 | — | P2 | Yes |

(CRT-12, certificate fees set by the Ministry, belongs to Finance and is covered by FIN-03.)

### 4.11 Health, safety and pickup (§12)

| ID | Req (§) | THRYD today / evidence | St | Missing / recommendation | Deps | P | Dec |
|---|---|---|---|---|---|---|---|
| HSP-01 | Clinic register mandatory (art. 27); health data is sensitive | Clinic not built | Missing | Health & Clinic (next module) | Clinic | P1 | No |
| HSP-02 | Emergency medical data at registration (allergies, chronic conditions, medication) [G12] | Missing | Missing | Clinic owns the medical profile; admission only captures "declared at admission" and hands it to the Clinic | Clinic | P2 | No |
| HSP-03 | Emergency contacts | `IsEmergencyContact`, `EmergencyOrder` | Implemented | — | — | — | No |
| HSP-04 | Authorised pickup and court-ordered restriction | See GRD-08 | Partial | See GRD-08 | — | P1 | Yes |
| HSP-05 | Protection committee and reporting a child at risk (Child Law art. 96, helpline 16000) | No case record (design §4.8 not built); `FloorTicket` covers behaviour cases for the social worker | Missing | Restricted safeguarding referral record (Behaviour or a cases module), access-logged | Behaviour | P1 | Yes |
| HSP-06 | Identity check at release | `IdentityVerified` + method; ID number restricted and logged | Implemented | — | — | — | No |
| HSP-07 | Clinic "sent home" → dismissal | `RequestChannel.Clinic` exists; no link | Partial | `ClinicVisitId` on the dismissal when the Clinic is built | Clinic | P2 | No |

### 4.12 Personal data protection (§13; research marks its source as a secondary summary to verify with a lawyer)

| ID | Req (§) | THRYD today / evidence | St | Missing / recommendation | Deps | P | Dec |
|---|---|---|---|---|---|---|---|
| DPP-01 | Written, explicit guardian consent before collecting or processing data of children under 15 | No consent concept | Missing | Consent register (DPP-08) + "consent status" on the student record | — | **P0** | Yes (legal wording) |
| DPP-02 | Ages 15–18: per the Data Protection Centre's mechanisms | — | Needs Confirmation | Legal counsel | — | P2 | Yes |
| DPP-03 | Restrict behavioural profiling of children | No automated profiling; incidents, tickets and alerts are records | Needs Confirmation | Legal review of the Behaviour / alerts data use | Behaviour | P2 | Yes |
| DPP-04 | Sensitive data (health, psychological, religious, financial, biometric) handled as sensitive | Identity numbers restricted and every view logged. **Religion** shown in student lists, the register PDF/Excel and the Student Portal profile (`Views/Students/_Table.cshtml`, `Services/Pdf/StudentRegister.cs`, `Views/StudentPortal/Profile.cshtml`) without access logging; student photos stored without consent | Partial | Decide who may see religion and whether it prints; photo consent; Clinic data restricted from day one | Students, Clinic | P1 | Yes |
| DPP-05 | Registered Data Protection Officer; licence from the Centre (free up to 100,000 records) | Missing (organisational) | Missing | Record the DPO name in Settings; owner action | — | P1 | Yes |
| DPP-06 | Breach notice: 72 h to the Centre, 3 working days to individuals | Missing | Missing | Written procedure (owner); optional breach register later | — | P1 (procedure) / P3 (system) | Yes |
| DPP-07 | Retention period per purpose | Missing | Missing | See REC-19 | — | P2 | Yes |
| DPP-08 | Consent register: type (processing, photos and publication, trips, emergency medical, electronic communication), version, date, signer, method, withdrawal [G3] | Missing | Missing | `GuardianConsent` table (section 11) | — | **P0** | Yes |
| DPP-09 | Audit trails | `ModuleActivities` (writes), `SensitiveAccessLogs` (views, `Services/Erp/ErpFoundation.cs:277`); **no page reads the log**; Excel exports with full IDs are logged only as an activity (`StudentAffairsAdmin.cs:534`) | Partial | Super Admin log review page; log exports containing identity numbers as sensitive access | — | P2 | No |
| DPP-10 | Access restricted to need-to-know | Module grants, stage scope, `RestrictedView`, default deny; the Student Portal reads none of the Student Affairs tables | Implemented | — | — | — | No |

### 4.13 Platform comparison (§14), checked against the code (the research's THRYD column was the design)

| Function | Research says THRYD (design) | THRYD as built |
|---|---|---|
| Inquiries and their source | ✓ | ✓ (`AdmissionSource`, 7 values) |
| Online application form | later | Missing |
| Stages → student in one click | ✓ | ✓ |
| Interviews and admission tests | ✓ | ✓ (one assessment per application) |
| Waitlist ranking | ✓ | ✓ (manual rank) |
| Document upload and verification (+ original seen) | ✓ | ✓ |
| Fees at admission | via Finance | Missing (Finance not built; must respect FIN-03) |
| Annual re-registration | later | Designed Only |
| Health and emergency data at registration | in the Clinic | Emergency contacts ✓; medical Missing |
| Inter-school transfers with two-party approval and a window | partial (outgoing only) | Outgoing withdrawal ✓; window and two-party Missing |
| Batch promotion / retention | design only | Designed Only |
| Certificates and ID cards | ✓ | Enrolment certificate only; ID cards Designed Only |
| Gate permits / pickup | ✓ | Early dismissal + temporary pickup ✓; late slips and leave-and-return Designed Only |
| Educational guardianship | ✗ | ✗ |
| Ministry forms (Kashf 12, Sijillat 41) | ✗ | ✗ |
| Alumni / archive | partial | Partial (leavers kept; no archive view or statements) |
| Parent portal and notifications | later | Missing |
| Audit trail per step | ✓ | ✓ (`ModuleActivities`) |
| Custom fields; compliance reports | idea | Missing |

### 4.14 Verifying research §15.1 ("covered well by the design ✓") against the code

| Research claim | As built | Verdict |
|---|---|---|
| Admission stages, inquiries, tests, decision, waitlist, conversion to student | Present (statuses differ: Approved / Offered instead of Accepted) | Implemented |
| Sibling detection without automatic merge | Suggestions only | Implemented |
| File checklist, "original seen", waiver with reason, paper documents | Present | Implemented |
| Multiple guardians, emergency contacts, pickup persons, **pickup restriction** | Present, but restrictions have no document or expiry | Partial |
| Arabic name, national ID **with validation**, passport, nationality | No format or checksum validation; no passport expiry | Partial |
| Withdrawal with department clearance, then status change | Present | Implemented |
| Certificates (enrolment, good conduct, to-whom-it-may-concern, transfer, clearance), addressed to, serials, snapshot, void without delete | **Enrolment certificate only** | Partial |
| Student ID cards | Not built | Designed Only |
| Permits and late arrival with the pickup check | Early dismissal and temporary pickup only | Partial |
| Guardian communication log, warning and summons letters | Not built | Designed Only |
| Social-worker cases, confidentiality, referral to the protection committee | Not built | Designed Only |
| Fine-grained permissions, stage scopes, sensitive access log | Present; no "assigned only" scope; log not reviewable | Partial |
| Not claiming to perform the Ministry transfer | Holds | Implemented |

Research §15.2 ("partly covered ◐") is consistent with the code, with two corrections:
- **"Eligibility hook blocks any certificate when a financial hold exists" does not apply to the code.** No hook was built (FIN-08).
- **"Warning letters numbered manually from the communication log" also does not apply.** The communication log was never built (ATT-12).

### 4.15 Research §15.3 gap list (G1–G17) mapped to this report

| G | Research item | Report IDs | Status in code |
|---|---|---|---|
| G1 | Admission age on 1 October | ADM-01–03 | Missing |
| G2 | Educational guardianship | GRD-01–07 | Missing / Incorrect (GRD-04) |
| G3 | Consent register | DPP-01, DPP-08 | Missing |
| G4 | General registration register | REC-02–05 | Missing |
| G5 | Absence warning and deprivation engine | ATT-01–07, ATT-11 | Missing |
| G6 | Documented accepted excuse | ATT-10 | Partial |
| G7 | More exit types | TRF-10 | Partial |
| G8 | Readmission | ATT-08 | Missing |
| G9 | Exam lists and Ministry formats | REC-15, REC-16 | Missing / Needs Confirmation |
| G10 | Inclusion register and report | INC-01–11 | Missing |
| G11 | Transfer window | TRF-01 | Missing |
| G12 | Basic health and emergency data at admission | HSP-02 | Missing |
| G13 | No interview or file fees | ADM-18, FIN-03 | Implemented (constraint) |
| G14 | Exemptions | FIN-07 | Missing (Finance) |
| G15 | More document types | ADM-06/07/09/10/12/13 | Partial (Settings can add types without code) |
| G16 | "Mechanised" birth certificate | ADM-05 | Partial |
| G17 | Monthly protection committee report | DSC-04 | Missing |

---

## 5. Implemented features (code-verified)

1. **Admissions pipeline**
   - 12 statuses with an allowed-move table (`AdmissionService.NextOf`); reasons required for closing.
   - Serial ADM numbers; admission periods.
   - Sibling and guardian phone-match suggestions.
   - Assessment record; decisions gated by `AdmissionsDecide`.
2. **Enrolment through the existing student service**
   - Exactly one student, capacity enforced, no student number invented.
   - Registration details created, guardians linked, documents moved (tested).
3. **Registration details**
   - Restricted identity numbers: masked, revealed only with `RestrictedView`, every reveal logged.
4. **Guardians**
   - One record per person, phone-duplicate confirmation.
   - Primary unique per student, emergency order, archive without deleting.
5. **Pickup protection**
   - Restricted guardians are refused at request and at release.
   - Release records receiver, relation and identity check (tested).
6. **Withdrawals**
   - Department clearance with department scope; override with reason.
   - No self-approval; completion through `StudentStatusService` (tested).
7. **Document checklist**
   - Original seen, verify / reject / waive / remove with reasons, paper-only.
   - Safe file storage (type and magic-byte check, SHA-256).
8. **Enrolment certificate**
   - Arabic official header; snapshot reprint; void; serial numbers concurrency-safe (tested).
9. **Read-only attendance follow-up** (correct ownership: no duplicated attendance data).
10. **Module permissions**
    - 27 permissions, 6 templates, stage and department scope, Super Admin-only granting, revoke keeps history (tested).
11. **Audit**
    - Append-only activity timeline per record; sensitive-view log.
12. **Excel reports** with masked identity numbers.
13. **No fees anywhere**, so FIN-01, FIN-02, FIN-03 and ADM-18 currently hold.

## 6. Partially implemented features

| Area | What exists | What is missing (IDs) |
|---|---|---|
| Lifecycle | Admission → enrolment → exit | Register entry, year-end, archive policy (LC-02, 04, 05, 07) |
| Admission documents | 8 configurable types | Father and mother IDs, guardianship judgment, utility bill, insurance card, residence, equivalency, inclusion decision, conditional applicability, enforcement (ADM-05, 06, 11–13, 16) |
| Capacity | Hard class capacity | Licensed density, +5% inclusion (ADM-20) |
| Transfer-in | Previous school fields, transfer file type | Transfer-in kind, placement, clearance from the previous school (ADM-21) |
| Official records | Registration details, status history, `StudentNumber` | Register, permanent number, leave data, Arabic print (REC-01, 03–06, 08, 12, 17, 18, 20) |
| Custody and pickup | `HasLegalCustody`, restriction + note | Documents, validity, approval to lift, defaults (GRD-03, 08, 10, 12) |
| Excuses | Lesson-level `Excused` | Day-level documented excuse (ATT-10) |
| Early dismissal ↔ attendance | Shown next to alerts | Owner decision Q5 (ATT-16) |
| Discipline | Incidents with 4 levels | Authority, decisions, notifications (DSC-02, 06) |
| Exits | 4 types, clearance | 5 more types, per-type rules, destination administration (TRF-02, 06, 10, 12) |
| Certificates | Enrolment certificate | Other types, reissue link (CRT-10) |
| Emergency and safety | Emergency contacts, identity check | Clinic link (HSP-04, 07) |
| Data protection | Restricted IDs, view log | Religion, photos, log review, export logging (DPP-04, 09) |

## 7. Missing features (grouped)

- **Educational guardianship**: model, documents, review, enforcement, disputes (GRD-01, 02, 05, 06, 07, 09).
- **Admission age rule** with override (ADM-01, 02); placement test (ADM-19); several document types (ADM-07, 09, 10).
- **General registration register** (REC-02).
- **Ministry outputs**: exam lists (REC-16), Ministry exports (REC-14).
- **Retention schedule** (REC-19).
- **Results-based outputs**: annual results, pass statements, decisions in the file (REC-09, 10, CRT-04).
- **Regulatory absence workflow**:
  - thresholds by stage, separate-day counts, percentages, at-risk list (ATT-01–03, 05–07, 11);
  - warning letters and receipt (ATT-12, designed only);
  - readmission (ATT-08), dismissal / home study (ATT-05, 14), suspension link (ATT-17), notifications (ATT-13).
- **Behaviour decisions**: penalties, monthly committee report, appeals, disciplinary transfer (DSC-03, 04, 05, 07, 08).
- **Inclusion register** (all INC items).
- **Transfer window**, two-party flow, per-type exit rules, refund and administrative transfer rules (TRF-01, 04, 05, 07–09, 11).
- **Consent register**, DPO, breach procedure, retention (DPP-01, 05–08).
- **Other certificates**: good conduct, to-whom-it-may-concern, withdrawal letter, clearance certificate, ID cards, attestation tracking, former-student statements (CRT-02, 03, 05, 06, 07, 08, 13, 14).
- **Clinic-owned items** (REC-13, HSP-01, 02) and the **safeguarding referral record** (HSP-05).

## 8. Incorrect or risky implementations

| # | Finding | Evidence | Why it matters | P | Proposed fix (not applied) |
|---|---|---|---|---|---|
| R1 | Withdrawal accepted from anyone: optional linked guardian or a free-text name; no educational guardianship check | `Services/StudentAffairs/WithdrawalService.cs:156-187` | Research §5: the main source of legal disputes. Completion changes the status and disables the account | **P0** | Educational-guardian check with a "suspended" state and a Head override (Phase 1) |
| R2 | Every guardian created at enrolment gets `CanPickUp = true` and `IsEmergencyContact = true` | `AdmissionService.cs:546` | A non-custodial or restricted parent named as contact 2 can collect the child until someone edits the link | P1 | Ask the rights per guardian on the enrolment form |
| R3 | The student profile Guardian tab says guardians are not in THRYD and shows no restriction | `Views/Students/Guardian.cshtml:49` | Staff working from the profile cannot see a court-ordered restriction | P1 | Show Student Affairs guardians and a restriction banner (Students module change, needs approval) |
| R4 | A pickup restriction is a bool + note: no document, no expiry, and any `GuardiansManage` holder can lift it alone | `GuardianService.SaveLinkAsync` (`:349-351`) | Safety: lifting a court-ordered restriction should need evidence and approval | P1 | Document + valid-until; lifting needs Head approval |
| R5 | Exit bypass: Super Admin direct status change to Left / Transferred / Graduated | `Controllers/StudentAccountsController.cs:126-130` | No exit type, requester, clearance or guardianship; the register would lack a structured reason | P1 | Require an exit type on that path, or route exits through Student Affairs |
| R6 | Religion (sensitive under Law 151) shown in lists, PDF/Excel and portal without restriction or logging | `Views/Students/_Table.cshtml`, `Services/Pdf/StudentRegister.cs`, `Views/StudentPortal/Profile.cshtml` | Possible non-compliance; outside Student Affairs, so do not change without approval | P1 | Owner and legal decision; then restrict or remove from outputs |
| R7 | The sensitive-access log has no review page; exports with full IDs are not logged as sensitive views | `ErpFoundation.cs:277` (write only), `StudentAffairsAdmin.cs:534` | An audit trail nobody can read does not support accountability | P2 | Super Admin review page; log exports |
| R8 | The 3-consecutive-day alert could be mistaken for the official warning rule | `AttendanceAlertService.cs:56` | Operational alert ≠ regulatory warning | P2 | Keep the alert; build regulatory warnings separately (Phase 4); label the alert as operational |
| R9 | Serial series reset on 1 January (calendar year), not at the academic year | `serials.NextAsync("ADM"/"WD"/"CERT", today.Year)` | ADM-2026-… and ADM-2027-… inside one academic year; a register number must never reset | P3 | Owner decision; the register number gets its own never-resetting series |
| R10 | No national ID format or checksum validation (promised by the design); guardian national ID not unique | `StudentAffairsCommon.cs:176`; no `IX_Guardians_NationalId` | Data quality; duplicate guardians | P2 | Egyptian 14-digit format check (warn); unique filtered index |
| R11 | Finance can be configured to block withdrawal approval | `ClearanceDepartment.BlocksApproval` | Holding the file for fees is legally grey (§10) | P1 (decision) | Keep non-blocking until counsel answers |
| R12 | The research's comparison baseline is the old design, not the code | §4.14 | Planning from the research alone would overestimate coverage | P1 | Use this report as the baseline |
| R13 | `StudentStatus` has DB check constraints (1–5) on `Students` and `StudentStatusChanges` | `Data/SchoolDbContext.cs:136,166` | Adding statuses (Dismissed, Deceased…) needs a migration on core tables | P2 | Model regulatory reasons on exit and readmission records; keep the status set |

An engineering observation that is not a research requirement: national IDs and pickup identity numbers are stored in plain columns (no column encryption). Masking and logging exist. This is worth a security review alongside Law 151, but it is not stated as a legal rule here.

---

## 9. Cross-module integration analysis

| Capability | Owner module | Student Affairs' role | Existing pieces to reuse | Integration |
|---|---|---|---|---|
| Daily and lesson attendance | Attendance | Consumes it; never writes attendance | `StudentArrivalRecord`, `SessionAttendanceRecord`, `IsSchoolDay`, `SchoolHoliday` | Read-only queries (as today) |
| Accepted excuse / medical leave (day level) | **Attendance** | Uses it in warning counts | Lesson-level `Excused` exists | New attendance-owned excuse record; Student Affairs reads it |
| Operational alerts (3-day streak, missed lesson) | Attendance | Displays them | `AttendanceAlert` | As today |
| Regulatory warnings, letters, receipt, at-risk, dismissal recommendation, readmission | **Student Affairs** | Owns them | `SerialCounters`, `ModuleActivities`, PDF service (Arabic fonts) | Warning engine reads attendance + excuses + suspensions |
| Incidents and penalty decisions, committee, appeals | **Behaviour** | Consumes decisions (suspension, disciplinary transfer) | `Incident`, `IncidentStudent`, `DisciplinePolicy` text | Behaviour exposes decisions; Student Affairs reads them for exits and warnings |
| Safeguarding referral (Child Law art. 96) | Behaviour (or a cases module) | Shows a restricted indicator only | `FloorTicket` (social worker) | Restricted, access-logged |
| Medical profile, clinic visits, emergency medical data | **Health & Clinic** | Uses only what safety needs (alert flag, "sent home") | `RequestChannel.Clinic`, design `ClinicVisitId` | Clinic writes; Student Affairs reads flags; inclusion holds decisions, not diagnoses |
| Fees, balances, exemptions, refunds | **Finance** | Reads a clearance hint for the Finance clearance row and clearance documents only | `ClearanceDepartment`, `WithdrawalClearance` | `IClearanceSource` (ERP plan §6) + document allow-list (FIN-08); never gates exams, attendance, records or the enrolment certificate |
| Results, promotion, exam lists, pass statements, language continuation | **Academic** (future) | Uses outcomes for the register, statements, exits | `AcademicYear`, quarters, classes | Later |
| Student identity, class, status history | **Students** | Uses the existing services | `StudentService`, `StudentStatusService`, `StudentTransferHistory` | As today; the Students profile should *display* Student Affairs guardians |
| Grants, serials, timeline, sensitive log | **ERP foundation** | Uses them | `ModuleAccessGrants` etc. | As today |
| Consent register | **Shared** (Student Affairs owns; Clinic and portal consume) | Owns it | — | Other modules check consent status (photos, publication, medical) |
| Configurable regulatory rules | Shared settings | Owns Student Affairs rule sets | `AppSetting` key/value | Rule tables if effective dating or per-stage detail is needed |

No duplicate entity is recommended:
- Student Affairs never stores attendance, incidents, medical detail or invoices.
- Attendance, Behaviour, Clinic and Finance never store registrar decisions.

---

## 10. Legal compliance gaps

Categories:
1. Clearly supported by the source cited in the research.
2. Cited, but the official text must be verified (including research **[للتحقق]**).
3. Common practice rather than a confirmed obligation.
4. Needs the school owner's or legal counsel's confirmation.

This is how the research supports each rule. No legal text was checked for this report.

| Rule | Cited source (research) | Cat. | THRYD | How to implement |
|---|---|---|---|---|
| Compulsory 9 years from age 6; G1 may go down to 5.5 when places are available | Law 139 art. 15 | 1 | Missing | Configurable age rule, Warn + override |
| G10 age ≤ 18 on 1 October | Law 139 art. 23 | 1 | Missing | Same rule table |
| KG1 4–6, G1 6–9 on 1 October | Annual admission rules (press) | 2 | Missing | Effective-dated defaults, editable |
| Private schools apply the same table; exception needs administration approval | Research note **[للتحقق]** | 4 | Missing | Do not hard-block until confirmed |
| Priority: oldest first / siblings / staff children | Public rule; private custom | 3 | Partial | Manual ranking |
| Guardian warned at 10 days' absence by a signed letter; fine 10 EGP | Law 139 art. 19, 21 | 1 | Missing | Letter + receipt; fine not modelled |
| Repeat once per grade, twice per stage | Law 139 art. 24 | 1 | Missing | Academic later |
| Dismissal at 15 consecutive / 30 separate days; 85% to sit exams | Law 139 art. 25 (+ decrees) | 1 for the principle, 2 for current numbers | Missing | Configurable per stage |
| Warnings 5/10/12 and 7/14/21; 70% / 85%; readmission rules; attendance marks; accepted excuse = health-insurance sick leave only | Decrees 162/2024, 151/2026, 137/2024, 138/2024 as amended by 234/2025, 237/2004 **[للتحقق]** | 2 | Missing | Configurable rule set; defaults flagged "unverified" until confirmed |
| File per student + register, Arabic, numbered, stamped, kept at the school | Decree 420 art. 27 | 1 | Partial / Missing | Register (Phase 3) |
| Financial books and receipts | Decree 420 art. 28 | 1 | n/a (Finance) | Finance |
| No exam denial for fees; refunds on transfer; administrative transfer after 2 years | Decree 420 art. 32 | 1 | Holds (no gates); refunds and admin transfer Missing | Constraint + Finance |
| No interview or file-withdrawal fees | Decree 420 art. 13/هـ | 1 | Holds | Constraint on Finance |
| Exemptions ≤ 5%, notify the administration | Decree 420 art. 37 | 1 | Missing | Finance |
| Language-school continuation 50% / 40%; exam lists ≥ 2 months before exams | Decree 420 art. 41 | 1 | Missing | Academic |
| Arabic → language placement test; language → Arabic direct | Decree 420 art. 43 | 1 | Missing | Transfer-in kind (depends on licence, cat. 4) |
| Admission exams per internal regulation; density per licence | Decree 420 art. 26/ط, 12/و, 26/ح | 1 | Partial | Configurable |
| Educational guardianship belongs to the custodian | Child Law art. 54 (parliament news, lawyer site quoting the article) | 1 (official text check recommended) | Missing | Field + document + enforcement with override |
| Default: the father holds educational guardianship without a dispute | Research statement, no citation | 3 / 4 | Missing | Owner and counsel confirm |
| Guardianship renewal or expiry | Press reports | 3 / 4 | Missing | Review date, configurable |
| Child at risk when deprived of education; reporting | Child Law art. 96 | 1 | Missing | Safeguarding referral |
| 4 levels, authorities, gradation, protection committee, monthly report | Decree 150 (press; the school's partial copy is in the Discipline Policy page) | 1 where the school's copy has it, otherwise 2 | Partial (text) | Behaviour decisions |
| Inclusion: +5% above density in private and international schools | Decree 252/2017 + circular 9/2024 | 1 | Missing | Capacity allowance |
| Inclusion procedures (committee, categories, exemption, cancellation at IQ ≥ 85, referral) | Press 2022 / 2024 | 2 | Missing | Configurable lists, not hard rules |
| Consent for under-15s, sensitive data, DPO, licence, 72 h breach notice, retention | Law 151/2020 + reg. 816/2025 via a secondary summary **[verify with a lawyer]** | 2 | Missing | Consent register now; details with counsel |
| Transfer window from July; international secondary restrictions | Annual rules (press, Ahram) | 2 / 4 | Missing | Configurable window; restriction depends on licence |
| Clearance required for a non-paying student's transfer; holding the file | Ministry rules (press); research flags it as grey | 2 / 4 | Partial | Counsel |
| Application documents (mechanised birth certificate, parents' IDs, utility bill, insurance card) | Public-school admission rules / practice | 2 / 3 | Partial | Configurable types |
| School card naming and forms; Ministry forms (Kashf 12, Sijillat 41) | Research **[للتحقق]**; commercial software | 4 / 3 | Missing | Only from the school's forms |
| Permanent retention of register, file and results | Practice **[للتحقق from the archives regulation]** | 3 | Partial | Owner confirms |
| External attestation (administration, then Foreign Affairs) | Practice | 3 | Missing | Tracking only |
| Compulsory-completion certificate issued by the administration | Law 139 art. 18 | 1 | n/a | Never issued by THRYD |
| Clinic register mandatory | Decree 420 art. 27 | 1 | Missing | Clinic |
| Two-party transfer approval | Saudi Noor guide | 3 | Missing | Inspiration only |

**Principles for implementation**
1. No category 2–4 rule becomes a hard block in code.
2. Each rule lives in configuration with:
   - its numeric values;
   - the stages it applies to;
   - the dates it is effective from and to;
   - its source reference text;
   - an enforcement mode: **Off / Warn / Block-with-override**.
3. Every override records who approved it, why, and an optional reference to an official document.

---

## 11. Database and entity gap analysis

**Rule used below.** Make additive changes only:
- new nullable columns or new tables;
- enum values added at the end;
- no change to existing columns, keys or check constraints on core tables.

`StudentAffairsFoundation` is **not applied to the live DB**. Whether to add Phase 1 changes as a second migration before the first live apply is an owner decision (section 16, D-15).

| Research §15.4 proposal | Exists today? | Recommendation |
|---|---|---|
| `StudentGuardian` + `HasEducationalGuardianship`, `EducationalGuardianshipDocumentId?`, `EducationalGuardianshipReviewOn?` | Entity exists; fields do not | Add the three columns, plus `CustodyDocumentId?`, `PickupRestrictionDocumentId?`, `PickupRestrictionValidUntil?`. Document FKs point to `StudentDocuments` (Restrict) |
| `StudentWithdrawal`: requester must hold educational guardianship (or Head override); new types; `MinistryDecisionNumber?` | Entity exists | Service check + override fields (`GuardianshipOverrideBy/Reason/At`); add `DestinationAdministration?`, `DecisionNumber?`, `DecisionDate?`; new `WithdrawalType` values (no DB constraint on `Type`, so no constraint change); optional `Suspended` status means extending `CK_StudentWithdrawals_Status` (Student Affairs table, low risk) |
| `AdmissionApplication`: `AgeOnOctoberFirst` (computed), `AgeRuleOverride` + reason + approver; `PlacementTestRequired/Result` | Entity exists | Compute age in code (not stored); add override fields; add `Kind` (New / TransferIn), `PreviousSchoolType?`, `PlacementRequired`, `PlacementResult?` |
| New `StudentInclusionRecord` | No | New table: StudentId, Category, DecisionNumber, DecisionDate, DecisionBody, Accommodations (text, no diagnosis), SecondLanguageExempt + ConsentId?, CompanionRequired, ReviewOn, Status (Active / Ended), EndReason, documents via `StudentDocuments` |
| New `GuardianConsent` | No | New table: StudentId, GuardianId?, Type, TextVersion, GivenOn, Method (paper / in person / portal), SignedDocumentId?, WithdrawnOn?, WithdrawnBy?, RecordedBy |
| New `AttendanceWarning` (or a `GuardianContact` of type Warning) | `GuardianContact` **does not exist** (design only) | New `AttendanceWarning`: StudentId, AcademicYearId, Stage, Level, Basis (Consecutive / Separate / Percentage), DaysCounted, Period from–to, RuleVersion, Status (Proposed / Issued / Delivered / Cancelled), Serial, IssuedAt/By, DeliveredOn, DeliveryMethod, ReceivedBy, ReceiptDocumentId? |
| Day-level accepted excuse (implied by G6) | No | New **Attendance-owned** `StudentAbsenceExcuse`: StudentId, From, To, Category (configurable), DocumentRef, Accepted / Rejected, DecidedBy/At |
| New `StudentReadmission` (secondary) | No | New table: StudentId, AcademicYearId, Stage, DecisionNumber, DecisionDate, CommitteeNote, FeeReference?, OrdinalInStage |
| `StudentEnrollment` + `RegisterNumber` (permanent, sequential), `LeftReason`, `LeftOn` | **`StudentEnrollment` does not exist** (design only) | New `StudentRegisterEntry` (1 per student, permanent): RegisterNumber (unique, never reused), JoinedOn, JoinedGrade, JoinedKind, LeftOn?, ExitType?, ExitReason?, ExitDocumentRef?, linked from withdrawal completion. Per-year `StudentEnrollment` later, with promotion |
| `IssuedDocument` + `ExternalAttestation` + dates | Entity is **`IssuedCertificate`** | Add `AttestationStatus` (None / Pending / Administration / ForeignAffairs / Delivered) + dates; `ReplacesCertificateId?`; new `CertificateType` values |
| (Implied) document applicability | `StudentDocumentType` | Add `AppliesToStages?`, `Condition?` (additive) |
| (Implied) guardian document link | `StudentDocument` | Add `StudentGuardianId?` (nullable FK) |
| (Implied) guardian ID uniqueness | `Guardian` | Unique filtered index on `NationalId` (check existing duplicates first) |
| (Implied) regulatory rule configuration | `AppSetting` key/value | Simple values in Settings; a `RegulatoryRule` table only if per-stage, effective-dated sets prove necessary |

**Core tables untouched in every phase:** `Students`, `StudentStatusChanges`, `StudentArrivalRecords`, `Incidents`.

---

## 12. Permissions and security gaps

**Missing separation of duties**
- `GuardiansManage` alone can set or lift a pickup restriction and set custody.
- Proposed new permission: **`GuardianshipManage`** (restricted) for:
  - educational guardianship;
  - custody;
  - pickup restrictions;
  - lifting a restriction (with an approval step).

**New permissions needed** (numbers to be appended to `StudentAffairsPermission`):

| Area | Permissions |
|---|---|
| Guardianship | `GuardianshipManage`, `GuardianshipOverride` (Head) |
| Consents | `ConsentsView`, `ConsentsManage` |
| Register | `RegisterView`, `RegisterPrint` |
| Attendance warnings | `WarningsView`, `WarningsIssue`, `ReadmissionManage` |
| Inclusion | `InclusionView` (restricted, logged), `InclusionManage` |
| Admissions | `AdmissionsOverrideRules` (age, documents, capacity) |
| Certificates | `CertificatesAttest` (attestation tracking) |

**Sensitive-log review.** A Super Admin-only page (no staff marker).

**Exports.** An export containing full identity numbers should write `SensitiveAccessLogs` rows, not only an activity row.

**Outside Student Affairs (needs approval before touching)**
- Religion visibility (Students, register, portal).
- Profile guardian display.
- The Student Accounts direct exit path.

**Already correct (keep)**
- Default deny.
- Stage scope on every student query (`StudentReach`).
- Department scope on clearance.
- Antiforgery on every POST.
- No self-approval of withdrawals.
- Portal excludes the Student Affairs tables.

**Verification checklist §2** (authorization tests 2.1–2.10) is still open. It should be completed before any of the above is added.

---

## 13. UI and workflow gaps

| Page / flow | Gap |
|---|---|
| Application detail | No age on 1 October / rule result; no transfer-in section (previous school type, placement); required documents not flagged at decision and enrolment |
| Enrol prompt | No per-guardian rights (pickup, emergency, custody, guardianship) before creation (R2) |
| Guardian link form | No educational guardianship; no document picker for custody, guardianship or restriction; no valid-until; no approval when lifting a restriction |
| Student record (Student Affairs) | No guardianship summary, consent status, inclusion status, register number, decisions list |
| Student profile (Students module) | Guardian tab ignores Student Affairs guardians; no restriction banner in the header (R3) |
| Withdrawal form and detail | Requester not limited to educational guardians; 4 types only; no destination administration or decision; no leaving-documents step; no "suspended – guardianship" state |
| Documents | Expiry shown as text only; no "expired / expiring" list; no guardian-linked documents |
| Attendance follow-up | Operational only; no regulatory warnings, percentages, at-risk list, letters or receipt |
| Certificates | One type; no attestation tracking; no former-student statement |
| Reports | No Arabic register PDF; no inclusion, warnings, consent or exam-list reports |
| Settings | No regulatory rule sets (age, absence), transfer window, consent texts and versions, retention classes, DPO |
| Super Admin | No sensitive access log page |

---

## 14. Prioritised gap matrix

**Track** column:
- **Now**: must implement now.
- **Later**: can be implemented later.
- **Owner**: requires a school-owner decision.
- **Legal**: requires legal verification.
- **Module**: depends on another THRYD module.

| ID | Requirement | Current status | Existing implementation | Missing functionality | P | Dependencies | Track |
|---|---|---|---|---|---|---|---|
| GM-01 | Withdrawals only from the educational guardian (GRD-04) | Incorrect | Optional guardian or free text | Guardian check, suspended state, Head override | P0 | GM-02 | Now · Owner |
| GM-02 | Educational guardianship model (GRD-01–03, 05–07, 09; ADM-07) | Missing | `HasLegalCustody` only | Field, documents, review date, dispute flag | P1 | — | Now · Owner · Legal |
| GM-03 | Consent register (DPP-01, DPP-08, INC-11) | Missing | — | `GuardianConsent`, consent status, texts and versions | P0 | — | Now · Legal |
| GM-04 | Pickup restriction evidence and lifecycle (GRD-08, HSP-04) | Partial | Bool + note, enforced at release | Document, valid-until, approval to lift | P1 | GM-02 | Now |
| GM-05 | Default rights at enrolment (R2) | Incorrect / risky | All links can pick up | Per-guardian choice | P1 | — | Now · Owner |
| GM-06 | Guardians and restrictions on the student profile (GRD-11) | Incorrect | Misleading note | Read-only Student Affairs guardian card + banner | P1 | Students module | Now · Owner (approval) |
| GM-07 | Exit bypass via Student Accounts (TRF-16) | Incorrect | Direct status change | Exit type or route through Student Affairs | P1 | Students | Now · Owner |
| GM-08 | Admission age on 1 October with override (ADM-01–03, 23) | Missing | — | Rule table, display, override record | P1 | — | Now · Owner · Legal |
| GM-09 | Sensitive data: Religion, photos, log review, export logging (DPP-04, 09) | Partial | ID masking + log | Decisions + review page | P1 | Students | Now · Owner · Legal |
| GM-10 | DPO, licence, breach procedure, retention schedule (DPP-05–07, REC-19) | Missing | — | Organisational + settings | P1 | — | Owner · Legal |
| GM-11 | Official admission document set (ADM-05–07, 09–13, 15, 16) | Partial | 8 configurable types | Types (Settings), conditions, enforcement | P1 | — | Now (types) · Later (conditions) |
| GM-12 | General registration register + permanent number + Arabic PDF (REC-02–05, 17) | Missing | Class roster PDF; `StudentNumber` | `StudentRegisterEntry`, back-fill, Arabic print | P1 | — | Owner (Q15) |
| GM-13 | Exit types, per-type rules, leaving documents (TRF-10–12, 14; DSC-07) | Partial | 4 types | 5 types, rules, documents, decision fields | P2 | Behaviour, Finance | Later · Owner |
| GM-14 | Day-level documented excuse (ATT-10) | Partial | Lesson `Excused` | Attendance-owned excuse record | P1 | Attendance | Module · Owner |
| GM-15 | Absence warning engine (ATT-01–03, 11) | Missing | 3-day alert | Per-stage rules, counts, proposals | P1 | GM-14 | Owner (Q12) · Legal |
| GM-16 | Warning letters + receipt + notification (ATT-12, 13) | Missing / Designed Only | — | Letter PDF, serial, delivery, receipt | P1 | GM-15 | Owner (wording) |
| GM-17 | Attendance % and at-risk list (ATT-06, 07) | Missing | — | Calculation + list | P1 | GM-14 | Legal |
| GM-18 | Secondary dismissal, home study, readmission (ATT-05, 08, 14) | Missing | — | Records and decisions | P2 | GM-15 | Owner (Q10) |
| GM-19 | Suspension as state (ATT-17, DSC-08) | Missing | — | From Behaviour decisions | P2 | Behaviour | Module |
| GM-20 | Behaviour decisions, committee report, appeals (DSC-02–06, 09) | Missing / Partial | Incidents + policy text | Decision model, monthly report | P2 | Behaviour | Module |
| GM-21 | Safeguarding referral (HSP-05) | Missing | FloorTicket | Restricted referral record | P1 | Behaviour | Module · Owner |
| GM-22 | Inclusion register, +5%, report (INC-01–11, ADM-20) | Missing | Capacity block | `StudentInclusionRecord`, allowance, report | P2 | Clinic | Owner (Q14) |
| GM-23 | Transfer-in specifics (ADM-19, 21, 22; TRF-02–04) | Partial / Missing | Previous school fields | Kind, placement, restrictions | P2 | — | Owner (Q10) |
| GM-24 | Transfer window (TRF-01) | Missing | — | Setting + warning | P3 | — | Later |
| GM-25 | Finance must never gate education (FIN-01–03, ADM-18) | Implemented (no gates) | — | Constraint tests when Finance exists | P0 | Finance | Module |
| GM-26 | Clearance / file withholding legality (FIN-04, 05; TRF-06) | Needs Confirmation | Configurable blocking | Counsel's answer | P1 | Finance | Legal |
| GM-27 | Finance-owned rules (FIN-06, 07; TRF-07, 08) | Missing | — | Finance | P3 | Finance | Module |
| GM-28 | Eligibility allow-list (FIN-08) | Designed Only | — | Allow-list + tests | P1 | Finance | Module · Legal |
| GM-29 | More certificates (CRT-02, 03, 05, 13) | Designed Only | Enrolment only | Types + templates | P2 | Behaviour | Owner (wording) |
| GM-30 | Attestation tracking (CRT-08) | Missing | — | Status + dates | P2 | — | Later |
| GM-31 | Former-student statements (REC-20, CRT-14) | Missing | Active only | From the register | P2 | GM-12 | Later |
| GM-32 | Serial year basis, reissue link (CRT-09, 10; R9) | Decision | Calendar-year series | Decision; `ReplacesCertificateId` | P3 | — | Owner |
| GM-33 | Results-based outputs (LC-06, REC-09, 16; CRT-04; TRF-05; ATT-09) | Missing | — | Academic module | P2 | Academic | Module |
| GM-34 | Ministry codes and forms (REC-07, 14, 15; CRT-07) | Missing / Designed Only | — | From the school's forms | P2 | — | Owner (Q16) |
| GM-35 | Clinic integration (REC-13; HSP-01, 02, 07) | Missing | `RequestChannel.Clinic` | Clinic module | P1 | Clinic | Module (next) |
| GM-36 | Guardian notifications (ATT-13) | Missing | — | Provider | P3 | — | Owner |
| GM-37 | Guardian duplicates by national ID; ID validation (GRD-12; R10) | Partial | Phone matching | Unique index, format check | P2 | — | Later |
| GM-38 | Document expiry tracking (ADM-06, GRD-10) | Partial | ExpiryDate text | Expiring / expired list | P2 | — | Later |

---

## 15. Recommended implementation roadmap (not started; awaiting approval)

**Ground rules for every phase**
- Keep everything that works.
- Additive migrations only: one per phase, rehearsed on a restored copy (never live without approval).
- Build to `ArtifactsPath`; tests on `THRYD_TEST_DB=SchoolManagementDb_TestsErp`.
- The full suite stays green (901 today).
- Each phase stops for review.
- Any change outside Student Affairs (Students, Attendance, Behaviour) needs explicit approval first.

### Phase 0: safety corrections without schema change (Student Affairs only, plus approved display changes)

**Scope**
- R2: per-guardian rights on the enrolment prompt.
- R1 interim: withdrawal requester must be a linked guardian; the free-text name is kept only with a recorded reason.
- R7: Super Admin sensitive-log page; export logging.
- R8: label the operational alert.
- After approval, R3: read-only guardian card and restriction banner on the student profile.

**Entities:** none. **Database:** none.

**Services**
- `AdmissionService.EnrollAsync` form fields.
- `WithdrawalService.CreateAsync` validation.
- New read service for `SensitiveAccessLogs`.
- `StudentAffairsReportService` logs exports.

**UI:** enrol prompt, withdrawal form, `/student-affairs/access-log`; the Students Guardian tab (approval).

**Permissions:** log page Super Admin only.

**Tests**
- Enrolment with "no pickup" for guardian 2.
- Withdrawal refused without a linked guardian.
- Export writes a sensitive log row.
- The log page refuses staff (403).

**Acceptance**
- No new guardian gets pickup rights without an explicit choice.
- No withdrawal without an identified requester.
- Every identity-number export is in the log.
- Suite green.

### Phase 1: educational guardianship, custody evidence and the admission age rule (migration `StudentAffairsGuardianship`)

**Scope:** GM-01, GM-02, GM-04, GM-08, GM-11 (types via Settings + applicability), GM-37.

**Entities**
- `StudentGuardian` + guardianship / custody / restriction document IDs, `ReviewOn`, `ValidUntil`.
- `StudentDocument` + `StudentGuardianId?`.
- `StudentDocumentType` + `AppliesToStages?`, `Condition?`.
- `AdmissionApplication` + override fields, `Kind`, placement fields.
- `StudentWithdrawal` + guardianship override fields, destination administration, decision number and date; optional `Suspended` status (extends a Student Affairs check constraint only).
- Unique filtered index on `Guardian.NationalId`, after a duplicate check.

**Services**
- `GuardianService`: guardianship and restriction rules; lifting a restriction needs `GuardianshipOverride`.
- `WithdrawalService`: requester must hold guardianship, otherwise Suspended pending override.
- `AdmissionService`: age-on-1-October rule (Settings: per-grade min/max, mode, effective year), required-document warnings.

**UI:** link form, record page summary, application rule panel, withdrawal detail banner, Settings → Admission rules.

**Permissions:** `GuardianshipManage`, `GuardianshipOverride`, `AdmissionsOverrideRules`.

**Integrations:** none outside Student Affairs.

**Tests**
- A non-guardian request is suspended.
- An override needs a reason.
- A restriction cannot be lifted without the permission.
- Age warn and block modes.
- A G1 exception band.
- Document applicability counts.
- Migration up and down on a rehearsal copy.

**Acceptance**
- A father, mother or other relative without recorded guardianship cannot complete a withdrawal without a Head override with reason.
- Age on 1 October is shown on every application with a birth date.
- Rules are editable without code.

### Phase 2: data protection (migration `StudentAffairsConsent`)

**Scope:** GM-03, GM-09 (after decisions), GM-10 (settings part), REC-19 policy.

**Entities:** `GuardianConsent`; consent text versions in Settings.

**Services:** consent record / withdraw / status; consent status shown to Clinic and photo features later.

**UI:** consent tab on the student record; consent report ("students without processing consent"); DPO in Settings.

**Permissions:** `ConsentsView`, `ConsentsManage`.

**Integrations**
- Photos (Students module) show a consent indicator (approval).
- Religion visibility change only after the owner and legal decision.

**Tests:** record, withdraw and re-give; the report counts; permissions.

**Acceptance:** each student shows a current consent status per type; withdrawal of consent is dated and kept.

### Phase 3: official register and exits (migration `StudentAffairsRegister`)

**Scope:** GM-12, GM-13, GM-07, GM-29 (withdrawal letter, clearance certificate), GM-31, GM-32 decisions.

**Entities**
- `StudentRegisterEntry` with a never-resetting `RegisterNumber`.
- New `WithdrawalType` values.
- `IssuedCertificate` + new `CertificateType` values, `ReplacesCertificateId`, attestation fields (GM-30).

**Services**
- Register back-fill: previewed, Super Admin, the 420 existing students in the owner-approved order.
- Withdrawal completion writes the left date and exit type.
- Leaving-documents step.
- Former-student statement.

**UI:** register list + Arabic PDF (page-numbered); withdrawal leaving-documents step; certificate types.

**Permissions:** `RegisterView`, `RegisterPrint`, `CertificatesAttest`.

**Integrations:** the Student Accounts direct status path asks for an exit type or redirects to Student Affairs (approval).

**Tests**
- Register numbers are never reused.
- Leavers stay in the register.
- The back-fill preview equals the apply result.
- Every exit type maps to the right `StudentStatus`.

**Acceptance:** a printable Arabic register containing every student ever enrolled, with joined and left dates and reasons.

### Phase 4: regulatory attendance (migrations `AttendanceExcuses` in Attendance and `StudentAffairsWarnings`)

**Scope:** GM-14 to GM-18.

**Entities**
- Attendance-owned `StudentAbsenceExcuse`.
- Student Affairs `AttendanceWarning`, `StudentReadmission`.
- Rule sets per stage in Settings.

**Services**
- Warning evaluator: reads day records + excuses + holidays + suspensions; proposes warnings, idempotent.
- Letters (Arabic PDF, serial), delivery and receipt.
- Attendance percentage and at-risk list.
- Secondary dismissal recommendation → decision → exit type.

**UI:** warnings queue, student warning history, letters, at-risk list, readmission form.

**Permissions:** `WarningsView`, `WarningsIssue`, `ReadmissionManage`.

**Integrations:** Attendance (excuses), Behaviour (suspensions, when available).

**Tests**
- Consecutive and separate counting across holidays.
- Accepted excuses excluded.
- No duplicate warning per level.
- Percentages against fixtures.
- Letters numbered.

**Acceptance:** for a fixture year, the warnings proposed exactly match the configured rules; nothing changes attendance records.

### Phase 5: inclusion (migration `StudentAffairsInclusion`)

**Scope:** GM-22.

**Entities:** `StudentInclusionRecord`.

**Services:** capacity check allows licensed + 5% for active inclusion students (via `StudentService` hook, approval); inclusion report.

**UI:** inclusion tab (restricted, logged).

**Permissions:** `InclusionView`, `InclusionManage`.

**Integrations:** Clinic holds medical detail; consent for the language exemption.

**Tests:** capacity allowance only with an active record; restricted view logged.

**Acceptance:** inclusion students listed with decision references; the capacity rule behaves as configured.

### Phase 6: dependent modules (each in its own module plan)

- **Health & Clinic (next):** medical profile and emergency data (GM-35), `ClinicVisitId` on dismissals, clinic clearance hints.
- **Behaviour:** penalty decisions, committee monthly report, suspension feed, safeguarding referral (GM-19 to GM-21).
- **Finance:** constraint tests (GM-25), eligibility allow-list (GM-28), clearance hint, exemptions and administrative transfer (GM-27), after counsel (GM-26).
- **Academic results:** promotion, exam lists, pass statements, language continuation (GM-33).

### Phase 7: external outputs

Ministry exports and forms (GM-34), transfer window (GM-24), notifications (GM-36), document expiry lists (GM-38), ID cards. All after the owner supplies the forms and providers.

**Regression for every phase**
- Full suite.
- Student Affairs tests extended per phase.
- Rendering test.
- Browser check of changed pages (light and dark, desktop / tablet / mobile).
- Migration rehearsal on `SchoolManagementDb_ErpRehearsal` (storage location still awaiting approval).

---

## 16. School-owner decisions required

Recommended defaults are proposals, not decisions.

| # | Question | Why it matters | Recommended default |
|---|---|---|---|
| D-01 (Q10) | Licence type (Arabic / language / international) and licensed stages and grades (Pre-K? up to G12?) | Decides placement tests, language continuation, international secondary restrictions, secondary absence rules | Clarify before Phase 1 rules are switched on |
| D-02 (Q11) | Age rule: enforce or warn with override? Who approves exceptions? Is an administration approval reference required? | Ministry systems reject wrong ages | Warn + documented override by the Student Affairs Head |
| D-03 (Q12) | Absence rules: the Ministry table (5/10/12, 7/14/21; 70% / 85%) or a stricter school regulation? | Warning engine defaults | Ministry table as configurable defaults, marked unverified until checked |
| D-04 | Which excuses are accepted (health-insurance sick leave only, or also private doctors)? | Decides which absences count | Configurable list; start with the research rule |
| D-05 (Q13) | Who is the Data Protection Officer? Have parents' written consents been collected (paper)? | Law 151 | Record existing paper consents in the register; collect missing ones with re-registration |
| D-06 (Q14) | Are there inclusion students now, and in which categories? | Whether Phase 5 is needed soon | Build the record when the first case exists |
| D-07 (Q15) | Should the general register be printed from THRYD? Is there an existing paper register whose numbers must be kept? Is `StudentNumber` the register number? | The numbering cannot be changed later | Print from THRYD; import existing register numbers; never reuse |
| D-08 (Q16) | Which official forms does the administration require (Kashf 12, Sijillat 41, exam lists, school card)? Copies needed | Exports must match the real forms | Collect the current paper forms first |
| D-09 | Approved retention periods per data class | Law 151; purge design | Permanent: register, file, results; operational data per a schedule set with counsel |
| D-10 | Withdrawal by someone without educational guardianship: refuse, suspend, or allow with a Head override? | R1 / GM-01 | Suspend; Head override with reason + document |
| D-11 | Can Finance clearance block withdrawal approval? (legal counsel) | Decree 420 limits; R11 | Keep non-blocking until counsel answers |
| D-12 | Who may see a student's religion, and should it print on registers? | Sensitive data (R6) | Restricted view + logged; not printed unless an official form requires it |
| D-13 | Photo and publication consent: required before photos are used beyond identification? | Law 151; photos already stored | Yes, per consent type |
| D-14 | Default pickup rights for guardians created at enrolment | R2 | No default: choose per guardian |
| D-15 | Apply the Student Affairs migration to live as is (ERP D1), or together with Phase 1? | One reviewed schema change instead of two | Finish the verification checklist, then decide; Phase 1 is additive either way |
| D-16 | Graduation / leaving via Student Accounts: keep the direct path or route through Student Affairs? | R5 | Route through Student Affairs; keep the direct path for corrections with a required exit type |
| D-17 | Serial numbers per calendar year or per academic year? | R9 | Academic year for ADM / WD; register number never resets |
| D-18 | Certificate wording and signatories (design Q3, ERP D2) | Certificates stay disabled until filled | Use the school's current paper wording |
| D-19 | Statements for former students: allowed, and with what wording? | Requests years later | Yes, from the register |
| D-20 | Guardian notifications: which channel (SMS / WhatsApp provider), if any? | Warning delivery | Record delivery manually until a provider is chosen |
| D-21 | Approval to change Students-module views (Guardian tab, Religion display, status path) | Outside Student Affairs | Approve as part of Phase 0 / 2 / 3 |
| D-22 | Open design questions still relevant: Q1 (no guardians from bare phone numbers, followed in code), Q4 (enrolment rows for the 420), Q5 (early dismissal → Excused), Q7 (clearance departments), Q8 (who holds grants), Q9 (ID number of non-guardian pickup, followed in code as optional with an identity check) | Carried over | Q4 → covered by the register back-fill; others as in the design |

---

## 17. Risks and dependencies

1. **Legal uncertainty.** Many numbers are category 2 or 4. Building them as hard rules would create wrong refusals; everything stays configurable with overrides.
2. **Live data.** The Student Affairs migration is unapplied.
   - Every phase adds an additive migration that must be rehearsed on a restored copy. The rehearsal storage location is still awaiting approval.
   - `MigrateOnStartup=true` means a normal start applies pending migrations.
3. **Back-fill of 420 students.** The register numbers and guardianship data for existing students need source data (paper register, files). Nothing may be invented ("Not recorded" until known).
4. **Cross-module edits.** Phases 0, 2, 3 and 5 touch Students, Attendance or `StudentService` display or hooks. Each needs explicit approval and regression tests.
5. **Dependencies on unbuilt modules.**
   - Clinic (next): GM-35, medical side of inclusion.
   - Behaviour decisions: GM-19 to GM-21.
   - Finance: GM-25 to GM-28.
   - Academic results: GM-33.
6. **Files outside backups.** Guardianship, consent and decision documents are files in `App_Data`, not in `.bak` backups. The backup procedure must copy them.
7. **Verification debt.** `STUDENT_AFFAIRS_VERIFICATION.md` is entirely unchecked. New phases should not start on an unverified base.
8. **Research baseline mismatch** (R12). Use this report, not research §15, for planning.
9. **Workload at the gate.** More checks (documents, validity) must not slow releases. The gate screen should show only allowed / not allowed and the reason.

## 18. Final readiness assessment

| Dimension | Assessment |
|---|---|
| Engineering quality of what is built | Good: consistent services, permissions and stage scoping, audit, concurrency-safe serials, no hard deletes, 31 tests passing |
| Operational registrar use (admissions, records, guardians, dismissals, withdrawals, documents, enrolment certificate) | Ready for rehearsal and trial once the verification checklist is done |
| Egyptian regulatory compliance | **Not ready.** Missing:<br>• educational guardianship (with an incorrect withdrawal path);<br>• consent register;<br>• general register;<br>• regulatory absence workflow;<br>• age rule;<br>• inclusion |
| Safety (pickup) | Core enforcement correct; three risks to fix first (R2, R3, R4) |
| Data protection | Partial: identity numbers protected; consent, Religion handling, log review and retention missing |
| Production state | Not deployed: migration not applied to live; the module exists only on the working tree |

**Recommendation**
1. Approve Phase 0 and the owner decisions D-01, D-02, D-10, D-12, D-14, D-15.
2. Complete the verification checklist.
3. Then build Phase 1 and Phase 2 before the module is used as the school's official registrar system.
4. Health & Clinic can proceed in parallel, because its integration points (GM-35) are already identified.
