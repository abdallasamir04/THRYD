# THRYD — known issues, limitations, decisions and discrepancies

> **Superseded in part (18 Dec 2026):** Health & Clinic no longer uses field or file encryption, key rings, certificates, `RealDataApproved`, `SyntheticDataOnly` or a records lock; clinic records are stored like every other module's and reached through sign-in, permissions, consent and the access log. Current record: `docs/erp/HEALTH_CLINIC_NO_ENCRYPTION_2026-12-18.md`.

2026-12-14, read-only. **Verified** column: **V** = verified in source today; **D** = documented only; **R** = previously
reported by the earlier session (not re-run); **U** = unverified. Paths are relative to `src/SchoolManagement.Web/` unless
stated. Tests were not run and no database was opened during this handover.

## 1. Security limitations (Health & Clinic)

| # | Finding | Evidence / source | Verified | Impact | Next action |
|---|---|---|---|---|---|
| S1 | Break-glass identity is the shared Super Admin account; `NoIndividualAccountsYet` returns false for everyone | `Services/HealthClinic/HealthClinicOptions.cs` 47–56; blueprint O15/G15 | V | Break-glass cannot prove which person acted; unsuitable for real data | Separate Accounts work + security review (G15) |
| S2 | Break-glass opens only the session / access-log page, not the health record | `Views/HealthClinic/BreakGlassSession.cshtml` (no record link); `HealthProfiles.cs` has no break-glass path; 1b report interpretation 3 | V | Break-glass is incomplete as an emergency access path | Owner decides whether to extend it to the record |
| S3 | Break-glass does not end at sign-out | No reference in `Controllers/AccountController.cs` or `Services/Accounts/*`; 1a report decision 3 | V | A session can outlive the sign-in (ends at expiry, max 120 min, default 30) | Needs an auth hook; owner authorisation |
| S4 | Only a development key ring exists (`DevelopmentClinicKeyRing`); no certificate wrapping, rotation or re-encryption job | `Program.cs` 233; `ClinicCrypto.cs` | V | Fine for test data; blocks real data (startup refuses `RealDataApproved` with a dev key) | Production key ring after H-1 to H-5 (G1, G6) |
| S5 | Encryption code not independently reviewed | Blueprint §6.5 review record "Not started", reviewer TBD | D | Gate G14 open | Owner appoints a reviewer |
| S6 | No Data Protection key ring (`AddDataProtection` absent); cookies, antiforgery and PTC tokens use default keys | `Program.cs` (grep) | V | Restarts or redeploys may invalidate sessions and PTC links depending on host | D14 Part 1 after hosting checks |
| S7 | Staff-notice interaction registry is in memory (singleton, 2 h, max 20,000) | `Services/HealthClinic/HealthNotices.cs` 99–112 | V | Restart or a second instance re-logs displays (more logging, never less) | Accept or persist later (owner) |
| S8 | Access-log writer saves the caller's other pending changes (O1); clinic code guards with `PendingChangesException` | `Services/Erp/ErpFoundation.cs` 300; blueprint §6.4 | V (guard) / D (side effect) | A future careless call could commit unrelated changes | Keep the "log after own save" rule; any logger change needs authorisation |
| S9 | With `Authentication:Enabled` missing or false, every request is the anonymous Super Admin for non-clinic modules | `Program.cs` 106, 470–486; `Services/CurrentUser.cs` | V | The clinic is protected (requires `IsVerified`); the rest of THRYD is not | Keep `Authentication:Enabled=true` explicitly (gate G9) |

## 2. Known functional limitations

| # | Finding | Evidence / source | Verified | Impact | Next action |
|---|---|---|---|---|---|
| F1 | Subject teachers never see staff notices: the official timetable has no teachers | `HealthNotices.cs` 296–320 (no timetable reach); blueprint §2.2 | V | Notices miss subject teachers | Timetable teacher assignments (school data) |
| F2 | "Floor Management class view" notice = Floor Audit **student-movement table** (`Views/FloorAudit/_MovementTable.cshtml`; floor and live modes, not history). It lists only students with movements | View file + callers `_FloorBoard`, `_MovementList`, `_MovementHistoryList` | V | Floor staff do not see notices for a whole class | Owner confirms the interpretation or names the intended view |
| F3 | "Class roster" notice = Class Details only (`Model.FixedClass`); `/students` shows none | `Views/Students/_Table.cshtml` 65–68 | V | As designed by interpretation | Owner confirms |
| F4 | No way to upload a health document for an **already-enrolled** student; only "received" on paper | 1b report "Owner decision needed"; no permission 57 in `ClinicPermission` | V | Gap in the document workflow | Owner decides the permission (new 57, or 21) and whether consent comes first |
| F5 | On a real database every document type starts **not assessed** (protected), so Student Affairs cannot open existing type 6/8 or other files until the clinic classifies each type | 1b report "Owner actions" 3; `StudentDocumentService.cs` 334 | V (code) | Visible behaviour change for Student Affairs on live after the 1b migration | Plan classification before/at go-live |
| F6 | Student Affairs list viewers see health-document file names and notes (O13 = B) | `StudentDocumentService.cs` 52, 172; blueprint §13 | V | Possible inference of conditions | Accepted risk; DPO register (G3, G7) |
| F7 | No notification channel (no e-mail, SMS or push); "guardian notified" can only be a recorded fact | Blueprint §2.11 | D | The brief's "guardian notification integration" can only mean recorded facts | Confirm wording with the owner |
| F8 | No PDF watermark helper exists | Blueprint §2.12 | D | Needed by every clinic PDF in 1c–1e | Build once (see `NEXT_WORK_PLAN.md` §5) |
| F9 | Student Affairs "approved with conditions": every verification checklist item is unticked | `docs/erp/STUDENT_AFFAIRS_VERIFICATION.md` | V | Student Affairs is live but not formally verified | Owner schedules the checklist; Student Affairs is frozen while the clinic is built (critical defects reported separately) |
| F10 | Timetable has no teachers; PTC subject→teacher depends on it | Audit §3 | D | PTC bookings limited | School data |
| F11 | Missing contract start dates (73 of 120 active staff) and 9 suspected day/month swaps | Audit §6 | D | Data quality | Owner supplies or confirms |

## 3. Technical blockers and risks

| # | Finding | Evidence / source | Verified | Impact | Next action |
|---|---|---|---|---|---|
| T1 | Orphaned `SchoolManagementDb_Tests.mdf` blocks the default test database | `CLAUDE.md`; memory `test-db-orphan-file` | D (file not checked) | Use `THRYD_TEST_DB=SchoolManagementDb_TestsErp` | Admin deletes the file (owner) |
| T2 | Two migrations (59, 60) are pending relative to live. One start with `--Database:MigrateOnStartup=true` would apply both | `Data/Migrations` (60) vs live at 58 (`CLAUDE.md`) | V (source) / D (live) | Unapproved medical schema on live | Never pass the flag without approval |
| T3 | Old in-repo `bin/Release/net9.0/appsettings.json` (2026-11-10) still says `MigrateOnStartup: true`; `bin/Debug` now says false | File read today | V | Running that stale output against live could migrate (its old DLL likely lacks the clinic migrations) | Never run in-repo `bin/Release` output; build to `E:\noo\_thryd_build` |
| T4 | Build output and `.vs` are tracked in Git (`.gitignore` ignores only `*.bak` and `Backups_*/`) | Audit V2; `.gitignore` is 19 bytes [V size] | D | Noise, risk of stale binaries | Owner decision (Git work is out of scope now) |
| T5 | **.NET 9 is out of support** (STS ended 10 Nov 2026); app targets net9.0, SDK pinned 9.0.318 | csproj, `global.json` [V]; hosting HTML in Downloads [D]; end date to be re-checked | V (target) / U (date) | No security patches | Plan the .NET 10 upgrade (owner) |
| T6 | No deployment configuration; a MonsterASP publish from `main` reportedly runs migrations (O19); hosting analysis says the site has been down with 500.30 since 20 Nov | `ERP_EXPANSION_PLAN.md` D5; Downloads HTML | D / U | Unclear production state | Owner answers H-1 to H-5 and O19 |
| T7 | Full suite can time out if SQL Server is busy (restores, a running app) | `CLAUDE.md`; memory | D | Flaky runs | Run alone |
| T8 | `Program.cs` decides whether to pass `args` to the host builder from a list of CLI flags; a new command must be added there | Audit §8 "Suspected"; `Program.cs` 18–39 | V (pattern) | A forgotten flag lets command args reach configuration | Update the list when adding a command |

## 4. Historical test results (all reported, not re-run)

| When | Result | Source |
|---|---|---|
| ≤ 2026-12-09 | 11 known failures (FloorAudit, OrgStructure tiers, StaffDirectory ×2, StaffDirectoryExport, GlobalTasks, StaffManagement timetable, TeachingRoster, TimetableCenter ×2, TimetableTests slots) | Audit §8 [R] |
| 2026-12-11 | 894/896 (back-button and qualification-correction failures) | memory `erp-expansion` [R] |
| 2026-12-13 | 951/951 then 994/994 | memory, `CLAUDE.md` [D/R] |
| 2026-12-13 (Phase 1a) | 1,038/1,038 | blueprint §10, 1a completion [R] |
| 2026-12-14 (Phase 1b) | **1,057/1,057** in 5 min 56 s; then 177/177 focused after the last change; 68 browser page views at 375/768/1024/1366 px with no console errors | 1b report [R]. Static count today = 1,057 test cases [V] |

## 5. Open owner decisions (consolidated)

**Update 2026-12-14 (Phases 1c–1e built):**
- O8 = Guardian, O20 = minimal operational record and one configured clinic area are **decided** (authorization) and implemented.
- O14 was resolved by exclusion: no per-student counts or stock.
- Still open, with interim behaviour:
  - **O6**: excuses approved by a verified Super Admin;
  - **O7**: no sent-home excuse;
  - **O9**: any incident role; one refusal message;
  - **controlled-medicine procedure**: administration unavailable;
  - **lesson register E.2/E.3**: no Excused suggestion and no automatic clearing of `AbsentFromSession` alerts (both would change Attendance automatically).
- Not built, documented in the 1c–1e report §7: emergency-card photo (needs an image section in the shared PDF service), "Left early (clinic)" lesson label, "Absent (excused – medical)" labels outside alerts.
- Gates G1–G15, key ring H-1…H-5, break-glass and identity residuals: unchanged and open.

**Health & Clinic, before the next phases (as written before 1c–1e):**
- **O8**: pickup person (1c).
- **O20**: visit without consent (1c).
- Clinic areas setting (1c).
- **O14**: per-student medicine counts (1d).
- **O6**: who approves the excuse.
- **O7**: excuse for a sent-home day.
- **O9**: incident link disclosure and roles.
- Enrolled-student health upload (F4).
- Confirmation of the 1c–1e authorisation and its grouping (`NEXT_WORK_PLAN.md` §1).
- Notice placements F2 and F3.
- Break-glass record access (S2).

**Health & Clinic, before real data:**
- G1–G15;
- O1–O3, O5, O16, O17, O19;
- the G14 reviewer (TBD);
- Q17–Q22 and Q24–Q26;
- Q-L1 to Q-L9.

**Student Affairs:**
- licence type;
- age ranges;
- register first number and order;
- certificate header values;
- consent wording and DPO;
- inclusion;
- financial clearance;
- required document types;
- who gets grants;
- the verification checklist.

All of these are in `docs/erp/STUDENT_AFFAIRS_P1_COMPLIANCE_2026-12-13.md` §2–3 and the completion doc §7.

**Other:**
- staff data gaps (F11);
- HR grants, required categories and request types;
- timetable teachers;
- the .NET upgrade (T5);
- hosting (T6);
- the `.mdf` orphan (T1).

## 6. Legal gates (G1–G15)

None passed. Definitions are in `HEALTH_CLINIC_HANDOVER.md` §6 and blueprint §12.1. `RealDataApproved` must stay false.

## 7. Discrepancies between documents and source (or between documents)

| # | Discrepancy | Evidence | Verified | Impact | Action |
|---|---|---|---|---|---|
| K-D1 | Blueprint rev 4.1 has stale inner text after Phase 1b: §9 table says the 1b migration "**Does not exist**" (line 1612); §1 says "What has been produced so far: this document only" (188); §10 quotes 1,038 tests (1665). The header (lines 5–13) is current | Blueprint lines cited | V | A reader of §9 alone would think 1b has no migration | Add a dated status note (do not rewrite history); owner approval for doc edits |
| K-D2 | `CLAUDE.md` says the full suite passes "994/994 on 2026-12-13" and does not mention migrations 59–60 in source | `CLAUDE.md` | V | Outdated test baseline | Update `CLAUDE.md` when the owner allows (1,057 reported) |
| K-D3 | `PROJECT_HANDOVER_AUDIT.md` header says branch `main` @ `42e59cb`; later work (ERP, Student Affairs, clinic) was done on `feature/erp-expansion` and is reportedly uncommitted | Audit header; memory `erp-expansion` "No commit/push unless asked" | U (Git not used) | Unknown commit state of the ERP work | Owner checks Git themselves |
| K-D4 | The brief's Phase 1d includes "basic clinic medication stock"; owner decision D10 and research §21 (#14 = Phase 2) put stock in Inventory & Assets with no temporary clinic stock | Blueprint §0 D10, §3.5 HC-65; research §21 | V (docs) | Building it would contradict a recorded owner decision | Ask the owner before 1d |
| K-D5 | The brief's phase grouping (injuries and sick leave in 1d; daily register in 1e) differs from blueprint §11 (1d = medication; 1e = injuries, sick leave, card, reports; daily register PDF in 1c). The brief omits D12 error reports | Blueprint §11, §14 | V (docs) | Different stop points | Confirm grouping |
| K-D6 | The brief's "clinic daily checklist foundation" = HC-06, a Phase 2 proposal outside research §21 MVP | Blueprint §3.1 HC-06 | V (docs) | Scope creep | Skip unless confirmed |
| K-D7 | The 1b report calls the notice place "Floor Management movement table"; the file is the Floor Audit `_MovementTable` | Report interpretation 1; view path | V | Naming only (see F2) | Keep the precise name in later docs |
| K-D8 | Memory note said in-repo `bin\Debug` and `bin\Release` appsettings say `MigrateOnStartup: true`; today `bin\Debug` says false and only `bin\Release` says true | Files read today | V | Minor | See T3 |
| K-D9 | The brief mentions Bootstrap; THRYD uses plain CSS + `thryd-system.css`, no Bootstrap | Audit §2; layout | D | Do not introduce Bootstrap | — |
| K-D10 | `HEALTH_CLINIC_RESEARCH(1).md` and `NEW_MODULES_PROMPT.md` (named in the brief) do not exist in any searched location | Search of repo, Downloads, Desktop, Drafts, `E:\noo` | V | None (blueprint relies on the research's quotations) | — |
| K-D11 | The 1c–1e implementation authorisation described in the brief has no saved copy; the previous session's memory still says "never start 1c–1e without explicit approval" | Search; memory `health-clinic-blueprint` | V | Ambiguity about whether 1c may start | Owner re-confirms in writing (chat is enough) |
