# THRYD ERP expansion: plan (2026-12-11)

Branch `feature/erp-expansion` (from `main` @ `42e59cb`). Nothing is committed, pushed or applied to the live `SchoolManagementDb`
without the owner's approval. Detailed per-module designs from the earlier design pass are kept in the safety backup
(`E:\noo\_PreRollbackBackup_20261211_181622\SchoolManagement\docs\project-knowledge\modules\`); this file is the working plan.

## 1. The existing system (what the modules build on)

| Area | What exists | Reused by |
|---|---|---|
| Shell | `_Layout.cshtml` grouped sidebar (People, Academics, Daily Operations, Data, Coming next, System); staff accounts see "You" + "Modules" groups filtered by `StaffAccessSummary` | New "School Administration" group |
| Access | `StaffAccessFilter` + `[StaffAccess(rule)]` (Self 1 … Hr 6); unmarked = Super Admin only. Only HR has DB grants (`HrPermissionGrants`: staff / position / role type, scope, revoke keeps row) | `ModuleAccessGrants` (same grantee model, per module) |
| Students | `Student` (one `ParentContactNumber`, `Status`, `AdmissionApplicationDate`, `BirthDate`), `StudentStatusChange` (dated history, account disable), `StudentTransferHistory` (class moves), `StudentService.CreateAsync`, `StudentStatusService.ChangeAsync`, profile tabs | Admissions enrolment, withdrawals, guardians, registration details |
| Classes / years | `SchoolClass` (grade read from the name by `ClassStages`), `AcademicYear` (+ quarters) | Admission periods, target grade, stage-scoped grants |
| Time | `ISchoolTimeService` (Africa/Cairo) | Every business date/time |
| Files | `DiskTaskFileStore` (GUID names, outside wwwroot, `Storage:*` roots), `TaskAttachmentRules` (allow-list, size, magic bytes, SHA-256) | Student documents |
| UI | `thryd-system.css` (hub cards, tiles, `.segmented`, cards), `app.js` (`data-modal`, `data-ajax-form` → JSON/422, `data-confirm`, `data-ajax-list`) | Every module page |
| Exports | ClosedXML, QuestPDF (`PdfExportService`, embedded Manrope + Noto Sans Arabic) | Reports, certificates |
| Tests | xUnit + `WebApplicationFactory`, real SQL test DB (`DbFixture`), `THRYD_TEST_DB` for an isolated name | New module tests |

## 2. Sidebar

One new group, **School Administration**, between *Daily Operations* and *Data*, in this exact order:

1. School Policies · 2. Health & Clinic · 3. Inventory & Assets · 4. Student Affairs · 5. Finance

- Each entry opens its module landing page. A module not built yet shows as a muted "Soon" entry (existing planned-entry style), never a link to an empty page.
- Internal navigation lives on the module pages (`_ModuleNav`: one tab bar per module, filtered by the viewer's permissions), so the sidebar stays one entry per module, like Staff / Students / HR.
- "Coming next → Admission (Soon)" is removed (Student Affairs replaces it). "Discipline Policy" stays where it is until School Policies ships, then School Policies links it (route `/discipline-policy` unchanged).
- Staff accounts see a module only with at least one grant in it (`StaffAccessRule.StudentAffairs = 7`, Clinic 8, Inventory 9, Policies 10, Finance 11).

## 3. Page inventory

### Student Affairs (`/student-affairs`)
| Tab | Pages |
|---|---|
| Overview | KPIs (enrolled, new admissions, pending applications, awaiting documents, open withdrawals, early dismissals today, incomplete records), pipeline bar, recent activity, quick actions |
| Admissions | Pipeline list with status tabs + counts, filters (period, grade, search); application detail (identity, contacts, documents, assessment, decision, timeline); inquiry / application forms; enrol (creates the student through the existing service) |
| Student Records | Registration details per student (Arabic name, national ID / passport, nationality, gender, place of birth, previous school, admission date); incomplete-records list |
| Guardians | Guardian directory; guardian record (linked students, pickup, emergency, restrictions); link / unlink on the student |
| Transfers & Withdrawals | Withdrawal requests → configurable clearance → approval → completion (existing status service); class transfers shown from the existing history |
| Pickup & Dismissal | Today's board (requested / approved / released); early-dismissal request → approval → **recorded release** with identity check; temporary pickup authorisations |
| Documents | Student document checklist and uploads (configurable types); official certificates (enrolment certificate) once the school provides header values |
| Attendance follow-up | Repeated absences and lates from the existing attendance data (read-only), with links to the existing pages |
| Reports | Admissions funnel, enrolment by grade / class, status, withdrawals, transfers, incomplete records, guardian coverage (Excel) |
| Settings | Admission periods, document types, clearance departments, certificate header (all configurable) |
| Permissions | Grants + role templates (Super Admin only) |

### Health & Clinic (`/clinic`)
Dashboard · Live board (Waiting → Under Assessment → Under Observation → Referred / Awaiting Pickup → Completed) · Visits · Medical profiles (restricted, access-logged) · Medical staff & schedules · Incidents (severity, escalation, referral) · Medical calendar (vaccinations, screenings, follow-ups) · Reports · Settings · Permissions.

### Inventory & Assets (`/inventory`)
Dashboard · Item catalog (configurable categories, units, reorder levels) · Stores & locations · Stock movements (receive, issue, transfer, return, damage, loss, adjust, count) with an append-only ledger and row-version concurrency · Asset register · Custody (handover / return documents, overdue) · Purchase requests → review → approval → purchase order → receiving (partial) → invoice reference · Suppliers · Maintenance (preventive / corrective) · Reports · Settings · Permissions.

### School Policies (`/policies`)
Dashboard · Library (search, filters, versions, attachments) · Categories (configurable) · Lifecycle Draft → Under Review → Approved → Published → Archived (review assignment, revision requests, scheduled reviews) · Acknowledgements (audiences: staff, department, position) · My Policies (on `/me` too) · Reports · Discipline Policy integrated (existing route kept).

### Finance (`/finance`)
Dashboard · Fee structures (year, grade, class, student, category; instalments, discounts, scholarships, late fees when configured) · Student accounts (statement) · Cashier (sessions, receipts, partial payments, reversals with authorisation, refunds) · Invoices & receivables (aging, reminders) · Expenses & payables (requests, approvals, supplier invoices, recurring, documents) · Procurement view (reads Inventory POs; no duplicate POs) · Budgets (annual, department, monthly, variance) · Reports · Permissions (Manager, Accountant, Cashier, Approver, Viewer; no self-approval). Not a statutory general ledger unless the school decides otherwise.

## 4. Missing workflows found (added to the design)

- Guardians do not exist (one phone number per student): guardians, relationships, pickup authorisation and **pickup restrictions** (custody) are added; no guardian is created from a bare phone number.
- Admission **periods** per academic year; **sibling detection** by phone; enrolment through the existing student service (never generates a student number).
- Withdrawal **clearance** per configurable department, with override by an approver and a recorded reason; completion uses the existing status history (disables the student account as today).
- Early dismissal needs a **recorded release** (who collected, relation, identity checked); approval alone changes nothing in attendance.
- Document checklist with **Waived** and **original seen** states; incomplete-record detection.
- Gap-free **serial numbers** for applications, withdrawals, permits and certificates.
- **Sensitive-access log** (reads of national IDs, medical records, restricted data), not just change audit.
- One **activity timeline** per record across modules.

## 5. Shared foundation (built first, used by all five)

| Piece | Implementation |
|---|---|
| Module grants | `ModuleAccessGrants` (Module, Permission, grantee staff / position / role type, Scope WholeSchool or Stage, revoke keeps the row). `IModuleAccess` resolves them per request with the HR grantee resolution. Nothing is granted by default. |
| Role templates | Code-defined permission bundles per module (Registrar, Admissions Officer, Gate / Reception, Student Affairs Head…). Applying one creates ordinary grant rows for a grantee the Super Admin picks; nothing is applied automatically. |
| Serial numbers | `SerialCounters` (series, year, next value) incremented under `UPDLOCK, HOLDLOCK` in the caller's transaction. |
| Activity log | `ModuleActivities` (module, record type, record id, action, summary, actor, time): the timeline on every record and the audit trail. |
| Sensitive access | `SensitiveAccessLogs` (who viewed which restricted record and section, when, from where). |
| Module navigation | `_ModuleNav` partial + `ModuleNav` model; `module.css` for the module workspace patterns (KPI rows, status tabs with counts, list + detail, timeline, board columns), built on `thryd-system.css` tokens only. |
| File stores | `Storage:StudentDocuments` (later `ClinicFiles`, `InventoryFiles`, `PolicyFiles`, `FinanceFiles`) on `DiskTaskFileStore`. Not in `.bak` backups: copy `App_Data` with every backup. |

## 6. Cross-module dependency map

```
Foundation ─┬─> Student Affairs ─┬─> Health & Clinic (guardians, pickup release, emergency contacts)
            │                    ├─> Finance (student accounts, withdrawal clearance, admission fees)
            ├─> Inventory & Assets ─> Finance (approved requests, POs, supplier invoices, asset cost)
            └─> School Policies (acknowledgements; policy links from Clinic, Inventory, Finance)
```
Clearance is an interface (`IClearanceSource`): Finance / Inventory / Clinic plug in hints later; Student Affairs never calls them directly. Finance reads Inventory purchase orders; Inventory never reads Finance. Policies are linked by id from other modules (no reverse dependency).

## 7. Implementation sequence

1. Foundation + sidebar + module navigation + Student Affairs (one migration `StudentAffairsFoundation`) → report, stop.
2. Health & Clinic → 3. Inventory & Assets → 4. School Policies → 5. Finance (one migration each) → report and stop after each.
6. Integration and verification (permissions, themes, tablet, tests).

Each migration is generated in the repo, rehearsed on a restored copy (`SchoolManagementDb_ErpRehearsal`), and applied to the live database only on the owner's approval. Build output goes to `E:\noo\_thryd_build` (`ArtifactsPath`), so tracked `bin/` / `obj/` files are never rewritten. Tests run on `THRYD_TEST_DB=SchoolManagementDb_TestsErp`.

## 8. Decisions needed from the owner

| # | Decision | Why | Default used now | If deferred |
|---|---|---|---|---|
| D1 | Apply the Student Affairs migration to the live DB | Real data | Not applied; rehearsed on a copy (**resolved 2026-12-13:** Foundation, Guardianship and P1Compliance are on live; see `STUDENT_AFFAIRS_P1_COMPLIANCE_2026-12-13.md`) | Module stays on the branch |
| D2 | Certificate header values (Directorate, Educational Administration, Arabic school name, signatory names and titles) | Printed on official documents | Empty; certificates cannot be issued until filled in | Certificates stay disabled |
| D3 | Who receives which Student Affairs grants | Least privilege | Nobody (Super Admin only) | Only the Super Admin uses the module |
| D4 | Clearance departments that apply | Some may not exist (Library) | Finance, Books / Inventory, Clinic, Student Affairs active; Library inactive | Edit in Settings anytime |
| D5 | Merge to `main` | A MonsterASP publish from `main` runs migrations (`MigrateOnStartup=true`) | Not merged | — |
| D6 | Finance rules: fee amounts, discounts, late fees, refunds, which documents may be withheld for unpaid fees | Legal / policy | Nothing invented; all configurable | Finance ships with empty structures |
