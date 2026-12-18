# Health & Clinic — handover

> **Superseded in part (18 Dec 2026):** Health & Clinic no longer uses field or file encryption, key rings, certificates, `RealDataApproved`, `SyntheticDataOnly` or a records lock; clinic records are stored like every other module's and reached through sign-in, permissions, consent and the access log. Current record: `docs/erp/HEALTH_CLINIC_NO_ENCRYPTION_2026-12-18.md`.

**Written:** 2026-12-14 (read-only investigation). Evidence tags: **[V]** verified in source today, **[D]** documented,
**[R]** previously reported (not re-run), **[U]** unverified, **[O]** open decision. Paths are relative to
`src/SchoolManagement.Web/` unless stated.

> **Update 2026-12-14 (later the same day): Phases 1c, 1d and 1e are now built in source** under the owner's
> implementation authorization (decisions O8 = Guardian, O20 = minimal operational record, one configured clinic area).
> Migrations `HealthClinicPhase1cVisits` and `HealthClinicPhase1dCare` exist in source and were applied **only to the test
> database** `SchoolManagementDb_TestsErp` (by the test fixture); 1e has no migration. Nothing is on live; the module stays
> off; `RealDataApproved` stays false; gates G1–G15 stay open. Full record: `docs/erp/HEALTH_CLINIC_PHASE1C_1E_REPORT.md`.
> Sections 1–9 below that say "not started" describe the state before this work.
> **Verified 2026-12-14 (final):** build clean; full suite 1,097/1,097 on `SchoolManagementDb_TestsErp`; migration Up/Down and rollback guards checked on that test database only; 69 browser page loads at 375/768/1366 px, 15/15 functional checks and 4/4 PDFs passing (details: report §6, §9). Facts above are verified unless the report marks them as open decisions.

**Bottom line (before 1c–1e).** Phases **1a** (security foundation) and **1b** (profiles, consents, staff notices, health documents) are
**in source**. Their two migrations exist in source and were applied (as reported) only to the isolated test database
`SchoolManagementDb_TestsErp`. **Nothing is on live. Phases 1c, 1d and 1e have not started:** no visit, medication,
injury, sick-leave, emergency-card or report code exists [V]. The module is switched off by default and real medical data
is not approved [V]. **No activation gate (G1–G15) is closed** [D].

---

## 1. Source documents and their status

| Document | Location | Status |
|---|---|---|
| Research (functional source of truth) | `C:\Users\user\Downloads\HEALTH_CLINIC_RESEARCH.md` (Arabic, 12 Dec, 570 lines) | Read only. §21 defines MVP (items 1–9), Phase 2 (10–14), Phase 3 (15–21) [V §21 read today] |
| Research PDF | `C:\Users\user\Downloads\THRYD - Claude Code.pdf` | Same content, nothing extra [D blueprint App. A] |
| `HEALTH_CLINIC_RESEARCH(1).md` | — | **Not found** anywhere searched [V] |
| `NEW_MODULES_PROMPT.md` | — | **Not found** anywhere searched [V]; the research quotes its §4.2 [D] |
| Blueprint | `docs/erp/HEALTH_CLINIC_IMPLEMENTATION_BLUEPRINT.md` (232 KB, 2,001 lines) | **Revision 4.1** (13 Dec 2026). Read in full today |
| Phase 1a record | `docs/erp/HEALTH_CLINIC_PHASE1A_REPORT.md` | 13 Dec 2026 |
| Phase 1b record | `docs/erp/HEALTH_CLINIC_PHASE1B_REPORT.md` | 14 Dec 2026, last edited 02:51 |
| Review SQL | `docs/erp/sql/HealthClinicPhase1aFoundation_{Up,Down}_idempotent.sql`, `HealthClinicPhase1bRecords_{Up,Down}_idempotent.sql` | Exist [V]; run with `sqlcmd -b` [D] |
| Earlier design (pre-research) | `E:\noo\_PreRollbackBackup_20261211_181622\SchoolManagement\docs\project-knowledge\modules\HEALTH_CLINIC_DESIGN.md` | Superseded; reconciled in blueprint App. B |
| Memory note | `C:\Users\user\.claude\projects\E--noo-SchoolManagement\memory\health-clinic-blueprint.md` | [R] summary of rev 1–4.1, 1a, 1b |
| Phase 1c–1e implementation authorisation | — | **No saved copy found** on disk (repo, Downloads, Desktop, Drafts, `E:\noo`). Its constraints are known only from the 2026-12-14 handover brief [V search] |

### Blueprint revision history [D App. D]
| Rev | Content |
|---|---|
| 1 | Phase 0 audit; decisions D1–D14 proposed |
| 2 | Owner chose D1–D14; conflicts C1–C11; open items O1–O19; gates G1–G13; staff patients removed (D11); AES-256-GCM instead of Data Protection |
| 3 | O4 (scope codes), O15 (individual Super Admin accounts), O18 (independent crypto review) resolved; gates G14, G15 and item O20 added |
| 4 | O10–O13 resolved (each option B); C12, C13; acceptance tests §10.1 |
| 4.1 | C12 resolved; O10 refresh rule; O11 flag-only classification; O12 permission 56; status corrected |

The blueprint's status header was updated for Phase 1b, but some inner sections are stale (see
`KNOWN_ISSUES_AND_DECISIONS.md` K-D1).

---

## 2. Owner decisions D1–D14 (architecture, not authorisation) [D blueprint §0]

| # | Decision | Phase | Built? |
|---|---|---|---|
| D1 | Extend `SensitiveAccessLogs` (Action, SubjectStudentId, Reason, BreakGlassSessionId); no second log; no trigger | 1a | Yes [V] |
| D2 | Reuse `GuardianConsent`: purposes 6 HealthDataProcessing, 7 StandingMedication (clinic-owned), 8 Vaccination (reserved); ValidFrom/ValidUntil/Scope; Student Affairs keeps 1–5 and never shows 6–8 | 1a schema, 1b function | Yes [V] |
| D3 | Attendance-owned `AttendanceExcuse` (approval, revocation); attendance records never changed; no school-day Excused | 1e | **No** [V] |
| D4 | "Sent home" creates a `DismissalRequest` (Requested, channel Clinic, fixed reason "Sent home by the school clinic") through an internal method in the same transaction; Student Affairs approves; gate releases | 1c | **No** [V] |
| D5 | Explicit clinic confirmation of return on the linked `StudentMovement` (server time, clinic permission); never automatic | 1c | **No** [V] |
| D6 | No change to Floor Monitoring; "Unidentified exits" counts only | 1c | **No** |
| D7 | Injury ↔ incident by reference `INC-yyyy-nnnn`, validated; clinic sees reference and date only; read-only indicator on the incident page | 1e | **No** |
| D8 | StaffNotice only with valid purpose-6 consent covering `StaffSafetyNotices`; no vital-interest bypass | 1b | Yes [V] |
| D9 | New health uploads to clinic storage; existing health-type files stay, gated by permission 55; Student Affairs sees metadata, never content | 1b | Yes [V] |
| D10 | **Inventory & Assets owns stock** and medicine expiry; no temporary duplicate stock in the clinic | Phase 2 (boundary in 1d) | n/a |
| D11 | Students only (no staff patients) | all | Respected [V] |
| D12 | Dedicated clinic `MedicationErrorReport` (S4), not in Behaviour | 1d | **No** |
| D13 | Break-glass: Super Admin only, real-person accountability, session, notification, review | 1a | Partly (account identity only; see §4.4) [V] |
| D14 | Part 1: persistent Data Protection key ring after hosting checks. Part 2: dedicated AES-256-GCM key; dev key never for real data | 1a (dev key only) | Part 2 dev only [V]; Part 1 not done [V] |

Resolved open items: O4, O10, O11, O12, O13, O15, O18 (decision only; their gates stay open) [D §0.3–0.5].

---

## 3. Permissions [V `Services/HealthClinic/ClinicAccess.cs`]

`ClinicPermission` (stored numbers, never reused): OverviewView 1, BoardView 2, VisitsLog 10, VisitsView 11,
VisitsCorrect 12, ProfilesView 20, ProfilesManage 21, StaffNoticesManage 22, ConsentsRecord 23, MedicationsAdminister 30,
MedicationsAuthorize 31, MedicationsOverride 32, StandingOrdersManage 33, MedicationErrorsReport 34,
MedicationErrorsReview 35, InjuriesReport 40, InjuriesReview 41, SickLeaveReceive 50, SickLeaveReview 51,
HealthDocumentsOpen 55, **HealthDocumentsAdmissionUpload 56**, EmergencyCardsPrint 60, ReportsView 70, ReportsExport 71,
AccessLogView 75, SetupManage 80. **No 57** [V].

The whole catalogue (including the 1c–1e permissions) already exists, so later phases need **no new permission numbers**
unless the owner decides one (e.g. the enrolled-student upload question).

Role templates (definitions only; applied by the Super Admin; nobody holds them by default):
- Nurse `[1,2,10,11,20,21,23,30,34,40,50,51,55,60,70]`;
- Doctor = Nurse + `[12,22,31,32,33,35,41]`;
- Clinic Lead = Doctor + `[71,75,80]`;
- Principal `[1,35,41,70,75]`;
- Registrar `[50]`;
- DPO `[1,75]`.

56 is in no template [V].

**Policy (`ClinicAccess`)** [V]:
- Every clinic permission requires `Enabled` (module flag) **and** `Verified` (= `AccountOptions.RequireAuthentication &&
  ICurrentUser.IsVerified`). Sign-in off, anonymous or "Working as" gets nothing.
- The Super Admin holds only `OverviewView`, `AccessLogView`, `SetupManage` (+ Permissions page and break-glass in the
  controller). **No clinical permission.** This deliberately overrides `ModuleAccess`'s "Super Admin holds everything".
- Staff hold a permission only through a **whole-school** grant (`ReachAsync(...).All`).
- `AnyAsync` (sidebar, `StaffAccessRule.HealthClinic = 8`) ignores 56.

---

## 4. Phase 1a — security foundation

### 4.1 What exists [V unless marked]
| Part | Implementation |
|---|---|
| Access policy | `ClinicAccess`, `ClinicCatalog` (above) |
| Feature flags | `HealthClinicOptions`: `Enabled`, `RealDataApproved` (both default **false in code**; no `HealthClinic` section in `appsettings.json` [V]), `BreakGlassMinutes` (default 30, clamped 5–120), `DevelopmentKeyDirectory` (default `%LOCALAPPDATA%\THRYD\HealthClinic\dev-keys`) |
| Routing when disabled | `ClinicEnabledAttribute` adds an action constraint, so every `/clinic` action is unselectable (404) while disabled |
| Gate filter | `ClinicGateAttribute`: verified sign-in, `Cache-Control: no-store…`, `X-Robots-Tag: noindex, nofollow`; refusals 403, disabled 404 (`Controllers/HealthClinicControllers.cs` 16–82) |
| Staff page gate | `StaffAccessRule.HealthClinic = 8` (9–11 reserved for Inventory, Policies, Finance) (`Services/Accounts/StaffAccess.cs`) |
| Sidebar | `("HealthClinic", clinicHref, …)` in School Administration; staff see it only with `access.HealthClinic` (`_Layout.cshtml` 74, 108) |
| Access log | `SensitiveAccessLogs` + nullable `Action` (`SensitiveAccessAction`: View 1, Print 2, Download 3, Export 4, Edit 5, BreakGlassView 6), `SubjectStudentId`, `Reason`, `BreakGlassSessionId`; overloaded logger; 4-argument method unchanged (`Entities/Erp.cs` 105–115, `Services/Erp/ErpFoundation.cs`) |
| Pending-changes guard | `PendingChangesException` (`ErpFoundation.cs` 300); `ClinicAccessRecorder` refuses to log with unsaved changes outside an explicit transaction [R; class registered V] |
| Access log page | `/clinic/access-log` (filters, break-glass sessions, review) |
| Break-glass | `HealthBreakGlassSession` (`Entities/HealthClinic.cs`); routes `/clinic/break-glass/{studentId}`, `/clinic/break-glass/sessions/{id}` (+`/end`, `/review`) |
| Encryption | `ClinicFieldCipher` (AES-256-GCM, `v{n}:`+base64(nonce‖ciphertext‖tag), associated data = table, column, row key, key version), `ClinicFileCipher` (chunked), `EncryptedClinicFileStore` (`Storage:ClinicFiles`, default `App_Data/clinic-files`), `DevelopmentClinicKeyRing` **registered in production DI** (the only key ring), `InMemoryClinicKeyRing` for tests (`Services/HealthClinic/ClinicCrypto.cs`; `Program.cs` 233–235) |
| Startup check | `HealthClinicStartup.Validate`: refuses to start when `RealDataApproved` is true and the key ring is a development key (`Program.cs` 357) |
| Consent schema | `ConsentPurpose` 6, 7, 8; `ValidFrom`, `ValidUntil`, `Scope`; `ConsentScopes` = exactly `ClinicRecords`, `EmergencyCard`, `StaffSafetyNotices` (`Services/HealthClinic/ConsentScopes.cs`); Student Affairs filtered to 1–5 |
| Migration | `20261213205931_HealthClinicPhase1aFoundation` [V file]; Down refuses (THROW 50001) if Phase 1a data exists [D] |

### 4.2 Implementation choices recorded for review [D Phase 1a report]
1. `CK_GuardianConsents_Scope` is stricter than the blueprint text (binary collation, letters and single `;` only, no `''`).
2. Down migration is stricter than the blueprint.
3. **Break-glass does not end at sign-out** (needs an auth hook) [V: no reference in `AccountController` / `Services/Accounts`].
4. In-app "notice" derived from session rows (no notification table, no e-mail) (O16).
5. Review by a staff `AccessLogView` holder only; never the Super Admin; never the session's own user.
6. `NoIndividualAccountsYet` answers false for every account, so every session records `ActorIsIndividual = false` [V `HealthClinicOptions.cs` 47–56].
7. Dev key created lazily on first encryption, refused inside the app folder or repo [R].

### 4.3 Tests [V file counts; results R]
`HealthClinicSecurityTests.cs` (17 facts), `HealthClinicCryptoTests.cs` (13 facts + 2 theories / 14 rows). Reported:
1,038/1,038 after Phase 1a [R].

### 4.4 Known security limitations (1a)
- Break-glass identity is the **shared Super Admin account**, not a person (G15 open) [V].
- Break-glass opens only the **session / access-log page**, not the health record: no clinical service reads the session
  [V: `BreakGlassSession.cshtml` links only to the clinic home; `HealthProfiles.cs` never references break-glass].
- No production key ring, no key wrapping by certificate, no rotation job [V: only `DevelopmentClinicKeyRing`].
- Cryptography **not independently reviewed** (G14) [D].
- No Data Protection key ring (D14 Part 1) [V].

---

## 5. Phase 1b — records, consents, staff notices, health documents

### 5.1 Entities [V `Entities/HealthClinicRecords.cs`, `Data/SchoolDbContext.HealthClinic.cs`]
| Entity / table | Key facts |
|---|---|
| `StudentHealthProfile` (PK = StudentId) | BloodGroup, Rh, family doctor, insurance, DietaryNotes; 🔒 `RegularMedicationsNote`, 🔒 `HistoryNote`; LastReviewed*, Archived*; RowVersion |
| `HealthCondition` | Category, Name (clinic only), AllergenType, AllergyClass, 🔒 Reaction, Severity, RequiresEpinephrine, EpinephrineLocation, 🔒 ClinicalDetail, **StaffNotice** (120), **StaffAction** (200), ShareWithStaff + approval fields, Active/Ended*, Source, `RecordKey` GUID; RowVersion |
| `HealthRecordChange` (long id) | One row per changed field; 🔒 Before/After values; kinds Created, Changed, Ended, ShareApproved, ShareWithdrawn |
| `ClinicFile` | OwnerType (Prescription, HealthConsent, Certificate, InjuryPhoto, CarePlan, HealthDocument, Other), OwnerId, **exactly one of StudentId / ApplicationId**, DocumentTypeId, StudentDocumentId (checklist row), FileName, Extension, SizeBytes, StoredName, Sha256, KeyVersion, Note, Uploaded*, Transferred*, Removed* |
| `StudentDocumentTypes.IsHealthDocument` | `bool?`; NULL = not assessed = protected; no backfill [V `Entities/StudentAffairs.cs` 382] |

### 5.2 Services [V files; behaviour R unless marked]
| Service | File | Responsibility |
|---|---|---|
| `IHealthProfileService` | `HealthProfiles.cs` (667 lines) | Profile and condition CRUD-without-delete, history, approval of sharing, purpose-6 + `ClinicRecords` consent check on every clinical read/write, logging |
| `IClinicConsentService` | `HealthConsents.cs` | Records purposes 6–7; refuses 8; purpose 4 read-only; supersession; revocation; uses shared `Services/StudentAffairs/GuardianConsentRules.cs` |
| `IHealthNoticeService` + `HealthNoticeInteractions` (singleton) | `HealthNotices.cs`, `HealthNoticeUi.cs` | Notices for students in the viewer's reach; interaction ids (2 h, max 20,000, `ConcurrentDictionary`) [V 99–112]; fail closed |
| `IDocumentClassificationService`, `IAdmissionHealthUploadService`, `IClinicFileTransfer`, `IClinicDocumentService` | `HealthDocuments.cs` | Classification (SetupManage, reason), admission upload (56), transfer at enrolment, clinic opening (55) |
| `ISensitiveAccessBatchLogger` | `Services/Erp/ErpFoundation.cs` | Batch logging of notice rows (same scoped instance as the logger) [V `Program.cs` 202–205] |

### 5.3 Controllers and routes [V `Controllers/HealthClinicControllers.cs`, `HealthClinicRecordsControllers.cs`]
- `HealthClinicController` `[Route("clinic")]`: `""`, `access-log`, `permissions` (+grant/revoke), `settings`, break-glass routes.
- `HealthClinicRecordsController` `[Route("clinic")]`: `students`, `students/{id}`, `/profile`, `/conditions/new`,
  `/conditions/{conditionId}`, `/consents`, `/consents/new`, `/documents`, `documents`, `files/{id}`,
  `student-documents/{id}`, `settings/document-types/{id}`, condition approve / end / withdraw, consent revoke.
- `HealthNoticesController` `[Route("health-notices")]`: `POST reveal`, `GET print/class/{classId}`, `GET print/student/{studentId}`.
- `AdmissionHealthUploadController` `[Route("student-affairs/admissions")]`: `POST {id}/health-documents`.
- Clinic tabs: Overview, Students, Documents, Settings, Access log (+ Permissions) [V `_Head.cshtml`].

### 5.4 Staff notices: where they appear [V]
| Place | File | Note |
|---|---|---|
| Lesson register | `Views/Attendance/_SessionRegister.cshtml` | |
| Daily Attendance | `Views/Arrivals/_Daily.cshtml` | |
| Class roster | `Views/Students/_Table.cshtml` | Only when `Model.FixedClass` (Class Details); the general `/students` list shows **no** icon |
| "Floor class view" | `Views/FloorAudit/_MovementTable.cshtml` | This is the **Floor Audit student-movement table** (rendered by `_FloorBoard` "floor" mode and `_MovementList` "live" mode; "history" mode has no icon). It is not a Floor Monitoring view, and it lists only students with movements |
| Student profile header | `Views/Students/_StudentHeader.cshtml` | |

**Reach** [V `HealthNotices.cs` 296–320]:
- the StudentRecords staff rule (everyone);
- Student Affairs `RecordsView` holders (their students);
- homeroom and co-teachers of the current year (`ClassTeachingAssignments`);
- the floor team (`FloorStaffAssignments` / `FloorStaffClasses`);
- a verified Super Admin.

**No subject-teacher reach**: the timetable has no teachers.

### 5.5 Health documents [V `Services/StudentAffairs/StudentDocumentService.cs`, `AdmissionService.cs`]
- Student Affairs lists carry `ContentProtected` for health / not-assessed types; metadata stays visible (O13) (line 52, 172).
- `UploadAsync` refuses a file for not-assessed (line 215) and health (216) types; paper "received" still works.
- `OpenAsync` returns null for protected types (line 334).
- `AdmissionService` calls `_clinicFiles.MoveFromApplicationAsync(app.Id, studentId, app.Number, ct)` inside enrolment (line 651).
- Permission 56 checked in `HealthDocuments.cs` 159; the upload form shows on `Views/StudentAffairs/Admission.cshtml` 221 only for 56 holders.

### 5.6 Migration [V file; application R]
`20261213221647_HealthClinicPhase1bRecords`: adds `IsHealthDocument` and tables `StudentHealthProfiles`,
`HealthConditions`, `HealthRecordChanges`, `ClinicFiles`. Down refuses (THROW 50002) while 1b data exists [D]. Applied only
to `SchoolManagementDb_TestsErp` by the fixture [R]. **Not on live** [D, R].

### 5.7 Tests and checks
| Claim | Status |
|---|---|
| 1,057/1,057 full suite, 5 min 56 s, no failures | [R]; static count of test cases = 1,057 [V] |
| 177/177 focused (Health & Clinic + Student Affairs) after the last change | [R]; consistent with the build times (test DLL rebuilt 02:46, after the last source edit at 02:45) [V timestamps] |
| `HealthClinicRecordsTests.cs` 16, `HealthClinicPagesTests.cs` 3 | [V] |
| 68 browser page views at 375/768/1024/1366 px; no console errors; print stylesheet bug found and fixed | [R]; scripts were in a previous session's scratchpad (not in the repo) |
| `has-pending-model-changes` = none | [R] |
| Phase 1a migration files unchanged (MD5s listed in the report) | [R] |

### 5.8 Differences between implementation and blueprint (for owner review)
1. Notice placement "Floor Management class views" was implemented as the Floor Audit movement table [V] (report interpretation 1).
2. "Class roster" = Class Details only; no icon on `/students` [V] (interpretation 2).
3. Break-glass still opens only the access-log/session path (interpretation 3) [V].
4. `RecordManyAsync` lives on a separate `ISensitiveAccessBatchLogger` so a 1a test pinning `ISensitiveAccessLogger` at two methods stays valid [R; interface V].
5. Fixture sets its own document types to not-health so existing Student Affairs tests run [V].
6. `ClinicFile.StudentDocumentId` links a health document to its Student Affairs checklist row (blueprint proposed the link on the clinic side; this is consistent) [V].

### 5.9 Residual issues reported after 1b — re-checked today
| # | Issue | Still present? |
|---|---|---|
| 1 | Interaction registry in memory (restart / second instance logs again) | **Yes** [V] |
| 2 | Student Affairs sees file names/notes of health documents (O13 risk) | **Yes, by owner decision** [V `ContentProtected` + metadata] |
| 3 | Subject teachers not reached (no timetable teachers) | **Yes** [V] |
| 4 | "Floor Management" placement = `_MovementTable` | **Yes** [V] |
| 5 | Class roster = Class Details | **Yes** [V] |
| 6 | No icon on general `/students` | **Yes** [V] |
| 7 | Break-glass opens the access log, not the record | **Yes** [V] |
| 8 | No upload path for an already-enrolled student's health document (owner decision; maybe permission 57) | **Yes**, no 57 exists [V] |
| 9 | Legal and security gates open | **Yes** [D] |

---

## 6. Activation gates G1–G15 [D blueprint §12.1] — none passed

| Gate | Requirement (short) | Owner |
|---|---|---|
| G1 | Hosting location/capabilities verified; cross-border licence; DB/backup encryption; key folder; certificate; migrate-on-publish (H-1…H-5, O19) | Owner + lawyer + IT |
| G2 | Licence/permit for sensitive health data (Law 151/2020, Decree 816/2025) | Owner + lawyer |
| G3 | DPO appointed and registered; clinic roles named; processing register | Owner |
| G4 | Consent wording per purpose (6, 7, 4 reviewed) and per scope code; eligibility/age rules (O5); lawyer-approved; paper forms | Owner + lawyer |
| G5 | Staff-notice legal basis (D8), incl. emergency-critical question Q-L3 | Lawyer + DPO |
| G6 | Production keys, custody, backup, **tested restore**, rotation; dev key refused | Owner + IT + DPO |
| G7 | Secure attachment storage on host; residual risk of existing type 6/8 files; O13 exposure | Owner + IT |
| G8 | Access logging and audit review working; G15 in place; notification channel (O16); log retention (O3) | DPO |
| G9 | Sign-in enforced explicitly (`Authentication:Enabled=true`) | Owner + IT |
| G10 | Breach procedure (72 h / immediate; individuals within 3 working days) | DPO |
| G11 | Medication governance: policy, signed standing orders, who may administer (Q17, Q19) | Doctor + principal |
| G12 | Retention periods (Q24) | Owner |
| G13 | Security review, migration rehearsal, access-matrix tests passed | Development |
| G14 | Independent cryptographic review accepted (reviewer **TBD**, not Claude) | Owner appoints |
| G15 | Individual Super Admin identity verified (personal accounts; shared account barred with real data) | Owner + IT |

`RealDataApproved` must stay **false** until every gate is recorded as closed.

## 7. Open items and legal questions [D §12.3–12.4]

| Item | Topic | Needed before |
|---|---|---|
| O1 | The logger saves the caller's pending changes | Any change to the logger |
| O2 | No database trigger on the access log (not approved) | Separate review |
| O3 | Access-log retention | G8 |
| O5 | Guardian eligibility, under-15 rule, 15–18 self-consent | G4 |
| O6 | **Who approves an `AttendanceExcuse`** (a: clinic acceptance; b: Attendance; c: Student Affairs) | **1e** |
| O7 | **Excuse the rest of a "sent home" day?** (a: ClinicSentHome excuse; b: none) | **1e** |
| O8 | **Pickup person must be known to create the dismissal request** (clinic names them, or Student Affairs completes it, which changes existing validation) | **1c** |
| O9 | D7 disclosure; which incident roles qualify (proposed: generic failure message; any role) | **1e** |
| O14 | **Per-student medicine counts**: clinical safety record (keep) or inventory (drop until Phase 2) | **1d** |
| O16 | In-app only security notification | G8 |
| O17 | Hosting checks H-1…H-5 | key ring, G1, G6 |
| O19 | Publish from `main` runs migrations | Before merging any clinic migration |
| O20 | **What may be recorded without a `ClinicRecords` consent** (interim: operational visit facts only; clinical fields refused) | **1c** |
| New (1b) | Health upload for an **already-enrolled** student: which permission (new, e.g. 57, or 21), consent first? | Owner |

Legal items: Q-L1 to Q-L9 (lawful basis, cross-border transfer, emergency processing without consent, 15–18
self-consent, which guardian consents, erasure vs retention, contracted doctor as processor, exclusion table, emergency
numbers). Research questions Q17–Q26 (Q23 answered by D11; Q22 partly by D8).

## 8. Remaining MVP (Phases 1c–1e) and boundaries

See `NEXT_WORK_PLAN.md` for the work breakdown. Boundaries:

**Phase 2 (not now):**
- vaccinations (purpose 8);
- communicable diseases and the absence follow-up of more than 2 days;
- screenings;
- care plans and activity restrictions;
- **medication stock via Inventory & Assets** (D10);
- per-student Floor Monitoring identification (D6, separate approval);
- clinic roster and daily log (HC-06, HC-110).

**Phase 3 (not now):**
- inclusion assessments;
- the guardian portal (no parent accounts exist);
- trip and emergency mode;
- growth, diabetes and seizure logs;
- counsellor referral patterns;
- the **staff health scope** (D11);
- the KPI dashboard.

**Not recommended:** billing, e-prescribing, government integrations.

## 9. How the clinic must behave (invariants to preserve in 1c–1e)

- Every service method calls `IClinicAccess.EnsureAsync`; controllers carry `[ClinicGate]`, `[StaffAccess(HealthClinic)]`, `[ClinicEnabled]` semantics.
- Unknown or out-of-reach ids return **404**, not 403.
- Clinical text only in clinic services, only after the consent gate (purpose 6 + `ClinicRecords`), encrypted with row-bound associated data.
- Log every clinical view, print, download or export **after** your own save, or inside your own transaction, never with unrelated pending changes.
- No clinical text in `DismissalRequest.Reason`, `ModuleActivities.Summary`, logs, notices or the incident indicator.
- PDFs: watermark ("CONFIDENTIAL · {user} · {time} · {ref}"), footer, development banner, `Print` log row (§6.7). **No watermark helper exists yet** [D §2.12].
- No hard delete; void/correct with reason; explicit enum numbers; check constraints; RowVersion; serials via `ISerialNumberService` (`CV`, `INJ`, `MAE`, `SLC`).
- Students only. No seeded drugs, standing orders, conditions or doses; THRYD never computes or suggests a dose.

## 10. Phases 1c–1e — built 2026-12-14 (summary; full record in `docs/erp/HEALTH_CLINIC_PHASE1C_1E_REPORT.md`)

| Phase | Services | Controller(s) | Migration |
|---|---|---|---|
| 1c | `ClinicSettings.cs`, `ClinicVisits.cs` (+ `ClinicPresenceService`) | `HealthClinicVisitsController` (`/clinic/board`, `/clinic/visits…`, `/clinic/settings/clinic`) | `20261214043448_HealthClinicPhase1cVisits` (Down guarded, THROW 50003) |
| 1d | `ClinicMedications.cs`, `ClinicInjuries.cs` (+ `InjuryIncidentLinks`), `ClinicSickLeave.cs`, `ClinicCareCommon.cs`; Attendance-owned `Services/AttendanceExcuses.cs` | `HealthClinicCareController` (`/clinic/medications…`, `/clinic/injuries…`, `/clinic/sick-leave…`, `/clinic/pick/{kind}`, `/clinic/students/{id}/photo`); `AttendanceExcusesController` (`/attendance/excuses`) | `20261214050628_HealthClinicPhase1dCare` (Down guarded, THROW 50004) |
| 1e | `ClinicPrint.cs` (`ClinicPrintMarks` watermark + footer), `ClinicOverview.cs` (S0 counts), `ClinicInjuryService.PdfAsync` | `HealthClinicReportsController` (`/clinic/students/{id}/emergency-card`, `/clinic/daily-log[/pdf]`, `/clinic/reports[/pdf]`); `/clinic/injuries/{id}/pdf` | none |

Rules added (keep them):
- **request ≠ departure**: a send-home creates a Student Affairs dismissal request (Channel = Clinic), and the visit closes only when Student Affairs records Released;
- no automatic attendance change anywhere: return to class confirms the movement only, and excuses are Pending until a verified Super Admin approves (O6 interim);
- MAR is append-only: a correction is a new row plus an automatic error report; one record per scheduled dose and per submission (unique indexes);
- controlled-medicine administration is unavailable until a procedure exists;
- the activity log carries numbers and kinds only, never typed reasons or notes;
- every print, export and download is logged, built in memory, sent `no-store` as an attachment and never stored.

Lesson register: a times-only clinic presence chip (`IClinicPresenceService.ForStudentsAsync`); no Excused suggestion and no automatic alert clearing (blueprint E.2/E.3 left for the owner).

Interim choices for owner review: O6 (Super Admin approves excuses), O7 (no sent-home excuse), O9 (any incident role; one refusal message), controlled-medicine administration unavailable, lesson-register E.2/E.3 not built. Not built (documented): emergency-card photo, "Left early (clinic)" lesson label, "Absent (excused – medical)" labels outside alerts.
