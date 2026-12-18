# Health & Clinic (العيادة المدرسية): Phase 0 audit and implementation blueprint

> **Superseded in part (18 Dec 2026):** Health & Clinic no longer uses field or file encryption, key rings, certificates, `RealDataApproved`, `SyntheticDataOnly` or a records lock; clinic records are stored like every other module's and reached through sign-in, permissions, consent and the access log. Current record: `docs/erp/HEALTH_CLINIC_NO_ENCRYPTION_2026-12-18.md`.

**Date:** 13 December 2026. **Revision 2** (same day): the owner's decisions D1–D14 are recorded in §0 and applied throughout. **Revision 3** (same day): the owner resolved open items O4, O15 and O18 (§0.3). **Revision 4** (same day): the owner resolved open items O10, O11, O12 and O13 (§0.4); these are decisions only, and nothing was implemented under them. **Revision 4.1** (same day): final corrections to revision 4. The owner resolved C12 and the O10 automatic-refresh rule, and approved a dedicated admission upload permission (O12); health classification is by `IsHealthDocument` only (O11); the Phase 1a status, test count and migration plan are brought up to date (§0.5).

**Revision 5 (15 December 2026): owner directive "Full Functionality".** The owner, as final business decision-maker, resolved O6, O7, O9 and the controlled-medicine procedure, and asked for Super Admin configuration control without approval workflows the owner did not choose. Phase 1f implements this (§0.6). **§0.6 supersedes the status lines below and every "open" mark for O6, O7, O9 and the controlled-medicine procedure elsewhere in this document.** The status lines of revision 4.1 are kept as history; the current state is in `docs/erp/HEALTH_CLINIC_FULL_FUNCTIONALITY_2026-12-15.md`.

**Status (revision 4.1).** The implementation facts below are **as reported** in `docs/erp/HEALTH_CLINIC_PHASE1A_REPORT.md` and the Phase 1a completion report of 13 Dec 2026. This document does not verify them independently.
- **Phase 0 (design):** complete; this document.
- **Phase 1a (security foundation):** implemented in source. Its migration `20261213205931_HealthClinicPhase1aFoundation` exists in source and was applied only to the isolated test database `SchoolManagementDb_TestsErp`, by the test fixture.
- **Phase 1b (records, consents, staff notices, health documents):** implemented in source on 14 Dec 2026 under the owner's execution authorisation; see `docs/erp/HEALTH_CLINIC_PHASE1B_REPORT.md` (as reported there: 1,057/1,057 tests). Its migration `20261213221647_HealthClinicPhase1bRecords` exists in source and was applied only to `SchoolManagementDb_TestsErp`, by the test fixture; idempotent review scripts are in `docs/erp/sql/`. One owner decision is open (health-document upload for an enrolled student; report, "Owner decision needed"). Awaiting the owner's review.
- **Live database:** **not migrated** by any Health & Clinic migration.
- **Production:** nothing is approved. `HealthClinic:Enabled` and `HealthClinic:RealDataApproved` default to false. No gate in §12.1 has passed.
- **Phases 1c–1e:** not started and not authorised.
- The decisions are architecture choices. **They are not authorisation to implement, generate or apply a migration, touch the live database or deploy.**
- Real medical data stays blocked until the activation gates in §12.1 are closed.

**Requirements source:** `C:\Users\user\Downloads\HEALTH_CLINIC_RESEARCH.md` (12 Dec 2026, 570 lines; read only, not moved or changed).
- It is the functional source of truth.
- Its terminology, its MVP / Phase 2 / Phase 3 split (§21) and its gap codes H1–H15 (§19.2) and question codes Q17–Q26 (§22) are kept as written.

**Other sources read**
- **`C:\Users\user\Downloads\THRYD - Claude Code.pdf`** (23 pages): another rendering of the same research, with no additional requirements (Appendix A).
- **Project documents:**
  - `CLAUDE.md` and `PROJECT_HANDOVER_AUDIT.md`;
  - `docs/erp/ERP_EXPANSION_PLAN.md`, `STUDENT_AFFAIRS_COMPLETION_2026-12-13.md`, `STUDENT_AFFAIRS_P1_COMPLIANCE_2026-12-13.md`, `STUDENT_AFFAIRS_VERIFICATION.md` and `STUDENT_AFFAIRS_GAP_ANALYSIS.md` (sections relevant to health).
- **`NEW_MODULES_PROMPT.md`:** not present in the repository, the 11 Dec pre-rollback backup, Downloads or Desktop. The research quotes its §4.2; this blueprint relies on those quotations.
- **The earlier design** `E:\noo\_PreRollbackBackup_20261211_181622\SchoolManagement\docs\project-knowledge\modules\HEALTH_CLINIC_DESIGN.md` (11 Dec, written before the rollback and before the research). It is reconciled in Appendix B.

**Evidence rules**
- **File paths** are relative to `src/SchoolManagement.Web/` unless stated.
- **Code facts** were read from the working tree on 13 Dec 2026.
- **The database** was not connected to for this audit. Database facts come from the model snapshot, the migrations and the records of the 13 Dec live migration.

---

## 0. Owner decision register (revision 2)

On 13 December 2026 the school owner chose decisions D1–D14 from the options in revision 1. This revision builds them into the blueprint.

**What these decisions do not authorise:**
- They are **architecture decisions only**. They do not authorise writing code, generating a migration, reading or changing the live database, configuring hosting, or deploying.
- Implementation needs a separate authorisation.
- Generating the migration needs that same implementation authorisation.
- Applying the migration to production needs another, independent approval.
- Real medical data stays blocked until the activation gates in §12.1 are closed.

**How this register should be read:**
- **Decided by:** the school owner, for every row.
- **Owning module:** the module that owns the resulting records and behaviour.
- **Open items:** the "O" numbers point to §12.3. Each is a point the decision leaves open, or a conflict found in the code. None of them was resolved by assumption in this revision.

| # | Decision (owner's choice) | Owning module | Other modules touched | Phase | Blocks real data | Open items |
|---|---|---|---|---|---|---|
| **D1** | **A.** Extend `SensitiveAccessLogs` with optional `Action`, `SubjectStudentId`, `Reason`, `BreakGlassSessionId`. Structured actions View, Print, Download, Export, Edit, BreakGlassView. Indexes for investigation. No second logging system. The existing logger side effect is documented, not fixed. No database trigger | ERP foundation (shared) | Student Affairs (8 existing call sites, unchanged) | 1a | Yes (access logging is a gate) | O1 logger side effect, O2 trigger (not approved), O3 log retention |
| **D2** | **A.** Reuse `GuardianConsent`: purposes 6 Health data processing and 7 Standing medication (owned by Health & Clinic), and 8 Vaccination (reserved for Phase 2). Optional `ValidFrom`, `ValidUntil`, `Scope`. Purpose 4 stays owned by Student Affairs; the clinic may read it. Student Affairs neither manages nor **displays** health consents. Health-consent copies go to clinic storage | Health & Clinic (6–8); Student Affairs (1–5) | Student Affairs consent pages and service | Schema 1a; function 1b | Yes (G4 wording, O5 legal) | O4 **resolved** (scope codes, §0.3), O5 guardian eligibility and age (legal) |
| **D3** | **A.** Attendance-owned `AttendanceExcuse`: student, date or range, reason category, supporting document reference, approval status, created and approved by and at, revocation with audit. The original attendance record is never changed. No school-day Excused status. Lesson-level Excused unchanged | Attendance (excuse and its consequences); Health & Clinic (medical evidence) | Attendance alerts, reports, Student Portal attendance | 1e | No | O6 who approves the excuse, O7 excuse for "sent home" |
| **D4** | **A + ii.** The clinic creates an existing `DismissalRequest` (status Requested) through an internal method, in the same transaction as the visit, linked to the visit, with the fixed reason "Sent home by the school clinic". Student Affairs approves or rejects; the gate releases. No automatic approval. Nurses get no Student Affairs dismissal permissions | Student Affairs (request, approval, release); Health & Clinic (link, disposition) | `DismissalService` (new internal method) | 1c | No | O8 pickup person at creation |
| **D5** | **A.** Explicit confirmation by clinic staff records the return on the linked `StudentMovement`: actual confirmation time, acting staff member, link to the visit, dedicated method with a clinic permission. Never automatic | Floor Audit (movement); Health & Clinic (confirmation) | `StudentMovementService` (new method) | 1c | No | — |
| **D6** | **A.** No change to Floor Monitoring in the MVP. The clinic shows an "Unidentified exits" indicator from the counts, which never claims to identify students. Per-student tracking is Phase 2, with separate approval | Floor Monitoring (unchanged) | None | 1c (indicator only) | No | — |
| **D7** | **A.** The clinic enters an incident reference `INC-yyyy-nnnn`. THRYD checks that the incident exists, that the student is on it, and the clinic permission. The clinic sees the reference and date only. The incident page shows a read-only "injury report linked" indicator. No copying, no general incident access, no clinic-created incidents | Behaviour / Incidents (incident); Health & Clinic (injury report, link) | Incident page (indicator) | 1e | No | O9 disclosure through validation messages |
| **D8** | **A.** A teacher-facing StaffNotice is generated and shown only with a valid health-data consent (validity **and scope** checked), only through the clinic workflow, as the minimum notice, with access logged. **No vital-interest exception and no consent bypass**; doctor approval alone is not a legal basis. The emergency-critical question stays open for legal and DPO review | Health & Clinic | Attendance register, class roster, floor views, profile header (display only) | 1b | **Yes**, until the legal basis is resolved | O4 **resolved** (`StaffSafetyNotices` required, §0.3), O10 **resolved** (every icon shown, text reveal and print logged, §0.4), Q-L3 |
| **D9** | **B + C.** New health uploads go to protected clinic storage. Existing files of health document types stay where they are, but opening them needs a clinic permission. Which types are health types is decided by the `IsHealthDocument` classification, never by id (O11); types 6 and 8 were the known health types when D9 was decided and are assessed like any other. **Student Affairs may see the full available metadata of health documents in its lists, but never their file contents; a file is opened only through the clinic path, with its permission and access logging (owner decision on C12, revision 4.1).** Existing files are not moved, copied, deleted, renamed or changed. No live count without separate approval. Option D is not implemented | Health & Clinic (contents, new files); Student Affairs (checklist status, existing rows) | Student Affairs documents, admission documents, settings | 1b | Yes | O11 **resolved** (`IsHealthDocument` flag), O12 **resolved** (clinic files may belong to an application and move at enrolment; dedicated admission upload permission, §0.5), O13 **resolved** (full metadata in Student Affairs lists, no content access): §0.4; C12 **resolved** (§0.5); C13 |
| **D10** | **A.** Inventory & Assets owns stock, medicine expiry, supplies, adjustments, procurement and movements. The clinic reads it through an authorised integration, or the integration waits. No temporary duplicate stock system. Medication administration is recorded independently by the clinic | Inventory & Assets | None now | Phase 2 | No | O14 per-student medicine counts and label expiry in 1d |
| **D11** | **B.** Students only in the MVP. No staff health profiles, staff visits, employee health information or employee-health permissions. The design stays extensible | Health & Clinic | None | All MVP | No | Owner deviation from research Q23 recorded |
| **D12** | **A.** A dedicated clinic `MedicationErrorReport`, sensitivity S4: restricted permissions, audit trail, related order or dose, time of the error and time reported, description, immediate response, follow-up, review status and reviewer. Not duplicated in Behaviour | Health & Clinic | None | 1d | No | — |
| **D13** | **A.** Super Admin only, with real-person accountability. Each break-glass session requires and records the real person, the student, the reason, the time, a session id, the records and sections accessed, and the actions. It sends a security notification and has a review capability. No principal break-glass; no two-person approval | Health & Clinic | Accounts (identity of the acting person) | 1a | Yes | O15 **resolved** (individual Super Admin accounts, §0.3; implementation separate, gate G15), O16 notification channel |
| **D14** | **Part 1 A.** A persistent, protected Data Protection key ring (outside the web root and `App_Data`, application name `THRYD`, protected at rest, backed up separately, existing keys preserved where possible), **only after the hosting capabilities are verified**. **Part 2 (ii).** A dedicated AES-256-GCM, versioned, certificate-protected key for medical text and files, with rotation and re-encryption. The development key is never used for real data. No raw keys in code, appsettings or the database | ERP foundation / hosting (Part 1); Health & Clinic (Part 2) | Sign-in cookies, anti-forgery, PTC tokens (Part 1) | 1a (development key only) | **Yes** (G1, G6) | O17 hosting capabilities (5 checks), O18 **resolved** (independent specialist review, §0.3; gate G14), O19 publish runs migrations |

### 0.1 Conflicts found while applying the decisions

These conflicts are documented rather than resolved by guessing. Where the decision is explicit, the blueprint now follows it.

| # | Conflict | Where | How this revision handles it |
|---|---|---|---|
| C1 | **D8** requires access to protected notices to be logged. Revision 1 (§6.3) said inline notice display was not logged | Blueprint §6.3 | Revised: notice text is logged. **Revision 4 (O10 resolved, option B):** every icon shown is also logged, as are text reveals and prints (§6.3) |
| C2 | **D2** forbids Student Affairs from displaying health-consent status. Revision 1 (§5.3) let Student Affairs `ConsentsView` holders see the status. In code, every Student Affairs consent screen lists *all* purposes (`ConsentLabels.Purposes = Enum.GetValues<ConsentPurpose>()`). It is used in `ConsentService` at lines 191, 213 and 254, in `Consents.cshtml` and `StudentConsents.cshtml`, and the form takes any purpose | Blueprint §5.3; `Services/StudentAffairs/ConsentService.cs:22` | Revised: Student Affairs uses a list of the purposes it owns (1–5), and its record method refuses purposes 6–8. The existing test at `StudentAffairsComplianceTests.cs:475` stays valid unchanged, because it checks only the purposes on Student Affairs' list |
| C3 | **D11** removes staff patients. Revision 1 had `PatientKind`, `StaffMemberId`, permission `StaffPatients 90` and staff injuries. The research (Q23) recommended staff visits | Blueprint §4.5, §4.7, §5 | Revised: students only. The deviation from the research recommendation is recorded as an owner decision |
| C4 | **D13** gives break-glass to the Super Admin only. Revision 1 had a grantable `BreakGlass 95`. The code also has **one configured Super Admin account** (`AccountOptions.SuperAdminEmail`, `AccountProvisioningService.EnsureSuperAdminAsync`), so THRYD cannot verify *which person* is using it | Blueprint §5.1; `Services/Accounts/AccountCore.cs:32` | Revised: no grantable break-glass permission. **Revision 3 (O15 resolved):** break-glass is tied to individually authenticated Super Admin accounts; a typed name or a password re-entry under the shared account is not identity. The personal-account implementation is separate work with its own security review (gate G15); until it is verified, break-glass is not suitable for real data |
| C5 | **D14 Part 2** replaces revision 1's plan to encrypt fields with ASP.NET Data Protection | Blueprint §6.5 | Revised (§6.5) |
| C6 | **D3** requires approval status and approver on the excuse. Revision 1's excuse had neither, and also used the excuse for "sent home" days, which have no supporting document | Blueprint §4.8, §7 D–F | Revised model (§4.8). Who approves is O6; the "sent home" excuse is O7 |
| C7 | **D9** assumes health documents are student records. In code, admission documents belong to an *application* (`StudentDocument.ApplicationId`, no student yet) and are moved to the student at enrolment (`AdmissionService.cs:623–626`). Document types are also **editable** by Student Affairs administrators (`StudentAffairsAdmin.cs:335–338`): "health document" cannot safely mean only ids 6 and 8. `StudentDocumentService.OpenAsync` (line 307) writes no access-log row. Admission and document lists show the **file name** (`AdmissionDocumentLine`, `DocumentLine`) | `Entities/StudentAffairs.cs:401–403`, `Services/StudentAffairs/*` | Documented as O11, O12 and O13. **Revision 4:** resolved by the owner (§0.4): O11 = B, the `IsHealthDocument` flag; O12 = B, application-owned clinic files moved at enrolment; O13 = B, full metadata in Student Affairs lists without content access |
| C8 | **D10** vs revision 1's Phase 1d: the medication order kept `QuantityReceived` and `QuantityOnHand` (the NASN count of a student's own medicine) and `MedicationExpiry` (from the label). The label-expiry check is explicitly in the owner's Phase 1d ("allergy and expiry checks"). Whether per-student counts are "stock" is not stated | Blueprint §4.6 | The label expiry stays as a safety check. The per-student counts are **held pending O14**: they are dropped from 1d unless the owner confirms they are clinical safety records, not inventory |
| C9 | **D1**: no screen in THRYD reads `SensitiveAccessLogs` today (the only code is the DbSet, its configuration and the logger). The D13 review capability and the DPO register need new read-only pages | `Data/SchoolDbContext.Erp.cs:16,84`; `ErpFoundation.cs:273` | Added to Phase 1a (§11, §14) |
| C10 | **D14 / migration safety:** `docs/erp/ERP_EXPANSION_PLAN.md` (D5) records that a MonsterASP publish from `main` runs migrations (`MigrateOnStartup=true`). The repo rule is that live migrations are applied only with approval. The repo has no publish profile, so this can't be checked from source | ERP plan line 110 | Documented as O19 and as a hosting check for G1 |
| C11 | **D5**: the existing `StudentMovementService.ReturnAsync` accepts a staff-typed earlier time and needs a Floor Audit role for the floor (`CanRecordMovements`). D5 requires the actual confirmation time and a clinic permission | `StudentMovementService.cs:336–358` | Follows D5: a separate clinic method stamps the server time at confirmation and needs no Floor Audit role. The existing method is unchanged |
| C12 | **O13 = B vs D9's original wording.** D9 originally said (amended in revision 4.1) that Student Affairs sees "at most 'Received / Not received'" for the vaccination card, and revision 2 proposed hiding file names. The owner's O13 = B lets Student Affairs lists show all existing document metadata for health types | §0 register (D9), §5.3, §6.6 | **Resolved (revision 4.1, owner decision).** Student Affairs may see the full available metadata of health documents (type, original file name, size, notes, received status and the other existing list fields), but never accesses their file contents through Student Affairs: no content URL, download or preview link, storage path, key or other retrieval mechanism. Opening a file goes only through the clinic path, with its permission and access logging. D9's text in the register is amended to say so |
| C13 | **O12 = B vs §4's "every clinic record has a required `StudentId`".** An application-owned clinic file has no student yet | §4, §4.9 | `ClinicFile` is the only exception: exactly one of `StudentId` or `ApplicationId`, as `StudentDocument` does today. Every other clinic record keeps a required `StudentId`. D11 (students only) is unaffected: an applicant is a prospective student, not staff |

### 0.2 What changed in this revision

| Area | Change |
|---|---|
| Header, §1 | Revision status |
| §0 | New: register and conflicts |
| §2.13 | Rows aligned with the decisions |
| §2.15 | New: code facts checked for the decisions |
| §3 | RTM rows aligned; new §3.10 decision traceability |
| §4–§13 | Rewritten to the decisions |
| §14 | New: future implementation tasks |
| Appendix D | New: revision history |

Kept unchanged: the research findings in §2.1–§2.14 and §3.1–§3.9, apart from the cells listed in §3.10, and Appendices A–C.

### 0.3 Owner resolutions O4, O15 and O18 (revision 3)

The owner resolved the three items needed before Phase 1a. **D1–D14 are unchanged**: these resolutions complete D2 and D8 (O4), D13 (O15) and D14 (O18) without changing their meaning.

Three different states are tracked separately. Resolving an architectural decision does **not** mean it is implemented, and implementing it does **not** mean its gate is passed.

| Item | 1. Architectural decision | 2. Implementation | 3. Security or legal gate |
|---|---|---|---|
| **O4** Consent scope | **Resolved:** option A, defined scope codes `ClinicRecords`, `StaffSafetyNotices`, `EmergencyCard` stored in `GuardianConsent.Scope` (§4.4) | **Schema and the central `ConsentScopes` implemented in Phase 1a** (as reported; status updated in revision 4.1). Consent checks in 1b: not started | **G4 not passed:** lawyer-approved wording for each code is still needed |
| **O15** Break-glass identity | **Resolved:** option B. Individual personal Super Admin accounts are the required long-term solution, and every session is tied to the authenticated account (§4.9, §6.2) | **Session part implemented in Phase 1a** (as reported; status updated in revision 4.1): the break-glass session is bound to the authenticated account id. **Creating personal Super Admin accounts is a separate Accounts implementation with its own security review**, is not part of this blueprint's phases, and has **not started** | **G15 not passed.** Until individual identity is implemented and verified, break-glass is **not suitable for real medical data**. Development and isolated tests use the existing test arrangements |
| **O18** Cryptographic review | **Resolved:** an independent specialist review by a qualified application-security / cryptography reviewer is required. Claude reviewing its own code does not count (§6.5) | **Not started.** The encryption code was written in Phase 1a (as reported; status updated in revision 4.1) and has not been reviewed; reviewer **TBD** | **G14 not passed.** Real medical data stays blocked until the review is completed and accepted. Development keys and isolated test data only until then |

**Consequences recorded with the resolutions:**
- **O4:** a student whose consent lacks `EmergencyCard` gets an emergency card **without** health information (identity, photo, contacts and the purpose-4 status only). This follows the decision; consent wording and collection (G4) must make the choice clear to guardians.
- **O4:** revision 2 allowed an emergency visit to be recorded without consent, flagged, pending Q-L3. With scope checks mandatory, this path is now **open item O20**. The interim design records operational visit facts only and refuses clinical fields. No bypass is built.
- **O15:** today THRYD provisions one Super Admin account (`AccountOptions.SuperAdminEmail`, `AccountProvisioningService.EnsureSuperAdminAsync`). The blueprint does not redesign authentication; it states only what the clinic needs from the account system (§6.2).

### 0.4 Owner resolutions O10, O11, O12 and O13 (revision 4)

The owner resolved the four items needed before Phase 1b. **D1–D14 are unchanged, and so are the resolutions O4, O15 and O18 (§0.3).** These resolutions complete D8 (O10) and D9 (O11–O13) without changing the decisions' text. Where a resolution refines how a decision reads, the conflict register records it (C12, C13).

As in §0.3, the three states are tracked separately. **Each item below is "decision resolved" only.** Nothing is implemented, Phase 1b is not authorised, and no security or legal gate is passed by these resolutions.

| Item | 1. Architectural decision | 2. Implementation | 3. Security or legal gate |
|---|---|---|---|
| **O10** Notice access logging | **Resolved: option B.** Every appearance of a StaffNotice icon to an authorised user is an access event and is logged, in addition to every text reveal and every print. Each row records the actor, the student, the notice, the action, the time and the access context (§6.3) | **Not started.** Phase 1b, not authorised | **G5 and G8 not passed** |
| **O11** Health document classification | **Resolved: option B.** A new `IsHealthDocument` flag on `StudentDocumentTypes` is the authoritative classification. Ids 6 and 8, display names and string matching are never used (§6.6) | **Not started.** The column goes in the reviewed migration; existing types are assessed explicitly after it; no backfill | **G7 not passed** |
| **O12** Admission-stage health documents | **Resolved: option B.** Clinic files may belong to an admission application before a student exists, and move with it to the new student inside the enrolment transaction (§4.9, §6.6, §7.0) | **Not started.** Phase 1b, not authorised. Existing admission documents are not moved or changed | **G7 not passed** |
| **O13** Student Affairs metadata | **Resolved: option B.** Student Affairs lists may show all the metadata they show today for health document types: type, original file name, size, notes, received status and the other existing list fields. **Never the content**: no open, download or preview (§5.3, §6.6) | **Not started.** Phase 1b, not authorised | **G7 not passed.** The exposure of names and notes is a recorded risk (§13) |

**Consequences recorded with the resolutions:**
- **O10:** every list that shows the icon writes log rows: the lesson register, the Daily Attendance checklist, the class roster, Floor Management class views and the student profile header. There is one row per student per notice per rendered view, saved once per view (§6.3). Automatic refreshes follow the owner's rule (resolved in revision 4.1, §0.5, §6.3): only a notice that was not already visible in that page interaction is logged again.
- **O11:** no type becomes a health type because of its id or name. Existing types are classified one by one, explicitly. Until a type is classified, its content is protected (fail closed, §6.6).
- **O12:** uploads at admission need a dedicated, write-only clinic permission (§0.5, §5.1). The transfer is a database change inside the existing enrolment transaction (`AdmissionService.EnrollAsync`). The encrypted file on disk is not moved, renamed or re-encrypted, so a failed enrolment leaves the file with its application.
- **O13:** a file name such as "asthma report.pdf", or a note, can reveal health information to Student Affairs list viewers. The owner accepted this exposure. It is recorded as a risk (§13) and for the DPO register (G3), and it changes no gate.
- **D9's wording:** resolved by the owner in revision 4.1 (C12, §0.5). D9 now states that Student Affairs sees the full metadata and never the content.

### 0.5 Owner corrections to revision 4 (revision 4.1)

The owner resolved the points revision 4 left for confirmation and asked for the outdated status text to be corrected. **O10–O13 stay exactly as decided (option B each). D1–D14 keep their decisions; D9's text is amended only as the owner directed for C12. O4, O15 and O18 are unchanged, and no gate changes.** These are documentation decisions: nothing below is implemented, and Phase 1b is not authorised.

| Item | Owner decision (revision 4.1) | Where |
|---|---|---|
| **C12** D9 and O13 | Student Affairs may see the full available metadata of health documents, but must never access their file contents through Student Affairs. No content URLs, download or preview links, storage paths, keys or other retrieval mechanism reach Student Affairs. Opening a file goes only through the clinic path, with its permission and access logging. **C12 resolved**; D9's text amended | §0 register, §0.1, §5.3, §6.6, §7.0 |
| **O10** automatic refresh | **Log** when a notice first becomes visible in a page or view interaction, when a notice appears dynamically that was not visible before in that interaction, when the user reveals the text, and when the user prints a notice or the printable list. **Do not log** when an automatic refresh only redraws an icon already visible, when background processing creates or checks notices without displaying them, or when a notice is hidden for lack of valid consent or scope. A new page load is a new interaction. Events distinguish icon, reveal and print. If logging fails, the affected notice is not shown. **Live-refresh interpretation resolved** | §6.3, §5.3, §10.1 |
| **O11** classification | Classification is by `IsHealthDocument` only, never by ids 6 and 8, names or string matching. Existing types, including 6 and 8, are explicitly assessed; until then they are protected. Not-assessed types cannot be opened through Student Affairs and refuse new uploads. Changing a classification needs the clinic Setup permission, a reason and an audit record. Classification grants no content access. Existing files stay unmoved and unchanged; their access route follows the assessment. A classification review process is defined | §6.6, §7.0, §10.1 |
| **O12** admission upload permission | A **dedicated, narrowly scoped clinic permission**, proposed as `HealthDocumentsAdmissionUpload` (number 56), following the `ClinicPermission` naming (`{Subject}{Verb}`, as `HealthDocumentsOpen` 55, `SickLeaveReceive` 50). The general Student Affairs document-upload permission never authorises a write to clinic storage. Granted only to explicitly authorised admission staff; write-only; no opening, preview, download or listing of clinic files; no other clinic record | §5.1, §5.2, §5.3, §6.6, §7.0, §10.1 |
| **Status** | The Phase 1a status, the reported test count (1,038) and the migration plan are corrected, as reported and not independently verified | Header, §0.3, §1, §2.14, §6.5, §9, §10, §11, §14, Appendix C |

### 0.6 Owner directive: full functionality (revision 5, 15 December 2026)

The owner directed that Health & Clinic be complete and configurable by the Super Admin, with no second-person approval unless the owner configures one, while keeping authentication, permissions, consent checks, encryption, audit and medication safety. Final decisions (not re-asked):

| Item | Decision (revision 5) | Implemented as |
|---|---|---|
| **O6** who approves attendance excuses | The owner decides through a school setting. **Default: the verified Super Admin reviews** (as before). Option: **approve on acceptance**, where accepting a certificate creates an Approved excuse at once. No external approval. | Settings → Workflows → "Attendance excuses"; `ClinicSickLeaveService.DecideAsync` |
| **O7** sent-home days | The existing agreed rule stands: **no automatic excuse** for the rest of a sent-home day. A certificate brought later goes through sick leave (O6). Lessons after the release show "Left early (clinic)" (§7 D.6). | No excuse created; lesson-register label |
| **O9** incident linking | A working workflow: the injury page lists the student's submitted incidents to pick from, a typed reference gets a format message, the refusal explains what to check, an existing link must be removed before another is set, and **a reviewer (permission 41) can remove a wrong link with a reason** (kept in the history). Any role on the incident qualifies. Closed reports cannot change. | `ClinicInjuryService.LinkIncidentAsync` / `UnlinkIncidentAsync`, injury page |
| **Controlled medicines** | A complete, restricted, configurable procedure. **Off by default.** When switched on: a dedicated permission **36 "Give controlled medicines"** (in the School Doctor and Clinic Lead templates), a confirmed locked-store check for every dose, and optionally a **second staff witness** (active staff, never the giver; enforced by the database). Standing orders cannot use a controlled catalogue entry. | Settings → Workflows → "Controlled medicines"; `RecordDoseAsync`; check `CK_MedicationAdministrations_Witness` |
| **Super Admin clinical access** | The role still holds only Overview (1), Access log (75) and Setup (80). The Super Admin can **give its own account explicit clinical permissions** on Permissions → "Your own clinical access": choose permissions or a template, state a reason, re-enter the password (failed attempts count towards lockout). Grants are kept with who/when/why, shown on the Access log to access-log holders, and can be removed. **Once real data is approved, a non-individual (shared) Super Admin account holds none of them** (G15). | `ClinicAccountGrants`, `ClinicOwnerAccessService`, `ClinicOwnerGrants` |
| **Configuration** | The Super Admin (Setup 80) controls: feature availability (medications, standing orders, injuries, sick leave, emergency cards, staff notices, reports), overview alerts, board refresh, catalogue-only orders, the medicine catalogue, the O6 mode, the controlled procedure and the lesson-alert rule (E.3). Report access is shown per permission with links to Permissions. | Settings → Workflows, Settings → Medicine catalogue, Settings → Readiness |
| **E.3** lesson alerts during a visit | Built as a school setting, **on by default**: a lesson whose time overlaps the student's clinic visit raises no "absent from a lesson" alert; an existing one is Cleared ("at the school clinic") and comes back if the visit is voided or the setting is switched off. **The teacher's mark is never changed.** Nothing is read while the module is off. | `AttendanceAlertService.LessonsAtClinicAsync`; visits re-sync on check-in, return, close and void |
| **E.2** suggest lesson-level Excused | **Not built, by design:** E.3 removes the false alert without changing any mark, and the register already shows "In clinic since…". Suggesting a mark change would let the clinic steer attendance records, which D3 excludes. | — |
| **F.4** "Absent (excused – medical)" | Shown on the Student Portal attendance page and the staff student profile Attendance tab for absent days covered by an approved excuse. A label only; records stay Absent; nothing is read while the module is off. | `IAttendanceExcuseLabels`, `StudentPortalService` |
| **Emergency-card photo** | Printed from the student's profile photo (identification, not health information). The shared PDF service gained an additive picture section used only by the card. | `PdfImage`, `ClinicPrintService.EmergencyCardAsync` |

**Unchanged and still mandatory:** gates G1–G15 (§12.1) before `RealDataApproved=true`. Software cannot close the legal gates (G2 licence under Law 151/2020, G3 DPO, G4 consent wording, G10 breach procedure, G11 written medication policy, G12 retention) or the independent cryptographic review (G14). Settings → Readiness lists each one with its current state. Live stays records-locked until then.

---


### 0.7 Owner directive: final owner authority and full unlock (revision 6, 15 December 2026)

The owner (Super Admin, final decision-maker) directed that the clinic be fully operational, with no approvals from other people and no global "Setup only" state beyond what is genuinely required. Decisions:

| Item | Decision (revision 6) |
|---|---|
| Who decides real data | The owner. The switch is `HealthClinic:RealDataApproved` with the production key ring (§0.7 record: `HEALTH_CLINIC_FULL_FUNCTIONALITY_2026-12-15.md` §9) |
| Legal gates G1–G5, G10–G12, G14 | The school's responsibility; THRYD never marks them done and never invents evidence. They are not technical locks |
| Kept as scoped controls | Consent per student and purpose; permission per feature; feature switches; encryption; access log; break-glass needs a personal Super Admin account with real data (G15) |
| Super Admin self-grants | Count on any verified Super Admin account (password, reason, audit) |
| O6 default | Accepting a certificate approves the excuse; Super Admin review optional |
| Controlled medicines | On by default for permission 36 with the store check; witness optional; can be switched off |
| Key ring selection | Synthetic database: development key always. Production ring: only when real data is approved |

## 1. Executive summary

**What existed at the Phase 0 audit** (before Phase 1a; for the current status see the top of this document). THRYD had no clinic module, no health tables and no medical entities. Everything the clinic needs from other modules already exists:
- **Shared ERP foundation** (`Services/Erp/ErpFoundation.cs`): module grants, role templates, gap-free serial numbers, an append-only activity log and a sensitive-access (read) log. `ErpModule.HealthClinic = 2` is already reserved, and the `ModuleAccessGrants` check constraint already accepts it.
- **Student Affairs:**
  - guardians with emergency-contact order and pickup restrictions;
  - per-purpose guardian consents, including **EmergencyMedical**;
  - early-dismissal requests with a **Clinic** channel and a recorded release at the gate;
  - a withdrawal clearance department named "Clinic".
- **Floor Audit `StudentMovement`:** a per-student exit and return record with a destination area, which can be the `NurseRoom` facility. It allows one open movement per student and has an overdue-minutes setting.
- **Floor Monitoring:** `LessonExitDestination.Clinic`, which records a **count** of students, not who they are.
- **Attendance:** school-day and lesson-level attendance, with alerts after 3 consecutive absent days.
- **Incidents:** behavioural incident reports with references `INC-yyyy-nnnn`.
- **Files and PDFs:** disk file stores outside `wwwroot`; QuestPDF with Arabic fonts.
- **Navigation:** a muted "Health & Clinic" sidebar entry, and access rule number 8 reserved for the module.

**Six facts that change the research's assumptions** (details in §2.13):
1. **No `StudentPermit` / `ClinicVisitId`.** The early-dismissal permit was built as `DismissalRequest` with no clinic link. The link should live on the clinic side (`ClinicVisit.DismissalRequestId`), so the Student Affairs table is not changed.
2. **Floor Monitoring exits are anonymous counts.** A visit cannot be created per student from them. The per-student hook is Floor Audit's `StudentMovement`, plus an "unidentified exits" reconciliation line for the Floor Monitoring counts.
3. **School-day attendance has no "Excused" status** (Present / Absent only; Excused exists per lesson). Sick-leave acceptance therefore needs an attendance-side excuse record, not a rewrite of attendance records.
4. **The Super Admin holds every module permission automatically**, and with sign-in switched off every anonymous request *is* the Super Admin. A missing `Authentication:Enabled` setting defaults to **off** (`Program.cs:106`). The clinic needs its own access policy:
   - verified sign-in required, with no anonymous or "Working as" access;
   - no automatic clinical access for the Super Admin;
   - audited **break-glass** instead.
5. **The Data Protection key ring is not configured** (no `AddDataProtection`; PTC uses the default key store). Column encryption of medical text needs a managed, backed-up key ring first. Otherwise a lost key means lost records.
6. **Two health document types are already in the general Student Affairs document store:** "Vaccination record" (id 6) and "Medical report" (id 8). Anyone with Student Affairs `DocumentsView` can see them, so the clinic's privacy boundary has a gap.

**Recommendation**
- Build the research's **MVP (§21, items 1–9)** as one module (`/clinic`) on the existing foundation, in five sub-phases 1a–1e (§11). Each sub-phase stops for review, and each needs the owner's separate implementation authorisation.
- The architecture follows the owner's decisions D1–D14 (§0). They reuse the existing access log, consents, dismissal requests, movements and incidents without creating parallel systems. They also add a dedicated encryption key for medical text and an audited, Super Admin-only break-glass.
- Ship it **schema-first with real data blocked**:
  - configuration flags keep the module off;
  - medical records may be entered only after the activation gates in §12.1 are met: hosting and cross-border transfer, legal basis and licence, governance and DPO, consent wording, the staff-notice legal basis, key custody and tested restore, attachment storage, audit review, breach handling, medication governance and retention.
- Until then, only synthetic data in isolated test databases.

**What has been produced so far:** this document only. Revision 1 was the audit; revision 2 is the decision register and the alignment.

---

## 2. Existing architecture audit

### 2.1 Students and guardians

| Item | Where | Relevant to the clinic |
|---|---|---|
| `Student` | `Entities/Entities.cs` (`class Student`) | `FullName`, `SchoolClassId`, `ListNumber`, **`BirthDate` (nullable)**, `Status`. No gender here (it is on `StudentRegistration`), no health fields. Photos: `Services/StudentPhotos.cs` (disk store, `Storage:StudentPhotos`), needed for the "right student" check. |
| `StudentRegistration` | `Entities/StudentAffairs.cs:18` | Arabic name, national ID (restricted), gender. |
| `Guardian`, `StudentGuardian` | `Entities/StudentAffairs.cs:68`, `:128` | `IsEmergencyContact`, `EmergencyOrder`, `CanPickUp`, `PickupRestricted` (+ note and end date), `HasLegalCustody`, `IsLegalGuardian`, `HasEducationalGuardianship`. One current link per student and guardian (`SchoolDbContext.Erp.cs:156`). These are the **emergency contacts** for the emergency card (§4.2 "جهات الطوارئ من Guardians"). |
| `GuardianConsent` | `Entities/StudentAffairsCompliance.cs:103` | Per purpose (`ConsentPurpose`: PersonalData 1, Photography 2, TripsActivities 3, **EmergencyMedical 4**, ElectronicCommunication 5). Never edited: a new answer supersedes, and a grant can be revoked with a reason. Stores wording version and text, answer date, method, signed copy (file in the student document store), recorder. Constraints: `CK_GuardianConsents_Purpose` = `[Purpose] BETWEEN 1 AND 5`; unique current consent per (StudentId, Purpose) (`IX_GuardianConsents_OneCurrent`, `SchoolDbContext.Erp.cs:451–473`). **No validity period or scope field**, and the consent is always a guardian's (no student self-consent). |
| `ConsentService` | `Services/StudentAffairs/ConsentService.cs` | Labels and recording. Viewing is logged (`StudentAffairsPermission.ConsentsView`, "every view is logged"). |

### 2.2 Staff, positions and reach

| Item | Where | Relevance |
|---|---|---|
| `StaffMember`, positions, `LeadershipRoleType` (Executive … HomeroomTeacher 11, CoTeacher 12) | `Entities/OrgStructure.cs:20` and related | Grantees of module permissions (by name, position or role type). There is **no Nurse / Doctor position or role type**. Staff source data includes at least one person with the job "Nurse" (`Services/StaffRecords/StaffSourceImporter.cs:114`), but the org structure has no clinic positions (Q17). |
| `ClassTeachingAssignment` | `Entities/ClassTeaching.cs:22` | Homeroom and co-teachers per class and year: **reach** for teacher StaffNotices. |
| `FloorStaffAssignment`, `FloorStaffClass` | `Entities/FloorManagement.cs:21`, `:49` | Floor team reach. |
| Timetable | `official-pdf-timetable`: 875 lessons, **no teachers** | Subject teachers cannot be resolved, so a StaffNotice cannot reach them yet (same limit the 11 Dec design noted). |
| Physical Education | `Entities/PhysicalEducation.cs` (`PeSessionDetail`, `PeEquipmentItem`) | No PE-teacher assignment to students. `ActivityRestriction` (Phase 2) needs one. |

### 2.3 Attendance

| Item | Where | Fact |
|---|---|---|
| School attendance | `StudentArrivalRecord` (`Entities/AuditAndArrivals.cs:147`), `ArrivalStatus` = **Present 1 / Absent 2 only** (`:127`) | One record per student per school day. `IArrivalService` (`Services/ArrivalService.cs:88`): record, correct with reason (before and after kept), finalize automatic absences after the cutoff. |
| Lesson attendance | `SessionAttendanceRecord`, `SessionAttendanceStatus` = Present 1, Absent 2, Late 3, **Excused 4** (`Entities/Attendance.cs:26`) | `ISessionAttendanceService.MarkAsync` (`Services/SessionAttendanceLive.cs:297`). Lessons of a school-absent student are locked. Corrections are audited. |
| Alerts | `AttendanceAlert` (`ConsecutiveAbsence` = 3 school days, `AbsentFromSession`), `Services/AttendanceAlertService.cs` (`ConsecutiveDays = 3`, line 56) | Sync methods after saves. Statuses Open, FollowUp, Resolved, **Cleared** (automatic when attendance no longer matches). |
| Dismissal vs attendance | `DismissalRequest` doc comment | "Attendance is never changed by it." |

### 2.4 Student Affairs: pickup and early dismissal

| Item | Where | Fact |
|---|---|---|
| `DismissalRequest` | `Entities/StudentAffairs.cs` (from line 600) | Kinds: EarlyDismissal, TemporaryPickup. Status: Requested → Approved / Rejected → **Released** (who collected, relation, guardian, identity verified, method), Cancelled. `Channel` includes **`RequestChannel.Clinic = 4`** (`:592`). **Free-text `Reason` (500)**, visible to Student Affairs and gate staff. Number from series `ED` / `TP`. Row version. |
| `IDismissalService` | `Services/StudentAffairs/DismissalService.cs:76` | `CreateAsync` needs `DismissalsRequest`, an active student, a date today or later, a reason, and a pickup person (a guardian, or a named person with a relation). It refuses a guardian with a pickup restriction and **opens its own transaction**. `DecideAsync` needs `DismissalsApprove`; `ReleaseAsync` needs `DismissalsRelease`. |
| **`StudentPermit` / `ClinicVisitId`** | Only in the 11 Dec Student Affairs design (pre-rollback backup, line 231) | **Not implemented.** No `ClinicVisitId` anywhere in the code. |
| Clearance | `ClearanceDepartment` seed id 3 "Clinic: Medication or medical items held by the clinic" (`Data/SchoolDbContext.Erp.cs:267`) | Manual sign-off today. The clinic can supply a hint later (H8). |
| Document types | Seeds 6 "Vaccination record" and 8 "Medical report" (`Data/SchoolDbContext.Erp.cs:228–230`) in **`StudentDocuments`** | Health documents in the general Student Affairs store (finding 6). |

### 2.5 Floor Monitoring and Floor Audit

| Item | Where | Fact |
|---|---|---|
| `LessonExitDestination.Clinic = 1` | `Entities/FloorMonitoring.cs:151` | Label "Doctor / Clinic" (`Services/FloorManagement/FloorMonitoringService.cs:984`). |
| `FloorLessonExit` | `Entities/FloorMonitoring.cs:162` | Session (class, date, period, floor), **`StudentCount` (1–60)**, destination, `ExitTime`, notes, corrections audited (`FloorLessonChange`), voided not deleted. "Not attendance." **No student identities and no return time.** Created by `FloorMonitoringService.AddExitAsync` (`:1017`). |
| `FacilityType.NurseRoom = 6` | `Entities/FloorAudit.cs:54` | A `FloorArea` of kind Facility can be the nurse room. Areas are deactivated, never deleted (`:69`). |
| **`StudentMovement`** | `Entities/FloorAudit.cs:262`, `Services/FloorAudit/StudentMovementService.cs` | **Per student:** date, from class, area and floor; **to area** (any facility, e.g. the nurse room) or a custom name; `ExitAt`, `ReturnAt` (UTC, "never filled in automatically"); recorded and returned by; voided with reason. **At most one open movement per student** (`UX_StudentMovements_OneOpenPerStudent`, `SchoolDbContext.FloorAudit.cs:157`). Service: `RecordAsync`, `ReturnAsync(id, time)`, `OpenForStudentAsync`, **`OverdueMinutesAsync`** (an existing "outside too long" setting). Permission: Floor Audit access (`IFloorAuditAccess`). "Attendance is not touched." |

### 2.6 Incidents

| Item | Where | Fact |
|---|---|---|
| `Incident` + `IncidentStudent` (roles ReportedConduct, AffectedStudent, …), timeline, actions, history | `Entities/Incidents.cs:53` | Reference `INC-{year}-{seq}`. Severity Level1–4. Status Reported → … → Resolved. Draft and closed states. |
| `IIncidentService` | `Services/IncidentService.cs` (~line 84) | List and get by student; full report save; PDFs (`Services/Pdf/IncidentReports.cs`). |
| Access | `Controllers/BehaviourController.cs` (no `[StaffAccess]` marker → Super Admin only when sign-in is on) and `Services/StudentProfileService.cs:76` ("open to everyone while sign-in is off, otherwise the Super Admin") | **A nurse cannot search incidents.** Linking must go through a reference number, or from the incident side (§7 G). Responses are sent with `no-store` and `noindex` headers: a pattern to copy. |

### 2.7 Documents and attachments

| Item | Where | Fact |
|---|---|---|
| `ITaskFileStore` / `DiskTaskFileStore` | `Services/TaskAttachments.cs:145`, `:152` | Files are named by generated stored name under a configurable root (`DiskTaskFileStore.RootOf(config["Storage:X"], env, "default-folder")`). The default is under the content root (`App_Data/...`), **outside `wwwroot`**. |
| Instances | `StudentDocumentService` (`Storage:StudentDocuments`), `StaffDocumentService` (`Storage:StaffDocuments`), `StudentPhotos`, `CredentialExportStore` | The clinic adds `Storage:ClinicFiles` (`App_Data/clinic-files`), as the ERP plan anticipated. |
| Metadata pattern | `StudentDocument`, `GuardianConsent` | FileName, Extension, SizeBytes, StoredName, **Sha256**, uploaded by and at, removal with reason (row kept). |
| Backups | `CLAUDE.md` | Uploaded files are **not** in `.bak` files. |

### 2.8 Permissions and role templates

| Item | Where | Fact |
|---|---|---|
| `ModuleAccessGrant` | `Entities/Erp.cs` | Module, permission number, grantee (staff, position or role type), scope (WholeSchool, Stage, Department), template key; revoke keeps the row. |
| `IModuleAccess` / `ModuleAccess` | `Services/Erp/ErpFoundation.cs:29`, `:42` | **"The Super Admin holds every permission everywhere"**: `HasAsync` returns true for the Super Admin. Grants are resolved once per request. |
| `TrustedModuleAccess` | `:105` | Every permission, for direct service calls in tests. |
| Catalog and templates | `Services/Erp/ModulePermissions.cs` (`ModuleCatalog`, `ModuleRoleTemplate`, `ModuleGrantService`) | The Permissions page is Super Admin only. A template creates ordinary grants and is never applied automatically. |
| Staff page gate | `Services/Accounts/StaffAccess.cs` (`StaffAccessRule` 1–7; **"8–11 are reserved for Health & Clinic, …"**, line 38) | Controllers without `[StaffAccess]` are Super Admin only. |
| Example | `StudentAffairsPermission` (`Services/StudentAffairs/StudentAffairsAccess.cs`) | Numbered permissions with groups and descriptions. `RestrictedView` and `ConsentsView` views are logged. |

### 2.9 Identity and sign-in

| Item | Where | Fact |
|---|---|---|
| Switch | `Authentication:Enabled` (`appsettings.json`: `true`). **Default when missing: `false`** (`Program.cs:106`) | With sign-in off, **every request is anonymous** (`Program.cs:440–452`). `ICurrentUser` (`Services/CurrentUser.cs`) then treats a request with no "Working as" staff as the **Super Admin**: "Not secure while there is no sign-in". |
| `ICurrentUser.IsVerified` | `Services/CurrentUser.cs` | True only for an authenticated account. This is the property the clinic must require. |
| Super Admin | Role `SuperAdmin`; `Accounts:SuperAdminOnly` = false in `appsettings.json` | Staff and student accounts can sign in. There are **no parent accounts** (Student Portal only). |
| Tests | `tests/.../DbFixture.cs:48` sets `Authentication__Enabled=false` | Most tests run as the anonymous Super Admin. `AuthTests`, `StudentPortalTests` and `SuperAdminPortalTests` build sign-in-on factories: the pattern for clinic authorization tests. |

### 2.10 Audit logging

| Item | Where | Fact |
|---|---|---|
| `ModuleActivity` (`ModuleActivities`) | `Entities/Erp.cs`, `IModuleActivityLog` (`ErpFoundation.cs:232`) | Append-only record timeline: module, record type and id, action, summary, actor, time. Index (Module, RecordType, RecordId, At). |
| `SensitiveAccessLog` (`SensitiveAccessLogs`) | `Entities/Erp.cs`, `ISensitiveAccessLogger.RecordAsync(module, recordType, recordId, section)` (`ErpFoundation.cs:273`) | Who **viewed** what (section, actor, staff id, IP, UTC time). **No action kind (view, print, export, break-glass), no subject student, no reason.** It calls `SaveChangesAsync` on the shared context, so it also saves the caller's other pending changes. |
| Field history precedents | `StaffChangeLogs`, `SessionAttendanceCorrection`, `FloorLessonChange`, `IncidentHistory` | Before and after, with reason. |

### 2.11 Notifications

**There is no notification infrastructure:** no e-mail, SMS, WhatsApp or push sender (only PTC's own in-app meaning of "notify"). Consequences:
- "Guardian notified" is a **recorded fact** (who, channel, when, outcome), not a sent message.
- Notices to the doctor or principal (medication error, head injury) can only be in-app: overview counts, the staff dashboard `/me`.

### 2.12 PDF, UI and navigation

| Item | Where | Fact |
|---|---|---|
| QuestPDF 2026.9.1 | `SchoolManagement.Web.csproj` | Report classes in `Services/Pdf/` (`PdfReport`, `IncidentReports`, `StudentRegister`, …) and `Services/StudentAffairs/CertificateService.cs`, `EnrollmentRegisterService.cs` (RTL plus a left-to-right box for Latin values: the P1 lesson). Arabic font `Resources/Fonts/` (Noto Sans Arabic). **No watermark helper.** |
| Data Protection | `Services/Ptc/PtcOperationsService.cs:215` (`CreateProtector`) | **No `AddDataProtection()` configuration**: default key location and lifetime. |
| Design system | `wwwroot/css/thryd-system.css` (hub, hub-card, kpis, summary-tiles, card, table, segmented, page-head, workspace) + module CSS (`student-affairs.css`, `saf-*`) | Test-locked markup hooks are listed in `CLAUDE.md`. |
| Module tabs | `Views/StudentAffairs/_Nav.cshtml` | Tabs follow permissions; Reports, Settings and Permissions come after a divider. |
| Sidebar | `Views/Shared/_Layout.cshtml:70` | `("HealthClinic", null, "Health & Clinic", "activity", null)`: muted "Soon". The staff navigation adds modules from `StaffAccessSummary`. |
| Live refresh | `wwwroot/js/ptc-live.js`, `attendance.js`, `floor-audit.js` | A polling pattern to reuse for the clinic board. |
| Settings | `AppSetting` key/value (`Entities/Entities.cs:349`), `ISettingsService` | Configurable rules (accepted sick-leave issuers, deadlines, clinic areas). |

### 2.13 Corrections to the research's assumptions

| Research says | Code says | Consequence |
|---|---|---|
| §8.3: "Sent home" creates a `StudentPermit` (EarlyDismissal, channel Clinic, `ClinicVisitId`) | `DismissalRequest` with `RequestChannel.Clinic`; no `ClinicVisitId` | The link goes on the clinic side (`ClinicVisit.DismissalRequestId`). The dismissal reason is a fixed non-clinical text. |
| §8.3: a Floor Monitoring exit creates an "on the way" visit | `FloorLessonExit` holds a count only | Use `StudentMovement` (per student) for "on the way". Show Floor Monitoring clinic exits as an anonymous count to reconcile. **D6:** no Floor Monitoring change in the MVP; per-student identification is Phase 2 with separate approval |
| §12.2: accepted sick leave turns absences into Excused | School-day attendance has no Excused | **D3:** an Attendance-owned `AttendanceExcuse` with approval and revocation. Records are not rewritten |
| §14: referral to `StudentCase` | `StudentCase`, `GuardianContact`, `SpecialNeedsFlag` exist only in the 11 Dec design | A referral is recorded on the visit (target type plus note) until a case module exists. Inclusion (H9) needs a Student Affairs flag that does not exist yet. |
| §17.2-3: Super Admin break-glass | The Super Admin holds every module permission | The clinic needs its own policy (§6.2). |
| §17.2-9: the "sign-in off = anonymous Super Admin" mode must never apply to the clinic | The mode exists, and is the default when the setting is missing | The clinic refuses every request that is not `IsVerified`, whatever the mode. |
| §20: unified attachments with Student Affairs | Separate disk stores per module, same pattern | Same `DiskTaskFileStore` pattern, own `Storage:ClinicFiles` root, own permission. **D9:** new health uploads go to clinic storage; existing files of health-classified types (`IsHealthDocument`, O11) stay in place, and opening them needs a clinic permission |
| §20: `HealthConsent` table | `GuardianConsent` already covers per-purpose consents, including EmergencyMedical | **D2:** reuse it with clinic-owned purposes 6–7 (8 reserved). Student Affairs keeps 1–5 and does not display health consents |
| §20: `HealthRecordAccessLog` | `SensitiveAccessLogs` exists (views only) | **D1:** extend it additively (Action, SubjectStudentId, Reason, BreakGlassSessionId) |

### 2.14 Database and migration state (from source only)

- **Migrations:** 58 in `Data/Migrations`, latest `20261213143831_StudentAffairsP1Compliance`. Live was migrated to it on 13 Dec 2026 at 19:06 (history 58). `Database:MigrateOnStartup` is false in `appsettings.json` and defaults to false (`Data/StartupMigrations.cs`).
- *Since the audit (revision 4.1, as reported):* Phase 1a added `20261213205931_HealthClinicPhase1aFoundation` in source (59 in the working tree) and the `HealthBreakGlassSessions` table. It was applied only to the isolated test database; the live database is not migrated by it.
- **Health tables (at the audit):** none. Of the snapshot's 151 tables, none is clinical. Health-related data today:
  - `GuardianConsents` (purpose EmergencyMedical);
  - `StudentDocuments` of types 6 and 8;
  - `ClearanceDepartments` id 3;
  - free-text notes in attendance and incidents.
- **Reusable tables:** `ModuleAccessGrants` (check `[Module] BETWEEN 1 AND 5`, which includes 2), `SerialCounters`, `ModuleActivities`, `SensitiveAccessLogs`, `GuardianConsents`, `StudentGuardians`, `DismissalRequests`, `StudentMovements`, `FloorAreas`, `Incidents`, `AppSettings`.
- **Potential migration conflicts:**
  - `CK_GuardianConsents_Purpose` (1–5) must be dropped and re-added to allow new purposes. The `Down` must refuse while rows with the new values exist.
  - `IX_GuardianConsents_OneCurrent` allows one current consent per purpose. Per-medication consent therefore cannot be a `GuardianConsent` purpose; it belongs on the medication authorization (§4.6).
  - Any new `SensitiveAccessLogs` columns must be nullable: the table may hold rows on live. It had 0 rows on 13 Dec at 19:06; the current count was not checked.
  - Custom `migrationBuilder.Sql` statements that name new columns must be wrapped in `EXEC(N'…')`: the 13 Dec lesson, needed for the idempotent script to run in sqlcmd.
  - No change to `DismissalRequests`, `StudentMovements`, `FloorLessonExits`, `Incidents` or existing attendance tables is needed for the MVP under decisions D3–D7 (§9).

### 2.15 Code facts checked for decisions D1–D14 (revision 2)

All facts below were read from source only; no database was queried.

| Topic | Fact | Where |
|---|---|---|
| Access-log callers (D1) | 8 calls to `SensitiveAccessLogger.RecordAsync`, all in Student Affairs read paths using `AsNoTracking`. The logger calls `SaveChangesAsync` on the shared context. **No code reads the table** | `ConsentService.cs:187,395`; `DismissalService.cs:134`; `GuardianService.cs:204`; `LegalEvidenceService.cs:217,450`; `StudentRecordService.cs:264,326`; `ErpFoundation.cs:273–286` |
| Consent purposes on Student Affairs screens (D2) | `ConsentLabels.Purposes = Enum.GetValues<ConsentPurpose>()` drives the Student Affairs Consents page, the student consent record, the filters and the counts. A new enum value appears there automatically. One test iterates the lines for one student | `ConsentService.cs:22,191,213,254`; `Views/StudentAffairs/Consents.cshtml`, `StudentConsents.cshtml`, `ConsentForm.cshtml`; `StudentAffairsComplianceTests.cs:475` |
| School-day absence readers (D3) | `ArrivalStatus.Absent` is read by: arrivals, the alert service, the live lesson register, Student Affairs admin, the **Student Portal** (service and attendance view), and the test-data seeders | `ArrivalService.cs`, `AttendanceAlertService.cs`, `SessionAttendanceLive.cs`, `StudentAffairs/StudentAffairsAdmin.cs`, `StudentPortal/StudentPortalService.cs`, `Views/StudentPortal/Attendance.cshtml` |
| Alert clearing (D3) | Consecutive streaks of 3 or more are re-evaluated on sync. Alerts that no longer qualify become `Cleared` with an event, and come back when the records show the absences again. The Cleared text speaks of "a correction or a school-calendar change" | `AttendanceAlertService.cs:104–223` |
| Dismissal creation (D4) | `CreateAsync` requires a reason, a channel and a pickup person (a non-restricted guardian, or a named person and relation), then opens its own transaction | `DismissalService.cs:178–209` |
| Movement return (D5) | `ReturnAsync(id, time)` requires a Floor Audit identity, `CanRecordMovements(floor)`, accepts a typed earlier time (default now), and sets `ReturnedByStaffId`/`ReturnedBy`. `StudentMovement` already has `ReturnedByStaffId` and `ReturnedBy` | `StudentMovementService.cs:336–358`; `Entities/FloorAudit.cs` |
| Incident students (D7) | `IncidentStudent` holds IncidentId and StudentId with a role | `Entities/Incidents.cs:111` |
| Health documents (D9) | Types 6 and 8 are seeded **not required**. Types are editable (name, required, admission flags). Admission documents belong to an application and move to the student at enrolment. `StudentDocumentService.OpenAsync` writes no access-log row. Document lines include the file name | `SchoolDbContext.Erp.cs:228–230`; `StudentAffairsAdmin.cs:335–338`; `AdmissionService.cs:301,623–626`; `StudentDocumentService.cs:24,307` |
| Super Admin accounts (D13) | One configured Super Admin e-mail (`AccountOptions.SuperAdminEmail`); provisioning ensures that one account | `AccountCore.cs:32`; `AccountProvisioningService.cs:30`; `AccountProvisioningCommand.cs:56,102` |
| Data Protection consumers (D14) | Sign-in cookie, anti-forgery, PTC meeting keys (not stored), PTC portal child and booking tokens (confirmations 60 days), PTC feedback links. No `AddDataProtection` call | `Program.cs:128,302`; `PtcOperationsService.cs:215`; `PtcPortalService.cs:135–139`; `PtcFeedbackService.cs:255` |
| Hosting (D14) | No publish profile and no `web.config` in the repo. The ERP plan records that a MonsterASP publish from `main` runs migrations | `Properties/` holds `launchSettings.json` only; `docs/erp/ERP_EXPANSION_PLAN.md:110` |


---

## 3. Requirements traceability matrix

**Sensitivity classes** (defined in §6.1):

| Class | Content |
|---|---|
| S0 | Operational |
| S1 | Staff notice |
| S2 | Health-administrative |
| S3 | Clinical |
| S4 | Highly sensitive: identity documents, mental health, errors |

**Phases:** **MVP** = research §21 items 1–9; **P2** = items 10–14; **P3** = items 15–21; **Not** = "not recommended" (§21).
- Requirements the research did not place in §21 are marked *(unphased; proposal)*.
- "Perm" uses the proposed `ClinicPermission` names (§5).
- Tests: U = unit, I = integration, A = authorization, W = workflow, B = browser, P = PDF.

### 3.1 Clinic, register and locations (§3)

| ID | Ref | Requirement | Phase | Reuse | Location (proposed) | Depends | Perm | Class | Tests | Open / legal |
|---|---|---|---|---|---|---|---|---|---|---|
| HC-01 | §3.1, §3.2, §21-9 | Daily clinic attendance register (سجل تردد يومي), printable in the order of the paper book | MVP | QuestPDF `PdfReport` | `Services/HealthClinic/ClinicReports.cs` | HC-39 | ReportsView (print logged) | S3 | I, P (watermark, order) | Q26 paper layout |
| HC-02 | §3.1, §4.1 | Student health file (الملف الصحي) kept by the clinic | MVP | — | `StudentHealthProfile` | Activation gates §12.1 | ProfilesView/Manage | S3 | I, A | — |
| HC-03 | §3.2 | Printable "health card" (البطاقة الصحية) | P2 *(unphased; proposal)* | QuestPDF | `HealthCardPdf` | HC-02 | EmergencyCardsPrint | S3 | P | Q26 |
| HC-04 | §3.1, §3.2 | Isolation room: visit state `Isolated` and location on the board | MVP | — | `ClinicVisit.Location`, board | HC-41 | VisitsLog | S2 | W | — |
| HC-05 | §3.1, §3.2 | Equipment and emergency-drug inventory with expiry (`ClinicStockItem`) | P2 (#14) | Inventory module (not built) | **Inventory & Assets (D10)**; the clinic reads it | Inventory | — | S0 | I | Decided: D10, Inventory owns it |
| HC-06 | §3.2 | Coordinator's daily task form signed by the principal (`ClinicDailyLog`) | P2 *(unphased; proposal)* | Floor Audit checklist pattern | `ClinicDailyLog` | — | SetupManage | S0 | I | Form content to verify (research p. 205) |
| HC-07 | §3.2 | Clinic location from existing FloorAreas (`NurseRoom`) | MVP | `FloorArea`, `FacilityType.NurseRoom` | Setting `HealthClinic.ClinicAreaIds` | Floor Audit areas | SetupManage | S0 | I | Which areas are the clinic |

### 3.2 Health profile and alerts (§4)

| ID | Ref | Requirement | Phase | Reuse | Location | Depends | Perm | Class | Tests | Open / legal |
|---|---|---|---|---|---|---|---|---|---|---|
| HC-08 | §4.1 | Past illnesses, operations, chronic diseases, family history (official card) | MVP | — | `HealthCondition` (Category History) + encrypted `HistoryNote` on profile | HC-02 | ProfilesManage | S3 | I | Q26 card fields |
| HC-09 | §4.2 | Blood type and Rh | MVP | — | `StudentHealthProfile.BloodGroup/Rh` (Unknown allowed) | — | ProfilesManage | S3 | U | — |
| HC-10 | §4.2 | Allergies: allergen, type (food, drug, insect, latex…), reaction, **severity**, needs EpiPen | MVP | — | `HealthCondition` (Category Allergy) | — | ProfilesManage | S3 | U, I | — |
| HC-11 | §4.2 | Chronic conditions with a care plan | MVP (condition); P2 (care plan, #13) | — | `HealthCondition`; `HealthCarePlan` (P2) | — | ProfilesManage | S3 | I | — |
| HC-12 | §4.2 | Regular medications (taken at home) | MVP | — | Encrypted `RegularMedicationsNote` on profile; school doses via HC-54 | — | ProfilesManage | S3 | I | — |
| HC-13 | §4.2, §13 | Disabilities and special needs | MVP (condition); P3 (assessments, #15) | — | `HealthCondition` (Category Disability) | Student Affairs inclusion flag (not built) | ProfilesManage | S3 | A (Student Affairs sees no detail) | — |
| HC-14 | §4.2, §11.4 | Physical restrictions, PE exemption | P2 (#13, H11) | PE module | `ActivityRestriction` | PE teacher reach (none today) | ProfilesManage | S2/S3 | A | — |
| HC-15 | §4.2, §15 | Diet (vegetarian, gluten-free, religious) | MVP (`DietaryNotes`); canteen list P3 | — | Profile | — | ProfilesManage | S2 | I | — |
| HC-16 | §4.2, H12, Q20 | Family doctor; insurance type (None, Student Health Insurance, UHI, Private), provider, number | MVP | — | Profile | — | ProfilesManage | S2 | U | Q20 |
| HC-17 | §4.2 | Emergency contacts from Guardians | MVP | `StudentGuardian.IsEmergencyContact/EmergencyOrder` | Read-only in the profile and the emergency card | Student Affairs guardians | ProfilesView | S2 | I | Guardians often missing on live (decision before go-live) |
| HC-18 | §4.2, §17.2-4, H1, §21-2 | Consents: emergency treatment, standing medication, vaccinations, photos, health-data processing | MVP (vaccination P2) | `GuardianConsent` (EmergencyMedical 4 owned by Student Affairs; Photography 2) | **D2:** purposes 6–7 clinic-owned, 8 reserved; validity and scope columns | ConsentService (Student Affairs filter to 1–5) | ConsentsRecord; purpose 4 read with ProfilesView | S2 | I, A, W | G4; O4 resolved (scope codes); O5 eligibility |
| HC-19 | §4.2 | Height, weight, BMI, vision, hearing | P2 (#12) | — | `ScreeningResult` | — | — | S3 | — | — |
| HC-20 | §4.3 | Medical alerts with priority Low → Critical | MVP | — | `HealthCondition.Severity` + `StaffNoticePriority` | — | ProfilesManage | S1/S3 | U | — |
| HC-21 | §4.3, §21-1 | Two texts per alert: **ClinicalDetail** (clinic only) and **StaffNotice** + "what to do"; icon beside the name in attendance, Floor Monitoring and class lists | MVP | Attendance, Floor and Classes views | `IHealthNoticeService`, partial `_HealthNotice` | HC-18, **valid in-scope purpose-6 consent (D8)**, reach | StaffNoticesManage; teachers: notice only (reach), logged | S1 | A, B, W-H | D8 decided (consent only); Q-L3 open; O10 resolved (icon, reveal and print logged) |

### 3.3 Screenings, vaccinations and communicable diseases (§5–§7)

| ID | Ref | Requirement | Phase | Reuse | Location | Depends | Perm | Class | Tests | Open / legal |
|---|---|---|---|---|---|---|---|---|---|---|
| HC-22 | §5.3 | `ScreeningCampaign` (vision, hearing, dental, BMI, spine, anaemia, new-student, external government) | P2 (#12) | Classes | `ScreeningCampaign` | — | ScreeningsManage | S0 | I | — |
| HC-23 | §5.3 | `ScreeningResult`, referral letter PDF, "did the report come back" follow-up | P2 | QuestPDF | `ScreeningResult` | HC-22 | ScreeningsManage | S3 | I, P | — |
| HC-24 | §5.3 | Growth curves (WHO) | P3 (#18) | — | — | WHO tables | — | S3 | — | — |
| HC-25 | §5.3, Q25 | Automatic list of new students without an initial examination | P2 (#12) | Enrolment register / admissions | Query | HC-22 | ScreeningsManage | S2 | I | Q25 |
| HC-26 | §6.3 | `VaccineDefinition` / `VaccineRequirementRule` (grade or age, dose number) | P2 (#10) | — | — | — | SetupManage | S0 | U | Schedule to verify (MoH) |
| HC-27 | §6.3 | `StudentVaccination` (source, batch, status Given / Missed / Contraindicated / Refused, document) | P2 | Student Affairs doc type 6 (existing files gated, D9) | Clinic storage for new files (D9) | D9, O11–O12 (resolved) | VaccinationsManage (P2) | S3 | I | O12 resolved: application-owned clinic files (§6.6) |
| HC-28 | §6.1, §6.3, H6 | `VaccinationRefusal`: guardian's written refusal + **copy of their national ID** | P2 | Clinic file store | — | HC-30 | VaccinationsManage | **S4** | A, I | — |
| HC-29 | §6.3 | Campaign-day screen per class, PDF for the government team, catch-up list | P2 | Classes, PDF | — | HC-26 | VaccinationsManage | S3 | W, P | — |
| HC-30 | §6.3 | Coverage report (% per grade and vaccine) | P2 | — | — | — | ReportsView | S0 (aggregate) | I | — |
| HC-31 | §7.4 | `CommunicableDisease` catalogue (exclusion days, return condition, notifiable, contacts action) | P2 (#11, H3) | — | — | — | SetupManage | S0 | U | Table values marked [للتحقق] |
| HC-32 | §7.4 | `DiseaseCase` (student or staff, suspected or confirmed, excluded from–to, clearance document, reported to and at, contacts) | P2 | — | — | HC-31 | DiseaseCasesManage | S3 | I | — |
| HC-33 | §7.4 | Exclusion days → excused absence automatically; no return before clearance | P2 | `AttendanceExcuse` (HC-82) | — | HC-82 | — | S2 | W | — |
| HC-34 | §7.3, §7.4 | Daily notification report PDF; cluster alert (e.g. 3 cases, same disease, same class, 7 days) | P2 | PDF | — | HC-32 | ReportsView | S3 | P, U | Escalation chain |
| HC-35 | §7.4 | Awareness letter to a class's parents **without the patient's name** | P2 | No messaging: printable letter | — | — | DiseaseCasesManage | S0 | P (no name) | Channel |
| HC-36 | §7.1, H4 | Health follow-up of every absence of **more than 2 consecutive days** (distinct from the administrative alerts) | P2 (#11) | `AttendanceAlertService` (3-day rule) | New clinic-side query/alert | Attendance | VisitsLog | S2 | I | Threshold (2 vs 3) |
| HC-37 | §7.1 | Morning check and teacher observation | P2 *(unphased; proposal)* | — | Part of `DiseaseCase` intake | — | — | S2 | — | — |
| HC-38 | §7.2, §15, §16, H15 | Food handlers: health certificate, exclusion when ill; canteen and water-tank checklist | P3 (#20) | Staff file, Floor Audit checklist | Outside the clinic | HR | — | S2 | — | — |

### 3.4 Visits and integrations (§8)

| ID | Ref | Requirement | Phase | Reuse | Location | Depends | Perm | Class | Tests | Open / legal |
|---|---|---|---|---|---|---|---|---|---|---|
| HC-39 | §8.1, §20 | Visit: time in and out, patient, complaint (list + text), assessment, action, attended by | MVP (#3) | Serial numbers | `ClinicVisit` (**students only, D11**) | HC-02 | VisitsLog / VisitsView | S3 | U, I, W | Q23 answered by D11 |
| HC-40 | §8.1, §20 | Vital signs: temperature, BP, pulse, SpO₂, glucose (+ respiratory rate, pain score: 11 Dec design) | MVP | — | `ClinicVitalSign` | HC-39 | VisitsLog | S3 | U (range checks) | Ranges are plausibility checks only, not clinical rules |
| HC-41 | §8.2, §20 | Visit lifecycle: **EnRoute → InClinic → Observation → AwaitingPickup → Closed**; disposition ReturnedToClass, Rested, SentHome, Referred, Ambulance, Isolated | MVP | — | `ClinicVisitStatus`, `ClinicDisposition` | — | VisitsLog | S2 | U (transitions) | — |
| HC-42 | §8.2, §21-3 | "Currently in Clinic" board: accountability while the student is in the clinic | MVP | `ptc-live.js` polling | `/clinic/board` | HC-41, HC-46 | BoardView | S2 | B, W | — |
| HC-43 | §8.2 | Visits outside the school day (trips, activities) | P3 (#17) | Activities module | `ClinicVisit.Context` | — | VisitsLog | S3 | — | — |
| HC-44 | §8.1, §8.2 | Guardian notification recorded (who, how, when, outcome), **non-revealing** | MVP | `StudentGuardian` | Visit fields | No sender (§2.11) | VisitsLog | S2 | I | Messaging later (no provider) |
| HC-45 | §8.2 | Scheduled follow-ups after a visit | P2 *(unphased; proposal)* | — | `ClinicFollowUp` | HC-39 | VisitsLog | S3 | I | — |
| HC-46 | §8.3, H5 | Floor exit → "on the way"; check-in closes the loop; alert if not arrived within X minutes | MVP | `StudentMovement`, `OverdueMinutesAsync`, `FloorLessonExit` counts | Board query, `ClinicVisit.StudentMovementId / FloorLessonExitId`; return confirmed by clinic (D5); exits as counts only (D6) | Floor Audit / Monitoring | BoardView; VisitsLog (confirm return) | S2 | W-A, W-C, I | D5, D6 decided |
| HC-47 | §8.3 | Attendance: "in clinic" instead of "absent"; after sent home, **early departure with medical excuse** | MVP | Session register, Excused 4 | Presence badge; `AttendanceExcuse` (D3) | HC-82 | — (presence only) | S1 | W-E, A | O7 sent-home excuse |
| HC-48 | §8.3, §21-3 | "Sent home" creates the early-dismissal permit (channel Clinic); collection and identity check at the gate | MVP | `IDismissalService`, `RequestChannel.Clinic` | `ClinicVisit.DismissalRequestId`; internal `CreateFromClinicAsync` (D4) | Student Affairs | VisitsLog only (no Student Affairs permission) | S2 | W-D, A | D4 decided; O8 pickup person |
| HC-49 | §8.3, §10.2, §21-5 | Injury from a fight or accident links to the existing Incident (no duplicate) | MVP | `Incident` (by reference) | `InjuryReport.IncidentId`, validated by reference and student (D7) | Incidents | InjuriesReport | S3 | W-G | D7 decided; O9 |
| HC-50 | §8.4 | Common complaint list (headache, colic, fever, fainting, vomiting/diarrhoea, injury, nosebleed, breathing/asthma, allergy, tooth, eye, period, low/high sugar, anxiety/panic, other) | MVP | — | Configurable list (seeded labels only) | — | SetupManage | S3 | U | — |
| HC-51 | §8.4 | Actions: observation/rest, first aid, medication (creates a MAR line), return to class, send home, refer, ambulance 123, isolate | MVP | — | `ClinicDisposition` + `ClinicVisitAction` | HC-57 | VisitsLog | S3 | U | 123 to verify (§10.1) |

### 3.5 Medication (§9)

| ID | Ref | Requirement | Phase | Reuse | Location | Depends | Perm | Class | Tests | Open / legal |
|---|---|---|---|---|---|---|---|---|---|---|
| HC-52 | §9.1 | School's internal medication policy (no Egyptian rule published) | Gate G11 | School Policies (not built) | Uploaded policy document referenced in Settings | Policies module | SetupManage | S0 | — | Q17, Q19 |
| HC-53 | §9.2 | **Six rights**: student (name + photo), medication, dose, route, time, documentation | MVP (#4) | `StudentPhotos` | `MedicationService.AdministerAsync` confirmation step | HC-54 | MedicationsAdminister | S3 | U, W, B | — |
| HC-54 | §9.2, §9.3 | **Written medical order** (drug, strength, dose, route, frequency or PRN + condition, prescriber, start and end), renewed yearly; **written guardian consent**; the guardian cannot change the dose | MVP | Clinic file store | `MedicationAuthorization` | Gate G11 | MedicationsAuthorize | S3 | U, I | Renewal term (yearly default) |
| HC-55 | §9.2 | **Original labelled package**; label checked against the order twice; expiry; allergies; metric units | MVP | — | Authorization intake checks + dose confirmation | HC-10 | MedicationsAdminister | S3 | U | — |
| HC-56 | §9.2 | Locked storage, fridge temperature, controlled drugs double-locked, counted on receipt and at each dose, weekly two-person count | MVP (location, controlled flag, count at dose); P2 (fridge log, weekly count, #14) | — | Authorization `StorageLocation`, `IsControlled`; `QuantityOnHand` held pending O14 (D10) | — | MedicationsAdminister | S3 | U | O14 |
| HC-57 | §9.2, §9.3 | **MAR**: every dose recorded immediately, including **refused / missed**; guardian notified of refused or missed doses; no edit after saving (corrections are new rows) | MVP | — | `MedicationAdministration` (append-only) | HC-54 | MedicationsAdminister | S3 | U, I | — |
| HC-58 | §9.2, §9.3 | **Medication errors**: recorded on the student file and as an incident form; doctor, principal and guardian notified; non-punitive | MVP | In-app notices only (§2.11) | `MedicationErrorReport` (**D12:** clinic record, not in Behaviour) | HC-57 | MedicationErrorsReport / Review | **S4** | W, A | D12 decided |
| HC-59 | §9.2 | Self-carry (inhaler, EpiPen) with a backup in the clinic | MVP | — | Authorization `SelfCarry`, `BackupInClinic` | — | MedicationsAuthorize | S3 | U | — |
| HC-60 | §9.2 | Trips: medication, instructions and documentation for the chaperone | P3 (#17) | Activities | — | — | — | S3 | — | — |
| HC-61 | §9.2, H8 | Return or disposal at year end, transfer or expiry, documented; feeds the withdrawal clearance | P2 (#14) | `ClearanceDepartment` 3, `IClearanceSource` idea (ERP plan §6) | `MedicationDisposition` | Withdrawals | MedicationsAdminister | S3 | W | — |
| HC-62 | §9.3, prompt | **No dose without a valid authorization** (prompt requirement); warning on a conflict with a recorded allergy; warning on a second dose before the minimum interval; photo shown before confirming | MVP | — | `MedicationSafety` rules | HC-10, HC-54 | MedicationsOverride for overrides | S3 | U (each rule), A | Intervals come from the order, never from THRYD |
| HC-63 | §9.3 | Today's medication round (due now, missed) | MVP | — | `/clinic/medications` | HC-54 | MedicationsAdminister | S3 | I, B | — |
| HC-64 | §9.3, Q19 | **Standing orders** approved by the school doctor (e.g. paracetamol), given under a signed general guardian consent, with limits | MVP | `GuardianConsent` new purpose | `StandingOrder` | Gate G11; purpose-7 consent (D2) | StandingOrdersManage | S3 | U, A | Q19 list (never seeded) |
| HC-65 | §9.3 | Stock per student and for the clinic; expiry alert | P2 (#14) | Inventory & Assets (D10) | Integration only, no clinic stock | Inventory | — | S3 | — | D10 decided |

### 3.6 Injuries, emergencies and care plans (§10–§11)

| ID | Ref | Requirement | Phase | Reuse | Location | Depends | Perm | Class | Tests | Open / legal |
|---|---|---|---|---|---|---|---|---|---|---|
| HC-66 | §10.1 | First aid; emergencies referred to hospital; emergency numbers posted (123 [للتحقق]) | MVP | — | Disposition + Settings `HealthClinic.EmergencyNumbers` | — | SetupManage | S0 | U | Verify numbers |
| HC-67 | §10.1 | Call the guardian immediately; if critical, ambulance **and an administrator escorts the student** until the guardian arrives | MVP | Staff | `ClinicVisit.EscortStaffId` (Ambulance / Referred) | — | VisitsLog | S2 | W | School practice (UAE example only) |
| HC-68 | §10.1 | Fast emergency information view (Magnus911) | P3 (#17) | — | Trip / emergency mode | HC-71 | — | S3 | — | — |
| HC-69 | §10.2 | Injury report: place (class, yard, pitch, lab, bus, trip), how, body part, witnesses, photos, severity, action, hospital, supervising staff; printed and signed; linked to an Incident if behavioural | MVP (#5) | `FloorArea`, `Incident` | `InjuryReport` + PDF (students only, D11) | HC-49 | InjuriesReport / Review | S3 (photos S4) | W, P, A | — |
| HC-70 | §10.3 | `InjuryReport` optionally linked to ClinicVisit, Incident and FloorArea | MVP | — | Foreign keys | — | — | S3 | I | — |
| HC-71 | §10.3, H10, §21-7 | **Emergency card**: one page (photo, allergies, critical conditions, medications, blood group, contacts, emergency-treatment consent); printable, sent with the student to hospital | MVP | QuestPDF, `StudentPhotos`, `GuardianConsent` EmergencyMedical | `EmergencyCardPdf` | HC-02 | EmergencyCardsPrint (logged, watermarked) | S3 | P, A | — |
| HC-72 | §10.3 | Emergency / trip mode: critical list per class or trip (EpiPen, asthma, diabetes, epilepsy) | P3 (#17); MVP has the per-class StaffNotice list (HC-21) | — | — | — | — | S1/S3 | — | — |
| HC-73 | §10.3 | `FirstAidKit` locations and last check; Floor Audit checklist item | P3 *(Later)* | Floor Audit | — | — | — | S0 | — | — |
| HC-74 | §10.3 | Staff first aid / CPR certificates on the staff file | P3 *(Later)* | HR documents | — | HR | — | S2 | — | — |
| HC-75 | §11.1–§11.4, H7 | `HealthCarePlan` (EAP, IHP, Return-to-Learn, Temporary) with **staff acknowledgement** | P2 (#13) | Policies-style acknowledgements (not built) | `HealthCarePlan`, `PlanAcknowledgement` | HC-21 reach | ProfilesManage | S3 (plan) / S1 (steps shared) | A, W | — |
| HC-76 | §11.1 | Stock epinephrine (not assigned to one student) | P2 | Stock | — | HC-65 | — | S3 | — | Policy |
| HC-77 | §11.2 | Diabetes log (glucose, insulin, meals); seizure log | P3 (#18) | — | — | — | — | S3 | — | — |
| HC-78 | §11.3 | Concussion return-to-learn (doctor's letter, temporary adjustments) | P3 (#18) | — | Part of HC-75 | — | — | S3 | — | — |
| HC-79 | §11.4, H11 | `ActivityRestriction`, visible to PE teachers only | P2 (#13) | — | — | PE reach | — | S2 | A | — |

### 3.7 Sick leave, inclusion, mental health and staff (§12–§16)

| ID | Ref | Requirement | Phase | Reuse | Location | Depends | Perm | Class | Tests | Open / legal |
|---|---|---|---|---|---|---|---|---|---|---|
| HC-80 | §12.2, H2, §21-6 | `SickLeaveCertificate`: from–to, issuer type (Health Insurance, government hospital, private, school doctor), number, attachment, status (Received, Accepted, Rejected + reason), reviewer | MVP | Clinic file store | `SickLeaveCertificate` | — | SickLeaveReceive / Review | S2 (S3 attachment) | I, W-F | Q18 |
| HC-81 | §12.1, §12.2 | **Accepted issuers** and the **submission deadline** are settings, not code | MVP | `AppSetting` | `HealthClinic.SickLeave.*` | — | SetupManage | S0 | U | Q18 (default: insurance + government hospitals) |
| HC-82 | §12.2 | On acceptance: absences become **Excused**, warning counters stop, missed assessments marked for retake | MVP (excuse + alerts); assessments **gap** (no assessments module) | `AttendanceAlertService` (Cleared) | `AttendanceExcuse` (Attendance-owned, approval and revocation, D3) | D3 | Per O6 | S2 | W-F, regression | O6 approver; assessment retake out of scope |
| HC-83 | §12.2 | A certificate may arrive through Student Affairs (desk or portal); the **clinic owns it**; Student Affairs sees only "medical excuse accepted" | MVP | — | Intake permission for the registrar | — | SickLeaveReceive | S2 | A | — |
| HC-84 | §13, H9 | `MedicalAssessment` (medical report, Stanford-Binet, Conners, hearing, vision; score; valid until end of stage or permanent) feeding inclusion | P3 (#15) | — | — | Student Affairs inclusion flag (not built) | — | S3/S4 | — | Validity rules [للتحقق] |
| HC-85 | §13 | Second foreign language exemption by guardian declaration | P3 (Student Affairs) | — | Student Affairs | — | — | S2 | — | — |
| HC-86 | §14, H13 | Referral to the social worker or psychologist from a visit; repeated-visit pattern alert (more than N visits in 2 weeks); self-harm risk → child protection (16000) | P3 (#19); **MVP keeps a "Referred → counsellor / child protection" disposition and a note** | — | Visit referral fields | `StudentCase` not built | VisitsLog | **S4** | W | Protocol owner |
| HC-87 | §16, Q23 | Visits for staff (`PatientType`) | **Not in MVP (D11: students only)**; future scope with separate approval | — | — (no staff columns or permissions) | — | — | S3 | A (no staff path exists) | Owner decision differs from the research recommendation |
| HC-88 | §16 | Short staff health profile with the employee's own consent | P3 (#20) | HR | `StaffHealthProfile` | — | — | S3 | — | — |

### 3.8 Data protection (§17)

| ID | Ref | Requirement | Phase | Reuse | Location | Depends | Perm | Class | Tests | Open / legal |
|---|---|---|---|---|---|---|---|---|---|---|
| HC-89 | §17.1, §17.2-1, §21-8 | Need-to-know permissions (`Clinic.View/Edit/Medication/Admin` → refined in §5); teachers see the StaffNotice only; Student Affairs sees "medical excuse accepted" and "inclusion: yes"; guardians see a visit summary (later) | MVP | `ModuleAccessGrant`, templates | `ClinicPermission`, `ClinicAccess` | — | — | — | A (matrix) | — |
| HC-90 | §17.2-2, prompt | **Read audit**: every opening of a medical record logged (who, when, which section), not only edits | MVP | `SensitiveAccessLogs` | **D1:** extended (Action, SubjectStudentId, Reason, BreakGlassSessionId) | — | AccessLogView | S2 | A, I (row per view, print, download, export) | O1–O3 |
| HC-91 | §17.2-3 | **Break-glass**: the Super Admin sees the file with a written reason; logged; the doctor is notified | MVP | — | `HealthBreakGlassSession` (D13: real person, session id, review) | — | Super Admin only (not grantable) | S4 | A, W | O15 resolved (individual accounts; G15); O16 notification |
| HC-92 | §17.2-4 | `HealthConsent` (kind, scope, from–to, guardian, method, scan, withdrawal); **refuse detailed medical data without a valid consent (or a strong warning)** | MVP | `GuardianConsent` (D2) | `HealthConsentGate` | G4 | ConsentsRecord | S2 | U, W | Emergency without consent (Q-L3) |
| HC-93 | §17.2-5, Q24 | Retention per category; **no hard delete**; archive, then anonymise after the period | MVP (no delete, archive flag); anonymisation P2 | — | `RetentionPolicy` settings + job (later) | Q24 | SetupManage | — | U | Q24 period |
| HC-94 | §17.2-6 | PDFs watermarked with user and time; **no medical data in general Excel exports, notifications or WhatsApp** | MVP | QuestPDF | `HealthPdf.Watermark` | — | — | — | P, regression (general exports) | — |
| HC-95 | §17.2-7 | Encryption of sensitive fields (diagnosis, notes, attachments) at column or storage level; attachments outside `wwwroot` | MVP | **D14 Part 2:** dedicated AES-256-GCM key (not Data Protection) | `HealthFieldProtector`, encrypted file store | G6 | — | S3/S4 | U (round trip, tamper, rotation), I (ciphertext at rest) | O17; O18 resolved (independent review, G14); key custody (G6) |
| HC-96 | §17.2-8, H14, Q21, §21-8 | **Hosting decision** (MonsterASP likely outside Egypt = cross-border transfer) before any real medical data; no future backup may hold medical data in uncontrolled places (the 24 Nov `.bak` on public GitHub) | **Gate G1** | — | Feature flag `HealthClinic:RealDataApproved` | Legal; hosting checks H-1 to H-5 | — | — | — | Q21, O17, O19 |
| HC-97 | §17.2-9 | The "sign-in off = anonymous Super Admin" mode never applies to the clinic | MVP | `ICurrentUser.IsVerified` | `ClinicAccess` | — | — | — | A (sign-in off → refused) | — |
| HC-98 | §17.1 | Data subject rights: access, correction, erasure, restriction, objection, withdrawal of consent | MVP (correction with history, consent revocation); access/export on request P2 | `GuardianConsent` revoke | — | — | AccessLogView / ProfilesManage | — | I | Lawyer: erasure vs retention |
| HC-99 | §17.1 | Breach notification: Centre within 72 h, **immediately** for sensitive data; individuals within 3 working days | Gate G10 (procedure) | Access log as evidence | — | — | — | — | — | Procedure owner, DPO |
| HC-100 | §17.1 | DPO registered; secure electronic register of consents, data categories, retention and safeguards | Gate G3 | Consent records, Settings | DPO report (export) | — | AccessLogView | S2 | — | — |
| HC-101 | §17.1 | Under 15: explicit written guardian consent, limited in scope and term; 15–18: child or guardian; limits on profiling children | MVP | `Student.BirthDate` (nullable) | No threshold coded; guardianship flags shown (D2, O5) | — | — | — | U | O5, Q-L4, Q-L5 |

### 3.9 Features, KPIs and questions (§18–§22)

| ID | Ref | Requirement | Phase | Reuse | Location | Depends | Perm | Class | Tests | Open / legal |
|---|---|---|---|---|---|---|---|---|---|---|
| HC-102 | §21-9 | Reports: daily register, visits by class and complaint, sent home | MVP | PDF, Excel (clinic export only) | `ClinicReports` | — | ReportsView / Export | S2/S3 | P, A | — |
| HC-103 | §21-16 | Guardian portal: update the file, upload prescriptions and sick leave, sign consents, visit summary | P3 | No parent accounts (§2.9) | — | Parent identity | — | — | — | Parent accounts do not exist |
| HC-104 | §21-21 | KPI dashboard: visits today, in clinic now, doses due, medicines expiring, overdue vaccinations, active communicable cases, missing consents | P3 (#21); MVP overview has the MVP subset | `thryd-system` kpis/tiles | `/clinic` | — | OverviewView | S0 (counts) | I | — |
| HC-105 | §18 | Platform features not in the prompt (stock, care plans, emergency mode, trips) | Mapped above | — | — | — | — | — | — | — |
| HC-106 | §21 "not recommended" | Visit billing, e-prescribing, government integrations | **Not** | — | — | — | — | — | — | — |
| HC-107 | §22 | Q17–Q26 (§12 of this document) | Before build | — | — | — | — | — | — | — |
| HC-108 | §2 | Infection-control team roles (principal, coordinator, nurse, doctor) and the daily report | P2 (with HC-06, HC-34) | Org structure | Role templates | — | — | — | — | — |
| HC-109 | §19.2 H15 | Food handler certificates, canteen and water checklist | P3 (#20), mostly outside the clinic | HR, Floor Audit | — | — | — | S2 | — | — |

Every §3–§17 recommendation, §19.2 gap (H1–H15), §20 entity, §21 feature and §22 question is covered above or in §12. ClinicStaffShift (§20) is HC-110 below.

| ID | Ref | Requirement | Phase | Reuse | Location | Depends | Perm | Class | Tests | Open / legal |
|---|---|---|---|---|---|---|---|---|---|---|
| HC-110 | §20, §19.1 | Clinic staff roster (`ClinicStaffShift`: doctor or nurse, date or weekday, times); "on duty now" on the board | P2 *(unphased; proposal)* | `FloorStaffAssignment` pattern | `ClinicStaffShift` | Q17 | SetupManage | S0 | I | Q17 |

### 3.10 Decision traceability (revision 2)

| Decision | RTM rows affected | Blueprint sections | Phase |
|---|---|---|---|
| D1 Access logging | HC-90, HC-91, HC-100 | §4.9, §6.4, §9, §12.3 O1–O3 | 1a |
| D2 Health consents | HC-18, HC-64, HC-92, HC-101 | §0.3, §4.4, §5, §6.3, §7.0, §9, §12.3 O4 (resolved), O5 | 1a (schema), 1b |
| D3 Attendance excuse | HC-47, HC-82, HC-83, HC-33 (P2 reason category) | §4.8, §7 E–F, §9, §12.3 O6–O7 | 1e |
| D4 Sent home | HC-48 | §4.5, §7 D, §12.3 O8 | 1c |
| D5 Return to class | HC-46 | §4.5, §7 C | 1c |
| D6 Floor Monitoring unchanged | HC-46 | §7 A, §11 (Phase 2) | 1c |
| D7 Injury ↔ incident | HC-49, HC-69, HC-70 | §4.7, §7 G, §12.3 O9 | 1e |
| D8 StaffNotice basis | HC-21, HC-72, HC-90 | §0.4, §4.3, §6.3, §7 H, §10.1, §12.3 O10 (resolved), Q-L3, G5 | 1b |
| D9 Health documents | HC-27, HC-28, HC-95 | §0.4, §4.0, §4.9, §5.3, §6.6, §7.0, §9, §10.1, §12.3 O11–O13 (resolved), G7 | 1b |
| D10 Stock owner | HC-05, HC-56, HC-61, HC-65, HC-76 | §4.6, §12.3 O14 | Phase 2 (boundary in 1d) |
| D11 Students only | HC-39, HC-69, HC-87, HC-88 | §4 (all), §5.1, Q23 | All MVP |
| D12 Medication errors | HC-58 | §4.6, §5 | 1d |
| D13 Break-glass | HC-91 | §0.3, §4.9, §6.2, §12.3 O15 (resolved), O16, G8, G15 | 1a |
| D14 Keys and encryption | HC-95, HC-96 | §0.3, §6.5, §12.3 O17, O18 (resolved), O19, G1, G6, G14 | 1a (development key); key ring after hosting checks |

**Revision 4 (corrected in 4.1): resolutions O10–O13 traced to requirements and acceptance tests**

| Resolution | Decision | RTM rows | Sections | Acceptance tests (§10.1) | Phase |
|---|---|---|---|---|---|
| O10 = B: newly visible icons, text reveals and prints logged; automatic redraws not logged; fail closed | D8, D1 | HC-21, HC-90 | §0.4, §0.5, §5.3, §6.1, §6.3, §7 H | AT-10.1 to AT-10.8, AT-B | 1b |
| O11 = B: `IsHealthDocument` flag only; explicit assessment; not-assessed protected | D9 | HC-27, HC-95 | §0.4, §0.5, §4.0, §6.6, §7.0, §9 | AT-11.1 to AT-11.5 | 1b |
| O12 = B: application-owned clinic files, dedicated admission upload permission, moved at enrolment | D9, D14 | HC-27, HC-89, HC-95 | §0.4, §0.5, §4, §4.9, §5.1, §5.3, §6.6, §7.0, §9 | AT-12.1 to AT-12.9 | 1b |
| O13 = B: full metadata in Student Affairs lists, no content (C12 resolved) | D9 | HC-89, HC-95 | §0, §0.4, §0.5, §5.3, §6.6, §7.0, §8 | AT-13.1 to AT-13.4, AT-B | 1b |

---

## 4. Proposed domain model, relationships and data ownership

**Proposed files:**
- `Entities/HealthClinic.cs` and `Data/SchoolDbContext.HealthClinic.cs`;
- services under `Services/HealthClinic/`;
- controllers in `Controllers/HealthClinicControllers.cs`;
- views under `Views/HealthClinic/`;
- `wwwroot/css/health-clinic.css` and `wwwroot/js/health-clinic.js`.

The attendance excuse (D3) lives with Attendance: `Entities/Attendance.cs` or a new `Entities/AttendanceExcuses.cs`, and `Services/AttendanceExcuseService.cs`.

**Conventions,** copied from Student Affairs:
- every enum value stored with an explicit number;
- `IAuditable` timestamps;
- `rowversion` on records that are edited concurrently;
- **no cascade deletes and no hard deletes**: records are voided or corrected with a reason;
- check constraints for enums and for "exactly one of" rules;
- serial numbers through `ISerialNumberService` (`CV`, `INJ`, `MAE`, `SLC`).

**Encryption:** fields marked 🔒 hold ciphertext made by the clinic's dedicated field protector (§6.5, D14 Part 2). They are never queried or indexed.

**Students only (D11).** Every clinic record has a required `StudentId`, except `ClinicFile`, which may belong to an admission application before enrolment (O12, C13). There are no staff columns, staff permissions or staff health data. A later staff scope would be a separate additive migration, for example an optional `StaffMemberId` plus a patient check, under its own approval.

### 4.0 Data ownership

| Data | Owner (source of truth) | Who writes it | Who reads it, and what they see |
|---|---|---|---|
| Health profile, conditions, ClinicalDetail, visits, vitals, medication orders, MAR, standing orders, medication errors, injury reports, sick-leave certificates, clinic files | **Health & Clinic** | Clinic users with the matching permission | Clinic users only. Super Admin through break-glass only (D13). Student Affairs lists show the metadata of health-document uploads, never their content (O13) |
| StaffNotice and StaffAction (shared view) | **Health & Clinic** | Doctor or clinic lead approves sharing (D8) | Staff in reach: notice and action only |
| Health consents (purposes 6–8) | **Health & Clinic**, stored in `GuardianConsents` (D2) | Clinic (`ConsentsRecord`) | Clinic. **Not Student Affairs** |
| Emergency medical consent (purpose 4), other consents (1–3, 5) | **Student Affairs** (D2) | Student Affairs | Student Affairs. Clinic reads purpose 4 (`ProfilesView`), logged |
| Guardians, emergency contacts, pickup rules | **Student Affairs** | Student Affairs | Clinic reads them for the emergency card and "sent home" |
| Early-dismissal request, approval, gate release | **Student Affairs** (D4) | Clinic creates through an internal method; Student Affairs decides; gate releases | Student Affairs and gate see the fixed reason only |
| Student movement and return | **Floor Audit** (D5) | Floor team as today; clinic confirms the return on a linked movement | Floor Audit as today |
| Floor Monitoring exits (counts) | **Floor Monitoring** (D6, unchanged) | Floor Monitoring | Clinic reads counts for "Unidentified exits" |
| Attendance records | **Attendance** (unchanged) | As today | As today |
| Attendance excuse | **Attendance** (D3) | Attendance service, on a clinic decision (O6) | Attendance, Student Affairs and reports: "Excused – medical", no clinical data |
| Incident | **Behaviour / Incidents** (D7) | As today | Clinic sees reference and date only |
| Clinic stock, medicine stock, expiry of stock | **Inventory & Assets** (D10, Phase 2) | Inventory | Clinic reads through an authorised integration (later) |
| Access log, activity timeline, serial numbers, grants | **ERP foundation** (D1) | Shared services | `AccessLogView` holders; Super Admin for own break-glass sessions |
| Existing files in Student Affairs storage whose type is classified `IsHealthDocument` or is not yet assessed (O11; types 6 and 8 are assessed like any other) | **Student Affairs** row and file, **clinic-gated** content (D9) | Nobody moves or changes them | Clinic permission 55 to open, logged. Student Affairs lists show the existing metadata (O13) but never open the file |
| Health-document classification (`StudentDocumentTypes.IsHealthDocument`, O11) | **Student Affairs** table; the flag is a clinic access boundary | `SetupManage` holders, explicitly per type, with a reason; changes recorded (§6.6) | Everyone who sees document types. The flag grants nothing |
| Health documents uploaded for an admission application (O12) | **Health & Clinic** (content, in clinic storage); the application stays Student Affairs' | Admission staff holding the dedicated `HealthDocumentsAdmissionUpload` permission (56, write only); moved to the new student by the enrolment transaction | Clinic (55), logged. Student Affairs sees metadata only (O13) |

### 4.1 Overview

```
Student ─1─1─ StudentHealthProfile
   │  └─< HealthCondition (Allergy | Chronic | Disability | History | Other)
   │         ClinicalDetail🔒, StaffNotice, StaffAction, Severity, ShareWithStaff
   ├─< GuardianConsent (existing; purposes 6–7 clinic-owned, 8 reserved) >─ Guardian
   ├─< ClinicVisit ─< ClinicVitalSign
   │     │  ├─< ClinicVisitEvent (status changes, corrections, encrypted before/after)
   │     │  ├─> StudentMovement?      (Floor Audit, existing; return confirmed by clinic, D5)
   │     │  ├─> FloorLessonExit?      (Floor Monitoring, existing; reconciliation only, D6)
   │     │  └─> DismissalRequest?     (Student Affairs, existing; FK held here, D4)
   │     └─< MedicationAdministration (MAR)
   ├─< MedicationAuthorization ─< MedicationAdministration
   ├─< MedicationErrorReport ─> MedicationAuthorization? / MedicationAdministration? (D12)
   ├─< InjuryReport ─> ClinicVisit?, Incident? (existing, by reference, D7), FloorArea? (existing)
   ├─< SickLeaveCertificate ──(accepted)──> AttendanceExcuse (Attendance-owned, D3)
   └─< ClinicFile (prescriptions, health-consent copies, certificates, injury photos, health documents)
AdmissionApplication (existing) ─< ClinicFile (health documents before enrolment; moved to the student at enrolment, O12)
StandingOrder (clinic-level) ─< MedicationAdministration
HealthBreakGlassSession ─< SensitiveAccessLogs (existing, extended, D1)
ModuleActivities (existing)
```

### 4.2 StudentHealthProfile (PK = StudentId)

| Field | Notes |
|---|---|
| BloodGroup (A, B, AB, O, Unknown), Rh (Positive, Negative, Unknown) | S3 |
| FamilyDoctorName, FamilyDoctorPhone | S2 |
| InsuranceType (None, StudentHealthInsurance, UniversalHealthInsurance, Private, Unknown), InsuranceProvider, InsuranceNumber | S2 (H12) |
| DietaryNotes (300) | S2; the canteen list comes later |
| RegularMedicationsNote 🔒, HistoryNote 🔒 (past illnesses, operations, family history) | S3 |
| LastReviewedAt, LastReviewedByStaffId | Yearly review prompt |
| ArchivedAt, ArchivedBy | Retention: no delete |
| RowVersion, audit | Field history: a summary without clinical values in `ModuleActivities`, plus encrypted before and after values in `HealthRecordChange` |

**No bulk creation.** A profile is created when the clinic first records data. Until then the page shows "Not recorded" (the CLAUDE.md data rule).

### 4.3 HealthCondition: ClinicalDetail vs StaffNotice

| Field | Notes |
|---|---|
| Id, StudentId, Category (Allergy 1, Chronic 2, Disability 3, History 4, Other 99) | |
| Name (100) | e.g. "Peanut allergy". S3: the name itself reveals the condition, so it is never shown to staff |
| AllergenType (Food, Drug, Insect, Latex, Environmental, Other)?, AllergyClass (50)? | The allergy class drives the medication conflict warning (§4.6) |
| Reaction (300)? 🔒, **Severity** (Low 1, Moderate 2, High 3, Critical 4), RequiresEpinephrine, EpinephrineLocation (100)? | |
| **ClinicalDetail** 🔒 (2000) | Clinic only |
| **StaffNotice** (120) | Plain words, **no diagnosis**: "Severe allergy: see clinic" |
| **StaffAction** (200) | e.g. "If breathing is difficult: EpiPen in bag + call the clinic" |
| ShareWithStaff, ShareApprovedByStaffId?, ShareApprovedAt? | Sharing needs StaffNoticesManage and a valid, in-scope health-data consent (D8) |
| Active, DiagnosedOn?, Source (Guardian, Doctor letter, School doctor, Other), EndedAt?, EndedReason? | Ended, never deleted |

**What staff never receive:** `Name`, `Reaction`, `ClinicalDetail`, medication or history. The notice service returns a dedicated DTO holding only:
- student;
- StaffNotice;
- StaffAction;
- a severity level, used as an icon with a text label.

Clinical fields therefore cannot leak through a view model.

**Sharing is re-evaluated at every read (D8).** If the consent expires, is revoked or superseded, or no longer covers staff notices, the notice disappears from staff views automatically. Nothing is deleted.

### 4.4 Health consents (D2: reusing `GuardianConsent`)

**New `ConsentPurpose` values** (stored numbers, appended):

| Value | Purpose | Owner | Phase |
|---|---|---|---|
| 6 | HealthDataProcessing | Health & Clinic | MVP |
| 7 | StandingMedication | Health & Clinic | MVP |
| 8 | Vaccination | Health & Clinic | **Reserved:** the value exists, but nothing can record it until Phase 2 |

Purposes 1–5 stay with Student Affairs. Purpose 4, EmergencyMedical, keeps its meaning ("emergency medical procedures when the guardian cannot be reached"). It stays **owned by Student Affairs**, because it is collected at admission.

**Additive optional columns on `GuardianConsents`:**
- `ValidFrom`;
- `ValidUntil`;
- `Scope`: a controlled list of scope codes (O4 resolved; representation and rules below).

Existing rows keep these empty. Empty `ValidFrom`/`ValidUntil` means no date limit, so purposes 1–5 behave exactly as today. An **empty `Scope` grants no scoped use**: no existing consent gains a permission.

**Rules:**
- **Ownership map.** A single `ConsentPurposeOwnership` (code, not data) maps each purpose to its module.
  - **Student Affairs:** `ConsentLabels.Purposes` becomes the list of Student Affairs-owned purposes (1–5). Its pages, counts, filters, tiles and form therefore never show purposes 6–8. `ConsentService.RecordAsync` refuses purposes 6–8 (C2).
  - **Clinic:** records 6–7 through a clinic method that reuses the same validation and superseding logic, under `ConsentsRecord`. It reads purpose 4 under `ProfilesView`, and each read is logged.
- **Valid** means: Granted, not revoked, not superseded, and today inside `ValidFrom`–`ValidUntil` if set. **Covers** additionally means the stored scope codes include the code the operation requires (below). Both checks are mandatory for every scoped operation.
- **One current answer** per (StudentId, Purpose). `IX_GuardianConsents_OneCurrent` is unchanged.
- **Signed copies.** For purposes 6–8 the copy is stored in **clinic storage** (§6.6).
  - `GuardianConsent` has no column naming its store. The open path therefore chooses the store from the purpose's owner.
  - Student Affairs' `OpenAsync` refuses clinic-owned purposes.
- **Eligibility and age (O5, legal).** Which guardian may consent, the under-15 rule and 15–18 self-consent are **not decided in code**.
  - The clinic shows the guardian's existing legal or educational-guardianship flags for the reviewer to judge. THRYD does not invent a threshold.
  - `GuardianConsent` always needs a guardian, so 15–18 self-consent cannot be recorded. This is a legal question, not a design choice.

**Scope codes (O4, resolved: option A).** Scope is a controlled list of codes stored in the existing `GuardianConsent.Scope` column.

**Central definition.** `ConsentScopes`, a single class in code (not data), defines each code with its label, its description for the wording, and the purposes it may be used with:

| Code | Meaning | Allowed with purpose | Operation that requires it |
|---|---|---|---|
| `ClinicRecords` | Processing and maintaining the student's clinical records | 6 HealthDataProcessing | Saving or showing conditions, ClinicalDetail, history, regular-medication notes, and clinical visit fields (complaint text, assessment, treatment, vitals, referral note) |
| `StaffSafetyNotices` | Sharing minimum necessary health and safety notices with authorised school staff | 6 HealthDataProcessing | Showing any StaffNotice to staff (D8) |
| `EmergencyCard` | Using relevant health information on the student's emergency card | 6 HealthDataProcessing | Printing allergies, conditions, medications and blood group on the emergency card |

No scope codes are defined for purposes 7 and 8, or for Student Affairs purposes 1–5. Their `Scope` must be empty.

**Storage representation:**
- `Scope` is `nvarchar(300)`, nullable.
- **Canonical form:** distinct codes, sorted by ordinal comparison, joined by `;` with no spaces, for example `ClinicRecords;EmergencyCard;StaffSafetyNotices`.
- **No scope** is stored as `NULL`, never as an empty string.
- The service always writes the canonical form, so two consents with the same codes store the same text. This makes the representation **deterministic**.

**Validation:**
1. On save, every submitted code must exist in `ConsentScopes` and be allowed for the consent's purpose. Unknown, duplicate, empty or free-text values are refused with a field error. There is no wildcard and no "all" code.
2. Database defence: `CK_GuardianConsents_Scope` allows only letters and single `;` separators (`[Scope] IS NULL OR ([Scope] NOT LIKE '%[^A-Za-z;]%' AND [Scope] NOT LIKE ';%' AND [Scope] NOT LIKE '%;' AND [Scope] NOT LIKE '%;;%')`). `CK_GuardianConsents_ScopePurpose` allows a scope only on purpose 6 (`[Scope] IS NULL OR [Purpose] = 6`). Giving codes to another purpose later needs a reviewed migration.
3. On read, `ConsentScopes.Parse` splits the stored value and ignores any code it does not recognise, flagging it as a data error. **An unrecognised code never grants anything.**

**Queries.** The application checks one code with a delimited match: `(";" + Scope + ";")` contains `";StaffSafetyNotices;"`. Codes contain only letters, so the match cannot hit part of another code. Lists such as "students with notices shareable" use the same expression, which EF translates to `LIKE`.

**Checks before each operation.** The consent gate checks, in this order:
1. a current consent for the purpose;
2. Granted;
3. not revoked;
4. not superseded;
5. inside its validity dates;
6. **the required code present**.

All six are mandatory, and failing any one refuses the operation.

**No permission is gained by default:**
- Existing consents have `Scope = NULL`, so they cover no scoped use.
- A code added to `ConsentScopes` in the future is **never** implied for existing consents. A consent covers only the codes literally stored on it.
- Using a new code needs a new guardian answer, with a new wording version, that supersedes the old one.
- Consent rows are never edited. Changing the codes means a new answer that supersedes the old; history is kept. Withdrawing one use means a new answer with fewer codes, or revoking the whole consent.

**Wording.** The wording version and text recorded with each consent must describe each code it contains. Lawyer approval of the wording for each code is part of G4.

**Gate (`HealthConsentGate`) by operation:**
- **Clinical records** (conditions, ClinicalDetail, history, clinical visit fields): valid purpose 6 with `ClinicRecords`.
- **StaffNotice sharing:** valid purpose 6 with `StaffSafetyNotices` (D8, §6.3). No vital-interest exception and no bypass. D8 is unchanged.
- **Emergency card health content:** valid purpose 6 with `EmergencyCard`. Without it, the card prints identity, photo, emergency contacts and the purpose-4 status, with "Health information withheld: no consent for emergency-card use".
- **Without a `ClinicRecords` consent, including in an emergency:** only operational visit facts are recorded (times, status, location, disposition, guardian notified, sent home). Clinical fields are refused. This replaces revision 2's flagged without-consent record and is **open item O20** for the legal answer (Q-L1, Q-L3). No bypass is built.
- **Standing-order doses:** a valid StandingMedication consent (purpose 7).
- **Prescribed doses:** the order's own guardian consent (§4.6).


### 4.5 ClinicVisit and vitals

| Field | Notes |
|---|---|
| Id, **Number** (`CV-yyyy-nnnn`, unique) | |
| StudentId (required), SchoolClassId (snapshot) | D11: students only |
| Source (WalkIn 1, FloorMovement 2, FloorLessonExit 3, TeacherSent 4, Injury 5, Scheduled 6) | |
| StudentMovementId? → `StudentMovements`, FloorLessonExitId? → `FloorLessonExits` | **Accountability links, not copies** |
| Status (EnRoute 1, InClinic 2, Observation 3, AwaitingPickup 4, Closed 5, Voided 9) | |
| Location (Assessment 1, Bed 2, Isolation 3) | Where in the clinic, for the board (HC-04) |
| ArrivedAt?, LeftAt? (UTC) | EnRoute has no ArrivedAt |
| ComplaintCode (configurable list), ComplaintText 🔒 | |
| Assessment 🔒, Treatment 🔒, ConfidentialNote 🔒 | |
| Disposition? (ReturnedToClass, Rested, SentHome, Referred, Ambulance, Isolated) | |
| ReferralTarget? (Doctor, Hospital, Counsellor, ChildProtection, Other), ReferralNote 🔒 | HC-86 |
| HeadInjury (bool) | Guardian notification required |
| GuardianNotified, NotifiedGuardianId?, NotifiedName?, NotifiedChannel (Phone, InPerson, Message, Other)?, NotifiedAt?, NotifiedByStaffId?, NotificationOutcome? | Recorded only; THRYD sends nothing (§2.11) |
| EscortStaffId? | Escort for an ambulance or referral (HC-67) |
| DismissalRequestId? → `DismissalRequests` | Set by "sent home" (D4) |
| ReturnConfirmedAt?, ReturnConfirmedByStaffId? | D5: copied from the movement confirmation for the visit timeline |
| RecordedWithoutConsent, RecordedWithoutConsentReason | §4.4 |
| AttendedByStaffId, VisibleToFamily (default false, for later) | |
| RowVersion, audit | |

**Indexes:**
- (ArrivedAt);
- (StudentId, ArrivedAt);
- filtered "open" (`Status IN (1,2,3,4)`);
- **unique filtered: one open visit per student**;
- `StudentMovementId` unique filtered when not null;
- `DismissalRequestId` unique filtered when not null.

**Closing** a visit locks it. A later correction needs `VisitsCorrect` and a reason, and is written to `ClinicVisitEvent` with encrypted before and after values.

**Status transitions,** enforced by the server and tested one by one:

```
EnRoute ──check-in──> InClinic ──> Observation ──┐
   │                     │                        │
   └──voided (reason)    ├──> Closed (ReturnedToClass | Rested→return | Referred | Ambulance)
                         └──> AwaitingPickup (SentHome; DismissalRequest created as Requested, D4)
                                 ├── released at the gate ──> Closed (LeftAt = ReleasedAt)
                                 └── rejected / cancelled by Student Affairs ──> back to InClinic/Observation (board warning)
Isolated = InClinic/Observation with Location = Isolation
```

**`ClinicVitalSign`:**
- Fields: Id, VisitId, At, TemperatureC decimal(4,1)?, Systolic?, Diastolic?, Pulse?, RespiratoryRate?, SpO2?, GlucoseMgDl?, PainScore 0–10?, ByStaffId.
- Check constraints accept only **physically plausible ranges**, to catch typing errors.
- THRYD gives no clinical interpretation.

### 4.6 Medication

**`MedicationAuthorization`** (the written medical order):

| Field | Notes |
|---|---|
| Id, StudentId | |
| DrugName (100), Strength (50), Form, Dose (50), Route | Copied from the prescription. **THRYD never computes or suggests a dose** |
| ScheduleTimes?, IsPrn, PrnIndication 🔒 | |
| MinIntervalMinutes?, MaxDosesPerDay? | Only as written by the prescriber |
| StartDate, EndDate | Required. The renewal default (1 year) is a setting |
| PrescriberName, PrescriptionFileId → `ClinicFile` | |
| ConsentGuardianId, ConsentOn, ConsentFileId → `ClinicFile` | Written guardian consent **for this order** (NASN) |
| OriginalPackageVerified, LabelCheckedByStaffId, LabelCheckedAt | First label check |
| LabelExpiry | Expiry printed on the student's own package. A **safety check** in the owner's Phase 1d, not stock (C8) |
| AllergyClass? | For the conflict check |
| SelfCarry, BackupInClinic, StorageLocation (Cabinet, Fridge, Controlled, WithStudent), IsControlled | |
| *QuantityReceived?, QuantityOnHand?* | **Held pending O14** (D10): kept only if the owner confirms that the per-student count is a clinical safety record, not inventory |
| Status (PendingAuthorization 1, Active 2, Suspended 3, Ended 4), AuthorizedByStaffId? | Activation needs MedicationsAuthorize |
| RowVersion, audit | |

**`StandingOrder`** (clinic-level):
- Fields: DrugName, Strength, Dose, Route, Indication, MinIntervalMinutes, MaxPerDay, AllergyClass?, ApprovedByDoctorStaffId, ApprovedOn, ValidFrom, ValidUntil, Active.
- **Never seeded:** the doctor enters the list (Q19, G11).

**`MedicationAdministration` (MAR), append-only:**

| Field | Notes |
|---|---|
| Id (long), StudentId | |
| AuthorizationId? / StandingOrderId? | Exactly one |
| ClinicVisitId? | |
| ScheduledFor? | |
| GivenAt, DoseGiven | |
| Outcome (Given, Refused, Absent, Unavailable, Held, Missed) | |
| ByStaffId | |
| RightsConfirmed (flags: Student, Drug, Dose, Route, Time) | |
| LabelRechecked, PhotoShown | |
| CountBefore?, CountAfter? | Pending O14 |
| OverrideKind? (AllergyConflict, IntervalWarning, DailyMax), OverrideReason?, OverrideByStaffId? | |
| GuardianNotifiedOfRefusalOrMiss? | |
| CorrectsId? | A correction is a new row |

**Safety rules** (`MedicationSafety`: pure functions plus database checks, each unit-tested):
1. **Refuse** if there is no Active order and no valid standing order. There is no free-text drug field.
2. **Refuse** outside StartDate–EndDate, or after LabelExpiry.
3. **Refuse** a standing-order dose without a valid StandingMedication consent (D2).
4. **Warn and require a doctor's override** (`MedicationsOverride`) when the drug's AllergyClass matches an active allergy of the student.
5. **Warn and require an override reason** when the dose falls inside MinIntervalMinutes or exceeds MaxPerDay, **as entered by the prescriber**. THRYD holds no dosage tables.
6. Show the **photo, name and class** before confirming the right student. Record each right as confirmed.
7. Refused, missed and held outcomes are first-class rows. A guardian notification is prompted.

**`MedicationErrorReport` (D12, S4):**

| Field | Notes |
|---|---|
| Number `MAE-yyyy-nnnn`, StudentId | |
| AuthorizationId?, StandingOrderId?, AdministrationId? | The related order or dose, where applicable |
| **OccurredAt** (time of the error), **ReportedAt**, ReportedByStaffId | Both times required |
| ErrorType (WrongStudent, WrongDrug, WrongDose, WrongRoute, WrongTime, Omission, Documentation, Other) | |
| Description 🔒, ImmediateResponse 🔒 | |
| DoctorInformedAt/By, PrincipalInformedAt/By, GuardianInformedAt/By | Recorded facts; in-app notices only (§2.11) |
| FollowUp 🔒, FollowUpDueOn?, FollowUpDoneAt? | Documented follow-up |
| Status (Open 1, UnderReview 2, Reviewed 3, Closed 4), ReviewedByStaffId?, ReviewedAt?, ReviewNote 🔒 | Review needs MedicationErrorsReview |
| RowVersion, audit (every change in `ClinicVisitEvent`-style history) | |

Non-punitive wording, with no "fault" field. It is **not** copied to Behaviour or Incidents (D12).

### 4.7 InjuryReport (students only, D11)

| Field | Notes |
|---|---|
| Number `INJ-yyyy-nnnn`, StudentId, ClinicVisitId? | |
| OccurredAt | |
| FloorAreaId? → `FloorAreas`, LocationKind (Classroom, Yard, Pitch, Lab, Bus, Trip, Stairs, Other), LocationText? | |
| Activity, HowItHappened 🔒 | |
| BodyParts (flags), InjuryType (Cut, Bruise, Sprain, SuspectedFracture, Burn, Bite, Head, Eye, Dental, Other), Severity (Minor, Moderate, Serious) | |
| Witnesses (`InjuryWitness`: StaffMemberId or text) | Staff as witnesses only; no staff health data |
| SupervisingStaffId? | |
| FirstAid 🔒, HospitalReferral, HeadInjury | |
| Photos (`ClinicFile`, S4) | |
| **IncidentId? → `Incidents`**, IncidentLinkedAt, IncidentLinkedByStaffId | D7: link only, set by reference validation (§7 G) |
| Status (Draft, Submitted, Reviewed, Closed), ReviewedByStaffId?, SignedPrintedAt? | |

### 4.8 SickLeaveCertificate and AttendanceExcuse (D3)

**`SickLeaveCertificate`** (Health & Clinic; holds the medical evidence):
- Number `SLC-yyyy-nnnn`, StudentId, FromDate, ToDate;
- IssuerType (HealthInsurance, GovernmentHospital, UniversityHospital, PrivateLicensed, SchoolDoctor, Other), IssuerName, CertificateNumber?;
- FileId → `ClinicFile`;
- ReceivedAt, ReceivedByStaffId, ReceivedChannel (StudentAffairsDesk, Clinic, Other);
- Status (Received, Accepted, Rejected, Withdrawn), DecisionReason?, ReviewedByStaffId?, ReviewedAt?;
- LateSubmission: worked out from the deadline setting; a warning, not an automatic rejection.

**`AttendanceExcuse`** (Attendance; holds the attendance consequence):

| Field | Notes |
|---|---|
| Id, StudentId | |
| FromDate, ToDate | One record per date or range. A school day is excused when it falls inside an Approved, unrevoked record. Weekends and holidays need no special handling: they have no attendance |
| ReasonCategory (MedicalCertificate 1; ClinicSentHome 2 pending O7; CommunicableExclusion 3 reserved for Phase 2) | |
| SupportingReferenceType, SupportingReferenceId, SupportingReferenceNumber | e.g. `SickLeaveCertificate` / id / `SLC-2026-0004`. **A reference, not a link to the file**: Attendance can never open the evidence |
| Status (Pending 1, Approved 2, Rejected 3, Revoked 4) | |
| CreatedAt, CreatedBy, CreatedByStaffId | |
| ApprovedAt?, ApprovedBy?, ApprovedByStaffId? | Who approves is **O6** |
| RevokedAt?, RevokedBy?, RevokedReason? | Revocation keeps the row |
| RowVersion | |

**Check constraints:** FromDate ≤ ToDate; status 1–4; revocation fields all set or all empty.

**Indexes:** (StudentId, FromDate, ToDate) filtered to Approved.

**Rules:**
1. The `StudentArrivalRecord` and the lesson records are **never changed** (D3.1). Lesson-level Excused works as today (D3.6). No school-day Excused status is added (D3.7).
2. **Reports** show "Absent (excused – medical)" wherever an absent day is covered (D3.2). The readers to update are listed in §2.15.
3. **Alerts.** `AttendanceAlertService`'s consecutive-absence streak skips covered days (D3.3). When an excuse is approved or revoked, the service re-syncs each covered student and day:
   - an existing alert that no longer qualifies becomes **Cleared**, with an event reading "Excused – medical certificate SLC-…" (new wording; today's Cleared text speaks of corrections);
   - a revoked excuse brings it back through the existing "records show the absences again" path (D3.4, D3.5).
4. **Overlaps.** Overlapping excuses are allowed. Revoking one leaves days still covered by another excused.

**O6 (who approves).** D3 gives the excuse its own approval status. The decision does not say who approves. Options:
- **(a)** Accepting the certificate in the clinic (`SickLeaveReview`) creates the excuse as **Approved**, with the clinic reviewer as approver.
- **(b)** Accepting the certificate creates a **Pending** excuse, which Attendance staff approve. This adds a step, but keeps the attendance decision with Attendance.
- **(c)** Like (b), but Student Affairs approves.

This needs an owner decision before Phase 1e.

**O7 (sent-home excuse).** Revision 1 excused the rest of a "sent home" day. That day has no certificate, so it has no supporting document. Options:
- **(a)** A ClinicSentHome excuse referencing the visit number, with no file;
- **(b)** no excuse; the day shows the early release only.

### 4.9 Files, break-glass and access logging

**`ClinicFile`:**
- Fields: Id, OwnerType (Prescription, HealthConsent, Certificate, InjuryPhoto, CarePlan, HealthDocument, Other), OwnerId, **StudentId? / ApplicationId?** (exactly one, O12), DocumentTypeId? (for health documents: a type flagged `IsHealthDocument`, O11); FileName, Extension, SizeBytes, StoredName, Sha256 (of the plaintext), **KeyVersion** (D14), Note?, UploadedAt/By, TransferredFromApplicationId?, TransferredAt?, TransferredBy? (O12), RemovedAt/By/Reason.
- **Check:** exactly one of `StudentId` and `ApplicationId` is set, as on `StudentDocuments` today. Both foreign keys use `NO ACTION`. No fake or temporary `StudentId` is ever used.
- Stored under `Storage:ClinicFiles`, never `wwwroot`. The stored name and the file encryption do not depend on the owner, so a transfer at enrolment never touches the file on disk (§6.6, O12).
- The field list is a proposal; its final shape is set in the Phase 1b authorisation.

**`HealthBreakGlassSession` (D13):**

| Field | Notes |
|---|---|
| Id (the **session identifier** carried by every log row) | |
| **ActorUserAccountId** (required), ActorAccountName, ActorDisplayName, ActorStaffId? | **The authenticated actor** (O15): taken from the signed-in account at the start of the session, never typed. `ActorDisplayName` comes from the account record |
| **ActorIsIndividual** (bool) | Snapshot of whether the account is a verified **individual** Super Admin account (O15). False for the shared account and for test accounts. A session with `false` is refused while `RealDataApproved` is true |
| ReasonAcknowledged (bool) | The user confirms the reason and that the access is logged. An acknowledgement, **not** identity |
| StudentId | The affected student. One session covers one student |
| Reason (at least 20 characters) | |
| StartedAt, ExpiresAt (30 minutes, a setting), EndedAt?, EndedBy? | |
| NotificationCreatedAt | The security notice (§6.2, O16) |
| ReviewStatus (Pending, Reviewed), ReviewedByStaffId?, ReviewedAt?, ReviewOutcome (Justified, Questioned, ReferredToDpo), ReviewNote? | Review capability (D13.5) |

Every view, print or download during a session writes a `SensitiveAccessLogs` row with `Action = BreakGlassView` (or Print or Download), the `BreakGlassSessionId`, the section and the student. "Records or sections accessed" and "actions performed" therefore come from the log. They are not repeated on the session row.

**Access log (D1):** `SensitiveAccessLogs` extended. Columns, indexes and logger behaviour are in §6.4.

---

## 5. Permissions and access matrix

### 5.1 `ClinicPermission` (numbers stored, never reused)

| Group | Permissions |
|---|---|
| Overview | OverviewView 1 (counts only, no names) |
| Board | BoardView 2 (names, class, status, location, minutes; **no complaint or clinical fields**) |
| Visits | VisitsLog 10 (check in, vitals, assessment, disposition, **send home** (D4), **confirm return** (D5)), VisitsView 11 (read clinical visit detail), VisitsCorrect 12 (change a closed visit, with a reason) |
| Profiles | ProfilesView 20 (also reads the Student Affairs emergency medical consent, purpose 4: D2), ProfilesManage 21, StaffNoticesManage 22 (approve sharing and wording: D8), ConsentsRecord 23 (purposes 6–7 only) |
| Medication | MedicationsAdminister 30, MedicationsAuthorize 31, MedicationsOverride 32, StandingOrdersManage 33, MedicationErrorsReport 34, MedicationErrorsReview 35 |
| Injuries | InjuriesReport 40 (includes linking an incident by reference: D7), InjuriesReview 41 |
| Sick leave | SickLeaveReceive 50 (intake only, no clinical view afterwards), SickLeaveReview 51 |
| Documents | HealthDocumentsOpen 55 (open clinic files, including application-owned ones (O12), and **existing Student Affairs files whose type is classified `IsHealthDocument` or not yet assessed** (D9, O11)); **HealthDocumentsAdmissionUpload 56** (proposed, revision 4.1: write-only upload of a health document for an admission application, O12) |
| Printing | EmergencyCardsPrint 60 |
| Reports | ReportsView 70, ReportsExport 71 (identifiable files; logged) |
| Oversight | AccessLogView 75 (access log, break-glass sessions, review: D1, D13) |
| Setup | SetupManage 80 (lists, areas, settings; **not** standing orders) |

**Admission upload permission (`HealthDocumentsAdmissionUpload` 56, proposed; not implemented):**
- **Who:** only admission staff the Super Admin grants it to by name. It is in **no role template**.
- **What it allows:** uploading a health document for an admission application into protected clinic storage, and nothing else. It is write-only.
- **What it never allows:** opening, previewing, downloading or listing clinic files, or reaching health profiles, conditions, notices, consents, visits or any other clinic record. What the uploader sees afterwards in admission lists comes from their Student Affairs permissions under O13 (metadata only).
- **Navigation:** it does not count as clinic access. The sidebar entry and `StaffAccessRule.HealthClinic` ignore it (the Phase 1a `ClinicAccess.AnyAsync` currently counts every clinic permission, so Phase 1b must exclude 56). It opens no `/clinic` page.
- **Not a substitute:** the general Student Affairs document-upload permission never authorises a write to clinic storage, and 56 alone gives no access to an application (§6.6).

**Removed in this revision:**
- `StaffPatients 90`: no staff patients (D11).
- `BreakGlass 95`: break-glass belongs to the Super Admin only and is not grantable (D13).

**Reserved:**
- `VaccinationsManage`, `ScreeningsManage` and `DiseaseCasesManage` stay reserved for Phase 2. Their numbers are assigned when that phase is approved.

**Scope:** WholeSchool only. **Staff page gate:** `StaffAccessRule.HealthClinic = 8`, which is already reserved. **Sign-in:** every clinic controller and service also requires `IsVerified` (§6.2).

**No Student Affairs permissions are granted to clinic templates (D4).** The clinic creates dismissal requests through an internal method under its own `VisitsLog` permission.

### 5.2 Role templates

Templates are definitions only. The Super Admin applies them to named staff or positions.

| Template | Permissions |
|---|---|
| **School Nurse** | 1, 2, 10, 11, 20, 21, 23, 30, 34, 40, 50, 51, 55, 60, 70 |
| **School Doctor** | Nurse + 12, 22, 31, 32, 33, 35, 41 |
| **Clinic Lead** | Doctor + 71, 75, 80 |
| **Principal (oversight)** | 1, 35 (review medication errors), 41 (review injuries), 70 (aggregate report pages only), 75 (if the owner grants it). **No break-glass** (D13) |
| **Registrar / Student Affairs desk** | 50 (certificate intake only) |
| **DPO** | 1, 75 |

`HealthDocumentsAdmissionUpload` (56) is in no template; it is granted individually (§5.1).

### 5.3 Access matrix

**Legend:**
- **V** view, **E** create or edit, **P** print, **X** export.
- **"notice"** means StaffNotice, StaffAction and the severity icon only.
- There is no delete column. **Nobody deletes:** records are voided or corrected with a reason.
- Every V, P and X on S2–S4 data writes an access-log row (§6.4).

| Data / action | Super Admin | Principal | Clinic Doctor | Nurse | Registrar | Teachers | Supervisors (floor) | Parents |
|---|---|---|---|---|---|---|---|---|
| Clinic permissions (grant / revoke) | **E** | — | — | — | — | — | — | — |
| Overview counts (S0) | V | V | V | V | — | — | — | — |
| Board: who is in the clinic, status (S2) | break-glass only | — | V | V | — | — | own floor: "in clinic" presence badge only | — |
| Visit clinical detail (S3) | **break-glass V P** | — | V E P | V E P | — | — | — | — |
| Health profile, conditions, ClinicalDetail (S3) | **break-glass V P** | — | V E P | V E P | — | — | — | — |
| StaffNotice and action (S1), **only with a valid in-scope consent (D8)** | V | V (students in reach) | V E (approve) | V E (draft) | — | **V notice (students in reach); newly visible icon, text reveal and print each logged; not shown if logging fails (O10, §6.3)** | **V notice (students in reach); newly visible icon, text reveal and print each logged; not shown if logging fails (O10, §6.3)** | — |
| Health consents 6–7: status and copy (S2/S3) | break-glass | — | V | V E | **— (D2)** | — | — | (later) |
| Emergency medical consent (purpose 4, Student Affairs-owned) | V (Student Affairs) | — | V (read, logged) | V (read, logged) | V if Student Affairs `ConsentsView` (unchanged) | — | — | — |
| Medication orders and MAR (S3) | break-glass | — | V E (authorize, override) | V E (administer) | — | — | — | — |
| Standing orders | — | — | V E | V | — | — | — | — |
| Medication error reports (S4) | break-glass | V (review), in-app notice | V E (review) | E (report), V own | — | — | — | — |
| Injury report (S3) | break-glass | V (review), P | V E P | V E P | — | — | — | — |
| Injury ↔ incident link (reference and date only, D7) | V | V | V E | V E | — | — | — | — |
| "Injury report linked" indicator on the incident page | V (incidents are Super Admin only today) | — | — | — | — | — | — | — |
| Sick-leave certificate | break-glass | — | V E (review) | V E (review) | **E (intake: dates, issuer, file); no view after saving** | — | — | — |
| Attendance excuse: approve (O6) | — | — | per O6 | per O6 | — | — | — | — |
| "Absent (excused – medical)" in attendance (S2) | V | V | V | V | V | V (own class) | V | — |
| Clinic files (student- or application-owned, O12) and existing Student Affairs health-type files (D9, O11): **content** | break-glass | — | V (55), logged | V (55), logged | **—** (no open, download or preview) | — | — | — |
| Upload a health document for an admission application (O12) | — | — | — | — | **E (upload only)** with `HealthDocumentsAdmissionUpload` (56) **and** admission access to the application; never open, preview, download or list clinic files | — | — | — |
| Health-type document **metadata** in Student Affairs lists: type, original file name, size, notes, received status (O13; C12 resolved) | V (Student Affairs lists, as today) | — | V (clinic record) | V (clinic record) | V with Student Affairs document or admission access, as today | — | — | — |
| Emergency card PDF | break-glass P | — | P | P | — | — | — | — |
| Daily register and reports (identifiable) | — | aggregates only | V P X | V P | — | — | — | — |
| Access log, break-glass review | V (own sessions) | V (if granted 75) | — | — | — | — | — | — |
| Clinic-created dismissal request (fixed reason, "Clinic" channel) | as Student Affairs today | — | V (own, via visit) | V (own, via visit) | Student Affairs holders: as today, approve or reject (D4) | — | — | — |

**Notes on specific roles:**
- **Parents:** no parent accounts exist (§2.9). Family visibility (`VisibleToFamily`, the guardian portal) is Phase 3 (HC-103).
- **Students:** the Student Portal shows nothing from the clinic in the MVP. It does show "Absent (excused – medical)" on the attendance page (§2.15).
- **Student Affairs** sees:
  - "Medical excuse accepted" (through attendance);
  - "Sent home by the school clinic" (dismissal request);
  - the metadata of health-type documents in its document and admission lists (O13): type, original file name, size, notes and received status, **never the file content**.
  It sees **no** health consent of any kind from purposes 6–8 (D2), and no diagnosis. A file name or note can still hint at a condition; the owner accepted this with O13 (§13). It never receives a content URL, a download or preview link, a storage path, a key or any other way to retrieve a health file (C12).
- **Admission staff** granted `HealthDocumentsAdmissionUpload` (56) can upload health documents for applications they can reach, and can never open them (O12).

---

## 6. Security and privacy design

### 6.1 Sensitivity classes

| Class | Content | Rules |
|---|---|---|
| S0 Operational | Counts, configured lists, clinic areas | Normal access control |
| S1 Staff notice | StaffNotice, StaffAction, severity icon, "in clinic" presence | Reach-limited; requires a valid in-scope consent (D8); newly visible icons (not automatic redraws), text reveals and prints logged; not shown if logging fails (O10); never in general exports |
| S2 Health-administrative | Visit times and status, consent status, sick-leave dates and acceptance, insurance, emergency contacts | Clinic permissions; logged when opened per student |
| S3 Clinical | Conditions, ClinicalDetail, vitals, assessments, medications, MAR, injuries | Clinic permissions; **every view logged**; encrypted free text; watermarked prints |
| S4 Highly sensitive | ID copies (vaccination refusal), injury photos, medication errors (D12), mental-health and child-protection referrals | S3 rules + narrower permissions + no export except by the clinic lead with a reason |

### 6.2 Authentication, Super Admin policy and break-glass (D13)

**`ClinicAccess`** wraps `IModuleAccess`:

1. **Sign-in required.** If `AccountOptions.RequireAuthentication` is false, or `ICurrentUser.IsVerified` is false, **every clinic request is refused** with the message "Health & Clinic requires sign-in". This covers the sign-in-off mode, anonymous "Working as", and a missing `Authentication:Enabled` (which defaults to off). There is no bypass when authentication is unavailable.
2. **No implicit Super Admin.** `ModuleAccess.HasAsync` returns true for the Super Admin. `ClinicAccess` overrides this for S2–S4. The Super Admin holds only:
   - the Permissions page;
   - Setup (lists and areas);
   - OverviewView;
   - AccessLogView for their own sessions;
   - break-glass.
3. **Service-level checks** on every method, not only in controllers. Hiding a link is never the guard.
4. **Test-only full access.** `TrustedModuleAccess`-style full access exists for service tests and is never registered in the application's DI. A test asserts that production DI resolves `ClinicAccess`.
5. **Feature flags.**
   - `HealthClinic:Enabled` (default **false**): the module is invisible and its routes return 404.
   - `HealthClinic:RealDataApproved` (default **false**): every clinic page and PDF carries the banner "Development / test data only: real medical records are not authorised". It is set only when the activation gates in §12.1 are closed.

**Break-glass session (D13):**
1. **Who:** only a verified Super Admin, on `/clinic/break-glass/{studentId}`. It is not grantable, and the principal does not have it.
2. **Form,** all required:
   - the reason (at least 20 characters);
   - an acknowledgement that the access is logged and reviewed.
   **The actor is never typed.** The session records the authenticated account's id and identity (O15). No name field exists, and password re-entry, if added later, is session hygiene only and never counts as personal identity.
3. **Session:** one student, time-limited (30 minutes, a setting), ended early by the user or by sign-out. It is not renewable without a new reason.
4. **During the session,** every page, print and download writes an access-log row with `Action = BreakGlassView/Print/Download`, the session id, the section and the student. A red banner names the signed-in account holder and the expiry time.
5. **Notification:** an in-app security notice goes to clinic lead and doctor grant holders (and DPO and `AccessLogView` holders). It reads: "Break-glass access to a student's health record at {time} by {account holder}". It never names the condition. THRYD has no email, SMS or push sender (§2.11), so out-of-band notification is O16.
6. **Review:** sessions appear as "Pending review" on the access-log page. An `AccessLogView` holder records the outcome: Justified, Questioned, or Referred to the DPO.
7. **Individual identity (O15, resolved: option B).**
   - **What every session records:** the **authenticated account**, never a typed name. That is `ActorUserAccountId`, the account name, the display name from the account record, and the staff id if linked (§4.9). It also keeps the D13 requirements: student, reason, times, session id, accessed records and actions (from the access log), notification and review.
   - **What the clinic requires from Accounts:**
     - one personal Super Admin account and credentials per person who may use break-glass;
     - `ICurrentUser` exposing the authenticated account id and whether the account is a verified **individual** account.
     How Accounts provides this (provisioning, marking accounts as individual, retiring the shared account for clinic use) is **a separate implementation with its own security review**. It is not designed or built here.
   - **What does not count:** password re-entry and a manually entered name under the shared account are **not** personal identity.
   - **Refusal rule:** while `RealDataApproved` is true, a session from an account that is not a verified individual account (`ActorIsIndividual = false`) is refused.
   - **Until then:** break-glass is **not suitable for real medical data** (gate G15). Development and isolated tests use the existing test arrangements, such as the sign-in-on test factories.


### 6.3 StaffNotice sharing (D8)

**Conditions.** A StaffNotice is visible to staff only when **all** of these hold:
- `ShareWithStaff` is set and approved by a StaffNoticesManage holder (doctor or clinic lead);
- there is a **valid HealthDataProcessing consent** (purpose 6), current, not revoked or superseded, and inside its validity dates;
- the consent's stored scope codes **explicitly include `StaffSafetyNotices`** (O4, §4.4). A consent without it, including any consent recorded before the code existed, never allows sharing.

Further rules:
- **No other basis.** There is no vital-interest exception, no consent bypass, and doctor approval is not a legal basis on its own.
- **When a condition fails,** the notice disappears from staff views and the clinic sees "Not shared: no valid consent".
- **The open legal question** on emergency-critical notices (Q-L3) stays open for legal and DPO review. Nothing in code anticipates its answer.

**Reach.** `IHealthNoticeService.ForStudentsAsync(studentIds)` works it out on the server. It returns notices only for students the viewer can already see in the list being shown:
- homeroom and co-teachers (`ClassTeachingAssignments`);
- the floor team of the class's floor (`FloorStaffAssignments` / `FloorStaffClass`);
- Student Records and Student Affairs grant holders, for their stage;
- subject teachers, but only once the timetable has teachers.

**Logging (D8.6; O10 resolved, option B, revision 4; automatic-refresh rule resolved by the owner, revision 4.1).** Every StaffNotice access event is a row in `SensitiveAccessLogs` (D1). There is no second log.

| Event | Logged when | `Action` | `Section` |
|---|---|---|---|
| **Icon shown** | The notice first becomes visible to an authorised viewer in a page or view interaction, or appears dynamically for the first time in that interaction. One row per student per notice | View | "Staff notice icon · {location}" |
| **Text revealed** | The viewer taps or clicks the icon. The server checks reach, consent and scope again, then returns the notice and action | View | "Staff notice text · {location}" |
| **Printed** | The user prints a notice, or the per-class alert list (for substitutes and trips) is generated. One row per student per notice included | Print | "Staff notice print · {location}" |

**Each row records:**
- the actor: the signed-in account and `ActorStaffId`;
- the student: `SubjectStudentId`;
- the notice: `RecordType = "HealthCondition"` and `RecordId` = the condition's id;
- the action type: `Action`, with the event named in `Section`;
- the time: `At`;
- the access context: `{location}` is the lesson register, Daily Attendance, class roster, floor class view, profile header or printed list; the IP address as today.

The existing `Action` values (D1) are enough: icon and text events are both `View`, and `Section` tells them apart. No new action value or schema change is needed.

**Rules (owner-approved specification, revision 4.1):**
1. **Log an event when:**
   - a notice first becomes visible to the user in a page or view interaction;
   - a notice appears dynamically that was not visible before in that interaction;
   - the user reveals the notice text;
   - the user prints a notice or the printable notice list.
2. **A new page load is a new interaction** and logs again. So do a navigation, a user-initiated reload, and a change of filter, class or date that re-renders the list.
3. **Do not log when:**
   - an automatic refresh only redraws an icon that was already visible in that interaction;
   - background processing creates, checks, re-evaluates or caches notices without displaying them;
   - a notice is hidden because valid consent, the `StaffSafetyNotices` scope or reach is missing (nothing is shown, so nothing is accessed).
4. **How "already visible" is known (implementation requirement).** Each page render gets a server-issued interaction id, bound to the signed-in account. The server keeps the set of (student, notice) pairs it has logged for that interaction, and automatic refreshes send the id. The client's claim is never trusted: only pairs the server itself logged count as already visible. If the server no longer holds the set (restart, expiry, an unknown id), the refresh is treated as a new interaction and logs again, so errors fall on the side of logging.
5. **Event types are distinct.** `Section` names the icon appearance, the text reveal or the print; `Action` is `View` for the first two and `Print` for prints.
6. **No clinical content in the log.** `Section`, `RecordType` and `Reason` never hold the notice text, a condition name, a diagnosis or a severity word. In-app notifications follow the same rule.
7. **Fail closed.** A notice is displayed, its text returned or a list printed only after its rows are saved. If saving fails, the affected notices are not shown: the list shows a neutral "Health notices unavailable" line in place of their icons, and the reveal or print is refused.
8. **No unrelated commits (O1).** Notice rows are written on read paths, after the page's data is loaded and while the request has no unsaved changes. The rows of one rendered view (or one refresh) are added together and saved once, not one round trip per student, through an additive method on the same logger or the clinic recorder. The existing logger methods stay unchanged, and the Phase 1a refusal when changes are pending still applies.
9. **Volume.** Busy lists write many rows. The D1 indexes (Module, SubjectStudentId, At) and (Module, At) cover investigation; log retention is O3 (G8).

### 6.4 Access logging (D1)

**`SensitiveAccessLogs`, extended:**

| Column | Type | Rule |
|---|---|---|
| (existing) Id, Module, RecordType, RecordId, Section, Actor, ActorStaffId, IpAddress, At | — | Unchanged |
| **Action** | tinyint, nullable | View 1, Print 2, Download 3, Export 4, Edit 5, BreakGlassView 6. Empty on legacy rows, which mean "View" (all 8 existing callers record views) |
| **SubjectStudentId** | int, nullable, **no FK** | A log row must never depend on, or block changes to, a student row |
| **Reason** | nvarchar(300), nullable | Break-glass and exports |
| **BreakGlassSessionId** | int, nullable, no FK | Links each row to its session |

- **Check:** `Action IS NULL OR Action BETWEEN 1 AND 6`.
- **New indexes:**
  - (Module, SubjectStudentId, At): "who opened this student's health record";
  - (BreakGlassSessionId), filtered `IS NOT NULL`: session review;
  - (Module, At) INCLUDE (Action, Actor): DPO date-range reporting.
  - The existing (Module, RecordType, RecordId, At) stays.
- **Logger:**
  - a new overload `RecordAsync(module, recordType, recordId, section, action, subjectStudentId, reason, breakGlassSessionId)`;
  - the existing four-argument signature is unchanged, so Student Affairs callers are untouched (D1.1);
  - the actor is the signed-in account plus `ActorStaffId`. During break-glass, the session row carries the real person (D1.4, D13).
- **Append-only:** no page, service or API edits or deletes log rows (D1.5, D1.6). This is true today: the only code touching the table is the logger.
- **No trigger:** a database trigger is **not approved** (O2). Protection is by application design and database permissions (G1).
- **No second system:** there is no separate health log (D1.8).

**Existing side effect (O1, documented; not fixed under D1).** `SensitiveAccessLogger.RecordAsync` calls `SaveChangesAsync` on the request's shared `SchoolDbContext` (`ErpFoundation.cs:285`). Any change still pending in that context is therefore saved with the log row. The eight existing callers are:

| Caller | Line | Context at the call |
|---|---|---|
| `ConsentService.StudentAsync` | 187 | Read path, queries `AsNoTracking` |
| `ConsentService.OpenAsync` | 395 | Read path, `AsNoTracking` |
| `DismissalService.GetAsync` | 134 | Read path, `AsNoTracking`. Masking changes an untracked object |
| `GuardianService` (guardian detail) | 204 | Read path, `AsNoTracking`; same masking pattern |
| `LegalEvidenceService.GetAsync` | 217 | Read path, `AsNoTracking` |
| `LegalEvidenceService.OpenAsync` | 450 | Read path, `AsNoTracking` |
| `StudentRecordService.EditFormAsync` | 264 | Read path (builds a form), `AsNoTracking` |
| `StudentRecordService.RevealAsync` | 326 | Read path, `AsNoTracking` |

In each caller the calling method itself leaves nothing pending. The side effect matters only if **an earlier step in the same request** left unsaved changes. Clinic writes would be the case to watch: logging inside a clinic write before its own save would commit part of the write early.

The clinic therefore avoids the problem **without changing the logger**:
- it logs only after its own `SaveChangesAsync`, or inside its own explicit transaction;
- it never calls the logger with unsaved clinic changes pending.

Changing the logger's behaviour (for example, a separate context) is a separate, tested change that needs its own authorisation.

**Who reads the log:** `AccessLogView` holders (DPO, clinic lead, the principal if granted) and the Super Admin for their own break-glass sessions. Filters: student, user, action, date, session. Export to the DPO register is logged as `Export`.

### 6.5 Encryption and key management (D14)

#### Part 1: the persistent Data Protection key ring (sign-in, anti-forgery, PTC tokens)

**Decision:** a persistent, protected key ring:
- outside the web root and outside `App_Data`;
- `SetApplicationName("THRYD")`;
- protected at rest by a certificate or a supported platform mechanism;
- backed up separately;
- existing keys preserved where possible.

**Today:** there is no `AddDataProtection` configuration, so keys live wherever ASP.NET Core's default puts them for that host.

**Current consumers:**
- sign-in cookies (`ConfigureApplicationCookie`, `Program.cs:128`);
- anti-forgery tokens (`Program.cs:302`);
- PTC protectors (`PtcOperationsService.cs:215` meeting keys; `PtcPortalService.cs:135–136` child and booking tokens, booking confirmations valid **60 days**; `PtcFeedbackService.cs:255` feedback links).

**Order of work.** No configuration is written until the hosting checks below are answered (O17):

| # | Check | Why it matters |
|---|---|---|
| H-1 | Does MonsterASP provide a **persistent writable folder outside the site root**, which survives redeployments? | Without one, keys are lost and everyone is signed out on restart or deploy |
| H-2 | Can a **certificate** be installed and read by the application's identity? | Protection at rest (Part 1) and key wrapping (Part 2) |
| H-3 | Can the key folder be **backed up and restored** independently? | Loss of the folder loses the keys |
| H-4 | Can the **current keys be found and copied**, from the default location on that host, into the new folder? | Copying avoids signing everyone out and invalidating PTC links |
| H-5 | Does the **deployment model** (publish from `main`, app pool identity and profile loading, possible multiple instances) change key persistence? | Determines whether today's keys are already ephemeral |

**Expected effects.** The switch-over, *if existing keys cannot be copied*, will:
- sign every user out once;
- fail forms that are open at that moment, once;
- invalidate issued PTC portal links, booking confirmations and feedback links.

PTC meeting keys are made per page and are not affected. Whether copying avoids these effects is **verified by a test**, first on a development machine and then on a staging copy, never first on production.

**Not done now:** no production configuration change, and no key rotation.

#### Part 2: the dedicated medical field and file encryption (AES-256-GCM)

**Decision:** a dedicated, versioned key, separate from the Data Protection key ring. Microsoft advises against Data Protection for indefinitely stored data. **The cookie key ring is never the medical key.**

| Item | Design |
|---|---|
| Algorithm | AES-256-GCM (`System.Security.Cryptography.AesGcm`), 96-bit **fresh random nonce per encryption**, 128-bit tag verified on every decryption: a failed tag is an error, never a silent empty value |
| Value format | `v{keyVersion}:` + base64(nonce ‖ ciphertext ‖ tag), with the **associated data** = table, column, row id. A value copied to another row or column fails to decrypt |
| Keys | One 256-bit data key per version. Each is stored **wrapped** (encrypted) by a certificate's public key, in a key folder outside the web root and outside `App_Data`. It is unwrapped in memory at start-up. **Never** stored raw in source, appsettings or the database (D14.3, D14.4) |
| Key versions | The active version encrypts. All retained versions decrypt. Each encrypted value and each `ClinicFile.KeyVersion` records its version |
| Rotation | Add a new version and make it active. A re-encryption job (resumable, batched, logged) rewrites old values with the new version. A version is retired only after a check shows that no value still uses it, and its wrapped copy is still kept in the backups |
| Files | The same key family. The file is encrypted in chunks (each chunk with its own nonce and tag, the chunk index in the associated data). `Sha256` is the plaintext hash, checked after decryption |
| Development | A **development-only key** generated on the developer machine, outside the repo, labelled `DEV`. Tests use an in-memory key per test run. The application **refuses to start** with a `DEV` key when `HealthClinic:RealDataApproved` is true (D14.1, D14.2) |
| Production | Not configured until H-1 to H-5 are answered and key custody, backup, recovery and rotation are approved (D14.6, D14.7; gates G1, G6) |
| Review | The format and code are unit-tested (round trip, tamper, wrong key, wrong associated data, rotation). Before real data, an **independent specialist review** is required (O18, gate G14; see below). Claude reviewing its own code does not count |
| Backups | Database backups contain ciphertext only. The wrapped keys, the certificate (with its private key) and the key folder are backed up separately under the DPO's custody. **Losing them loses the records** |

#### Independent cryptographic review (O18, resolved)

**Requirement:** before real medical data, the AES-256-GCM implementation and its procedures are reviewed by a **qualified application-security / cryptography reviewer who is independent of the implementer**. Claude reviewing code it generated **does not count** as independent review. Development and automated tests may proceed with development-only keys and isolated test data. Real medical data stays blocked until the review is completed and accepted (gate G14).

**Review scope:**

| # | Area |
|---|---|
| R1 | Key generation and protection (wrapping by certificate, storage outside the web root and `App_Data`, no raw keys in code, configuration or the database) |
| R2 | Nonce generation and uniqueness |
| R3 | Authentication-tag verification and failure handling |
| R4 | Associated authenticated data (table, column, row id; chunk index for files) |
| R5 | Key versioning and rotation |
| R6 | Re-encryption procedure (resumable, batched, logged; version retirement check) |
| R7 | Backup, recovery and key custody (including a tested restore) |
| R8 | Error handling and prevention of plaintext leakage (exceptions, logs, activity summaries, caches) |
| R9 | Encrypted file storage and integrity verification (chunking, SHA-256 of plaintext) |
| R10 | The development-key refusal when `RealDataApproved` is true |

**Review record** (kept in this section and updated as evidence arrives; nothing below has happened yet):

| Field | Value |
|---|---|
| Reviewer | **TBD** (not appointed) |
| Reviewer's qualification and independence | — |
| Code version reviewed | — (Phase 1a encryption code written, as reported; not yet reviewed) |
| Review dates | — |
| Evidence (report reference, location) | — |
| Findings (by R1–R10, with severity) | — |
| Remediation (finding → change → verified by) | — |
| Acceptance (accepted by, date) | — |
| Status | **Not started** |

**What is encrypted:** free text only (the 🔒 fields) and clinic files. Structured codes (category, severity, allergy class, status, dates) stay as plain values so rules and queries work. They are protected by access control and by database- and backup-level encryption, which is a hosting decision (G1).

### 6.6 Document storage (D9)

**Clinic storage:**
- `Storage:ClinicFiles` (default `App_Data/clinic-files`, outside `wwwroot`) through the `DiskTaskFileStore` pattern;
- generated stored names, encrypted content (Part 2), SHA-256, size and type limits (PDF, JPG, PNG, as for student documents).

**Served only by a controller action,** which:
- checks the permission for the owner type (`HealthDocumentsOpen` 55 or the owning permission);
- writes an access-log row (`Download`);
- sends `Content-Disposition: attachment`, `Cache-Control: no-store` and `X-Content-Type-Options: nosniff`;
- exposes no direct URL.

**New health uploads (D9-B).** Health-consent copies (D2), prescriptions, certificates, injury photos, and any new upload of a document type flagged `IsHealthDocument` (O11) go to clinic storage. This includes uploads made for an admission application (O12).

**Existing files (D9-C).** Existing files in the Student Affairs store, including those of types 6 and 8, are **not moved, copied, deleted, renamed or changed**. Their access route follows their type's classification (O11), never its id:
- **classified health (`IsHealthDocument` = yes):** opened only through the clinic path (55, logged); Student Affairs sees the metadata (O13);
- **not yet assessed:** protected. Not opened through Student Affairs; the clinic path (55, logged) only;
- **assessed as not health:** the Student Affairs path, as today.

Types 6 and 8 start as not assessed like every type, so their files are protected until the assessment decides their route.
- **Opening a file of a health or not-assessed type** needs `HealthDocumentsOpen` (55) and writes a clinic access-log row (`Section = "Student Affairs health document"`).
  - This requires a change to `StudentDocumentService.OpenAsync` (line 307), which today checks only Student Affairs `DocumentsView` and writes no log.
  - That method must refuse these types for Student Affairs users.
  - The clinic opens them through its own method, which reads the Student Affairs store.
- **Student Affairs sees the metadata, never the content (O13).** Its document and admission lists, checklist and completeness counts keep the metadata they show today. No open, download or preview link is rendered for these types.

**O11 resolved (option B): the `IsHealthDocument` flag.**
- **Authoritative.** `StudentDocumentTypes.IsHealthDocument` alone decides whether a type is a health document type. Code never relies on ids 6 and 8, on the display name, or on string matching. Renaming or deactivating a type does not change its classification, so a health document stays protected under any name.
- **What it does not do.** The flag grants no access to file contents. Opening an existing health document still needs `HealthDocumentsOpen` (55) through the clinic path, with a clinic access-log row. Seeing metadata (O13) never gives Student Affairs content access.
- **Default and backfill (implementation requirement):**
  - the column is added as nullable; existing rows stay NULL, meaning **"Not assessed"**;
  - the migration runs **no backfill** and does not change the seeded types' values. No type is classified by its id or its name;
  - each existing type, including types 6 and 8, is assessed explicitly (Yes or No) through the review process below. On live this happens only after the migration is separately approved and applied; this blueprint classifies nothing;
  - **until assessed, a type's content is protected (fail closed):** Student Affairs cannot open its files, the clinic can (55, logged), and new uploads of that type are refused with "This document type has not been classified yet". Its metadata is listed as today;
  - a **new type** starts as "Not assessed" and follows the same rule until it is classified. It cannot receive uploads until then, so every type in use carries an explicit classification;
  - test databases classify their synthetic types in the test fixture only.
- **Changing a classification** needs `SetupManage` and a reason, and is recorded in `ModuleActivities` with who and when (no file names). Student Affairs administrators keep editing names, descriptions and checklist flags, but not this flag. Before a flag is cleared, the page shows how many files it affects. Files already in clinic storage stay clinic-gated whatever the flag says.
- **Classification review process (implementation requirement):**
  1. The clinic Settings classification list shows every document type: name, description, checklist flags, active or not, its classification (Not assessed, Health, Not health), and the number of documents of that type. The number is a count only, with no names, worked out when the page is opened.
  2. A `SetupManage` holder records Yes or No for **one type at a time**, with a reason, after consulting Student Affairs. There is no bulk "classify all" action and no suggestion from the type's name.
  3. Each decision writes a `ModuleActivities` entry: type, old and new classification, reason, who and when, with no file names. The list shows this history.
  4. Clearing a flag (Health → Not health) first shows how many Student Affairs-store files it would open to Student Affairs, and needs a second confirmation.
  5. Every active type is assessed before health uploads are used. On live this waits for the separately approved migration.
  6. Tests: AT-11.1 to AT-11.5 (§10.1).

**O12 resolved (option B): health documents at admission belong to the application.**

*Ownership model.* A `ClinicFile` belongs to **exactly one** owner: a student (`StudentId`) or an admission application (`ApplicationId`). This mirrors `StudentDocument`, which already holds exactly one of the two (`Entities/StudentAffairs.cs:401–403`). No fake or temporary `StudentId` is used. Every other clinic record keeps a required `StudentId` (C13). The admission checklist row (status, received, original seen, note) stays a Student Affairs `StudentDocument` row with no file in the Student Affairs store; the link to the clinic file is held on the clinic side, so no Student Affairs table gains a clinic column (proposal, fixed in the Phase 1b authorisation).

*Lifecycle:*
1. **Upload at admission.** A document of a type classified `IsHealthDocument`, uploaded for an application, is stored encrypted in protected clinic storage (D14 Part 2), owned by the application. Only holders of the dedicated `HealthDocumentsAdmissionUpload` (56) permission can upload it (rules below). After saving, they see the metadata through their Student Affairs permissions (O13) and cannot open the file.
2. **Before enrolment,** the content opens only with `HealthDocumentsOpen` (55), logged with the clinic file's record type and id. `SubjectStudentId` stays empty, because no student exists yet.
3. **At enrolment,** ownership moves to the new student inside the existing enrolment transaction. `AdmissionService.EnrollAsync` (line 559) opens one transaction (line 589) and already moves the application's `StudentDocuments` to the student (lines 623–626). In the same transaction it calls an internal clinic method (proposed: `IClinicFileTransfer.MoveFromApplicationAsync(applicationId, studentId)`). The method joins the caller's transaction, as D4's `CreateFromClinicAsync` does, and no controller exposes it.
4. **What the move changes.** For rows still owned by that application only: `StudentId` is set, `ApplicationId` is cleared, and the move is recorded (`TransferredFromApplicationId`, `TransferredAt`, `TransferredBy`), with a `ModuleActivities` entry holding no file name or content.
5. **What it preserves:** the file's id, type, original file name, size, notes, stored name, SHA-256, key version, encrypted bytes, upload time and uploader, and every earlier access-log row. Nothing on disk moves. The stored name and the file encryption (the Phase 1a format binds a random file id and the chunk index, not the owner) do not depend on the owner, so nothing is re-encrypted.
6. **Failure.** If enrolment fails at any point, the transaction rolls back and the file stays with the application, unchanged. Since nothing on disk moves, a partial transfer cannot happen and no file is orphaned.
7. **Retries.** The move touches only rows still owned by the application. `EnrollAsync` already refuses an application that is no longer Approved or Offered, and checks the application row for concurrent changes. A retry after a rollback moves each file once; a repeat after success moves nothing. No file is ever copied, so nothing is duplicated.
8. **Student Affairs** gains no content access through the move: before and after, it sees metadata only (O13). Content access stays under clinic permissions and logging.
9. **Existing admission documents** are not moved or changed by this resolution, by this document or by the migration.

**Admission health upload permission (O12; owner decision, revision 4.1).** A dedicated, narrowly scoped permission, proposed as `HealthDocumentsAdmissionUpload` (56, §5.1). Not implemented.
- **Grant:** only to explicitly authorised admission staff, by name; in no role template.
- **Write-only:** it uploads, nothing more. No opening, previewing, downloading or listing of clinic files, and no access to profiles, conditions, notices, consents, visits or other clinic records.
- **Not implied by Student Affairs permissions:** the general document-upload permission never authorises a write to clinic storage. Without 56, a health upload is refused even for a full Student Affairs administrator.
- **The upload endpoint** is POST-only and outside the clinic navigation. In its service it checks, in order:
  1. verified sign-in and `HealthClinic:Enabled` (health uploads are unavailable while the module is off);
  2. permission 56;
  3. the user's existing admission access to that application;
  4. that the application exists and is still open (not Enrolled, Rejected or Withdrawn);
  5. that the document type is active and classified `IsHealthDocument` = yes. Not-assessed types are refused until classified; not-health types use the normal Student Affairs upload;
  6. the file limits (type and size, as for student documents).
- **Storage and owner:** the file enters protected clinic storage, encrypted, owned by exactly one of `ApplicationId` or `StudentId`: here the application.
- **Audit:** the upload writes a `ModuleActivities` entry (application number, document type, who, when; no file name or content), and the file row keeps the uploader and time. The transfer at enrolment is audited as in step 4.
- **Transfer and failure:** as in steps 3–7. The move runs inside the existing enrolment transaction; a failed enrolment leaves the file owned by the application; a retry never duplicates or corrupts a file.
- **No side effects:** Student Affairs gains no content access through the upload, the listing or the transfer.
- Tests: AT-12.1 to AT-12.9 (§10.1).

*Open dependency:* how long application-owned clinic files are kept when the application is rejected or withdrawn and never enrolled follows the retention decision (Q24, G12).

**O13 resolved (option B): metadata in Student Affairs lists, never content.**
- **Visible to Student Affairs** for health types, in its document and admission lists: the document type, original file name, file size, notes and description, received status, and the other metadata its list models already carry. `DocumentLine` also has status, original seen, document number, expiry date, status note, and uploaded at and by. `AdmissionDocumentLine` also has status, has-file and original seen. Today's lists do not show the size; it is stored and may be shown.
- **Never visible or reachable: the file content.** No open, download or preview link is rendered for a health type. `StudentDocumentService.OpenAsync` refuses health types and not-assessed types for Student Affairs. Existing files of health and not-assessed types open only through the clinic path (55, logged). No Student Affairs view model or page carries a content URL, a download or preview link, a storage path, a key, or any other way to retrieve the content (C12).
- **New clinic-stored uploads** appear in Student Affairs lists through a metadata-only projection. Student Affairs view models never carry a file-content URL, a storage path, a stored name, a hash, a key version, encrypted bytes, or a clinic file id that could reach content outside the clinic controller.
- **Clinic access logging** applies, unchanged, to every content access.
- Revision 2's proposal to hide the file name, size and notes is withdrawn by this decision. The remaining exposure is recorded in §13.

**Residual risk.** Existing files in the Student Affairs store whose type is classified as health (types 6 and 8 if the assessment classifies them so) are not encrypted and stay where they are (D9 forbids moving them). Their protection is access control only, until a later, separately approved decision. With O13 = B, Student Affairs list viewers also see these files' names, sizes and notes, which can reveal health information; the owner accepted this exposure (§13).

**Backups.** Uploaded files are not in `.bak` files. Clinic files and the key folder join the copy procedure in `CLAUDE.md` under the same encryption rule.

### 6.7 Printing and watermarking (HC-94)

**Every clinic PDF** (emergency card, daily register, injury report, reports) carries:
- a diagonal, semi-transparent foreground watermark: "CONFIDENTIAL · {user} · {local date and time} · {reference}";
- a footer: "Printed by {user} on {time}. Ref {ref}. Health record: handle under the school's health-records policy";
- the development banner while `RealDataApproved` is false.

Every generation writes a `Print` access-log row.

**Exports:**
- Only clinic reports export identifiable data, with ReportsExport, and with the same notice in a header row.
- **General exports never include clinic data:** the Student Register PDF, student lists, and Student Affairs reports and Excel exports. A regression test checks this.
- **In-app notices** carry no clinical content ("Medication error reported: open the clinic").

### 6.8 Response hardening

- **Headers:** every clinic response carries `Cache-Control: no-store`, `Pragma: no-cache` and `X-Robots-Tag: noindex`, as `BehaviourController` does.
- **Requests:** anti-forgery on every POST, and the existing rate limiter on export and download endpoints.
- **No clinical data** in logs, exception messages or `ModuleActivities` summaries.

### 6.9 Retention and deletion (HC-93)

- **No hard delete.** Records are voided or corrected with a reason. Students who leave keep their records.
- **Retention period:** a setting per category, decided by the school (Q24, G12). After it, records are archived and then anonymised (a Phase 2 job). They are never deleted outright.
- **Access-log retention** (O3) is part of the same decision.
- **Erasure requests** under PDPL go to the DPO (Q-L6).

---

## 7. Integration workflows and boundaries

### 7.0 Integration boundaries

| Boundary | Clinic may | Clinic may not | Change needed in the other module |
|---|---|---|---|
| **Student Affairs: dismissals (D4)** | Create a `DismissalRequest` (Requested, channel Clinic, fixed reason) through `IDismissalService.CreateFromClinicAsync`, inside the clinic transaction; read its status for linked visits | Approve, reject, release or cancel; put clinical text in it; hold Student Affairs dismissal permissions | New internal method; Clinic chip on the board (the channel already exists) |
| **Student Affairs: consents (D2)** | Record purposes 6–7; read purpose 4 | Record or change purposes 1–5; show 6–8 to Student Affairs | Student Affairs purpose list limited to 1–5; `RecordAsync` and `OpenAsync` refuse 6–8 |
| **Student Affairs: documents (D9, O11, O13)** | Open existing health-type files (permission 55, logged); set the `IsHealthDocument` classification (`SetupManage`, with a reason) | Move, copy, delete, rename or modify existing files; let Student Affairs open them; classify a type by its id or name | `StudentDocumentTypes.IsHealthDocument` (nullable, no backfill); `StudentDocumentService.OpenAsync` refuses health and not-assessed types for Student Affairs; lists keep their metadata, with no content link (O13) |
| **Student Affairs: admissions (O12)** | Hold health files for an application in clinic storage; move them to the new student inside `EnrollAsync`'s transaction through an internal method | Change the application or its `StudentDocuments`; open its own transaction during enrolment; give the admission desk content access | Admission uploads of health types write to clinic storage, only with the dedicated `HealthDocumentsAdmissionUpload` (56) permission plus admission access to the application (the general document-upload permission is never enough); `AdmissionService.EnrollAsync` calls the clinic transfer method inside its existing transaction |
| **Student Affairs: guardians** | Read emergency contacts, pickup rules and guardianship flags | Edit guardians | None |
| **Attendance (D3)** | Ask Attendance to create, or revoke, an excuse referencing a certificate | Change arrival or lesson records; open attendance correction screens | New `AttendanceExcuse` + service; alert streak skips approved excused days; report labels |
| **Floor Audit (D5)** | Confirm the return of a movement linked to its visit (server time, clinic permission) | Create, void or edit movements; record exits; hold Floor Audit roles | New method `ConfirmReturnFromClinicAsync` |
| **Floor Monitoring (D6)** | Read today's exit counts with destination Clinic | Anything else | **None** |
| **Incidents (D7)** | Check a reference exists and lists the student; store the link | Read incident content; create incidents | Read-only "injury report linked" indicator on the incident page |
| **Inventory (D10)** | Later: read stock and expiry through an authorised integration | Keep its own stock | Phase 2 |
| **Accounts (D13)** | Use the existing sign-in; require `IsVerified` | Change account provisioning or sign-in; create accounts | Individual Super Admin accounts (O15): **separate implementation and security review**, not part of the clinic phases (gate G15) |

### A. Student sent from class to the clinic (D6: no Floor Monitoring change)

**Today two separate records exist:**
1. Floor Audit Student Access: `IStudentMovementService.RecordAsync` creates a per-student `StudentMovement` whose `ToAreaId` is a facility area.
2. Floor Monitoring: `FloorMonitoringService.AddExitAsync` creates a `FloorLessonExit` with `Destination = Clinic` and a **count**.

**MVP, with no change to either module:**
1. **Setup:** Settings → "Clinic areas" lists one or more `FloorArea` ids of `FacilityType.NurseRoom` (HC-07).
2. **On the way** (a board column) lists today's open `StudentMovements` (`ReturnAt` and `VoidedAt` empty) whose `ToAreaId` is a clinic area and that have no linked visit. Each shows the student, the class they left, the exit time and the minutes elapsed.
3. **Not arrived:** when the elapsed time is over `IStudentMovementService.OverdueMinutesAsync()` (the existing setting), the row is highlighted and an overview count is added (HC-46).
4. **Unidentified exits** is an indicator built from today's non-voided `FloorLessonExits` with `Destination = Clinic`. It reads, for example, "G4B, period 3, 10:05: 3 students sent; 1 visit linked to this exit". Every number is a count. **It never names or guesses students** (D6).
5. Per-student identification on Floor Monitoring exits is **Phase 2 and needs separate approval** (D6).

### B. Check-in ("Currently in Clinic")

1. **Find the student.** The nurse opens `/clinic/board` on a tablet and either taps an **On the way** card or searches by name, list number or class for a walk-in.
2. **`ClinicVisitService.CheckInAsync(studentId, source, movementId?, exitId?, complaintCode, complaintText)`:**
   - checks there is no other open visit (unique index);
   - takes the number `CV-yyyy-nnnn`;
   - sets Status InClinic and ArrivedAt;
   - links the movement or exit;
   - writes `ModuleActivity` "Checked in" (no complaint text).
3. **The board** shows time in, elapsed minutes, location and alert chips. Clinic users see condition names.
4. **Opening the visit** logs a `View` row with `SubjectStudentId`.
5. **Treatment:** vitals, assessment and treatment are added as encrypted fields. Medication goes **only** through the MAR flow (§4.6).

### C. Return to class (D5)

1. **Disposition.** ReturnedToClass (or Rested, then ReturnedToClass) sets LeftAt and Status Closed, and locks the visit.
2. **Floor movement.** If the visit has a linked open `StudentMovement`, the screen shows **"Confirm that {student} has returned to class"**. Confirming is an explicit action; nothing happens otherwise. It calls `IStudentMovementService.ConfirmReturnFromClinicAsync(movementId, visitId)`, which:
   - requires `VisitsLog` through `ClinicAccess`. **No Floor Audit role** is needed or granted;
   - requires that the movement is linked to that visit, is open and is not voided;
   - sets `ReturnAt` to the **server time of the confirmation**, `ReturnedByStaffId` and `ReturnedBy` to the acting staff member;
   - writes the existing Floor Audit log line ("returned from {area} at {time}"), plus a `ClinicVisitEvent` "Return confirmed on movement #…";
   - copies `ReturnConfirmedAt` and `ReturnConfirmedByStaffId` to the visit.
3. **No automatic closing.** Closing a visit never closes the movement (D5.6). If the clinic does not confirm, the floor team closes the movement as today, and the movement keeps its documented rule that a return is never filled in automatically (D5.7).
4. **Attendance:** nothing is written. The lesson register stops showing "In clinic" (§E).

### D. Student sent home (D4: A + ii)

1. **What the clinic records first.** Disposition **SentHome** needs:
   - the guardian notification fields (who, channel, time, outcome);
   - **who will collect the student**. `CreateAsync`'s existing validation requires either a registered guardian without a pickup restriction, or a named person and relation (`DismissalService.cs:192–202`). The clinic must therefore get this during the call to the guardian. Otherwise the request cannot be created, and the visit stays InClinic with "Pickup not arranged" (O8).
2. **One transaction.** `ClinicVisitService.SendHomeAsync` opens a transaction and:
   - calls the new **internal** `IDismissalService.CreateFromClinicAsync(...)`, which joins the caller's transaction (today `CreateAsync` opens its own, `DismissalService.cs:209`) and reuses all of `CreateAsync`'s validation;
   - creates the request with Kind EarlyDismissal, **Channel Clinic**, Date today, RequestedTime now, RequestedByGuardianId the notified guardian, and **Reason "Sent home by the school clinic"**. No complaint and no diagnosis (§2.4);
   - sets **Status Requested**, which is never approved automatically (D4);
   - sets `ClinicVisit.DismissalRequestId` and moves the visit to **AwaitingPickup**;
   - commits all of this together or nothing.
3. **Authority.** The internal method is called only by `ClinicVisitService` under the clinic's `VisitsLog`. It is not exposed through any controller. Nurses receive **no** Student Affairs dismissal permission (D4).
4. **Student Affairs decides.** The request appears on `/student-affairs/dismissals` with the existing Clinic channel label. `DismissalsApprove` holders approve or reject it as today.
5. **The gate releases.** The existing `ReleaseAsync` enforces the identity check and pickup restrictions.
   - **Released:** the visit closes with LeftAt = ReleasedAt.
   - **Rejected or Cancelled:** the visit returns to InClinic or Observation, with a board warning.
6. **Attendance:** lessons after the release show "Left early (clinic)". Whether the rest of that day is excused is O7.

### E. Attendance while the student is in the clinic

1. **Badge.** The lesson register shows a neutral **"In clinic since 10:12"** badge, from an open visit, or **"On the way to the clinic"**, from an open movement to a clinic area. There is no complaint text. The badge is S1 presence, not a StaffNotice.
2. **Marking.** If the teacher marks the student, the existing lesson-level **Excused** status (4) is suggested with the note "At the clinic" (D3.6). The school-day record stays Present.
3. **Alerts.** An `AbsentFromSession` alert for a lesson that overlaps a clinic visit is **Cleared** automatically ("At the clinic"), using the existing Cleared status. This is a lesson-level rule. It does not involve `AttendanceExcuse`, which covers school days.
4. **History.** After the visit, the lesson keeps a "Was at the clinic 10:12–10:40" badge for that date.

### F. Sick-leave certificate → attendance excuse (D3)

1. **Intake.** The registrar (`SickLeaveReceive`, at the Student Affairs desk) or the clinic records the dates, issuer type and name, number and the scanned file. The file goes to clinic storage. After saving, the registrar sees only "Received".
2. **Review** (`SickLeaveReview`).
   - THRYD shows whether the issuer type is in the **accepted issuers** setting and whether the certificate arrived within the **deadline** setting. These are warnings, not automatic rejection (Q18).
   - The reviewer accepts the certificate, or rejects it with a reason.
3. **On acceptance,** the clinic asks Attendance to create one `AttendanceExcuse`:
   - FromDate–ToDate from the certificate;
   - ReasonCategory MedicalCertificate;
   - supporting reference `SickLeaveCertificate` / id / number.
   Its status follows O6: Approved straight away, or Pending until Attendance (or Student Affairs) approves.
4. **Once approved:**
   - `AttendanceAlertService` re-syncs each covered student and day, so streaks skip the excused days;
   - affected consecutive-absence alerts become **Cleared**, with the event "Excused – medical certificate SLC-…";
   - attendance, Student Affairs and Student Portal pages show "Absent (excused – medical)";
   - **arrival records are untouched**.
5. **Reversal.** A later rejection, withdrawal or revocation (with a reason) sets the excuse to Revoked. A re-sync restores the absence calculation, and alerts reopen through the existing path (D3.5).
6. **Missed assessments.** THRYD has no assessments module, so "mark for retake" stays a recorded gap (HC-82).

### G. Injury linked to an existing incident (D7)

1. **The report.** The nurse creates an `InjuryReport` from the visit: location from `FloorArea`, mechanism, body parts, witnesses, photos.
2. **The link.** If another student's conduct was involved, the nurse enters the reference `INC-yyyy-nnnn`, which comes from the discipline team. `InjuryService.LinkIncidentAsync(injuryId, reference)` checks:
   - the clinic permission (`InjuriesReport`);
   - that the incident exists (drafts excluded);
   - that the injured student is an `IncidentStudent` on that incident, in any role. **Whether any role is enough** is noted under O9.
3. **On success** it stores `IncidentId`, `IncidentLinkedAt` and `IncidentLinkedByStaffId`. The clinic shows **reference and date only**.
4. **On failure** it shows one message whatever the cause ("This reference cannot be linked to this student"), so the check does not reveal whether the incident exists, or who is on it, beyond what the clinic user already knows (O9).
5. **The incident page** (Behaviour, Super Admin only today) shows a read-only line, "Injury report INJ-… linked (clinic)". No clinical detail, and no link into the clinic.
6. **What is never done:** copying incident content into the clinic, copying injury facts into the incident, giving clinic users incident access, or letting the clinic create incidents.
7. **The PDF.** The injury report is printed, signed and stored: watermarked, with the print logged.

### H. Teacher receives a restricted alert (D8)

1. **Sharing.** The nurse records a condition with StaffNotice, StaffAction and Severity, and ticks **Share with staff**. The doctor or clinic lead approves (StaffNoticesManage).
2. **Visibility.** The notice becomes visible only while a valid purpose-6 consent covering staff notices exists (§6.3).
3. **Where it appears.** Wherever an authorised staff member sees the student in an existing list, a `_HealthNotice` partial shows a neutral icon labelled "Health notice". Every icon that becomes visible writes an access-log row; an automatic refresh logs only notices that were not visible before (O10, §6.3). The lists are:
   - the lesson register;
   - the Daily Attendance checklist;
   - the class roster;
   - Floor Management class views;
   - the student profile header.
4. **Revealing the notice.** Tapping it fetches the notice and action from the server: reach and consent are checked again, and a log row is written (O10). The teacher never sees a condition name, diagnosis, history, medication or document.
5. **Printing.** A printable per-class alert list is available to the class's reach, and each print is logged.
6. **No clinic pages.** Teachers have no clinic grant, so `/clinic/*` returns 403.

---

## 8. UI and navigation blueprint

**Sidebar:**
- "School Administration → Health & Clinic" gets the route `/clinic`, replacing the muted entry.
- It is shown only when `HealthClinic:Enabled` is set **and** the user is verified **and** holds a clinic permission other than the admission upload permission 56.
- The staff navigation adds it through `StaffAccessSummary.HealthClinic` (rule 8).
- The sidebar count is the number of students in the clinic now (BoardView only).

**Module tabs** (`Views/HealthClinic/_Nav.cshtml`, the same pattern as `Views/StudentAffairs/_Nav.cshtml`):
- Overview · Board · Visits · Students · Medications · Injuries · Sick leave
- after a divider: Reports · Settings · Permissions · Access log

| Page | Route | Content | Design pieces (existing) |
|---|---|---|---|
| Overview | `/clinic` | KPIs: in clinic now, on the way / not arrived, visits today, sent home today (awaiting Student Affairs approval / released), doses due now / missed, open medication errors, certificates to review, consents missing; recent activity | `page-head`, `kpis`/`kpi`, `summary-tiles`, `hub` cards |
| Board | `/clinic/board` | Columns **On the way · In clinic · Observation/Isolation · Waiting for pickup**; "Unidentified exits" strip (counts only, D6); auto-refresh by polling, like `ptc-live.js`; large tap targets; tablet 768–1024 px | `card`, board columns |
| New visit | `/clinic/visits/new` (also a modal from the board) | Search first; photo + class + alert chips; complaint list | form fieldsets (Student Affairs redesign rules) |
| Visit detail | `/clinic/visits/{id}` | Identity banner, vitals, assessment, actions, MAR lines, disposition, guardian notification, **"Confirm return to class"** (D5), **"Send home"** with pickup person (D4), links (movement, dismissal status, injury), timeline | `card`, timeline |
| Visits log | `/clinic/visits` | Filters: date range, class, complaint, disposition, status; paged table | `table`, `_Pager` pattern |
| Students | `/clinic/students` | Search; filter by severity, active alerts, missing or expired consent. Condition names shown (clinic-only page, ProfilesView). Opening the list logs a `View` row | `table`, `segmented` |
| Student health record | `/clinic/students/{id}` (+ `/conditions`, `/consents`, `/medications`, `/visits`, `/injuries`, `/sick-leave`, `/documents`, `/access`) | Tabbed record; each tab opened is logged. `/consents` shows purposes 6–7 (clinic) and purpose 4 (read-only, from Student Affairs). `/documents` lists clinic files (including those moved from the application, O12) and existing health-type files (D9, O11). Break-glass banner when applicable | student-profile tab look (`sp-*`), clinic colours from tokens only |
| Medications due | `/clinic/medications` | Today's round: due now, overdue, given; one-tap MAR with the six-rights confirmation | `table`, `segmented` |
| Orders and standing orders | `/clinic/medications/orders`, `/clinic/standing-orders` | Orders by status; standing orders (doctor only) | forms |
| Medication errors | `/clinic/medication-errors` | List and detail: error time and reported time, response, follow-up, review (D12) | — |
| Injuries | `/clinic/injuries`, `/clinic/injuries/{id}` | List by date, type and location; report form; **incident reference** field (D7); PDF | — |
| Sick leave | `/clinic/sick-leave` (+ an intake form reachable from Student Affairs with permission 50) | Queue: Received → reviewed; on acceptance, the excuse and its status (O6) | — |
| Reports | `/clinic/reports` | Daily register PDF, visits by class and complaint, sent home, average time in clinic | `_Download` pattern |
| Settings | `/clinic/settings` | Clinic areas, complaint list, accepted issuers, deadline, emergency numbers, retention periods, break-glass duration, health document classification (`IsHealthDocument`, O11: not-assessed types listed first, explicit Yes or No, reason, changes recorded) | `#setup` checklist pattern |
| Permissions | `/clinic/permissions` | Shared module permissions page (`ModuleGrantService`) with the clinic catalogue and templates | existing page |
| Access log | `/clinic/access-log` | Filter by student, user, action, date, session; **break-glass sessions pending review** with the review form (D13); export for the DPO (logged) | `table` |
| Break-glass | `/clinic/break-glass/{studentId}` | Reason and acknowledgement; the actor is the authenticated account (O15). Then a time-limited view with a red banner naming the account holder. Refused for a non-individual account while `RealDataApproved` is true | `notice` |

**Changes outside `/clinic`:**

| Module | Change |
|---|---|
| Student Affairs consents | Purposes 1–5 only (D2) |
| Student Affairs documents and admission | Health types keep their list metadata (O13) with no open, download or preview link; new health uploads go to clinic storage (O11); at admission, only holders of `HealthDocumentsAdmissionUpload` (56) are offered the health upload (O12); enrolment moves application-owned clinic files (O12) |
| Student Affairs dismissals | Clinic requests visible as today, through the existing Clinic channel (D4) |
| Attendance pages and Student Portal attendance | "Absent (excused – medical)" (D3) |
| Lesson register, roster, floor class views, profile header | `_HealthNotice` icon and the "In clinic" badge |
| Incident page | "Injury report linked" line (D7) |

**Design rules:**
- **Student profile:** no Medical tab is added. Clinical data never sits in an area governed by Student Records grants.
- **CSS:** `health-clinic.css` with an `hc-` prefix following the `saf-` composition rules, built only on `thryd-system.css` tokens. No new visual style. Test-locked hooks elsewhere are untouched.
- **Accessibility:** status is never shown by colour alone; severity icons carry text; tap targets are at least 44 px on the board and the medication round.
- **Responsive:** the board, check-in and medication round are designed for tablets first. Lists collapse to cards below 640 px.

---

## 9. Migration strategy

**Status (revision 4.1, as reported; not verified by this document):**

| Migration | In source | Isolated test database | Live database |
|---|---|---|---|
| `20261213205931_HealthClinicPhase1aFoundation` (Phase 1a) | Exists, with the model snapshot update and idempotent review scripts in `docs/erp/sql/` | Applied by the test fixture to `SchoolManagementDb_TestsErp` only | **Not applied.** Prohibited without the owner's separate, explicit approval after a rehearsal |
| Phase 1b migration (proposed; its name is set in the 1b authorisation) | **Does not exist.** Generated only under the Phase 1b implementation authorisation | Only through the test fixture, once authorised | **Not applied.** Prohibited without separate, explicit approval |
| Phases 1c–1e | Do not exist | — | — |

**Rules:**
- Each phase adds its own migration in source; a later phase does not edit an earlier phase's migration.
- Migrations are applied only to isolated test databases (`THRYD_TEST_DB`) and, for rehearsal, restored copies. Never to live without approval.
- **The owner's direction of a single reviewed migration for live** still stands. Whether the phase migrations are consolidated into one `HealthClinicFoundation` before the live rehearsal, or rehearsed and applied in sequence, is decided with the live-migration approval (§11). Live gets nothing without that approval.

**Complete MVP schema, across the phase migrations.** Already in the Phase 1a migration (as reported): `HealthBreakGlassSessions` and the `GuardianConsents` and `SensitiveAccessLogs` changes. Proposed for Phase 1b: `StudentHealthProfiles`, `HealthConditions`, `HealthRecordChanges`, `ClinicFiles` (with the owner rule) and `StudentDocumentTypes.IsHealthDocument`. The rest belongs to Phases 1c–1e.

1. **New tables:**
   - StudentHealthProfiles, HealthConditions, HealthRecordChanges;
   - ClinicVisits, ClinicVitalSigns, ClinicVisitEvents;
   - MedicationAuthorizations, StandingOrders, MedicationAdministrations, MedicationErrorReports;
   - InjuryReports, InjuryWitnesses;
   - SickLeaveCertificates, ClinicFiles, HealthBreakGlassSessions;
   - **AttendanceExcuses** (Attendance-owned, D3).
   - **No staff columns** (D11).
   - **`ClinicFiles` owner (O12):** `StudentId` and `ApplicationId` both nullable, with a check that exactly one is set; foreign keys to `Students` and `AdmissionApplications` with `NO ACTION`.
2. **Shared tables, additive only:**
   - **`GuardianConsents` (D2):**
     - drop and re-create `CK_GuardianConsents_Purpose` as `[Purpose] BETWEEN 1 AND 8`, with 8 reserved and refused by the service until Phase 2;
     - add optional `ValidFrom` (date), `ValidUntil` (date) and `Scope` (nvarchar(300), canonical scope codes, O4) with `CK_GuardianConsents_Scope` and `CK_GuardianConsents_ScopePurpose` (§4.4);
     - add `CK_GuardianConsents_Validity` (`ValidUntil IS NULL OR ValidFrom IS NULL OR ValidFrom <= ValidUntil`);
     - `IX_GuardianConsents_OneCurrent` is **unchanged**.
   - **`SensitiveAccessLogs` (D1):** optional `Action`, `SubjectStudentId`, `Reason`, `BreakGlassSessionId`; `CK_SensitiveAccessLogs_Action`; the three indexes in §6.4. **No trigger** (O2).
   - **`StudentDocumentTypes` (O11 = b):** a new nullable `IsHealthDocument` (bit). Existing rows stay NULL ("Not assessed"). The migration runs **no backfill** and does not change the seeded types; classification is an explicit, recorded action after the migration is applied (§6.6).
3. **No change** to `StudentDocuments` and `AdmissionApplications` (O12: the link is held by `ClinicFiles`), `DismissalRequests` (D4), `StudentMovements` (D5), `FloorLessonExits` (D6), `Incidents` (D7), `StudentArrivalRecords` or `SessionAttendanceRecords` (D3). Links are foreign keys held by clinic tables, with `NO ACTION`.
4. **Existing data:** no row is changed, moved or deleted. Existing consents, access-log rows and documents keep empty values in the new columns (D2.1, D1.2, D9). **No data migration** runs against production.
5. **No seed data except labels:** the complaint list and enums. No standing orders, medications, vaccines or conditions are seeded.
6. **Down:**
   - drops only the new tables and columns;
   - re-creates `CK_GuardianConsents_Purpose` as 1–5 **only if** no row has a purpose above 5; otherwise it stops with a message;
   - refuses if `SensitiveAccessLogs` holds any row with the new columns filled. Audit evidence is never dropped silently;
   - refuses if any `StudentDocumentTypes.IsHealthDocument` is set or any `ClinicFiles` row exists (O11, O12);
   - each phase's Down guards its own data. As reported, the Phase 1a Down refuses (error 50001, nothing dropped) if any Phase 1a data exists.
7. **Scripts:** review with `dotnet ef migrations script … --idempotent`. Custom SQL naming new columns is wrapped in `EXEC(N'…')`. Review scripts are stored in `docs/erp/sql/` (Phase 1a, as reported: `HealthClinicPhase1aFoundation_Up_idempotent.sql` and `HealthClinicPhase1aFoundation_Down_idempotent.sql`).
8. **Rehearsal,** as for StudentAffairsP1Compliance:
   - a copy-only backup with checksum, verified;
   - a restore to `SchoolManagementDb_Rehearsal_HealthClinicFoundation`;
   - one app start with the flag;
   - an added-only schema diff, and row-count and checksum comparisons (only `__EFMigrationsHistory` changes);
   - synthetic workflow checks on the copy;
   - the rollback rehearsed on a second copy;
   - the full test suite.
9. **Live:** only with the owner's explicit approval after the rehearsal. Empty tables do **not** authorise real data.
10. **Hosting (O19).** `ERP_EXPANSION_PLAN.md` D5 records that a MonsterASP publish from `main` runs migrations. Before the clinic migration reaches `main`, the owner must confirm how the hosted database is migrated, so it is never migrated as a side effect of a publish.
11. **Phases 2 and 3:** each has its own migration, rehearsed the same way.

---

## 10. Testing strategy

All data tests run on isolated databases (`THRYD_TEST_DB=SchoolManagementDb_TestsErp`, `DbFixture`) with **synthetic** students, guardians and staff created by the fixture. **Nothing touches live.** The full suite must stay green. **Reported Phase 1a result: 1,038 tests passed, 0 failed** (Phase 1a completion report, 13 Dec 2026; 994 before Phase 1a). The figure was not re-run for this documentation revision, and **no existing assertion is weakened**: D2 is designed so that `StudentAffairsComplianceTests.cs:475` still holds unchanged.

| Kind | Examples |
|---|---|
| **Unit** | Visit status transitions; `MedicationSafety` rules 1–7; consent validity (dates, revoked, superseded); **scope codes (O4)**: canonical form, several codes, duplicates and unknown codes refused, empty scope grants nothing, a newly defined code not implied for existing consents, `StaffSafetyNotices` required for sharing, `EmergencyCard` for card health content, `ClinicRecords` for clinical fields; sick-leave warnings; vital-sign ranges; serial formats; watermark text; **AES-GCM**: round trip, fresh nonce per call, tamper and wrong-tag rejection, wrong key, wrong associated data, version selection, rotation and re-encryption, the `DEV`-key refusal when `RealDataApproved` is true; excuse coverage over ranges and overlaps |
| **Integration** | Check-in blocks a second open visit; MAR append-only; standing-order dose refused without consent; allergy conflict needs an override; **ciphertext at rest** (a raw SQL read shows no plaintext); files encrypted on disk outside `wwwroot`; **D1**: the new logger overload writes action, student and session, and legacy calls still write rows with empty new columns; **D3**: approval creates coverage, alerts Cleared with the new wording, revocation reopens them, arrival records unchanged |
| **Authorization** (sign-in-on factory, as in `AuthTests`) | Each permission opens only its pages; **sign-in off → every clinic route refused**; Super Admin without break-glass → clinical pages refused; **break-glass**: Super Admin only, real person and reason required, expiry, every access logged with the session id, notification created, review recorded, principal cannot start one, the session stores the authenticated account id and never a typed name, a non-individual account is refused when `RealDataApproved` is true (D13, O15); teacher sees the notice only in reach **and only with a valid in-scope consent**, and gets 403 on `/clinic/*` (D8); registrar intake cannot read the certificate after saving; **Student Affairs sees no purpose 6–8 anywhere and cannot record them** (D2); Student Affairs cannot open health-type files (classified by the flag, not by id) and the clinic can (D9, O11; §10.1); the production DI resolves `ClinicAccess` |
| **Security** | `no-store`/`noindex` headers; downloads need permission and log a row; stored-name traversal refused; no clinical text in `DismissalRequest.Reason`, `ModuleActivities.Summary`, in-app notices or the incident indicator; general exports contain no clinic fields; D7 failure messages identical for "no such incident" and "student not on incident"; no raw key material in config, the database or logs |
| **Workflow** (A–H) | A: movement → On the way → check-in links it; the unidentified-exit indicator shows counts only. C: return confirmation sets the server time and the acting staff member, and closing a visit alone never closes the movement (D5). D: sent home → one Requested `DismissalRequest` (channel Clinic, fixed reason) in the same transaction (forced failure leaves neither) → approval and release close the visit; rejection reopens it; no automatic approval (D4). E: in-clinic badge and Excused suggestion. F: certificate → excuse → approval (per O6) → alerts Cleared → revocation restores. G: valid reference links; a wrong student fails; no incident content in the clinic (D7). H: notice appears, disappears when consent expires (D8) |
| **Regression** | Student Affairs: dismissals (create, approve, release), consents 1–5 unchanged, documents and admission for non-health types unchanged, the 8 access-log call sites unchanged. Attendance: arrival recording, finalize, lesson marking, 3-day alerts unchanged without excuses, Student Portal attendance. Floor Audit and Monitoring: movements and exits unchanged (D6). Incidents: creation, references, PDFs. PTC: tokens after a key-ring change (D14 Part 1, run on development and staging only) |
| **Migration rehearsal** | §9: added-only diff; existing data unchanged; the consent check change; the guarded Down; the idempotent script runs in sqlcmd |
| **PDF** | Emergency card, daily register, injury report: watermark and reference present (PdfPig), Arabic and Latin in reading order |
| **Browser** (Playwright, msedge, test DB only) | Board at 768, 1024 and 1366 px; check-in and the medication round at tablet width; the six-rights confirmation shows the photo; the teacher's register shows the badge and the notice icon, and revealing the text works |

### 10.1 Acceptance tests for O10–O13 (revision 4, corrected in 4.1)

Isolated test databases and synthetic data only; browser checks use the test database.

| # | Resolution | Test | Kind |
|---|---|---|---|
| AT-10.1 | O10 | Rendering a list with N in-reach students with shared notices writes exactly N "icon shown" rows (actor, student, condition id, `View`, time, location), in one save | I, A |
| AT-10.2 | O10 | Revealing the text writes one "text revealed" row; printing a notice, or the class list, writes one `Print` row per student included | I, A |
| AT-10.3 | O10 | A new page load writes new rows. An automatic refresh that redraws icons already visible in that interaction writes none; a refresh adding a newly visible notice writes one row for it | I |
| AT-10.7 | O10 | Refresh deduplication is server-side: an unknown, expired or other account's interaction id, or a client claim that an icon was already visible, is treated as new and logs | I, Security |
| AT-10.8 | O10 | Each row distinguishes icon, reveal and print in `Section` and names the page or context; actor, student, notice id and time are present | I |
| AT-10.4 | O10 | No row, no icon and a refused reveal when consent is missing, expired, revoked, superseded or lacks `StaffSafetyNotices`, or when the student is out of the viewer's reach (teachers, floor staff) | A |
| AT-10.5 | O10 | Creating, re-evaluating or caching a notice writes no row. Log rows and notifications contain no notice text, condition name or diagnosis | I, Security |
| AT-10.6 | O10 | With unsaved tracked changes in the request, notice logging is refused and nothing unrelated is committed (O1). If the log save fails, the affected notices are not shown ("Health notices unavailable") and the reveal or print is refused | I |
| AT-11.1 | O11 | Classification follows the flag only: renaming a flagged type, or naming another type "Medical report", changes nothing; ids 6 and 8 have no special meaning | U, I |
| AT-11.2 | O11 | A not-assessed type: Student Affairs cannot open its files, the clinic can (55, logged), and new uploads are refused | A |
| AT-11.3 | O11 | Only `SetupManage` can set or clear the flag; a reason is required; the change is recorded; Student Affairs type editing cannot change it | A |
| AT-11.4 | O11 | The migration leaves existing types NULL and changes no seeded value (test database; later the rehearsal copy) | Migration |
| AT-11.5 | O11 | Review process: one type at a time with a reason, no bulk action, history recorded, the affected-file count and a second confirmation before clearing; types 6 and 8 start Not assessed in a fresh test database and their files are protected | A, I |
| AT-12.1 | O12 | An admission health upload creates an application-owned clinic file (no `StudentId`), encrypted on disk outside `wwwroot` | I |
| AT-12.2 | O12 | Enrolment moves the file to the new student in the same transaction. Id, metadata, stored name, hash, key version, bytes and earlier log rows are unchanged; the transfer fields and activity are recorded | W |
| AT-12.3 | O12 | A forced failure late in `EnrollAsync` leaves the file with the application and the database unchanged | W |
| AT-12.4 | O12 | Retrying a failed enrolment moves each file once; repeating a successful one is refused and moves nothing; no duplicate files or rows | W |
| AT-12.5 | O12 | The exactly-one-owner check refuses rows with both owners or neither | I |
| AT-12.6 | O12 | Without `HealthDocumentsAdmissionUpload` (56), a health upload is refused, even with every Student Affairs document and admission permission | A |
| AT-12.7 | O12 | With 56, an upload succeeds only for an open application within the uploader's admission reach and an active type classified health. Not-assessed and not-health types, enrolled, rejected or withdrawn applications, and applications out of reach are refused | A |
| AT-12.8 | O12 | A holder of 56 only cannot open, preview, download or list clinic files, sees no Health & Clinic sidebar entry, and is refused on every `/clinic` page, profile, notice and visit | A |
| AT-12.9 | O12 | The upload and the transfer each write an audit entry with no file name or content | I |
| AT-13.1 | O13 | Student Affairs document and admission lists show the health type's file name, size, notes and status | A, B |
| AT-13.2 | O13 | Student Affairs cannot open, download or preview a health file in either store, by link or by direct request | A, Security |
| AT-13.3 | O13 | Student Affairs view models and rendered HTML hold no clinic file id, stored name, path, hash, key version or content URL | Security |
| AT-13.4 | O13 | The clinic opens the same files with permission 55, and each opening writes a log row | A, I |
| AT-R | All | Regression: Student Affairs documents, admission and enrolment for non-health types unchanged; existing document rows and files untouched | Regression |
| AT-B | O10, O13 | Browser (test DB): the notice icon and reveal in the lesson register, Daily Attendance, roster, floor class view and profile header; Student Affairs lists at 375, 768 and 1366 px | B |

---

## 11. Phased implementation plan and dependencies

Each step ends with a report and **stops for the owner's review**. No step starts without the owner's separate implementation authorisation.

| Step | Content | Decisions | Depends on | Open items to close before the step |
|---|---|---|---|---|
| **0** | Audit, blueprint, decision register | — | — | Done (this document) |
| **1a Security foundation** (implemented in source, as reported 13 Dec 2026; migration on the isolated test database only; not live) | `ClinicAccess` (sign-in required, no implicit Super Admin); feature flags; **D1** logger overload + new columns and indexes; read-only access-log page; **D13** break-glass session, notification, review; **D14 Part 2** field and file protector with a **development key only**, encrypted clinic file store; permission catalogue and templates; Permissions page; Settings; empty Overview; **D2 schema** (purpose check, validity and scope columns) designed together, because the migration is single | D1, D2 (schema), D13, D14 | — | None: O4, O15 and O18 are resolved (§0.3). Building break-glass against the authenticated account id is in 1a; **creating individual Super Admin accounts is not** (separate step below). D14 Part 1 (key ring) is **not** in 1a until the hosting checks H-1 to H-5 are answered |
| **1b Profile, notices, consents, documents** | `StudentHealthProfile`, `HealthCondition`; **D2** clinic consent recording and the Student Affairs purpose filter; **D8** notice sharing with consent and scope checks, with every icon shown, text reveal and print logged (O10); **D9** the `IsHealthDocument` classification and review process (O11), clinic storage for new uploads including application-owned files uploaded under the dedicated permission 56 and moved at enrolment (O12), the existing health-type open path gated by permission 55, metadata-only Student Affairs lists (O13) | D2, D8, D9 | 1a | None: O10–O13 resolved (§0.4), C12 and the refresh rule resolved (§0.5). Phase 1b still needs its own implementation authorisation; no gate is affected |
| **1c Visits** | Visits, vitals, board, "Unidentified exits" (**D6**), return confirmation (**D5**), sent home (**D4**), attendance badge (E), daily register PDF | D4, D5, D6, D11 | 1a, 1b | O8 |
| **1d Medication** | Orders, standing orders, MAR, safety rules (including the label-expiry check), medication round, **D12** error reports | D10 (boundary), D12 | 1a–1c | O14. G11 for real use |
| **1e Injuries, sick leave, cards, reports** | **D7** injury report and incident link; sick leave and **D3** `AttendanceExcuse`; emergency card PDF; reports | D3, D7 | 1a–1d | O6, O7, O9 |
| **Migration** | Phase migrations in source (1a exists; 1b onwards when authorised), applied to isolated test databases only. For live: consolidated or in sequence as decided at approval (§9); reviewed, rehearsed, then live **only with separate, explicit approval** | All | 1a–1e | O19 |
| **Individual Super Admin accounts (O15)** | Personal Super Admin accounts and credentials; marking accounts as individual; retiring the shared account for clinic use. Designed and reviewed as an Accounts change, not a clinic change | D13 | Separate implementation authorisation + security review | Gate G15 |
| **Independent cryptographic review (O18)** | Specialist review of the 1a encryption code and procedures; findings remediated; acceptance recorded (§6.5) | D14 | 1a code complete; reviewer appointed (TBD) | Gate G14 |
| **Key ring (D14 Part 1)** | Persistent, protected key ring, after the hosting checks; tested on development and staging; copying existing keys verified | D14 | H-1 to H-5 | O17 |
| **Real data activation** | `HealthClinic:Enabled`, then `RealDataApproved` | — | All gates in §12.1 | — |
| **Phase 2** | Vaccinations (#10, purpose 8), communicable diseases and the >2-day follow-up (#11), screenings and the new-student list (#12), care plans and activity restrictions (#13), medication stock **through Inventory & Assets** (#14, D10), per-student Floor Monitoring identification **if separately approved** (D6), clinic roster and daily log | D6, D10 | Owner priorities; Inventory module | — |
| **Phase 3** | Inclusion assessments (#15), guardian portal (#16, needs parent accounts), trip and emergency mode (#17), growth, diabetes and seizure logs and return-to-learn (#18), counsellor referral and visit-pattern alert (#19), **staff health scope** (#20, separate approval, D11), KPI dashboard (#21) | D11 | Owner priorities | — |

---

## 12. Activation gates, open questions and legal items

### 12.1 Real medical data activation gates

The clinic stays in **development-only mode** (`RealDataApproved = false`) until every gate below is closed and recorded. Creating the module, or applying its migration, does not approve real data.

| Gate | Requirement | Source | Owner | Linked decision |
|---|---|---|---|---|
| **G1** | Hosting location and provider capabilities verified: country, cross-border transfer licence if outside Egypt, database and backup encryption, persistent key folder, certificate support, migration-on-publish behaviour (H-1 to H-5, O19) | §17.1, §17.2-8, H14, Q21 | Owner + lawyer + IT | D14 |
| **G2** | Legal and regulatory requirements: licence or permit for sensitive health data under Law 151/2020 and Decree 816/2025 | §17.1 | Owner + lawyer | — |
| **G3** | School medical governance: DPO appointed and registered; authorised clinic roles named (doctor, nurse, clinic lead); register of processing | §17.1, Q17 | Owner | D13 (review), D1 |
| **G4** | Guardian consent and lawful basis: wording per purpose (6, 7, and 4 reviewed), guardian eligibility and age rules (O5), wording for each scope code `ClinicRecords`, `StaffSafetyNotices`, `EmergencyCard` (O4) and term, approved by a lawyer; paper forms collected | §17.1, §17.2-4, Q26 | Owner + lawyer | D2 |
| **G5** | Staff-notice sharing basis confirmed (D8), including the emergency-critical question (Q-L3) | §4.3, §17 | Lawyer + DPO | D8 |
| **G6** | Encryption key custody, backup and restoration: production keys generated and wrapped, custody assigned, backup and a **tested** restore, rotation procedure approved, the development key refused in production; independent cryptographic review (G14) | §17.2-7 | Owner + IT + DPO | D14 |
| **G7** | Secure attachment storage: clinic storage path on the host, included in backups, encrypted; the decision on the residual risk of existing type 6/8 files | §17.2-7 | Owner + IT | D9 |
| **G8** | Access logging and audit review working: log written for every access class, review procedure for break-glass sessions, individual Super Admin identity in place (G15), notification channel accepted (O16), log retention (O3) | §17.2-2, §17.2-3 | DPO | D1, D13 |
| **G9** | Sign-in enforced everywhere medical data exists (`Authentication:Enabled=true` set explicitly) | §17.2-9 | Owner + IT | — |
| **G10** | Operational incident and breach handling: breach procedure (Centre notified immediately for sensitive data; individuals within 3 working days) | §17.1 | DPO | — |
| **G11** | Medication governance: a written school medication policy; standing orders signed by the doctor; who may administer (Q17, Q19) | §9.1, §9.3 | Doctor + principal | D12 |
| **G12** | Retention periods per category (Q24) | §17.2-5 | Owner | — |
| **G13** | Security review, migration rehearsal and the access matrix tests passed | This document | Development | All |
| **G14** | **Independent cryptographic review accepted** (O18): a qualified application-security / cryptography reviewer, independent of the implementer and not Claude, has reviewed the scope in §6.5; findings remediated; acceptance recorded with evidence | §17.2-7 | Owner appoints the reviewer (**TBD**) | D14 |
| **G15** | **Individual Super Admin identity verified** (O15): each person who may use break-glass has a personal account and credentials; sessions record the authenticated actor; the shared account cannot start break-glass with real data; the account change passed its own security review | §17.2-3 | Owner + IT | D13 |

### 12.2 Research questions (Q17–Q26, unchanged; Q23 answered by D11)

| # | Question | Research recommendation | Status |
|---|---|---|---|
| Q17 | Who works in the clinic; does anyone else give medication? | Nurse or doctor only | Open (G3, G11) |
| Q18 | Accepted sick-leave certificates; submission deadline? | Configurable; default insurance + government hospitals | Open (settings) |
| Q19 | Approved clinic medication list (standing orders)? | Collect from the doctor | Open (G11) |
| Q20 | Government student insurance or private? | Insurance type field | Open |
| Q21 | Where will real medical data be hosted; who is the DPO? | Decide before production | Open (G1, G3) |
| Q22 | What exactly do teachers, supervisors and bus drivers see? | StaffNotice + action only | **Answered in part by D8** (notice only, consent required); bus drivers not in the MVP |
| Q23 | Are staff included in the first phase? | Visits only | **Answered by D11: students only** (deviation from the recommendation, owner decision) |
| Q24 | Retention after graduation or withdrawal? | A documented decision (e.g. 5 years) | Open (G12) |
| Q25 | Internal new-student examination? | A "without examination" list | Open (Phase 2) |
| Q26 | Existing paper forms? | Collect before design | Open |

### 12.3 Open items from the decisions (owner input needed)

| # | Item | From | Needed before | Options (no choice made) |
|---|---|---|---|---|
| O1 | The logger saves the caller's other pending changes | D1 | Any change to it (separate authorisation) | (a) leave as is; the clinic logs only after its own save (current design); (b) a separate, tested fix |
| O2 | A database trigger blocking UPDATE and DELETE on the access log | D1 | Separate review | Not approved; application design and DB permissions only |
| O3 | Access-log retention period | D1 | G8 | Owner / DPO |
| O4 | Structure of `Scope` so the system can check it | D2, D8 | 1a (schema) | **Resolved 13 Dec 2026 (revision 3): (a) defined scope codes** (§0.3, §4.4). Schema and `ConsentScopes` implemented in Phase 1a (as reported); consent checks in 1b; G4 not passed |
| O5 | Guardian eligibility, under-15 rule, 15–18 self-consent | D2 | G4 | Legal answer; THRYD shows the guardianship flags only |
| O6 | Who approves an `AttendanceExcuse` | D3 | 1e | **Resolved 15 Dec 2026 (revision 5):** a school setting chosen by the owner; default Super Admin review, option approve-on-acceptance (§0.6). Implemented in Phase 1f. **Revision 6:** default approve-on-acceptance, Super Admin review optional (§0.7) |
| O7 | Excusing the rest of a "sent home" day | D3, D4 | 1e | **Resolved 15 Dec 2026 (revision 5): (b) no excuse**; lessons after the release show "Left early (clinic)" (§0.6). Implemented |
| O8 | The pickup person must be known to create the request | D4 | 1c | Confirm that the clinic must name the pickup person, or that Student Affairs completes it (this needs a change to existing validation) |
| O9 | D7 validation disclosure; which incident roles qualify | D7 | 1e | **Resolved 15 Dec 2026 (revision 5):** any role qualifies; a picker of the student's submitted incidents, a format message, an explanatory refusal, and reviewer unlink with a reason (§0.6). Implemented in Phase 1f |
| O10 | What counts as "access" to a notice for logging | D8 | 1b | **Resolved 13 Dec 2026 (revision 4): (b)** every icon shown is logged, as are text reveals and prints (§0.4, §6.3). The automatic-refresh rule was decided by the owner in revision 4.1 (§0.5, §6.3 rules 1–4). Implementation not started; G5 and G8 not passed |
| O11 | Which document types are "health documents" | D9 | 1b | **Resolved 13 Dec 2026 (revision 4): (b)** the `IsHealthDocument` flag on `StudentDocumentTypes`; classification by the flag only, never by id or name; explicit assessment through the review process, no backfill, not-assessed types fail closed (§6.6). Implementation not started; G7 not passed |
| O12 | Health documents at the admission stage (no student yet) | D9 | 1b | **Resolved 13 Dec 2026 (revision 4): (b)** clinic files may belong to an application and move with it inside the enrolment transaction; uploads need the dedicated `HealthDocumentsAdmissionUpload` (56) permission (revision 4.1) (§5.1, §6.6, §7.0). Implementation not started; G7 not passed |
| O13 | File names and metadata of health types in Student Affairs lists | D9 | 1b | **Resolved 13 Dec 2026 (revision 4): (b)** full metadata in Student Affairs lists; no content access (§6.6; C12 resolved in revision 4.1). Implementation not started; G7 not passed |
| O14 | Per-student medicine counts (`QuantityReceived/OnHand`, `CountBefore/After`) | D10 | 1d | (a) clinical safety record, kept; (b) inventory, removed until Phase 2 |
| O15 | One shared Super Admin account: the real person cannot be verified | D13 | G15 | **Resolved 13 Dec 2026 (revision 3): (b) individual personal Super Admin accounts** (§0.3, §6.2). Account implementation not started (separate authorisation and review); G15 not passed |
| O16 | Security notification is in-app only (no email or SMS) | D13 | G8 | Accept in-app, or approve a messaging channel later |
| O17 | Hosting checks H-1 to H-5 | D14 | Key ring; G1, G6 | Owner / provider answers |
| O18 | Who reviews the cryptographic code | D14 | G14 | **Resolved 13 Dec 2026 (revision 3): independent specialist review required.** Reviewer **TBD**; review not started; G14 not passed |
| O19 | A publish from `main` runs migrations on the host | D14, §9 | Before merging the clinic migration | Owner confirms the hosting migration procedure |
| O20 | What may be recorded for a student whose guardian has no valid `ClinicRecords` consent, including an emergency visit (revision 2 allowed a flagged without-consent record pending Q-L3) | D2, O4 | 1c | Interim design: operational visit facts only (times, status, disposition, sent home); clinical fields refused. Legal answer under Q-L1 and Q-L3 decides; no bypass is built |

### 12.4 Legal verification items

| # | Item |
|---|---|
| Q-L1 | Lawful basis and licence for health data (G2) |
| Q-L2 | Cross-border transfer (G1) |
| Q-L3 | Emergency processing, and **emergency-critical staff notices**, without consent (vital interest). **Not approved** (D8); open for legal and DPO review |
| Q-L4 | 15–18 self-consent |
| Q-L5 | Which guardian may consent |
| Q-L6 | Erasure requests vs medical-record retention |
| Q-L7 | Whether a contracted school doctor is a processor needing a contract |
| Q-L8 | Exclusion table values marked [للتحقق] (Phase 2) |
| Q-L9 | Emergency numbers to post (123) |

---

## 13. Risks and dependencies

| Risk | Impact | Mitigation |
|---|---|---|
| Real medical data entered before the gates | Legal exposure (Law 151) | Flags off by default; development banner; §12.1 |
| Sign-in switched off or the setting missing | An anonymous Super Admin could reach medical data | The clinic refuses unverified requests in every mode (§6.2); G9 |
| Super Admin over-reach | Unlogged clinical access | No implicit clinical permission; break-glass with real person, reason, expiry, log, notice and review (D13) |
| **Shared Super Admin account** | The break-glass actor cannot be verified | O15 resolved: individual accounts required; break-glass refused for non-individual accounts with real data; G15 |
| Lost encryption keys | Clinical text unrecoverable | Separate wrapped keys, custody, backup, tested restore (G6) |
| **Key-ring change** | Everyone signed out; PTC links invalid | Hosting checks first; copy existing keys; test on development and staging (D14 Part 1) |
| Home-made cryptographic format | Subtle weaknesses | Standard AES-GCM from the platform, associated data, tests, independent specialist review (O18, G14) |
| Backups leaking (the 24 Nov `.bak` precedent) | Mass disclosure | Ciphertext in the database; keys and files kept separately; never in Git |
| Wrong student at check-in or dose | Clinical harm | Photo, name, class; six-rights flags; one open visit per student |
| THRYD treated as clinical decision support | Harm, liability | No dose computation, no seeded drug lists; "record-keeping, not clinical advice" on screens and PDFs |
| Clinical text leaking through shared fields | Disclosure to Student Affairs, the gate or teachers | Fixed dismissal reason; notice DTO; Student Affairs purpose filter; regression tests |
| **Existing health files in Student Affairs storage** | Broader access; unencrypted | D9-C gating; residual risk accepted until a later decision |
| **Health documents uploaded at admission** | They could bypass clinic storage, or be orphaned or duplicated at enrolment | O12 resolved: stored in clinic storage, owned by the application, moved inside the enrolment transaction; atomicity and retry tests (AT-12.1 to AT-12.5) |
| **Notice icon logging volume (O10)** | Many log rows on busy lists; slower pages; harder review | One save per rendered view or refresh; automatic refreshes log only newly visible notices (§6.3); D1 indexes; retention O3 |
| **Notice log write fails (O10)** | A notice shown without its access record | Fail closed: the affected notices are not shown ("Health notices unavailable"); reveals and prints refused |
| **Document type classified wrongly or not at all (O11)** | A health file opened by Student Affairs, or a non-health type blocked | Explicit assessment; not-assessed types fail closed; only `SetupManage` changes the flag, with a reason, recorded; renaming never changes protection |
| **Admission upload permission over-granted or misused (O12)** | Clinic storage written by unintended staff, or content reached through the upload path | Dedicated permission 56 in no template, granted by name; write-only; application, reach and type validated; no listing or opening; audited; tests AT-12.6 to AT-12.9 |
| **File names and notes visible to Student Affairs (O13)** | A condition inferred from a name such as "asthma report.pdf", or from a note | Owner-accepted (O13 = B); no content access; DPO register entry (G3); guidance on neutral notes |
| **Metadata used as a back door (O13)** | A Student Affairs link or id reaching clinic content | No clinic ids, stored names, paths or URLs in Student Affairs models; `OpenAsync` refuses health types; tests AT-13.2, AT-13.3 |
| **Consent scope** | A loose scope list could grant uses the guardian never agreed to | O4 resolved: controlled codes, canonical storage, empty = nothing, new codes never implied |
| **Emergency card without `EmergencyCard` scope** | The card prints no allergies or conditions for that student | Consent wording and collection (G4); the card states that health information is withheld; no bypass |
| Floor exits are counts | Accountability gaps | `StudentMovement` path; counts-only indicator (D6) |
| Subject teachers unknown | Notices miss some teachers | Homeroom, co-teacher and floor reach now |
| No notification channel | Parents and break-glass reviewers informed in-app only | Recorded facts; O16 |
| Missing guardians or emergency contacts on live | Emergency card incomplete; sent home blocked (pickup person) | "Not recorded"; Student Affairs data work; O8 |
| **Publish runs migrations** | The clinic schema applied to the host without approval | O19 before merging |
| Test suite runs as the anonymous Super Admin | Clinic authorisation not exercised | Sign-in-on factory tests for every permission |

**Dependencies:**

| Module | What the clinic needs |
|---|---|
| Student Affairs (D2, D4, D9) | Guardians, purpose-4 consent, dismissals and gate release, documents, clearance |
| Attendance (D3) | Registers, alerts, the new excuse record |
| Floor Audit (D5) | Areas, movements, the overdue setting |
| Floor Monitoring (D6) | Exit counts (read only) |
| Incidents (D7) | References and the indicator |
| Inventory & Assets (D10) | Stock (Phase 2) |
| Accounts (D13) | Verified sign-in; individual Super Admin accounts (O15, separate work, G15) |
| Hosting (D14) | Key folder, certificate, backups (H-1 to H-5) |
| Org Structure / Staff | Grantees (no clinic positions exist yet) |
| Timetable | Subject-teacher reach |
| School Policies | Medication policy (G11) |
| QuestPDF | A new watermark helper |

---

## 14. Future implementation tasks

Phase 1a was authorised and is implemented in source (as reported, 13 Dec 2026). The other tasks are **not authorised**. Each phase needs the owner's separate implementation authorisation, and nothing is done to production without an independent approval.

**Before implementation (owner, legal, hosting)**
1. ~~Decide O4, O15 and O18~~: resolved 13 Dec 2026 (§0.3). Appoint the independent cryptographic reviewer (currently **TBD**).
2. Answer the hosting checks H-1 to H-5 and O19.
3. Start the legal and DPO work for gates G2–G5 and G10.

**Phase 1a: security foundation** (implemented in source, as reported; record in `docs/erp/HEALTH_CLINIC_PHASE1A_REPORT.md`. Not done in 1a, as reported: ending a break-glass session at sign-out, which needs an authentication hook)
1. `ClinicAccess` and the `IsVerified` guard; `HealthClinic:Enabled` and `RealDataApproved` flags; the development banner.
2. `ClinicPermission` catalogue and templates in `ModuleCatalog`; `StaffAccessRule.HealthClinic = 8`; the sidebar entry; `_Nav`.
3. **D1:** the new `SensitiveAccessLogs` columns and indexes; the logger overload, with existing calls untouched; the read-only access-log page; and documentation of O1 in code comments.
4. **D13:** `HealthBreakGlassSession` bound to the authenticated account id (O15), the start, view, end and expiry flow, the `ActorIsIndividual` refusal rule, the in-app notification and the review page.
5. **D14 Part 2:** the AES-256-GCM field protector and the encrypted clinic file store, with a development key and an in-memory test key; tests; a review request.
6. **D2 schema:** the consent purposes and check constraint, validity columns, `Scope` with its two check constraints, the central `ConsentScopes` definition (O4), and the ownership map.
7. The Settings page and an empty Overview.

**Phase 1b: profiles, notices, consents, documents**
1. Profile and conditions (ClinicalDetail / StaffNotice / StaffAction).
2. **D2:** clinic consent recording (purposes 6–7), purpose-4 read, and the Student Affairs purpose filter with its refusal rule.
3. **D8:** `IHealthNoticeService`, consent and scope checks, the `_HealthNotice` partial in five places, the text reveal and the per-class print, with newly visible icons, reveals and prints logged, server-side refresh deduplication and fail-closed display (O10, §6.3).
4. **D9:** clinic upload paths; the permission-55 open path for existing files of health or not-assessed types (by classification, never by id).
5. **O11:** `IsHealthDocument` (nullable, no backfill), the classification review process in clinic Settings, and fail-closed handling of not-assessed types.
6. **O12:** application-owned clinic files; the dedicated `HealthDocumentsAdmissionUpload` (56) permission, excluded from clinic navigation; admission uploads into clinic storage; and the transfer inside `AdmissionService.EnrollAsync`'s transaction.
7. **O13:** Student Affairs lists keep the metadata of health types with no content link; `StudentDocumentService.OpenAsync` refuses health types for Student Affairs.
8. The acceptance tests in §10.1.

**Phase 1c: visits and movement**
1. Visits, vitals, the board, check-in and the "Unidentified exits" counts (D6).
2. **D5:** `ConfirmReturnFromClinicAsync` in Floor Audit.
3. **D4:** `CreateFromClinicAsync` in `DismissalService`, `SendHomeAsync`, and visit status following the request.
4. Lesson-register badge (E); daily register PDF.

**Phase 1d: medication**
1. Orders, standing orders, MAR, safety rules 1–7, the round.
2. **D12:** `MedicationErrorReport` and its review (O14 first).

**Phase 1e: injuries, sick leave, reports**
1. **D7:** injury reports, the incident reference link and the incident-page indicator.
2. **D3:** `AttendanceExcuse`, approval (O6), alert re-sync and report labels (attendance pages, Student Affairs, Student Portal), and revocation.
3. Sick-leave intake and review; emergency card PDF; reports.

**Migration and go-live**
1. Prepare the live migration (the phase migrations, consolidated or in sequence as decided, §9), rehearse on a restored copy, and record the result.
2. Apply to live only with independent approval.
3. **D14 Part 1:** configure the key ring on the host after H-1 to H-5, with existing keys copied and the PTC regression run.
4. **Individual Super Admin accounts (O15):** separately authorised Accounts work with its own security review (G15).
5. **Independent cryptographic review (O18):** reviewer appointed, review done, findings remediated, acceptance recorded (G14).
6. Close gates G1–G15 and set `RealDataApproved`.

**Later**
1. Phase 2 (#10–#14, D6 per-student tracking if approved, D10 Inventory integration).
2. Phase 3 (#15–#21, D11 staff scope if approved).

---

## Appendix A. `THRYD - Claude Code.pdf`

**The PDF:**
- 23 pages, title "THRYD - Claude Code";
- created by Microsoft Edge (Skia/PDF) on 13 Dec 2026 at 18:24 UTC (20:24 Cairo), the same minute the `.md` was saved;
- a browser print of the research document.

**How it was compared:** by extracted text, since Arabic is extracted in visual order.
- Every Latin term of the research appears in the PDF.
- The only extra Latin tokens are URL fragments and page numbers.
- The gap codes H1–H15 and questions Q17–Q26 appear reversed ("1H", "17Q") by right-to-left extraction.
- The entity table (page 19) renders the same rows as §20.

**Conclusion:** no additional requirements. The research `.md` is the source.

## Appendix B. Reconciliation with the 11 Dec design (`HEALTH_CLINIC_DESIGN.md`, pre-rollback backup)

The design predates the research and the rollback. It is used here as input; the research governs where they differ.

**Adopted from it:**
- permission grouping;
- the no-free-text-drug rule;
- minimum interval and daily cap (taken from the order);
- standing orders with per-student consent;
- the append-only MAR with correction rows;
- the `ClinicVisitEvent` audit;
- the head-injury flag with mandatory notification;
- `VisibleToFamily` (default false);
- the tablet board with an "On the way" column;
- photo confirmation;
- no cascade and no hard deletes;
- stock in Inventory;
- the tests list.

| Point | 11 Dec design | Research / this blueprint |
|---|---|---|
| Alert model | One AlertText (≤ 120) + share flag | ClinicalDetail + StaffNotice + StaffAction per condition, with priority (§4.3 of the research) |
| Medical tab | On `/students/profile/{id}/medical` | Clinic-owned pages; the profile header shows only the notice |
| Super Admin | "Everything (also logged)" | Break-glass with reason (§17.2-3) |
| Permit | `StudentPermit` + `ClinicVisitId` | `DismissalRequest` (as built) with the link on `ClinicVisit` |
| Visit statuses | Arrived → InAssessment → Treated → … | EnRoute, InClinic, Observation, AwaitingPickup, Closed (research §20) |
| MVP scope | Included vaccinations and screenings | Phase 2 (research §21) |
| Consents | Fields on the profile | `GuardianConsent` purposes with validity (no parallel system) |
| Sick leave | Not covered | MVP (H2) |

## Appendix C. What this audit inspected

**Documents**
- **Research and its PDF:** `HEALTH_CLINIC_RESEARCH.md` (all 570 lines) and the PDF (text and two rendered pages).
- **Repo documents:** `CLAUDE.md`, `PROJECT_HANDOVER_AUDIT.md`; `docs/erp/ERP_EXPANSION_PLAN.md` (all); the Student Affairs completion, P1, verification and gap-analysis documents (health references).
- **Pre-rollback designs:** `HEALTH_CLINIC_DESIGN.md` and `STUDENT_AFFAIRS_DESIGN.md` (clinic references).
- **Not found:** `NEW_MODULES_PROMPT.md`, in any location.

**Code (read only)**

| Area | Files |
|---|---|
| Entities | `Erp.cs`, `StudentAffairs.cs`, `StudentAffairsCompliance.cs`, `FloorMonitoring.cs`, `FloorAudit.cs`, `Attendance.cs`, `AuditAndArrivals.cs`, `Incidents.cs`, `OrgStructure.cs`, `ClassTeaching.cs`, `Entities.cs` (Student, AppSetting), `PhysicalEducation.cs` |
| Data | `SchoolDbContext.Erp.cs` (consents, seeds, constraints), `SchoolDbContext.FloorAudit.cs`, model snapshot (table list, constraints) |
| Services | `Erp/ErpFoundation.cs`, `Erp/ModulePermissions.cs`, `Accounts/StaffAccess.cs`, `CurrentUser.cs`, `StudentAffairs/` (access, consents, dismissals), `FloorAudit/StudentMovementService.cs`, `FloorManagement/FloorMonitoringService.cs`, `ArrivalService.cs`, `SessionAttendanceService.cs`, `SessionAttendanceLive.cs`, `AttendanceAlertService.cs`, `IncidentService.cs`, `StudentProfileService.cs`, `TaskAttachments.cs`, `StudentPhotos.cs`, `Hr/StaffDocumentService.cs`, `Pdf/` (list), `Ptc/PtcOperationsService.cs` (Data Protection), `SettingsService.cs` |
| Web and config | `Program.cs` (sign-in switch, pipeline), `appsettings.json`, `Controllers/BehaviourController.cs`, `Controllers/StudentsController.cs` (profile routes), `Views/Shared/_Layout.cshtml`, `Views/StudentAffairs/_Nav.cshtml`, `wwwroot/css` (list, `thryd-system.css` classes), `wwwroot/js` (polling files), `SchoolManagement.Web.csproj` |
| Tests | `DbFixture.cs` (test DB, sign-in off, migrations on for the test DB only), sign-in-on factories in `AuthTests` / `StudentPortalTests` / `SuperAdminPortalTests` |

**Working-tree state (at the Phase 0 audit):** 58 migrations, latest `20261213143831_StudentAffairsP1Compliance`; `global.json` pins SDK 9.0.318. Phase 1a later added a 59th in source (as reported).

**Not inspected:** the live database (not connected, by design), the hosting environment, and the paper forms (Q26).

## Appendix D. Revision history

| Revision | Date | Change |
|---|---|---|
| 1 | 13 Dec 2026 | Phase 0 audit and blueprint; decisions D1–D14 proposed |
| 2 | 13 Dec 2026 | Owner decisions D1–D14 recorded (§0). §4–§13 rewritten to them. §2.15, §3.10 and §14 added. Conflicts C1–C11 and open items O1–O19 documented. Gates renumbered G1–G13 to match the owner's activation list. Staff patients removed (D11). Field encryption changed from Data Protection to a dedicated AES-256-GCM key (D14). |
| 3 | 13 Dec 2026 | O4, O15 and O18 resolved by the owner (§0.3): scope codes `ClinicRecords`, `StaffSafetyNotices`, `EmergencyCard`; individual Super Admin accounts as the break-glass identity (separate implementation); independent cryptographic review. Gates G14 and G15 added; O20 added. D1–D14 unchanged |
| 4 | 13 Dec 2026 | O10, O11, O12 and O13 resolved by the owner (§0.4), each as option B: every StaffNotice icon shown, text reveal and print logged; the `IsHealthDocument` classification with explicit assessment and no backfill; application-owned clinic files moved inside the enrolment transaction; full metadata in Student Affairs lists without content access. Conflicts C12 and C13, the revision 4 traceability table (§3.10) and acceptance tests (§10.1) added. D1–D14, O4, O15, O18 and gates G1–G15 unchanged. Decisions only: nothing implemented |
| 4.1 | 13 Dec 2026 | Final corrections to revision 4 (§0.5). C12 resolved by the owner: D9's text amended so that Student Affairs sees the full metadata of health documents and never their contents. O10 automatic-refresh rule resolved (log newly visible notices, reveals and prints; not redraws; server-side deduplication; fail closed). O11: classification by `IsHealthDocument` only, with a review process; types 6 and 8 assessed like any other. O12: dedicated admission upload permission `HealthDocumentsAdmissionUpload` (56, proposed). Phase 1a status, the reported 1,038-test result and the migration plan corrected, as reported. Acceptance tests AT-10.7, AT-10.8, AT-11.5, AT-12.6 to AT-12.9 added. O10–O13 decisions, D1–D8, D10–D14, O4, O15, O18 and gates G1–G15 unchanged. Documentation only: nothing implemented |
| 5 | 15 Dec 2026 | Owner directive "Full Functionality" (§0.6). O6 (school setting, default Super Admin review), O7 (no automatic excuse; "Left early (clinic)" label), O9 (picker, format message, reviewer unlink) and the controlled-medicine procedure (setting, permission 36, store check, optional staff witness) resolved and implemented in Phase 1f. Super Admin self-grant of explicit clinical permissions (reason, password, audit, withheld from shared accounts once real data is approved). Workflow settings, medicine catalogue, readiness page, E.3 lesson alerts, F.4 labels, emergency-card photo. Gates G1–G15 unchanged |
| 6 | 15 Dec 2026 | Owner directive "Final Owner Authority & Full Unlock" (§0.7). Defaults with no second person (O6 approve on acceptance; controlled medicines on for permission 36). Super Admin self-grants count on any verified Super Admin account; G15 applies to break-glass only. Key ring: synthetic always development, production only with real data approved. G6 production key ring generated, backed up and restore-tested. The live switch (`RealDataApproved` + `KeyRing`) was applied on 15 Dec 2026; legal gates are the school's responsibility and not evidenced in THRYD |
