# Health & Clinic — next work plan (Phases 1c, 1d, 1e)

> **Superseded in part (18 Dec 2026):** Health & Clinic no longer uses field or file encryption, key rings, certificates, `RealDataApproved`, `SyntheticDataOnly` or a records lock; clinic records are stored like every other module's and reached through sign-in, permissions, consent and the access log. Current record: `docs/erp/HEALTH_CLINIC_NO_ENCRYPTION_2026-12-18.md`.

> **Status 2026-12-14: Phases 1c–1e are built** (see `docs/erp/HEALTH_CLINIC_PHASE1C_1E_REPORT.md`). This plan is kept as the
> record of how the work was scoped. What remains: owner review, the open decisions (O6, O7, O9, controlled medicines),
> the gates G1–G15, and an approved live rollout (rehearsal, backup, migration).

2026-12-14. **Documentation only. Nothing here is authorised by this document.** Tags: **[V]** verified in source today,
**[D]** documented, **[R]** previously reported, **[O]** open decision. Paths are relative to `src/SchoolManagement.Web/`.

Sources:
- the research §21 (MVP items 3–7 and 9);
- blueprint rev 4.1 §4.5–4.8, §5, §6.7, §7 A–G, §8, §9, §10, §11, §14;
- the 2026-12-14 handover brief, which describes the previous account's 1c–1e authorisation. **No copy of that
  authorisation is on disk**, so re-confirm it with the owner first.

## 0. Constraints carried by the authorisation (as described in the brief)

- Implement the remaining MVP, not more planning.
- Work in phases 1c, 1d and 1e, stopping for review after each.
- Reuse THRYD entities and services; preserve 1a and 1b.
- Migrations go only to a verified isolated test database; synthetic data only.
- No live database changes, no production or hosting changes, no Git.
- No Phase 2 or 3 scope; gates stay open; `RealDataApproved` stays false.

## 1. Phase grouping: brief vs blueprint (resolve first) [O]

| Item | Brief (2026-12-14) | Blueprint §11/§14 | Recommendation |
|---|---|---|---|
| Visits, vitals, board, floor link, return, sent home, guardian notification | 1c | 1c | Same |
| Daily clinic register PDF | 1e ("daily clinic log") | 1c | Build the data in 1c, the PDF in 1e with the other reports (one watermark helper) |
| Medication orders, MAR, standing orders | 1d | 1d | Same |
| **Medication error report (D12)** | not listed | 1d | **Include in 1d** (owner decision D12, research MVP #4 safety); confirm |
| **"Basic clinic medication stock and expiry tracking"** | 1d | **Not in MVP**: D10 says Inventory & Assets owns stock and forbids a temporary duplicate stock system; research §21 #14 = Phase 2 | **Conflict.** Build only the `LabelExpiry` safety check on each order (blueprint C8). Per-student counts wait for **O14**. No clinic stock tables unless the owner overrides D10 in writing |
| Injury reports + incident link + printable report | 1d | 1e | Follow the brief (1d) if confirmed; the dependency (visits) is satisfied after 1c |
| Sick leave + attendance excuse | 1d | 1e | Follow the brief if confirmed; needs O6 and O7 before starting |
| Emergency card PDF, reports, injury register, MAR and sick-leave reports | 1e | 1e | Same |
| **"Clinic daily checklist foundation"** | 1e, "if safely reusable" | HC-06 = Phase 2 proposal | **Skip** unless the owner confirms; it is outside research §21 MVP |

## 2. Before any phase

1. Owner confirms the authorisation and the grouping in §1, and answers the decisions listed for that phase.
2. Baseline:
   - build to `E:\noo\_thryd_build` (unset the MSB4062 variables if needed);
   - run the full suite with `THRYD_TEST_DB=SchoolManagementDb_TestsErp` and nothing else on SQL Server;
   - expect **1,057/1,057** (reported). Record the real number.
3. Snapshot the files you will change to `E:\noo\_thryd_source_snapshots\<date>-hc-1c\` with SHA256SUMS (no Git).
4. Re-read `HEALTH_CLINIC_HANDOVER.md` §9 (invariants).

## 3. Phase 1c — visits, board, return, sent home

**Decisions needed first:**
- **O8**: the clinic must name the pickup person, or Student Affairs completes it. Recommendation: the clinic names a
  guardian or a person and relation during the guardian call, because existing validation requires it.
- **O20**: a visit without a `ClinicRecords` consent records operational facts only, with clinical fields refused. This
  is the interim design; confirm it.
- **Clinic areas**: which `FloorArea` ids (`FacilityType.NurseRoom`) count as the clinic. This is a setting, entered by
  the school; nothing is seeded.
- The complaint list labels (research §8.4) are seeded labels only. Confirm.

**Data (new migration, e.g. `HealthClinicPhase1cVisits`):**
- **`ClinicVisits`**:
  - Number `CV-yyyy-nnnn`; StudentId; SchoolClassId snapshot; Source; StudentMovementId?; FloorLessonExitId?;
  - Status EnRoute 1, InClinic 2, Observation 3, AwaitingPickup 4, Closed 5, Voided 9;
  - Location; ArrivedAt / LeftAt;
  - ComplaintCode, plus 🔒 ComplaintText, Assessment, Treatment, ConfidentialNote and ReferralNote;
  - Disposition; ReferralTarget; HeadInjury;
  - guardian notification fields (recorded facts only); EscortStaffId; DismissalRequestId?;
  - ReturnConfirmedAt / By; RecordedWithoutConsent and its reason; AttendedByStaffId; VisibleToFamily = false;
  - RowVersion.
- **Indexes**: one open visit per student (unique filtered); StudentMovementId unique filtered; DismissalRequestId unique filtered.
- **`ClinicVitalSigns`**: plausibility-range check constraints only, no interpretation.
- **`ClinicVisitEvents`**: status changes and corrections, with 🔒 before/after values.
- **No change** to `DismissalRequests`, `StudentMovements` or `FloorLessonExits`. Foreign keys are held by clinic tables, with `NO ACTION`.
- Down refuses while any 1c data exists (as in 1a and 1b).

**Services and integration:**
- `ClinicVisitService`:
  - `CheckInAsync`; transitions enforced server-side (blueprint §4.5 diagram);
  - vitals; close or void with a reason;
  - `VisitsCorrect` for closed visits.
- **D4**: `IDismissalService.CreateFromClinicAsync`. It is internal, joins the caller's transaction and reuses all of
  `CreateAsync`'s validation. It sets the fixed reason "Sent home by the school clinic", channel Clinic and status
  Requested.
  - `SendHomeAsync` creates the request and sets AwaitingPickup in one transaction.
  - The visit follows the request: Released → Closed (LeftAt = ReleasedAt); Rejected or Cancelled → back to InClinic,
    with a board warning.
- **D5**: `IStudentMovementService.ConfirmReturnFromClinicAsync(movementId, visitId)`.
  - It needs `VisitsLog` and no Floor Audit role, and stamps the server time.
  - It writes the existing Floor Audit log line plus a visit event.
  - Closing a visit never closes the movement.
- **D6**: the "Unidentified exits" indicator reads today's non-voided `FloorLessonExits` with destination Clinic. Counts
  only; it never names students.
- Board `/clinic/board`:
  - columns On the way · In clinic · Observation/Isolation · Waiting for pickup;
  - overdue highlight from `OverdueMinutesAsync`;
  - polling like `ptc-live.js`;
  - tablet-first, 44 px targets.
- Lesson-register badge (blueprint §7 E):
  - "In clinic since…" or "On the way to the clinic", with no complaint text;
  - suggest lesson-level Excused 4 with the note "At the clinic";
  - the lesson alert is Cleared automatically for an overlapping visit.
  - **Confirm scope**: this changes Attendance views and alerts.
- Overview KPIs (counts only); tabs Board and Visits added to `_Head.cshtml`.

**Tests (examples):**
- unit tests for status transitions, vital ranges and serial format;
- integration: one open visit per student; ciphertext at rest;
- **W-A**: a movement shows On the way, and check-in links it;
- **W-C**: return confirmation stamps the server time, and visit close does not touch the movement;
- **W-D**: one Requested request in the same transaction, and a forced failure leaves neither record; approval and
  release close the visit; rejection reopens it; there is no automatic approval;
- the fixed reason contains no clinical text;
- authorization with sign-in-on factories for every new route, including Super Admin refused on clinical pages and
  teachers 403;
- regression: Student Affairs dismissals, Floor Audit movements and Floor Monitoring exits unchanged;
- browser checks of the board at 768, 1024 and 1366 px.

**Acceptance:**
- every workflow A–E in blueprint §7 passes on the test database;
- the full suite is green;
- no Student Affairs, Floor Audit or Floor Monitoring regression;
- the 1c record is written in `docs/erp/` with idempotent Up/Down SQL in `docs/erp/sql/`;
- stop for review.

## 4. Phase 1d — medication (+ injuries and sick leave if the brief's grouping is confirmed)

**Decisions needed first:**
- **O14**: per-student counts (`QuantityReceived/OnHand`, `CountBefore/After`): keep them as clinical safety records, or
  drop them until Phase 2.
- The **stock item** in the brief vs D10 (§1).
- Whether D12 error reports are in this phase.
- If injuries and sick leave move into 1d: **O6** (who approves an `AttendanceExcuse`), **O7** (excuse the rest of a
  sent-home day), **O9** (incident roles; generic failure message).
- Accepted sick-leave issuers and the deadline are **settings** with no invented values (Q18).

**Medication data:**
- `MedicationAuthorizations`:
  - drug, strength, form, dose, route as written; schedule or PRN with 🔒 indication;
  - MinInterval and MaxPerDay as written by the prescriber;
  - Start and End dates; prescriber; prescription and consent `ClinicFile`s; consent guardian and date;
  - label check fields; **LabelExpiry**; AllergyClass; SelfCarry / BackupInClinic / StorageLocation / IsControlled;
  - Status PendingAuthorization, Active, Suspended, Ended.
- `StandingOrders`: entered by the doctor and **never seeded**.
- `MedicationAdministrations`:
  - append-only; exactly one of order or standing order; optional visit;
  - Outcome Given, Refused, Absent, Unavailable, Held, Missed;
  - rights flags, label recheck, photo shown;
  - override kind, reason and staff; `CorrectsId`.
- `MedicationErrorReports` (D12, S4):
  - `MAE-yyyy-nnnn`; occurred and reported times;
  - type; 🔒 description, response, follow-up and review note;
  - informed doctor, principal and guardian (recorded facts);
  - status, with review by `MedicationErrorsReview`.

**Safety rules** (`MedicationSafety`, each unit-tested):
1. Refuse when there is no active order and no valid standing order. There is no free-text drug field.
2. Refuse outside the order's dates or after `LabelExpiry`.
3. Refuse a standing-order dose without a valid purpose-7 consent.
4. An allergy-class conflict needs `MedicationsOverride`.
5. An interval or daily-maximum breach needs an override reason.
6. Show the photo, name and class before confirming.
7. Refused, missed and held doses are first-class rows, with a guardian-notification prompt.

THRYD never computes or suggests a dose.

**Pages:**
- `/clinic/medications`: today's round;
- `/clinic/medications/orders`;
- `/clinic/standing-orders`;
- `/clinic/medication-errors`.

**Injury reports (D7)**, if in this phase:
- `InjuryReport` (`INJ-yyyy-nnnn`): visit, time, FloorArea and location kind, 🔒 how it happened, body parts, type,
  severity, `InjuryWitness` (staff id or text), supervising staff, 🔒 first aid, hospital, head injury, photos (S4
  `ClinicFile`), status.
- `InjuryService.LinkIncidentAsync`:
  - excludes drafts and requires the student to be on the incident;
  - **one identical failure message** for every cause;
  - stores IncidentId, LinkedAt and LinkedBy only.
- A read-only "Injury report INJ-… linked (clinic)" line on the incident page.
- A printable report: watermarked, with the print logged.

**Sick leave and `AttendanceExcuse` (D3)**, if in this phase:
- `SickLeaveCertificate` (`SLC-yyyy-nnnn`):
  - dates, issuer type and name, number, file, received channel;
  - status Received, Accepted, Rejected or Withdrawn, with a reason;
  - a lateness warning.
  - The registrar (50) does intake only and sees just "Received" after saving.
- `AttendanceExcuse` (Attendance-owned):
  - From and To dates; reason category; a reference (type, id, number), **never a file link**;
  - status Pending, Approved, Rejected or Revoked; approval and revocation fields.
- Attendance records are never rewritten.
- `AttendanceAlertService`:
  - streaks skip covered days;
  - alerts become Cleared with "Excused – medical certificate SLC-…";
  - revocation reopens them.
- Show "Absent (excused – medical)" on the attendance pages, Student Affairs and the Student Portal. The readers are
  listed in blueprint §2.15.

**Tests:**
- every safety rule;
- MAR is append-only and a correction is a new row;
- a standing dose without consent is refused;
- overrides need the permission;
- error reports never appear in Behaviour;
- D7 failure messages are identical;
- no incident content reaches the clinic;
- D3 coverage over ranges and overlaps, with alert re-sync both ways;
- arrival records unchanged;
- Student Portal regression;
- the six-rights confirmation in the browser at tablet width.

**Acceptance:**
- the safety rules are enforced server-side;
- no stock table exists unless the owner overrides D10;
- the full suite is green;
- the record and SQL are written;
- stop for review.

## 5. Phase 1e — emergency card and reports

**Decisions:**
- confirm whether the daily-checklist item is in scope (§1);
- emergency numbers are a setting (Q-L9; no invented number);
- report layouts (Q26: paper forms).

**Build:**
- **Clinic PDF helper**:
  - diagonal watermark "CONFIDENTIAL · {user} · {local time} · {ref}";
  - a footer;
  - the development banner while `RealDataApproved` is false;
  - a `Print` access-log row per generation;
  - Arabic and Latin in reading order, with Latin and numbers in a left-to-right box (the P1 lesson).
- **Emergency card PDF** (`EmergencyCardsPrint` 60):
  - identity, photo, emergency contacts (from `StudentGuardian`) and the purpose-4 status;
  - health content (allergies, critical conditions, medications, blood group) **only** with a valid purpose-6 consent
    covering `EmergencyCard`;
  - otherwise it prints "Health information withheld: no consent for emergency-card use".
- **Reports** (`ReportsView` 70; identifiable export only with 71, logged):
  - the daily clinic register, in the paper book's order if known;
  - visits by class and complaint;
  - students sent home;
  - medication administration;
  - the injury register;
  - sick leave.
- **Regression test**: general exports (Student Register, student lists, Student Affairs Excel) contain no clinic data.

**Tests:**
- PDF tests with PdfPig: watermark and reference present, reading order;
- the consent-scope branch on the card;
- every print is logged;
- export permissions.

**Acceptance:**
- all MVP items 3–7 and 9 of research §21 are present;
- the full suite is green;
- browser checks are done;
- the record and SQL are written;
- stop for review.

## 6. Cross-phase risks and security checkpoints

| Risk | Checkpoint |
|---|---|
| Logging with unrelated pending changes (O1) | Log after your own save or inside your own transaction; `PendingChangesException` must never be swallowed |
| Clinical text leaking into shared tables | Assert fixed texts in `DismissalRequest.Reason`, `ModuleActivities.Summary`, the incident indicator and logs |
| Super Admin over-reach | Sign-in-on tests: the Super Admin is refused on every clinical page; break-glass is not extended unless the owner decides |
| Changing shared services (Dismissal, Movement, Attendance alerts) | New methods only; existing signatures and behaviour unchanged; their regression tests unchanged |
| Accidental live migration | Never pass `--Database:MigrateOnStartup=true`; the fixture applies migrations only to `SchoolManagementDb_Test*` |
| Phase migrations vs a "single reviewed migration for live" | Each phase adds its own migration and never edits an earlier one; consolidation is decided at live approval (blueprint §9) |
| In-memory interaction registry | Unchanged; any new polling page (the board) must follow the O10 rule only if it shows notices |
| Tests timing out | Run the suite alone; slow `TimetableCenterTests` |

## 7. After 1e (not part of the MVP build)

1. Consolidated or sequential live migration plan; rehearsal on a restored copy under `E:\noo\_thryd_rehearsal\`;
   verified backup; owner approval.
2. Gates G1–G15:
   - hosting checks H-1 to H-5 and O19;
   - the independent crypto review (G14);
   - individual Super Admin accounts (G15, separate Accounts work);
   - legal and DPO work.
3. Only then `HealthClinic:Enabled`, and later `RealDataApproved`, by the owner.
