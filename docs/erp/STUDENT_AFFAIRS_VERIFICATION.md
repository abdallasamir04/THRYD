# Student Affairs: verification checklist

Status: **approved with conditions (2026-12-12)**, not production-ready until every item below is checked.
Student Affairs is frozen while Health & Clinic is built: a critical defect is reported separately before any change.

Tick an item only after it has been done and its result recorded in the Notes column.

> **Status note (2026-12-13).** Section 4 (migration review) was carried out for each later migration through rehearsals on restored copies rather than ticked here: `StudentAffairsFoundation` reached live by a normal start on 2026-12-12; `StudentAffairsGuardianship` and `StudentAffairsP1Compliance` were rehearsed (backup, restore, apply, row-count and schema diff, rollback on a copy) and applied to live on 2026-12-13 with the owner's approval. Records: `STUDENT_AFFAIRS_COMPLETION_2026-12-13.md`, `STUDENT_AFFAIRS_P1_COMPLIANCE_2026-12-13.md` and the rehearsal folders under `E:\noo\_thryd_rehearsal\`. Sections 1–3 (browser review, authorization, workflows) remain the owner's checklist; boxes are left as the owner last saw them.

## 1. Browser review of every page

Run on a rehearsal or test database, light and dark themes, desktop and narrow width.

| # | Page | Check | Done | Notes |
|---|------|-------|------|-------|
| 1.1 | `/student-affairs` (Overview) | tiles, pipeline, today's dismissals, open withdrawals, setup gaps | ☐ | |
| 1.2 | `/student-affairs/admissions` (+ each tab) | list, filters, pager, empty state | ☐ | |
| 1.3 | Admission detail, new/edit form, move/assess/enrol prompts | modal open, 422 re-fill, success redirect | ☐ | |
| 1.4 | `/student-affairs/records` (+ `show=incomplete`, `noguardian`) | gap filters, class filter, pager | ☐ | |
| 1.5 | Record detail, registration form, ID reveal | "Not recorded" for empty fields; ID masked until reveal | ☐ | |
| 1.6 | `/student-affairs/guardians`, guardian detail, guardian form, link form | duplicate-phone warning, one primary, restriction note | ☐ | |
| 1.7 | `/student-affairs/withdrawals`, detail, new form | clearance checklist, override note, complete | ☐ | |
| 1.8 | `/student-affairs/dismissals` board, detail, new, release form | date switch, identity-check fields, restricted guardian | ☐ | |
| 1.9 | `/student-affairs/documents`, student documents, upload | file and paper copy, verify/reject/waive/remove | ☐ | |
| 1.10 | Certificates: list, form, PDF, print, void | blocked while header missing; Arabic RTL header; VOID mark | ☐ | |
| 1.11 | `/student-affairs/attendance` | read-only; links to existing alerts | ☐ | |
| 1.12 | `/student-affairs/reports` | each export downloads | ☐ | |
| 1.13 | `/student-affairs/settings` + periods / document types / departments / header forms | | ☐ | |
| 1.14 | `/student-affairs/permissions` | grant, revoke, stage scope; Super Admin only | ☐ | |
| 1.15 | Sidebar | School Administration order; four "Soon" entries; staff sees Student Affairs only with a grant | ☐ | |

## 2. Authorization

| # | Check | Done | Notes |
|---|-------|------|-------|
| 2.1 | Staff without a grant: every `/student-affairs/*` URL (GET and POST) answers 403 | ☐ | |
| 2.2 | Each permission alone opens only its own pages and actions (view vs manage) | ☐ | |
| 2.3 | Stage grant: other stages' students, applications, dismissals, withdrawals, documents unreachable by URL id | ☐ | |
| 2.4 | ID/passport reveal: refused without RestrictedView; every reveal logged with who/when | ☐ | |
| 2.5 | Excel exports: refused without ReportsExport + the report's permission; IDs masked; every export logged | ☐ | |
| 2.6 | Document file download: refused outside scope; `nosniff` header present | ☐ | |
| 2.7 | Withdrawal: the recorder cannot approve their own request (unless Super Admin) | ☐ | |
| 2.8 | Clearance: a department user can clear only their own department | ☐ | |
| 2.9 | Permissions page and grant/revoke posts: Super Admin only | ☐ | |
| 2.10 | Antiforgery token required on every POST | ☐ | |

## 3. End-to-end workflows

| # | Workflow | Done | Notes |
|---|----------|------|-------|
| 3.1 | Inquiry → application → review → approve → enrol: exactly one student, no student number invented, ParentContactNumber filled, guardian linked | ☐ | |
| 3.2 | Sibling enrolment reuses the existing guardian (no duplicate) | ☐ | |
| 3.3 | Reject / waitlist / withdraw an application; closed applications cannot be edited | ☐ | |
| 3.4 | Guardian: add, link to two students, change primary, restrict pickup, end link, archive | ☐ | |
| 3.5 | Withdrawal: create → clearances → blocked approval → override with reason → approve → complete on/after last day; status history row written; class transfer history unchanged | ☐ | |
| 3.6 | Transfer to another school sets status Transferred | ☐ | |
| 3.7 | Early dismissal: request → approve (attendance unchanged) → release with identity check → attendance still unchanged | ☐ | |
| 3.8 | Temporary pickup person; restricted guardian refused at request and at release | ☐ | |
| 3.9 | Documents: upload, verify, reject with reason, waive, remove with reason; file stored outside App_Data in tests | ☐ | |
| 3.10 | Certificate: header filled by the school → issue → reprint count → void | ☐ | |
| 3.11 | Serial numbers (ADM, WD, ED, TP, CERT) sequential, no repeats under concurrent saves | ☐ | |

## 4. Migration review and verification against existing data

Migration: `20261211213936_StudentAffairsFoundation` (16 new tables + 2 seed lists; no existing table altered).

| # | Check | Done | Notes |
|---|-------|------|-------|
| 4.1 | Read the generated SQL (`dotnet ef migrations script`) line by line: only CREATE TABLE / INDEX / INSERT seeds | ☐ | |
| 4.2 | Snapshot diff: no change to existing entities | ☐ | |
| 4.3 | Storage location approved for `SchoolManagementDb_ErpRehearsal` | ☐ | |
| 4.4 | Restore the latest verified backup to `SchoolManagementDb_ErpRehearsal` (WITH MOVE, new file names; live DB untouched) | ☐ | |
| 4.5 | Apply the migration to the rehearsal copy only; record duration and size change | ☐ | |
| 4.6 | Row counts of existing tables identical before/after (Students, StudentStatusChanges, StudentTransfers, StaffMembers, attendance) | ☐ | |
| 4.7 | Run the app against the rehearsal copy (`--Database:MigrateOnStartup=false` after the manual apply) and open every page with real students | ☐ | |
| 4.8 | Down migration on the rehearsal copy removes only the 16 tables | ☐ | |
| 4.9 | Fresh verified backup of live taken before any live apply (owner approval required for the live apply) | ☐ | |
