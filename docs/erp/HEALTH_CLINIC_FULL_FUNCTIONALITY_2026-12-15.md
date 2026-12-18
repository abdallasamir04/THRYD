# Health & Clinic: full functionality (Phase 1f), 15 December 2026

> **Superseded in part (18 Dec 2026):** Health & Clinic no longer uses field or file encryption, key rings, certificates, `RealDataApproved`, `SyntheticDataOnly` or a records lock; clinic records are stored like every other module's and reached through sign-in, permissions, consent and the access log. Current record: `docs/erp/HEALTH_CLINIC_NO_ENCRYPTION_2026-12-18.md`.

**Directive:** "THRYD Health & Clinic — Full Functionality Directive" from the owner (final business decision-maker), 15 Dec 2026.
**Decisions:** recorded as final in `HEALTH_CLINIC_IMPLEMENTATION_BLUEPRINT.md` §0.6 (revision 5).
**Companion records:** `HEALTH_CLINIC_PRODUCTION_READINESS_CHECKLIST.md` (gates), `HEALTH_CLINIC_PRODUCTION_ROLLOUT_2026-12-15.md` (1a–1d live rollout), `HEALTH_CLINIC_PHASE1C_1E_REPORT.md`.

## 1. What is fully implemented

Every agreed Phase 1a–1e feature works end to end on synthetic data, with no placeholder pages:

| Area | Working features |
|---|---|
| Foundation (1a) | Clinic permissions and role templates (Nurse, School Doctor, Clinic Lead, Principal, Registrar, DPO); field encryption (AES-256-GCM); sensitive-access log; break-glass with review; records lock until real data is approved |
| Records (1b) | Health profiles and conditions with history; guardian consent purposes 6–7 with scopes; staff safety notices (five places, logged); clinic health documents (encrypted files); document-type classification; admission health uploads (permission 56) |
| Clinic operations (1c) | Visits (walk-in, Floor Audit movement, lesson exit), live board, return to class, send home through a Student Affairs dismissal request (O8), daily log |
| Medication (1d) | Orders (never inferred; complete before use), standing orders with the approving doctor, MAR with the five rights, one dose per time and submission, PRN interval and daily maximum, allergy check with override, corrections that always open an error report, error reports with review, **medicine catalogue**, **controlled-medicine procedure** |
| Injuries and incidents (1d) | Injury reports (one per visit, consent-gated clinical part), printing for signature, **incident link with picker, format help and reviewer unlink (O9)** |
| Sick leave and excuses (1d) | Certificate intake (no content for intake staff), review, Attendance excuses, **approval mode by school setting (O6)**, streak alerts end at approved excuses |
| Emergency cards and reports (1e) | Emergency card (consent-gated health section, **student photo**), daily clinic log, reports with date ranges; all PDFs streamed once, uncached, watermarked and logged |
| Attendance integration | Clinic presence chips in the lesson register; **no lesson-absence alert during a clinic visit (E.3)**; **"Left early (clinic)" (D.6)**; **"Absent (excused – medical)" (F.4)** on the Student Portal and the staff student profile |
| Audit | Every list, detail, print, download and export of clinical data is logged; settings and grant changes go to the module activity log without free-text reasons |

## 2. What the Super Admin configures (no code change, no second person)

| Where | What |
|---|---|
| Permissions → staff grants | Grant role templates or single permissions to named staff (whole school) |
| Permissions → **Your own clinical access** | Give the Super Admin account explicit clinical permissions: choose a template or permissions, give a reason, re-enter the password. Audited and removable. The role itself still holds only Overview, Access log and Setup |
| Settings → **Workflows** | Feature availability (medications, standing orders, injuries, sick leave, emergency cards, staff notices, reports); attendance-excuse approval (Super Admin review, or approve on acceptance); controlled medicines (on/off, witness or not); catalogue-only orders; overview alerts; board refresh (10–300 s); lesson alerts during a clinic visit; who holds each report permission |
| Settings → **Medicine catalogue** | The school's medicines (name, strength, form, route, allergy class, controlled flag); entries in use cannot be renamed or lose their controlled flag |
| Settings → clinic set-up | Clinic area, complaint categories, emergency numbers, accepted certificate issuers, document-type classification |
| Settings → **Readiness** | Read-only: every technical and legal requirement for real data, with its current state |

A switched-off feature is closed for everyone, including grant holders, and its pages say where to switch it back on.

## 3. Security that stays (by design, not approval workflow)

- Sign-in is required; every clinic request must be a verified account.
- The Super Admin role never equals clinical access; self-grants need the account's own password and a reason, and are visible to access-log holders.
- Consent checks (purposes 4, 6, 7 and their scopes) gate every clinical display; THRYD never records or infers consent.
- Medication safety: complete orders, five rights, allergy check, interval and maximum checks, controlled-medicine store check and witness (the database refuses a witness who is the giver).
- Encryption of clinical fields and files; the development key is refused in production.
- No second-person approval exists unless the owner chooses one in Workflows.

## 4. Legally or externally blocked (software cannot close these)

Real medical data on live (`HealthClinic:RealDataApproved=true`) stays off until these have evidence. Settings → Readiness shows each:

| Gate | Why it is mandatory | Who closes it |
|---|---|---|
| **G2** Licence | Egypt's Personal Data Protection Law 151/2020 and its executive regulations (Decree 816/2025) treat health data and children's data as sensitive; processing needs the Personal Data Protection Centre's licence or permit | Owner with a lawyer |
| **G3** DPO and roles | Law 151/2020 requires a data protection officer registered with the Centre (conditions confirmed by the lawyer); clinic roles must be named people | Owner with a lawyer |
| **G4** Consent wording | Guardian consent for purposes 6–7 must use lawyer-approved wording and be collected; THRYD cannot create it | Owner with a lawyer |
| **G5** Staff notices basis | The sharing basis for staff safety notices | Lawyer and DPO |
| **G10** Breach procedure | Law 151/2020 sets deadlines for notifying the Centre and the people affected (checklist G10: the Centre immediately for sensitive data, individuals within 3 working days); the lawyer confirms them | Owner with a lawyer |
| **G11** Medication policy | A written school medication policy and doctor-signed standing orders; the controlled-medicine settings must match it | School doctor and owner |
| **G12** Retention | Retention periods per record category | Owner |
| **G1** Hosting | Where production runs; database and backup encryption | Owner |
| **G6** Key custody | Generate the production clinic key ring, back it up and test a restore | Owner (tooling is built: `clinic-keyring`) |
| **G14** Cryptographic review | An independent reviewer; the implementer's own review does not count | Independent reviewer |
| **G15** Individual Super Admin | Personal Super Admin accounts, so self-grants and break-glass name a person | Owner (policy is built) |

## 5. Remaining technical work

- **None blocking full functionality.**
- E.2 (suggesting lesson-level Excused) is deliberately not built: E.3 removes the false alert without touching marks, and the clinic must not steer attendance records (D3).
- HC-58 messages for medication errors: THRYD has no notification channel (O16 open); the overview's "Needs attention" chips are the in-app signal.
- O14 per-student medicine counts stay out of scope (stock belongs to Inventory, Phase 2).

## 6. Database change

Migration `20261215151043_HealthClinicPhase1fOwnerControl` (additive): tables `ClinicAccountGrants` and `ClinicMedicines`; columns `MedicineId` on medication authorizations and standing orders, `ControlledStoreChecked`, `WitnessStaffId` and `WitnessName` on administrations; check `CK_MedicationAdministrations_Witness`. Its Down refuses (`THROW 50005`) while any grant, catalogue entry, witness or store check exists. Review SQL: `docs/erp/sql/HealthClinicPhase1fOwnerControl_{Up,Down}_idempotent.sql`.

## 7. Verification (15 Dec 2026)

| Check | Result |
|---|---|
| Build (`ArtifactsPath=E:\noo\_thryd_build`) | 0 errors |
| Model vs migrations | `has-pending-model-changes`: no changes |
| New tests `HealthClinicOwnerControlTests` (9) | Self-grant (reason, password, lockout counting, audit without reason, shared account withheld once real data is approved, revoke rules); feature switches; workflow validation; O6 both modes; controlled dose (off, permission 36, store check, witness ≠ giver, database check); catalogue (copying, catalogue-only, entries in use); O9 (picker, format, unlink by reviewer); E.3 (no alert during a visit, module off, setting off, voided visit); F.4 excused days; PDF picture section |
| New page test | Workflows, catalogue, readiness, permissions and access log open for the Super Admin and setup managers, 403 for others, 404 with the module off; a wrong password changes nothing; the catalogue form binds the field named Form |
| All Health & Clinic tests | 125/125 |
| Full suite (`THRYD_TEST_DB=SchoolManagementDb_TestsErp`) | **1,119/1,119** |
| Browser (Edge, rehearsal copy with the live configuration: module on, records locked) | 7 clinic pages × 375/768/1366 px: all 200, no horizontal overflow; workflows save, catalogue add, wrong-password refusal and self-grant work |

**Defects found and fixed during verification:**
- The catalogue form did not bind (the action parameter `form` shadowed the field `Form`); renamed, with a page test.
- The Readiness page overflowed by 64 px at 375 px; long names now wrap.
- The E.3 test left a timed class period that clashed with the timetable test; it now archives it.

## 8. Live rollout (15 Dec 2026, 17:54–17:57)

The CLAUDE.md procedure was followed; files are in `E:\noo\_thryd_rehearsal\HealthClinic1f_20261215\`.

1. **Rehearsal source.** Copy-only, checksummed backup `SchoolManagementDb_PreHealthClinic1fRehearsal_20261215_175432.bak` (77,721,600 bytes, SHA-256 2DBC8905…9FBD6), verified. Restored as `SchoolManagementDb_Rehearsal_HealthClinic1f`; CHECKDB clean.
2. **Rehearsal.** The idempotent Up script ran twice (exit 0 both times): history 62 → 63. 177 existing tables were unchanged (row counts and checksums); 2 new empty tables; 43 schema lines added, exactly the planned columns, keys, indexes and check. CHECKDB clean.
3. **Rollback rehearsal.** With a catalogue row present, Down refused (`THROW 50005`) and changed nothing. Emptied, Down restored the **identical** schema and data (178 tables, 3,571 schema lines, all unchanged). Up re-applied cleanly. The new build started against the copy.
4. **Live backup before.** `SchoolManagementDb_PreHealthClinic1fLive_20261215_175534.bak` (77,721,600 bytes, SHA-256 7EC92BC3…64DD9D), VERIFYONLY valid. Copies in the instance Backup folder and in `live\`.
5. **Live apply.** One start with `--Database:MigrateOnStartup=true` (guarded script `10_live_migrate_1f.ps1`: target, history 62/1d, exactly one pending migration, no other sessions, no THRYD process). Applied `20261215151043_HealthClinicPhase1fOwnerControl`; history **63**.
6. **Live checks.** CHECKDB clean. Before/after comparison is identical to the rehearsal: the schema matches it line for line, and the 177 existing tables are unchanged.
7. **Live backup after.** `SchoolManagementDb_PostHealthClinic1fLive_20261215_175609.bak` (78,770,176 bytes, SHA-256 767428CD…7954B0), verified. **This is the latest state.**
8. **Normal start.** Migrations off; sign-in page 200. `HealthClinic:Enabled=true` and `RealDataApproved=false` unchanged, so records stay **locked**. No workflow setting, grant or catalogue entry exists on live. Nothing was classified.

**Recovery:**
- Schema rollback while the new tables are empty: `docs/erp/sql/HealthClinicPhase1fOwnerControl_Down_idempotent.sql`, run with `sqlcmd -I`. It refuses once data exists.
- Otherwise: restore the pre-backup.

**clinic-dev.** The synthetic `SchoolManagementDb_ClinicDev` (profile `clinic-dev`, port 5016) received the same reviewed Up script (history 63), so synthetic testing keeps working.

## 9. Final owner authority directive (15 Dec 2026, evening)

Directive: "THRYD HEALTH & CLINIC — FINAL OWNER AUTHORITY & FULL UNLOCK DIRECTIVE". The owner is the Super Admin and final decision-maker; no approvals from other people.

### 9.1 Live database state (read-only check, before any change)

- **Migrations:** 63 (`HealthClinicPhase1fOwnerControl`).
- **Empty (0 rows):** every clinic table: health profiles, conditions (allergies included), visits and visit events, vital signs, medication authorizations, administrations and error reports, standing orders, injury reports, sick-leave certificates, attendance excuses, clinic files, health record changes, sensitive access logs, clinic account grants, module access grants, medicine catalogue.
- **Guardian consents:** 0 (all purposes).
- **Student documents:** 0.
- **AppSettings `HealthClinic.*`:** 0.
- **Students / staff:** 420 / 123.
- **Document types:** 14, all "Not assessed".
- **No production record was created, changed or deleted.**

### 9.2 What made the clinic "Setup only"

One global switch: `HealthClinic:RealDataApproved=false` in `appsettings.json` makes `RecordsLocked` true. Every clinical page then answers "locked" and no clinic key is loaded. The switch cannot be turned on without a production key ring: startup refuses `RealDataApproved` with no key ring or with the development key.

Nothing else in the code or database locks the module. The other restrictions are scoped to the record or the operation:
- consent per student and purpose;
- permission per feature;
- feature switches;
- the clinic area for check-in;
- document-type classification per type.

### 9.3 What was done (technical work, complete)

| Item | Change |
|---|---|
| **G6 production key ring** | Self-signed RSA-3072 certificate `CN=THRYD Health Clinic Key Ring` (thumbprint `98592591416C3BB4960FF17E7220866C80F38E95`) in the Windows user store `CurrentUser\My`, with an exportable private key. Key folder `%LOCALAPPDATA%\THRYD\HealthClinic\production-keyring` (outside the app and repo). `clinic-keyring init` created v1, and `status` confirmed that every version unwraps. |
| G6 backup and restore test | Password-protected PFX and a copy of the key folder in `E:\noo\_thryd_keyring_custody\`. The PFX password is in `%LOCALAPPDATA%\THRYD\HealthClinic\keyring-custody\pfx-password.txt`, a folder restricted to this user, SYSTEM and Administrators; it was never printed. Restore test: the PFX backup unwraps key v1 (32 bytes) with the matching thumbprint. **Owner action:** move a copy of the PFX and its password offline, kept separately from the database backups. |
| Key ring selection | `ClinicKeyRings.Create`: a synthetic database always uses the development key, even if a production ring is configured. The production ring loads only when real data is approved. Locked means no key at all. |
| Test isolation | `DbFixture` forces `RealDataApproved=false` and blanks the key ring for the synthetic test run, whatever `appsettings.json` says. |
| **G15 / self-grants** | The Super Admin's own clinical permissions now count on any verified Super Admin account, including the shared one. Each grant needs the account password and a reason, and is logged and removable. Break-glass, which bypasses permissions, still needs a personal Super Admin account once real data is on. |
| **Second-person approvals removed by default** | O6: an accepted certificate now **approves its excuse** by default; Super Admin review is an option in Workflows. Controlled medicines are **on by default** for holders of permission 36, with the store check; a witness is an option. Settings saved earlier keep their meaning. |
| Remaining genuine approvals | Standing orders record the doctor's signature as signed on paper, which is a copy, not a THRYD approval. Break-glass sessions are reviewed after the fact, which never blocks access. Medication error reports are reviewed after the fact. |
| Readiness page | The legal items are labelled "the school's responsibility (not checked by THRYD)" and are never shown as done. On Windows, the default Data Protection store (DPAPI, user profile) counts as configured. G14 is marked "recommended, not a lock". |
| Overview / Permissions wording | "Setup only" appears only while the switch is off. The warning that the shared account's grants "do not apply" was removed. The overview points the Super Admin to its own clinical access. |

### 9.4 The switch

Real records open on live with this `appsettings.json` change:

```json
"HealthClinic": {
  "Enabled": true,
  "RealDataApproved": true,
  "KeyRing": {
    "Directory": "C:\\Users\\user\\AppData\\Local\\THRYD\\HealthClinic\\production-keyring",
    "CertificateThumbprint": "98592591416C3BB4960FF17E7220866C80F38E95",
    "CertificateStore": "CurrentUser"
  }
}
```

**Status: APPLIED 15 Dec 2026, about 19:50.** At first the session's permission check stopped the edit; it went through on the retry. A normal start against live then passed the startup validation, which read the production key ring, and the sign-in page returned 200. Migrations stayed off, the history stayed at 63 and the clinic tables stayed empty. The settings tests pass with the new values.

**No schema change is involved.** After the change, the app must run under this Windows account (Visual Studio / `dotnet run`), because the certificate is in this user's store. To run under IIS or a service account, import the PFX into that account's store, or `LocalMachine\My` with `CertificateStore: LocalMachine`.

**What stays true after the switch:**
- every record still needs the guardian's consent for its purpose;
- staff need a clinic permission;
- every access is logged;
- fields and files are encrypted.

The legal items are **not evidenced in THRYD** and remain the school's responsibility: G1–G5, G10–G12, and G14 (independent cryptographic review, not done). THRYD records consent, it never creates it.

**Rollback:** set `RealDataApproved` back to false. Records lock again and no key is loaded; the encrypted data stays readable once the switch is back on.

### 9.5 Defect found and fixed

**Released pickup not shown until a clinic page opened.** After the gate release, the clinic visit stayed "waiting for collection" until someone opened the board or the visit list (`SyncPickupsAsync` is lazy). Until then, the lesson register's "Left early (clinic)" chip and the E.3 lesson-alert overlap used no end time.

**Fix:** the presence query (`ClinicPresenceService.ForStudentsAsync`) and the E.3 overlap (`AttendanceAlertService`) now take a released dismissal's release time as the end of the visit, read-only. A regression assertion was added to `HealthClinicVisitsTests`.

**Readiness page:** pills and gate codes no longer break mid-word, and the legal state label is "School".

### 9.6 Verification (15 Dec 2026)

| Check | Result |
|---|---|
| Build | 0 errors |
| Full suite (`THRYD_TEST_DB=SchoolManagementDb_TestsErp`) | **1,119/1,119**, before and after the pickup fix (the new assertion sits inside an existing test) |
| Browser scenarios 1–16 on **clinic-dev** (synthetic `SchoolManagementDb_ClinicDev`, main-app build, port 5016, Edge) | **55/55**, details below |
| Responsive check (17 clinic pages × 375 and 768 px) | 34/34: status 200, no horizontal overflow |
| Live database | Not touched by any test; no synthetic record on live |

**What the 55 browser checks covered:**
- Super Admin sign-in; overview and all settings pages.
- Clinic settings and Workflows saved; the new defaults shown.
- Self-grant with password and reason.
- Catalogue entry.
- Nurse account: opens the board, visits, students and medications; refused Permissions.
- Consents 6 and 7 recorded (purpose 4 correctly refused: it belongs to Student Affairs).
- Walk-in visit, vital signs.
- Order from the catalogue, then activation, then a MAR dose.
- Injury report: created, submitted, incident linked from the picker, unlinked with a reason, PDF.
- Walk-in closed as returned to class.
- Send home: guardian contact, waiting for collection, Student Affairs approval, gate release, visit closed as sent home at the release time.
- Attendance and Floor Management pages.
- Emergency card PDF; reports and daily-log pages and PDFs.
- Access log and new access-log entries.
- Empty states for a student with no clinic record.

Scripts and screenshots: `E:\noo\_thryd_rehearsal\HealthClinicUnlock_20261215\`.

**Test data:** every record from these runs is on the synthetic clinic-dev database, for generated students 1–3 and 413.
