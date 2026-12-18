# Health & Clinic Phase 2: the complete school clinic (clinic day), 16 Dec 2026

> **Superseded in part (18 Dec 2026):** Health & Clinic no longer uses field or file encryption, key rings, certificates, `RealDataApproved`, `SyntheticDataOnly` or a records lock; clinic records are stored like every other module's and reached through sign-in, permissions, consent and the access log. Current record: `docs/erp/HEALTH_CLINIC_NO_ENCRYPTION_2026-12-18.md`.

Directive: "THRYD — Complete School Clinic Implementation" (spec `العيادة المدرسية في THRYD.html`). Phase 2 builds on the Phase 1a–1f foundation: consent gates, encrypted fields and files, the access log, visits, medication records, injuries and sick leave all stay as they are.

**Database status first (updated 16 Dec 2026, 14:30):**
- **Live `SchoolManagementDb` is migrated to 64** (`HealthClinicPhase2ClinicDay`) under the owner's rollout directive. The migration was applied at 14:25 by one app start with `--Database:MigrateOnStartup=true`, after a rehearsal, a rollback rehearsal and a verified backup. The record is §10.
- The live schema is byte-identical to the rehearsed schema. All 180 existing tables are unchanged except the migration history, and CHECKDB is clean.
- The clinic is configured from facts already in THRYD (§10.4). Automatic migration stays off.

## 1. What was built (13 screens)

| Screen | URL | Who (server-side permission) |
|---|---|---|
| Clinic today (dashboard) | `/clinic/today` | Overview view (names only with Board view) |
| Live queue | `/clinic/queue` | Board view; changes need Queue manage |
| Reception (check-in, extended) | `/clinic/visits/new?studentId=` | Visits log |
| Nurse assessment | `/clinic/visits/{id}/assessment` | Assessment record |
| Doctor consultation | `/clinic/visits/{id}/consultation` | Consultation record / amend, plus a verified Doctor profile |
| Medication (orders, doses, reactions) | `/clinic/visits/{id}/medication` | Prescribe (verified doctor) / Administer |
| Medical photos | `/clinic/visits/{id}/photos` | Photos capture / view / manage |
| Discharge (class, guardian, hospital) | `/clinic/visits/{id}/discharge` | Discharge return / collection, Referral manage |
| Emergency | `/clinic/visits/{id}/emergency` | Emergency manage |
| Observation & beds | `/clinic/observation` | Observation manage |
| Medicine stock | `/clinic/stock` | Stock view / manage |
| Guardian notifications | `/clinic/notifications` | Notifications view / send |
| Staff & duty | `/clinic/staff` | Staff manage, Duty check-in, Credentials verify |
| Facilities & setup | `/clinic/setup` | Setup manage |
| Student clinic history | `/clinic/students/{id}/history` | History view (logged) |
| Clinic register and export | `/clinic/register` | Reports view / export (logged) |
| Follow-ups | `/clinic/follow-ups` | Follow-ups manage |

All screens:
- use `thryd-system.css` plus `health-clinic.css`, with Arabic labels next to the English titles;
- are responsive at 375, 768 and 1366 px;
- are keyboard reachable, with visible focus.

The dashboard, queue and observation refresh in place (`wwwroot/js/clinic-day.js`). Each refresh is skipped while the tab is hidden, while someone is typing in the area, or while a panel is open.

### Functional summary

**Clinic setup.** One clinic profile holds:
- name, code, description, room and phone;
- working days and hours, with a status override (open, closed, emergency only…);
- emergency contact, ambulance number, nearest hospital and the emergency procedure;
- waiting places, the observation interval and the waiting alert.

Equipment and facilities have condition, essential flag and check dates. Observation beds are managed here, and capacity is the number of beds. Guardian message templates exist in AR and EN.

Vital-sign alert ranges start empty ("not configured"). THRYD flags nothing until the school doctor enters values.

**Staff roles.** Doctor, Nurse, Assistant, Clinic Manager and First Aid are clinic profiles on existing staff members.
- Credentials (licence number, issuer, expiry) are "Unverified" until another person records "Verified against the document", with a note of what was checked.
- Nobody verifies their own credential.
- Changing the licence, issuer, expiry or role resets the credential to Unverified.
- An expired licence is not verified.

**Duty.**
- Shifts can be planned, marked absent (with a replacement) or cancelled.
- Check-in and check-out: one open check-in per person.
- "On duty now" comes only from actual check-ins, never from planned shifts.
- The dashboard and queue flag when no doctor or no nurse is checked in.

**Reception.** Picking a student shows:
- photo, ID, class and age;
- guardians and pickup permission;
- allergy and health alerts, gated by consent and permission.

The form records:
- urgency;
- who sent the student and the referring teacher;
- whether the student was escorted, and the origin;
- the 16 standard reasons and a reception note. These last two only with clinic-records consent; without it, only operational facts are kept.

A second active visit for the same student is refused.

**Live queue.**
- The 10 stored stages plus "On the way" (from Floor Management) make the 11-step lifecycle.
- Staff can set these steps by hand: Waiting, Nurse assessment, Waiting for doctor, With doctor, Treatment, Ready for discharge. Observation, Waiting for guardian, Hospital referral and Completed follow the real events.
- Nurse and doctor assignments, waiting time and waiting alerts.
- Emergencies first, then urgency, then arrival.
- Every change is a step-log row.

**Urgency.**
- Four levels: Routine, Needs attention, Urgent, Emergency.
- Raising is free; lowering needs a reason. All changes are logged.

**Emergency workflow.**
- "Declare emergency" sets the urgency, the responsible person and the time. Timed actions are then recorded: ambulance called, guardian called, CPR, AED, and so on.
- The emergency basis lets clinical recording go ahead without consent during a declared emergency, with who, when and why.
- A closing review is recorded.
- The page always shows tap-to-call links: the configured ambulance number, or 123 (Egypt national ambulance) when none is configured. Nothing in THRYD blocks calling.

**Nurse assessment.**
- Complaint, symptoms, onset.
- Vitals: temperature, pulse, respiratory rate, blood pressure, SpO₂, weight, pain score.
- AVPU, visible injury, observations, urgency and decision.
- Plausibility limits apply. Readings outside the school's configured ranges need an explicit confirmation.
- The configured emergency procedure is shown. No AI diagnosis or suggestion exists anywhere.

**Doctor consultation.**
- A draft, then a final record.
- After finalizing, every change is an amendment with a reason. The earlier values are kept in `ConsultationRevisions`.
- Row-version concurrency: a stale form is refused.
- Requires an active, verified, unexpired Doctor profile linked to the signed-in account. The Super Admin role never counts.

**Medicine catalogue.** New fields:
- brand, active ingredient, category, storage;
- antibiotic flag;
- dose unit, maximum single dose, maximum daily dose, minimum interval and low-stock level.

All values are entered by the school doctor; THRYD never suggests a dose.

**Orders.** Doctor prescription, standing order and guardian authorization are separate bases. A consent is never a prescription.

**Safety checks.**

| Check | Rule |
|---|---|
| Allergy | Blocks the order. Only a verified doctor with the override permission can continue, and must give a clinical reason. |
| Duplicate active ingredient | The same ingredient already ordered today must be acknowledged. |
| Single dose | Above the catalogue's maximum single dose: refused. |
| Daily maximum | A hard stop at administration; no override. |
| Minimum interval | Only someone with the override permission can give the dose, with a reason. |
| Interactions | Only from the school doctor's pair list (`/clinic/stock`, Interactions); acknowledgment required. |
| Consent | StandingMedication consent (or the emergency basis) is needed for doctor and standing orders; checked again at each dose. |
| Expired stock | Never given. |
| Out of stock | The dose is refused; it is recorded as "unavailable". |
| Antibiotic or controlled medicine | Needs a verified doctor's prescription (or the prescription on a guardian authorization); never a standing order. |
| Overrides | Every override is stored with who, when and why. |

**Administration.**
- Five rights, plus how identity was confirmed.
- Outcomes: given, given late, refused, omitted, unavailable, vomited, error.
- One record per submission key.
- An adverse reaction raises a follow-up, escalates urgency when severe, and prepares a guardian message.

**Stock.**
- Batches with expiry.
- Movements: receipt (expired refused), issue, adjustment, damaged, expired, reconciliation count and history.
- Alerts: low, expiring within 30 days, expired.
- Deduction is atomic: `UPDATE … WHERE Balance >= qty` inside the dose transaction.
- The balance never goes negative.
- Only one issue per administration.
- Corrections are compensating reversals; nothing is deleted.
- First-to-expire batch first.

**Photos.**
- Camera or upload, with a preview. The page re-encodes camera photos through a canvas.
- The server removes JPEG APP1–13/15 and COM, and PNG eXIf/tEXt/iTXt/zTXt/tIME (EXIF, GPS, XMP, IPTC, comments).
- Files are stored encrypted outside wwwroot through `IClinicFileStore` and served only through `/clinic/photos/{id}`, with `no-store`.
- Capture, view and manage are separate permissions. Every view and download is logged.
- No public URL. Photos never appear in notifications, exports or the register.
- Consent: the health-data consent must cover the new "medical photographs" use. Without it, a photo is allowed only during a declared emergency, with a reason.
- Retention defaults to 5 years (AppSetting `HealthClinic.PhotoRetentionYears`).
- A legal hold blocks removal.
- Secure deletion of expired files overwrites them with random bytes, then deletes them. The row stays.

**Observation beds.**
- One open session per bed and per student (filtered unique indexes).
- Readings at the configured interval (default 15 minutes), with "due" highlighting.
- Ending the session sends the bed to Cleaning.
- A visit cannot be closed or discharged while its bed session is open.

**Guardian notifications.**
- AR/EN templates (default Arabic, option `HealthClinic:Notifications:DefaultLanguage`).
- The text never carries a diagnosis or a photo.
- States: Prepared, Pending, Sent to provider, Delivered (only when the provider confirms), Failed, Cancelled.
- Failures: up to 3 automatic attempts with backoff, run by the dispatcher every minute. Failures are counted on the dashboard.
- With no provider, the message stays Pending and the clinic records the manual phone call.
- Collection and hospital referral messages are marked "needs a response".
- Providers: only SMTP e-mail can be configured (`HealthClinic:Notifications:Email`). SMS, WhatsApp and the guardian portal exist as unconfigured channels that never pretend to send. **No credential was invented.**

**Discharge.**
- **A. Return to class:** closes the visit, confirms the Floor Management movement through the existing path (attendance follows its times), and optionally schedules a follow-up. Refused while a referral is open or the doctor said the student cannot return.
- **B. Guardian collection:** reason, call log, then the pickup request through the **existing Student Affairs early dismissal**: identity check and gate release stay there. The visit closes when the gate releases the student.
- **C. Hospital referral:** a recommendation with destination, transport, escort, ambulance and guardian details, and a printable referral (`/clinic/visits/{id}/referral/print`). The visit closes only when the departure is confirmed.

**History and reports.**
- Student history is gated by History view and logged. Clinical detail appears only with consent, or per visit under the emergency basis.
- The register shows filters, counts by urgency, outcome, reason, hour, medication, beds, notifications, stock and duty, and average wait and stay.
- The Excel export is logged and has no diagnosis or photos. Reasons are withheld without consent.

## 2. Reused, not duplicated

- Visit check-in, close and void, plus guardian contact.
- Floor Management movement return (`ConfirmReturnAsync`).
- Student Affairs early dismissal (`SendHomeAsync` → `DismissalService`).
- Consent gate (`HealthConsentGate`), with one new scope.
- Encrypted fields (`ClinicFieldCipher`) and files (`IClinicFileStore`, which gained `DestroyAsync`).
- Access log (`ClinicAccessRecorder`), activity log, `SaVersion` concurrency, the existing clinic tabs and student tabs, and the existing medicine catalogue page (new fields added).
- The Phase 1 `/clinic` overview, `/clinic/board` and `/clinic/reports` are kept; the new screens are linked from them.

## 3. New entities and the migration

Migration `20261215234022_HealthClinicPhase2ClinicDay`.

**24 new tables:**
- ClinicProfiles, ClinicFacilities, ClinicBeds;
- ClinicStaffProfiles, ClinicDutyShifts;
- ClinicVisitStepLogs, ClinicEmergencyActions;
- NurseAssessments, DoctorConsultations, ConsultationRevisions;
- ClinicMedicationOrders, ClinicMedicineInteractions, ClinicAdverseReactions;
- ClinicStockBatches, ClinicStockTransactions;
- ClinicAttachments;
- ClinicObservationSessions, ClinicObservationReadings;
- ClinicGuardianCollections, ClinicHospitalReferrals, ClinicFollowUps;
- GuardianNotifications, NotificationDeliveryAttempts, ClinicNotificationTemplates.

**New columns:**

| Table | Columns |
|---|---|
| ClinicVisits | 29 (stage, urgency, reception, assignment, emergency, discharge) |
| ClinicMedicines | 10 |
| ClinicVitalSigns | WeightKg |
| MedicationAdministrations | ClinicOrderId, IdentityCheck |

**Integrity:**
- 52 foreign keys, all NO ACTION: no cascade, no hard delete of clinical history.
- Check constraints on every enum and on the state rules ("delivered ⇔ delivered time", "departed ⇔ departure time and confirmer", "reversal ⇔ reverses").
- Filtered unique indexes (one open bed session per bed and per student, one open check-in per person, one issue per administration).
- Row versions on every editable record.

**Existing visits are backfilled.** Urgency becomes Routine. Stage is set from status: Observation → Observation, AwaitingPickup → Waiting for guardian, Closed or Voided → Completed, otherwise Waiting. Closed visits get DischargedAt = LeftAt.

**Review SQL:**
- `docs/erp/sql/HealthClinicPhase2ClinicDay_Up_idempotent.sql`
- `docs/erp/sql/HealthClinicPhase2ClinicDay_Down_idempotent.sql`

Run both with `sqlcmd -I`. A first draft used T-SQL boolean equality in three check constraints, which SQL Server rejects. The script failed to compile on ClinicDev with nothing applied, and the constraints were rewritten before anything ran.

## 4. Databases: what changed and what did not

| Database | Change |
|---|---|
| `SchoolManagementDb` (live) | **Migrated to 64 on 16 Dec 2026 at 14:25** after a rehearsal and verified backups; configured by `clinic-setup` (§10). |
| `SchoolManagementDb_ClinicDev` (synthetic) | Backup `SchoolManagementDb_ClinicDev_PrePhase2_20261216.bak` (instance Backup folder, `RESTORE VERIFYONLY` passed). Up script applied → 64 migrations, 195 tables; 8 existing synthetic visits backfilled. Browser verification added synthetic records only (see §6). |
| `SchoolManagementDb_ClinicDev_Phase2Rollback` (scratch) | Restored from that backup. Up → Down → Up → Up (no-op). Down returned exactly to the pre-migration counts (63 migrations, 171 tables, 280 check constraints, 697 indexes, 2,258 columns). Dropped afterwards. |
| `SchoolManagementDb_TestsErp` (tests) | Migrated by the test fixture. |

## 5. Tests

- `HealthClinicDayTests` (16 tests, service level, synthetic data): scenarios A–G as listed in the class summary, including:
  - two nurses giving the last tablet at once (exactly one succeeds, balance 0, one issue);
  - a failing provider tried 3 times and then no more;
  - "sent to provider" is never "delivered".
- `HealthClinicDayPagesTests` (2 tests, real HTTP with sign-in and antiforgery):
  - all screens render for the clinic team, and the live partials answer without the layout;
  - the queue POST works and a forged POST is refused;
  - the register export is uncached;
  - an Overview-only user gets 403 on every clinical screen, and the Super Admin gets 403 on consultation, medication, photos and history.
- Full suite: 1,137/1,137 (see §8).

## 6. Browser verification (clinic-dev only)

Script: `E:\noo\_thryd_rehearsal\HealthClinicPhase2_20261216\scripts\phase2.py`. It uses Edge through Playwright, with screenshots in `scripts\out\`. Result: 51/51 on the final run (see §8).

## 7. Applying to live (done 16 Dec 2026, see §10)

1. Restore the latest verified live backup to `SchoolManagementDb_Rehearsal_HealthClinic2`.
2. Run the Up script there with `sqlcmd -I`.
3. Run the Down script, then Up again (rollback rehearsal), and compare the counts.
4. Back up live (`BACKUP … WITH CHECKSUM`, `RESTORE VERIFYONLY`, copy, hash).
5. Start the app once with `--Database:MigrateOnStartup=true`, then return to normal starts.
6. Check: 64 migrations, existing visits have Stage ≠ 0 and Urgency ≠ 0, and `/clinic/today` opens.

## 8. Results

- **Full test suite: 1,137 / 1,137 passed** (`THRYD_TEST_DB=SchoolManagementDb_TestsErp`, 9 min 26 s), including the 18 new Phase 2 tests.
  - After the final icon and CSS fix, the 150 Health & Clinic and layout tests were rerun: 150/150.
- Fixed while testing:
  - **Access log:** the photo list, the visit medication page and the per-visit notifications list logged under the photo, order or notification record type with a *visit* id. A visit could then be mistaken for the photo or order with the same number. They now log against the visit.
  - **Partial views:** the Day views now reference their partials by full path.
  - **Production test:** one test asserted that live records stay locked. Since the owner opened them on 15 Dec, it now checks `RecordsLocked == !RealDataApproved`.
- **Browser (Edge, clinic-dev, synthetic): 51 / 51 checks passed on the final run.** The checks cover:
  - setup;
  - catalogue safety fields;
  - stock receipt, with an expired batch refused;
  - photo consent;
  - reception with the new fields, and the duplicate visit refused;
  - queue stage;
  - nurse assessment;
  - the Super Admin unable to record as doctor;
  - the emergency call link;
  - photo upload: metadata removed, served `no-store`, view logged;
  - observation start, reading, and the bed sent to cleaning and freed through the page;
  - return to class: visit closed, guardian message Pending;
  - the manual call recorded;
  - staff, dashboard, register export, history and follow-ups;
  - **18 screens × 375/768/1366 = 54 page views with no sideways scrolling**;
  - keyboard focus reaching the controls.
- After the screenshot review, 9 missing sprite icons were added and urgency pills no longer wrap.
- **Synthetic records added to ClinicDev** by the four browser runs:
  - a "School clinic (synthetic dev)" profile and bed "E2E bed A";
  - a catalogue entry "Synthetic analgesic P2 1612" with stock batches;
  - a consent including photographs for synthetic student 2;
  - three visits for student 2, with assessments, photos, observation sessions and guardian notifications;
  - the Super Admin's audited self-grant of the new permissions.
- Live check after all work: `SchoolManagementDb` still has 63 migrations (`HealthClinicPhase1fOwnerControl`).

## 9. Limitations and what the school must provide

- **Message providers:** SMS, WhatsApp and the guardian portal need a contracted provider and credentials (none invented). E-mail needs the school's SMTP host, sender and account. Until then, guardian messages are Pending and handled by phone.
- **Credentials:** each doctor's and nurse's licence must be checked against the original document (Egyptian Medical Syndicate / Nursing Syndicate) by someone other than the holder. Until then, no one can prescribe.
- **Clinical values:** vital alert ranges, catalogue dose limits, interactions and the emergency procedure are the school doctor's to enter. THRYD ships none.
- **Legal:** the photo retention period, hosting and data transfer have not been checked against Egyptian requirements (including Personal Data Protection Law 151/2020 and its rules on health data). THRYD does not claim compliance. These stay the school's gates (G1–G5, G10–G12, G14).
- **Photos:** EXIF is removed by segment and chunk removal. HEIC and other formats are refused, not converted.
- **Floor Management "On the way":** this stage comes from the existing movements. There is no separate "en route" screen.

## 10. Live rollout record (16 Dec 2026)

Owner directive: "Continue the THRYD Health & Clinic rollout and take it all the way to completion". Workspace: `E:\noo\_thryd_rehearsal\HealthClinicPhase2Live_20261216\` (`scripts\`, `reports\` for the rehearsal, `live\` for live). No Git commands were used.

### 10.1 Change made before the rehearsal: a rollback guard
The Phase 2 `Down` had no data guard, so rolling back after real use would silently drop clinic records. It now starts with `THROW 50006` when any of the 24 tables, or any Phase 2 column on an existing table, holds data. The earlier clinic migrations (50002–50005) do the same. After real use, roll back by restoring the pre-migration backup, never with `Down`. The review SQL in `docs/erp/sql/` was regenerated. `has-pending-model-changes` reports no changes.

### 10.2 Rehearsal (restored copies of live)
| Step | Result |
|---|---|
| R01 backup | `SchoolManagementDb_PrePhase2Rehearsal_20261216_133838.bak`, 79,818,752 bytes, VERIFYONLY valid, SHA-256 `D220CAD6…F187` identical in both copies |
| R02 restore | Two copies, each restored and checked with CHECKDB (clean) |
| R04 migrate | One start with the flag (`10_migrate_by_start.ps1 -Target Rehearsal`), 63 → 64, no `fail:` |
| R05 verify | 180 → 204 tables: 24 new, all empty. Every existing table is unchanged except `__EFMigrationsHistory`. 691 schema items added; 3 check constraints replaced by wider versions; 52 new foreign keys, all NO ACTION (the 48 cascading keys predate this migration). CHECKDB clean |
| R06–R08 rollback | Review SQL: Up, then Up again (no-op). The Up schema equals the app-start schema. Down returned schema **and data** to exactly the pre-migration state. Re-Up was identical again |
| R09 guard | On a copy of the synthetic ClinicDev with Phase 2 data, Down stopped with `Msg 50006` and nothing changed |
| R10 setup | `clinic-setup` preview, then `--apply`, on the copy |
| R11–R12 app | Production configuration (clinic on, real records, production key ring) on the copy. Browser check 90/90: anonymous users are sent to sign-in; the Super Admin is refused clinical pages until the audited self-grant; readiness correct; 19 clinic pages × 375/768/1366 with no sideways scrolling and no dev banner; export uncached; 14 other modules open; no console errors |

The three scratch copies were dropped afterwards; the backups are kept.

### 10.3 Live
| Step | Result |
|---|---|
| Pre-flight | No THRYD process, no session on live, 63 / `HealthClinicPhase1fOwnerControl` |
| L02 backup before | `SchoolManagementDb_PrePhase2Live_20261216_142519.bak` (SQL `Backup` folder, copy in `live\`): 79,818,752 bytes, CHECKSUM, VERIFYONLY valid, SHA-256 `5E02501C43EA4B62A93253CD33E892DC40F0FC357706177132A5101E54DCE856` identical |
| L03 migrate | One start with `--Database:MigrateOnStartup=true` (`10_migrate_by_start.ps1 -Target Live`). It refuses unless the live connection string, the 63-row history, exactly one pending migration, no sessions and no running app all match. Result 64 / `HealthClinicPhase2ClinicDay`, no `fail:` or `crit:` |
| L04 CHECKDB | Clean |
| L05 compare | Same as the rehearsal, including the history checksum. The live schema file is byte-identical to the rehearsed one |
| L06 configuration | `clinic-setup --apply` (§10.4) |
| L07 backup after | `SchoolManagementDb_PostPhase2Live_20261216_142657.bak`, 80,867,328 bytes, VERIFYONLY valid, SHA-256 `8557B890F976424F99D64D4FC0EBD42FA3E4B753F1A99CA52136CB5F36D289D5` identical; includes the configuration |
| L08 normal start | `http://localhost:5014` (the normal profile), no overrides. Migrations off, no `fail:` or `crit:`; the guardian-message dispatcher ran past a tick without error. Every clinic route answers and redirects to sign-in; a POST without sign-in is refused; static files 200. Stopped afterwards |
| L09 final audit | Since the migration, only `AppSettings` (+1), `ClinicProfiles` (+1), `ModuleActivities` (+2) and today's automatic attendance changed. No clinic visit, photo, staff profile or medicine exists on live |

**Attendance note.** The normal start ran THRYD's existing attendance jobs, which wrote today's automatic finalization: 420 student arrival records "Absent" by "Automatic finalization", 120 staff records at the cutoff, and alert events. Every earlier school day has exactly the same records, created at the first start of that day, and the next normal start today would have written them too. This is unrelated existing behaviour and was not changed. The 14:26:57 backup predates it if those rows ever need to be undone. Separate owner question: when arrivals are not recorded in THRYD, automatic finalization marks every student absent.

### 10.4 Configuration applied to live (`clinic-setup --apply`)
A new command, `clinic-setup`, previews by default and writes only with `--apply`. It never overwrites anything and logs its writes in the activity log as "clinic-setup (THRYD rollout)". It set only facts already in THRYD:
- **Location:** the school's only active Floor Management Nurse room (area #27 "Nurse Room", Ground Floor) → `HealthClinic.ClinicAreaId`.
- **Profile:** "School clinic". Working days Sunday–Thursday, the official timetable's lesson days. Hours 07:30–14:30: lessons run 08:00–14:00, plus a 30-minute operational margin on each side. Room "Nurse Room, Ground Floor"; ambulance 123 (Egypt's national ambulance number); observation every 15 minutes; waiting alert after 15 minutes. All of these can be edited on Setup.

It deliberately set nothing that a person must supply. **Settings → Readiness** now has a "Clinic day setup" section that lists each open item, who completes it, and a link to the page:
- beds and equipment;
- emergency contact and nearest hospital;
- emergency procedure (school doctor);
- alert ranges (school doctor);
- clinic team and licences (each licence checked against the original by another person);
- medicines and dose limits (school doctor);
- stock;
- message provider.

### 10.5 Fixed during the rollout
- **Synthetic files in the production folder.** The clinic-dev profile did not set `Storage:ClinicFiles`, so 6 encrypted synthetic photos from the clinic-dev browser runs (development key, referenced only by ClinicDev) were in `App_Data/clinic-files`, the folder the live app uses.
  - They were moved to `App_Data/clinic-dev/clinic-files`.
  - The clinic-dev profile now has its own folders for all six stores (`App_Data/clinic-dev/...`).
  - Startup now refuses `SyntheticDataOnly` without its own `Storage:ClinicFiles`, and a test covers this.
  - Live references none of these files; the production folder is empty.
- **Readiness checklist:** the "Clinic day setup" section (above). The G2 text now records the executive regulations (reported as Decree 816/2025) and that their compliance period ended around 1 Nov 2026.
- **Setup page:** links to the checklist.

### 10.6 Tests after the rollout changes
- Full suite **1,138 / 1,138** on the final code. The extra test is `HealthClinicSetupCommandTests`: preview writes nothing; apply follows the timetable; never overwrites; invents nothing.
- Clinic-dev browser run **67 / 67**. It covers:
  - reception to discharge on **all three paths**: A return to class; B guardian collection through the Student Affairs dismissal (waiting for the guardian, dismissal request created); C hospital referral (clinical text withheld without consent, printable document, departure confirmed, visit closed);
  - 54 responsive page views at 375/768/1366;
  - the Arabic title (`lang=ar dir=rtl`) on 9 pages;
  - keyboard focus.
- Medication stock and concurrency (last tablet), duplicate dose, allergy, expired stock, daily maximum, interval, and provider failure with 3 retries are covered by `HealthClinicDayTests` (A–G).
