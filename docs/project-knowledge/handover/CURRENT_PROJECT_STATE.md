# THRYD — current project state (snapshot 2026-12-14)

> **Superseded in part (18 Dec 2026):** Health & Clinic no longer uses field or file encryption, key rings, certificates, `RealDataApproved`, `SyntheticDataOnly` or a records lock; clinic records are stored like every other module's and reached through sign-in, permissions, consent and the access log. Current record: `docs/erp/HEALTH_CLINIC_NO_ENCRYPTION_2026-12-18.md`.

> **Update 2026-12-14 (later the same day): Phases 1c, 1d and 1e are now built in source** under the owner's
> implementation authorization (decisions O8 = Guardian, O20 = minimal operational record, one configured clinic area).
> Migrations `HealthClinicPhase1cVisits` and `HealthClinicPhase1dCare` exist in source and were applied **only to the test
> database** `SchoolManagementDb_TestsErp` (by the test fixture); 1e has no migration. Nothing is on live; the module stays
> off; `RealDataApproved` stays false; gates G1–G15 stay open. Full record: `docs/erp/HEALTH_CLINIC_PHASE1C_1E_REPORT.md`.
> Sections below that say "not started" describe the state before this work.
> **Verified 2026-12-14 (final):** build clean; full suite 1,097/1,097 on `SchoolManagementDb_TestsErp`; migration Up/Down and rollback guards checked on that test database only; 69 browser page loads at 375/768/1366 px, 15/15 functional checks and 4/4 PDFs passing (details: report §6, §9). Facts above are verified unless the report marks them as open decisions.

Read-only reconstruction from files, documents, migrations, tests and build timestamps. **Git was not used** (owner rule),
so the commit and branch state is **[U]**. Tags: **[V]** verified in source today, **[D]** documented, **[R]** previously
reported, **[U]** unverified, **[O]** open decision.

## 1. Where the previous developer stopped

| Evidence | Value |
|---|---|
| Last source edit | `Views/HealthClinic/NoticePrint.cshtml`, 2026-12-14 02:45 (the "print page linked the wrong stylesheet" fix) [V file time; fix R] |
| Last build | `E:\noo\_thryd_build\bin\SchoolManagement.Web\debug\SchoolManagement.Web.dll` 02:46, newer than every source file [V] |
| Last documentation edits | `docs/erp/HEALTH_CLINIC_PHASE1B_REPORT.md` and the blueprint, 02:51 [V] |
| Stated stop point | "Phase 1b is complete. Phases 1c, 1d and 1e are not started. Waiting for the owner's review." [D 1b report] |
| Memory instruction | "wait for owner review of Phase 1b; never start 1c–1e or apply the migration to live without explicit approval" [R memory `health-clinic-blueprint`] |

**Conclusion:** the previous session stopped cleanly at the end of Phase 1b. No half-written 1c code exists: no
`ClinicVisit`, `MedicationAuthorization`, `InjuryReport`, `SickLeaveCertificate`, `AttendanceExcuse`,
`CreateFromClinicAsync` or `ConfirmReturnFromClinicAsync` anywhere in `src` [V grep]. The 2026-12-14 brief says an
implementation authorisation for 1c–1e was later given to the previous account. **No copy of it exists on disk** [V search],
so confirm it with the owner before starting.

## 2. Implemented

| Area | State | Evidence |
|---|---|---|
| Core school system (staff, students, classes, attendance/arrivals, timetables, calendar, duties, floor management/monitoring/audit, tasks, HR, PTC, portals, discipline policy) | Built and in use; see the module table in `PROJECT_HANDOVER_AUDIT.md` §3 | [D] audit 2026-12-09; not re-verified module by module |
| Unified sign-in, staff least privilege, student portal (420 accounts) | Built; `Authentication:Enabled=true`, `StudentPortalEnabled=true` | [V config], [D] |
| Automatic migrations off by default | `Database:MigrateOnStartup=false`; missing = off | [V] |
| ERP foundation (module grants, templates, serials, activity log, sensitive-access log) | Built | [V] `Services/Erp/*` |
| Student Affairs (admissions, records, guardians + legal evidence + duplicates, withdrawals + clearance, dismissals, documents, certificates, consents 1–5, age rules, enrolment register, reports, settings, permissions) | Built; 3 migrations **on live** | [V code], [D] completion + P1 docs |
| Health & Clinic Phase 1a | Built in source; migration on test DB only | [V code], [R] DB |
| Health & Clinic Phase 1b | Built in source; migration on test DB only | [V code], [R] DB |
| Health & Clinic Phases 1c–1e | Built in source 2026-12-14 (visits/board/send home; medication, MAR, errors, injuries, sick leave, attendance excuses; emergency card, daily log, reports); 1c and 1d migrations on the test DB only | [V code + tests] |

## 3. Partially implemented

| Area | Gap | Evidence |
|---|---|---|
| Timetable | Official timetable has **no teacher assignments**; blocks PTC subject→teacher, subject-teacher notice reach, lesson-clash rules | [D] audit §3, blueprint §2.2 |
| PTC | Code complete; usable bookings depend on timetable teachers and parent phones (no Parent entity) | [D] |
| HR | No leave/payroll (by decision); grants, required categories and request types await the school | [D] |
| Discipline Policy | Decree pages 1–8, 13, 19+ never provided | [D] |
| Student Affairs | "Approved with conditions, not production-ready": every item of `docs/erp/STUDENT_AFFAIRS_VERIFICATION.md` (browser review, authorization, workflows, migration review) is unticked, although its migrations are live | [V checklist], [D] |
| Health & Clinic break-glass | Session + log + review only; no record access under break-glass; no end at sign-out; shared account identity | [V] |
| Encryption | Development key only; no production key ring, wrapping, rotation, independent review | [V], [D] |

## 4. Missing (not started)

| Area | Notes |
|---|---|
| ~~Health & Clinic Phases 1c–1e~~ | **Built 2026-12-14** (see update above). Not built by decision: lesson-register in-clinic badge, controlled-medicine administration (procedure undefined), sent-home excuse (O7) |
| ~~Clinic PDF watermark helper~~ | Done through the existing `PdfReport.FooterNote` (confidential line on every page); no new helper |
| Notification infrastructure | None (no e-mail/SMS/push). "Guardian notified" is a recorded fact only [D §2.11] |
| Individual Super Admin accounts | Separate Accounts work (G15) |
| Data Protection key ring | After hosting checks (D14 Part 1) |
| Inventory & Assets, School Policies, Finance | Sidebar "Soon" only [V `_Layout.cshtml` 73–77] |
| Deployment configuration / CI | None in repo [D] |
| Parent accounts | None [D] |

## 5. Broken (verified)

Nothing was found broken in source during this read-only review. Tests were **not run** (read-only brief), so there is no
current pass/fail evidence beyond the previous session's report. Known environment blocker: the orphaned
`SchoolManagementDb_Tests.mdf` in the SQL DATA folder blocks the default test database name. Use
`THRYD_TEST_DB=SchoolManagementDb_TestsErp` [D `CLAUDE.md`; file not checked today].

## 6. Database state

| Database | State | Evidence |
|---|---|---|
| `SchoolManagementDb` (live) | At migration 58 `StudentAffairsP1Compliance` (applied 2026-12-13 19:06). No Health & Clinic table | [D] CLAUDE.md, audit status note; [R] |
| Source | 60 migrations; 59 = `HealthClinicPhase1aFoundation`, 60 = `HealthClinicPhase1bRecords` | [V] |
| `SchoolManagementDb_TestsErp` | Recreated by every test run; had 1a+1b applied at the last run | [R] |
| Rehearsal copies `…_Rehearsal_StudentAffairsGuardianship`, `…_Rehearsal_StudentAffairsP1Compliance`, `…_Rehearsal_P1Rollback`, `…_Verify_StudentAffairsGuardianship` | Keep; never reset | [R] |
| Latest verified live backup | `SchoolManagementDb_PostP1Live_20261213_190712.bak` (instance Backup folder + rehearsal folder) | [D] audit status note |

No database was opened during this handover.

## 7. Awaiting owner approval or decision

1. **Review of Phase 1b** (record + SQL scripts) [D 1b report].
2. **Confirmation of the Phase 1c–1e authorisation** and its phase grouping (see `NEXT_WORK_PLAN.md` §1; the brief's
   grouping differs from the blueprint's) [O].
3. Decisions needed **before 1c**: O8 (pickup person), O20 (visit without `ClinicRecords` consent), the clinic area
   setting. Before 1d: O14. Before 1e: O6, O7, O9 [O].
4. Upload of a health document for an already-enrolled student [O].
5. Any live application of migrations 59–60 (rehearsal, backup, explicit approval; consolidated or in sequence) [O].
6. All gates G1–G15; reviewer for G14 (TBD); hosting checks H-1 to H-5; O19 [O].
7. Student Affairs conditions (verification checklist), certificate header values, register first number, age ranges,
   consent wording, grants [O, D].
8. Older items: missing contract start dates (73 staff), 9 suspected day/month-swapped dates, HR grants, timetable teacher
   assignments, the `.mdf` orphan deletion (admin), and tracked `bin/obj/.vs` in Git [D audit §8, §12].

## 8. What should happen next

Recommended first task: **confirm with the owner that Phase 1c is authorised, and get answers to O8 and O20 (and the
clinic-area / "which `FloorArea`s are the clinic" setting)**. Then run the baseline suite on
`SchoolManagementDb_TestsErp` (expect 1,057/1,057). Only after that, start Phase 1c. Details in `NEXT_WORK_PLAN.md`.
